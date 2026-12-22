using System;
using System.Linq;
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
        Need(slot==Playfield.Cards[CurrentIndex].Slot,"active ability");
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
    // Real hover hit tests on every key of all recommended builds. No
    // commands are fired.
    internal static readonly (Kind Kind,int Path,Slot Slot)[] Cards=[..
        from kind in Enumerable.Range(0,Catalog.Available)
        from path in Enumerable.Range(0,3)
        from slot in Catalog.Sheeted((Kind)kind)?Overlay.eightKeys:Overlay.sixKeys
        select ((Kind)kind,path,slot)];
    void CardSamples()
    {
        int n=(Clock-1)/2;
        if(n==Cards.Length)
        {
            if(ui.CardSamples!=2*Cards.Length)
            {
                GD.PushError($"CARD_MISSING cards={ui.CardSamples} expected={2*Cards.Length}");
                GetTree().Quit(1);return;
            }
            GD.Print($"CARDS_OK views={ui.CardSamples} longest={ui.LongestCard} {Pad.Keys.Profile} {Pad.Keys.Variant}");
            CloseGame();return;
        }
        var (kind,path,slot)=Cards[n];
        if(slot==Slot.Q && Clock%2==1)Train(kind,Exercise.Free,Loadout.Template(path));
        PointerAt(ui.SkillCenter(slot));
        if(Clock%2==0 && (path==1 && slot==Slot.R || kind<=Kind.Sera &&
            (path==0 && slot is Slot.Q or Slot.W || path==2 && slot is Slot.Q or Slot.E or Slot.D or Slot.F)))
            Snap($"Karte-{path+1}-{slot}");
        Present(false);
    }
}
