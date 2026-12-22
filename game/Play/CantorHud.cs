using Catallaxy.World;
using Godot;
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay
{
    // Commands read from this image reach the offline simulation on its
    // next step. The server still decides when a network order arrives.
    readonly record struct Accent(int Pulse,bool Singing,bool Ready,bool Strong,bool Directed,int Until,int Length)
    {
        public bool Active=>Pulse!=0 || Singing || Until>=0;
        public float Progress=>Until<0?0:1-Math.Clamp(Until/(float)Length,0,1);
    }
    Accent CurrentAccent()
    {
        int now=Now+1;
        int pulse=Battle.NextPulse(Me,now);
        if(pulse!=0)
        {
            bool placed=Me.DirectedBeat==pulse;
            bool available=Battle.Conductible(Me,now);
            int length=pulse==Me.Action.Impact?pulse-Me.Action.Start:Battle.ChorusInterval(Me);
            return new(pulse,false,available,Battle.StrongCue(Me,now) || Me.StrongBeat==pulse,
                placed,Math.Max(0,pulse-now-Battle.ConductStart),length-Battle.ConductStart);
        }
        if(Me.Action.Slot==Slot.R)return new(0,false,false,false,false,-1,1);
        return new(0,Battle.Singing(Me,now),true,Battle.OnBeat(Me,now),false,
            Battle.BeatIn(Me,now),now<Me.QuietUntil?Battle.BeatPeriod:Battle.BeatPeriod-Battle.GoldLength);
    }

    void CantorBar()
    {
        var a=CurrentAccent();
        bool song=a.Pulse!=0;
        Color col=a.Strong?gold:!a.Ready?muted:a.Singing?mint:aqua;
        if(!a.Active || !Me.Alive){Meter(new(-127,-76,233,4),0,muted);return;}
        if(song)
        {
            int n=Me.Build.A==4?2:3;
            float w=234f/n;
            for(int i=0;i<n;i++)
            {
                int start=Me.Action.Impact+i*Battle.ChorusInterval(Me);
                var tone=start==a.Pulse?col:muted;
                Meter(new(-127+i*w,-76,w-3,4),start<=Now?1:start==a.Pulse?a.Progress:0,tone);
            }
        }
        else
        {
            for(int i=0;i<3;i++)
            {
                int start=Me.QuietUntil+i*Battle.BeatPeriod;
                bool passed=start+Battle.GoldLength<=Now+1;
                float k=start==Now+1+a.Until?a.Progress:Now+1>=start && !passed?1:0;
                Meter(new(-127+i*78,-76,75,4),passed?1:k,passed?muted:col);
            }
        }
        bool bell=Sim.Next(Me,Slot.E)==ActionStep.Follow && Me.Action.Slot!=Slot.R;
        string key=Keys.Label(song?Button.R:Button.E);
        string label=song?a.Directed?a.Strong?"Akzent gesetzt":"Schlag gesetzt":
            !a.Ready?"Schlag fest":a.Strong?key+"   Jetzt verstärken":Me.Build.C==4?"Auf Gold verstärken":key+"   Ziel verschieben":
            bell?(a.Strong?key+"   Jetzt binden":key+"   Bei Gold binden"):
            a.Strong?"Goldener Takt":a.Singing?"Verstärkt":"Takt halten";
        Box(new(-154,-141,308,36),Fade(ink,.958f),Fade(col,.82f),9,1.31f);
        TextAt(label,new(-57,-123),15,col,false,1,181);
        if(song)
        {
            int index=1+(a.Pulse-Me.Action.Impact)/Battle.ChorusInterval(Me);
            TextAt($"Schlag {index} / {(Me.Build.A==4?2:3)}",new(91,-123),15,pale,false,1,103);
        }
        else TextAt(a.Strong?"Tempo +":a.Until<0?"Nachklang":"bis zum Takt",new(91,-123),14,pale,false,1,109);
        Line(new(33,-133),new(33,-113),border);
        if(!song && !a.Strong && a.Until>0)
            Meter(new(48,-114,87,3),a.Progress,col);
    }

    void CantorWindow(Slot slot,Vector2 p)
    {
        var a=CurrentAccent();
        Color tone=a.Strong?gold:mint;
        float fraction=slot==Slot.E?(Me.AltEnd-Now)/(float)Battle.ReturnWindow:
            a.Pulse>0?(a.Pulse-Now)/(float)(a.Pulse==Me.Action.Impact?Me.Action.Impact-Me.Action.Start:Battle.ChorusInterval(Me)):0;
        Meter(new(p.X-22,-63,44,4),fraction,tone);
        if(slot==Slot.E && !Sim.CanReturn(Me))Box(new(p.X-26,-63,52,52),Fade(ink,.43f),rose,6,1.34f);
    }

    void SongGuide()
    {
        if(Pad.Panel!=Layer.Game || Me.Stunned>Now)return;
        var a=CurrentAccent();
        bool song=a.Pulse!=0,bell=!song && Sim.Next(Me,Slot.E)==ActionStep.Follow && Me.Action.Slot!=Slot.R;
        bool valid=!bell || Sim.CanReturn(Me);
        if(bell && Sim.Owned(Me,FieldKind.Resonance) is Field note && Pad.Aiming!=Slot.E)
        {
            var c=valid?a.Strong?gold:mint:rose;
            var dir=Battle.Normal(Me.At-note.A,Me.Face);
            var side=Battle.Side(dir)*Battle.BellWidth;
            // Keep the two edges distinct from the fixed Pilgrim trail.
            foreach(int i in new[]{-1,1})
            {
                var off=side*i;
                var start=Point(note.A+off);
                var finish=Point(Me.At+off);
                int count=Math.Clamp((int)(V.Distance(note.A,Me.At)/.54f),2,25);
                for(int j=0;j<count;j++)
                {
                    var p=start.Lerp(finish,(j+.16f)/count);
                    var q=start.Lerp(finish,(j+.8f)/count);
                    Line(p,q,Fade(ink,.64f),3.12f);
                    Line(p,q,Fade(c,.94f),1.69f);
                }
            }
        }
        if(song && a.Ready && Me.Build.C!=4)
        {
            var goal=Me.Action.Goal;
            var next=Sim.ConductPoint(Me,Game.Aim);
            var col=a.Strong?gold:mint;
            if(V.DistanceSquared(goal,next)>.01f)
            {
                var p=Point(goal);var q=Point(next);
                Line(p,q,ink,4.6f);Line(p,q,col,2.1f);
                Diamond(q,7.2f,ink);Diamond(q,5,col);
                // The dashed edge shows a possible next circle. The solid
                // edge is the one all combatants will actually be hit by.
                for(int j=0;j<20;j++)
                {
                    var arc=Ring(next,4.78f,.061f,4,j*Tau/20,.167f);
                    DrawPolyline(arc,Fade(ink,.67f),3.3f,true);
                    DrawPolyline(arc,Fade(col,.79f),1.6f,true);
                }
            }
        }
        if(!a.Active && !bell)return;
        if(!song && !bell && a.Until<0)return;
        Color tone=!valid?rose:a.Strong?gold:!a.Ready?muted:a.Singing?mint:aqua;
        var center=Point(Me.At)+Vector2.Down*(Game.Zoom*.79f+21);
        bool showKey=bell || song;
        float gap=showKey?20:7;
        for(int i=-1;i<=1;i+=2)
        {
            var start=center+Vector2.Right*(i*(gap+34));
            var end=center+Vector2.Right*(i*gap);
            var k=start.Lerp(end,a.Progress);
            Line(start,end,ink,6);Line(start,k,tone,2.41f);
            Diamond(k,5.2f,ink);Diamond(k,3.8f,tone);
        }
        if(showKey)
        {
            var box=new Rect2(center-new Vector2(17,11),new(34,22));
            Box(box,a.Strong && valid?gold:ink,tone,6,1.41f);
            TextAt(song && !a.Ready?a.Directed?"✓":"–":Keys.Label(song?Button.R:Button.E),center,15,
                a.Strong && valid?ink:white,false,1,28);
        }
        else
        {
            Diamond(center,a.Strong?9:6,ink);
            Diamond(center,a.Strong?7:4,tone);
        }
    }

    void SongAim(Slot slot)
    {
        var tone=SkillTone(slot);
        var step=Sim.Next(Me,slot);
        var spec=Sim.Description(Me,slot,step);
        int art=slot is Slot.D or Slot.F?Me.Build.Technique(slot):-1;
        var ally=slot==Slot.W || spec.Shape==Shape.Ally?AssistTarget(Game.Pointer):null;
        var aim=ally?.At??Game.Aim;
        var hit=Battle.Limit(Me.At,aim,spec.Reach);
        var dir=Battle.Normal(aim-Me.At,Me.Face);
        if(slot==Slot.Q)
        {
            void Note(V from,V direction,float width,Color tint)
            {
                var lane=Sim.FlightPath(from,direction,Battle.NoteSpeed,Battle.NoteReach,width);
                Lane(lane.A,lane.B,lane.Radius,tint,.085f);
                if(Sim.Owned(Me,FieldKind.Blossom) is Field flower && Battle.LineDistance(flower.A,lane.A,lane.B)<=Battle.FlowerCenter)
                    Disc(flower.A,Battle.FlowerCenter,gold,.12f);
            }
            Note(Me.At,dir,.93f,tone);
            if(Sim.Owned(Me,FieldKind.Echo) is Field other && V.DistanceSquared(Me.At,other.A)<=169 &&
               Sim.Ground.Visible(other.A,Me.At))
                Note(other.A,Battle.Normal(hit-other.A,dir),.71f,lilac);
            return;
        }
        if(slot==Slot.R)
        {
            if(Me.Action.Slot==Slot.R)return;
            Disc(Me.At,1.58f,Fade(aqua,.69f),0);
            Disc(Sim.SongCenter(Me,aim),spec.Width,gold,.1f);return;
        }
        if(slot==Slot.E && step==ActionStep.Follow && Sim.Owned(Me,FieldKind.Resonance) is Field note)
        {
            Lane(note.A,Me.At,Battle.BellWidth,!Sim.CanReturn(Me)?rose:Battle.OnBeat(Me,Now+1)?gold:tone,.12f);return;
        }
        if(art==4)
        {
            var dest=Sim.ChoirStep(Me,aim);
            bool boosted=V.DistanceSquared(Me.At,dest)>2.74f*2.74f;
            Line(Point(Me.At),Point(dest),ink,4);
            Line(Point(Me.At),Point(dest),boosted?gold:aqua,2.1f);
            Disc(dest,.48f,boosted?gold:tone,.13f);return;
        }
        if(slot is Slot.W or Slot.E || art==3)hit=Sim.Ground.Path(Me,Me.At,hit);
        var care=ally!=null && (V.DistanceSquared(Me.At,aim)>spec.Reach*spec.Reach || !Sim.Sight(Me,ally))?rose:tone;
        Disc(Me.At,spec.Reach,Fade(care,.58f),0);
        DrawShape(Me,Me.At,dir,hit,spec,care,.09f,0);
        if(slot==Slot.W)Disc(hit,Battle.FlowerCenter,aqua,.07f);
    }
}
