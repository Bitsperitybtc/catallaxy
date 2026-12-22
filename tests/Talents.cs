#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    // One behavioral observation for each threshold. The two runs share
    // scenario, buttons and timing. Only the last spent point differs.
    static bool ObserveNode(Kind kind,Loadout sheet,int node)
    {
        switch(kind)
        {
            case Kind.Liora:return BowNode(sheet,node);
            case Kind.Sera:return SongNode(sheet,node);
            case Kind.Kael:return SwordNode(sheet,node);
            case Kind.Iven:return RuneNode(sheet,node);
        }
        throw new ArgumentOutOfRangeException(nameof(kind));
    }

    static void CheckMastery(Kind kind)
    {
        using var db=new Archive(":memory:");
        var world=new Realm(db);
        string id=Identity();var p=world.Enter(id,kind.ToString(),kind);
        void Change(Loadout kit)
        {
            world.Submit(p,new(new(default,default,Number:p.Ack+1),new(Verb.Build,Build:kit)));world.Step();
        }
        var empty=new Loadout(0,0,0,0,1);
        for(int level=1;level<=8;level++)
        {
            p.Data.Experience=Progress.Steps[level-1];
            Test(p.Rank==level && p.Data.Budget==level-1,"rank and budget");
            for(int path=0;path<3;path++)
            {
                var wanted=Mastery.Suggest(path,level-1);
                Test(wanted.Points==level-1 && wanted.Valid(level-1) && (level<8 || wanted==Loadout.Template(path)),
                    "growing preset");
                if(level>1)Test(Mastery.CanLearn(new(){Experience=p.Data.Experience},wanted,out int mask) &&
                    mask==(3<<(2*path)),"valid starter");
            }
            if(level>2 && level<=6)Change(empty with {First=0,Second=(byte)(level-1)});
            Change(Mastery.Suggest(0,level-1));
            Test(p.Body.Build==Mastery.Suggest(0,level-1) && p.Data.Learned==(1<<Mastery.Capacity(level))-1,"rank progression "+level);
            var prior=p.Body.Build;
            Change(level==8?new Loadout(4,4,0,0,1):Mastery.Suggest(0,level));
            Test(p.Body.Build==prior,"over budget refused");
        }
        foreach(var kit in new[]{Loadout.Template(0),Loadout.Template(1),Loadout.Template(2),new Loadout(2,2,3,1,5)})
        {
            Change(kit);
            Test(p.Body.Build==kit && p.Data.Versus==Loadout.Template(0),"PvE preset and custom independent");
        }
        for(int path=0;path<3;path++)
        for(int node=1;node<=4;node++)
        {
            var active=empty.Spend(path,node);
            Change(active);Test(p.Body.Build==active,"unlock "+active);
            var recovered=new Realm(db).Enter(id,kind.ToString(),kind);
            Test(recovered.Body.Build==active && recovered.Data.Learned==63,"persist node "+active);
            var refund=active.Spend(path,-1);Change(refund);
            Test(p.Body.Build==refund && refund.Points==node-1,"refund "+active);
            var unchanged=p.Body.Build;
            p.Body.At=verge;Change(active);p.Body.At=V.Zero;
            Test(p.Body.Build==unchanged,"change away from refuge refused");
        }
        for(byte a=0;a<=5;a++)
        for(byte b=0;b<=5;b++)
        for(byte c=0;c<=5;c++)
        {
            var k=empty with {A=a,B=b,C=c};
            bool valid=a<=4 && b<=4 && c<=4 && a+b+c<=7;
            Test(Mastery.CanLearn(p.Data,k,out _)==valid,"all boundaries "+k);
        }
    }

    // The later kits already have scenario sweeps through ranks 0 to 4.
    // Count only observations from the adjacent levels, not a rank 0 vs 4 check.
    static readonly byte[,] observations=new byte[8,12];
    static void Observed(Unit hero,int node,bool seen)
    {
        int level=hero.Build[node/4],required=node%4+1;
        if(level!=required && level!=required-1)return;
        Test(seen==(level==required),$"{hero.Kind} effect {node} at rank {level}");
        observations[(int)hero.Kind,node]|=(byte)(seen?2:1);
    }
    public static void TalentNodes(bool verbose=false)
    {
        int initial=checks,count=0;
        var errors=new List<string>();
        Array.Clear(observations);
        Flank();Retinue();
        for(int i=0;i<Catalog.Available;i++)
        {
            var kind=(Kind)i;var hero=Catalog.Get(kind);
            if(Catalog.Sheeted(kind))continue;
            CheckMastery(kind);
            for(int j=0;j<12;j++)
            {
                int path=j/4,rank=j%4+1;
                var before=new Loadout(0,0,0,0,1).Spend(path,rank-1);
                var after=before.Spend(path,1);
                var branch=hero.Paths[path];
                Test(Catalog.Prior(kind,path,rank).Length>12 && branch.Steps[rank-1].Length>10,"comparison text");
                string description=$"{kind}  {branch.Name} {rank}   {branch.Steps[rank-1]}";
                try
                {
                    bool swept=kind>=Kind.Orren;
                    bool old=swept?(observations[i,j]&1)==0:ObserveNode(kind,before,j);
                    bool now=swept?(observations[i,j]&2)>0:ObserveNode(kind,after,j);
                    if(old || !now)errors.Add($"CHECK {description}   {old} -> {now}");
                    else if(verbose)Console.WriteLine($"PASS  {description}   {old} -> {now}");
                    count++;
                }
                catch(Exception e){errors.Add($"ERROR {description}   {e.Message}");}
            }
        }
        foreach(string error in errors)Console.WriteLine(error);
        Test(errors.Count==0 && count==12*Enumerable.Range(0,Catalog.Available).Count(i=>!Catalog.Sheeted((Kind)i)),"differential checks "+count+" errors="+errors.Count);
        Console.WriteLine($"OK  {count} talent thresholds on either side · {checks-initial} mastery assertions");
    }

    static bool SwordNode(Loadout sheet,int node)
    {
        var t=new Trial(Kind.Kael,sheet,node>=8?7:2);
        var u=t.Hero;var v=t.Victim;
        if(node is 0 or 1 or 3)
        {
            t.Press(Slot.Q);t.Time(21);
            if(node==0)return v.MarkEnd>t.Sim.Now;
            t.Press(Slot.Q);
            if(node==1)
            {
                t.Time(33);
                bool still=u.At.Y==0;
                for(int i=0;i<8;i++){u.Input=new(-V.UnitY,v.At);t.Wait(1);}
                return still && u.At.Y< -1.6f && v.MarkEnd==0;
            }
            t.Time(42);
            t.Press(Slot.Q);t.Time(65);t.Press(Slot.Q);
            return u.Action.Step==ActionStep.Follow && v.Stunned<=t.Sim.Now;
        }
        if(node==2)
        {
            u.Window=14;u.Combo=1;t.Press(Slot.W);t.Sim.Hit(v,u,100);
            return u.Window>100;
        }
        if(node<8)
        {
            var ally=t.Sim.Spawn(Kind.Iven,1,new(-2,node==7?1.9f:.7f));
            if(node==6){t.Press(Slot.E,ally.At,ally.Id);t.Wait(16);return u.Link==ally.Id && u.LinkEnd>0;}
            t.Press(Slot.W);
            if(node==4)return !t.Sim.Push(v,u,new(1,0));
            return !t.Sim.Hit(v,ally,88) && (node==5 || u.Action.Step!=ActionStep.Counter);
        }
        if(node is 9 or 10)
        {
            t.Press(Slot.E,new(-8,-5));t.Wait(29);
            if(node==9)return u.LinkEnd>t.Sim.Now && u.LinkAt==new V(-8,-5);
            t.Press(Slot.E);t.Wait(3);
            u.Input=new(Battle.Side(u.Face),default);t.Sim.Advance();
            return u.Action.Ready && u.At.Length()<4;
        }
        t.Press(Slot.E);t.Wait(25);
        if(node==8)return v.Revealed>t.Sim.Now;
        t.Press(Slot.E);t.Wait(11);return v.At.X>7;
    }

    static bool RuneNode(Loadout sheet,int node)
    {
        var t=new Trial(Kind.Iven,sheet,node is 0 or 1?8:5);
        var u=t.Hero;var v=t.Victim;
        if(node is 0 or 1)
        {
            t.Rune(new(2,0));t.Rune(new(5,node==0?3:0));t.Press(Slot.Q);t.Wait(22);
            if(node==0)return t.Sim.Shots.Any(x=>x.Velocity.Y>.1f || x.At.Y>.1f);
            return t.Sim.Shots.Any(x=>x.Bounces==2 && x.Power>=135) || v.Hp<2870;
        }
        if(node is 4 or 5 or 9 or 10)
        {
            var first=t.Rune(node==4?new(3.55f,0):node==10?new(5,0):new(2,0));
            if(node==4)return v.Slow==first.Born+24;
            if(node==10)return v.Revealed>t.Sim.Now;
            int expiry=first.End;t.Press(Slot.Q);t.Wait(19);
            return node==5?first.A.X>2.8f:first.End>expiry;
        }
        t.Rune(new(2,0));t.Rune(new(8,0));
        if(node is 2 or 6 or 8)
        {
            var ally=t.Sim.Spawn(Kind.Kael,1,new(4,0));
            t.Press(Slot.E);t.Wait(18);
            if(node==6)return v.At.Y>1.5f;
            if(node==8)return ally.Shield==63;
            t.Wait(8);t.Press(Slot.E,new(2,6));t.Wait(10);
            return t.Sim.Owned(u,FieldKind.Rune,1)!.A.Y>5;
        }
        t.Press(Slot.R);t.Wait(48);
        return node switch {
            3=>t.Sim.Owned(u,FieldKind.Convergence) is {Power:305},
            7=>t.Sim.Owned(u,FieldKind.Surge)!=null,
            11=>t.Sim.Owned(u,FieldKind.Dome) is {Health:>0},
            _=>false
        };
    }
}
