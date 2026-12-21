using Godot;
using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    int mapTab;
    internal void AtlasTab(int i){mapTab=i;species=Kind.Whale;}
    void Compass(Snapshot scene)
    {
        if(!Me.Alive)return;
        var zone=Province.Zone(Me.At);
        if(zone is Region.Ridge or Region.Pines)
        {
            var sky=Province.Sky(Now,zone);
            var weather=zone==Region.Ridge && sky==Weather.Showers?"Schnee":Province.Forecast(sky);
            StatusLine(weather+(Province.Rough(Me.At)?Province.Ford(Me.At)?"   ·   Furt":"   ·   Geröll":""),
                pale);
        }
        StarSigns(scene);
        if(Me.InCombat(Now))return;
        if(scene.You.Data.Blessing>Now)
            StatusLine("Reisesegen   ·   "+Ceiling((scene.You.Data.Blessing-Now)/60f)+" s",mint);
        foreach(var stop in Province.Sites)
        {
            if(stop.Close(Me.At))
            {
                if(scene.People.Offers.Any(o=>o.Near(Me.At)))continue;
                TextAt(Keys.Label(Button.Use)+"   ·   "+stop.Name,new(720,InfoHeight),18,pale,false,1,405,true);
                continue;
            }
            if(stop.Hidden || V.DistanceSquared(stop.At,Me.At)>120)continue;
            bool fire=Province.Campfire(stop.Id);
            if(fire && Game.HoverStone(out var marker) && marker.At==stop.At)continue;
            var point=fire?Point(stop.At-new V(4.05f,3.9f),2.93f):Point(stop.At,3.98f);
            if(point.Y<138 || point.Y>780-104*Config.Scale || point.X is <110 or >1330)continue;
            TextAt(stop.Name,point,17,pale,true,1,219,true);
        }
    }
    void Places(Snapshot scene,Action<string,Action,bool> add)
    {
        foreach(var stop in Province.Sites)
        {
            if(!stop.Close(Me.At))continue;
            var why=Realm.ClosedRoad(scene.You.Data,stop.Id);
            if((Province.Shortcut(stop.Id) || stop.Id is Site.Lift or Site.Fort or Site.Return) && why=="")
                add(stop.Act,()=>Game.Inspect(stop.Preview),true);
            else add(why!=""?stop.Name+"   ·   Weg erfahren":stop.Act,
                ()=>Game.Send(new(Verb.Visit,stop.Preview)),!Province.Campfire(stop.Id));
        }
    }
    void TravelPrompt(LandmarkAction stop)
    {
        LabelAt(stop.Name,720,270,24,gold,true,1);
        LabelAt(stop.Hint,720,319,18,white,false,1,539);
        var at=Province.Destination(stop.Id);
        var a=new Vector2(585,404);var b=new Vector2(855,404);
        Line(a,b,border);Diamond(a,8,gold);Diamond(b,12,aqua);
        LabelAt("Hier",a.X,439,16,muted,false,1);
        LabelAt(Province.Name(at)+(stop.Id is Site.Lift or Site.Fort or Site.Return?"":"    ·    "+Round(V.Distance(Me.At,at))+" m"),b.X,439,16,mint,false,1);
        Btn(451,540,248,53,"Hier bleiben",()=>{Game.Send(new(Verb.Decline));Game.Inspecting=0;});
        Btn(728,540,260,53,"Aufbrechen",()=>{Game.Send(new(Verb.Accept,stop.Preview));Game.Inspecting=0;},true,18);
    }

    bool ChronicleTab(Snapshot scene)
    {
        if(Lake.Surface(Me.At))Btn(392,151,161,40,"Glockenauen",()=>mapTab=3);
        Btn(568,151,154,40,Lake.Below(Me.At)?"Wasserkarte":Lake.Surface(Me.At)?"Fernwege":"Karte",()=>mapTab=0,mapTab==0);
        Btn(732,151,154,40,"Entdeckungen",()=>Findings(mapTab==1?notebook:Lake.Below(Me.At)?1:mapTab==0?2:Me.At.X<Bellvale.Join?0:2),mapTab==1);
        Btn(896,151,154,40,"Chronik",()=>mapTab=2,mapTab==2);
        if(mapTab==0)return false;
        int line=0;
        if(mapTab==1)
        {
            FindingTabs();
            if(notebook==0){WalkDiary(scene.You.Data);return true;}
            if(notebook==1){LakeDiary(scene.You.Data);return true;}
            foreach(var spot in Province.Sites.Where(s=>s.Hidden))
            {
                var place=Province.Name(spot.At);
                var known=scene.You.Data.Memories.Contains(Province.Memory(spot.Id));
                int y=220+line++*46;
                Diamond(new(207,y),5,known?gold:border);
                LabelAt(known?spot.Name:"Unentdeckt",233,y,18,known?pale:muted,true,0,293);
                if(known)
                    LabelAt(spot.Hint,523,y,17,muted,false,0,699);
                else LabelAt(place+"    ·    "+Clue(spot.Id),523,y,17,muted,false,0,699);
                Line(new(208,y+23),new(1229,y+23),Fade(border,.39f));
            }
            LabelAt(scene.You.Data.Memories.Contains("Hirschpfad")?"Wurzeltore geöffnet":"Suche die Hüterin im Forst",210,551,17,mint);
            LabelAt(scene.You.Data.Visited.Contains(Stone.Ridge)?"Bergbahn geöffnet":"Die Bergbahn öffnet am Grat",1215,551,17,mint,false,-1);
        }
        else
        {
            if(scene.People.Banner is {Length:>0} holder)
            {
                GuildMark(holder,new(223,211));
                LabelAt("Grauwacht trägt das Banner von "+holder,249,211,17,gold,true,0,832);
            }
            if(scene.People.Stories.Length==0)LabelAt("Noch keine geteilte Erinnerung.",720,359,20,muted,false,1);
            foreach(var story in scene.People.Stories.Reverse())
            {
                int y=255+line++*60;
                Diamond(new(206,y),5,gold);
                LabelAt(story.Title,228,y,18,pale,true,0,295);
                LabelAt(story.Detail,537,y,17,muted,false,0,682);
                Line(new(205,y+29),new(1232,y+29),Fade(border,.46f));
            }
        }
        return true;
    }
    static string Clue(Site id)=>id switch {
        Site.Chimes=>"Wo das Wasser die Mühle antreibt, klingt ein Lied im Westen.",
        Site.Spring=>"Nasse Pfoten kreuzen die Schlucht und führen nach Norden.",
        Site.Antlers=>"Nördlich des ersten Wurzeltors steht ein steinerner Hirsch.",
        Site.Pool=>"Nach der Furt wachsen im Süden schimmernde Blüten.",
        Site.Weir=>"Hinter der südlichen Brücke ganz nah am Wasser bleiben.",
        Site.Song=>"Am Nordrand der Schlotgalerie steht eine vergessene Glocke.",
        Site.Quarry=>"Suche die andere Seite des Abgrunds nach dem Gelege ab.",
        _=>"Suche die weiteste Aussicht."
    };
}
