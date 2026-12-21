#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Rival
{
    V WeaveStep()
    {
        if(urgent)return duty.At-me.At;
        var step=range>8.5f?axis+.33f*edge:range<4.2f?-axis+.42f*edge:edge;
        if(duty.Radius>0 && V.Distance(me.At+step,duty.At)>duty.Radius)step=duty.At-me.At;
        return AvoidEdge(step,.93f);
    }

    Order? Runes()
    {
        if(range>14.1f)return null;
        V strafe=WeaveStep();
        bool pair=arena.Pair(me,out var a,out var b);
        bool has=pair || arena.Stone(me)!=null;
        var thread=arena.ActiveThread(me);
        V later=Anticipate(13);
        float offset=pair?Battle.LineDistance(later,a,b):100;
        var echo=arena.Owned(me,FieldKind.Prism);
        if(echo!=null && Free(Slot.Q) && V.DistanceSquared(echo.A,later)<91 &&
           V.DistanceSquared(echo.A,me.At)<184 && arena.Ground.Visible(me.At,echo.A))
        {
            if(!enemy.Disabled && LoomPath.WaitForBend(arena,me,echo,later))return new(strafe,aim);
            return Cast(Slot.Q,Anticipate(5+V.Distance(echo.A,aim)/Battle.EchoSpeed),strafe);
        }
        if(range>11.45f)return null;
        if(Technique(5,out var rift) && range<2.97f && !urgent && me.Rooted<=now &&
           (enemy.Action is Slot.R or Slot.Q || hp<.48f))
        {
            if(has && V.Distance(a,enemy.At)>4 && V.Distance(a,me.At)<10)return Cast(rift,a);
            V retreat=me.At+AvoidEdge(-axis+edge*.43f,3.2f)*3.2f;
            if(V.Distance(arena.RiftPoint(me,retreat),aim)>range+1)return Cast(rift,retreat);
        }
        var dome=arena.Owned(me,FieldKind.Dome);
        bool ult=Free(Slot.R);
        if(ult && dome!=null && now>=dome.Born+36 && dome.End>now+25 &&
            V.Distance(Anticipate(22),dome.A)<3.55f && (enemy.Disabled || dome.Health<Battle.DomeHealth ||
            now>dome.Born+95 || enemy.Life<.21f))return Cast(Slot.R);
        bool launch=echo==null && Free(Slot.Q);
        bool turn=me.AltEnd>now+2 && pair;
        if(turn && Free(Slot.E) && (!launch || offset>1.3f) &&
           V.Distance(a,later)<V.Distance(a,b)+.34f)return Cast(Slot.E,Anticipate(10));
        if(thread!=null && !thread.Flipped && Technique(3,out var reverse) &&
            Battle.LineDistance(later,thread.A,thread.B)<2.2f &&
            (now-thread.Born>=Reaction || thread.End-now<17))return Cast(reverse);
        if(!turn && Free(Slot.E) && range<9.6f)
        {
            if(pair && offset<.95f)return Cast(Slot.E,later);
            if(!pair && has && V.Distance(a,later)<6.4f)
                return Cast(Slot.E,LoomPath.OtherEnd(a,later,edge));
            if(!has && !Free(Slot.W))return Cast(Slot.E,later+axis*1.6f);
        }
        if(launch && (has || range>8.7f || !Free(Slot.W)))
        {
            if(Technique(0,out var prism) && me.TagEnd<=now)return Cast(prism);
            return Cast(Slot.Q,LoomPath.AimShard(arena,me,Anticipate(8+range*2.15f)),strafe);
        }
        if(pair && ult && dome==null && (thread==null || now>=thread.Born+28 || enemy.Disabled))
        {
            var center=(a+b)*.5f;
            V lead=Anticipate(28);
            if(me.Build.C==4)
            {
                if(V.Distance(me.At,center)<4.2f && hp<.86f)return Cast(Slot.R,lead);
            }
            else if(me.Build.B==4)
            {
                V outward=Battle.Side(Battle.Normal(b-a,edge));
                if(V.Dot(lead-center,outward)<0)outward=-outward;
                if(Battle.LineDistance(lead,a,b)<3.8f)return Cast(Slot.R,me.At+outward*6);
            }
            else if(Battle.Weave(me,new(a,b,2)).Gap(lead)<-.32f)return Cast(Slot.R,lead);
        }
        if(pair && offset>1.85f && Technique(1,out var well) && range<9.2f)return Cast(well,Anticipate(23));
        if(range<9.4f && Free(Slot.W) && !turn)
        {
            V spot=later+(has?-.8f:1.04f)*edge;
            if(range<3.45f)spot=Battle.Limit(me.At,spot,2.52f);
            return Cast(Slot.W,spot,strafe);
        }
        if(range<2.86f && thread==null && Technique(3,out var repel))return Cast(repel);
        if(range<8.5f && Technique(2,out var wind) && me.Timers[1]>now+14)return Cast(wind,me.At+axis*2+edge*.5f);
        return null;
    }

    Order? Bow()
    {
        if(Technique(1,out var needle) && range<10.3f && enemy.Action is Slot.R or Slot.W && me.DrawFrom==0)
            return Cast(needle,Anticipate(8+range));
        var mark=enemy.Feather;
        bool outside=mark!=default && V.Dot(mark,axis)<.847f;
        bool escape=me.Rooted<=now && Free(Slot.E) && !urgent;
        if(!urgent && mark!=default && me.DrawFrom==0 && range<8.5f && duty.Radius==0)
        {
            if(outside && Free(Slot.Basic) && range<me.Kit!.Reach-.2f)
                return new(default,Anticipate(6+range*2.35f),Attack:true,Selected:enemy.Id);
            if(!outside && !Free(Slot.Q) && enemy.Life>.09f)
            {
                if(escape && WindPath.Cross(arena,me,mark,aim,edge,out var vault))
                    return Cast(Slot.E,me.At+vault*4.4f);
                if(look.Incoming==default && range>2.9f)
                    return new(WindPath.Sidestep(axis,edge,mark,range),aim);
            }
        }
        if(me.DrawFrom==0 && range<3.87f && Technique(5,out var shove))return Cast(shove);
        bool moment=enemy.Disabled || dodger==enemy.Id && now-dodgeSeen is >11 and <61 && enemy.Motion.LengthSquared()<.0009f;
        if(Free(Slot.R) && me.DrawFrom==0 && range<14.5f && range>3.35f && moment && mark==default)
            return Cast(Slot.R,Anticipate(31));
        if(range<3.09f && Free(Slot.E) && me.Rooted<=now && me.DrawFrom==0)
            return Cast(Slot.E,duty.Radius>0?duty.At+edge*1.58f:me.At+AvoidEdge(-axis+edge*.54f,4.36f)*4.37f);
        if(duty.Radius==0 && me.DrawFrom==0 && mark==default && Cautious && range is >3.18f and <7.48f &&
           Free(Slot.W) && escape && me.AltEnd<=now && Free(Slot.Q))
            return Cast(Slot.W,Anticipate(25));
        if(range<(me.Build.C==4?10.3f:12.15f) && Free(Slot.Q))
        {
            V target=Anticipate(6+range*1.35f);
            if(escape && duty.Radius==0 && me.DrawFrom>0 && me.Gauge is >=68 and <90 && range<9.3f &&
               (mark!=default && !outside || look.Incoming!=default || range<3.8f) &&
               WindPath.Cross(arena,me,mark,target,edge,out var launch))
                return new(launch,target,Slot.E,Selected:enemy.Id,Drawing:true);
            if(me.Build.C==4 || me.Gauge>=100 || me.DrawFrom>0 && now-me.DrawFrom>48 ||
               range<3.66f && !Cautious && !escape)return Cast(Slot.Q,target);
            V jog=mark!=default && !outside ? WindPath.Sidestep(axis,edge,mark,range)
                :edge+(range>10.9f?.7f:range<7.3f?-.84f:0)*axis;
            if(duty.Radius>0 && V.Distance(me.At+jog*1.3f,duty.At)>1.86f)jog=duty.At-me.At;
            return new(AvoidEdge(jog,1),target,Drawing:true);
        }
        if(range<8.14f && Free(Slot.W))
        {
            var trap=arena.Owned(me,FieldKind.Trap);
            if(trap!=null && me.AltEnd>now)return Cast(Slot.W,aim+(aim-trap.A));
            return Cast(Slot.W,Anticipate(17));
        }
        if(Free(Slot.R) && range<14.4f && (enemy.Action==Slot.R || enemy.Life<.21f && range>6.2f))return Cast(Slot.R,Anticipate(24));
        if(range<7 && Technique(3,out var fan))return Cast(fan);
        if(range<8.5f && Technique(2,out var bait) && !Cautious)return Cast(bait,me.At+edge*4.8f);
        if(range>12.5f && Technique(0,out var line))return Cast(line);
        return null;
    }

    V CantorStep()
    {
        if(urgent)return duty.At-me.At;
        if(look.Projectile && range>3.74f)
        {
            V shift=Battle.Side(look.Incoming);
            return AvoidEdge(V.Dot(shift,edge)>0?shift:-shift,1.3f);
        }
        V pace=range>6.36f?axis:range<4.2f?-axis+.42f*edge:edge;
        if(me.Build.C==4 && arena.Owned(me,FieldKind.Refrain) is Field f && f.Contains(me.At))
            return AvoidEdge(Battle.Normal(me.At-f.A,-axis),1.86f);
        if(SongPath.Active(arena,me,now) && arena.Owned(me,FieldKind.Resonance) is Field note &&
            Battle.BeatIn(me,now+1) is >=0 and <32)
            pace=SongPath.LineStep(me,note.A,Anticipate(10),range<3.87f?-axis:axis*.1f);
        return AvoidEdge(pace,1.12f);
    }

    Order? Music()
    {
        bool rescue=ally.Valid && ally.Life+.07f<hp && V.Distance(ally.At,me.At)<6.65f;
        V focus=rescue?ally.At:me.At;
        float weak=rescue?ally.Life:hp;
        bool urgentHeal=weak<.32f;
        var note=arena.Owned(me,FieldKind.Resonance);
        bool bell=SongPath.Active(arena,me,now);
        int wait=Battle.BeatIn(me,now+1);
        bool golden=wait==0;
        V target=Anticipate(10);
        V strike=Anticipate(9+range*1.67f);
        bool line=bell && SongPath.Across(arena,me,Anticipate(13));
        if(Technique(2,out var hush) && range<7.26f && enemy.Action is Slot.R or Slot.W)return Cast(hush,Anticipate(7));
        if(Technique(0,out var breath) && (me.Slow>now || hp<.35f && look.Projectile))return Cast(breath,me.At,target:me.Id);
        if(bell && Free(Slot.E) && (golden && line || me.AltEnd-now<16 || hp<.27f && line))
            return Cast(Slot.E);
        if(urgentHeal && Free(Slot.W))return Cast(Slot.W,SongPath.Seed(focus,aim),CantorStep(),-1);
        if(Free(Slot.R) && (me.Build.B==4?range<3.75f || note!=null && V.Distance(note.A,aim)<1.86f:
           weak<(Cautious?.59f:.48f) && (me.Build.C!=4 || range<4.3f || urgentHeal)))
        {
            bool there=note!=null && (me.Build.B==4 || V.Distance(focus,note.A)<3.52f) &&
                V.Distance(target,note.A)<range;
            return Cast(Slot.R,there?note!.A:me.At);
        }
        if(bell && line && !golden && (wait>20 || wait<0) && Technique(1,out var lead))
            return Cast(lead,focus,target:rescue?ally.Id:me.Id);
        if(bell && wait>0 && wait<=(Cautious?27:18) && (line || range<6.35f))
            return new Order(CantorStep(),aim);
        bool planted=arena.Owned(me,FieldKind.Blossom)!=null;
        if(Free(Slot.Q) && range<9.72f && (planted || arena.Owned(me,FieldKind.Echo)!=null))
            return Cast(Slot.Q,strike,CantorStep());
        if(bell && line && Free(Slot.E) && (wait<0 || planted || me.AltEnd-now<39))return Cast(Slot.E);
        if(Technique(5,out var refrain) && range<2.8f && weak<.84f)return Cast(refrain,me.At);
        if(Technique(4,out var slide) && me.Rooted<=now && range<3.37f && arena.Owned(me,FieldKind.Refrain)!=null)
            return Cast(slide,me.At-axis*3.1f+edge*.94f);
        if(Free(Slot.W) && (weak<.83f || range<3.11f))
            return Cast(Slot.W,SongPath.Seed(focus,target),CantorStep(),-1);
        if(Technique(3,out var echo) && range<8.7f && me.Timers[(int)Slot.Q]<now+52)
            return Cast(echo,target+edge*2.52f-axis*1.35f);
        if(!bell && Free(Slot.E) && range<8.48f)
            return Cast(Slot.E,target+axis*.93f);
        if(range<9.67f && Free(Slot.Q))return Cast(Slot.Q,strike,CantorStep());
        if(Technique(1,out var up) && range<5.7f && !bell)return Cast(up,focus,target:rescue?ally.Id:me.Id);
        if(Technique(4,out var drift) && me.Rooted<=now && arena.Owned(me,FieldKind.Trail) is Field road && range>5.84f)
            return Cast(drift,road.B);
        if(bell && me.AltEnd>now+28 && wait>=0 && wait<37)
            return new Order(CantorStep(),aim,Attack:range<5.72f && wait>22 && Free(Slot.Basic),Selected:enemy.Id);
        return null;
    }

    Order? Shield()
    {
        if(me.Rooted>now && Technique(5,out var release))return Cast(release,me.At,target:me.Id);
        if(ally.Valid && ally.Life<.63f && V.Distance(me.At,ally.At)<5.9f && Free(Slot.W) && me.Build.C>0)
            return Friend(Slot.W);
        if(Technique(3,out var lance) && range<9.24f && range>2.76f)return Cast(lance,Anticipate(8+range*1.71f));
        if(range<3.86f && Free(Slot.Q))return Cast(Slot.Q,Anticipate(5));
        if(range>3.49f && range<6.89f && Free(Slot.E) && me.Rooted<=now)return Cast(Slot.E,Anticipate(12));
        if(range<5.9f && Free(Slot.R) && (me.Build.B==4 || range>2.16f && hp<.83f))
            return Cast(Slot.R,Anticipate(6));
        if(range<2.47f && Technique(2,out var scatter) && (hp<.41f || urgent))return Cast(scatter);
        if(Technique(4,out var run) && ally.Valid && ally.Life<.85f)return Cast(run,ally.At);
        if(Technique(0,out var brace) && range<4.7f && enemy.Action==Slot.Q)return Cast(brace);
        if(Technique(1,out var clash) && range<3.2f && enemy.Action is Slot.E or Slot.R)return Cast(clash);
        return null;
    }

    Order? Shade()
    {
        if(Technique(4,out var breakGear))
        {
            if(look.Equipment)return Cast(breakGear,look.Device);
            if(range<6.87f && (enemy.Disabled || range>3 || me.Timers[(int)Slot.Q]>now+17))return Cast(breakGear,aim);
        }
        if(Technique(1,out var injury) && range<7 && (enemy.Kind==Kind.Sera || range<3.65f))return Cast(injury,Anticipate(9));
        if(range<2.94f && Free(Slot.Q))return Cast(Slot.Q);
        if(Technique(3,out var jump) && range<3.72f && me.Rooted<=now &&
            (enemy.Guard || look.Incoming!=default || Cautious && me.Gauge<55))return Cast(jump,enemy.At+axis*1.63f);
        if(range<6.13f && Free(Slot.R) && (me.Gauge>=42 || enemy.Life<.46f || enemy.Disabled || me.Build.C==4 && look.Equipment))
            return Cast(Slot.R,enemy.At);
        if(me.Rooted<=now && range<4.68f && Technique(0,out var switchSide))return Cast(switchSide,enemy.At);
        if(me.Rooted<=now && Free(Slot.E) && range>2.25f && range<7)
        {
            var echo=arena.Shadow(me,enemy.At);
            if(echo!=null && V.Distance(echo.A,enemy.At)<2.78f && V.Distance(echo.A,me.At)<(me.Build.B==4?6.8f:9.33f))
                return Cast(Slot.E,echo.A);
            if(Free(Slot.W))return Cast(Slot.W,Battle.Limit(me.At,Anticipate(10)+axis*.44f,6.65f));
        }
        if(range<5.2f && Technique(5,out var trap))return Cast(trap,Anticipate(12));
        if(range<6 && enemy.Kind is Kind.Iven or Kind.Tamo or Kind.Liora && Technique(2,out var fog) &&
            me.Timers[(int)Slot.E]>now+30 && now>=feint)
        {feint=now+180;return Cast(fog,me.At+axis*1.68f);}

        if(range>6 && range<9 && Free(Slot.Dodge) && !Cautious && me.Rooted<=now)return Cast(Slot.Dodge,aim,axis);
        return null;
    }
    Order? Hunt()
    {
        var pet=arena.Follower(me);
        bool free=pet!=null && pet.Duty is not (Duty.Scout or Duty.Shelter) && pet.Stunned<=now && pet.Action.Slot!=Slot.R;
        if(free && ally.Valid && Free(Slot.E) && pet!.Duty!=Duty.Return && (pet.Hp<157 || ally.Life<.57f)
            && V.Distance(me.At,ally.At)<4.4f)return Cast(Slot.E);
        if(range<9.2f && Free(Slot.Q))return Cast(Slot.Q,Anticipate(9+range*1.62f));
        if(free && Free(Slot.R) && range<7.7f && V.Distance(pet!.At,aim)<10.9f && (me.Build.B==4?
            enemy.Kind==Kind.Nyra && ally.Valid:me.Build.C==4?hp<.74f || urgent:me.Gauge>=35 || enemy.Life<.62f || range>5.2f))
            return Cast(Slot.R,me.Build.C==4?me.At:Anticipate(10));
        if(range<4 && Technique(1,out var fang))return Cast(fang);
        if(free && Free(Slot.W) && range<9.35f)return Cast(Slot.W,aim);
        if(free && Free(Slot.E) && hp<.75f && range<4.3f && pet!.Duty!=Duty.Return)return Cast(Slot.E);
        if(free && Technique(0,out var flank) && range>3.7f && range<6.7f && pet!.Target<0)return Cast(flank,aim+edge*1.3f);
        if(Technique(5,out var refuge) && (me.Slow>now || ally.Valid && ally.Life<.63f))return Cast(refuge,me.At);
        if(Technique(3,out var first) && arena.Owned(me,FieldKind.Brush) is Field brush &&
            brush.Contains(me.At) && brush.Contains(aim) && range>3.2f)return Cast(first,aim);
        if(Technique(2,out var prints) && range<7 && enemy.Kind==Kind.Nyra && Cautious)return Cast(prints);
        return null;
    }
    // The device already covers one line. Orbit the target on another.
    // Use the nearest point of each visible strip, even if its ends are distant.
    static V KeepClear(Unit self,Field f)
    {
        if(f.Kind is not (FieldKind.Rune or FieldKind.Strand or FieldKind.Convergence or FieldKind.Surge or
            FieldKind.Blast or FieldKind.Overload or FieldKind.Fissure))return default;
        const float space=3;
        V line=f.B-f.A;
        V closest=f.A+line*Math.Clamp(V.Dot(self.At-f.A,line)/Max(.001f,line.LengthSquared()),0,1);
        V away=self.At-closest;
        float r=away.Length();
        return r>=f.Radius+space?default:Battle.Normal(away,-self.Face)*Math.Clamp((f.Radius+space-r)/space,.15f,1);
    }

    V ForgeStep()
    {
        V line=range>6.7f?axis:range<5.3f?-axis:V.Zero;
        if(look.Hazard==default)return AvoidEdge(edge+line*.74f,1.08f);
        V flank=V.Dot(edge,look.Hazard)<0?-edge:edge;
        return AvoidEdge(flank+line*.74f+look.Hazard*2,1.11f);
    }

    Order? Forge()
    {
        if(duty.Radius<=0 && look.Hazard!=default && Free(Slot.Dodge) && me.Rooted<=now && range>3.7f)
            return Cast(Slot.Dodge,aim,AvoidEdge(look.Hazard-axis*.81f,3.52f));
        var turret=arena.Follower(me);
        if(turret==null && range<11 && Free(Slot.W))
        {
            var where=me.At+axis*Math.Clamp(range-6.28f,1.08f,3.8f);
            return Cast(Slot.W,arena.Ground.Path(me,me.At,where));
        }
        bool active=turret!=null && turret.Muted<=now && turret.Duty==Duty.Station;
        bool cool=me.Renew<=now;
        if(cool && Free(Slot.Q) && range<10.34f)return Cast(Slot.Q,Anticipate(8+range*1.45f));
        if(Technique(4,out var vent) && me.Gauge>79 && range>2.66f)return Cast(vent);
        if(active && cool && Free(Slot.R) && turret!.Expiry>now+48)
        {
            if(me.Build.C==4 && (hp<.76f || ally.Valid && ally.Life<.54f) && V.Distance(turret.At,me.At)<3.54f)return Cast(Slot.R);
            if(me.Build.B==4 && range<7)return Cast(Slot.R);
            if(me.Build.A==4 && V.Distance(turret.At,aim)<12 && (enemy.Disabled || hp<.47f || enemy.Action==Slot.R || me.Gauge>69))
                return Cast(Slot.R,Anticipate(22));
        }
        if(range<8.58f && Technique(0,out var ignite))return Cast(ignite,Anticipate(9+range*1.22f));
        if(range<3.25f && Technique(3,out var repel))return Cast(repel);
        if(active && cool && V.Distance(turret!.At,aim)<9.88f && Technique(1,out var beam) && turret.Expiry>now+19)
            return Cast(beam,Anticipate(8));
        if(active && Free(Slot.E) && (!Battle.InCone(turret!,aim) || me.Build.C>0 && me.Gauge>45))
        {
            var where=me.Build.A>=3?turret!.At+Battle.Normal(aim-turret.At,axis)*1.14f:
                aim-turret!.Bearing*Math.Clamp(range-1.11f,2.1f,6.58f);
            return Cast(Slot.E,Battle.Limit(me.At,where,5.96f));
        }
        if(active && Technique(5,out var guard) && turret!.Hp<185)return Cast(guard);
        if(range<3.42f && Technique(2,out var plate) && me.Rooted<=now && (ally.Valid || !Free(Slot.Dodge)))
        {
            V target=duty.Radius>0?duty.At-me.At:-axis+edge*.44f;
            V hop=me.At+AvoidEdge(target,3.95f)*3.95f;
            if(duty.Radius>0 || V.Distance(hop,enemy.At)>range+2.6f)return Cast(plate,hop);
        }
        return null;
    }
}
