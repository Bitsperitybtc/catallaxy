using System;
using System.Linq;
using Godot;
using Catallaxy.World;
using static System.MathF;

namespace Catallaxy.Play;

internal partial class Overlay
{
    static string Arm(Layout variant)=>variant switch{Layout.Reference=>"Referenz",Layout.Shift=>"B   Umschalt",_=>"A   Direkt"};
    static string Millis(float? ms)=>ms is float value?$"{value:0} ms":"–";
    void ShowWindup(Practice room)
    {
        Game.DrawnSignal=0;
        var a=room.Rival.Action;
        if(a.Ready || a.Impact<=Now || Pad.Panel is not (Layer.Game or Layer.Wheel or Layer.Placement))return;
        if(Game.Screen(room.Rival.At,1.2f) is not {X:>8 and <1432,Y:>94 and <689})return;
        // A copy of the active warning outside the wheel. No countdown
        // or estimate of future attacks. The combat HUD stays unchanged.
        Game.DrawnSignal=a.Start;
        Box(new(1097,23,313,65),Fade(ink,.94f),rose);
        var p=new Vector2(1140,56);
        Line(p+new Vector2(-14,14),p+new Vector2(12,-12),gold,3);
        DrawColoredPolygon([p+new Vector2(18,-18),p+new Vector2(11,-1),p+new Vector2(1,-11)],pale);
        Line(p+new Vector2(-13,-3),p+new Vector2(3,13),rose,3.8f);
        LabelAt("Veyra holt aus",1278,55,21,pale,true,1);
    }

    void DrillPanel()
    {
        DrawRect(new(0,0,1440,810),Fade(ink,.55f));
        if(Game.DrillPrompt){DrillBriefing();return;}
        var rows=Game.DrillSummary!;
        var probe=Game.recorder!;
        var median=Drill.Median(rows.Where(row=>row.Success).Select(row=>row.RenderToKeyMs));
        bool guided=Game.SeriesId>0;
        Framed(new(137,53,1166,701));
        LabelAt("Paraden",187,108,31,pale,true);
        LabelAt(ProfileName,406,110,20,muted);
        LabelAt(rows.Count(x=>x.Success)+" / 10",1244,111,29,mint,true,-1);
        LabelAt("Median   "+Millis(median),1026,110,19,white,false,-1);
        Line(new(187,151),new(1245,151),border);
        LabelAt("Stoß",187,187,17,muted);
        LabelAt("Signal",297,187,17,muted,false,-1);
        LabelAt("Beginn der Parade",350,187,17,muted);
        LabelAt("Treffer",778,187,17,muted,false,-1);
        LabelAt("Taste",862,187,17,muted,false,-1);
        LabelAt("Start",942,187,17,muted,false,-1);
        LabelAt("Reaktion",1060,187,17,muted,false,-1);
        LabelAt("Ergebnis",1094,187,17,muted);
        foreach(var r in rows)
        {
            float y=191+r.Index*33.6f;
            float X(int tick)=>616+Math.Clamp(tick-r.Impact,-50,24)*5.35f;
            if(r.Index%2==1)DrawRect(new(176,y-15,1081,31),Fade(slate,.39f));
            LabelAt(r.Index.ToString("00"),188,y,16,white);
            LabelAt(r.Signal.ToString(),297,y,16,muted,false,-1);
            if(r.Selection)Diamond(new(316,y),4.6f,lilac);
            Line(new(X(r.Signal),y),new(616,y),border,2);
            Line(new(X(r.Signal),y-6),new(X(r.Signal),y+6),muted);
            DrawRect(new(X(r.Earliest)-3,y-6,619-X(r.Earliest),12),Fade(mint,.27f));
            Line(new(616,y-10),new(616,y+10),gold,2);
            LabelAt(r.Impact.ToString(),778,y,16,muted,false,-1);
            if(r.Started is int start)
                Diamond(new(X(start),y),8,r.Success?mint:rose);
            if(r.KeyFrame is int key)
                DrawArc(new(X(key),y),5,0,Tau,12,white,1.3f,true);
            LabelAt(r.KeyFrame?.ToString()??"–",862,y,16,white,false,-1);
            LabelAt(r.Started?.ToString()??"–",942,y,16,white,false,-1);
            LabelAt(Millis(r.RenderToKeyMs),1060,y,16,muted,false,-1);
            LabelAt(r.Verdict,1094,y,16,r.Success?mint:rose,false,0,151);
        }
        Line(new(187,556),new(1245,556),border);
        LabelAt("Schritte bei 60 Hz",188,586,16,white);
        Diamond(new(358,586),5,lilac);LabelAt("Feldschliff gewählt",376,586,16,muted);
        DrawRect(new(542,579,24,13),Fade(mint,.33f));LabelAt("Paradefenster",578,586,16,muted);
        DrawArc(new(727,586),5,0,Tau,16,white,1.4f,true);LabelAt("Tastendruck",741,586,16,muted);
        Diamond(new(882,586),7,mint);LabelAt("Start",899,586,16,muted);
        Line(new(992,578),new(992,593),gold,2);LabelAt("Einschlag",1004,586,16,muted);
        LabelAt(probe.Fps==null?"":$"{probe.Fps:0} FPS",1246,586,16,muted,false,-1);
        string error=Game.StorageError!=""?Game.StorageError:probe.Changed?"Belegung im Lauf gewechselt. Mit F3 wiederholen.":
            probe.FocusLost.Count>0?"Fensterfokus verloren. Mit F3 wiederholen.":
            probe.Warnings.Count<10?"Nicht alle Signale im Bild. Mit F3 wiederholen.":
            rows.Any(r=>r.Success && r.RenderToKeyMs==null)?"Mindestens ein Druck kam vor dem ersten Bild.":
            !Game.DrillValid?"Für die Vergleichsreihe bei allen vier Hinweisen den Feldschliff wählen.":"";
        if(Game.ScriptedDrill)error="Automatische Messung   ·   Geskriptete Eingaben";
        if(error!="")LabelAt(error,190,626,17,gold,false,0,1051);
        else LabelAt("Lokal gespeichert   ·   Reaktion vom ersten gezeichneten Signal bis zum Tastendruck",190,626,17,mint);
        Btn(186,667,197,46,"Esc    Schließen",Game.CloseGame,false,17);
        Btn(768,667,216,46,"F3    Wiederholen",Game.DrillAgain,false,17);
        Btn(1000,667,247,46,Game.MoreRounds?"Enter    Weiter":guided?"Enter    Fertig":"Enter    Freie Jagd",Game.DrillContinue,true,17);
        if(guided)
        {
            float left=409;
            foreach(var r in Game.previousRounds)
            {
                LabelAt($"{Arm(r.Layout)}    {r.Hits}/10",left,690,15,r.Valid?muted:gold);
                left+=164;
            }
        }
    }

    void DrillBriefing()
    {
        Framed(new(313,135,814,540));
        LabelAt("Die Parade",364,200,34,pale,true);
        LabelAt($"Sitz {Game.SeriesId}     ·     {Game.SeriesPosition+1} von 3",1072,201,18,muted,false,-1);
        Line(new(364,241),new(1076,241),border);
        LabelAt(ProfileName,365,286,23,gold,true);
        string controls=Keys.Variant==Layout.Reference?"Vier Kernfähigkeiten. Beide Techniken sind gesperrt.":
            "Techniken auf "+Keys.Label(Button.D)+" und "+Keys.Label(Button.F)+". Die Parade bleibt auf "+Keys.Label(Button.W)+".";
        LabelAt(controls,366,327,19,white);
        LabelAt("Pariere zehn Stöße mit "+Keys.Label(Button.W)+". Achte auf Veyras Lanze.",366,389,20,white);
        LabelAt("Wenn der Hinweis kommt, öffne mit "+Keys.Label(Button.Travel)+" das Weltrad.",366,426,19,white);
        LabelAt("Klicke auf Feldschliff. Auch beim Zielen kannst du parieren.",366,462,19,white);
        LabelAt("Nur lokal   ·   Gespeichert werden Spielfunktionen und Zeitpunkte.",366,525,16,muted);
        Btn(363,574,188,47,"Esc    Schließen",Game.CloseGame,false,17);
        Btn(816,574,257,47,"Enter    Los geht’s",Game.DrillContinue,true,17);
    }
}
