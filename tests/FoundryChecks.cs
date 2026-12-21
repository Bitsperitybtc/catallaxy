using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    // A prepared party at the entrance. The four clients must form a group,
    // individually accept the lift and play the full encounter via loopback.
    public static void AtLift(string outDir)=>PrepareFour(outDir,k=>Province.Sluice+V.UnitY*(int)k*.736f);

    public static void AtMill(string outDir)=>PrepareFour(outDir,k=>k switch {
        Kind.Kael=>new(-8.1f,1.64f),Kind.Sera=>new(-4.3f,-1.7f),
        Kind.Liora=>new(-11.25f,-2.46f),_=>new(-4.8f,2.4f)},true);

    static void PrepareFour(string outDir,Func<Kind,V> at,bool mill=false)
    {
        var path=System.IO.Path.Combine(outDir,"scene.db");
        if(System.IO.File.Exists(path))throw new InvalidOperationException("Use an empty test directory");
        using var store=new Archive(path);
        var world=new Realm(store);
        for(int i=0;i<4;i++)
        {
            Kind k=(Kind)i;
            var ticket=Identity();
            var dir=System.IO.Path.Combine(outDir,"profiles",k.ToString(),"godot","app_userdata","Catallaxy","profiles");
            System.IO.Directory.CreateDirectory(dir);
            using var stream=new System.IO.FileStream(System.IO.Path.Combine(dir,"Test-"+k+".txt"),System.IO.FileMode.CreateNew);
            stream.Write(System.Text.Encoding.ASCII.GetBytes(ticket));
            var p=world.Enter(ticket,k.ToString(),k);
            p.Body.At=p.Body.Prev=at(k);
            if(!Province.Open(p.Body.At))throw new InvalidOperationException("Bad fixture position for "+k);
            if(mill && k==Kind.Kael){p.Body.Hp=73;p.Body.Contact=0;}
            p.Data.Build=p.Body.Build=Loadout.Template(i%3);
            p.Data.Experience=720;p.Data.WorldSkills=7;p.Data.Learned=63;
        }
        world.Save();
    }
    static bool CastBell(bool trace,params Kind[] roles)
    {
        using var c=new Camp();
        var w=c.World;
        var actors=roles.Select((k,i)=>c.Add(k,Province.Sluice+V.UnitY*i*.736f)).ToArray();
        var minds=actors.Select(p=>new BellRun(roles.Length)).ToArray();
        foreach(var p in actors)p.Body.Build=p.Data.Build=Loadout.Template((int)p.Body.Kind%3);
        if(trace)foreach(var m in minds)m.Log=Console.WriteLine;
        int tried=0,remaining=0,valves=0,pulses=0;
        bool clean=false;
        for(int tick=1;tick<=18000;tick++)
        {
            for(int i=0;i<actors.Length;i++)
            {
                var message=minds[i].Decide(Wire.Inspect(w,actors[i]));
                w.Submit(actors[i],new(message.Command with {Number=tick},message.Request));
            }
            w.Step();
            if(trace)foreach(var p in actors)
                if(p.Body.ScorchUntil==w.Time+38)Console.WriteLine($"   BURN {w.Time} {p.Body.At} {p.Body.Action.Slot}");
            if(w.Dungeon is {} f)
            {
                tried=f.Attempt;remaining=f.Founder.Hp;
                valves=Math.Max(valves,f.Count);pulses=f.Waves;
                clean=f.Clean;
            }
            if(tick%600==0 && trace)
                Console.WriteLine($" t={tick} {w.Dungeon?.Phase} turn={w.Dungeon?.TurnedBy} who={w.Dungeon?.ValveIndex} opened={valves} {string.Join(", ",actors.Select(a=>$"{a.Body.At} ({a.Body.Hp})"))} boss={remaining} {actors[0].Hint}");
            if(minds.All(x=>x.Done))break;
        }
        Console.WriteLine($"FOUNDRY {string.Join("+",roles)} t={w.Time} attempts={tried} HP={remaining} phases={minds[0].PhaseMask} vents={valves} waves={pulses} clean={clean} backstage={actors.All(p=>Province.Zone(p.Body.At)==Region.Pines)}");
        Test(minds.All(m=>m.Done && (m.PhaseMask&255)==255),"complete multi-phase dungeon");
        Test(actors.All(p=>p.Data.Bestiary[Kind.Founder].Kills==1 && Province.Zone(p.Body.At)==Region.Pines),"one entry and back");
        Test(w.Dungeon==null && valves==Foundry.Turns(roles.Length) && pulses>=3,"alternation and scaling");
        Test(tried==1 && w.Data.Stories.Count==1,"first try and one record");
        Test(actors.All(a=>a.Data.Best(Feat.Bronze)>0==(clean && actors.Length==1)),"no undeserved title");
        return clean;
    }
    static void Molten()
    {
        using var c=new Camp();
        var sim=c.World.Sim;
        var point=Foundry.Nests[0];
        var newt=c.World.PlaceBeast(Kind.Newt,point,true);
        var dry=new V(-17,193);var wet=new V(-17,190);
        var p=c.Add(Kind.Liora,wet);
        var q=c.Add(Kind.Kael,dry);
        sim.ForgePatch(newt,wet,.86f,182,70);
        sim.ForgePatch(newt,dry,.86f,182,70);
        sim.ForgePatch(newt,dry,.86f,182,70);
        c.Steps(1);
        Test(sim.Fields.Count(f=>f.Kind==FieldKind.Steam)==1 && p.Body.Hp==p.Body.MaxHp,"steam replaces embers");
        Test(q.Body.MaxHp-q.Body.Hp==70,"overlap does not multiply burn");
        c.Steps(37);
        Test(q.Body.MaxHp-q.Body.Hp==70,"burn interval");
        c.Steps(1);
        Test(q.Body.MaxHp-q.Body.Hp==140,"repeated heat");
        // A live animal must be able to lay a path across wet and dry rock.
        using var o=new Observation(Kind.Newt);
        while(o.Now<=o.Impact || o.Impact==0)
        {
            o.Next(false,false);
            if(o.Now>360)throw new Exception("no attack");
        }
        var wetPath=o.World.Sim.Fields.Count(f=>f.Kind==FieldKind.Steam);
        int hot=o.World.Sim.Fields.Count(f=>f.Kind==FieldKind.Flame);
        Console.WriteLine($"NEWT cue={o.Warned} strike={o.Impact} wet={wetPath} hot={hot} firstLoss={o.FirstLoss}");
        Test(wetPath>0 && hot>0,"one trail, two temperatures");

        using var room=new Camp();
        var boss=room.World.Sim.Spawn(Kind.Founder,20,Foundry.Anvil);
        var gap=room.Add(Kind.Sera,boss.At-V.UnitX*5);
        var hit=room.Add(Kind.Sera,boss.At+V.UnitX*5);
        room.World.Sim.BellWave(boss,-V.UnitX);
        room.Steps(64);
        Test(hit.Body.Hp==hit.Body.MaxHp && gap.Body.Hp==gap.Body.MaxHp,"players see the wave before contact");
        var local=new Playback();
        local.Receive(Wire.Read(Wire.Public(room.World,room.World.Sim.Events).Concat(Wire.Private(gap)).ToArray()));
        for(int i=0;i<2;i++)
        {
            local.Step(default,false);room.Steps();
            var predicted=local.Frame!.Sim.Fields.Single();
            var actual=room.World.Sim.Fields.Single();
            Test(predicted.Radius==actual.Radius && predicted.A==actual.A && predicted.B==actual.B,"wave prediction cannot rotate its opening");
        }
        room.Steps(126);
        Test(gap.Body.Hp==gap.Body.MaxHp && hit.Body.MaxHp-hit.Body.Hp==138,"safe angle and single ring hit");
    }
    static void BreakPour()
    {
        using var c=new Camp();
        var w=c.World;
        var id=Identity();
        var p=c.Add(Kind.Iven,Province.Sluice,id);
        var b=c.Add(Kind.Sera,Province.Sluice);
        long door=Province.Stop(Site.Lift).Preview;
        c.Act(p,Verb.Accept,door);
        Test(w.Dungeon==null,"cannot bypass lift preview");
        c.Act(p,Verb.Visit,door);c.Act(p,Verb.Decline,door);c.Act(p,Verb.Accept,door);
        Test(w.Dungeon==null,"cancel lift");
        var pilot=new BellRun();
        for(int i=1;i<=3600 && w.Dungeon?.Phase!=BellPhase.Cool;i++)
        {
            var move=pilot.Decide(Wire.Inspect(w,p));
            w.Submit(p,new(move.Command with {Number=p.Ack+1},move.Request));w.Step();
        }
        var f=w.Dungeon!;
        Test(f.Phase==BellPhase.Cool,"reached cooling");
        c.Act(b,Verb.Visit,door);
        Test(b.Preview==0,"a stranger stays outside");
        int life=f.Founder.Hp;
        Test(!w.Sim.Hit(p.Body,f.Founder,1000) && life==f.Founder.Hp,"valves gate damage");
        c.Act(p,Verb.Operate,f.Id,(int)Handle.Copper);
        Test(f.TurnedBy<0,"remote valve rejected");
        p.Body.At=Foundry.West;
        c.Act(p,Verb.Operate,f.Id,(int)Handle.Jade);
        Test(f.TurnedBy<0,"wrong valve");
        c.Act(p,Verb.Operate,f.Id,(int)Handle.Copper);
        Test(f.TurnedBy==p.Body.Id,"started");
        c.Act(p,move:V.UnitY);
        Test(f.TurnedBy<0 && f.Count==0,"movement interrupts");
        c.Act(p,Verb.Operate,f.Id,(int)Handle.Copper);
        c.Steps(6);
        w.Sim.Hit(f.Founder,p.Body,123);
        c.Steps();
        Test(f.TurnedBy<0 && f.Count==0,"damage interrupts");
        c.Act(p,Verb.Operate,f.Id,(int)Handle.Copper);c.Steps(40);
        Test(f.Count==1 && f.ValveIndex==1,"one turn counted");
        c.Act(p,Verb.Operate,f.Id,(int)Handle.Copper);c.Steps(40);
        Test(f.Count==1 && f.TurnedBy<0,"no double press");
        w.Leave(p);c.Steps(181);
        var back=w.Enter(id,"Iven",Kind.Iven);
        Test(w.Dungeon==f && f.Count==1 && p==back,"short disconnect stays in expedition");
        p.Body.At=Foundry.East;
        c.Act(p,Verb.Operate,f.Id,(int)Handle.Jade);
        c.Steps(39);
        Test(f.Phase==BellPhase.Strike,"second valve releases the core");
        w.Sim.Hit(p.Body,f.Founder,99999);
        c.Steps(1);
        Test(f.Founder.Alive && f.Phase==BellPhase.Storm && f.Founder.Invulnerable,"burst damage cannot skip the finale");
        w.Sim.Hit(f.Founder,p.Body,9999);
        c.Steps();
        Test(f.Phase==BellPhase.Wipe,"wipe");
        c.Act(p,Verb.Operate,f.Id,(int)Handle.Encore);
        Test(!p.Body.Alive,"short rest before retry");
        c.Steps(119);
        c.Act(p,Verb.Respawn);
        Test(f.Phase==BellPhase.Ready && p.Body.Alive && Foundry.AtGate(p.Body.At),"two-second restart at the threshold");
        var next=new BellRun();
        for(int i=0;i<6300 && !next.Done;i++)
        {
            var move=next.Decide(Wire.Inspect(w,p));
            w.Submit(p,new(move.Command with {Number=p.Ack+1},move.Request));w.Step();
        }
        Test(next.Done && w.Dungeon==null && f.Attempt==2 && p.Data.Bestiary[Kind.Founder].Kills==1,"finish on retry");
        w.Save();
        var fresh=new Realm(c.Record);
        Test(fresh.Data.Stories.Single().Title=="Versunkene Gießerei" &&
            fresh.Enter(id,"Iven",Kind.Iven).Data.Bestiary[Kind.Founder].Kills==1,"single result persisted");
        Console.WriteLine("RETRY_OK  consent · distance · interruption · one rotation · reconnect · wipe · retry · result");
    }
    public static void FurnaceTrials(string who="")
    {
        if(who!="")
        {
            if(who=="four")CastBell(true,Kind.Kael,Kind.Sera,Kind.Liora,Kind.Iven);
            else CastBell(true,Enum.Parse<Kind>(who));
            return;
        }
        int initial=checks;
        Molten();BreakPour();
        int clean=0;
        for(int i=0;i<Catalog.Available;i++)if(CastBell(false,(Kind)i))clean++;
        CastBell(false,Kind.Sera,Kind.Iven);
        CastBell(false,Kind.Kael,Kind.Kael,Kind.Liora);
        CastBell(false,Kind.Kael,Kind.Iven,Kind.Liora,Kind.Sera);
        Test(clean>=1,"at least one solo clean completion");
        Console.WriteLine($"OK  {checks-initial} furnace checks");
    }
}
