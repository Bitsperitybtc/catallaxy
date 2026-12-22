#nullable enable
using System;
using System.Collections.Generic;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    bool startingJourney;
    IEnumerator<string>? boarding;
    ulong previousArrivalFrame=ulong.MaxValue;
    internal int Packed {get;private set;}
    internal int Stages=>Bellhouse.All.Length*2+10+paints.Length;

    // World, sound and the numeric terrain work begin in parallel. Attach
    // scene resources on the main thread. All locations use the same path,
    // including profiles saved under the mountain.
    static readonly string[][] paints=[
        ["cowl","marshlight","whitewater","sounding"],
        ["reservoir","porcelain","floating","course"],
        ["glassfish","hanging","waterveil","iridescent"],
        ["showers","tidal"]
    ];
    // Keep references through the trip. The first mesh using a material
    // should not also pay for creating its shader on the render thread.
    readonly List<Shader> travelShaders=[];
    IEnumerable<string> Arrival()
    {
        yield return "Die Glockenauen";
        uint layers=Lens.CullMask;
        Lens.CullMask=0;
        foreach(var group in paints)
        {
            yield return "Licht und Wasser";
            foreach(string name in group)
            {
                var shader=ResourceLoader.Load<Shader>("res://Play/"+name+".gdshader");
                _=shader.GetRid();
                travelShaders.Add(shader);
            }
        }
        meter?.Load("farben");
        Land=new Landscape(this,true);
        foreach(var part in Land.Assemble())yield return part;
        foreach(var part in Land.PrepareRooms())yield return part;
        meter?.Load("stuben");
        yield return "Tiere und Wanderer";
        // The first animal of a kind also pays for compiling its painter.
        // Pay here, so that nobody stumbles when it steps out of the wood.
        foreach(var kind in Species.All.Keys)
        {
            if(kind is Kind.Iria or Kind.Whale)continue;
            var model=new Node3D();
            _=new Critter(model,kind);
            model.Free();
        }
        meter?.Load("tiere");
        yield return "Reisevorbereitung";
        if(Options.Has("--solo") && !Options.Has("--alone"))
            bank.Prepare(Hero.Kind==Kind.Iven?Kind.Kael:Kind.Iven);
        Lens.CullMask=layers;
        Present(true);
        meter?.Load("probe");
        yield return "Verbindung zur Welt";
    }
    void PrepareArrival()
    {
        ulong frame=Engine.GetProcessFrames();
        if(previousArrivalFrame==frame)return;
        previousArrivalFrame=frame;
        if(boarding!=null)
        {
            if(boarding.MoveNext())
            {
                Connecting=boarding.Current;
                Packed++;
                if(Options.Has("--door-log"))GD.Print($"ARRIVING {Packed} / {Stages} {Connecting}");
                ui.QueueRedraw();
                if(Packed==Bellhouse.All.Length+1)Snap("Anreise");
                return;
            }
            boarding.Dispose();boarding=null;
        }
        OpenRoute();
        ui.QueueRedraw();
    }
}

internal partial class Overlay
{
    // The full-size map is also used in play. Refer to the market on the
    // same physical sheet. A pin here is a landmark, never a spawn preview.
    void ArrivalPage()
    {
        DrawRect(new Rect2(0,0,1440,810),ink);
        var map=new Rect2(318,0,810*10/7f,810);
        DrawTextureRect(plate.Value,map,false,new Color(.89f,.94f,.99f));
        DrawPolygon([new(0,0),new(380,0),new(380,810),new(0,810)],[ink]);
        DrawPolygon([new(380,0),new(699,0),new(699,810),new(380,810)],[ink,Fade(ink,0),Fade(ink,0),ink]);
        var at=map.Position+(ScreenPoint(Chart.Vale.Plot(V.Zero))-drawing.Position)/drawing.Size*map.Size;
        DrawCircle(at,10.3f,ink);
        DrawArc(at,17.1f,0,Tau,60,ink,3.8f,true);
        DrawArc(at,17.1f,0,Tau,60,gold,1.9f,true);
        Diamond(at,8.2f,gold);
        var label=at+Vector2.Up*46;
        Box(new(label.X-82,label.Y-16,164,32),Fade(ink,.94f),border,7);
        TextAt("Brückenhain",label,19,pale,true,1);
        LabelAt("C A T A L L A X Y",76,133,18,gold,true);
        Line(new(77,161),new(381,161),Fade(border,.68f));
        Diamond(new(394,161),5,gold);
        LabelAt("Die Glockenauen",74,306,41,pale,true,0,426);
        LabelAt("Im Turm schweigt die Glocke.",77,379,20,pale);
        LabelAt("Warum schlägt sie unter unseren Füßen?",77,411,20,pale,false,0,416);
        float fraction=Min(1,Game.Packed/(float)Game.Stages);
        Line(new(78,569),new(425,569),slate,3.4f);
        var edge=new Vector2(78+347*fraction,569);
        Line(new(78,569),edge,gold,2.4f);
        Diamond(edge,6,gold);
        LabelAt(Game.Connecting,77,535,17,mint,true,0,378);
        Btn(77,693,209,45,Game.BackAvailable?"Esc    Zur Auswahl":"Esc    Beenden",Game.ReturnFromGame,false,16);
    }
}
