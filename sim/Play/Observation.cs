#nullable enable
using System;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Repeatable field-guide shot in a private, in-memory world. Inputs use the
// ordinary authority. This is also the fixed timing sample for dodge tests.
public sealed class Observation:IDisposable
{
    readonly Archive db=new(":memory:");
    public readonly Realm World;
    public readonly Player Rider;
    public readonly Unit Subject;
    public Unit Me=>Rider.Body;
    public int Now=>World.Time;
    public int Warned,Impact,FirstLoss;
    public string Stage="Ruhe";
    public int Limit=>Subject.Elite?1320:ValeHunts.Local(Subject.Kind)?905:Subject.Kind is Kind.Moth or Kind.Stag or Kind.Cairn or Kind.Ram or Kind.Newt?770:Subject.Kind==Kind.Root?694:500;
    public Observation(Kind kind,Kind hero=Kind.Kael)
    {
        World=new(db);
        var spot=Nest(kind);
        Subject=World.PlaceBeast(kind,spot);
        Subject.Face=new V(-.48f,.877f);
        Rider=World.Enter(Guid.NewGuid().ToString("N"),hero.ToString(),hero);
        Me.At=Me.Prev=spot+new V(-Species.Get(kind).Notice-2.7f,1.52f);
        if(kind==Kind.Stag)Me.At=Me.Prev=spot-new V(6.7f,0);
        if(!Province.Open(Me.At))Me.At=Me.Prev=spot+new V(0,Species.Get(kind).Notice+1.5f);
        Me.Face=Battle.Normal(spot-Me.At,V.UnitX);
        Rider.Hint="";Rider.HintEnd=0;
    }
    public static V Nest(Kind kind)=>kind switch {
        Kind.Moss=>new(52,1.35f),Kind.Otter=>new(41.8f,1.34f),Kind.Root=>new(105,-1.7f),
        Kind.Bumble=>new(-52,7),Kind.Boar=>new(-87,1),Kind.Crab=>new(52,-58),Kind.Heron=>new(-14,59),
        Kind.Newt=>Foundry.Nests[0],Kind.Founder=>Foundry.Anvil,
        Kind.Moth=>Province.OnRoad(213),Kind.Stag=>Province.Outcrops[0]+new V(9,0),
        Kind.Whale=>CloudSong.Bank,Kind.Iria=>Lake.Pool,
        Kind.Cairn=>Province.OnRoad(572,1.38f),Kind.Ram=>Province.OnRoad(655,-1.43f),
        Kind.Matriarch=>Province.OnRoad(926,.29f),Kind.Willow=>Province.Willow,_=>Province.OnRoad(280)
    };
    public void Next(bool evade=true,bool finish=true)
    {
        var t=Now+1;
        V move=default,aim=Subject.At;
        Slot key=Slot.None;
        bool attack=false;
        if(t>=97 && Subject.Alive)
        {
            if(Subject.Target<0 && Warned==0)
            {
                Stage="Annäherung";move=aim-Me.At;
            }
            else if(Impact==0)Stage="Aufmerksamkeit";
            else if(evade && World.Sim.Fields.Any(f=>f.Kind==FieldKind.Thorns && f.Owner==Subject.Id))
            {
                Stage="Durch die Lücke";
                V goal=Opening(World.Sim,Me.At);
                if(V.Distance(Me.At,goal)>.12f)move=goal-Me.At;
            }
            else if(evade && LocalWalk(t,ref move)){}
            else if(evade && HillWalk(t,ref move,ref key)){}
            else if(!Subject.Action.Ready && Subject.Action.Impact>=t)
            {
                Stage="Vorbereitung";
                if(t==Subject.Action.Impact-6 && evade)
                {
                    move=Battle.Side(Subject.Action.Direction);
                    key=Slot.Dodge;
                }
            }
            else if(finish)
            {
                Stage="Gegenangriff";
                if(V.Distance(Me.At,aim)>Me.Kit!.Reach-.29f)move=aim-Me.At;
                else if(World.Sim.ReadyAt(Me,Slot.Q,false,World.Sim.Next(Me,Slot.Q))<=t)key=Slot.Q;
                else attack=true;
            }
        }
        else if(!Subject.Alive)Stage="Niederlage";
        World.Submit(Rider,new(new(move,aim,key,attack,t,Subject.Id)));
        World.Step();
        if(Impact==0 && !Subject.Action.Ready){Warned=t;Impact=Subject.Action.Impact;}
        if(Me.Hp<Me.MaxHp && FirstLoss==0)FirstLoss=Now;
    }
    bool LocalWalk(int t,ref V move)
    {
        var a=Subject.Action;
        if(a.Ready || a.Impact<t)return false;
        int left=a.Impact-t;
        switch(Subject.Kind)
        {
            case Kind.Bumble:
                Stage="Hinter den Fächer";
                if(left<54 && ValeHunts.Contains(Subject.Kind,a,Me.At))move=Battle.Side(a.Direction)-a.Direction*.46f;
                else if(left<54)move=-a.Direction;
                break;
            case Kind.Boar:
                Stage="Die Kurve schneiden";
                if(t>a.Start+14 && left>17)move=-a.Direction-Battle.Side(a.Direction)*(a.Charge==0?1:a.Charge);
                break;
            case Kind.Crab:
                Stage="Zwischen die Scheren";
                var off=Battle.Side(a.Direction)*a.Charge;
                if(left<48 && V.Dot(off,Me.At-a.Origin)<ValeHunts.ClawGap)move=off;
                break;
            case Kind.Heron:
                bool second=ValeHunts.Echo(Subject);
                Stage=second?"Noch ein Licht":"Den Schnabel locken";
                if(left<29)move=Battle.Side(a.Direction)*(second?-1:1);
                break;
            default:return false;
        }
        return true;
    }

    bool HillWalk(int t,ref V move,ref Slot key)
    {
        var a=Subject.Action;
        var sim=World.Sim;
        if(Subject.Kind==Kind.Moth && sim.Owned(Subject,FieldKind.Pollen) is {} cloud)
        {
            var end=cloud.A+cloud.Move*(cloud.End-Math.Max(t,cloud.Start));
            if(Battle.LineDistance(Me.At,cloud.A,end)<cloud.Radius+.6f)
            {
                Stage="Quer zum Wind";move=Battle.Side(cloud.Move);
                if(t<cloud.Born+18)move=default;
                return true;
            }
        }
        if(Subject.Kind==Kind.Moth && a.Step==ActionStep.Warning && !a.Landed)
        {
            Stage="Quer zum Wind";return true;
        }
        if(Subject.Kind==Kind.Cairn && a.Step==ActionStep.Smash && !Battle.Exposed(Subject,Me.At))
        {
            Stage="In seinen Rücken";
            var target=Subject.At-a.Direction*1.41f;
            move=V.Dot(Me.At-Subject.At,a.Direction)>.18f
                ?Subject.At+Battle.Side(a.Direction)*1.59f-Me.At-a.Direction*.79f:target-Me.At;
            return true;
        }
        if(Subject.Kind==Kind.Matriarch && sim.Fields.Any(f=>f.Kind==FieldKind.Rockfall && V.Distance(Me.At,f.A)<f.Radius+.65f))
        {
            Stage="Geröll meiden";move=Battle.Side(Subject.Face);
            return true;
        }
        if(a.Ready || a.Impact<t)return false;
        if(Subject.Kind is Kind.Ram or Kind.Stag)
        {
            Stage=a.Charge>0?"Den Fels nutzen":a.Step==ActionStep.Follow?"Zweiter Anlauf":"Erster Anlauf";
            if(t>a.Start+19 && Battle.LineDistance(Me.At,a.Origin,a.Goal)<1.76f)move=Battle.Side(a.Direction);
            if(a.Step==ActionStep.Follow && t==a.Impact-6){move=Battle.Side(a.Direction);key=Slot.Dodge;}
            return true;
        }
        return false;
    }
    public static V Opening(Battle sim,V where)
    {
        // Each opening is bounded by the two short ends of a moving wall.
        Field? first=null;
        foreach(var f in sim.Fields)
        {
            if(f.Kind!=FieldKind.Thorns)continue;
            if(first==null){first=f;continue;}
            if(f.Owner!=first.Owner || f.Move!=first.Move){first=f;continue;}
            var across=Battle.Side(Battle.Normal(f.Move,V.UnitY));
            var opening=(first.A+f.A)/2;
            where+=across*V.Dot(opening-where,across);
            first=null;
        }
        return where;
    }
    public void Dispose()=>db.Dispose();
}
