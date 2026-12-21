#nullable enable
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
internal static class SwordPath
{
    // Use only the committed landing spot and the target estimate supplied
    // by the caller. A fast opponent can change course while the sword is up.
    internal static Order? Landing(Unit u,int now,V aim)
    {
        if(u.Action is not {Slot:Slot.E,Step:ActionStep.Follow} jump || u.Queue!=null ||
           now-jump.Start<3 || now>=jump.Impact || u.Stunned>now ||
           u.Timers[(int)Slot.Q]>jump.Impact+1 && u.Combo!=3)return null;
        if(V.DistanceSquared(aim,jump.To)>(u.Empowered>now?23.04f:16))return null;
        return new(default,aim,Slot.Q);
    }

    internal static bool Finish(Unit u,int now,float distance,bool still,bool pressure,bool low)
    {
        int left=u.Empowered-now;
        if(left<=1 || left>451 || distance>9.37f)return false;
        int n=Battle.Notches(u.Seals);
        if(n==3 && (still || pressure || left<335))return true;
        if(n>=2 && (still || low || left<181))return true;
        return left<58 || n>0 && low && left<342;
    }
}

public sealed partial class Rival
{
    Order? Banner()
    {
        if(!Technique(2,out var skill) || me.Rooted>now)return null;
        if(arena.Owned(me,FieldKind.Standard) is Field home)
        {
            if(urgent || V.DistanceSquared(home.A,me.At)<9 || V.DistanceSquared(home.A,me.At)>76)return null;
            bool need=hp<.32f || me.Timers[1]>now+28 && me.Timers[2]>now+35;
            if(need && range<3.51f && V.Distance(home.A,enemy.At)>range+2.6f &&
               arena.Validate(me,new(default,home.A,skill),ActionStep.Follow)==Outcome.Started)
                return Cast(skill,home.A,target:-1);
            return null;
        }
        if(me.Build.B>=3 && ally.Valid && hp<.21f && ally.Life>.78f && range<2.6f &&
            V.Distance(ally.At,me.At)<5.5f)return Friend(skill);
        if(!urgent && range is >4.61f and <8.9f && (me.LinkEnd>now+37 || Free(Slot.E)) &&
           me.ReturnEnd<=now && me.Empowered<=now+46)
            return Cast(skill,me.At,target:-1);
        return null;
    }

    bool CleanOpening()
    {
        int left=me.Empowered-now;
        if(left is <2 or >449 || range>9.43f || enemy.Guard)return false;
        int n=Battle.Notches(me.Seals);
        bool stuck=enemy.Disabled || enemy.Action==Slot.R ||
            dodger==enemy.Id && now-dodgeSeen is >12 and <85;
        bool reach=range>4.42f && !Free(Slot.E) && me.LinkEnd<=now;
        bool lastChance=enemy.Life<(.078f+n*.019f) || hp<.17f;
        return lastChance && (reach || stuck) || left<109 && reach || n==3 && stuck && left<245;
    }

    Order? Sword()
    {
        bool longBlade=me.Empowered>now;
        if(me.ReturnEnd>now+1 && range<12.5f && Free(me.ReturnKey))
            return Cast(me.ReturnKey,Anticipate(7+range*1.6f));
        if(!longBlade && me.Gauge>=100 && range<7 && Free(Slot.R))return Cast(Slot.R);
        bool pressure=enemy.Action is Slot.R or Slot.Q or Slot.W && range>2.42f;
        if(longBlade && Free(Slot.R) && CleanOpening())return Cast(Slot.R,Anticipate(14));
        if(Banner() is Order flag)return flag;
        if(me.Guard>now && range>4.29f && !pressure && Technique(3,out var release))return Cast(release);
        if((me.Rooted>now || !Free(Slot.W) && range<2.77f && (look.Incoming!=default || hp<.57f)) &&
           me.Guard<=now && Technique(3,out var brace))return Cast(brace);
        if(me.LinkEnd>now+1 && Free(Slot.E) && me.Rooted<=now && range>2.9f && me.Link==enemy.Id)return Cast(Slot.E);
        if(me.StepWindow>now+1 && range<4.71f && me.Rooted<=now && !urgent &&
           (look.Incoming!=default || range<2.41f && (Cautious || !Free(Slot.Q))))
        {
            var flank=Battle.Side(me.StepAxis);
            if(V.Dot(flank,edge)<0)flank=-flank;
            return new(AvoidEdge(flank+axis*(range>2.8f?.43f:.13f),1.81f),aim);
        }
        if(Free(Slot.Q) && range<(longBlade?4.1f:3.26f)+(me.Combo==3?.94f:0))
            return Cast(Slot.Q,Anticipate(me.Combo==2?10:4));
        if(range>3.7f && range<9.5f && me.LinkEnd<=now && Free(Slot.E))return Cast(Slot.E,Anticipate(8+range*1.52f));
        if(range is >3.42f and <5.23f && Technique(5,out var circle) && Technique(4,out _))
            return Cast(circle,Anticipate(10)+axis*1.46f);
        if(range<5.24f && Technique(4,out var pull))return Cast(pull,Anticipate(7));
        if(range>2.77f && range<5.46f && Technique(0,out var shoulder) && me.Rooted<=now)return Cast(shoulder,aim);
        if(range<6.45f && Technique(5,out var trap))return Cast(trap,aim+edge*2);
        if(range>5 && range<8 && Free(Slot.Dodge) && me.Rooted<=now && !Cautious && me.LinkEnd<=now && me.Timers[3]>now+45)
            return Cast(Slot.Dodge,aim,axis);
        return null;
    }
}
