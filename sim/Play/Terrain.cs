#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum Weather:byte { Clear,Showers,Fog,Stars }
public enum Site:byte { Chimes,Spring,Antlers,Pool,MoonGate,GladeGate,Camp,RidgeCamp,Summit,Quarry,Rail,VillageRail,Lift,Fort,Song,Return,Tower,Weir }
public record LandmarkAction(Site Id,V At,string Name,string Act,string Hint,bool Hidden=false)
{
    public long Preview=>-100-(int)Id;
    public bool Close(V at)=>V.DistanceSquared(at,At)<4*4;
}

public sealed partial class Province
{
    // One front passes through the valley every four minutes. It lingers
    // above the pass, where the stellar herd can be tracked in the mist.
    public const int Season=60*240;
    public static Weather Sky(int tick,Region area)
    {
        if(area is Region.Foundry or Region.Keep or Region.Lake)return Weather.Clear;
        int phase=(tick+(area==Region.Ridge?570:area==Region.Pines?246:0))%Season;
        return phase switch {<5100=>Weather.Clear,<7800=>Weather.Showers,<11520=>Weather.Fog,_=>Weather.Stars};
    }
    public static string Forecast(Weather weather)=>weather switch {
        Weather.Showers=>"Schauer",Weather.Fog=>"Nebel",Weather.Stars=>"Sternennacht",_=>"Heiter"
    };
    public static int UntilFog(int now)=>((7800+Season-(now+570)%Season)%Season)/60;
    public static V Boulder(int x,float side)=>OnRoad(x,side);
    public static readonly V[] Outcrops=[
        Boulder(323,-4.88f),Boulder(339,5.95f),Boulder(378,6.35f),Boulder(407,-4.21f),
        Boulder(475,-5.22f),Boulder(498,5.88f),Boulder(638,4.96f),Boulder(670,-4.57f),
        Boulder(750,-4.61f),Boulder(879,5.65f),Boulder(934,-6.76f),Boulder(981,5.66f),
        Boulder(1031,-6.31f),Boulder(1062,6.94f)];
    public static bool Rock(V at,float margin=0)
    {
        if(at.X<311 || at.Y>120)return false;
        foreach(var p in Outcrops)
        {
            if(Abs(p.X-at.X)>3+margin)continue;
            if(V.DistanceSquared(p,at)<(1.37f+margin)*(1.37f+margin))return true;
        }
        return false;
    }
    public static float Ravine(float z)=>365+3.83f*Sin(.36f*z);
    public static bool Ford(V at)=>at.Y<120 && Abs(at.X-Ravine(at.Y))<3.86f;
    public static bool Talus(V at)=>at.Y<120 && at.X is >662 and <741 && Abs(at.Y-Trail(at.X))<7.7f+1.6f*Sin(at.X*.47f);
    public static bool Rough(V at)=>Ford(at) || Talus(at);
    public static bool Pathway(V at)=>Lake.Surface(at) && Abs(at.Y-Trail(at.X))<2.58f;
    public static float Footing(V p)=>Rough(p)?.618f:1;
    public static float NorthernDrop(float x)=>Trail(x)-Margin(x);
    public static bool Overlook(V p)=>p.X>560 && p.Y<NorthernDrop(p.X)+9;

    public static LandmarkAction[] Sites=>Landmarks.All;
    static class Landmarks
    {
    public static readonly LandmarkAction[] All=[
        new(Site.Chimes,new(-18.5f,-3.24f),"Die vier Windspiele","Die Windspiele anstoßen","Ein Klang trägt über den Fluss. Zu zweit erklingt die Antwort.",true),
        new(Site.Spring,Place(Stone.Shrine).At,"Gezeitenquelle","Wasserspiegel berühren","Die Spur der Otter endet in einem Spiegel aus Silber.",true),
        new(Site.Antlers,OnRoad(253,-13),"Die schlafende Hüterin","Moos vom Geweih streichen","Ein geweihloses Reh weist auf die zwei verborgenen Tore des Forsts.",true),
        new(Site.Pool,OnRoad(386,12),"Die Mondquelle","Pilzlicht ins Wasser tragen","Das Wasser leuchtet bis zur nächsten Wegkehre. Zu zweit blühen die Seerosen.",true),
        new(Site.MoonGate,OnRoad(227,6),"Älteres Wurzeltor","Durch die Wurzeln gehen","Kreuze den Forst und erreiche das jüngere Wurzeltor."),
        new(Site.GladeGate,OnRoad(442,-5),"Jüngeres Wurzeltor","Zu den alten Wurzeln","Der verborgene Pfad führt zurück zum Waldrand."),
        new(Site.Camp,Place(Stone.Pines).At,"Jägerbiwak","Am Feuer rasten","Hier kannst du Techniken und Talente wechseln und wieder aufbrechen."),
        new(Site.RidgeCamp,Place(Stone.Quarry).At,"Krähenpass","Am Feuer rasten","Weiter oben ist der Pfad verschüttet. Nördlich ist der Boden fest."),
        new(Site.Summit,Place(Stone.Ridge).At,"Schiefergrat","Am Feuer rasten","In der Senke westlich des Gipfels klingt ein Lied aus den Wolken."),
        new(Site.Quarry,OnRoad(867,-12),"Das versteinerte Ei","Den Sternen lauschen","Im Nebel ziehen drei Sterne zwischen den alten Signalfeuern entlang.",true),
        new(Site.Rail,OnRoad(1106,2),"Die alte Talbahn","Talbahn nach Brückenhain","Die Loren rollen zurück ins Dorf. Hier oben schaltest du auch die Bergfahrt frei."),
        new(Site.VillageRail,new(-11.82f,9.08f),"Die alte Bergbahn","Bergbahn zum Schiefergrat","Die Bahn wird oben am Grat freigeschaltet."),
        new(Site.Lift,Sluice,"Förderkorb","In die Gießerei fahren","Hinter dem Flüsterforst führt ein alter Schacht unter den Fluss."),
        new(Site.Fort,OnRoad(1142),"Die Hohe Pforte","Grauwacht ansehen","Die Feste friedlich erkunden. An der Hohen Pforte geht es zurück."),
        new(Site.Song,Foundry.Hidden,"Die erste Glocke","Dem Hammerlied lauschen","Im alten Schlot schlafen drei hohe Töne und ein tiefer.",true),
        new(Site.Return,Citadel.Peace+Citadel.Door,"Die Hohe Pforte","Zum Grat zurück","Die Treppe führt hinauf zur Talbahn."),
        new(Site.Tower,Citadel.Peace+Citadel.Bell,"Das Glockenspiel","Die Glocke anstimmen","Die Türme antworten, wenn zwei Besucher im Wechsel spielen."),
        new(Site.Weir,Citadel.Peace+Citadel.Hidden,"Das Lied des Wehrs","Das Wasserrad drehen","Die Schaufeln wecken Glühwürmchen im südlichen Mühlgraben.",true)
    ];
    }
    public static LandmarkAction Stop(Site s)=>Sites[(int)s];
    public static string Memory(Site id)=>"ort-"+id;
    public static bool Arrival(long id,out LandmarkAction details)
    {
        if(id<=-100 && id> -100-Sites.Length)
        {details=Sites[(int)(-id-100)];return true;}
        details=null!;return false;
    }
    public static bool Campfire(Site id)=>id is Site.Camp or Site.RidgeCamp or Site.Summit;
    public static bool Shortcut(Site id)=>id is Site.Rail or Site.VillageRail or Site.MoonGate or Site.GladeGate;
    public static V Destination(Site id)=>id switch {
        Site.Lift=>Foundry.Cage,
        Site.Fort=>Stop(Site.Return).At,Site.Return=>Stop(Site.Fort).At,
        Site.Rail=>Stop(Site.VillageRail).At,Site.VillageRail=>Place(Stone.Ridge).At,
        Site.MoonGate=>Stop(Site.GladeGate).At,Site.GladeGate=>Stop(Site.MoonGate).At,
        _=>Stop(id).At
    };

    // Normal, walkable route. Even at an obstructed crossing ordinary
    // directional input always leads to the permanent bridge.
    public static V RoadTarget(V at,int heading,float distance=3.25f)
    {
        foreach(float x in new[]{36f,129f,804f})
        {
            if((x-at.X)*heading< -6 || (x-at.X)*heading>12)continue;
            float z=Trail(x);
            if((x-at.X)*heading>5.5f && Abs(at.Y-z)>.53f)return new(x-heading*6.66f,z);
            if(Abs(at.Y-z)>1.37f && Abs(x-at.X)>2)return new(at.X,z);
            return new(x+heading*6.78f,z);
        }
        return OnRoad(Math.Clamp(at.X+distance*heading,-24,End-1));
    }
}
