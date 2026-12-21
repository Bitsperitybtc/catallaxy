using Godot;
using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    SubViewport? studio;
    Node3D? modelRoot;
    Critter? studyModel;
    Unit? specimen;
    Kind species=Kind.Moss;
    Camera3D lens=null!;
    internal void WindPage(){species=Kind.Moss;badges=false;}
    void Sample(Kind kind,Vector2 point,Observation? lesson=null,float size=1,bool fieldNote=false)
    {
        if(studio==null)
        {
            studio=new SubViewport{Size=new(512,364),OwnWorld3D=true,TransparentBg=true,
                RenderTargetUpdateMode=SubViewport.UpdateMode.Once,Msaa3D=Viewport.Msaa.Msaa2X};
            AddChild(studio);
            lens=new(){Projection=Camera3D.ProjectionType.Orthogonal};
            studio.AddChild(lens);
            studio.AddChild(new DirectionalLight3D{RotationDegrees=new(-48,-34,0),LightEnergy=.62f,LightColor=new("fff0d3")});
            studio.AddChild(new WorldEnvironment{Environment=new Godot.Environment {
                AmbientLightSource=Godot.Environment.AmbientSource.Color,
                AmbientLightColor=new("cbd8ff"),AmbientLightEnergy=.48f
            }});
        }
        if(specimen?.Kind!=kind)
        {
            modelRoot?.QueueFree();
            modelRoot=new Node3D();studio.AddChild(modelRoot);
            studyModel=new(modelRoot,kind);
            specimen=new(0,kind,0,default,default);
            float scale=kind==Kind.Whale?3.27f:specimen.Boss?2.36f:specimen.Elite?1.86f:kind is Kind.Stag or Kind.Cairn or Kind.Ram?1.5f:1;
            var at=kind==Kind.Whale?new Vector3(.94f,2.77f,0):Vector3.Up*scale*1.24f;
            lens.Size=scale*3.35f;
            lens.Position=at+new Vector3(0,5.75f,9);
            lens.LookAt(at);
        }
        specimen.Face=Battle.Rotate(V.UnitY,(kind==Kind.Whale?1.13f:0)+.36f*Sin(Game.Clock*.017f));
        specimen.Action=lesson?.Subject.Action??default;
        specimen.Target=lesson?.Subject.Target??-1;
        studyModel!.Pose(specimen,lesson?.Now??Game.Clock,0,false,fieldNote);
        studio.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
        DrawTextureRect(studio.GetTexture(),new(point,new Vector2(322,229)*size),false);
    }
    void Guide(Snapshot snap)
    {
        using var panel=PanelZoom();
        var data=snap.You.Data;
        Framed(new(152,78,1136,642));
        LabelAt("Feldbuch",196,125,30,pale,true);
        LabelAt(data.Bestiary.Count+" von "+Species.All.Count+" Arten gesehen",414,127,18,muted);
        Btn(754,106,149,40,"Tierwelt",()=>badges=false,!badges);
        Btn(916,106,161,40,"Soloziele",()=>badges=true,badges);
        Btn(1090,106,155,40,"Schließen",()=>Game.Open(Layer.Game));
        if(badges){Records(data,snap);return;}
        if(!data.Bestiary.ContainsKey(species) && data.Bestiary.Count!=0)species=data.Bestiary.Keys.First();
        int i=0;
        foreach(var k in Species.All.Keys)
        {
            bool known=data.Bestiary.ContainsKey(k);
            Btn(194,171+i++*42,243,37,known?Catalog.Name(k):"·   ·   ·",()=>species=k,known && k==species,16,!known);
        }
        if(!data.Bestiary.TryGetValue(species,out var page))
        {
            LabelAt("Deine erste Beobachtung",842,317,27,gold,true,1);
            LabelAt("Folge den Pfoten am Bach. Schon ein Blick aus der Nähe genügt.",842,367,18,white,false,1);
            return;
        }
        var stats=Species.Get(species);
        float x=494;
        Box(new(x,174,338,242),Fade(slate,.78f),border);
        bool wind=species==Kind.Moss && page.Wind;
        Sample(species,new(x+8,177),fieldNote:wind);
        LabelAt(Catalog.Name(species),867,206,25,pale,true,0,375);
        LabelAt(species switch {
            Kind.Willow or Kind.Matriarch=>"Elite",Kind.Whale or Kind.Founder=>"Boss",_=>"Wildtier"
        },867,245,17,muted);
        LabelAt(species==Kind.Whale?$"{page.Kills} {(page.Kills==1?"Landung":"Landungen")}   ·   {page.Counters} {(page.Counters==1?"Ton":"Töne")}":$"{page.Kills} besiegt   ·   {page.Counters} abgewehrt",867,299,18,mint);
        LabelAt("Heimat",867,345,17,gold,true);
        LabelAt(Province.Name(Province.Zone(Observation.Nest(species))),867,382,18,white,false,0,353);
        Line(new(x,447),new(1240,447),Fade(border,.69f));
        LabelAt("Beobachtung",x,489,19,gold,true);
        LabelAt(stats.Habit,x,525,19,white,false,0,744);
        if(wind)LabelAt("Am Waldrand faltet sie den Hut, wenn der Wind dreht.",x,554,17,mint);
        LabelAt(species==Kind.Whale?"Das Wolkenlied":"Gegenwehr",x,595,19,gold,true);
        LabelAt(stats.Advice,x,632,19,white,false,0,744);
        int column=0;
        foreach(Weather weather in Enum.GetValues<Weather>())
        {
            bool recorded=(page.Weathers&(1<<(int)weather))!=0;
            float left=x+column++*186;
            Diamond(new(left+6,674),recorded?5:3,recorded?mint:border);
            LabelAt(Province.Forecast(weather),left+20,680,16,recorded?mint:muted);
        }
    }
}
