#nullable enable
using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    public const float CrossAngle=MathF.PI/6;
    public const int FeatherLife=204;
    public static bool Flanks(Field mark,V direction)=>mark.Kind==FieldKind.Feather &&
        direction.LengthSquared()>.0001f && V.Dot(mark.Move,V.Normalize(direction))<=.86602545f;
    public static int CrossBonus(Unit enemy)=>enemy.Player || enemy.Pet?26:52;

    public Field? Feather(Unit archer,Unit prey)
    {
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Feather && f.Owner==archer.Id && f.Target==prey.Id && f.Active(Now))return f;
        return null;
    }
    void PinFeather(Unit u,Unit v,V arriving,bool keen=false)
    {
        if(!Enemies(u,v))return;
        if(Feather(u,v) is Field prior)prior.End=Now;
        int life=FeatherLife+(keen?72:0);
        var f=Make(u,FieldKind.Feather,v.At,v.At,0,life,keen?1:0);
        // Move stores an incoming direction, not the archer's later position.
        f.Move=Normal(arriving,u.Face);f.Target=v.Id;
        Emit(Spark.Feather,u,v.At,f.Move,life,v.Id,Source(u));
    }
    Field? CrossingShot(Unit u,Unit v,Shot s)
    {
        var f=Feather(u,v);
        return f!=null && s.Start>f.Born && Flanks(f,s.Velocity)?f:null;
    }
    void Crosscut(Unit u,Unit v,Shot s,Field f)
    {
        f.End=Now;
        if(v.MarkedBy==u.Id)v.MarkEnd=0;
        // A piercing shot or a fan can score on every marked opponent.
        // Return cooldown and strength only once per volley.
        if(Now>=u.CrossReward)
        {
            u.CrossReward=Now+24;
            u.Timers[(int)Slot.E]=Math.Max(0,u.Timers[(int)Slot.E]-90);
            u.Timers[(int)Slot.Q]=Math.Max(0,u.Timers[(int)Slot.Q]-33);
            if(u.DrawFrom==0)u.Gauge=MathF.Min(72,u.Gauge+25);
            else GainDraw(u,25);
        }
        Emit(Spark.Crosscut,u,v.At,f.Move,CrossBonus(v),v.Id,s.Source);
        if(f.Power>0)
        {
            foreach(var other in Actors)
            {
                if(other==v || !Enemies(u,other) || V.DistanceSquared(v.At,other.At)>9 ||
                   !Ground.Visible(v.At,other.At) || Adventure && other.Wild && !other.InCombat(Now))continue;
                if(Hit(u,other,other.Player?17:33))
                    Emit(Spark.Chain,u,v.At,other.At-v.At,0,other.Id,s.Source);
            }
        }
    }
    void GainDraw(Unit u,float strength)
    {
        if(u.Gauge>=100 || u.Peak>0)return;
        u.Gauge=MathF.Min(100,u.Gauge+strength);
        if(u.Gauge==100)u.Peak=Now;
    }
}
