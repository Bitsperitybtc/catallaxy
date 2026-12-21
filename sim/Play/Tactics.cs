#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Used by visible allies and opponents. Decisions are ordinary player orders.
// Recovery, range, incapacitation, evasion and loadouts remain simulation rules.
public static partial class Tactics
{
    static readonly Slot[] Techniques=[Slot.D,Slot.F];
    static bool Ready(Unit u,Slot slot,int t)=>u.Timers[(int)slot]<=t+1;
    public static Order Fight(Battle sim,Unit u,Unit opponent,int variant=0,bool skilled=true,int learned=63)
    {
        int now=sim.Now;
        bool Equipped(Slot key)=>(learned&(1<<u.Build.Technique(key)))!=0;
        V aim=opponent.At;
        float range=V.Distance(u.At,aim);
        V dir=Battle.Normal(aim-u.At,u.Face);
        Order Cast(Slot key,V? goal=null,V motion=default,int charge=0)=>
            new(motion,goal??aim,key,Selected:opponent.Id,Charge:charge);
        if(skilled && u.Kind==Kind.Kael && SwordPath.Landing(u,now,aim+opponent.Velocity*6) is Order rush)return rush;
        if(skilled && u.Kind==Kind.Liora && !opponent.Player && u.Stunned<=now)
        {
            var lead=aim+opponent.Velocity*Min(15,range*1.76f);
            if(WindPath.Release(u,now,lead) is Order release)return release;
            if(u.DrawFrom>0 && u.Gauge is >=70 and <87 && range<8.2f &&
                u.Rooted<=now && Ready(u,Slot.E,now) && sim.Feather(u,opponent) is Field mark &&
                !Battle.Flanks(mark,dir) && WindPath.Cross(sim,u,mark.Move,lead,Battle.Side(dir),out var launch))
                return new(launch,lead,Slot.E,Selected:opponent.Id,Drawing:true);
        }
        if(skilled && u.Stunned<=now && u.Action.Slot!=Slot.Dodge)
        {
            foreach(var f in sim.Fields)
                if(f.Kind==FieldKind.Thorns && V.Distance(u.At,f.A)<13 && now>f.Born+11)
                {
                    var path=Observation.Opening(sim,u.At)-u.At;
                    if(path.LengthSquared()>.025f)return new(path,aim);
                    break;
                }
            foreach(var f in sim.Fields)
            {
                if(f.Kind==FieldKind.Pollen && now>=f.Born+12 && f.End>now &&
                   Battle.LineDistance(u.At,f.A,f.A+f.Move*(f.End-Math.Max(now,f.Start)))<f.Radius+.39f)
                {
                    var path=Battle.Side(f.Move);
                    return new(V.Dot(path,u.At-f.A)<0?-path:path,aim);
                }
                if(f.Kind==FieldKind.Rockfall && V.Distance(u.At,f.A)<f.Radius+.52f)
                    return new(Battle.Normal(u.At-f.A,Battle.Side(dir)),aim);
            }
            if(opponent.Kind==Kind.Cairn && opponent.Action.Step==ActionStep.Smash &&
               !Battle.Exposed(opponent,u.At) && range<4.2f)
            {
                var face=opponent.Face;
                V target=opponent.At-face*1.92f;
                if(V.Dot(u.At-opponent.At,face)>.16f)
                {
                    var edge=Battle.Side(face);
                    target=opponent.At+edge*(V.Dot(edge,u.At-opponent.At)<0?-1.85f:1.85f)-face*.91f;
                }
                return new(target-u.At,aim);
            }
            foreach(var v in sim.Actors)
            {
                var a=v.Action;
                if(a.Ready || a.Landed || !sim.Enemies(u,v) || !sim.Sight(u,v) ||
                    a.Impact-now is <2 or >8 || Battle.Vines(v) || V.DistanceSquared(v.At,u.At)>13*13)continue;
                bool threatened=V.DistanceSquared(u.At,a.Goal)<7 || v.Kind==Kind.Otter ||
                    v.Kind is Kind.Ram or Kind.Stag && Battle.LineDistance(u.At,a.Origin,a.Goal)<1.36f ||
                    v.Player && a.Slot==Slot.Basic && v.Kit!.Reach<4 && V.DistanceSquared(u.At,v.At)<10;
                if(!threatened)continue;
                if(u.Kind==Kind.Orren && Ready(u,Slot.W,now) && (v.Player || v.Kind!=Kind.Founder))return Cast(Slot.W,v.At);
                if(u.Kind==Kind.Kael && u.ReturnEnd<=now && Ready(u,Slot.W,now) && (v.Kind!=Kind.Iven || a.Slot!=Slot.R))
                    return Cast(Slot.W,v.At);
                if(Ready(u,Slot.Dodge,now) && (a.Slot==Slot.R || !v.Player || u.Hp<u.MaxHp*.34f))
                    return Cast(Slot.Dodge,v.At,Battle.Side(a.Direction)*((variant&1)==0?1:-1));
            }
        }
        if(u.Kind==Kind.Sera && u.Action.Slot==Slot.R)
        {
            if(skilled)return SongPath.Direct(u,now,aim+opponent.Velocity*11,u.At,range>2.34f?dir:default,true);
            if(u.Build.C==4 && range>2.6f)return new(dir,aim);
            return default;
        }
        bool can=u.Action.Ready || u.Action.Landed && now>=u.Action.Impact+3;
        if(!can)
        {
            if(skilled && u.Kind==Kind.Sera && u.Action.Slot is Slot.Q or Slot.W && !opponent.Player)
            {
                V stance=range<2.71f?-dir:range>6.48f?dir:default;
                if(stance!=default && sim.Ground.Visible(u.At,u.At+stance))return new(stance,aim);
            }
            return default;
        }
        if(u.Kind==Kind.Kael)
        {
            if(u.ReturnEnd>now+1 && range<12.1f)return Cast(u.ReturnKey,aim+opponent.Velocity*Min(12,7+range));
            if(range<6 && u.Gauge>=100 && u.Empowered<=now && Ready(u,Slot.R,now))return Cast(Slot.R);
            if(skilled && SwordPath.Finish(u,now,range,opponent.Stunned>now || opponent.Rooted>now,
                !opponent.Action.Ready,opponent.Hp<185 || u.Hp<u.MaxHp*.25f))
                return Cast(Slot.R,aim+opponent.Velocity*18);
            if(range>3.64f && u.LinkEnd>now && u.Link==opponent.Id)return Cast(Slot.E);
            if(range<(u.Combo==3?4.7f:3.12f) && (Ready(u,Slot.Q,now) || u.Combo==3 && u.Window>now+1))return Cast(Slot.Q);
            if(range>3.38f && range<8.93f && Ready(u,Slot.E,now))return Cast(Slot.E,aim+opponent.Velocity*9);
        }
        if(skilled && u.Kind==Kind.Iven && !opponent.Player && range<11.3f)
        {
            V next=aim+opponent.Velocity*11;
            V side=Battle.Side(dir)*((variant&1)==0?1:-1);
            var echo=sim.Owned(u,FieldKind.Prism);
            var dome=sim.Owned(u,FieldKind.Dome);
            bool two=sim.Pair(u,out var a,out var b);
            bool has=two || sim.Stone(u)!=null;
            bool rotate=sim.Next(u,Slot.E)==ActionStep.Follow;
            float offset=two?Battle.LineDistance(next,a,b):100;
            if(echo!=null && V.DistanceSquared(echo.A,next)<86 && V.DistanceSquared(echo.A,u.At)<192 &&
               sim.Ground.Visible(u.At,echo.A))
            {
                if(LoomPath.WaitForBend(sim,u,echo,next))return default;
                return Cast(Slot.Q,aim+opponent.Velocity*Min(15,5+V.Distance(echo.A,aim)/Battle.EchoSpeed));
            }
            if(dome!=null && now>dome.Born+44 && dome.End>now+22 && dome.Contains(next))return Cast(Slot.R);
            if(!rotate && Ready(u,Slot.E,now) && range<=9.4f)
            {
                if(offset<.87f)return Cast(Slot.E,next);
                if(!two && has && V.Distance(a,next)<7)
                    return Cast(Slot.E,LoomPath.OtherEnd(a,next,side));
                if(!has && !Ready(u,Slot.W,now))return Cast(Slot.E,next+dir*1.63f);
            }
            if(Ready(u,Slot.Q,now) && (has || range>9.2f || !Ready(u,Slot.W,now)))
                return Cast(Slot.Q,LoomPath.AimShard(sim,u,aim+opponent.Velocity*Min(16,8+range*2)));
            if(rotate && V.Distance(a,next)<V.Distance(a,b)+.6f)return Cast(Slot.E,next);
            if(two && Ready(u,Slot.R,now) && dome==null && Battle.Weave(u,new(a,b,2)).Gap(next)<0)
                return Cast(Slot.R,next);
            if(!rotate && range<9.2f && Ready(u,Slot.W,now))
                return Cast(Slot.W,next+side*(has?-.93f:.93f));
        }
        else if(u.Kind==Kind.Iven && range<9.5f)
        {
            bool two=sim.Pair(u,out var a,out var b);
            bool line=two && Battle.LineDistance(aim,a,b)<=1.95f;
            if(line && Ready(u,Slot.R,now) && (u.Build.A<4 || V.Distance(aim,(a+b)*.5f)<3.15f))return Cast(Slot.R);
            if(two && Ready(u,Slot.E,now) && Battle.LineDistance(aim,a,b)<.8f)return Cast(Slot.E);
            if(range<8.46f && Ready(u,Slot.W,now))
            {
                float side=sim.Owned(u,FieldKind.Rune)==null?-.68f:.68f;
                return Cast(Slot.W,aim+Battle.Side(dir)*side+opponent.Velocity*6);
            }
            if(Ready(u,Slot.Q,now))return Cast(Slot.Q,aim+opponent.Velocity*Min(15,range*2.15f));
        }
        if(u.Kind==Kind.Liora)
        {
            if(skilled && !opponent.Player && u.DrawFrom==0 && range<7.62f && u.Action.Ready)
            {
                var mark=sim.Feather(u,opponent);
                if(mark==null && range>3.1f && Ready(u,Slot.W,now) && Ready(u,Slot.Q,now) && Ready(u,Slot.E,now))
                    return Cast(Slot.W,aim+opponent.Velocity*14);
                if(mark!=null && Ready(u,Slot.Basic,now) && Battle.Flanks(mark,dir))
                    return new(default,aim+opponent.Velocity*Min(14,range*2.6f),Attack:true,Selected:opponent.Id);
                if(mark!=null && !Ready(u,Slot.Q,now) && range>2.2f && !opponent.Boss &&
                   !Battle.Flanks(mark,dir) && now-mark.Born<46)
                    return new(WindPath.Sidestep(dir,Battle.Side(dir),mark.Move,range),aim);
            }
            if(range<2.8f && Ready(u,Slot.E,now) && u.DrawFrom==0 && sim.Feather(u,opponent)==null)
                return Cast(Slot.E,u.At-dir*4.4f);
            if(range<11 && (opponent.Action.Slot==Slot.R && opponent.Action.Impact-now>8))
                foreach(var key in Techniques)
                    if(Equipped(key) && u.Build.Technique(key)==1 && Ready(u,key,now))return Cast(key);
            if(u.DrawFrom==0 && range<14 && Ready(u,Slot.R,now) && sim.Feather(u,opponent)==null && (opponent.Velocity.LengthSquared()<.0001f || opponent.Rooted>now))
                return Cast(Slot.R,aim+opponent.Velocity*14);
            if(range<11 && Ready(u,Slot.Q,now))
            {
                if(u.Build.C!=4 && u.Gauge<100 && u.Action.Ready && u.Peak==0)
                    return new(range<5?-dir:default,aim,Drawing:true);
                if(!u.Action.Ready)return default;
                return Cast(Slot.Q,aim+opponent.Velocity*Min(15,range*1.76f+5));
            }
            if(range<7.7f && (Ready(u,Slot.W,now) || u.AltEnd>now))
                return Cast(Slot.W,aim+(u.AltEnd>now?-dir:dir)*.54f+opponent.Velocity*11);
        }
        if(u.Kind==Kind.Sera)
        {
            Unit hurt=u;
            foreach(var v in sim.Actors)
                if(v.Player && sim.Ally(u,v) && sim.Sight(u,v) && V.DistanceSquared(v.At,u.At)<58 &&
                    v.Hp/(float)v.MaxHp<hurt.Hp/(float)hurt.MaxHp)hurt=v;
            var lead=aim+opponent.Velocity*Min(12,6+range*.75f);
            bool duet=skilled && !opponent.Player;
            bool ringing=duet && SongPath.Active(sim,u,now);
            int wait=Battle.BeatIn(u,now+1);
            if(ringing && (wait==0 && SongPath.Across(sim,u,lead) || now+16>=u.AltEnd))return Cast(Slot.E);
            if(hurt.Hp<hurt.MaxHp-129 && Ready(u,Slot.W,now))
                return Cast(Slot.W,duet?SongPath.Seed(hurt.At,lead):hurt.At);
            if(ringing && wait>0 && wait<32 && range<7.36f && sim.Owned(u,FieldKind.Resonance) is Field bell)
                return new(SongPath.LineStep(u,bell.A,lead,default),aim);
            if(duet && Ready(u,Slot.W,now) && Ready(u,Slot.Q,now) && range<6.4f)
                return Cast(Slot.W,range<2.91f?SongPath.Seed(hurt.At,lead):lead-dir*.52f);
            if(duet && Ready(u,Slot.Q,now) && sim.Owned(u,FieldKind.Blossom)!=null && range<9.5f)
                return Cast(Slot.Q,aim+opponent.Velocity*Min(15,range*1.67f+9));
            if(range<7 && opponent.Action.Slot==Slot.R)
                foreach(var key in Techniques)
                    if(Equipped(key) && u.Build.Technique(key)==2 && Ready(u,key,now))return Cast(key);
            var center=sim.SongCenter(u);
            if(Ready(u,Slot.R,now) && (V.DistanceSquared(aim,center)<15 && (hurt.Hp<hurt.MaxHp-177 ||
                u.Build.B==4 || !opponent.Player) || hurt.Hp<hurt.MaxHp*.48f && V.DistanceSquared(hurt.At,center)<13))
                return Cast(Slot.R);
            if(Ready(u,Slot.Q,now) && range<9.5f)return Cast(Slot.Q,aim+opponent.Velocity*Min(15,range*2.15f));
            if(Ready(u,Slot.E,now) && range<8.5f)return Cast(Slot.E,duet?lead+dir*1.04f:aim+opponent.Velocity*6);
        }
        if(u.Kind==Kind.Orren)
        {
            if(u.Action.Slot==Slot.W && u.Action.End-now>27)return default;
            if(range<3.92f && Ready(u,Slot.Q,now))return Cast(Slot.Q,aim+opponent.Velocity*6);
            if(range<(u.Build.B==4?7.46f:3.58f) && Ready(u,Slot.R,now))return Cast(Slot.R);
            if(range>3.32f && range<6.56f && Ready(u,Slot.E,now))return Cast(Slot.E,aim+opponent.Velocity*6);
            foreach(var key in Techniques)
            {
                if(!Equipped(key) || !Ready(u,key,now))continue;
                int tech=u.Build.Technique(key);
                if(tech==0 && range<4 && opponent.Kind is Kind.Ram or Kind.Willow or Kind.Orren)return Cast(key);
                if(tech==1 && range<3 && opponent.Action.Step==ActionStep.Lunge)return Cast(key);
                if(tech==2 && range<2.87f && (u.Hp<250 || opponent.Boss))return Cast(key);
                if(tech==3 && range<8.9f)return Cast(key,aim+opponent.Velocity*10);
                if(tech==4 && range<6.8f)return Cast(key);
                if(tech==5 && u.Rooted>now)return Cast(key,u.At);
            }
        }
        if(u.Kind==Kind.Nyra)
        {
            if(range<2.84f && Ready(u,Slot.Q,now))return Cast(Slot.Q);
            if(range<6.19f && Ready(u,Slot.R,now) && u.Rooted<=now &&
                (u.Gauge>=40 || opponent.Hp<opponent.MaxHp*.64f || !opponent.Player))return Cast(Slot.R);
            foreach(var key in Techniques)
            {
                if(!Equipped(key) || !Ready(u,key,now))continue;
                int tech=u.Build.Technique(key);
                if(tech==0 && range<4.71f && u.Rooted<=now)return Cast(key);
                if(tech==1 && range<7.36f)return Cast(key);
                if(tech==2 && range>5.6f && opponent.Player && opponent.Kit!.Reach>4)return Cast(key,aim-dir*2);
                if(tech==3 && range>4.6f && range<7)return Cast(key);
                if(tech==4 && range<7 && opponent.Kind==Kind.Turret)return Cast(key);
                if(tech==5 && range<5.4f)return Cast(key);
            }
            if(range<5.03f && Ready(u,Slot.W,now) && Ready(u,Slot.E,now) &&
               (opponent.Player || opponent.Elite || opponent.Boss || range>3.5f))
            {
                var place=aim+dir*1.63f;
                if(sim.Ground.Visible(u.At,place) && V.DistanceSquared(sim.Ground.Path(u,u.At,place),place)<.05f)
                    return Cast(Slot.W,place);
            }
            if(u.Rooted<=now && Ready(u,Slot.E,now) && sim.Shadow(u,aim) is {} anchor &&
                V.Distance(anchor.A,aim)<2.78f && V.Distance(u.At,anchor.A)<6.99f &&
                V.Dot(anchor.A-u.At,dir)>1.3f && sim.Ground.Visible(u.At,anchor.A))
                return Cast(Slot.E,anchor.A);
        }
        if(u.Kind==Kind.Fenna)
        {
            var cat=sim.Follower(u);
            bool free=cat!=null && cat.Action.Slot!=Slot.R && cat.Duty is not (Duty.Scout or Duty.Shelter) &&
                cat.Stunned<=now && cat.Rooted<=now;
            if(range<9 && Ready(u,Slot.Q,now))return Cast(Slot.Q,aim+opponent.Velocity*Min(15,range*2.15f));
            if(free && range<6.12f && Ready(u,Slot.R,now) && (u.Gauge>=22 || u.Build.C==4 || opponent.Boss) &&
                sim.Validate(u,Cast(Slot.R),ActionStep.First)==Outcome.Started)return Cast(Slot.R);
            if(range<9 && free && Ready(u,Slot.W,now) && sim.Validate(u,Cast(Slot.W),ActionStep.First)==Outcome.Started)
                return Cast(Slot.W);
            if(free && Ready(u,Slot.E,now) && u.Hp<u.MaxHp*.61f && cat!.Duty!=Duty.Return)return Cast(Slot.E);
            foreach(var key in Techniques)
            {
                if(!Equipped(key) || !Ready(u,key,now))continue;
                int tech=u.Build.Technique(key);
                if(tech==1 && range<4.2f)return Cast(key);
                if(tech==3 && range>3 && sim.Validate(u,Cast(key),ActionStep.First)==Outcome.Started)return Cast(key);
                if(tech==4 && free && cat!.Hp<140 && u.Hp>u.MaxHp*.6f)return Cast(key);
                if(tech==5 && (u.Slow>now || opponent.Kind==Kind.Iven))return Cast(key,u.At);
            }
        }
        if(u.Kind==Kind.Tamo)
        {
            var machine=sim.Follower(u);
            if(machine==null && range<10 && Ready(u,Slot.W,now))
            {
                var place=u.At+dir*Math.Clamp(range-3.51f,.21f,4.76f);
                if(sim.Validate(u,Cast(Slot.W,place),ActionStep.First)==Outcome.Started)return Cast(Slot.W,place);
            }
            if(range<10 && u.Renew<=now && Ready(u,Slot.Q,now))return Cast(Slot.Q,aim+opponent.Velocity*Min(14,range*2.07f));
            bool active=machine!=null && machine.Muted<=now && machine.Duty==Duty.Station;
            if(active && Ready(u,Slot.R,now) && Battle.InCone(machine!,aim) &&
               (u.Build.C!=4 || u.Hp<u.MaxHp*.53f) &&
               sim.Validate(u,Cast(Slot.R),ActionStep.First)==Outcome.Started)return Cast(Slot.R);
            if(active && Ready(u,Slot.E,now) && !Battle.InCone(machine!,aim))
            {
                var place=u.Build.A>=3?machine!.At+Battle.Normal(aim-machine.At,dir):u.At;
                if(sim.Validate(u,Cast(Slot.E,place),ActionStep.First)==Outcome.Started)return Cast(Slot.E,place);
            }
            foreach(var key in Techniques)
            {
                if(!Equipped(key) || !Ready(u,key,now))continue;
                int tech=u.Build.Technique(key);
                if(tech==0 && range<8.5f)return Cast(key);
                if(tech==1 && active && V.Distance(machine!.At,aim)<9.7f && sim.Validate(u,Cast(key),ActionStep.First)==Outcome.Started)return Cast(key);
                if(tech==3 && range<2.8f)return Cast(key);
                if(tech==4 && u.Gauge>80)return Cast(key);
                if(tech==5 && active && machine!.Hp<182)return Cast(key);
            }
        }
        if(range<=u.Kit!.Reach-.24f)return new(default,aim,Attack:true,Selected:opponent.Id);
        return new(dir,aim,Selected:opponent.Id);
    }
}
