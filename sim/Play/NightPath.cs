#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// One plan for companions and rivals. It looks for the hit that is still
// missing from the moon, for the wall that makes a throw land twice and for
// the moment in which a parry is worth more than a blow.
public static class NightPath
{
    public readonly record struct Prey(V At,V Soon,V Late,float Life,bool Held,int Id);
    // Where a throw towards the aim passes, bounces included.
    public static float Nearest(Battle sim,Unit u,V aim,V foe)
    {
        var spec=sim.Description(u,u.Build.Key(Art.Cut),ActionStep.First);
        V at=u.At,dir=Battle.Normal(aim-u.At,u.Face);
        float left=spec.Reach,best=float.MaxValue;
        for(int i=0;i<=Battle.Bounces(u.Build.Rank(Art.Cut)) && left>.3f;i++)
        {
            bool wall=sim.Surface(at,dir,left,out var end,out var normal);
            if(!wall)end=at+dir*left;
            best=Min(best,Battle.LineDistance(foe,at,end)+i*.05f);
            left-=V.Distance(at,end);
            if(!wall)break;
            at=end;dir-=2*V.Dot(dir,normal)*normal;left=Max(left,4);
        }
        return best;
    }
    // A blow is about to land on her and nothing else is in the way.
    static bool Threat(Battle sim,Unit u,Unit? foe)
    {
        int now=sim.Now;
        if(foe==null)return false;
        foreach(var s in sim.Shots)
            if(sim.At(s.Owner) is {} owner && sim.Enemies(u,owner) && s.Velocity!=default &&
                Battle.LineDistance(u.At,s.At,s.At+s.Velocity*9)<s.Radius+.35f)return true;
        var a=foe.Action;
        if(a.Ready || a.Landed || a.Slot==Slot.Dodge || a.Impact-now>9)return false;
        float reach=a.Slot==Slot.Basic && foe.Player?Battle.SwingReach(foe,now)+.6f:foe.Player?4.2f:3.6f;
        return V.Distance(u.At,foe.At)<reach || V.Distance(a.Goal,u.At)<1.6f;
    }
    public static Order? Next(Battle sim,Unit u,Prey foe,Func<Slot,bool> free)
    {
        int now=sim.Now;
        float range=V.Distance(u.At,foe.At),hp=u.Hp/(float)u.MaxHp;
        V axis=Battle.Normal(foe.At-u.At,u.Face),edge=Battle.Side(axis);
        bool air=Battle.Flying(u);
        bool Holds(Art art,out Slot slot)
        {
            slot=u.Build.Key(art);
            return slot!=Slot.None && u.Build.Rank(art)>0 && (free(slot) || air && u.Timers[(int)slot]<=now) && u.Gauge>=sim.Price(u,slot);
        }
        Order Cast(Slot slot,V at)=>new(default,at,slot,Selected:foe.Id);
        Order Keep(Slot slot,V at)=>new(default,at,Held:slot,Selected:foe.Id);
        float Reach(Slot slot)=>sim.Description(u,slot,ActionStep.First).Reach;
        bool feet=u.Rooted<=now;
        var body=sim.At(foe.Id);
        int phase=body==null?0:sim.Phase(u,body)?.Health??0;
        bool full=phase>=Battle.FullMoon,marked=body!=null && sim.Venom(u,body)!=null;
        if(!air && Threat(sim,u,body) && Holds(Art.Parry,out var parry))return Cast(parry,foe.At);
        // The fall ends it, or answers something that holds the opponent.
        if(feet && !air && Holds(Art.Rift,out var rift) && range<Reach(rift)+1.2f &&
            (foe.Life<Battle.Verdict(u,body,phase)+.16f || foe.Life<.45f && (foe.Held || phase>=2) || foe.Life<.65f && sim.Answering(u,foe.Late).Count>=2))return Cast(rift,foe.Late);
        // A full moon wants a blade at arm's length, now.
        if(full && range<=2.4f && !air)return null;
        // A key that is down: bend the throw, or set the mirror, then let go.
        if(u.Holding!=Slot.None)
        {
            bool ready=now-u.DrawFrom>=Battle.TapTime+1;
            return ready?Cast(u.Holding,foe.Soon):Keep(u.Holding,now==u.DrawFrom?u.Lead:foe.Soon);
        }
        var shade=sim.Shadow(u);
        if(shade!=null && feet && Holds(Art.Shade,out var swap))
        {
            float there=V.Distance(shade.A,foe.At);
            if(there<2.3f && range>there+1.4f || hp<.3f && there>range+2)return Cast(swap,foe.At);
        }
        if(Holds(Art.Cut,out var cut))
        {
            if(sim.Next(u,cut)==ActionStep.Follow)
            {
                foreach(var f in sim.Fields)
                    if(f.Kind==FieldKind.Moonblade && f.Owner==u.Id && f.Active(now) &&
                        (Battle.LineDistance(foe.Soon,f.A,u.At)<.75f || now-f.Born>70))return Cast(cut,foe.At);
            }
            else
            {
                if(Nearest(sim,u,foe.Soon,foe.Soon)<.6f)return Cast(cut,foe.Soon);
                for(int i=1;i<8;i++)
                {
                    var aim=u.At+Battle.Rotate(axis,Tau*i/8)*3;
                    if(range<5 && Nearest(sim,u,aim,foe.Soon)<.35f)return Cast(cut,aim);
                }
                // Behind cover. Around it the blade still gets there.
                float reach=Reach(cut);
                if(!air && range is >2.5f and <7)
                    foreach(float slant in new[]{.9f,-.9f})
                    {
                        var line=sim.Flight(u,u.At,Battle.Curve(u.At,foe.Soon,slant,reach),reach);
                        if(V.Distance(line[^1],foe.Soon)<.7f)return Keep(cut,u.At+Battle.Rotate(axis,slant)*4);
                    }
            }
        }
        if(shade==null && u.AltEnd<=now && range is >2.5f and <8.5f && Holds(Art.Shade,out var send))
            return range<3.6f && !air?Keep(send,foe.Soon):Cast(send,foe.At+axis*.9f+edge*(((now>>6)&1)==0?1.1f:-1.1f));
        if(range<5 && !marked && Holds(Art.Venom,out var venom))return Cast(venom,foe.At);
        if(range is >4 and <10 && u.Invisible<=now && Holds(Art.Veil,out var veil))return Cast(veil,foe.At);
        if(range<2.8f && !air && Holds(Art.Dance,out var dance))return Cast(dance,foe.At);
        if(body!=null && (body.Shield>40 || range<4.4f && body.LastCast!=Slot.None) && Holds(Art.Steal,out var steal) && range<Reach(steal))return Cast(steal,foe.At);
        if(hp<.55f && range<5 && Holds(Art.Dark,out var dark))return Cast(dark,Vector(u.At,foe.At));
        if(feet && !air && Holds(Art.Hook,out var hook))
        {
            if(hp<.25f && range<4)return Cast(hook,u.At-axis*8);
            if(range is >2.8f and <9.5f)
            {
                var way=sim.Stride(u,foe.Soon);
                if(way.Target==foe.Id)return Cast(hook,foe.Soon);
                // A blade or the shadow beside the opponent is the safest way in.
                foreach(var f in sim.Fields)
                    if(f.Owner==u.Id && f.Kind is FieldKind.Moonblade or FieldKind.Shadow && f.Active(now) && V.Distance(f.A,foe.Soon)<2.4f &&
                        sim.Stride(u,f.A).Grip is Battle.Snag.Blade or Battle.Snag.Shade)return Cast(hook,f.A);
                // Around the corner: a wall whose swing ends beside the opponent.
                for(int i=1;i<12;i++)
                {
                    var aim=u.At+Battle.Rotate(axis,Tau*i/12)*9;
                    var turn=sim.Stride(u,aim);
                    if(turn.Grip==Battle.Snag.Wall && V.Distance(turn.Stand,foe.At)<Battle.SwingLength(u.Build.Rank(Art.Hook))+1)return Cast(hook,aim);
                }
            }
        }
        // On the way to a wall a second press turns the exit towards the prey.
        var key=u.Build.Key(Art.Hook);var exit=hp<.25f?u.At-axis*4:foe.Soon;
        if(air && u.Action.Step==ActionStep.Swat && key!=Slot.None && V.Distance(u.LinkAt,sim.Exit(u,exit))>.6f)return Cast(key,exit);
        return air?new(default,exit):null;
    }
    static V Vector(V a,V b)=>(a+b)*.5f;
}
