#nullable enable
using System;
using System.Collections.Generic;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void VisitHomes()
    {
        using var store=new Archive(":memory:");
        var realm=new Realm(store);
        var a=realm.Enter(Identity(),"Eva",Kind.Sera);
        var b=realm.Enter(Identity(),"Levin",Kind.Iven);
        realm.Step();
        void Ask(HomeId id,int topic=0)
        {
            realm.Submit(a,new(new(default,default,Number:a.Ack+1),new(Verb.Listen,(int)id,topic)));
            realm.Step();
        }
        var u=a.Body;
        foreach(var h in Bellhouse.All)
        {
            u.At=u.Prev=h.Apron;
            Ask(h.Id);Test(!h.Knows(a.Data),"No kitchen in the street");
            u.At=u.Prev=h.Hall;
            Ask(h.Id,2);Test(!h.Knows(a.Data),"No unknown topics");
            u.Hp=u.MaxHp/2;
            Ask(h.Id);
            Test(h.Knows(a.Data) && !h.Knows(b.Data),"Listen personally "+h.Id);
            Ask(HomeId.Inn,1);
            Test(u.Hp==u.MaxHp==(h.Id==HomeId.Inn),"Food only at the inn "+h.Id);
        }
        var inn=Bellhouse.All[(int)HomeId.Inn];
        u.At=u.Prev=inn.Hall;
        u.Stunned=realm.Time+75;
        u.Hp=u.MaxHp/2;
        Ask(HomeId.Inn,1);
        Test(u.Hp<u.MaxHp,"Cannot order when stunned");
        Console.WriteLine("GUESTS_OK introductions=8 private=8 kitchens=1");
    }
    static void Visitors()
    {
        using var store=new Archive(":memory:");
        var realm=new Realm(store){ GuideSolo=true };
        var host=realm.Enter(Identity(),"Fenna",Kind.Fenna);
        var bot=realm.Follower(host)!;
        var route=new ClickRoute();
        int tours=0;
        var player=host.Body;
        realm.Step();
        var pet=realm.Sim.Follower(player)!;
        foreach(var h in Bellhouse.All)
        {
            player.At=player.Prev=h.Apron;
            pet.At=pet.Prev=player.At+h.Front*.81f;
            bot.Body.At=bot.Body.Prev=player.At+h.Front*1.14f+h.Right*.74f;
            foreach(bool into in new[]{true,false})
            {
                V dest=into?h.Hall:h.Apron;
                Test(route.Plan(realm.Terrain,player,dest),"prepare entry "+h.Name);
                bool present=false;
                for(int n=0;n<228;n++)
                {
                    bool arrived=V.DistanceSquared(player.At,dest)<.018f;
                    var motion=arrived?default:route.Turn(realm.Terrain,player)-player.At;
                    realm.Submit(host,new(new(motion,dest,Number:host.Ack+1)));
                    realm.Step();
                    Test(Province.Open(pet.At) && Province.Open(bot.Body.At),"companion walking "+h.Name);
                    if(arrived && (into?V.Distance(pet.At,h.Mat)<.2f && V.Distance(bot.Body.At,h.Guest)<.2f:
                        !h.Inside(pet.At) && !h.Inside(bot.Body.At)))
                    {present=true;break;}
                }
                Test(present,$"company {h.Id} {into} player {player.At} lynx {pet.At} to {h.Mat}, guide {bot.Body.At} to {h.Guest}");
                tours++;
            }
        }
        Console.WriteLine($"ROOM_GROUP_OK fenna helper lynx crossings={tours}");
    }
    internal static void Houses(int rays=32)
    {
        int start=checks,walks=0,n=0;
        var land=new Province();
        var route=new ClickRoute();
        var path=new Footpath();
        List<string> failures=[];
        foreach(var house in Bellhouse.All)
        {
            var name=house.Name;
            bool fine=true;
            void Require(bool good,string msg)
            {
                if(good)return;
                if(fine || failures.Count<24)failures.Add(name+" "+msg);
                fine=false;
            }
            V now=house.Hall;
            var guests=new Battle(land);
            var first=guests.Spawn(Kind.Liora,1,house.Apron);
            Test(house.Landing(guests,first)==now,"first visitor");
            first.At=now;
            var next=guests.Spawn(Kind.Iven,1,house.Apron);
            var stop=house.Landing(guests,next);
            Test(house.Inside(stop) && V.Distance(now,stop)>1.05f && route.Plan(land,next,stop) && !route.Adjusted,
                $"Stand apart {name} {V.Distance(now,stop)}");
            Test(Province.Open(house.Guest) && house.Inside(house.Guest),"guard seat "+name);
            Test(Province.Open(house.Mat) && house.Inside(house.Mat),"visitor seat "+name);
            Test(Province.Open(now) && Province.Refuge(now) && Bellhouse.HouseAt(now)==house,"guest point "+name);
            Test(Province.Open(house.Door) && Footpath.Clear(now,house.Apron) && land.Visible(house.Apron,now),"front door "+name);
            Test(Bellhouse.HouseAt(house.Apron)==null,"outside "+name);
            Test(!Province.Open(house.Tenant) && land.Visible(house.Tenant,now),"host "+name);
            foreach(var item in house.Room.Items)
                Test(!Province.Open(house.Ground(new(item.X,item.Z))),"footprint "+name+" "+item.Type);
            for(int i=-15;i<=15;i++)
            {
                foreach(int dir in new[]{-1,1})
                {
                    var q=house.Ground(new(dir*Bellhouse.Width,i*.1f));
                    Test(!Province.Open(q) && !land.Visible(now,q+dir*house.Right*2),"side "+name);
                }
                V rear=house.Ground(new(i*.1f,-Bellhouse.Depth));
                Test(!Province.Open(rear) && !land.Visible(now,rear-house.Front*2),"rear "+name);
            }
            for(int i=0;i<rays;i++)
            {
                float t=Tau*i/rays;
                float dist=rays==32?4.5f:6.25f+3.1f*Sin(i*13.171f);
                var end=house.Ground(new(dist*Cos(t),dist*Sin(t)));
                if(!Province.Open(end) || Bellhouse.HouseAt(end)!=null)continue;
                foreach(int way in new[]{1,-1})
                {
                    var battle=new Battle(land);
                    var p=battle.Spawn(Kind.Liora,1,way==1?end:now);
                    var goal=way==1?now:end;
                    bool planned=route.Plan(land,p,goal) && !route.Adjusted;
                    if(!planned){Require(false,$"plan {way} {end} explored={route.Expanded} path={string.Join(" | ",route.Steps)}");continue;}
                    bool through=false;
                    for(int step=1;step<1100 && V.DistanceSquared(p.At,goal)>.018f;step++)
                    {
                        var pos=p.At;
                        p.Input=new(route.Turn(land,p)-p.At,goal,Number:step);
                        battle.Advance();
                        n++;
                        if(house.Inside(pos)!=house.Inside(p.At))
                        {
                            var q=house.Model((pos+p.At)*.5f);
                            Test(Abs(q.X)<=house.Jamb+.03f && Abs(q.Y-Bellhouse.Depth)<.116f,"only across threshold "+name);
                            through=true;
                        }
                        if(!Province.Open(p.At) || V.Distance(pos,p.At)>p.Pace(step)/60+.00016f)
                            throw new Exception("door step "+name+" "+pos+" to "+p.At);
                    }
                    Require(through && V.DistanceSquared(p.At,goal)<=.018f,$"stuck from {end} way={way} at {p.At} goal {goal} via {string.Join(" | ",route.Steps)}");
                    walks++;
                }
            }
            Require(path.Plan(default,now) && path.Plan(now,default),"world route to and from market");
        }
        if(rays==32){Visitors();VisitHomes();}
        Test(failures.Count==0,string.Join("\n",failures));
        Console.WriteLine($"ROOMS_OK houses={Bellhouse.All.Length} walks={walks} steps={n} checks={checks-start}");
    }
}
