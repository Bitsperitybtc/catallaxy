using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// Observe the normal attack, the moment the actual projectile leaves the
// hand, its contact and the first physical step. No changes to the arena.
internal sealed class Footwork
{
    internal int Good,Best,Releases,Feints,Delta,Stamp=-100;
    internal string Caption="";
    internal bool Clean;
    int release=-100,step=-1;
    bool contact,open;
    internal void Observe(Battle b,Unit hero)
    {
        void Result(string caption,bool clean=false)
        {
            Clean=clean;Caption=caption;Stamp=b.Now;
            Good=clean?Good+1:0;Best=Math.Max(Best,Good);
            open=false;
        }
        foreach(var f in b.Events)
        {
            if(f.Actor!=hero.Id || f.Slot!=Slot.Basic)continue;
            switch(f.Spark)
            {
                case Spark.Windup:if(!Clean)Stamp=-100;break;
                case Spark.Cancel:
                    Feints++;Result("Zu früh   ·   Angriff abgebrochen");break;
                case Spark.Cut:case Spark.Cast:
                    release=b.Now;Releases++;open=true;step=-1;contact=false;break;
                case Spark.Contact:if(open)contact=true;break;
            }
        }
        if(!open)return;
        if(step<0 && hero.LastMove!=default && V.DistanceSquared(hero.At,hero.Prev)>.001f)
            step=b.Now-release;
        if(contact && step>0)
        {
            Delta=step;
            if(step<=15)Result($"Treffer   ·   Schritt nach {Math.Round(step*1000d/60)} ms",true);
            else Result("Zu spät   ·   Laufe gleich nach dem Aufleuchten");
        }
        else if(b.Now-release>=24)
            Result(contact?"Schritt fehlt   ·   Nach dem Angriff laufen":"Verfehlt   ·   Achte auf die Flugbahn");
    }
}

internal partial class Playfield
{
    internal Footwork? Steps;
}

internal partial class Overlay
{
    void FootworkPanel(Footwork f)
    {
        if(Pad.Panel!=Layer.Game)return;
        using var scale=Dock(new(720,22));
        Box(new(477,22,486,113),Fade(ink,.958f),Fade(gold,.84f),8);
        LabelAt("Treffen und ausweichen",498,45,19,pale,true);
        for(int i=0;i<3;i++)
        {
            var p=new Vector2(881+23*i,45);
            Diamond(p,8,i<f.Good?mint:border);
            Diamond(p,5,i<f.Good?pearlBlue:slate);
        }
        LabelAt(Keys.Label(Button.AttackMove)+" auf den Boden nahe am Ziel drücken",498,74,16,white,false,0,448);
        bool message=Now-f.Stamp<71;
        string run=Keys.Profile==Profile.Wasd?"WASD":Keys.Label(Button.Move);
        string hint=f.Good>=3?$"Serie {f.Good}   ·   Weiter so   ·   {Keys.Shortcut("F8")} zum Beenden":
            message?f.Caption:$"Beim weißen Blitz mit {run} loslaufen";
        LabelAt(hint,498,106,17,f.Good>=3 || f.Clean && message?mint:message?rose:gold,false,0,444);
    }

    // Two converging tips meet at the release. The smaller return arc
    // tracks the actual basic attack timer, independent of movement.
    void ReleaseBand()
    {
        if(!Me.Alive || Game.Demo || Pad.Panel!=Layer.Game || Me.Kit==null)return;
        int cancel=-1000,release=-1000;
        var events=Game.Feedback;
        for(int i=events.Count-1;i>=0;i--)
        {
            var f=events[i];
            if(f.Actor!=Me.Id || f.Slot!=Slot.Basic)continue;
            if(f.Spark==Spark.Cancel){cancel=f.Tick;break;}
            if(f.Spark is Spark.Cut or Spark.Cast){release=f.Tick;break;}
        }
        var a=Me.Action;
        bool wind=a.Slot==Slot.Basic && !a.Landed && a.Impact>Now;
        int since=Now-release,until=Me.Timers[(int)Slot.Basic]-Now;
        if(!wind && Now-cancel is >=0 and <26)
        {
            if(Game.Steps==null && Now-cancel<25)
                TextAt("Abbruch",Point(Me.At)+new Vector2(0,39),15,Fade(rose,1-Mathf.SmoothStep(13,25,Now-cancel)),false,1,118,true);
            return;
        }
        if(!wind && (since>Me.Kit.Interval || until<0))return;
        const float span=PI*.325f;
        var p=Point(Me.At+V.UnitY*1.11f);
        var arc=Ring(Me.At,1.11f,.017f,26,PI*.5f-span,2*span);
        DrawPolyline(arc,Fade(ink,.96f),6,true);
        if(wind)
        {
            float t=1-(a.Impact-Now)/(float)Math.Max(1,a.Impact-a.Start);
            for(int i=-1;i<=1;i+=2)
            {
                var r=Ring(Me.At,1.11f,.017f,13,PI*.5f+span*i,-span*(.09f+.91f*t)*i);
                DrawPolyline(r,gold,2.9f,true);
                Diamond(r[^1],3.7f,pale);
            }
            Diamond(p,4.2f,gold);Diamond(p,2.2f,ink);
        }
        else
        {
            float t=1-Math.Clamp(until/(float)Math.Max(1,Me.Kit.Interval-Catalog.Basic.Impact),0,1);
            DrawPolyline(arc,Fade(mint,.39f),1.85f,true);
            if(t>.01f)DrawPolyline(Ring(Me.At,1.11f,.017f,23,PI*.5f-span,2*span*t),pearlBlue,2.7f,true);
            float flash=1-Mathf.SmoothStep(1,10,since);
            if(flash>0)
            {
                if(!Config.Reduced)Light(p,38*flash,Fade(mint,flash));
                Diamond(p,8.5f*flash,ink);Diamond(p,6.7f*flash,white);
                DrawPolyline(arc,Fade(white,flash),3.7f,true);
            }
        }
    }
}
