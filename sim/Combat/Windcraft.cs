#nullable enable
using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    public const float CorrectionArc=MathF.PI/12;
    public const int FinalAim=27;
    public static bool CanReaim(Unit u,int tick)=>u.Kind==Kind.Liora && u.Stunned<=tick &&
        u.Action is {Slot:Slot.R,Step:ActionStep.First,Landed:false} a && a.Impact-tick>=FinalAim;
    public static V AngleAfterAdjustment(Unit u,V aim)=>TurnBy(u.Action.Direction,aim-u.Action.Origin,CorrectionArc);
    public const float FanAngle=.335f;
    public static V LurePoint(Field f,int tick)
        =>V.Lerp(f.A,f.B,Math.Clamp((tick-f.Born)/(float)(f.Power>0?111:61),0,1));

    bool Tailwind(Field f,Unit runner,V direction)=>f.Contains(runner.At) &&
        V.Dot(Normal(direction,default),Normal(f.B-f.A,default))>.24f && Ground.Visible(f.A,runner.At);
    public bool InTailwind(Unit runner,V direction)
    {
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Sightline && f.Active(Now) && Live(f.Owner,out var caster) &&
               (runner==caster || Ally(caster,runner)) && Tailwind(f,runner,direction))return true;
        return false;
    }
    bool DrawBeast(Unit beast,Unit prey)
    {
        // A bird can lead a pursuer away. It cannot attract a new pack,
        // steal another hunter's target or interrupt a committed attack.
        foreach(var f in Fields)
        {
            if(f.Owner!=prey.Id || f.Kind!=FieldKind.Footprints || !f.Active(Now) ||
               Now-f.Born>=(f.Power>0?84:34))continue;
            var point=LurePoint(f,Now);
            if(V.DistanceSquared(point,beast.At)>25 || V.DistanceSquared(point,beast.Home)>169 ||
               !Ground.Visible(beast.At,point))continue;
            if(f.Seen.Add(beast.Id))
                Emit(Spark.Lured,prey,beast.At,Normal(point-beast.At,beast.Face),0,beast.Id,f.Source);
            beast.Face=Normal(point-beast.At,beast.Face);
            if(beast.Rooted<=Now)beast.At=Ground.Path(beast,beast.At,Limit(beast.At,point,beast.Pace(Now)/Hz));
            return true;
        }
        return false;
    }

    V PushIntoSnare(Unit hunter,Unit target,V delta)
    {
        // The push is instantaneous. Stop on the first armed wire,
        // otherwise a narrow crossing between the two endpoints is lost.
        V best=delta;
        foreach(var f in Fields)
        {
            if(f.Owner!=hunter.Id || f.Kind is not (FieldKind.Trap or FieldKind.Tripwire) ||
               !f.Active(Now))continue;
            float bestGap=float.PositiveInfinity;
            V capture=default;
            for(int i=0;i<=24;i++)
            {
                V sample=best*(i/24f);
                float gap=LineDistance(target.At+sample,f.A,f.B);
                if(gap>f.Radius || gap>=bestGap)continue;
                capture=sample;bestGap=gap;
            }
            if(float.IsFinite(bestGap))best=capture;
        }
        return best;
    }
}
