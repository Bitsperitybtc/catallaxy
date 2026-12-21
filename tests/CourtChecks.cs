#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void Circuit(bool pair)
    {
        using var c=new Camp();
        var w=c.World;w.SeedProvince();
        var enter=Province.Stop(Site.Fort).At;
        var a=c.Add(Kind.Liora,enter);
        var b=pair?c.Add(Kind.Kael,enter+V.UnitY):null;
        var first=new CourtWalk(pair);var second=new CourtWalk(pair);
        bool test=false,bridge=false,mill=false;
        for(int i=1;i<=4800 && !(first.Done && (!pair || second.Done));i++)
        {
            void Walk(Player p,CourtWalk pilot)
            {
                var m=pilot.Decide(Wire.Inspect(w,p));
                w.Submit(p,new(m.Command with {Number=i},m.Request));
            }
            Walk(a,first);
            if(b!=null && i>59)Walk(b,second);
            w.Step();
            if(a.Body.At.Y>462)
            {
                var q=Citadel.Offset(a.Body.At);
                if(MathF.Abs(q.X-Citadel.Water)<1)
                {
                    if(q.Y<4)bridge=true;
                    else mill=true;
                }
                if(!test && first.Mark==6)
                {
                    w.Save();var again=new Realm(c.Record);
                    var ticket=w.Data.Heroes.Single(d=>d.Value.Name==a.Data.Name).Key;
                    Test(again.Enter(ticket,a.Data.Name,Kind.Liora).Body.At==a.Body.At,"peacetime save");
                    test=true;
                }
            }
        }
        Test(test && bridge && mill && first.Done && (b==null || second.Done),$"visit {pair} {first.Mark} {second.Mark} {a.Body.At} {a.Hint}");
        Test(a.Data.Memories.Contains(Province.Memory(Site.Weir)) && a.Body.At==enter && !a.InBattle,"found secret and outside");
        if(pair)Test(w.Data.Stories.Count==2 && w.Data.Stories.All(r=>r.Detail.Contains("Liora") && r.Detail.Contains("Kael")),"bells and mill");
        Console.WriteLine($"CITADEL people={(pair?2:1)} t={w.Time} secret=true stories={w.Data.Stories.Count} main-bridge=true weir=true return=true");
    }
    public static void CourtTests()
    {
        int initial=checks;
        foreach(int sign in new[]{-1,1})
        foreach(var access in new[]{Access.All,Access.Gate,Access.Locks,Access.None})
        {
            var q=new V(Citadel.Gate,sign*Citadel.Stream);
            bool open=(access&Access.Locks)!=0;
            Test(Citadel.Floor(q,access)==open && Citadel.Clear(q-new V(4,0),q+new V(4,0),access)==open,"side gate");
            Test(Citadel.Floor(new(Citadel.Gate,0),access)==((access&Access.Gate)!=0),"main gate");
            Test(!Citadel.Floor(new(Citadel.Water,sign*10),access),"no walking over water");
        }
        using(var room=new Camp())
        {
            var p=room.Add(Kind.Kael,Province.Stop(Site.Fort).At);
            long id=Province.Stop(Site.Fort).Preview;
            room.Act(p,Verb.Accept,id);
            Test(p.Body.At.Y<120,"no passage without preview");
            room.Act(p,Verb.Visit,id);room.Act(p,Verb.Decline);room.Act(p,Verb.Accept,id);
            Test(p.Body.At.Y<120,"decline");
            room.Act(p,Verb.Visit,id);p.Body.Contact=room.World.Time;room.Act(p,Verb.Accept,id);
            Test(p.Body.At.Y<120,"no passage in combat");
            room.Steps(306);room.Act(p,Verb.Visit,id);room.Act(p,Verb.Accept,id);
            var land=room.World.Terrain;
            land.Arena=WarMode.Bridge;
            Test(land.CanStand(p.Body.At) && !land.Visible(p.Body.At,War.Center),"separate exploration and battle");
            var gate=new V(Citadel.Gate,0);
            land.Arena=WarMode.Siege;
            Test(land.CanStand(Citadel.Peace+gate) && !land.CanStand(War.Center+gate),"independent siege gate");
            foreach(var p0 in CourtWalk.Route)
            {
                var at=Citadel.Peace+p0;
                var chart=Chart.Map(at,WarMode.Peace);
                var pos=chart.Plot(at);
                Test(chart.Valid(pos,at,land) && V.Distance(at,chart.Read(pos))<.001f,"accessible marker "+at);
            }
        }
        Circuit(false);Circuit(true);
        Console.WriteLine($"OK  {checks-initial} citadel checks");
    }
}
