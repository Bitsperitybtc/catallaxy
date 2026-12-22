using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
namespace Catallaxy.Play;

internal partial class Overlay
{
    int travelHover=-1;
    Slot combatHover;
    string Learning(int i)=>$"Wegprobe ab Stufe {i+1}   ·   {Keys.Label(Button.Use)} am Wegstein";

    string RoleStatus(int slot)
    {
        if(Game.View?.You.Data is not Character d)return "Übungshof   ·   Auswahl und Abbruch üben";
        if(Mastery.Missing(d,slot))return Learning(slot);
        if(d.Services[slot]>Now)return $"Bereit in {(d.Services[slot]-Now+59)/60} s";
        if(!Me.Alive)return "Kampfunfähig";
        if(Game.InMatch)return "Im Gefecht gesperrt";
        if(Me.InCombat(Now))return "Fünf Sekunden zur Ruhe kommen";
        if(Game.View.You.Casting!=null)return "Eine andere Hilfe ist in Vorbereitung";
        if(Me.Kind==Kind.Kael && slot==2 && Province.ClosestSpan(Me.At)<0)return "Nur an Ufern mit Eisenringen";
        if(Me.Kind==Kind.Iven && slot==1 && Province.Zone(Me.At)==Region.Town)return "Außerhalb des Dorfs verankern";
        return Keys.Label(Button.Travel)+"    Weltrad     ·     Esc    Abbrechen";
    }

    void WorldRow()
    {
        // Only available in the calm HUD. Capturing the whole strip prevents
        // travel or combat orders from a click between adjacent buttons.
        if(Pad.Panel!=Layer.Game || Game.InMatch || Me.InCombat(Now) || !Me.Alive || Game.Demo)return;
        if(Game.Room?.Mode is Exercise.Guard or Exercise.Chain or Exercise.Master)return;
        float far=Wing-259;
        var card=new Rect2(269+far,-104,183,105);
        Shield(card);
        Box(card,Fade(ink,.94f),border,10,1.4f);
        Btn(278+far,-96,87,28,Keys.Label(Button.Book)+(Catalog.Sheeted(Me.Kind)?"   Skills":"   Talente"),()=>{if(Game.CanEdit)Book();else Game.Note("Am Rastplatz kannst du deine Fähigkeiten ändern.");},false,14);
        Btn(369+far,-96,74,28,Keys.Label(Button.Travel)+"   Welt",()=>Game.Open(Layer.Wheel),false,14);
        for(int i=0;i<3;i++)
        {
            int k=i;
            var hit=new Rect2(278+far+i*56,-61,53,52);
            bool over=hit.HasPoint(Cursor);
            if(over)travelHover=i;
            var center=hit.GetCenter();
            bool locked=Game.View!=null && Mastery.Missing(Game.View.You.Data,k);
            int cd=Game.View?.You.Data.Services[i]-Now??0;
            var tint=i==0?mint:i==1?aqua:gold;
            Color hue=locked?Fade(muted,.58f):tint;
            Box(hit,over?slate:leather,over?white:Fade(hue,.56f),6);
            bool quick=Keys.Keys.TryGetValue((Button)((int)Button.Service1+i),out _);
            Painting(Me.Kind,Services+i,hit.Grow(-1.5f),locked?.33f:1);
            if(quick)Binding(center+Vector2.Down*23,Keys.Label((Button)((int)Button.Service1+i)),white,51);
            if(cd>0 || locked)
            {
                if(locked)
                {
                    Box(new(center.X+4,center.Y-25,22,18),ink,border,4);
                    TextAt((i+1).ToString(),center+new Vector2(15,-16),12,pale,false,1);
                }
                else
                {
                    Box(hit.Grow(-2),Fade(ink,.79f),ink,5,0);
                    TextAt(((cd+59)/60)+"s",center,17,pale,false,1,46);
                }
            }
            Register(hit,()=>{
                if(locked || cd>0)Game.Note(RoleStatus(k));
                else Game.PickService(k);
            });
        }
    }

    string SkillCondition(Slot slot,Skill skill)
    {
        if(!Me.Alive)return "Kampfunfähig";
        bool tech=slot is Slot.D or Slot.F;
        if(Me.Build.Sheet && slot!=Slot.Dodge && Battle.Skilled(Me,slot)==Art.None)return "Freier Platz   ·   "+Keys.Label(Button.Book)+" öffnet den Skillbaum";
        if(tech && !Me.Build.Sheet)
        {
            if(Keys.Variant==Layout.Reference)return "Vier-Tasten-Vergleich   ·   Unter Esc A oder B wählen";
            if(!Game.InMatch && Game.View?.You.Data is Character d && (d.Learned&(1<<Me.Build.Technique(slot)))==0)
                return d.Level<2?"Ab Stufe 2 das erste Technikpaar wählen":Keys.Label(Button.Book)+" am Rastplatz   ·   Technik lernen";
        }
        if(slot==Slot.R && Battle.CanReaim(Me,Now))return "Einmal um bis zu 15° nachziehen";
        if(Me.Kind==Kind.Sera)
        {
            if(slot==Slot.R && Battle.NextPulse(Me,Now+1)>0)
                return !Battle.Conductible(Me,Now+1)?"Schlag festgelegt":Battle.StrongCue(Me,Now+1)?"Jetzt verstärken":"Bei Gold verstärken";
            if(slot==Slot.E && Sim.Next(Me,slot)==ActionStep.Follow && !Sim.CanReturn(Me))return "Glocke außer Sicht oder mehr als 13 m entfernt";
        }
        var step=Sim.Next(Me,slot);
        int ready=Sim.ReadyAt(Me,slot,skill.Reactive,step);
        if(ready>Now)
        {
            string reason=ready==Me.Stunned?"Betäubt":ready==Me.Timers[(int)slot]?"Abklingzeit":"In einer Aktion";
            return $"{reason}   ·   {(ready-Now)/60f:0.00} s";
        }
        if(Me.Rooted>Now && skill.Shape==Shape.Dash)return "Gefesselt";
        // Evaluate resource and partner availability from the same rules as
        // the authority. A point behind the HUD is not a chosen target.
        var result=Sim.Validate(Me,new(default,Me.At,slot),step);
        return result switch {
            Outcome.Started=>"",
            Outcome.MissingPet when Me.Kind==Kind.Tamo=>"Zuerst die Messingwacht aufstellen",
            Outcome.MissingPet when Me.Kind==Kind.Fenna=>"Warte auf die Rückkehr des Luchses",
            Outcome.Locked when Me.Kind==Kind.Tamo && slot==Slot.W=>"Wächter bereits aufgestellt",
            Outcome.NoPower when Me.Build.Sheet=>$"{Sim.Price(Me,slot)} SP nötig",
            Outcome.NoTarget when Me.Kind==Kind.Nyra && Battle.Skilled(Me,slot) is Art.Cut or Art.Shade=>NoPrey(slot),
            Outcome.NoTarget when Me.Kind==Kind.Kael && tech=>"Ziele auf einen Verbündeten, der den Tausch erlaubt",
            Outcome.NoTarget when Me.Kind==Kind.Sera && tech=>"Verbündeter außer Reichweite",
            Outcome.Gap when Me.Kind==Kind.Iven && slot==Slot.Q=>"Nachbild außer Sicht oder weiter als 14 m",
            Outcome.Gap when Me.Kind==Kind.Kael && tech=>"Standarte außer Reichweite oder Weg versperrt",
            Outcome.NoTarget or Outcome.Gap=>"",
            _=>Problem(result)
        };
    }

    void ServiceTip(int i)
    {
        var spec=Me.Kit!.Travel[i];
        float bottom=Floor(779-Config.Scale*104);
        using var zoom=Dock(new(840,bottom));
        Framed(new(571,bottom-133,563,133));
        ArtTile(new(606,bottom-101),38,Services+i,mint);
        LabelAt(spec.Name,636,bottom-103,21,pale,true,0,326);
        LabelAt(Keys.Label((Button)((int)Button.Service1+i)),1104,bottom-103,16,muted,false,-1,115);
        LabelAt(spec.Action,598,bottom-67,17,white,false,0,506);
        LabelAt(RoleStatus(i),598,bottom-32,16,gold,false,0,508);
    }
}
