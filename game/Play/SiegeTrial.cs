using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Catallaxy.World;
namespace Catallaxy.Play;

// Runs from the real client. Only ordinary player commands cross the wire.
internal partial class Playfield
{
    readonly HashSet<string> siegeFrames=[];
    SiegePilot? march;
    Order lastMarch;
    void SavedSiege()
    {
        if(Clock<39)return;
        var scene=View!;
        if(InMatch || scene.People.Report is not {Fort:{Small:false} battle} report ||
            scene.People.Stories.Count(x=>x.Event==report.Id)!=1 || scene.People.Defenders!=scene.People.Banner ||
            scene.People.Banner!=(report.Winner==War.West?battle.Attack:battle.Defense) ||
            report.Lines.Count(x=>x.Bot)!=30 || !report.Lines.Any(x=>x.Name==Hero.Name && !x.Bot) ||
            scene.You.Data.Guild=="" || !Province.Refuge(Hero.At))
        {
            GD.PushError($"CHRONICLE_MISSING {Hero.Name} {scene.People.Banner} {scene.People.Report?.Id}");GetTree().Quit(1);
            return;
        }
        if(siegeFrames.Add("home"))
        {
            Snap("Gast");
            GD.Print($"CHRONICLE_OK {Hero.Name} hero={Hero.Kind} guild={scene.You.Data.Guild} banner={scene.People.Banner} id={report.Id} winner={report.Winner} ticks={report.Ticks}");
        }
        if(Clock>89 && siegeFrames.Add("story")){ui.AtlasTab(2);Open(Layer.Map);Snap("Chronik");}
        if(Clock>151 && siegeFrames.Add("aftermath")){Open(Layer.Results);Snap("Sieger");}
        if(Clock>203 && siegeFrames.Add("sign"))
        {
            ui.Selected=WarMode.Siege;ui.SmallSiege=false;Open(Layer.War);Snap("Termin");
        }
        if(Clock>267)CloseGame();
    }
    Order PlaySiege(Order input,bool fresh)
    {
        var scene=View!;
        bool small=Options.Has("--practice");
        bool Once(string flag)=>siegeFrames.Add(flag);
        void See(string flag){if(Once(flag))Snap(flag);}
        if((Clock>85000 || observed==0 && Clock>2900) && arenaDone==0)
        {
            GD.PushError($"SIEGE_ERROR {Hero.Kind} @ {Time} {Hero.At} {scene.You.Hint}");
            GetTree().Quit(1);return input;
        }
        if(!InMatch && observed==0)
        {
            if(Clock>26 && Once("open"))
            {
                duelSide=Options.Number("--side",Hero.Kind==Kind.Kael?War.West:War.East);
                ui.Selected=WarMode.Siege;ui.SmallSiege=small;Open(Layer.War);
                Snap("auswahl");
            }
            if(!small && Clock>90 && scene.You.Data.Guild=="" && Once("guild"))
                Send(new(Verb.CreateGuild,Text:duelSide==War.West?"Distelfalken":"Wolkenschilde"));
            if(Clock>149 && (lastArena==0 || Time-lastArena>175))
            {
                lastArena=Time;
                Send(new(small?Verb.SiegePractice:Verb.JoinSiege,Index:duelSide,Build:Loadout.Template(0)));
            }
        }
        if(InMatch && scene.People.Arena is {Fort:{} keep} active)
        {
            var local=scene.People.Players.First(p=>p.Id==Hero.Id);
            if(observed==0)
            {
                observed=active.Id;
                bool west=Hero.Side==War.West;
                march=new(Options.Number("--march",9389)+Hero.Side,Approach.Press,west?(Strategy)Math.Clamp(Options.Number("--march-plan",1),0,2):Strategy.Split,west?1:0);
                GD.Print($"SIEGE_ENTRY {Hero.Kind} {active.Id} · {active.LeftName} / {active.RightName} · side {Hero.Side} seat {local.Seat} start {active.Start}");
            }
            int age=Time-active.Start;
            if(age<0)
            {
                if(age>-254)See("sammeln");
                if(age>-205 && Once("plan"))Open(Layer.Map);
                if(age>-168)See("karte");
                if(age>-129 && Once("dismiss"))Open(Layer.Game);
                return input;
            }
            if(age>95)See("anfang");
            if(age>305)See("vorstoss");
            if(age>498 && Once("team")){Open(Layer.War);Snap("trupps");}
            if(age>591 && Once("back"))Open(Layer.Game);
            if(age>820)See("kampf");
            if(age>1180 && Once("map2")){Open(Layer.Map);Snap("stellung");}
            if(age>1275 && Once("map3"))Open(Layer.Game);
            if(!Hero.Alive)See("welle");
            if(keep.Upper!=null || keep.Lower!=null)See("winde");
            if(keep.RamAt>=0)See("tor");
            if(keep.LocksAt>=0)See("graben");
            if(keep.Held(War.West))See("turm");
            if(keep.Bell is {} bell)
            {
                See("seil");
                if(bell.End-Time<110)See("glocke");
            }
            if(keep.LastEvent==Time && Once("news"+Time) || age/1800>0 && Once("age"+age/1800))
                GD.Print($"SIEGE_STEP {age} {Hero.Kind} {Hero.At} {Hero.Hp} {keep.Ram} {keep.Turned} {keep.News}");
            int length=Options.Number("--duration",0);
            if(length>0 && age>length)
            {
                GD.Print($"SIEGE_PREVIEW {age} {active.Parties.Length}");CloseGame();return input;
            }
            if(fresh)
            {
                Message order=march!.Decide(Sim,Hero,local.Seat,active.Id,active.Start,keep);
                lastMarch=order.Command;
                if(order.Request.Verb!=Verb.None)Send(order.Request);
            }
            else lastMarch=lastMarch with {Cast=Slot.None};
            return lastMarch with {Number=input.Number};
        }
        if(observed!=0 && scene.People.Report is {Fort:{} result} report && report.Id==observed)
        {
            if(arenaDone==0)
            {
                arenaDone=Time;Snap("bericht");
                int bots=report.Lines.Count(x=>x.Bot),total=small?8:32;
                if(report.Winner==0 || report.Lines.Length!=total || bots!=total-(Options.Has("--paired")?2:1))
                {
                    GD.PushError($"SIEGE_INVALID {Hero.Kind} id {report.Id} winner {report.Winner} total {report.Lines.Length} bots {bots}");
                    GetTree().Quit(1);
                }
                GD.Print($"SIEGE_RESULT {Hero.Kind} id={report.Id} winner={report.Winner} ticks={report.Ticks} fighters={report.Lines.Length} bots={bots} gate={result.RamAt} locks={result.LocksAt} towers={result.Captures} retakes={result.Retakes} attempts={result.Attempts} breaks={result.Broken} bell={result.PeakBell}");
            }
            int page=(Time-arenaDone)/78;
            if(page<report.Lines.Length/8 && page>0 && Once("report"+page))
            {
                ui.scoreboardSide=page;Snap("bericht-"+page);
            }
            if(page>=report.Lines.Length/8+1)CloseGame();
        }
        return input;
    }
}
