using System;
using Godot;
using Catallaxy.World;
using static System.MathF;

namespace Catallaxy.Play;

internal partial class Overlay
{
    static readonly Button[] LessonButtons=[Button.E,Button.E,Button.Q,Button.W,Button.D,Button.Q,Button.F];
    void ChainHud(ChainLesson lesson)
    {
        if(Pad.Panel is not Layer.Game)return;
        var step=lesson.Step;
        var foe=Game.Room!.Rival;
        bool miss=step==Beat.Miss,ended=lesson.Ended;
        int n=lesson.Passed;
        var hue=miss?rose:ended?mint:gold;
        Box(new(397,16,646,89),Fade(ink,.94f),border,10);
        bool hasTech=Keys.Variant!=Layout.Reference;
        string advice=step switch {
            Beat.Hook=>"Bannkette auf Veyra richten",
            Beat.Follow=>"Noch einmal drücken und nachziehen",
            Beat.First=>"Veyra mit dem ersten Hieb markieren",
            Beat.Guard=>"Ihren Stoß kurz vor dem Treffer parieren",
            Beat.Shoulder=>"Nach dem Konter durch Veyra stoßen",
            Beat.Second=>"Umdrehen und den zweiten Hieb treffen",
            Beat.Catch=>lesson.Remaining>33?"Auf Ivens Splitter warten":"Den Splitter mit der Klinge fangen",
            _=>lesson.Message
        };
        bool armed=step is Beat.Guard && !foe.Action.Ready || step is Beat.Catch &&
            (!lesson.Caster.Action.Ready || lesson.Flying);
        string Fn(int n)=>Keys.Shortcut("F"+n);
        LabelAt(!hasTech?$"{Fn(4)}   ·   Techniken einschalten":advice,720,39,19,hue,true,1,599);
        for(int i=0;i<LessonButtons.Length;i++)
        {
            float x=453+i*89;
            bool next=i==n;
            var col=i<n?mint:next?hue:muted;
            if(armed && next)col=rose.Lightened(.3f);
            if(i>0)Line(new(x-55,77),new(x-34,77),Fade(i<=n?mint:muted,.64f));
            var slot=LessonButtons[i];
            bool casting=Me.LastAttempt is {Result:Outcome.Started} a && (int)a.Slot==(int)slot &&
                Now-a.Started<19 && (next || i+1==n);
            Box(new(x-33,61,66,32),casting?Fade(col,.41f):next?new Color("284049"):slate,
                next || casting?col:Fade(col,.48f),5,next?2:1);
            LabelAt(Keys.Label(slot),x,77,18,col,false,1,59);
            if(i<n)Diamond(new(x+26,61),5,mint);
        }
        if(!ended)
        {
            var target=step==Beat.Catch?lesson.Caster:foe;
            var tint=armed?rose:gold;
            if(Game.Figures.TryGetValue(target.Id,out var model) && model.Parent.Visible && target.MarkEnd<=Now)
            {
                var h=Game.Screen(target.At,2.52f)+new Vector2(0,-9+3*Sin(Now*.11f));
                DrawPolyline([h+new Vector2(-8,-7),h,h+new Vector2(8,-7)],ink,6,true);
                DrawPolyline([h+new Vector2(-8,-7),h,h+new Vector2(8,-7)],tint,3,true);
            }
            if(step==Beat.Guard)ShowWindup(Game.Room);
            else if(step==Beat.Catch && armed)
            {
                Box(new(1114,22,295,58),Fade(ink,.94f),rose);
                LabelAt("Iven schießt",1261,51,21,pale,true,1);
            }
            if(step is Beat.Follow or Beat.Second or Beat.Shoulder)
                Meter(new(433,98,574,4),lesson.Remaining/(float)Max(1,lesson.Remaining+Now-lesson.Since),hue);
        }
        if(!Game.ScriptedTechnique || Options.Has("--tech-slow"))
        {
            Box(new(401,589,638,45),Fade(ink,.91f),border);
            string speed=Game.LessonSlow?"Normales Tempo":"Zeitlupe";
            LabelAt($"{Fn(7)}   Neu     ·     {Fn(8)}   {speed}     ·     {Fn(4)}   Belegung     ·     {Fn(5)}   Frei",720,611,16,muted,false,1,596);
            if(Game.LessonSlow)TextAt("Halbes Tempo",new(162,116),16,gold,true,1,226,true);
            if(Me.LastAttempt is {Result:not (Outcome.None or Outcome.Started or Outcome.Buffered)} a && Now-a.Arrived<55 && !ended)
                TextAt(Problem(a.Result),new(720,550),17,rose,false,1,500,true);
        }
    }
}
