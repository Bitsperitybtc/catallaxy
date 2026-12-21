using System;
using Catallaxy.World;
using Godot;
namespace Catallaxy.Play;
internal partial class Overlay
{
    internal int CardSamples,LongestCard;
    internal void CheckCard(Slot slot,int w,int h,Skill s,ActionStep step,string[] body,string[] idea,string[] counter)
    {
        if(!Options.Has("--card-check"))return;
        void Need(bool condition,string section)
        {
            if(condition)return;
            GD.PushError($"CARD_FAIL {Me.Kind} {Me.Build} {slot} {s.Name} {section} {h}");GetTree().Quit(1);
        }
        Need(CardSamples==Game.Clock-1,"one card per tick");
        Need(slot==(Slot)(1+CurrentIndex%7),"active ability");
        Need(Length(SkillTimes(Me.Kind,Me.Build,slot,s,step),14)<=w-112,"timings");
        Need(Length(s.Name,18,true)<=w-218,"name");
        Need(h<=291,"height");
        foreach(var line in body)Need(Length(line,18)<=w-50,"description width");
        foreach(var line in idea)Need(Length(line,17)<=w-169,"exercise width");
        foreach(var line in counter)Need(Length(line,17)<=w-169,"counter width");
        CardSamples++;LongestCard=Math.Max(LongestCard,h);
    }
    int CurrentIndex=>CardSamples/2;
    internal Vector2 SkillCenter(Slot slot)=>new(720+SlotX(slot)*Config.Scale,790-41*Config.Scale);
}

internal partial class Playfield
{
    // Real hover hit tests on all 24 recommended builds. No commands are fired.
    void CardSamples()
    {
        const int slots=7,paths=3;
        const int count=Catalog.Available*slots*paths;
        int n=(Clock-1)/2;
        if(n==count)
        {
            if(ui.CardSamples!=2*count)
            {
                GD.PushError($"CARD_MISSING cards={ui.CardSamples} expected={2*count}");
                GetTree().Quit(1);return;
            }
            GD.Print($"CARDS_OK views={ui.CardSamples} longest={ui.LongestCard} {Pad.Keys.Profile} {Pad.Keys.Variant}");
            CloseGame();return;
        }
        int col=n%slots,path=n/slots%paths;
        var kind=(Kind)(n/(slots*paths));
        if(col==0 && Clock%2==1)Train(kind,Exercise.Free,Loadout.Template(path));
        var slot=(Slot)(col+1);
        PointerAt(ui.SkillCenter(slot));
        if(Clock%2==0 && (path==1 && slot==Slot.R || kind<=Kind.Sera &&
            (path==0 && slot is Slot.Q or Slot.W || path==2 && slot is Slot.Q or Slot.E or Slot.D or Slot.F)))
            Snap($"Karte-{path+1}-{slot}");
        Present(false);
    }
}
