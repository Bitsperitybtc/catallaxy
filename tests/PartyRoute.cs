using System;
using System.Linq;
using Catallaxy.World;

internal static partial class Checks
{
    static void WalkParty(bool verbose,params Kind[] classes)
    {
        using var store=new Archive(":memory:");
        var realm=new Realm(store);realm.SeedProvince();
        var players=classes.Select((kind,i)=>realm.Enter(Identity(),kind.ToString()+" "+i,kind)).ToArray();
        var route=players.Select(x=>new FieldTrip(players.Length)).ToArray();
        if(verbose)foreach(var play in route)play.Log=Console.WriteLine;
        for(int i=1;i<=18000;i++)
        {
            for(int j=0;j<players.Length;j++)
            {
                var msg=route[j].Decide(Wire.Inspect(realm,players[j]));
                if(msg.Command.Cast is Slot.D or Slot.F)
                    Test((players[j].Data.Learned&(1<<players[j].Body.Build.Technique(msg.Command.Cast)))!=0,"cast only learned techniques");
                if(verbose && i%122==0 && route[j].Stage==10)
                {
                    var current=players[j];var u=current.Body;
                    var prey=realm.Sim.At(msg.Command.Selected);
                    Console.WriteLine($"APPROACH t={i} at={u.At} {(prey!=null?prey.Kind:Kind.Trainer)} {prey?.At} input {msg.Command.Cast} move={msg.Command.Move} grounded={u.Rooted} last={u.LastAttempt.Result} pages={current.Data.Bestiary.Count}");
                }
                realm.Submit(players[j],new(msg.Command with {Number=i},msg.Request));
            }
            realm.Step();
            if(route.All(x=>x.Done))break;
        }
        Console.WriteLine($"FIELD TRIP {string.Join("+",classes)} t={realm.Time} heroes={players.Length}");
        for(int i=0;i<players.Length;i++)
        {
            var p=players[i];var r=route[i];var d=p.Data;
            Console.WriteLine($"    {p.Body.Name} stage {r.Stage} · hp {p.Body.Hp} · at {p.Body.At.X:0.0}/{p.Body.At.Y:0.0} · EP {d.Experience} · bestiary {d.Bestiary.Count} (at end {r.Bestiary}) · deaths {r.Deaths} · dmg {p.Body.Stats.Damage}");
        }
        for(int i=0;i<players.Length;i++)
        {
            var p=players[i];var r=route[i];var d=p.Data;
            Test(r.Done && r.Deaths==0 && p.Body.Alive && r.Bestiary>=4,"route and survival");
            Test(d.Bestiary[Kind.Willow].Kills>0 && d.Bestiary[Kind.Otter].Kills>0 && d.Bestiary[Kind.Moss].Kills>0 &&
                d.Bestiary[Kind.Root].Kills>0 && !Mastery.Missing(d,1) && d.Learned!=0,"encounters + level + field study");
            Test(p.Body.Stats.Damage>0,"contributing to hunt");
            if(players.Length>1)Test(d.Guild=="Schwalbennest" && p.Group>=0 && p.Posts.Count==2,"shared guild and party");
            if(classes.Contains(Kind.Iven))Test(d.Home==Stone.Town,"everyone came home");
        }
    }
    public static void Pack(bool verbose=false)
    {
        for(int i=0;i<Catalog.Available;i++)WalkParty(verbose,(Kind)i);
        WalkParty(verbose,Kind.Kael,Kind.Iven,Kind.Liora,Kind.Sera);
        WalkParty(verbose,Kind.Liora,Kind.Kael,Kind.Iven,Kind.Liora);
        WalkParty(verbose,Kind.Sera,Kind.Sera,Kind.Sera,Kind.Sera);
    }
}
