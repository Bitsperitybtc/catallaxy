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
    internal Kind SelectedSpecies=>species;
    Camera3D lens=null!;
    static bool InAuen(Kind k)=>ValeHunts.Local(k) || k is Kind.Moss or Kind.Otter or Kind.Root or Kind.Willow or Kind.Iria;
    void ShowDen(Kind k)
    {
        V at=k==Kind.Iria?Bellvale.Mouth:Observation.Nest(k);
        Game.Open(Layer.Map);
        mapTab=3;districtTab=2;placePage=0;
        choice=new(Catalog.Name(k),Province.Name(at),k==Kind.Iria?"Hier führt der Schrägschacht zum See.":"Hier lebt diese Art.",at,at);
    }
    internal void WindPage(){species=Kind.Moss;badges=BrowsingBag=false;}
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
            float scale=kind==Kind.Iria?3.389f:kind==Kind.Whale?3.27f:specimen.Boss?2.36f:specimen.Elite?1.86f:kind is Kind.Stag or Kind.Cairn or Kind.Ram?1.5f:kind==Kind.Heron?1.31f:kind is Kind.Bumble or Kind.Boar or Kind.Crab?1.117f:1;
            var at=kind==Kind.Iria?new Vector3(1.43f,2.317f,0):kind==Kind.Whale?new Vector3(.94f,2.77f,0):Vector3.Up*scale*(kind==Kind.Crab?.711f:kind==Kind.Boar?.977f:1.24f);
            lens.Size=scale*3.35f;
            lens.Position=at+new Vector3(0,5.75f,9);
            lens.LookAt(at);
        }
        specimen.Face=Battle.Rotate(V.UnitY,(kind==Kind.Iria?.912f:kind==Kind.Whale?1.13f:0)+.36f*Sin(Game.Clock*.017f));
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
        LabelAt(BrowsingBag?data.Bag.Items.Count+" Andenken":data.Bestiary.Count+" von "+Species.All.Count+" Arten gesehen",378,127,17,muted,false,0,202);
        Btn(598,106,143,40,Keys.Label(Button.Pouch)+"   Funde",()=>BrowseBag(true),BrowsingBag);
        Btn(754,106,149,40,"Tierwelt",()=>BrowseBag(false),!badges && !BrowsingBag);
        Btn(916,106,161,40,"Soloziele",Goals,badges);
        Btn(1090,106,155,40,"Schließen",()=>Game.Open(Layer.Game));
        if(BrowsingBag){BagPage(data);return;}
        if(badges){Records(data,snap);return;}
        if(!data.Bestiary.ContainsKey(species) && data.Bestiary.Keys.Any(k=>InAuen(k)==InAuen(species)))
            species=data.Bestiary.Keys.First(k=>InAuen(k)==InAuen(species));
        bool low=InAuen(species);
        Btn(194,172,119,38,"Auen",()=>species=Kind.Moss,low,16);
        Btn(319,172,118,38,"Ferne",()=>species=Kind.Moth,!low,16);
        int i=0;
        foreach(var k in Species.All.Keys.Where(k=>InAuen(k)==low))
        {
            bool known=data.Bestiary.ContainsKey(k);
            int y=221+i++*49;
            Btn(194,y,243,43,known?Catalog.Name(k):"·   ·   ·",()=>species=k,known && k==species,16,!known);
            if(known && data.Bestiary[k].Kills>0)Diamond(new(210,y+21),3.76f,laurel);
        }
        if(!data.Bestiary.TryGetValue(species,out var page))
        {
            LabelAt("Deine erste Beobachtung",842,317,27,gold,true,1);
            LabelAt(low?"Hinter jedem Stadttor genügt ein Blick aus der Nähe.":"Folge der östlichen Straße tief in den Flüsterforst.",842,367,18,white,false,1);
            return;
        }
        var stats=Species.Get(species);
        float x=494;
        Box(new(x,174,338,242),Fade(slate,.78f),border);
        bool wind=species==Kind.Moss && page.Wind;
        Sample(species,new(x+8,177),fieldNote:wind);
        LabelAt(Catalog.Name(species),867,206,25,pale,true,0,375);
        LabelAt(species switch {
            Kind.Willow or Kind.Matriarch=>"Elite",Kind.Whale or Kind.Founder or Kind.Iria=>"Boss",_=>"Wildtier"
        },867,245,17,muted);
        LabelAt(species==Kind.Whale?$"{page.Kills} {(page.Kills==1?"Landung":"Landungen")}   ·   {page.Counters} {(page.Counters==1?"Ton":"Töne")}":$"{page.Kills} besiegt   ·   {page.Counters} abgewehrt",867,299,18,mint);
        LabelAt("Heimat",867,345,17,gold,true);
        LabelAt(Province.Name(Observation.Nest(species)),867,382,18,white,false,0,195);
        if(low && !Game.InMatch && Lake.Surface(Me.At))
            Btn(1076,356,162,43,"Zum Revier",()=>ShowDen(species),false,16);
        if(Keepsake.From(species) is {} gift && data.Bag.Has(gift.Id))
        {
            var key=new Rect2(724,339,96,65);
            bool shine=key.HasPoint(Cursor);
            DrawCircle(key.GetCenter(),31,Fade(ink,.94f));
            DrawArc(key.GetCenter(),31,0,Tau,58,shine?pale:gold,shine?2:1,true);
            Token(key.GetCenter(),55,gift.Tile);
            Register(key,()=>BrowseBag(true,gift.Id));
        }
        Line(new(x,447),new(1240,447),Fade(border,.69f));
        LabelAt("Beobachtung",x,489,19,gold,true);
        LabelAt(stats.Habit,x,525,19,white,false,0,744);
        if(wind)LabelAt("Am Waldrand faltet sie den Hut, wenn der Wind dreht.",x,554,17,mint);
        LabelAt(species==Kind.Whale?"Das Wolkenlied":"Gegenwehr",x,595,19,gold,true);
        LabelAt(stats.Advice,x,632,19,white,false,0,744);
        if(species==Kind.Iria)
        {
            LabelAt(page.Kills>0?"Die zweite Glocke antwortet am Mühlrad.":"Unter dem Quellbruch ist es immer Nacht.",x,674,16,mint);return;
        }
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
