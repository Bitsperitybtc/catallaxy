using System;
using System.Linq;
using static System.MathF;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay
{
    internal Chart Paper=>InVale?districtTab==1?Chart.City:Chart.Vale:Chart.Map(Me.At,Game.InMatch?Game.View!.People.Arena!.Mode:WarMode.Peace);
    static V Pair(Vector2 v)=>new(v.X,v.Y);
    static Vector2 ScreenPoint(V v)=>new(v.X,v.Y);
    Vector2 Plot(V v)=>ScreenPoint(Paper.Plot(v));
    internal bool MapTarget(out V spot)
    {
        var at=Pair(MenuPosition(Game.Pointer));
        spot=Paper.Read(at);
        return (mapTab==0 || InVale) && Paper.Valid(at,Me.At,Sim.Ground as Province);
    }
    Seam? mapLanding;
    void ForestRoad()
    {
        if(!Lake.Surface(Me.At) || Game.InMatch)return;
        // The small return sign stays off the road so a free pin on the
        // road still marks the actual ground under the cursor.
        foreach(var exit in Province.Atlas.Exits(Bellvale.Map.Id))
        {
            if(Province.Atlas.At(exit.B)?.Map!=Paper)continue;
            var at=Plot(exit.B);
            bool visit=mapLanding==exit;
            var tone=visit?mint:pale;
            var label=new Vector2(at.X-43,486);
            Line(at+Vector2.Down*11,label+Vector2.Up*17,Fade(tone,.64f));
            DrawCircle(at,8,ink);
            DrawArc(at,8.5f,0,Tau,22,tone,1.73f,true);
            Line(at+Vector2.Left*3.5f,at+new Vector2(1.7f,-3.6f),tone,1.7f);
            Line(at+Vector2.Left*3.5f,at+new Vector2(1.7f,3.6f),tone,1.7f);
            Btn(label.X-73,label.Y-16,146,32,"‹  Glockenauen",()=>
            {
                mapLanding=null;
                Locate(Array.Find(Bellvale.Places,p=>p.At==exit.A).Id);
            },visit,15);
        }
    }

    void Cartouche(Snapshot scene)
    {
        var zone=Province.Zone(Me.At);
        string info=Game.InMatch && scene.People.Arena?.Fort!=null?"Signal führt deinen Trupp für 18 s":Game.InMatch?"Nur das eigene Team sieht die Signale":
            zone==Region.Foundry?"Aufzug im Westen   ·   Amboss im Osten":
            zone==Region.Keep?"An der Hohen Pforte geht es zurück zum Pass":
            scene.You.Data.Visited.Count==1?"Ein Wegstein":scene.You.Data.Visited.Count+" Wegsteine";
        LabelAt("Du   ·   "+Province.Name(Me.At)+"    /    "+info,209,603,18,gold,false,0,590);
        if(MapTarget(out var world))
        {
            var at=Plot(world);
            Line(at+Vector2.Left*10,at+Vector2.Right*10,white);
            Line(at+Vector2.Down*10,at+Vector2.Up*10,white);
        }
        LabelAt(Keys.Label(Button.Ping)+(Game.InMatch?"   Signal setzen":"   Ort markieren")+"    ·    "+Keys.Label(Button.Map)+"   Schließen",1234,603,16,muted,false,-1);
        MapCompany(scene);
    }

    void MapCompany(Snapshot scene)
    {
        bool Fits(V p)=>Chart.SamePage(Me.At,p) && Paper.OnPaper(Paper.Plot(p));
        foreach(var pin in scene.You.Data.Pins)
            if(Fits(pin))Diamond(Plot(pin),7,berry);
        foreach(var pin in scene.You.Markers)
        {
            if(!Fits(pin.At))continue;
            var a=Plot(pin.At);Diamond(a,13,aqua);
            TextAt(pin.Label,a+Vector2.Up*18,16,aqua,false,1,142,true);
        }
        int group=scene.People.Players.First(x=>x.Id==Me.Id).Group;
        foreach(var a in scene.People.Players)
        {
            if(a.Id==Me.Id || !Sim.Live(a.Id,out var actor) || !Fits(actor.At))continue;
            if(Game.InMatch?actor.Side!=Me.Side:group<0 || a.Group!=group)continue;
            var point=Plot(actor.At);
            bool squad=Game.InMatch && scene.People.Arena?.Fort!=null && a.Group==group;
            DrawCircle(point,6,ink);
            DrawCircle(point,4,squad?white:mint);
            if(squad)DrawArc(point,7,0,Tau,22,gold,1.75f,true);
            if(point.DistanceTo(Cursor)<19)TextAt(actor.Name,point+Vector2.Up*18,17,mint,false,1,163,true);
        }
        if(Fits(Me.At)){Diamond(Plot(Me.At),13,gold);Diamond(Plot(Me.At),6,ink);}
    }

    void FurnaceMap(Snapshot view)
    {
        var tile=new Color("384355");
        var center=Plot(Foundry.Anvil);
        Vector2 Rim(float t)=>Plot(Foundry.Anvil+new V(Cos(t),Sin(t))*14.91f);
        var points=Enumerable.Range(0,72).Select(i=>Rim(Tau*i/72)).ToArray();
        DrawColoredPolygon(points,tile);
        DrawPolyline([..points,points[0]],gold,2.1f,true);
        var left=Plot(new(-38,181.55f));
        var end=Plot(new(-1,198.45f));
        DrawRect(new Rect2(left,end-left),tile);
        DrawPolyline([new(end.X-41,left.Y),left,new(left.X,end.Y),new(end.X-41,end.Y)],gold,2,true);
        Vector2 River(float x)=>Plot(new V(x,Foundry.Canal(x)));
        for(int i=1;i<=128;i++)
        {
            var a=River(-38+(i-1)*.25f);var b=River(-38+i*.25f);
            Line(a,b,new("367c8e"),11);
            if(i%5==0)Line(a,b,aqua);
        }
        var c=Plot(Foundry.Cage);
        Diamond(c,11,gold);TextAt("Korb",c+Vector2.Down*29,17,pale,true,1,102,true);
        TextAt("Schlotgalerie",Plot(new(-22,184)),18,white,true,1,240,true);
        Diamond(center,17,rose);
        TextAt("Amboss",center+Vector2.Up*34,18,pale,true,1,164,true);
        for(int i=0;i<2;i++)
        {
            var pos=Plot(Foundry.Valve(i));
            var color=i==0?gold:mint;
            DrawArc(pos,8,0,Tau,22,color,3,true);
            TextAt(i==0?"Kupfer":"Jade",pos+new Vector2(i==0?-17:17,0),17,color,true,i==0?-1:0,117,true);
        }
        if(view.You.Data.Memories.Contains(Province.Memory(Site.Song)))Diamond(Plot(Foundry.Hidden),6,aqua);
    }
    void PracticeMap(Snapshot view)
    {
        var arena=view.People.Arena;
        bool duel=arena?.Mode==WarMode.Duel;
        var c=War.Center;
        var path=new Color("334958");
        float a=duel?Court.SideLimit:22,b=duel?Court.EndLimit:10;
        void Space(float x1,float y1,float x2,float y2)
        {
            var p=Plot(c+new V(x1,y1));DrawRect(new Rect2(p,Plot(c+new V(x2,y2))-p),path);
        }
        if(duel)
        {
            Space(-a,-b,a,b);
            foreach(var pond in Court.Ponds)
            {
                var (p,q)=(Plot(c+pond.A),Plot(c+pond.B));
                DrawLine(p,q,aqua with {A=.5f},pond.Radius*30);DrawCircle(p,pond.Radius*15,aqua with {A=.5f});DrawCircle(q,pond.Radius*15,aqua with {A=.5f});
            }
            foreach(var wall in Court.Walls)
            {
                var p=Plot(c+wall.Center-wall.Half);DrawRect(new Rect2(p,Plot(c+wall.Center+wall.Half)-p),pale);
            }
        }
        else
        {
            Space(-a,-b,-4.37f,b);Space(4.37f,-b,a,b);
            Space(-4.37f,-5.2f,4.37f,5.2f);
            var col=TeamColor(arena?.Control??0);
            DrawArc(Plot(c),68,0,Tau,48,col,2,true);
        }
        foreach(var team in new[]{War.West,War.East})
        {
            var spawn=War.StartAt(duel?WarMode.Duel:WarMode.Bridge,team,1);
            TextAt(Team(team),Plot(spawn)+Vector2.Up*59,17,TeamColor(team),true,1,151,true);
        }
    }

    void ProvincialSymbols(Snapshot view)
    {
        void RegionPin(V place,string name,Color tint,bool above)
        {
            var p=Plot(place);
            var label=new Vector2(p.X,above?287:499);
            Line(p,label,Fade(tint,.48f));
            Diamond(p,7,tint);Box(new(label.X-64,label.Y-14,128,28),Fade(ink,.84f),Fade(border,.3f));TextAt(name,label,16,tint,true,1,153,true);
        }
        RegionPin(Province.Sluice,"Förderkorb",pale,true);
        RegionPin(Province.Stop(Site.Fort).At,"Grauwacht",pale,false);
        if(view.People.Whale!=null || view.You.Data.Bestiary.ContainsKey(Kind.Whale))
            RegionPin(CloudSong.Stones[0],"Klangsteine",aqua,true);
    }
}
internal partial class Playfield
{
    void StartAtlas()
    {
        BeginBells();
        var d=subject!.Data;
        foreach(var site in Province.Sites)if(site.Hidden)d.Memories.Add(Province.Memory(site.Id));
        d.Memories.Add("Hirschpfad");
        foreach(var stone in Province.Places)if(Province.StoneEnabled(stone.Id))d.Visited.Add(stone.Id);
        d.Bestiary[Kind.Whale]=new(){Seen=1,Kills=1,Counters=3,Weathers=9};
        foreach(var x in Species.All.Keys)d.Bestiary.TryAdd(x,new(){Seen=1});
        d.Pins.Add(Province.OnRoad(533));
        for(int i=0;i<6;i++)show!.Data.Add(show.Data.Id(),"Das Wolkenlied","Mira und Nacht   ·   Drei Klangsteine am Schiefergrat");
        Open(Layer.Map);
    }
    void InspectAtlas()
    {
        long shaft=Province.Stop(Site.Lift).Preview;
        if(Clock==22)ui.AtlasTab(1);
        if(Clock==36)ui.AtlasTab(2);
        if(Clock==51){ui.AtlasTab(0);Open(Layer.Guide);}
        if(Clock==67){Open(Layer.Map);Outgoing=new(Verb.Visit,shaft);}
        if(Clock==71)Outgoing=new(Verb.Accept,shaft);
        if(Clock is 10 or 81)
        {
            var target=Clock==10?Province.Sluice:Foundry.West;
            var point=ui.Paper.Plot(target);
            Pointer=ui.MapPixel(new Vector2(point.X,point.Y));
            if(!ui.MapTarget(out var spot) || V.Distance(spot,target)>.002f)throw new InvalidOperationException("Map cursor "+target);
            Outgoing=new(Verb.Pin,Aim:spot);
        }
        show!.Submit(subject!,new(new(default,default,Number:Clock),Outgoing));Outgoing=default;
        show.Step();reelFrame=Wire.Inspect(show,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
        if(Clock is 19 or 31 or 48 or 64 or 93)Snap("Karte-"+Clock);
        if(Clock==100)
        {
            if(subject!.Data.Pins.Count!=3 || !Foundry.Approach(Hero.At))throw new InvalidOperationException("Map location");
            GD.Print("ATLAS_OK surface · furnace · pins · field guide");CloseGame();
        }
    }
}
