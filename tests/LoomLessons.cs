#nullable enable
using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void LoomLessons()
    {
        int initial=checks,success=0,errors=0;
        void Try(int part,int delay=0,int miss=0,Profile profile=Profile.Mouse)
        {
            var training=new Practice(Kind.Iven,default,Exercise.Master,lesson:part);
            var teacher=training.Course!;
            var u=training.Me;var v=training.Rival;
            V start=u.At,mark=v.At;
            var map=new Keymap(profile);
            var first=part==2?start+new V(2.84f,-1.7f):mark-new V(0,3.68f);
            var second=part==2?start+new V(6.7f,-3.85f):mark+new V(0,3.68f);
            for(int t=1;t<=delay+800 && !teacher.Done;t++)
            {
                int n=t-delay;
                V aim=v.At;
                Slot skill=Slot.None;
                if(part==0)
                {
                    if(n==12)
                    {
                        skill=Slot.E;
                        aim=miss==1?mark+V.UnitY*4:miss==2?start+V.UnitX:mark+V.UnitX*1.76f;
                    }
                }
                else
                {
                    if(n==12){skill=Slot.W;aim=miss==1?v.At:first;}
                    if(n==39 && miss!=2){skill=part==2?Slot.W:Slot.E;aim=miss==3?start:second;}
                    if(n==74 && miss!=4){skill=Slot.Q;aim=miss==5?start-V.UnitX:first;}
                    if(n==(miss==6?91:112) && miss!=7){skill=Slot.Q;aim=miss==8?first-V.UnitX*5:v.At;}
                    if(part==3)
                    {
                        if(n==(miss==9?144:176) && miss!=10){skill=Slot.E;aim=miss==11?mark:v.At;}
                        if(n==211 && miss!=12)skill=Slot.R;
                    }
                }
                if(miss==20 && n==1)skill=Slot.Dodge;
                training.Step(new(default,aim,skill,Number:t));
                if(n<=0)Test(!teacher.Done && u.At==start && u.Hp==u.MaxHp && v.At==mark,"wait for the mage");
                if(!teacher.Done)
                {
                    Test(teacher.Aim(map).Length>4 && teacher.Help(map).Length>6,"loom instructions");
                    if(teacher.Guide is {} path)Test(float.IsFinite(path.a.X+path.a.Y+path.b.X+path.b.Y),"guide on ground");
                }
            }
            Test(teacher.Done && teacher.Passed==(miss==0) && teacher.Message.Length>4 && teacher.Next==(miss==0?part+1:part),
                $"loom lesson part={part} miss={miss} step={teacher.Stage} delay={delay} {teacher.Message}");
            if(teacher.Passed)success++;else errors++;
        }
        for(int i=0;i<4;i++)
        {
            foreach(int delay in new[]{0,541})
                foreach(var profile in new[]{Profile.Mouse,Profile.Wasd})Try(i,delay,profile:profile);
            Try(i,miss:20);
            int n=i==0?2:i==3?12:8;
            for(int j=1;j<=n;j++)
            {
                if(j==6 && i!=2)continue;
                Try(i,miss:j);
            }
        }
        Console.WriteLine($"LESSONS_LOOM checks={checks-initial} passed={success} failed_attempts={errors}");
    }
}
