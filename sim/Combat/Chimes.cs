#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    void SingBow(Unit u,ActionState a,int bonus)
    {
        var dir=V.DistanceSquared(a.Goal,a.Origin)>1?Normal(a.Goal-u.At,a.Direction):a.Direction;
        Fire(u,ShotKind.Bell,u.At,dir,NoteSpeed,NoteReach,.93f,86+bonus,true);
        if(Owned(u,FieldKind.Echo) is not {} echo || !echo.Active(Now) ||
            V.DistanceSquared(echo.A,u.At)>13*13 || !Ground.Visible(echo.A,u.At))return;
        echo.End=Now;
        var other=Normal(a.Goal-echo.A,dir);
        Fire(u,ShotKind.Bell,echo.A,other,NoteSpeed,NoteReach,.71f,48,true,true);
        Emit(Spark.Canon,u,echo.A,other,48,slot:Slot.Q);
    }

    void SeedFlower(Unit u,ActionState a)
    {
        if(Owned(u,FieldKind.Blossom) is Field previous)previous.End=Now;
        var flower=Make(u,FieldKind.Blossom,a.Goal,a.Goal,FlowerRadius,FlowerLife,69);
        foreach(var v in Actors)
            if(Enemies(u,v) && flower.Contains(v.At) && Ground.Visible(u.At,v.At))
                Hit(u,v,38);
        Emit(Spark.Sow,u,a.Goal,a.Direction,FlowerLife,slot:Slot.W);
    }

    void RingFlower(Unit u,V from,V to)
    {
        if(Owned(u,FieldKind.Blossom) is not {} f || !f.Active(Now) ||
           LineDistance(f.A,from,to)>FlowerCenter || !Ground.Visible(to,f.A))return;
        // A canon, its main note and a returning bell can enter this
        // circle in the same frame. Only the first one opens it.
        f.End=Now;
        int previous=effectActor;
        var slot=effectSource;
        effectActor=u.Id;effectSource=Slot.W;
        Emit(Spark.Daybreak,u,f.A,to-from,f.Power,slot:Slot.W);
        foreach(var v in Actors)
        {
            if(!v.Alive || !f.Contains(v.At) || !Ground.Visible(f.A,v.At))continue;
            if(v.Side==u.Side)SongWard(u,v,58,108);
            else if(Enemies(u,v))HitFrom(u,v,f.Power,true,false,f.A);
        }
        effectActor=previous;effectSource=slot;
    }

    void RetrieveBell(Unit u,ActionState a)
    {
        if(Owned(u,FieldKind.Resonance) is not Field f || !f.Active(Now) || !Ground.Visible(f.A,u.At))
        {
            Emit(Spark.Obstructed,u,a.Goal,a.Direction);return;
        }
        f.End=Now;
        bool strong=a.Charge==2;
        var from=a.Goal;var end=a.Origin;
        Emit(Spark.RecallBell,u,from,end-from,strong?2:1,slot:Slot.E);
        RingFlower(u,from,end);
        foreach(var v in Actors)
        {
            if(!v.Alive || LineDistance(v.At,from,end)>BellWidth || !Ground.Visible(from,v.At))continue;
            if(v.Side==u.Side)
            {
                SongWard(u,v,strong?69:44,96);
                continue;
            }
            if(!Enemies(u,v) || !HitFrom(u,v,58+(a.Charge>0?26:0),true,false,from,end-from,(int)ActionStep.Follow))continue;
            if(v.Alive)Chime(u,v);
            if(strong && v.Alive && Disable(u,v,34,true))
                Emit(Spark.PerfectReturn,u,v.At,end-from,v.Rooted-Now,v.Id,Slot.E);
        }
    }

    void SongArt(Unit u,ActionState a)
    {
        int tech=u.Build.Technique(a.Slot);
        switch(tech)
        {
            case 0:
            case 1:
                var ally=At(a.Target);
                bool selected=ally!=null && ally.Side==u.Side;
                if(selected && (!ally!.Alive || V.Distance(u.At,ally.At)>8 || !Sight(u,ally)))
                {Emit(Spark.Miss,u,a.Goal,u.Face);break;}
                var who=selected?ally:Nearest(u,a.Goal,1.36f,true);
                if(who==null || V.Distance(u.At,who.At)>8 || !Sight(u,who))who=u;
                if(tech==0)
                {
                    bool cleanse=who.Slow>Now;
                    who.Slow=0;who.SnareGuard=Math.Max(who.SnareGuard,Now+60);
                    SongWard(u,who,cleanse?58:32,86);
                    Emit(Spark.Break,u,who.At,default,0,who.Id);
                }
                else
                {
                    who.Quick=Math.Max(who.Quick,Now+117);
                    u.QuietUntil=Now+5;u.BeatEnd=u.QuietUntil+129;
                    Emit(Spark.March,u,who.At,who.At-u.At,117,who.Id);
                }
                break;
            case 2:
                if(Nearest(u,a.Goal,1.19f) is Unit enemy)
                {
                    bool broken=Interrupt(u,enemy,25);
                    if(Hit(u,enemy,broken?73:39))
                        Emit(Spark.BreakVoice,u,enemy.At,u.Face,broken?1:0,enemy.Id);
                }
                else Emit(Spark.Miss,u,a.Goal,u.Face);
                break;
            case 3:
                var memory=Nearest(u,a.Goal,1.72f)?.At??a.Goal;
                Make(u,FieldKind.Echo,memory,memory,.74f,178);
                Emit(Spark.Canon,u,memory,a.Direction,0);
                break;
            case 4:
                bool trail=Owned(u,FieldKind.Trail) is Field road && road.Active(Now) && road.Contains(u.At);
                if(trail)SongWard(u,u,55,96);
                Emit(Spark.March,u,u.At,u.At-a.Origin,trail?2:1,u.Id);
                break;
            case 5:
                Make(u,FieldKind.Refrain,u.At,u.At,2.8f,187,86);
                Emit(Spark.Refrain,u,u.At);break;
        }
    }

    void LeaveRefrain(Unit u,Field f)
    {
        Emit(Spark.Refrain,u,f.A,default,f.Power,slot:f.Source);
        foreach(var v in Actors)
        {
            if(!v.Alive || !f.Contains(v.At) || !Ground.Visible(f.A,v.At))continue;
            if(v.Side==u.Side)Motif(u,v,f.Power);
            if(!Enemies(u,v))continue;
            if(HitFrom(u,v,51,true,false,f.A) && v.Alive)Push(u,v,Normal(v.At-f.A,u.Face)*1.69f);
        }
        if(!f.Contains(u.At) && V.DistanceSquared(u.At,f.A)<9*9 && Ground.Visible(u.At,f.A))Motif(u,u,56);
    }
}
