#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void SoloStone(Kind kind)
    {
        using var c=new Camp();
        var w=c.World;w.SeedProvince();
        var p=c.Add(kind,new(981,5));
        p.Data.Experience=0;
        var sky=new CloudWalk();int flight=0,steps=0;
        for(int i=1;i<5100 && !sky.Done;i++)
        {
            var command=sky.Decide(Wire.Inspect(w,p));
            w.Submit(p,new(command.Command with {Number=i},command.Request));
            if(command.Command.Move!=default)steps++;
            w.Step();
            if(w.Whale is {Launch:>0} voyage && w.Time>=voyage.Launch)flight++;
        }
        Test(sky.Done && sky.Winds>40 && steps>200 && flight==CloudSong.Ride,$"solo flight {kind} steps={steps} hold={sky.Winds} t={w.Time} pos={p.Body.At} n={w.Whale?.Notes}");
        Test(p.Data.Bestiary[Kind.Whale] is {Kills:1,Counters:3} && p.Data.Experience==Species.Get(Kind.Whale).XP &&
            p.Data.Memories.Contains("Wolkenlied") && w.Data.Stories.Single().Title=="Das Wolkenlied","three stones, one award");
        Test(!p.Body.Invulnerable && p.Body.Rooted<=w.Time && w.Whale==null,"restore control");
        Console.WriteLine($"CLOUD {kind} ticks={w.Time} walked={steps} sheltered={sky.Winds} flight={flight} notes=3");
    }
    static void WindAndStone()
    {
        using var c=new Camp();
        var w=c.World;
        var k=Identity();var p=c.Add(Kind.Liora,CloudSong.Stones[0],k);
        var below=c.Add(Kind.Iven,V.Zero);
        c.Act(below,Verb.Resonate);
        c.Act(p,Verb.Resonate,0,1);
        Test(w.Whale==null,"range and sequence");
        c.Act(p,Verb.Resonate);
        long id=w.Whale!.Id;
        c.Steps(50);
        c.Act(p,move:V.UnitX);
        Test(w.Whale is {Notes:0,Playing.Count:0},"movement cancels");
        c.Act(p,Verb.Resonate,id);
        c.Steps(CloudSong.Duration(1));
        Test(w.Whale!.Notes==1,"first stone");
        var helper=c.Add(Kind.Kael,CloudSong.Hollows[0]);
        int wait=(CloudSong.Interval+173-CloudSong.Phase(w.Time))%CloudSong.Interval;c.Steps(wait);
        var start=new V(997,-6);
        p.Body.At=start;
        var ride=new Playback();
        var frame=Wire.Read(Wire.Public(w,[]).Concat(Wire.Private(p)).ToArray());
        ride.Receive(frame);
        for(int i=0;i<9;i++)
        {
            ride.Step(new(Number:i+1,Move:default,Aim:default),false);
            c.Steps();
        }
        Test(start.X-p.Body.At.X>.8f && helper.Body.At==CloudSong.Hollows[0],"headwind off shelter");
        Test(V.Distance(frame.Me.At,p.Body.At)<.004f,"predicted pressure on plateau");
        helper.Body.At=p.Body.At=CloudSong.Stones[1];
        c.Act(p,Verb.Resonate,id,1);
        c.Steps(9);
        c.Act(helper,Verb.Resonate,id,1);
        var shot=Wire.Read(Wire.Public(w,[]).Concat(Wire.Private(p)).ToArray());
        Test(shot.People.Whale is {Players.Length:2} seen && seen.Due<w.Time+CloudSong.Duration(1) &&
            p.Group==helper.Group && p.Group<0,"a stranger can join and accelerate the second note");
        w.Leave(p);Test(w.Whale!.Playing.Count==1,"disconnected singer stops");
        c.Steps(111);Test(w.Whale.Notes==2,"stranger finishes second note");
        w.Save();
        var fresh=new Realm(c.Record);
        var l=fresh.Enter(k,"Liora",Kind.Liora);
        Test(fresh.Whale is {Notes:2,Playing.Count:0} && l.Data.Bestiary[Kind.Whale].Counters==1,"two notes after restart");
        p=w.Enter(k,"Liora",Kind.Liora);
        p.Body.At=helper.Body.At=CloudSong.Bank;
        c.Act(p,Verb.Resonate,id,2);c.Steps(105);
        Test(w.Whale.Launch>w.Time && w.Data.Stories.Single().Detail.Contains(helper.Data.Name),"last note after reconnect");
        Test(helper.Data.Bestiary[Kind.Whale].Kills==1 && p.Data.Bestiary[Kind.Whale].Kills==1 &&
            !below.Data.Memories.Contains("Wolkenlied"),"only contributors");
        c.Act(helper,Verb.Resonate,id,3);
        c.Act(helper,Verb.Resonate,id,4);
        Test(!helper.Body.Invulnerable && w.Whale.Riders.Count==0,"can decline after boarding");
        c.Act(p,Verb.Resonate,id,3);
        c.Steps(w.Whale.Launch-w.Time+2);
        V spot=p.Body.At;
        c.Act(p,move:V.UnitY);
        Test(spot==p.Body.At && p.Body.Invulnerable && !helper.Body.Invulnerable,"voluntary, temporary, frozen only for rider");
        c.Act(helper,Verb.Resonate,id,3);Test(w.Whale.Riders.Count==1,"departed");
        w.Leave(p);c.Steps(136);p=w.Enter(k,"Liora",Kind.Liora);
        var resume=Wire.Inspect(w,p).People.Whale;
        Test(resume!=null && resume.Riding(p.Body.Id) && resume.Flying(w.Time),"reconnect during flight");
        c.Steps(w.Whale.End-w.Time+2);
        Test(!p.Body.Invulnerable && !helper.Body.Invulnerable && w.Data.Stories.Count==1 && w.Whale==null,"both finish once");
        p.Body.At=CloudSong.Stones[0];c.Act(p,Verb.Resonate,id);
        Test(w.Whale==null,"late request discarded");
        c.Act(p,Verb.Resonate);c.Steps(CloudSong.Chorus+105);
        Test(w.Whale==null && p.Data.Bestiary[Kind.Whale].Kills==1,"abandoned melody expires");
        Console.WriteLine("CLOUD_RETURN_OK wind · shelter · duet · interruption · first two notes saved · rejoin · flight · cancel · expiry");
    }
    public static void CloudTests()
    {
        int initial=checks;
        for(int i=0;i<Catalog.Available;i++)SoloStone((Kind)i);
        WindAndStone();
        using var c=new Camp();
        Player[] spots=[c.Add(Kind.Liora,V.Zero),c.Add(Kind.Iven,Province.OnRoad(209)),c.Add(Kind.Sera,Province.OnRoad(638))];
        c.Steps(7500);
        Test(spots.All(p=>p.Data.Bestiary[Kind.Whale] is {Seen:1,Kills:0}),"migration seen in three places");
        Console.WriteLine($"OK  {checks-initial} cloud checks");
    }
}
