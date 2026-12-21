using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void CheckMoss()
    {
        foreach(bool dodge in new[]{true,false})
        {
            using var encounter=new Observation(Kind.Moss);
            var u=encounter.Me;var v=encounter.Subject;
            V locked=default;
            for(int i=1;i<=encounter.Limit;i++)
            {
                encounter.Next(dodge);
                if(encounter.Warned==i)locked=v.Action.Goal;
                if(i==88)Test(v.Action.Ready && v.Target<0 && encounter.Rider.Data.Bestiary[Kind.Moss].Seen==1,"observe while safe");
                if(encounter.Warned>0 && encounter.Impact>=i)
                {
                    Test(v.Action.Goal==locked,"no retarget");
                    if(i==encounter.Warned+18)
                    {
                        var world=encounter.World;
                        var bytes=Wire.Public(world,world.Sim.Events).Concat(Wire.Private(encounter.Rider)).ToArray();
                        var copy=Wire.Read(bytes).Sim.At(v.Id)!;
                        Test(copy.Action.Goal==locked && copy.Name==v.Name && copy.Hp==v.MaxHp,"creature wire format");
                    }
                }
            }
            var page=encounter.Rider.Data.Bestiary[Kind.Moss];
            Console.WriteLine($"Moss evade={dodge} cue={encounter.Warned} impact={encounter.Impact} firstHurt={encounter.FirstLoss} hp={u.Hp} kills={page.Kills} counters={page.Counters} left={v.Hp}");
            Test(encounter.Warned>0 && encounter.Impact-encounter.Warned==49,"fold cap before jumping");
            Test(dodge?encounter.FirstLoss==0 && page.Counters>=1:encounter.FirstLoss==encounter.Impact,"jump contact");
            Test(!v.Alive && page.Kills==1 && encounter.Rider.Data.Experience==22,"kill reward once");
        }
        using var shared=new Archive(":memory:");
        var realm=new Realm(shared);
        realm.SeedProvince();
        var a=realm.Enter(Identity(),"Rot",Kind.Kael);
        string name=Identity();
        var b=realm.Enter(name,"Blau",Kind.Iven);
        var solo=realm.Enter(Identity(),"Beobachter",Kind.Iven);
        var moss=realm.Fauna.First(x=>x.Kind==Kind.Moss);a.Body.At=b.Body.At=solo.Body.At=moss.At+V.UnitY*2;
        realm.Step();
        realm.Sim.Hit(a.Body,moss,moss.MaxHp-21);
        realm.Submit(b,new(new(default,moss.At,Slot.Q,Number:1)));
        for(int i=0;i<30;i++)realm.Step();
        Test(a.Data.Bestiary[Kind.Moss].Kills==1 && b.Data.Bestiary[Kind.Moss].Kills==1,"separate rewards");
        Test(solo.Data.Experience==0,"no reward for watching");
        var resume=new Realm(shared).Enter(name,"Blau",Kind.Iven);
        Test(resume.Data.Bestiary[Kind.Moss].Kills==1,"guide survives loading");
    }
    static void CheckOpenings()
    {
        foreach(var kind in new[]{Kind.Otter,Kind.Root,Kind.Willow})
        foreach(bool dodge in new[]{false,true})
        {
            using var run=new Observation(kind);
            int impacts=0,count=0;
            float walk=0;
            for(int t=0;t<run.Limit;t++)
            {
                var start=run.Me.At;
                run.Next(dodge);
                if(run.Subject.Action.Impact==run.Now)impacts++;
                if(run.Now-run.Warned>0 && run.Now<run.Impact)
                {
                    float change=V.Distance(start,run.Me.At);
                    if(kind!=Kind.Otter)Test(change<=run.Me.Speed/60+.001f,"opening reachable without dodge");
                    walk+=change;
                }
                count=Math.Max(count,run.World.Sim.Fields.Count);
            }
            Console.WriteLine($"{kind} evade={dodge} cue={run.Warned} impact={run.Impact} loss={run.FirstLoss} hp={run.Me.Hp} foe={run.Subject.Hp} walls={count} walked={walk:0.00} attacks={impacts}");
            Test(run.Warned>0 && impacts>0,"wild wind-up");
            Test(count==(kind==Kind.Willow?4:kind==Kind.Root?2:0),"root segments");
            Test(dodge?run.FirstLoss==0 || run.FirstLoss>run.Impact+84:run.FirstLoss>0,"dodge avoids the first attack");
        }
    }
    static void ReachableWall()
    {
        int tested=0;
        float most=0;
        foreach(float pace in new[]{4.8f,5.68f,6.05f})
        foreach(float radius in new[]{3.21f,5.66f,7.96f})
        for(int i=0;i<16;i++)
        {
            using var db=new Archive(":memory:");
            var world=new Realm(db);
            var boss=world.PlaceBeast(Kind.Willow,Province.Willow);
            var runner=world.Enter(Identity(),"Wegeprobe",Kind.Iven);
            var actor=runner.Body;
            actor.At=boss.Home+Battle.Rotate(V.UnitX,i*MathF.Tau/16)*radius;
            if(Province.Refuge(actor.At) || !Province.Open(actor.At))continue;
            actor.Speed=pace;
            var start=actor.At;
            int warned=0;
            for(int t=0;t<208;t++)
            {
                V input=default;
                if(world.Sim.Fields.Count==4)
                {
                    if(warned==0)warned=world.Time;
                    // Half a second of reaction time before starting to walk.
                    var goal=Observation.Opening(world.Sim,actor.At);
                    if(world.Time-warned>=30 && V.Distance(goal,actor.At)>.138f)input=goal-actor.At;
                }
                world.Submit(runner,new(new(input,default,Number:t+1)));
                world.Step();
            }
            Test(warned!=0 && actor.Hp==actor.MaxHp && actor.Rooted==0,$"escape from {i} angle, speed {pace}, range {radius} · {start} -> {actor.At}");
            tested++;most=Math.Max(most,V.Distance(start,actor.At));
        }
        Console.WriteLine($"Root maze: {tested} starting positions and walk speeds, 30 ticks reaction time, no dodge, max {most:0.00} m");
        Test(tested>=122,"checked enough parts of the arena");
    }
    public static void NatureChecks()
    {
        int initial=checks;
        CheckMoss();CheckOpenings();ReachableWall();
        Console.WriteLine($"OK  {checks-initial} wildlife checks");
    }
}
