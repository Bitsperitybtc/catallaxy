using System;
using System.Linq;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    static V Below(Site key,float x=0,float z=1.5f)=>Province.Stop(key).At+new V(x,z);
    // Identical path, camera and view ticks for art comparisons. The
    // extra scenes are a survey option, never a set of spawn locations.
    static readonly (string Label,V At)[] hamlet=[
        ("Dorf",new(-3,1.3f)),("Muehle",new(-11.11f,-2.16f)),("Ufer",new(-5,5.9f)),
        ("Platz",new(2.4f,1.18f)),("Kanal",new(-16,4.4f)),("Markt",new(14.55f,5.7f)),
        ("Tor",new(11,-3.78f)),("Ostweg",new(22,0)),("Bruecke",Province.OnRoad(36)),
        ("Moos",Province.OnRoad(49,4)),("Biwak",Province.OnRoad(68)),("Farn",Province.OnRoad(78)),
        ("Wiese",Province.OnRoad(98,3)),("Weide",new(148,-4)),("Schrein",new(154,-17))];
    static readonly (string Label,V At)[] flocks=[
        ("Familie",new(-10.43f,5.63f)),("Steg",new(-3.85f,4.78f)),
        ("Pflaster",new(-2.01f,.43f)),("Stand",new(9.56f,9.3f)),("Rad",new(-11.39f,-3.3f))];
    static readonly (string Label,V At)[] quays=[
        ("Backstube",new(-19.1f,-1.42f)),("Strauß",new(9,9.7f)),
        ("Garten",new(9.46f,5.45f)),("Laube",new(-19.3f,-5.56f)),
        ("AmRad",new(-10.22f,-4.11f)),("Stadtsteg",new(-7.627f,.33f)),
        ("Suedsteg",new(-6.9f,10.03f)),("Oststeg",Province.OnRoad(36)),("Weidensteg",Province.OnRoad(129))];
    static readonly (string Label,V At)[] stoops=[
        ("Kraeuter",new(-17.8f,16.9f)),("Herberge",new(18.71f,17.74f)),
        ("Uhr",new(7,-4.91f)),("Winde",new(-14.63f,-3.83f)),
        ("Turm",new(16.7f,5.94f)),("Gasse",new(7.5f,-15.99f)),("Schornstein",new(-14.9f,-13.68f)),
        ("Hang",new(-17.4f,6.1f)),("Ecke",new(-22.46f,10.07f))];
    static readonly (string Label,V At)[] sights=[
        ("Lichtung",Province.OnRoad(171)),("Waldtor",Below(Site.MoonGate)),
        ("Geweih",Below(Site.Antlers,1)),("Zelt",Below(Site.Camp,1,1)),("Hohlweg",Province.OnRoad(338)),
        ("Furt",Province.OnRoad(365)),("See",Below(Site.Pool)),("Schacht",Below(Site.Lift,1.3f,1.6f)),
        ("Loren",Province.OnRoad(581)),("Pass",Below(Site.RidgeCamp)),("Geröll",Province.OnRoad(682)),
        ("Spalt",Province.OnRoad(805)),("Eier",Below(Site.Quarry)),("Tal",new(890,Province.NorthernDrop(890)+2.2f)),
        ("Herde",Province.OnRoad(883,-10)),("Gipfel",Below(Site.Summit)),("Bahn",Below(Site.VillageRail))];
    static readonly (string Label,V At)[] passViews=[
        ("Schneise",Province.OnRoad(639)),("Kehre",new(647,-4)),("Bett",Province.OnRoad(661,-5.7f)),
        ("Einbruch",Province.OnRoad(682,-6)),("Überhang",new(701,-9)),("Bogen",new(726,8)),
        ("Haltepunkt",Province.OnRoad(738,-6)),("Rundung",new(752,12)),("Abstieg",new(769,15))];
    static readonly (string Label,V At)[] banks=[
        ("Weidenbrücke",Province.OnRoad(129)),("Weidenpfad",Province.Crossings[0].Left),
        ("Schreinpfad",Province.Crossings[1].Right),("Farnufer",Province.OnRoad(134,20)),
        ("Quellbach",Province.OnRoad(798,-12)),("Schieferbruch",Province.Crossings[2].Left),
        ("Schneewacht",Province.Crossings[2].Right),("Schieferbrücke",Province.OnRoad(804))];
    static readonly (string Label,V At)[] foundrySites=[
        ("Korb",Foundry.Cage),("Glocken",Foundry.Hidden+new V(0,3)),("Rinne",Foundry.Nests[0]),("Schwelle",Foundry.Threshold),
        ("Kupfer",Foundry.West),("Jade",Foundry.East),("Ofen",Foundry.Anvil)];
    static readonly (string Label,V At)[] fortSites=[
        ("Pforte",Below(Site.Fort)),("Empfang",Below(Site.Return)),("Winde",Citadel.Local(-50,-18)),
        ("Fluss",Citadel.Local(-37,0)),("Tor",Citadel.Local(-23.54f,0)),("Aufgang",Citadel.Local(-8,0)),
        ("Nord",Citadel.Local(1,-19)),("Gasse",Citadel.Local(21,0)),("Turm",Citadel.Local(36,1)),
        ("Sued",Citadel.Local(1,19)),("Wehr",Citadel.Local(-28.5f,28.67f)),("Steg",Citadel.Local(-37,23.5f)),
        ("Mauer",Citadel.Local(36,-10.16f)),("Vorhang",Citadel.Local(-23.44f,-4.86f)),("Ost",Citadel.Local(68,-1))];
    static readonly (string Label,V At)[] valeScenes=[
        ("Markt",new(-3,1.3f)),("West",new(-30,0)),("Nord",new(0,-29)),("Ost",new(29,1.3f)),("Sued",new(0,27)),
        ("Pegel",new(-14.63f,-16.11f)),("Ofen",new(20,-8)),("Kahn",new(8.7f,21.88f)),
        ("Wende",new(25.71f,16.3f)),("Fallobst",new(-57,0)),("Kelter",Bellvale.Press),
        ("Quelle",new(8,-88)),("Zulauf",new(45,-61)),("Becken",new(-34,-78)),
        ("Insel",new(-42,65)),("Schilf",new(16,54)),("Ufer",new(14,86)),("Wrack",new(54,58))];
    static readonly (string Label,V At)[] woodlots=[
        ("Osttor",Province.OnRoad(30)),("Otter",Province.OnRoad(37.88f)),("Pfote",new(46,4)),
        ("Pilze",new(55,7)),("Haus",Province.OnRoad(76)),("Wiese",new(91,11)),
        ("Waldrand",new(105,-1.7f)),("Stamm",new(74,42)),("Innen",Bellvale.Hollow),
        ("Lichtung",new(91,36)),("Ruine",Bellvale.Sill(-1)),("Furt",Bellvale.Sill(1)),
        ("Weide",Province.OnRoad(129)),("Pfeiler",Province.Crossings[0].Left),
        ("Wurzeln",new(149,-4)),("Schrein",Province.Place(Stone.Shrine).At),
        ("Tiefwald",Bellvale.MouthOfWood),("Ausgang",Province.OnRoad(174)),("Aue",new(121,31))];
    static readonly (string Label,V At)[] marshes=[
        ("Kranich",new(0,29)),("Schilf",new(3,40)),("Fischer",new(10,47)),("Ufer",new(16,54)),
        ("Reusen",new(28,53)),("Rad",new(54,58)),("Havarie",new(57,61)),("Bucht",new(11,70)),
        ("Kai",new(13,79)),("Kran",Bellvale.Jetty),("Anleger",Bellvale.Pontoon),
        ("Boote",new(9,91)),("Vogelsang",new(-19,60)),("Westarm",new(-25,72)),
        ("Insel",Bellvale.Lily),("Bluete",new(-41,68)),("Lotus",new(-44,57)),
        ("Pfad",new(-45,51)),("Lichtung",new(-36,37))];
    static readonly (string Label,V At)[] sources=[
        ("Tor",new(0,-29)),("ErsterBogen",new(1,-34)),("Schatten",new(2,-40)),
        ("Zweiter",new(5,-57)),("Bruch",new(3,-69)),("Fisch",new(6,-79)),
        ("See",Bellvale.Mouth),("Grotte",new(8,-93)),("Fels",new(-34,-78)),
        ("Kaskade",new(-35,-79)),("Hof",new(51,-59)),("Keramik",new(53,-54)),
        ("Bruecke",new(36,-61)),("Weiher",new(26,-44)),("Rueckweg",new(0,-23)),
        ("Bach",new(-21,-60)),("Westen",new(-35,-63)),("Furt",new(24,-74))];
    static readonly (string Label,V At)[] farms=[
        ("Stieg",new(-33,0)),("Wagen",new(-43,2)),("Talmund",new(-52,2)),
        ("Obst",new(-64,-4)),("Bogen",new(-81,1)),("Vorplatz",new(-99,-3)),
        ("Kelter",new(-110,-6)),("Hain",new(-61,-21)),("Kuppeln",new(-77,-41)),
        ("Imker",new(-81,-44)),("Stroh",new(-83,30)),("Bruch",new(-72,34)),
        ("Wall",new(-123,-29)),("Kuppe",new(-83,-69)),("Heimweg",new(-43,13))];
    static readonly (string Label,V At)[] shopfronts=Array.ConvertAll(Bellhouse.All,h=>(h.Id.ToString(),h.Apron));
    static readonly (string Label,V At)[] rooms=Array.ConvertAll(Bellhouse.All,h=>(h.Id.ToString(),h.Hall));
    static (string Label,V At)[] GalleryStops=>Options.Has("--lake-scenes")?lakeStops:Options.Has("--ferns")?woodlots:Options.Has("--marsh")?marshes:Options.Has("--source")?sources:Options.Has("--farms")?farms:Options.Has("--shopfronts")?shopfronts:Options.Has("--rooms")?rooms:Options.Has("--vale-scenes")?valeScenes:Options.Has("--flock") || Options.Has("--bank-view")?flocks:Options.Has("--quays")?quays:Options.Has("--stoops")?stoops:Options.Has("--hamlet")?hamlet:Options.Has("--pass-views")?passViews:Options.Has("--gorges")?banks:Options.Has("--fort")?fortSites:Options.Has("--hall")?foundrySites:sights;
    int sightIndex=-1;
    void BeginSurvey()
    {
        theatre=new(":memory:");var state=theatre.Read();
        state.Tick=Options.Number("--season",Options.Has("--treeline")?Windshift.Span*5:1100);
        if(Options.Has("--vault-test"))state.Water=new(state.Id(),108,260,440);
        else if(Options.Has("--bowl-test"))state.Water=new(state.Id(),108);
        else if(Options.Has("--lake-scenes") || Options.Has("--lake-paper"))state.Water=Options.Has("--drained")?new(state.Id()):new(state.Id(),108,260,440,Options.Has("--unstruck")?0:547);
        theatre.Save(state,[]);
        show=new Realm(theatre);
        if(Options.Has("--pass-walk") || Options.Has("--treeline") || Options.Has("--wax-walk") || Options.Has("--waterwalk"))show.SeedProvince();
        subject=show.Enter(Guid.NewGuid().ToString("N"),Options.Hero.ToString(),Options.Hero);
        Sim=show.Sim;Hero=subject.Body;Demo=true;
        if(!Options.Has("--wax-walk") && !Options.Has("--waterwalk"))
        {
            subject.Data.Experience=720;subject.Data.Learned=63;subject.Data.WorldSkills=7;
            subject.Data.Build=Hero.Build=Loadout.Template(0);
        }
        Lens.Size=Math.Clamp(Options.Number("--survey-zoom",Options.Has("--horizon")?31:23),7,31);
        Land=new Landscape(this);reelFrame=Wire.Inspect(show,subject);
        int spot=Options.Number("--place",-1);
        if(Options.Has("--postcard"))Postcard=true;
        if(Options.Has("--vault-test") || Options.Has("--waterwalk"))StartDive();
        else if(Options.Has("--bowl-test"))OpenScore();
        else if(Options.Has("--stroll"))OpenWalk();
        else if(Options.Has("--treeline"))
        {
            sightIndex=0;
            Hero.At=Hero.Prev=Province.OnRoad(541);
            Land.Visit(Hero.At,Time);Present(true);
        }
        else if(Options.Has("--pass-walk"))
        {
            sightIndex=0;
            Hero.At=Hero.Prev=Switchbacks.High[Options.Has("--downhill")?Switchbacks.High.Length-1:0];
            Land.Visit(Hero.At,Time);Present(true);
        }
        else if(Options.Has("--herd"))MoveSight(12);
        else if(Options.Has("--flock"))MoveSight(2);
        else if(spot>=0)MoveSight(spot);
        else MoveSight(0);
    }
    void MoveSight(int index)
    {
        sightIndex=index;
        Hero.At=Hero.Prev=GalleryStops[index].At;
        Hero.Face=new V(.68f,.78f);
        Land!.Visit(Hero.At,Time);Present(true);
    }

    void StarsView()
    {
        var p=subject!;
        var d=p.Data;
        Request command=default;
        if(Clock==45)command=new(Verb.Visit,Province.Stop(Site.Quarry).Preview);
        if(Clock==385){Open(Layer.Guide);ui.Goals();}
        if(Clock==493){Open(Layer.Game);command=new(Verb.Title,Index:(int)Feat.Trail);}
        V dir=d.StarBegin==0?default:Distinctions.Star(d.Stars(),Time)-Hero.At;
        show!.Submit(p,new(new(dir,Hero.At+dir,Number:Clock),command));show.Step();
        reelFrame=Wire.Inspect(show,p);
        Land!.Visit(Hero.At,Time);Present(false);
        if(Clock is 36 or 109 or 173 or 236 or 312 or 410 or 527)Snap("Sternenspur-"+Clock);
        if(Clock==590)
        {
            if(d.Title!=Feat.Trail)GD.PushError($"HERD_FAIL {Hero.At} {p.Hint}");
            else GD.Print("HERD_OK "+d.Success(Feat.Trail));
            CloseGame();
        }
    }

    int waypoint,walkEnd;
    void SwitchbackWalk()
    {
        if(Clock==37)Open(Layer.Map);
        if(Clock==152)Open(Layer.Game);
        bool descending=Options.Has("--downhill");
        V aim=Clock<179?default:Switchbacks.Walk(Hero.At,ref waypoint,descending);
        show!.Submit(subject!,new(new(aim,Hero.At+(aim==default?(descending?-V.UnitX:V.UnitX):aim),Number:Clock)));
        show.Step();reelFrame=Wire.Inspect(show,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
        if(Hero.InCombat(Time) || Hero.Stride<1 || !Hero.Alive || Clock>2700)
        {
            GD.PushError($"PASS_FAIL frame={Clock} at={Hero.At} hp={Hero.Hp} stride={Hero.Stride}");
            GetTree().Quit(1);
        }
        if(Clock is 25 or 119 or 158 || Clock%155==29)
        {
            Snap("Kehre-"+Clock);
            GD.Print($"HOCH {Clock} pos={Hero.At} hp={Hero.Hp} leg={waypoint}");
        }
        if(walkEnd==0 && waypoint==Switchbacks.High.Length)
        {
            walkEnd=Clock;
            GD.Print($"PASS_OK {Hero.Kind} frames={Clock-179} end={Hero.At} hp={Hero.Hp} west={descending}");
        }
        if(walkEnd>0 && Clock>walkEnd+62)CloseGame();
    }

    bool caughtFold,openAgain;
    void WindWalk()
    {
        if(Clock==318){ui.WindPage();Open(Layer.Guide);}
        if(Clock==623)Open(Layer.Game);
        var target=Clock>645?Province.OnRoad(562):Windshift.Den+new V(-1.51f,2.38f);
        V dir=target-Hero.At;
        if(dir.Length()<.12f)dir=default;
        show!.Submit(subject!,new(new(dir,dir==default?Windshift.Den:target,Number:Clock)));
        show.Step();reelFrame=Wire.Inspect(show,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
        var animal=show.Fauna.Single(u=>u.Kind==Kind.Moss && u.At.X>541);
        var model=Figures[animal.Id];
        bool seen=subject!.Data.Bestiary.TryGetValue(Kind.Moss,out var page) && page.Wind;
        if(Clock<248 && model.Fold>.98f && seen && model.Parent.Visible)caughtFold=true;
        if(Clock<287 && caughtFold && model.Fold<.02f)openAgain=true;
        if(Clock is 19 or 91 or 121 or 131 or 150 or 174 or 217 or 287 or 385 or 553 or 701)
        {
            Snap("Waldrand-"+Clock);
            GD.Print($"WIND {Clock} t={Time} fold={model.Fold:F2} note={seen} x={Hero.At.X:F1} z={Hero.At.Y:F1} ok={Hero.Hp} angle={animal.Face}");
        }
        if(Clock==807)
        {
            if(!openAgain || Hero.At.X<561 || !seen || Hero.Hp!=Hero.MaxHp || animal.Hp!=animal.MaxHp)
            {
                GD.PushError($"WIND_FAIL {Hero.At} {caughtFold} {openAgain} {seen} hp={animal.Hp} {subject.Hint}");
                GetTree().Quit(1);
            }
            else{GD.Print("SURVEY_OK Windwechsel");CloseGame();}
        }
    }

    void FlightTest()
    {
        V goal=Clock<69?GalleryStops[2].At:Clock<217?new(4.73f,.912f):new(9.184f,.147f);
        V dir=goal-Hero.At;
        if(dir.LengthSquared()<.018f)dir=default;
        show!.Submit(subject!,new(new(dir,goal,Number:Clock)));
        show.Step();reelFrame=Wire.Inspect(show,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
        if(Clock is 22 or 77 or 88 or 96 or 102 or 109 or 117 or 128 or 139 or 166 or 188 or 217 or 295 or 496 or 541 or 575 or 636)
        {
            Snap("Flug-"+Clock.ToString("000"));
            if(Options.Has("--trace"))GD.Print($"FLOCK {Clock} x={Hero.At.X:F2} start={Land.DoveFlights} return={Land.DoveReturns}");
        }
        if(Clock==655)
        {
            int target=Config.Reduced?0:4;
            if(Land.DoveFlights!=target || Land.DoveReturns!=target || Hero.At.X<8.9f)
            {
                GD.PushError($"FLOCK_FAIL {Land.DoveFlights}/{Land.DoveReturns} x={Hero.At.X}");
                GetTree().Quit(1);
            }
            else{GD.Print($"FLOCK_OK {target}");CloseGame();}
        }
    }

    void ScoutView()
    {
        if(pilgrimage!=null){DiveView();return;}
        if(Options.Has("--lake-paper")){LakePaper();return;}
        if(Options.Has("--bowl-test")){ReadScore();return;}
        if(Options.Has("--wax-walk")){OrchardVisit();return;}
        if(Options.Has("--wisp-test")){TestWisps();return;}
        if(Options.Has("--bag-paper")){BagCheck();return;}
        if(Options.Has("--field-paper")){FieldPaper();return;}
        if(Options.Has("--vale-paper")){PaperTest();return;}
        if(Options.Has("--host-test")){VisitCheck();return;}
        if(Options.Has("--stroll")){Stroll();return;}
        if(Options.Has("--stone-check")){VisitStones();return;}
        if(Options.Has("--flock")){FlightTest();return;}
        if(Options.Has("--treeline")){WindWalk();return;}
        if(Options.Has("--pass-walk")){SwitchbackWalk();return;}
        if(Options.Has("--herd")){StarsView();return;}
        int spot=Options.Number("--place",-1);
        int delay=Options.Number("--pace",25);
        if(spot<0 && Clock%delay==0)
        {
            if(sightIndex+1==GalleryStops.Length){GD.Print("SURVEY_OK");CloseGame();return;}
            MoveSight(sightIndex+1);
        }
        V dir=Clock%delay>=12 && Clock%delay<18?V.UnitX:default;
        if(spot>=0)dir=Clock>36 && Clock<236?Province.RoadTarget(Hero.At,1)-Hero.At:default;
        if(Options.Has("--fixed-eye"))dir=V.Zero;
        show!.Submit(subject!,new(new(dir,Hero.At+dir,Number:Clock)));
        show.Step();reelFrame=Wire.Inspect(show,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
        if(Clock%delay==delay-3)Snap(GalleryStops[sightIndex].Label+(spot>=0?"-"+Clock:""));
        if(spot>=0 && Clock>Options.Number("--length",287)){GD.Print("SURVEY_OK");CloseGame();}
    }
}
