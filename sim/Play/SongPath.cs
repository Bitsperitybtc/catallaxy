#nullable enable
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
internal static class SongPath
{
    // Called with a perceived target, never a future or hidden position.
    public static Order Direct(Unit u,int now,V target,V focus,V walk,bool cautious)
    {
        int pulse=Battle.NextPulse(u,now+1);
        V step=u.Build.C==4?walk:default;
        if(!Battle.StrongCue(u,now+1) || pulse-now>(cautious?16:21))return new(step,target);
        V goal=u.Build.B==4?target:Battle.Limit(focus,target,4.27f);
        return new(step,goal,Slot.R);
    }
    public static V Seed(V focus,V target)
    {
        V dir=target-focus;
        return focus+Battle.Normal(dir,default)*Min(.94f,dir.Length()*.5f);
    }

    public static bool Active(Battle sim,Unit u,int now)=>
        u.AltEnd>now+1 && sim.CanReturn(u) && sim.Owned(u,FieldKind.Resonance)!=null;

    public static bool Across(Battle sim,Unit u,V aim)=>
        sim.Owned(u,FieldKind.Resonance) is Field bell &&
        Battle.LineDistance(aim,bell.A,u.At)<Battle.BellWidth-.035f;

    public static V LineStep(Unit u,V from,V target,V fallback)
    {
        var dir=Battle.Normal(from-u.At,u.Face);
        float shift=V.Dot(target-u.At,Battle.Side(dir));
        if(Abs(shift)<.31f)return fallback;
        return Battle.Side(dir)*Sign(shift);
    }
}
