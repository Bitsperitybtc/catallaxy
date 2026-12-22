using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
namespace Catallaxy.Play;

internal partial class Playfield
{
    internal Slot RecentSlot;
    internal int RecentOrder,PressedAt;
    int lastReply,lastErrorTone;
    internal bool Pending=>RecentSlot!=Slot.None && Hero.LastAttempt.Number!=RecentOrder && Clock-PressedAt<14;
    void ClearPulse()
    {
        RecentSlot=Slot.None;RecentOrder=lastReply=0;
        PressedAt=lastErrorTone=-1000;
    }
    void Pulse(Order command)
    {
        RecentSlot=command.Cast;RecentOrder=command.Number;PressedAt=Clock;
    }
    void SoundReply()
    {
        var a=Hero.LastAttempt;
        if(a.Number==lastReply || a.Result is Outcome.None or Outcome.Buffered)return;
        lastReply=a.Number;
        if(a.Result==Outcome.Started || Muted || Config.Sound<=0 || Clock-lastErrorTone<18 ||
            a.Number!=RecentOrder || Time-a.Arrived>36)return;
        lastErrorTone=Clock;
        audio.Play(Cue.Unready,.65f*Config.Sound,true);
    }
}

internal partial class Overlay
{
    // Eight keys lie in two groups like the hand on the keyboard.
    internal float Wing=>Me.Build.Sheet?300:259;
    internal static readonly Slot[] sixKeys=[Slot.Q,Slot.W,Slot.E,Slot.R,Slot.D,Slot.F,Slot.Dodge],
        eightKeys=[Slot.Q,Slot.W,Slot.E,Slot.R,Slot.A,Slot.S,Slot.D,Slot.F,Slot.Dodge];
    Slot[] BarKeys=>Me.Build.Sheet?eightKeys:sixKeys;
    float SlotX(Slot slot)
    {
        int i=Array.IndexOf(BarKeys,slot);
        return Me.Build.Sheet?-256+i*60+(i>3?16:0)+(i>7?16:0):-207+i*65+(i>3?15:0)+(i>5?11:0);
    }
    string Why(Attempt a)
    {
        bool tech=a.Slot is Slot.D or Slot.F;
        int n=tech?Me.Build.Technique(a.Slot):-1;
        string w=Keys.Label(Button.W);
        return a.Result switch
        {
            Outcome.Unlearned when Me.Build.Sheet=>Keys.Label(Button.Book)+"   ·   Skill lernen",
            Outcome.NoPower when Me.Build.Sheet=>$"Zu wenig SP   ·   {Floor(Me.Gauge)} von {Sim.Price(Me,a.Slot)}",
            Outcome.NoTarget when Me.Kind==Kind.Nyra=>NoPrey(a.Slot),
            Outcome.NeedRunes when Me.Kind==Kind.Thessa=>"Keine Sphäre   ·   Grundangriffe laden sie",
            Outcome.NoTarget when Me.Kind==Kind.Thessa=>"Kein Ziel in Reichweite unter dem Mauszeiger",
            Outcome.Unlearned=>Game.View?.You.Data.Level<2?"Ab Stufe 2   ·   Techniken am Wegstein lernen":
                "Am Wegstein mit "+Keys.Label(Button.Book)+" lernen",
            Outcome.Gap when Me.Kind==Kind.Iven && a.Slot==Slot.Q=>"Nachbild außer Sicht oder weiter als 14 m",
            Outcome.Gap when Me.Kind==Kind.Iven && n==5=>"Für den Riss eine freie Stelle wählen",
            Outcome.Gap when Me.Kind==Kind.Sera && a.Slot==Slot.E=>"Glocke außer Sicht oder weiter als 13 m",
            Outcome.Gap when Me.Kind==Kind.Sera && n==4=>"Für den Schritt auf freien Boden zielen",
            Outcome.BeatLate=>"Der Schlag steht schon fest",
            Outcome.BeatSet=>"Diesen Schlag hast du schon gelenkt",
            Outcome.NoTarget when Me.Kind==Kind.Sera=>a.Slot==Slot.W?"Verbündeter außer Sicht oder weiter als 7 m":"Verbündeter außer Sicht oder weiter als 8 m",
            Outcome.Locked when Me.Kind==Kind.Sera && Me.Action.Slot==Slot.R=>Keys.Label(Button.Stop)+"   ·   Gesang beenden",
            Outcome.NoTarget when Me.Kind==Kind.Kael && n==2=>"Ziele auf einen Verbündeten in 6 m",
            Outcome.Gap when Me.Kind==Kind.Kael && n==2=>"Standarte braucht einen freien Weg unter 9 m" ,
            Outcome.Consent=>"Platztausch in der Gruppe erlauben",
            Outcome.MissingPet when Me.Kind==Kind.Tamo=>w+"   ·   Messingwacht aufstellen",
            Outcome.MissingPet when Me.Kind==Kind.Fenna=>"Warte auf den Luchs",
            Outcome.NoPower when Me.Kind==Kind.Kael=>$"Momentum   {Floor(Me.Gauge)} / 100   ·   Laufen oder treffen",
            Outcome.Locked when Me.Rooted>Now=>"Gefesselt",
            Outcome.Locked when Me.Stunned>Now=>"Betäubt",
            Outcome.Locked when Me.Kind==Kind.Tamo && a.Slot==Slot.W=>"Wächter bereits aufgestellt",
            Outcome.Locked=>"Noch in einer Aktion",
            Outcome.Cooldown=>a.Allowed>Now?$"In {(a.Allowed-Now)/60f:0.0} s wieder bereit":"",
            _=>Problem(a.Result)
        };
    }

    string NoPrey(Slot slot)=>Battle.Skilled(Me,slot) switch
    {
        Art.Cut=>"Keine Klinge zum Zurückrufen",Art.Shade=>"Der Schatten steht an keinem freien Platz",
        _=>"Kein Ziel in Reichweite unter dem Mauszeiger"
    };
    string Requires(Slot slot,bool disabled)
    {
        if(disabled && Me.Build.Sheet)return "";
        if(disabled)return Keys.Variant==Layout.Reference?"":Game.View?.You.Data.Level<2?"St. 2":Keys.Label(Button.Book);
        if(slot==Slot.Dodge)return "";
        if(Me.Build.Sheet && Me.Gauge<Sim.Price(Me,slot))return "SP";
        if(slot==Slot.R && Me.Kind==Kind.Kael && Me.Empowered<=Now && Me.Gauge<100)return Floor(Me.Gauge)+"%";
        bool tech=slot is Slot.D or Slot.F;
        int n=tech?Me.Build.Technique(slot):-1;
        if(Me.Kind==Kind.Tamo && (slot is Slot.E or Slot.R || n is 1 or 5) && Sim.Follower(Me)==null)return Keys.Label(Button.W);
        return "";
    }

    void SlotSignal(Slot slot,Rect2 r,bool disabled,int cd)
    {
        if(!Me.Alive)return;
        if(cd<=0 || disabled)
        {
            string need=Requires(slot,disabled);
            if(need.Length>0)
            {
                if(!disabled)Box(r.Grow(-2),Fade(ink,.52f),ink,5,0);
                var center=r.GetCenter()+Vector2.Up*6;
                float width=Min(49,Length(need,14)+11);
                Box(new(center.X-width/2,center.Y-11,width,22),ink,Fade(gold,.73f),5);
                TextAt(need,center,14,gold,false,1,width-6);
            }
        }
        var a=Me.LastAttempt;
        bool sending=Game.Pending && slot==Game.RecentSlot;
        if(!sending && a.Slot!=slot && Pad.Aiming!=slot)return;
        int time=Now-a.Arrived;
        if(!sending && Pad.Aiming!=slot && time>=19)return;
        bool queued=a.Result==Outcome.Buffered;
        bool success=a.Result==Outcome.Started;
        Color col=Pad.Aiming==slot?mint:sending?white:queued?gold:success?aqua:rose;
        float alpha=sending || Pad.Aiming==slot?1:1-Mathf.SmoothStep(4,19,time);
        var edge=r.Grow(1);
        Box(edge,Fade(col,alpha*(Config.Reduced?.04f:.17f)),Fade(col,alpha),7,2.4f);
    }

    void ActionReply()
    {
        if(Game.Room?.Mode is Exercise.Guard or Exercise.Chain || Game.Demo || Game.Pending || !Me.Alive)return;
        var a=Me.LastAttempt;
        if(a.Slot is Slot.None or Slot.Basic || a.Result is Outcome.None or Outcome.Started or Outcome.Buffered)return;
        int time=Now-a.Arrived;
        int duration=a.Result is Outcome.Cooldown or Outcome.Locked?42:99;
        if(time<0 || time>duration)return;
        string why=Why(a);
        if(why=="")return;
        float strength=1-Mathf.SmoothStep(duration-12,duration,time);
        float x=720+SlotX(a.Slot)*Config.Scale;
        float bottom=Floor(780-104*Config.Scale);
        using var zoom=Dock(new(x,bottom));
        float w=Min(496,Length(why,17)+78);
        var rect=new Rect2(x-w/2,bottom-54,w,46);
        Box(rect,Fade(ink,.975f*strength),Fade(rose,strength),8,1.3f);
        Triangle(new(x-7,bottom-8),new(x+7,bottom-8),new(x,bottom-1),Fade(rose,strength));
        string key=Keys.Label((Button)a.Slot);
        Box(new(rect.Position.X+9,bottom-45,38,28),Fade(slate,strength),Fade(rose,strength),5);
        LabelAt(key,rect.Position.X+28,bottom-31,17,Fade(white,strength),false,1,34);
        LabelAt(why,rect.Position.X+55,bottom-31,17,Fade(white,strength),false,0,w-67);
    }
}
