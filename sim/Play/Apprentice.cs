#nullable enable
using System;
using System.Numerics;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public record Lesson(int Slot,V At,int Until);
public static class Mastery
{
    public static bool Missing(Character d,int slot)=>(d.WorldSkills & (1<<slot))==0;
    public static int Capacity(int level)=>level<2?0:Math.Min(6,level);
    public static int Open(Character d)=>Capacity(d.Level)-BitOperations.PopCount((uint)d.Learned);
    public static Loadout Suggest(int path,int budget)
    {
        var b=Loadout.Template(path);
        int[] steps=[4,2,1];
        var draft=new Loadout(0,0,0,b.First,b.Second);
        for(int i=0;i<3;i++)
        {
            int n=Math.Min(budget,steps[i]);budget-=n;
            draft=draft.Spend((path+i)%3,n);
        }
        return draft;
    }
    // The next sensible sheet of a character that plays itself.
    public static Loadout Suggest(Character d,int path)=>d.Sheeted?Sheet.Suggest(d.Build.Sheet?d.Build:Sheet.Novice(d.Kind),d.Experience):Suggest(path,d.Budget);
    public static bool Unspent(Character d)=>d.Sheeted?Suggest(d,0)!=d.Build:d.Build.Points<d.Budget;
    public static bool CanStudy(Character d,int slot)=>slot is 1 or 2 && d.Level>=slot+1;
    public static bool CanLearn(Character d,Loadout draft,out int known)
    {
        known=d.Learned;
        if(d.Sheeted)return d.Fits(draft);
        if(draft.Sheet)return false;
        if(!draft.Valid(d.Budget))return false;
        if(d.Level==1)return draft.First==0 && draft.Second==1;
        if(known==0 && draft.First/2!=draft.Second/2)return false;
        int learned=known|(1<<draft.First)|(1<<draft.Second);
        if(BitOperations.PopCount((uint)learned)>Capacity(d.Level))return false;
        known=learned;return true;
    }
}

public sealed partial class Realm
{
    void BeginLesson(Player p,int slot)
    {
        var u=p.Body;
        if(!Peace(p) || p.Casting!=null || !Province.Refuge(u.At))
        {p.Say(Time,"Eine Wegprobe beginnt am Wegstein");return;}
        if(!Mastery.CanStudy(p.Data,slot)){p.Say(Time,"Zuerst mehr Meisterschaft sammeln");return;}
        // Reversible, short field practice even when nobody else is online.
        foreach(var offset in new V[]{new(4.5f,-1.7f),new(-4.5f,1.7f),new(0,4.6f),new(0,-4.6f)})
        {
            var end=u.At+offset;
            if(!Landing(end) || !Terrain.Visible(u.At,end) || V.DistanceSquared(Terrain.Path(u,u.At,end),end)>.1f)continue;
            p.Trial=new(slot,end,Time+3600);
            p.Say(Time,slot==1?"Ein Wanderer wartet auf ein Zeichen":"Eine Spur führt zum markierten Ufer");
            return;
        }
        p.Say(Time,"Ein paar Schritte näher an den Stein");
    }
    void LessonAction(Player p,Request r)
    {
        if(p.Trial is not Lesson lesson || !Peace(p) || lesson.Until<=Time)return;
        var u=p.Body;
        bool passed=lesson.Slot switch {
            1=>r.Verb==Verb.Emote && r.Index==(int)Gesture.Wave && p.Gesture==Gesture.Wave && V.Distance(u.At,lesson.At)<1.9f,
            2=>r.Verb==Verb.Pin && V.Distance(r.Aim,lesson.At)<1.28f && V.Distance(u.At,lesson.At)<12,
            _=>false
        };
        if(!passed)return;
        p.Trial=null;
        if(Mastery.Missing(p.Data,lesson.Slot))
        {
            p.Data.WorldSkills|=1<<lesson.Slot;
            Advance(p,14);Change("lesson",p.Data.Id);
        }
        Sim.Emit(Spark.Rise,u,u.At);
        p.Say(Time,"Gelernt   ·   "+u.Kit!.Travel[lesson.Slot].Name+" im Weltrad",240);
    }
}
