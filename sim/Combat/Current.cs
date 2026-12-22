#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// What Thessa keeps around herself, and the spark that sets everything off.
public sealed partial class Battle
{
    // ------------------------------------------------------------------ ring
    void Gird(Unit u,float q,int rank)
    {
        u.Stones=(byte)(3+(int)Round(q*(GirdLimit(rank)-3)));u.StonesEnd=Now+GirdTime;
        Emit(Spark.Gird,u,u.At,u.Face,u.Stones);
    }
    // A stone gives itself for one shot. What is stronger than stone goes on.
    bool Shielded(Unit v,Unit source,Shot s)
    {
        if(v.Stones==0 || s.Chipped || v.Safe>Now || LineDistance(v.At,s.At-s.Velocity,s.At)>GirdReach+s.Radius)return false;
        int taken=Math.Min(s.Power,(int)GirdGuard(v.Build.Rank(Art.Rock)));
        v.Stones--;v.Stats.Absorbed+=taken;s.Power-=taken;s.Chipped=true;
        Emit(s.Power>0?Spark.Break:Spark.Guard,v,s.At,s.Velocity,taken,source.Id,OrRock(v));
        return s.Power<=0;
    }
    static Slot OrRock(Unit u)=>u.Build.Key(Art.Rock);
    void Sunder(Unit u,V dir)
    {
        int n=u.Stones;
        if(n==0)return;
        u.Stones=0;
        bool mud=Pool(u,u.At,0)!=null;
        Emit(Spark.Sunder,u,u.At,dir,n,step:mud?1:0);
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || V.Distance(v.At,u.At)>SunderReach+v.Radius || !Ground.Visible(u.At,v.At))continue;
            // In water it is mud: it holds on instead of throwing back.
            if(mud)Chill(u,v,3,120);else Push(u,v,Normal(v.At-u.At,dir)*SunderPush);
        }
        for(int i=0;i<n;i++)
        {
            V way=Rotate(dir,i*Tau/n);
            Fire(u,ShotKind.Magma,u.At+way*GirdReach,way,.38f,4.4f,.38f,(int)(MagePower(u,Art.Rock)*ShardForce),true,child:true,slot:OrRock(u));
        }
    }

    // ------------------------------------------------------------- lightning
    // One place the current can rest on: a figure, a boulder or a pool.
    public readonly record struct Node(int Unit,int Host,V At)
    {
        // Figures and fields share one list of places already visited.
        internal int Key=>Unit>=0?Unit:-1-Host;
    }
    public bool Soaked(Unit v)=>v.Wet>Now || Ground.Damp(v.At);
    static bool Conducts(Unit u,Field f)=>f.Owner==u.Id && (f.Kind==FieldKind.Boulder || f.Kind==FieldKind.Essence && f.Element==Element.Water);
    // An enemy under the pointer, or one of her own things.
    public Node? BoltTarget(Unit u,V aim,int selected,Slot slot)
    {
        if(OrbTarget(u,aim,-1,slot) is {} near)return new(near.Id,0,near.At);
        float reach=Description(u,slot,ActionStep.First).Reach;
        foreach(var f in Fields)
            if(Conducts(u,f) && f.Active(Now) && V.Distance(aim,f.A)<=f.Radius+.6f && V.Distance(u.At,f.A)<=reach+f.Radius && Ground.Visible(u.At,f.A))return new(-1,f.Id,f.A);
        if(u.Stones>0 && OnSelf(u,aim))return new(u.Id,0,u.At);
        return OrbTarget(u,aim,selected,slot) is {} v?new(v.Id,0,v.At):null;
    }
    void Strike(Unit u,int target,V at,float boost,bool crit)
    {
        int host=0;
        if(!Live(target,out var v))
        {
            foreach(var g in Fields)if(Conducts(u,g) && g.End>Now && V.Distance(g.A,at)<.8f)host=g.Id;
            if(host==0){Emit(Spark.Miss,u,at,u.Face);return;}
        }
        else if(v!=u && !Ground.Visible(u.At,v.At)){Emit(Spark.Miss,u,at,u.Face);return;}
        var f=Make(u,FieldKind.Current,u.At,u.At,.4f,900,(int)(MagePower(u,Art.Bolt)*boost));
        f.Critical=crit;f.Health=Leaps(u.Build.Rank(Art.Bolt));
        Leap(f,new(v?.Id??-1,host,at));
    }
    void Leap(Field f,Node to)
    {
        f.Target=to.Unit;f.Host=to.Host;f.B=f.A;f.Exposed=Now+LeapTicks;f.Seen.Add(to.Key);
    }
    V? Place(Field f)
    {
        if(f.Target>=0)return Live(f.Target,out var v)?v.At:null;
        foreach(var g in Fields)if(g.Id==f.Host && g.End>Now)return g.A;
        return null;
    }
    // The current goes to whatever conducts and lies closest to her pointer.
    // Also asked by the indicator.
    public Node? Onward(Unit u,Field f,V aim)
    {
        Node? best=null;float min=float.MaxValue;
        void Try(Node n,float reach)
        {
            if(f.Seen.Contains(n.Key) || V.Distance(n.At,f.A)>reach || !Ground.Visible(f.A,n.At))return;
            float d=V.DistanceSquared(n.At,aim);
            if(d<min){min=d;best=n;}
        }
        foreach(var v in Actors)
            if(v==u?u.Stones>0:Enemies(u,v) && Soaked(v) && v.Safe<=Now && !(v.Invisible>Now && v.Revealed<=Now))Try(new(v.Id,0,v.At),LeapReach);
        foreach(var g in Fields)if(Conducts(u,g) && g.Active(Now))Try(new(-1,g.Id,g.A),LeapReach+g.Radius);
        return best;
    }
    void Course(Unit u,Field f)
    {
        if(Place(f) is not {} at){f.End=Now;return;}
        int past=Now-f.Exposed;
        if(past<0){f.A=V.Lerp(f.B,at,1+past/(float)LeapTicks);return;}
        f.A=at;
        if(past==0){Touch(u,f);return;}
        if(past<StayTicks)return;
        if(f.Health<=0 || Onward(u,f,u.Pointer) is not {} next)
        {
            // Nowhere to go. It dies after one more breath.
            if(past>=2*StayTicks)f.End=Now;
            return;
        }
        f.Health--;Leap(f,next);
    }
    // Passing through hurts a little. The blow is the discharge.
    void Touch(Unit u,Field f)
    {
        Emit(Spark.Zap,u,f.A,f.A-f.B,u.Build.Rank(Art.Bolt),f.Target,f.Source,f.Seen.Count-1);
        if(f.Target==u.Id)
        {
            // Along the ring, once around her.
            foreach(var w in Actors)
                if(Enemies(u,w) && w.Safe<=Now && V.Distance(w.At,u.At)<=ShockRadius(false,true)+w.Radius){Spell(u,w,f.Power*PassForce,false,u.At);if(w.Alive)w.Slow=Math.Max(w.Slow,Now+36);}
        }
        else if(Live(f.Target,out var v) && Spell(u,v,f.Power*PassForce,false,f.B) && v.Alive)v.Slow=Math.Max(v.Slow,Now+30);
    }
    // The second press. It strikes exactly where the current is right now.
    void Discharge(Unit u,Field f)
    {
        bool rests=Now>=f.Exposed;int rank=u.Build.Rank(Art.Bolt);
        Field? host=null;
        if(rests && f.Target<0)foreach(var g in Fields)if(g.Id==f.Host)host=g;
        // The last charge splits off from ten on: the current runs once more.
        if(rank>=10 && !f.Flipped){f.Flipped=true;f.Health=Math.Max(f.Health,1);}else f.End=Now;
        if(host is {Kind:FieldKind.Essence})
        {
            var shock=Make(u,FieldKind.Shock,host.A,host.A,host.Radius,2,f.Power,ShockDelay);
            shock.Host=host.Id;shock.Critical=f.Critical;shock.Source=f.Source;
            return;
        }
        float radius=ShockRadius(host!=null,rests && f.Target==u.Id);
        Emit(Spark.Discharge,u,f.A,default,(int)(radius*100),f.Target,f.Source);
        Shock(u,f.A,radius,f.Power,f.Critical,rests?f.Target:-1,ShockHold,f.Source);
    }
    void Jolt(Unit u,Field f)
    {
        foreach(var g in Fields)if(g.Id==f.Host && g.End>Now)Spend(g);
        Emit(Spark.Discharge,u,f.A,default,(int)(f.Radius*100),-1,f.Source);
        Shock(u,f.A,f.Radius,f.Power,f.Critical,-1,PoolHold,f.Source);
    }
    void Shock(Unit u,V at,float radius,int power,bool crit,int core,int hold,Slot source)
    {
        int hits=0;
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || V.Distance(v.At,at)>radius+v.Radius-.48f)continue;
            bool wet=Soaked(v);
            if(!Spell(u,v,power*(core<0 || v.Id==core?1:SideForce),crit,at))continue;
            hits++;
            if(!v.Alive)continue;
            // Water is used up either way: freeze somebody or shock them.
            if(wet){Disable(u,v,hold);v.Wet=0;}else v.Slow=Math.Max(v.Slow,Now+36);
        }
        if(hits>1 && u.Build.Rank(Art.Bolt)>=7)Load(u,Element.Air);
    }
}
