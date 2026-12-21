#nullable enable
using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static CombatLesson TryBowLesson(int chapter,int delay=0,int miss=0,int side=1)
    {
        var training=new Practice(Kind.Liora,Loadout.Template(2),Exercise.Master,lesson:chapter);
        var course=training.Course!;
        var u=training.Me;var v=training.Rival;
        var origin=u.At;
        var map=new Keymap(side>0?Profile.Mouse:Profile.Wasd);
        Test(u.Build==CombatLesson.Build(Kind.Liora) && v.Kind==Kind.Iven && training.Battle.Training,"new training instances");
        for(int tick=1;tick<=520+delay && !course.Done;tick++)
        {
            int age=tick-delay;
            Order cmd=new(default,v.At,Number:tick);
            if(age>0)
            {
                if(chapter==3)
                {
                    if(age==1 || age==19 && miss!=1)cmd=cmd with {Cast=Slot.R};
                }
                else
                {
                    if(chapter!=1 && age==1)cmd=cmd with {Cast=Slot.W,Aim=miss==1?new(6,5):v.At};
                    if(chapter==0)
                    {
                        if(age is >=37 and <=77 && miss!=2)cmd=cmd with {Move=V.UnitY*side};
                        if(age==81 && miss!=3)cmd=cmd with {Attack=true};
                    }
                    else
                    {
                        int start=chapter==1?1:38;
                        int d=age-start;
                        int release=miss switch {2=>36,3=>39,4=>52,_=>44};
                        if(d>=0 && d<release)cmd=cmd with {Drawing=true};
                        if(d==33 && miss!=2)cmd=cmd with {Cast=Slot.E,Move=V.UnitY*side};
                        if(d==release)cmd=cmd with {Cast=Slot.Q,Aim=miss==5?new(-6,0):v.At};
                        if(d is >=64 and <=106 && miss!=6)cmd=cmd with {Move=-V.UnitY*side};
                        if(d==111)cmd=cmd with {Attack=true};
                    }
                }
            }
            if(miss==7 && age==1)cmd=new(default,v.At,chapter==1?Slot.E:Slot.Q,Number:tick);
            if(miss==8 && age==1)cmd=new(default,v.At,Drawing:true,Number:tick);
            training.Step(cmd);
            if(age<=0)Test(!course.Done && u.At==origin && u.Hp==u.MaxHp,"the course waits until the player acts");
            if(!course.Done)
            {
                Test(course.Aim(map).Length>4 && course.Help(map).Length>5,"actionable instruction");
                if(course.Guide is {} path)
                    Test(float.IsFinite(path.a.X+path.a.Y+path.b.X+path.b.Y),"finite guide");
            }
        }
        Test(course.Done && course.Message!="" && course.Passed==(miss==0),
            $"wind lesson {chapter}/{miss} stage={course.Stage} {course.Message} d={delay} direction={side}");
        Test(course.Next==(miss==0?course.Index+1:course.Index),"restart returns to current stage");
        return course;
    }
    internal static void Lessons()
    {
        int initial=checks;
        for(int i=0;i<CombatLesson.Count;i++)
        {
            foreach(int delay in new[]{0,197})
            foreach(int side in new[]{-1,1})
                TryBowLesson(i,delay,side:side);
        }
        foreach(int miss in new[]{1,2,3})TryBowLesson(0,miss:miss);
        foreach(int miss in new[]{2,3,4,5})TryBowLesson(1,miss:miss);
        foreach(int miss in new[]{1,2,3,4,5,6})TryBowLesson(2,miss:miss);
        TryBowLesson(3,miss:1);
        for(int chapter=0;chapter<4;chapter++)
        {
            TryBowLesson(chapter,miss:7);
            if(chapter!=1)TryBowLesson(chapter,miss:8);
        }
        Console.WriteLine($"LESSONS_WIND checks={checks-initial} passed=16 failed_attempts=21");
        SwordLessons();
        LoomLessons();
        CantataLessons();
        Console.WriteLine($"LESSONS_OK checks={checks-initial}");
    }
}
