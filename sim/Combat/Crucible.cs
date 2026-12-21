#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    public Action<Unit>? Burned;
    public const float HarmonicSpan=.708f;
    public const float HarmonicWidth=.64f;
    public static bool ThroughGap(Field f,V at)=>V.Dot(Normal(at-f.A,V.UnitX),f.B)>Cos(HarmonicSpan);
    public static bool BellDanger(Field f,V at)=>Abs(V.Distance(at,f.A)-f.Radius)<=HarmonicWidth && !ThroughGap(f,at);
    public static bool Coals(Field f,V at)=>f.Contains(at) && !Foundry.Wet(at);

    public void BellWave(Unit u,V opening,int strength=138)
    {
        const int warning=64;
        var dir=Normal(opening,V.UnitX);
        u.Face=dir;
        u.Action=new() {Start=Now,Slot=Slot.R,Step=ActionStep.Warning,Origin=u.At,Goal=u.At,To=u.At,
            Direction=dir,Impact=Now+warning,End=Now+warning+28,Target=-1};
        var f=Make(u,FieldKind.Harmonic,u.At,dir,.64f,147,strength,warning);
        f.Move=new(.112f,0);
        Emit(Spark.Windup,u,u.At,dir);
    }
    public void Hammer(Unit u,Unit victim)
    {
        var dir=Normal(victim.At-u.At,u.Face);
        u.Face=dir;
        u.Action=new(){Start=Now,Slot=Slot.Q,Step=ActionStep.Smash,Direction=dir,Origin=u.At,Goal=victim.At,
            To=u.At,Impact=Now+54,End=Now+88,Target=victim.Id};
        Emit(Spark.Windup,u,victim.At,dir);
    }
    void HammerHit(Unit u)
    {
        var a=u.Action;
        Emit(Spark.Burst,u,a.Goal,a.Direction);
        if(a.Slot==Slot.R)return;
        ForgePatch(u,a.Goal,Species.Get(u.Kind).Area,173,84,138);
    }

    public void ForgePatch(Unit u,V at,float size,int duration,int strength,int impact=0)
    {
        bool wet=Foundry.Wet(at);
        var f=Make(u,wet?FieldKind.Steam:FieldKind.Flame,at,at,size,wet?48:duration,strength);
        f.Health=impact;
    }
    void ScatterEmbers(Unit u)
    {
        var a=u.Action;
        // The channel is an actual safe lane, even at the edge of a hot
        // patch. Overlapping footprints share one burn interval per player.
        int n=(int)Ceiling(V.Distance(a.Origin,u.At)/.54f);
        for(int i=0;i<=n;i++)
            ForgePatch(u,V.Lerp(a.Origin,u.At,i/(float)Math.Max(1,n)),.86f,183,66);
        Emit(Spark.Burst,u,u.At,a.Direction);
    }
    bool FoundryEffect(Unit u,Field f)
    {
        if(f.Kind==FieldKind.Steam)return true;
        if(f.Kind==FieldKind.Harmonic)f.Radius+=f.Move.X;
        else if(f.Kind!=FieldKind.Flame)return false;
        foreach(var v in Actors)
        {
            if(!Enemies(u,v))continue;
            if(f.Kind==FieldKind.Harmonic)
            {
                if(BellDanger(f,v.At) && f.Seen.Add(v.Id) && Hit(u,v,f.Power))v.Slow=Now+34;
            }
            else if(Coals(f,v.At) && v.ScorchUntil<=Now)
            {
                int damage=f.Born==Now && f.Health>0?f.Health:f.Power;
                if(Hit(u,v,damage))
                {
                    v.ScorchUntil=Now+38;
                    Burned?.Invoke(v);
                }
            }
        }
        return true;
    }
}
