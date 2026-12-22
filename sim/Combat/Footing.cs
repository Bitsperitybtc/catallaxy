#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Where feet may go. The land says what is solid, but spells raise walls,
// drop boulders and lay ice over water. Players and beasts share these rules.
public sealed partial class Battle
{
    public const float StoneGap=.3f;
    // The land alone, and ice where it carries somebody over water.
    public V Tread(Unit u,V from,V to)
    {
        var dest=Ground.Path(u,from,to);
        if(dest==to || !Ground.Deep(to) || !Frosted(to))return dest;
        u.OnIce=true;
        return to;
    }
    public bool Frosted(V at)
    {
        foreach(var f in Fields)if(f.Kind==FieldKind.Ice && f.Active(Now) && f.Contains(at))return true;
        return false;
    }
    // Only the caster and her friends keep their footing.
    public bool Slippery(Unit u)
    {
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Ice && f.Active(Now) && f.Contains(u.At) && Live(f.Owner,out var caster) && Enemies(caster,u))return true;
        return false;
    }
    static bool Bars(Field f)=>f.Kind==FieldKind.Cover && f.Power>0 || Rampart(f);
    // The raised thing that would stop this step, if any.
    public Field? Blocking(Unit u,V from,V to)
    {
        foreach(var f in Fields)
        {
            bool stone=f.Kind==FieldKind.Boulder;
            if(!stone && !Bars(f) || !f.Active(Now) || !Live(f.Owner,out var caster) || !Enemies(caster,u))continue;
            if(stone?f.Move==default && V.Distance(to,f.A)<f.Radius+StoneGap && V.DistanceSquared(to,f.A)<V.DistanceSquared(from,f.A):
                f.Kind==FieldKind.Cover?Crosses(f,from,to):Pierced(f,from,to))return f;
        }
        return null;
    }
    public V Walk(Unit u,V from,V to)
    {
        var dest=Tread(u,from,to);
        if(Blocking(u,from,dest) is not {} f)return dest;
        if(f.Kind!=FieldKind.Boulder)return Ground.Path(u,from,dest-f.Move*V.Dot(dest-from,f.Move));
        // Round things are walked around.
        var out_=Normal(from-f.A,-Normal(to-from,V.UnitX));
        return Ground.Path(u,from,dest-out_*V.Dot(dest-from,out_));
    }
    // Beasts look for the nearer end of a wall instead of running against it.
    void Stalk(Unit u,V step)
    {
        float pace=step.Length();
        if(pace<.0001f)return;
        V dir=step/pace;
        if(Blocking(u,u.At,u.At+dir*.6f) is {} f)
        {
            if(f.Kind==FieldKind.Boulder)
            {
                V away=Normal(u.At-f.A,-dir),around=Side(away);
                dir=V.Dot(around,dir)>=0?around:-around;
            }
            else
            {
                V end=V.DistanceSquared(u.At,f.A)<V.DistanceSquared(u.At,f.B)?f.A:f.B;
                dir=Normal(end+Normal(end-(f.A+f.B)*.5f,dir)*.8f-u.At,dir);
            }
        }
        u.At=Walk(u,u.At,u.At+Skid(u,dir*pace));
    }
    // On hostile ice the last step carries on and a new one only turns it slowly.
    const float Grip=.085f;
    public V Skid(Unit u,V step)
    {
        if(!Slippery(u))return u.Drift=step;
        return u.Drift+=(step-u.Drift)*Grip;
    }
    // The ice is gone below somebody: back to the nearest bank, wet.
    void Thaw(Unit u)
    {
        if(!u.OnIce)return;
        if(!Ground.Deep(u.At)){u.OnIce=false;return;}
        if(Frosted(u.At))return;
        u.OnIce=false;u.Wet=Math.Max(u.Wet,Now+WetTime);
        for(float r=.4f;r<9;r+=.4f)
            for(int k=0;k<20;k++)
            {
                var p=u.At+new V(Cos(Tau*k/20),Sin(Tau*k/20))*r;
                if(Ground.Deep(p) || Ground.Path(u,p,p+new V(.01f,0))==p)continue;
                u.At=p;return;
            }
    }
}
