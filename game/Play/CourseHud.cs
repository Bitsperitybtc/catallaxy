using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    internal void CourseContinue(bool repeat=false)
    {
        if(Room?.Course is not CombatLesson step)return;
        if(!repeat && step is {Passed:true,Last:true})Train(Hero.Kind,Exercise.Free);
        else Train(Hero.Kind,Exercise.Master,lesson:repeat?step.Index:step.Next);
    }
}

internal partial class Overlay
{
    void CourseHud(CombatLesson course)
    {
        if(Pad.Panel!=Layer.Game)return;
        bool done=course.Done;
        var tone=done?course.Passed?mint:rose:gold;
        if(course.Guide is {} points)
        {
            void Destination(V site)
            {
                var shade=course.Stage==0?gold:windGreen;
                float r=.61f;
                Disc(site,r,Fade(ink,.89f),.096f,4);
                Disc(site,r,shade,.086f,1.9f);
                var center=Point(site);
                if(course.Stage==0)return;
                float beat=Config.Reduced?0:MathF.Sin(Now*.08f)*2;
                var dir=(center-Point(Me.At)).Normalized();var side=dir.Orthogonal();
                for(int j=0;j<2;j++)
                {
                    var p=center+dir*(beat+j*7);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        var tail=p-dir*7+side*7*sign;
                        Line(tail,p,ink,4.4f);
                        Line(tail,p,shade,2.1f);
                    }
                }
            }
            Destination(points.a);
            if(points.a!=points.b)Destination(points.b);
        }
        string use=Keys.Label(Button.Use);
        string pace=Keys.Shortcut("F8")+(Game.LessonSlow?"    Volles Tempo":"    Zeitlupe");
        string submit=course.Passed?course.Last?"Frei spielen":"Weiter":"Neu versuchen";
        using(Dock(new(720,20)))
        {
            Box(new(397,20,646,110),Fade(ink,.953f),border,10,1.6f);
            LabelAt(Me.Kind+"   /   "+course.Title,415,42,18,tone,true,0,427);
            for(int i=0;i<CombatLesson.Count;i++)
            {
                var at=new Vector2(936+i*24,42);
                Diamond(at,8,i<course.Index?mint:i==course.Index?tone:border);
                if(i==course.Index && !course.Passed)Diamond(at,4,ink);
            }
            if(done)
            {
                LabelAt(course.Message,720,77,20,tone,true,1,607);
                LabelAt(course.Passed?course.Last?"Meisterprobe abgeschlossen":"Geschafft":"Direkt noch einmal probieren",720,107,16,pale,false,1,584);
            }
            else
            {
                LabelAt(course.Aim(Keys),720,75,20,white,true,1,603);
                LabelAt(course.Help(Keys),720,105,16,pale,false,1,603);
                if(course.Deadline>Now && course.Deadline>course.Begin)
                {
                    float f=(course.Deadline-Now)/(float)(course.Deadline-course.Begin);
                    Meter(new(413,121,614,3),f,f<.24f?rose:gold);
                }
            }
        }
        using(Dock(new(1412,20)))
        {
            Btn(1158,20,254,36,use+"   "+(done?submit:"Neu starten"),()=>Game.CourseContinue(),done);
            Btn(1158,63,254,34,pace,()=>Game.LessonSlow=!Game.LessonSlow,Game.LessonSlow);
            Btn(1158,104,254,34,Keys.Shortcut("F5")+"    Freies Training",()=>Game.Train(Me.Kind,Exercise.Free));
            if(course.Passed)Btn(1158,145,254,34,"Noch einmal",()=>Game.CourseContinue(true));
        }
        using(Dock(new(26,20)))
        {
            Box(new(26,20,232,72),Fade(ink,.927f),border,10);
            LabelAt($"Meisterprobe    {course.Index+1} / {CombatLesson.Count}",42,43,19,pale,true,0,195);
            LabelAt(Game.LessonSlow?"Halbes Tempo":ProfileName,42,71,16,Game.LessonSlow?gold:muted,false,0,195);
        }
    }
}
