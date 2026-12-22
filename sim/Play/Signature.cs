#nullable enable
using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Two takes of the same exchange. Liora shoots the needle either before the
// wind-up or during the cast. The partner in Sera's take starts wounded.
public sealed class Signature
{
    public readonly Battle Sim=new(){Training=true};
    public readonly Unit Hero,Archer;
    public readonly Unit? Patient;
    public const int Cast=236,End=449;
    public readonly int Shot;
    public readonly bool Counter,Screen;
    public int Interrupted {get;private set;}
    public int Released {get;private set;}
    public int Contacts {get;private set;}
    public int Planned=>Hero.Kit!.Skills[3].Impact+Cast;
    static readonly V forward=V.Normalize(new V(.965f,.328f));
    static readonly V flank=Battle.Side(forward);

    public Signature(Kind hero,bool counter,bool screen=false)
    {
        Counter=counter;Screen=screen;
        var build=new Loadout(3,2,2,0,1);
        Hero=Sim.Spawn(hero,1,default,build);
        float gap=Hero.Kit!.Reach>4?5.4f:2.16f;
        Archer=Sim.Spawn(Kind.Liora,2,forward*(gap*.56f),build);
        Archer.Name="Liora";Archer.Face=-forward;
        Hero.At=Hero.Prev=Archer.At-forward*(gap+28*Hero.Kit.Speed/Battle.Hz);
        Hero.Face=forward;
        if(hero==Kind.Kael)Hero.Gauge=100;
        if(hero==Kind.Sera)
        {
            Patient=Sim.Spawn(Kind.Kael,1,Archer.At-forward*4.02f+flank*2.52f);
            Hero.Hp=630;Patient.Hp=330;
        }
        // This is a fixed demonstration, not a reaction-time measurement.
        // Kael's very brief channel requires a pre-emptive shot.
        int flight=5+(int)MathF.Max(1,MathF.Ceiling((gap-.77f)/.69f))-1;
        Shot=counter?Cast+(hero switch {
            Kind.Sera=>64,Kind.Fenna=>6,Kind.Nyra=>Battle.LeapTime+3,_=>Hero.Kit.Skills[3].Impact/2
        })-flight:Cast-42;
    }

    Order Lead(int t)
    {
        var aim=Archer.At;
        Slot key=Slot.None;
        V move=default;
        if(t is >=7 and <35)move=forward;
        if(t==Cast)key=Slot.R;
        if(Hero.Kind==Kind.Iven && t is 124 or 181)
        {
            key=Slot.W;
            aim+=forward*(t==124?-3.24f:2.8f);
        }
        if(Hero.Kind==Kind.Nyra && t==132){key=Slot.W;aim+=flank*2.26f;}
        if(Hero.Kind==Kind.Thessa && t is 128 or 172){key=t==128?Slot.W:Slot.E;aim+=t==128?flank*1.4f:-flank*2.6f;}
        if(Hero.Kind==Kind.Tamo && t==132){key=Slot.W;aim=Hero.At+flank*2.73f+forward*1.25f;}
        if(Hero.Kind==Kind.Fenna)
        {
            if(Screen && t==136){key=Slot.W;aim+=flank*3.1f;}
            if(!Screen && t==162)key=Slot.D;
        }
        if(Hero.Kind==Kind.Sera && t==145){key=Slot.E;aim=Hero.At+flank*1.19f;}
        if(Hero.Kind==Kind.Orren && t is >=287 and <321)move=flank;
        if(Hero.Kind==Kind.Kael && t is 263 or 292 or 319)key=Slot.Q;
        if(t==386)key=Slot.Q;
        if(t==424){key=Slot.Dodge;move=-flank;}
        return new(move,aim,key,Attack:t is 49 or 91,Number:t,Selected:Archer.Id);
    }

    public void Next(Order? intervention=null)
    {
        int n=Sim.Now+1;
        Hero.Input=Lead(n);
        Archer.Input=intervention??new(default,Hero.At,n==Shot?Slot.F:Slot.None,
            Attack:n==73,Number:n,Selected:Hero.Id);
        Sim.Advance();
        foreach(var e in Sim.Events)
        {
            if(e.Spark==Spark.Break && e.Target==Hero.Id && e.Actor==Archer.Id)Interrupted=n;
            if(e.Spark==Spark.Contact && e.Actor==Hero.Id && e.Target==Archer.Id)Contacts++;
        }
        if(Hero.Action.Slot==Slot.R && Hero.Action.Landed && Released==0)Released=n;
    }
}
