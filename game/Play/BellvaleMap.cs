#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay
{
    static readonly Lazy<ImageTexture> plate=new(()=>
    {
        using var img=Image.LoadFromFile("res://emblem/Bellvale.png");
        if(img==null || img.GetSize()!=new Vector2I(2560,1792))
            throw new InvalidOperationException("Regionskarte fehlt · emblem/Bellvale.png");
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    });

    internal bool InVale=>mapTab==3 && Lake.Surface(Me.At);
    internal void BrowseArea()
    {
        if(Lake.Below(Me.At)){OpenSoundings();return;}
        mapTab=Lake.Surface(Me.At) && Province.Atlas.At(Me.At)?.Map==Chart.Vale?3:0;
        if(mapTab==3 && choice==null)
        {
            var ward=Bellvale.Part(Me.At);
            districtTab=0;
            choice=ward==Ward.City?destinations[0]:destinations[(int)ward];
        }
    }

    sealed record Destination(string Title,string Area,string Clue,V Ink,V Aim);
    static string GateClue(Ward land)=>land switch
    {
        Ward.Orchard=>"Fallobst führt zur alten Kelter.",
        Ward.Source=>"Folge den zerbrochenen Bögen.",
        Ward.Reeds=>"Stege bis zum offenen Wasser.",
        _=>"Über den Bach zur Farnlichtung."
    };
    static readonly Destination[] destinations=MakePlaces();
    static Destination[] MakePlaces()
    {
        var ls=new List<Destination>{
            new("Windrose","Brückenhain","Der Markt liegt am Mühlrad.",default,default)
        };
        foreach(var gate in Bellvale.Gates)
            ls.Add(new(gate.Name,Bellvale.Name(gate.Ward),GateClue(gate.Ward),gate.At,gate.At));
        foreach(var pin in Bellvale.Places.Skip(1))
        {
            var ward=Bellvale.Part(pin.At);
            var gate=Bellvale.Gates.FirstOrDefault(g=>g.Ward==ward);
            ls.Add(new(pin.Name,Bellvale.Name(ward),pin.Id switch{
                "arch"=>"Unter dem Bogen zum hängenden See.",
                "boat"=>"Dem langen Steg nach Süden folgen.",
                "cider"=>"Hinter den Terrassen im Westen.",
                "fern"=>"Der erste Wegstein im Osten.",
                "willow"=>"Am Ostufer der Schlucht.",
                "roots"=>"Der Weg in den Flüsterforst.",
                "tide"=>"Nördlich der alten Weide.",
                _=>"Von der Stadt durchs "+gate.Name+"."
            },pin.At,pin.At));
        }
        return ls.ToArray();
    }
    static readonly Destination[] homes=Bellhouse.All.Select(h=>new Destination(h.Name,
        h.Id==HomeId.Lodge?"Farnlichtung":h.At.X<0?"Brückenhain · Westufer":"Brückenhain · Ostufer",h.Id switch {
            HomeId.Mill=>"Direkt am Wasserrad.",
            HomeId.Guild=>"Die große Uhr über dem Markt.",
            HomeId.Herbalist=>"Das grüne Dach am Südsteg.",
            HomeId.Inn=>"Hinter dem Stand mit den Blumen.",
            HomeId.Gauges=>"Flussaufwärts vor der Stadtmauer.",
            HomeId.Kiln=>"Zwischen Wegwarte und Farntor.",
            HomeId.Boats=>"Beim Kranichtor am Südring.",
            _=>"Hinter dem östlichen Wegstein."
        },h.At,h.Apron)).ToArray();
    // Field notes and houses point to a safe spot at the foot of the
    // illustration. Free pins keep the exact world coordinate under G.
    Destination? choice;
    int districtTab,placePage;
    const int pageLength=8;
    static readonly Rect2 drawing=new(149,146,768,537.6f);
    internal V? Chosen=>choice?.Aim;
    Destination? LocationAt(Vector2 cursor,IEnumerable<V> pins)
    {
        if(!drawing.HasPoint(cursor))return null;
        float best=15.4f;
        Destination? hovered=null;
        void Find(Destination q)
        {
            var place=Plot(q.Ink);
            float gap=Min(place.DistanceTo(cursor),(place-Vector2.Down*7).DistanceTo(cursor));
            if(gap<best){hovered=q;best=gap;}
        }
        foreach(var q in destinations)Find(q);
        foreach(var q in homes)Find(q);
        foreach(var fav in pins)
            if(Chart.SamePage(Me.At,fav) && Paper.OnPaper(Paper.Plot(fav)) && cursor.DistanceTo(Plot(fav))<10)
                return new("Markierung",Province.Name(fav),"Persönliche Notiz auf der Karte.",fav,fav);
        var groundSpot=Paper.Read(Pair(cursor));
        if(hovered==null && Paper.Valid(Pair(cursor),Me.At,Sim.Ground as Province))
            hovered=new("Eigener Ort",Province.Name(groundSpot),"Begehbarer Punkt im Gelände.",groundSpot,groundSpot);
        return hovered;
    }

    void DrawBellvale(Snapshot scene)
    {
        Framed(new(126,68,1188,674));
        LabelAt("Glockenauen",157,108,27,pale,true,0,257);
        Btn(486,89,145,39,"Region",IgnoreClick,true,17);
        Btn(643,89,144,39,"Fernwege",()=>mapTab=0);
        Btn(799,89,164,39,"Entdeckungen",()=>Findings(0));
        Btn(975,89,144,39,"Chronik",()=>mapTab=2);
        Btn(1150,89,139,39,"Schließen",()=>Game.Open(Layer.Game));
        if(districtTab==1)
        {
            var min=ScreenPoint(Paper.World-Chart.Vale.World)*8;
            var size=drawing.Size*(8/Paper.Scale.X);
            DrawTextureRectRegion(plate.Value,drawing,new(min,size));
        }
        else DrawTextureRect(plate.Value,drawing,false);
        void SetGroup(int i){districtTab=i;placePage=0;choice=i==0?destinations[0]:i==1?homes[0]:destinations[5];}
        Btn(942,146,108,39,"Tore",()=>SetGroup(0),districtTab==0);
        Btn(1059,146,108,39,"Häuser",()=>SetGroup(1),districtTab==1);
        Btn(1176,146,112,39,"Umland",()=>SetGroup(2),districtTab==2);
        var marks=scene.You.Data.Pins;
        Destination? hovered=LocationAt(Cursor,marks);
        Register(drawing,()=>
        {
            var mark=LocationAt(MenuPosition(Game.Pointer),marks);
            if(mark==null)return;
            choice=mark;
            if(homes.Contains(mark))districtTab=1;
            else
            {
                int ix=Array.IndexOf(destinations,mark);
                if(ix<0)return;
                districtTab=ix<5?0:2;
                placePage=ix<5?0:(ix-5)/pageLength;
            }
        });
        V? pin=choice?.Aim;
        int from=districtTab==2?5+placePage*pageLength:0;
        var table=districtTab==1?homes:destinations;
        int number=districtTab==0?5:Math.Min(pageLength,table.Length-from);
        int height=districtTab==0?58:36;
        for(int i=0;i<number;i++)
        {
            var item=table[from+i];
            int y=201+height*i;
            Rect2 row=new(942,y,346,height-2);
            if(row.HasPoint(Cursor))hovered=item;
            var over=hovered==item;
            bool selected=choice==item;
            if(over || selected)Box(row,new Color(over?"37535b":"1f4147"),over?gold:border,4);
            else Line(new(945,y+height-2),new(1281,y+height-2),Fade(border,.41f),1);
            Register(row,()=>choice=item);
            var hue=selected?gold:over?white:pale;
            var mark=new Vector2(963,y+height*.48f);
            Diamond(mark,6.1f,selected?gold:over?mint:border);
            if(!selected)Diamond(mark,3.8f,ink);
            if(districtTab==1 && Bellhouse.All[i].Knows(scene.You.Data) ||
               districtTab==2 && Bellwalk.Nearby(item.Aim,.01f)?.Known(scene.You.Data)==true)Diamond(mark,3.8f,mint);
            LabelAt(item.Title,984,y+16,16,hue,true,0,240);
            if(districtTab==0)LabelAt(item.Area,985,y+39,15,selected?mint:muted,false,0,211);
            if(InReachOfMap())LabelAt($"{Round(V.Distance(item.Aim,Me.At))} m",1273,y+height*.48f,15,muted,false,-1,67);
        }
        if(districtTab==2)
        {
            int pages=(destinations.Length-5+pageLength-1)/pageLength;
            Btn(942,492,108,33,"Zurück",()=>placePage--,false,15,placePage==0);
            LabelAt($"{placePage+1} / {pages}",1116,508,16,muted,false,1);
            Btn(1176,492,112,33,"Weiter",()=>placePage++,false,15,placePage==pages-1);
        }
        else LabelAt(districtTab==0?"Jedes Tor führt in eine andere Landschaft.":"Die Nadel zeigt zur Haustür.",1113,509,15,muted,false,1,338);

        // The large seal and its button always refer to the same selection.
        // Opening the map from the field book can leave a stationary pointer
        // over another row. Preview it with a small ring, never move the pin.
        var detail=choice??destinations[0];
        Box(new(942,536,346,146),new Color("142c35"),border,7);
        LabelAt(detail.Title,959,559,19,gold,true,0,313);
        LabelAt(detail.Area,960,586,16,mint,false,0,314);
        int ix=Array.IndexOf(homes,detail);
        var known=ix>=0 && Bellhouse.All[ix].Knows(scene.You.Data)?Bellhouse.All[ix].Room:null;
        var local=Bellwalk.Nearby(detail.Aim,.01f);
        string info=known!=null?known.Host+"   ·   "+known.Work:local?.Known(scene.You.Data)==true?local.Way:detail.Clue;
        LabelAt(info,960,609,15,pale,false,0,314);
        bool hasPin=pin.HasValue && marks.Contains(pin.Value);
        var next=Province.Atlas.Exits(Bellvale.Map.Id).FirstOrDefault(s=>s.A==detail.Aim);
        bool passage=next.Id!=null && Province.Atlas.At(next.B)?.Map==Chart.Map(Me.At,WarMode.Peace);
        if(passage)Btn(1139,631,132,37,"Fernwege  ›",()=>{mapTab=0;mapLanding=next;},false,16);
        Btn(959,631,passage?168:311,37,hasPin?"Markierung entfernen":"Ort markieren",()=>
        {
            if(pin.HasValue)Game.Outgoing=new(Verb.Pin,Index:hasPin?-1:0,Aim:pin.Value);
        },hasPin,16,!pin.HasValue || !Province.Open(pin.Value));

        var spot=Plot(detail.Aim);
        if(districtTab==0)
            foreach(var gate in Bellvale.Gates)
            {
                var t=Plot(gate.At);
                var dir=ScreenPoint(gate.Outward);
                var m=t+dir*(dir.Y==0?66:34);
                if(spot.DistanceTo(m)<37 || Plot(Me.At).DistanceTo(m)<36)continue;
                TextAt(gate.Name,m,14,white,true,1,110,true);
            }
        if(districtTab==1)
            foreach(var home in Bellhouse.All)
                if(home.Apron!=detail.Aim && Paper.OnPaper(Paper.Plot(home.Apron)))
                {
                    var q=Plot(home.Apron);
                    Diamond(q,5.4f,ink);Diamond(q,3.8f,white);
                }
        if(districtTab!=1)
            foreach(var leaf in Bellwalk.Leaves)
                if(leaf.Known(scene.You.Data) && leaf.Site.At!=detail.Aim)
                {
                    var q=Plot(leaf.Site.At);
                    Diamond(q,7.2f,deepShade);Diamond(q,5.1f,mint);
                }
        if(InReachOfMap())
        {
            var h=Plot(Me.At);
            DrawCircle(h,12.4f,Fade(ink,.83f));
            DrawArc(h,13,0,Tau,36,white,1.7f,true);
        }
        MapCompany(scene);
        if(hovered!=null && V.DistanceSquared(hovered.Aim,detail.Aim)>55 && Paper.OnPaper(Paper.Plot(hovered.Aim)))
        {
            var h=Plot(hovered.Aim);
            DrawArc(h,7.9f,0,Tau,22,deepShade,3.83f,true);
            DrawArc(h,7.9f,0,Tau,22,pale,1.8f,true);
        }
        if(pin.HasValue && Paper.OnPaper(Paper.Plot(detail.Aim)))
        {
            if(detail.Aim!=Me.At && V.DistanceSquared(Me.At,detail.Aim)>1)
            {
                DrawArc(spot,12,0,Tau,29,deepShade,4.42f,true);
                DrawArc(spot,12,0,Tau,29,mint,2.52f,true);
                Diamond(spot,6,deepShade);Diamond(spot,3,mint);
            }
            if(detail.Title!="Eigener Ort")
            {
                var box=spot+Vector2.Up*(spot.Y<201 || districtTab==1?-36:36);
                var width=Min(226,Length(detail.Title,16,true)+34);
                box.X=Math.Clamp(box.X,266,801);
                var you=Plot(Me.At);
                if(InReachOfMap() && Abs(box.X-you.X)<width*.5f+19 && Abs(box.Y-you.Y)<34)
                    box.Y=Math.Clamp(you.Y+(box.Y>spot.Y?37:-37),165,665);
                Box(new(box.X-width*.5f,box.Y-14,width,28),Fade(ink,.931f),Fade(gold,.84f),6);
                TextAt(detail.Title,box,16,pale,true,1,width-21);
            }
        }
        string where=InReachOfMap()?"Du   ·   "+Province.Name(Me.At):"Du bist außerhalb dieses Ausschnitts";
        LabelAt(where,157,710,17,gold,true,0,377);
        LabelAt("Klick   Auswählen       "+Keys.Label(Button.Ping)+"   Markieren       Markierungen   "+marks.Count+" / 10",905,710,16,muted,false,-1,494);
        LabelAt("Entfernungen in Luftlinie",1115,710,15,muted,false,1,338);
    }
    bool InReachOfMap()=>Paper.OnPaper(Paper.Plot(Me.At));
    static readonly Color deepShade=new("10212b");
}
