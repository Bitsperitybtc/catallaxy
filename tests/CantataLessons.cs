#nullable enable
using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void CantataLessons()
    {
        int initial=checks,passed=0,failed=0;
        void Try(int part,int delay=0,int miss=0,Profile profile=Profile.Mouse,Layout layout=Layout.Direct)
        {
            var training=new Practice(Kind.Sera,default,Exercise.Master,lesson:part);
            var teacher=training.Course!;
            var u=training.Me;var v=training.Rival;
            V start=u.At,mark=v.At;
            var map=new Keymap(profile,layout);
            Test(v.Kind==Kind.Liora && u.Build==new Loadout(4,2,1,2,3),"Sera rehearsal");
            for(int t=1;t<=delay+460 && !teacher.Done;t++)
            {
                int n=t-delay;
                V aim=v.At,move=default;
                Slot skill=Slot.None;
                var edge=InputEdge.None;
                if(part==0)
                {
                    if(n==12){skill=Slot.W;aim=miss==1?u.At:new(1.91f,-.57f);}
                    if(n==63 && miss!=2){skill=miss==3?Slot.E:Slot.Q;if(miss==4)aim=u.At-V.UnitX*5;}
                }
                if(part==1)
                {
                    if(n==12){skill=Slot.E;aim=miss==1?u.At:new(3.84f,-1.7f);}
                    if(n>=24 && n<59 && miss!=2)move=V.UnitY;
                    if(n==(miss==3?48:miss==4?82:67) && miss!=5)skill=miss==6?Slot.W:Slot.E;
                }
                if(part==2)
                {
                    if(n==12){skill=Slot.F;aim=miss==1?v.At:new(1.07f,3.04f);}
                    if(n==(miss==2?34:66) && miss!=3){skill=miss==4?Slot.Q:Slot.D;if(miss==5)aim=u.At;}
                    if(n==92 && miss!=6){skill=miss==7?Slot.W:Slot.Q;if(miss==8)aim=u.At-V.UnitX*5;}
                }
                if(part==3)
                {
                    if(n==12)skill=Slot.R;
                    if(n==(miss==1?24:56) && miss!=2){skill=Slot.R;if(miss==3)aim=u.At;}
                    if(n==(miss==4?96:117) && miss!=5){skill=Slot.R;if(miss==6)aim=u.At;}
                    if(n==81 && miss==7)edge=InputEdge.Stop;
                }
                if(miss==20 && n==1)skill=Slot.Dodge;
                training.Step(new(move,aim,skill,Number:t,Edge:edge));
                if(n<=0)Test(!teacher.Done && u.At==start && u.Hp==u.MaxHp && v.At==mark,"wait for the singer");
                if(!teacher.Done)
                {
                    string label=teacher.Aim(map);
                    Test(label.Length>4 && !label.Contains("–") && teacher.Help(map).Length>6,"cantata instructions");
                    if(teacher.Guide is {} path)Test(float.IsFinite(path.a.X+path.a.Y+path.b.X+path.b.Y),"guide on ground");
                }
            }
            Test(teacher.Done && teacher.Passed==(miss==0) && teacher.Message.Length>4 && teacher.Next==(miss==0?part+1:part),
                $"cantata lesson part={part} miss={miss} step={teacher.Stage} delay={delay} {teacher.Message}");
            if(teacher.Passed)passed++;else failed++;
        }
        for(int i=0;i<4;i++)
        {
            foreach(int delay in new[]{0,541})
                foreach(var profile in new[]{Profile.Mouse,Profile.Wasd})
                    foreach(var layout in new[]{Layout.Direct,Layout.Shift})
                        Try(i,delay,profile:profile,layout:layout);
            Try(i,miss:20);
            int n=i switch {0=>4,1=>6,2=>8,_=>7};
            for(int j=1;j<=n;j++)Try(i,miss:j);
        }
        Console.WriteLine($"LESSONS_CANTATA checks={checks-initial} passed={passed} failed_attempts={failed}");
    }
}
