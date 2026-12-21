#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void Finds()
    {
        int start=checks;
        foreach(var profile in Enum.GetValues<Profile>())
        {
            var keys=new Keymap(profile);
            var prior=keys.Keys.ToDictionary();
            prior[Button.Use]=prior[Button.Pouch];prior.Remove(Button.Pouch);
            prior[Button.Map]=prior[Button.AttackMove];prior.Remove(Button.AttackMove);
            Test(keys.Restore(prior) && prior.All(x=>keys.Keys[x.Key]==x.Value) &&
                keys.Find(new("I"))==Button.Use && keys.Keys.ContainsKey(Button.Pouch),"old profile owns I");
        }
        Test(Keepsake.Auen.Select(x=>x.Tile).Distinct().Count()==8 &&
            Keepsake.Auen.Select(x=>x.House).Distinct().Count()==8,"eight origins");
        foreach(var item in Keepsake.Auen)
        {
            Test(Keepsake.From(item.Beast)==item && Keepsake.Get(item.Id)==item,"kind "+item.Id);
            var rolls=Enumerable.Range(1,256).Select(i=>Enumerable.Range(1,7).First(j=>item.PearlDrop(i,j))).ToArray();
            Test(rolls.Min()==1 && rolls.Max()==(item.Id==Trinket.Sprout?3:7) &&
                rolls.Count(n=>n==1)<125,"personal draws, bounded rare pity "+item.Id);
        }
        var dir=Directory.CreateTempSubdirectory("catallaxy-finds-");
        string file=Path.Combine(dir.FullName,"first.sqlite");
        string kael=Identity(),sera=Identity();
        try
        {
            using(var db=new Archive(file))
            {
                var old=new Realm(db);
                old.Enter(kael,"Rot",Kind.Kael);old.Save();
                var doc=JsonNode.Parse(Wire.Encode(db.Read()))!;
                doc["Heroes"]![kael]!.AsObject().Remove("Bag");
                db.Exec("UPDATE world SET body='"+doc.ToJsonString().Replace("'","''")+"' WHERE slot=1");
                var w=new Realm(db);
                var a=w.Enter(kael,"Rot",Kind.Kael);
                var b=w.Enter(sera,"Blau",Kind.Sera);
                var c=w.Enter(Identity(),"Grün",Kind.Liora);
                var d=w.Enter(Identity(),"Ferne",Kind.Iven);
                var bot=w.Enter(Identity(),"Eule",Kind.Sera,true);
                void Act(Player p,Verb action,long id=0,int index=0)
                {
                    w.Submit(p,new(new(default,default,Number:p.Ack+1),new(action,id,index)));
                    w.Step();
                }
                Test(a.Data.Bag.Valid() && a.Data.Bag.Items.Count==0,"old SQLite world");
                Act(a,Verb.Wear,0,1);Act(a,Verb.Wear,1,1);
                Test(a.Data.Bag.Worn==0 && a.Data.Bag.Wisp==0,"not owned");
                foreach(var mate in new[]{b,d})
                {
                    Act(a,Verb.Invite,mate.Body.Id);Act(mate,Verb.Accept,-2,a.Body.Id);
                    Test(a.Group>=0 && mate.Group==a.Group,"group");
                }
                void Take(Kind beast)
                {
                    var animal=w.PlaceBeast(beast,Observation.Nest(beast),true);
                    a.Body.At=a.Body.Prev=b.Body.At=c.Body.At=bot.Body.At=animal.At+V.UnitY*1.14f;
                    w.Step();
                    w.Sim.Hit(bot.Body,animal,3);
                    w.Sim.Hit(a.Body,animal,animal.Hp-1);
                    for(int i=0;i<130 && animal.Alive;i++)
                    {
                        w.Submit(a,new(new(default,animal.At,Attack:true,Number:a.Ack+1,Selected:animal.Id)));
                        w.Step();
                    }
                    Test(!animal.Alive && a.Pickups[^1].Unit==animal.Id && b.Pickups[^1].Tick==w.Time,"party kill "+beast);
                }
                Take(Kind.Bumble);
                Test(a.Data.Bag.Worn==Trinket.Wax && b.Data.Bag.Worn==Trinket.Wax && a.Pickups[^1].Auto,"auto on first");
                Test(!c.Data.Bag.Items.Any() && !d.Data.Bag.Items.Any() && !bot.Data.Bag.Items.Any(),"no spectator, far member or npc reward");
                Snapshot Read(Player p)=>Wire.Read(Wire.Public(w,w.Sim.Events).Concat(Wire.Private(p)).ToArray());
                Test(Read(a).You.Pickups?.Count==1 && Read(c).You.Pickups==null && Read(c).You.Data.Bag.Items.Count==0,"private drop");
                foreach(var item in Keepsake.Auen.Skip(1))
                {
                    Take(item.Beast);
                    Test(a.Data.Bag.Has(item.Id) && b.Data.Bag.Has(item.Id),"both bags "+item.Name);
                }
                for(int i=1;i<8;i++)Take(Kind.Bumble);
                Test(a.Data.Bag.Items[Trinket.Wax].Count==8 && a.Data.Bag.Worn==Trinket.Wax &&
                    a.Data.Bag.Items[Trinket.Wax].PearlAt is >=1 and <=7 && a.Pickups.Count<=12,"one stack and one pearl");
                Act(a,Verb.Wear,1,(int)Trinket.Wax);Act(a,Verb.Wear,0,(int)Trinket.Tusk);
                Act(b,Verb.Wear,0,(int)Trinket.Eye);
                Act(a,Verb.Wear,0,257);Act(a,Verb.Wear,2,1);Act(a,Verb.Wear,1,-1);
                Test(a.Data.Bag.Worn==Trinket.Tusk && b.Data.Bag.Worn==Trinket.Eye &&
                    Read(c).People.Players.Single(x=>x.Id==a.Body.Id).Wisp==Trinket.Wax,"only visible wisp");
                w.Save();
            }
            using(var db=new Archive(file))
            {
                var w=new Realm(db);
                var a=w.Enter(kael,"Rot",Kind.Kael);var b=w.Enter(sera,"Blau",Kind.Sera);
                var bag=a.Data.Bag;
                Test(bag.Valid() && bag.Items.Count==8 && bag.Worn==Trinket.Tusk && bag.Wisp==Trinket.Wax &&
                    b.Data.Bag.Worn==Trinket.Eye && b.Data.Bag.Items.Count==8 && a.Pickups.Count==0,"two heroes after restart");
                void Equip(Trinket t)
                {
                    w.Submit(a,new(new(default,default,Number:a.Ack+1),new(Verb.Wear,Index:(int)t)));w.Step();w.Step();
                    Test(bag.Worn==t,"switch "+t);
                }
                var u=a.Body;u.At=u.Prev=V.Zero;
                for(int i=0;i<340;i++)w.Step();
                Test(u.TravelBoost==1.14f,"road pace");
                u.At=Bellvale.Bridges[0].At;
                Equip(Trinket.Pebble);
                Test(u.TravelBoost==1.22f,"river pace");
                u.At=Province.OnRoad(365);w.Step();
                Test(Province.Ford(u.At) && u.Stride==1,"steady on ford");
                u.At=V.Zero;Equip(Trinket.Root);
                Test(u.TravelBoost==1 && u.NoticeScale==.75f,"quiet");
                u.Contact=w.Time;w.Step();
                Test(u.NoticeScale==1,"combat reset");
                Equip(Trinket.Cap);
                for(int i=0;i<301;i++)w.Step();
                u.Hp=100;
                for(int i=0;i<30;i++)w.Step();
                Test(u.Hp==100+Realm.Recovery(u,false,true) && Realm.Recovery(u,true,true)==Realm.Recovery(u,true),"dew and choir");
                Equip(Trinket.Tusk);u.Hp=u.MaxHp;
                w.Submit(a,new(new(default,default,Number:a.Ack+1),new(Verb.Duel,Index:War.West)));w.Step();
                w.Submit(a,new(new(default,default,Number:a.Ack+1),new(Verb.Wear,Index:0)));w.Step();
                Test(a.InBattle && u.TravelBoost==1 && bag.Worn==Trinket.Tusk &&
                    Wire.Inspect(w,b).People.Players.Single(x=>x.Id==u.Id).Wisp==0,"unavailable in match");
                Test(db.Integrity=="ok","SQLite");
            }
        }
        finally{dir.Delete(true);}
        Console.WriteLine($"FINDS_OK goods=8 pearls=8 independent=2 restart=1 checks={checks-start}");
    }
}
