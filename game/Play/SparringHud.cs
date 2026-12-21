using System;
using System.Collections.Generic;
using Catallaxy.World;
using Godot;

namespace Catallaxy.Play;

internal partial class Playfield
{
    internal string retryAdvice="";
    void OpenSparring()
    {
        if(!Enum.TryParse<Kind>(Options.Value("--enemy"),true,out var opponent) || !Catalog.Playable(opponent))
            opponent=Options.Hero==Kind.Liora?Kind.Kael:Kind.Liora;
        var hero=Options.Hero;
        int n=Options.Number("--preset");
        var build=n is >=1 and <=3?Loadout.Template(n-1):Config.Custom.GetValueOrDefault(hero,Loadout.Template(0));
        var foe=new Challenger(opponent,Loadout.Template(Math.Clamp(Options.Number("--rival-build",1)-1,0,2)),
            Options.Has("--press")?Approach.Press:Approach.Read,Options.Number("--seed",307));
        ReadyBout(new Practice(hero,build.Valid()?build:Loadout.Template(0),Exercise.Bout,enemy:foe));
    }
    internal void StartSparring()=>ReadyBout(new Practice(Hero.Kind,Hero.Build,Exercise.Bout));
    internal void SelectFoe(Challenger enemy)=>ReadyBout(new Practice(Hero.Kind,Hero.Build,Exercise.Bout,enemy:enemy));
    void ReadyBout(Practice fresh,string advice="")
    {
        retryAdvice=advice;
        Room=fresh;Sim=fresh.Battle;Hero=fresh.Me;
        ClearView();RecordDrill();
        foreach(var u in Sim.Actors)audio.CancelWindup(u.Id);
        // Ignore the old attempt's last commands and cues when seeking.
        Present(true);
    }

    internal void Rematch()
    {
        if(Room?.Duel is not {} bout)return;
        SelectFoe(bout.Enemy with {Seed=unchecked(bout.Enemy.Seed+5903)});
    }
    internal (string title,string counter) Breakdown(Flash flash)
    {
        var actor=Sim.At(flash.Actor);
        var owner=actor?.Player==true?actor:Room!.Rival;
        if(actor?.Pet==true)
            return ($"{actor.Name}   ·   {flash.Amount} Schaden",actor.Kind==Kind.Lynx?
                "Meide die Linie zwischen Fenna und dem Luchs.":"Verlasse den Schusskegel des Wächters.");
        var skill=Sim.Description(owner,flash.Slot,ActionStep.First);
        return ($"{skill.Name}   ·   {flash.Amount} Schaden",skill.Counter);
    }
    internal void TakeBack(int? tick=null)
    {
        if(Room?.Duel is not {Duration:>0} duel)return;
        int requested=tick??Math.Max(0,duel.Duration-PracticeDuel.Back);
        var focus=tick!=null?duel.Hardest:duel.Last;
        string hint=focus is {} hit && hit.Tick>requested?
            $"{Breakdown(hit).title}    ·    {Breakdown(hit).counter}":"Du kannst den Kampf jetzt anders fortsetzen.";
        ReadyBout(duel.Rewind(requested),hint);
    }

    void ShowResult(PracticeDuel state)
    {
        Pad.Clear();Destination=null;chasing=searching=draggingGround=false;
        if(!Muted && Config.Sound>0)audio.Play(state.Result>0?Cue.Win:Cue.Down,.55f*Config.Sound,true);
    }
}

internal partial class Overlay
{
    void DuelHud(PracticeDuel duel)
    {
        if(Pad.Panel!=Layer.Game)return;
        var foe=Game.Room!.Rival;
        var enemy=duel.Enemy;
        bool lost=duel.Result<0;
        bool choosing=duel.Waiting && Now==0 || duel.Over;
        string use=Keys.Label(Button.Use);
        string pace=Keys.Shortcut("F8")+(Game.LessonSlow?"    Volles Tempo":"    Zeitlupe");
        string stance=enemy.Style==Approach.Read?"Abwartend":"Angriffslustig";
        int path=foe.Build.A==4?0:foe.Build.B==4?1:2;
        void Switch(int change)
        {
            var next=(Kind)(((int)enemy.Kind+change+Catalog.Available)%Catalog.Available);
            Game.SelectFoe(enemy with {Kind=next});
        }
        using(Dock(new(24,22)))
        {
            Box(new(24,22,280,72),Fade(ink,.93f),border);
            LabelAt(Me.Kind+"    ×    "+foe.Kind,40,44,21,pale,true,0,247);
            LabelAt($"Duell   ·   {Now/60.0:F1} / 90 s"+(Game.LessonSlow?"   ·   ½×":""),40,73,16,muted,false,0,246);
            if(choosing)
            {
                Btn(24,103,41,38,"‹",()=>Switch(-1),false,23);
                Btn(69,103,190,38,foe.Kind.ToString(),()=>Switch(1),true,18);
                Btn(263,103,41,38,"›",()=>Switch(1),false,23);
                Btn(24,147,280,34,stance,()=>Game.SelectFoe(enemy with {Style=enemy.Style==Approach.Read?Approach.Press:Approach.Read}));
                Btn(24,187,280,34,foe.Kit!.Paths[path].Name+"    ›",()=>Game.SelectFoe(enemy with {Build=Loadout.Template((path+1)%3)}));
            }
        }
        using(Dock(new(1416,22)))
        {
            if(Now>0)Btn(1158,22,258,36,Keys.Shortcut("F9")+"    3 s zurück",()=>Game.TakeBack(),duel.Over);
            Btn(1158,Now==0?22:64,258,34,pace,()=>Game.LessonSlow=!Game.LessonSlow,Game.LessonSlow);
            Btn(1158,Now==0?62:104,258,34,Keys.Shortcut("F5")+"    Freies Training",()=>Game.Train(Me.Kind,Exercise.Free,Me.Build));
        }
        if(!duel.Waiting && !duel.Over)
        {
            if(duel.Difference is int saved && Now-duel.CompareAt<144)
            {
                using var score=Dock(new(720,20));
                string effect=saved==0?"Gleiche LP":saved>0?$"{saved} LP mehr":$"{-saved} LP weniger";
                var hue=saved==0?pale:saved>0?mint:rose;
                Box(new(509,20,422,68),Fade(ink,.92f),Fade(hue,.78f),8,1.3f);
                LabelAt(effect,720,40,20,hue,true,1,396);
                LabelAt($"Bei {duel.CompareAt/60f:F2} s im Vergleich zum vorigen Versuch",720,68,16,white,false,1,396);
            }
            return;
        }
        using var top=Dock(new(720,20));
        if(duel.Over)
        {
            string headline=duel.Result==0?"Gleichstand":lost?foe.Kind+" gewinnt":"Du gewinnst";
            Box(new(415,20,610,175),Fade(ink,.955f),border,10,1.4f);
            LabelAt(headline,435,48,22,lost?rose:mint,true,0,280);
            LabelAt($"Verursacht  {Me.Stats.Damage}    ·    Erlitten  {Me.Stats.Received}",1007,48,15,muted,false,-1,292);
            var heavy=duel.Hardest;
            if(heavy is {} hit)
            {
                var advice=Game.Breakdown(hit);
                LabelAt($"Stärkster Gegentreffer   ·   {advice.title}",720,84,18,pale,true,1,570);
                LabelAt(advice.counter,720,114,17,white,false,1,570);
                Btn(434,142,296,37,"Vor diesem Treffer üben",()=>Game.TakeBack(Math.Max(0,hit.Tick-91)),lost);
            }
            else LabelAt("Du hast keinen Schaden erlitten.",720,98,19,pale,true,1,565);
            Btn(heavy==null?580:743,142,262,37,use+"   Neues Duell",Game.Rematch,!lost);
            return;
        }
        bool again=duel.Repeats>0;
        string lead=again?$"Zurück bei {Now/60.0:F2} s    ·    Versuch {duel.Repeats+1}":"Wähle links deinen Gegner";
        Box(new(415,20,610,122),Fade(ink,.944f),border,10,1.4f);
        LabelAt(lead,720,45,20,pale,true,1,576);
        LabelAt(again?Game.retryAdvice:"Die Runde beginnt mit deiner ersten Bewegung oder Fähigkeit.",720,76,16,white,false,1,576);
        Btn(585,96,270,34,use+(again?"    Weiterspielen":"    Duell starten"),duel.Start,true);
    }
}
