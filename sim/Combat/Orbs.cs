#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Every basic attack that lands leaves an orb with Thessa, in the element of
// her last spell. Click a target: a tap sends the oldest orb, holding the key
// sends all of them. The order in which she casts is the order that arrives.
// Whoever walks into them takes the front one, and she may drink them herself.
// Every orb is spent exactly once.
public sealed partial class Battle
{
    public static Element OrbAt(Unit u,int i)=>(Element)(u.OrbRow>>2*i&3);
    static bool Seeks(Shot s)=>s.Kind is ShotKind.Mote or ShotKind.Orb && s.Target>=0;
    static Slot OrbKey(Unit u)=>u.Build.Key(Art.Orbs);
    static bool Juggles(Unit u)=>OrbKey(u) is var key && key!=Slot.None && RankOf(u,key)>0;
    void Load(Unit u)=>Load(u,u.Attuned);
    void Load(Unit u,Element e)
    {
        if(u.OrbCount>=OrbLimit || !Juggles(u))return;
        u.OrbRow|=(ushort)((int)e<<2*u.OrbCount++);
        Emit(Spark.Orb,u,u.At,default,u.OrbCount,step:(int)e);
    }
    static Element Take(Unit u)
    {
        var e=OrbAt(u,0);
        u.OrbRow>>=2;u.OrbCount--;u.OrbFirst=(byte)((u.OrbFirst+1)%OrbLimit);
        return e;
    }
    // A click on somebody out of reach is remembered, so a leap or a gust can
    // finish it. Everything else about the cast has to be right already.
    bool Desire(Unit u,Order cmd)
    {
        if(Skilled(u,cmd.Cast)!=Art.Orbs || u.OrbCount==0 || RankOf(u,cmd.Cast)==0 || u.Gauge<Price(u,cmd.Cast) || u.Stunned>Now || OnSelf(u,cmd.Aim))return false;
        if(!Live(cmd.Selected,out var v) || !Enemies(u,v))v=Nearest(u,cmd.Aim,1.9f);
        if(v==null || Within(u,v,cmd.Cast) || V.Distance(u.At,v.At)>Description(u,cmd.Cast,ActionStep.First).Reach+WishRange ||
            v.Invisible>Now && v.Revealed<=Now)return false;
        u.WishTarget=v.Id;u.WishEnd=Now+WishTime;u.WishSlot=cmd.Cast;u.WishAll=cmd.Charge>=TapTime;
        Report(u,cmd,Now,Now,Outcome.Buffered);
        return true;
    }
    void Volley(Unit u,int target,bool all)
    {
        if(u.OrbCount==0)return;
        u.VolleyTarget=target;u.VolleyLeft=all?u.OrbCount:1;u.VolleyNext=Now;
        u.Encore=all && u.OrbCount==OrbLimit && u.Build.Rank(Art.Orbs)>=10?OrbAt(u,0):null;
        SendOrb(u);
    }
    void TendOrbs(Unit u)
    {
        if(u.OrbCount>0 && !Juggles(u)){u.OrbCount=0;u.OrbRow=0;}
        if(u.WishEnd>0)
        {
            var key=u.WishSlot;
            if(u.WishEnd<=Now || u.OrbCount==0 || u.Input.Edge==InputEdge.Stop || Skilled(u,key)!=Art.Orbs ||
                !Live(u.WishTarget,out var v) || !Enemies(u,v))u.WishEnd=0;
            else if(u.Stunned<=Now && u.Timers[(int)key]<=Now && u.Gauge>=Price(u,key) && Within(u,v,key))
            {
                u.WishEnd=0;u.Gauge-=Price(u,key);
                u.Timers[(int)key]=Now+Description(u,key,ActionStep.First).Rest+(u.WishAll?40:0);
                Volley(u,v.Id,u.WishAll);
            }
        }
        if(u.VolleyLeft>0){if(u.VolleyNext<=Now)SendOrb(u);return;}
        foreach(var v in Actors)
        {
            if(u.OrbCount==0)return;
            if(!Enemies(u,v) || v.Safe>Now || v.Brushed>Now || V.Distance(v.At,u.At)>BrushReach+v.Radius-.48f || !Ground.Visible(u.At,v.At))continue;
            v.Brushed=Now+BrushRest;
            Brush(u,v,Take(u));
        }
    }
    // The orbs circle as a guard. Even somebody unseen gives themselves away.
    void Brush(Unit u,Unit v,Element e)
    {
        V away=Normal(v.At-u.At,u.Face);
        if(v.Invisible>Now)v.Revealed=Math.Max(v.Revealed,Now+45);
        Emit(Spark.Orbhit,u,v.At,away,0,v.Id,OrbKey(u),(int)e);
        Wear(u,v,MagePower(u,Art.Orbs)*ElementBook.Skill(u.Build,e)*BrushForce);
        if(!v.Alive)return;
        switch(e)
        {
            case Element.Fire:Singe(u,v,60);break;
            case Element.Water:Soak(v);v.Slow=Math.Max(v.Slow,Now+40);break;
            case Element.Air:Push(u,v,Side(away)*(V.Dot(Side(away),v.LastMove)>=0?1.6f:-1.6f));break;
            default:Push(u,v,away*1.5f);break;
        }
    }
    // The pointer rests on her and on nobody closer to it.
    public bool OnSelf(Unit u,V aim)
    {
        float d=V.Distance(aim,u.At);
        return d<1.15f && (Nearest(u,aim,1.9f) is not {} v || V.Distance(aim,v.At)>d);
    }
    void Sip(Unit u,bool all)
    {
        u.VolleyLeft=0;
        for(int n=all?u.OrbCount:Math.Min((int)u.OrbCount,1);n>0;n--)
        {
            var e=Take(u);
            Emit(Spark.Sip,u,u.At,default,n,u.Id,step:(int)e);
            switch(e)
            {
                case Element.Fire:u.Eager=true;break;
                case Element.Water:Heal(u,u,(int)(u.MaxHp*SipHeal));break;
                case Element.Air:u.Quick=Math.Max(u.Quick,Now)+60;break;
                default:
                    if(u.Stones>0 && u.Stones<GirdLimit(u.Build.Rank(Art.Rock)))u.Stones++;
                    else Protect(u,u,(int)(u.MaxHp*SipShield),180);
                    break;
            }
        }
    }
    // Whatever cannot be sent stays with her.
    void SendOrb(Unit u)
    {
        if(u.OrbCount==0 || u.Stunned>Now || !Live(u.VolleyTarget,out var v) || !Enemies(u,v) || !Sight(u,v)){u.VolleyLeft=0;return;}
        V dir=Normal(v.At-u.At,u.Face);
        Cast(u,Take(u),v,u.At+dir*.6f,dir,1);
        u.VolleyNext=Now+VolleyGap;
        if(--u.VolleyLeft>0 || u.Encore is not {} again)return;
        u.Encore=null;Load(u,again);
    }
    Shot Cast(Unit u,Element e,Unit v,V from,V dir,float share)
    {
        float power=MagePower(u,Art.Orbs)*ElementBook.Skill(u.Build,e)*share;
        var s=Fire(u,ShotKind.Orb,from,dir,OrbSpeed,30,.42f,(int)power,cmdTarget:v.Id,slot:OrbKey(u));
        s.Bounces=(int)e;s.End=Now+90;
        return s;
    }
    bool OrbHit(Unit u,Unit v,Shot s)
    {
        var e=(Element)s.Bounces;
        V dir=Normal(s.Velocity,u.Face);
        bool wet=v.Wet>Now;
        u.Igniting=e==Element.Fire;
        bool landed=Spell(u,v,s.Power,false,s.At-s.Velocity);
        u.Igniting=false;
        if(!landed)return false;
        Emit(Spark.Orbhit,u,v.At,dir,(int)(s.Power),v.Id,step:(int)e);
        if(v.Alive)
        {
            // A small push each. Wind pushes far, stone also breaks a cast.
            // Push itself weakens every repeat.
            // Fire burns on, and the second gust on somebody soaked freezes.
            if(e==Element.Fire)Singe(u,v,180);
            if(e==Element.Air && Ripe(v) && v.ChillEnd>Now && v.Chill>=2)Rime(u,v);
            else if(e==Element.Air && wet)Chill(u,v,2,ChillTime);
            if(e==Element.Water)Soak(v);
            Push(u,v,dir*(e switch {Element.Air=>1.9f,Element.Earth=>1.3f,_=>.4f}),e==Element.Earth?14:0);
        }
        // Water conducts: from one wet body to the next.
        bool free=u.Build.Rank(Art.Orbs)>=7;
        if(s.Child || !wet && !free)return true;
        Unit? next=null;float near=OrbLeap;
        foreach(var w in Actors)
        {
            if(w==v || !Enemies(u,w) || !free && w.Wet<=Now || !Ground.Visible(v.At,w.At) || w.Invisible>Now && w.Revealed<=Now)continue;
            float d=V.Distance(w.At,v.At);
            if(d<near){near=d;next=w;}
        }
        if(next==null)return true;
        var leap=Cast(u,e,next,v.At,Normal(next.At-v.At,dir),.5f);
        leap.Child=true;leap.Seen.Add(v.Id);
        return true;
    }
    // Her own boulder in the way: fire bursts it, wind sets it rolling.
    bool Touches(Unit u,Shot s,V last)
    {
        var e=(Element)s.Bounces;
        if(e is not (Element.Fire or Element.Air))return false;
        foreach(var f in Fields)
        {
            if(f.Kind!=FieldKind.Boulder || f.Owner!=u.Id || !f.Active(Now) || f.Move!=default || LineDistance(f.A,last,s.At)>f.Radius)continue;
            V dir=Normal(s.Velocity,u.Face);
            if(e==Element.Fire)Burst(u,f,dir,0);else Shove(u,f,dir,14);
            return true;
        }
        return false;
    }
}
