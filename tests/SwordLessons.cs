#nullable enable
using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void SwordLessons()
    {
        int initial=checks,success=0,errors=0;
        void Try(int part,int delay=0,int miss=0,int side=1)
        {
            var training=new Practice(Kind.Kael,default,Exercise.Master,lesson:part);
            var teacher=training.Course!;
            var u=training.Me;var v=training.Rival;
            V start=u.At,mark=v.At;
            var map=new Keymap(side>0?Profile.Mouse:Profile.Wasd);
            for(int t=1;t<=delay+875 && !teacher.Done;t++)
            {
                int n=t-delay;
                V aim=v.At;
                V walk=default;
                Slot skill=Slot.None;
                if(part is 0 or 3)
                {
                    if(n==10)skill=Slot.R;
                    if(n==(miss==1?33:64) && miss!=2)skill=Slot.W;
                    if(n==90 && miss!=3){skill=Slot.W;if(miss==4)aim=mark+V.UnitY*7;}
                    if(part==3)
                    {
                        if(n==120 && miss!=5)skill=Slot.E;
                        if(n==126 && miss!=6)skill=Slot.Q;
                        if(n==(miss==7?146:181) && miss!=8)
                        {skill=Slot.R;if(miss==9)aim=mark;}
                    }
                }
                if(part==1)
                {
                    if(n==12){skill=Slot.E;if(miss==1)aim=mark+V.UnitY*6;}
                    if(n==45 && miss!=2)skill=Slot.E;
                    if(n==(miss==3?46:51) && miss!=4){skill=Slot.Q;if(miss==5)aim=start-V.UnitX*5;}
                }
                if(part==2)
                {
                    if(n==12){skill=Slot.Q;if(miss==1)aim=start-V.UnitX;}
                    if(n==49 && miss!=2){skill=Slot.Q;if(miss==3)aim=start-V.UnitX;}
                    if(n is >=61 and <72 && miss!=4)walk=miss==5?V.UnitX:V.UnitY*side;
                }
                if(miss==20 && n==1)skill=Slot.Dodge;
                training.Step(new(walk,aim,skill,Number:t));
                if(n<=0)Test(!teacher.Done && u.At==start && u.Hp==u.MaxHp && v.At==mark,"wait for the student");
                if(!teacher.Done)
                {
                    Test(teacher.Aim(map).Length>4 && teacher.Help(map).Length>6,"sword instructions");
                    if(teacher.Guide is {} path)Test(float.IsFinite(path.a.X+path.a.Y+path.b.X+path.b.Y),"guide on ground");
                }
            }
            Test(teacher.Done && teacher.Passed==(miss==0) && teacher.Message.Length>4 && teacher.Next==(miss==0?part+1:part),
                $"sword lesson part={part} miss={miss} step={teacher.Stage} delay={delay} side={side} {teacher.Message}");
            if(teacher.Passed)success++;else errors++;
        }
        for(int i=0;i<4;i++)
        {
            foreach(int delay in new[]{0,541})
                foreach(int direction in new[]{-1,1})Try(i,delay,side:direction);
            Try(i,miss:20);
            int n=i==3?9:i==0?4:5;
            for(int j=1;j<=n;j++)Try(i,miss:j);
        }
        Console.WriteLine($"LESSONS_SWORD checks={checks-initial} passed={success} failed_attempts={errors}");
    }
}
