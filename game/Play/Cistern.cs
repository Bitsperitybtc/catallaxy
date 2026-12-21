#nullable enable
using System;
using System.Collections.Generic;
using Godot;
using Catallaxy.World;
using static System.MathF;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    static readonly (string Label,V At)[] lakeStops=[
        ("Schacht",Lake.Landing),("Absatz",Lake.Porch),("Garten",Lake.Chime+new V(1.42f,2.2f)),("Stufen",Lake.At(.6f,33.41f)),
        ("Kaskade",Lake.At(-21.92f,50.22f)),("Vorhang",Lake.Fall),("Papier",Lake.Nest+new V(1.91f,1.486f)),("Iris",Lake.Iris+new V(-1.6f,1.55f)),
        ("Lungen",Lake.Crossing),("Bluete",Lake.West+new V(-1.84f,1.77f)),("Scherbe",Lake.East+new V(1.99f,1.471f)),("Flutwarte",Lake.Junction),
        ("Schwelle",Lake.Seat),("Glocke",Lake.Rope+new V(-1.972f,1.33f)),("Gewoelbe",Lake.Pool),("Glas",Lake.Spill+new V(-1.552f,1.781f)),
        ("Zulauf",Lake.At(-2.11f,-33.16f)),("Mund",Lake.At(1.47f,-49.8f)),("Rosette",Lake.At(-.92f,-74.26f)),
        ("Saum",Lake.At(-12.72f,-62.8f)),("Fenster",Lake.At(1.26f,-79.15f))
    ];
}

internal sealed partial class Landscape
{
    Cistern? cellar;
    bool Underwater;
    bool BelowLake(V player,int time)
    {
        if(!Lake.Below(player))
        {
            // The walk along the aqueduct gives us several seconds to
            // assemble the next view without holding up a click on the arch.
            if(!Underwater && firstVisit && world.OnlineMode && (player.Y is < -19 and > -118 && Abs(player.X)<48 ||
                world.View?.You.Data.Bag.Worn==Trinket.Bell && V.DistanceSquared(player,Lake.MillBank)<45*45))
            {
                if(cellar==null && LakeInk.Prepared)cellar=new(world);
                cellar?.Assemble(false);
            }
            if(!Underwater)return false;
            Underwater=false;cellar!.Root.Visible=false;
            sky.AmbientLightEnergy=.54f;firstSky=true;
            sun.RotationDegrees=new(-43,-122,0);sun.ShadowOpacity=.79f;
            return false;
        }
        if(!Underwater)
        {
            cellar??=new(world);
            cellar.Assemble(true);
            Underwater=true;
            cellar.Root.Visible=true;
            OpenHouse(player,time);
            firstSky=true;
            Front(player,time);Heat(player,time);Above(player,time);
            sky.AmbientLightColor=new("b6dafe");sky.AmbientLightEnergy=.54f;
            sun.RotationDegrees=new(-57,-120,0);sun.ShadowOpacity=.86f;
            sun.LightEnergy=.71f;sun.LightColor=new("ffefdd");
        }
        cellar!.Light(player,time,world.View?.People.Lake);
        return true;
    }
}

internal sealed partial class Cistern
{
    public readonly Node3D Root=new(){Name="Unter_der_Quelle",Position=P(0,0,Lake.Level)};
    readonly Playfield world;
    Texture2D beds=null!,glare=null!;
    IEnumerator<string>? construction;
    readonly MeshInstance3D[] skirts=new MeshInstance3D[4];
    readonly List<ShaderMaterial> inks=[];
    readonly Random dice=new(824110);
    float R(float a,float b)=>a+(b-a)*dice.NextSingle();
    static Vector3 Plumb(V p,float y=0)=>P(p.X,y,p.Y-Lake.Level);
    static Vector2 Local(V p)=>new(p.X,p.Y-Lake.Level);

    public Cistern(Playfield game)
    {
        world=game;
        Root.Visible=false;
        world.AddChild(Root);
        construction=SetPieces().GetEnumerator();
    }
    public void Assemble(bool immediate)
    {
        if(construction==null)return;
        visibleBuild=immediate;
        do
        {
            if(RaiseCliff())continue;
            if(!construction.MoveNext())
            {
                stones.Clear();
                construction.Dispose();
                construction=null;
                world.meter?.Section("see-fertig");
                return;
            }
            world.meter?.Section(construction.Current);
        }while(immediate);
    }
    IEnumerable<string> SetPieces()
    {
        var pages=LakeInk.Get();
        beds=LakeInk.Wash(pages.Map);glare=LakeInk.Rays(pages.Glints);
        yield return "see-licht";
        MeshInstance3D Sheet(string name,Vector2 size,float level,int layer)
        {
            var surface=Brush("reservoir");
            surface.SetShaderParameter("layer",layer);
            var mesh=new MeshInstance3D{Name=name,Mesh=new PlaneMesh{Size=size},Position=P(0,level,-7),
                MaterialOverride=surface,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            Root.AddChild(mesh);return mesh;
        }
        Sheet("Tiefe",new(198,281),-2.418f,0);
        Sheet("Fliesen",new(116,210),-.009f,1);
        var side=Brush("reservoir");
        side.SetShaderParameter("layer",2);
        for(int i=0;i<skirts.Length;i++)
        {
            var skin=skirts[i]=pages.Walls[i].Build(Root);
            skin.MaterialOverride=side;
            skin.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            yield return "see-kante";
        }
        foreach(string part in BuildGarden())yield return part;
    }
    ShaderMaterial Brush(string file)
    {
        var ink=new ShaderMaterial{Shader=ResourceLoader.Load<Shader>("res://Play/"+file+".gdshader")};
        ink.SetShaderParameter("depths",beds);
        ink.SetShaderParameter("light_tile",glare);
        ink.SetShaderParameter("extent",LakeInk.Area);
        ink.SetShaderParameter("level",Lake.Level);
        inks.Add(ink);
        return ink;
    }
    static float Progress(int now,int at,int span)=>at==0?0:Math.Clamp(1+(now-at)/(float)span,0,1);
    public void Light(V viewer,int time,LakeView? state)
    {
        var water=state?.Water;
        var ways=water?.Paths(time)??LakeWay.Dry;
        for(int i=1;i<4;i++)skirts[i].Visible=((int)ways&(1<<(i-1)))!=0;
        var fill=new Vector3(
            Progress(time,water?.Opened(LakeWay.Steps)??0,Lake.StairTravel),
            Progress(time,water?.Opened(LakeWay.Gallery)??0,Lake.WingTravel),
            Progress(time,water?.Opened(LakeWay.Overflow)??0,Lake.WindowTravel));
        var pulse=new Vector2(water is {West:>0}?Math.Clamp((time-water.West)/(float)Lake.WingTravel,0,1):0,
            water is {East:>0}?Math.Clamp((time-water.East)/(float)Lake.WingTravel,0,1):0);
        foreach(var mat in inks)
        {
            mat.SetShaderParameter("clock",time*(1f/60f));
            mat.SetShaderParameter("viewing",Local(viewer));
            mat.SetShaderParameter("filling",fill);
            mat.SetShaderParameter("response",pulse);
        }
        Illuminate(viewer,time,state);
    }
    partial void Illuminate(V viewer,int time,LakeView? view);
}
