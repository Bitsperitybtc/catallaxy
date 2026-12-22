using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// Small instanced props. The same geometry hangs in the air as the wizard lifts
// it and falls behind actors when the camera line crosses them.
internal sealed partial class SpellArt
{
    readonly Node3D root=new();
    readonly Strokes ink;
    readonly MeshInstance3D shard, splinter;
    readonly List<MeshInstance3D> crystals=[], pieces=[];
    int used,small;

    public SpellArt(Node3D world)
    {
        world.AddChild(root);
        ink=new Strokes(root);seals=new Seals(root,4);
        Glass();
        PrepareFlecks();Sculpt();ShieldPanel();Tent();WorkshopProps();HikingTools();
        var g=new Geometry();
        var deep=new Color("24667b");var light=new Color("6cfafa");
        g.Pole(new Vector3(0,-.58f,0),new(0,.01f,0),.005f,.266f,deep,5);
        g.Pole(new(0,.01f,0),new(0,.53f,0),.266f,.015f,light,5);
        g.Pole(new(0,-.031f,0),new(0,.056f,0),.281f,.267f,new("e2bc73"),5);
        for(int i=0;i<5;i++)
        {
            var a=new Vector3(Cos(i*Tau/5)*.24f,.05f,Sin(i*Tau/5)*.24f);
            g.Pole(a,Vector3.Up*.53f,.019f,.009f,new("fff7db"),5);
        }
        shard=g.Build(root,false);
        shard.Visible=false;
        g=new();
        g.Pole(Vector3.Down*.7f,Vector3.Zero,.02f,.22f,new("144865"),4);
        g.Pole(Vector3.Zero,Vector3.Up*.8f,.22f,.002f,new("bcffff"),4);
        splinter=g.Build(root,false);splinter.Visible=false;
    }

    MeshInstance3D Take(List<MeshInstance3D> pool,MeshInstance3D model,int index)
    {
        if(pool.Count==index)
        {
            var obj=new MeshInstance3D{Mesh=model.Mesh,MaterialOverride=model.MaterialOverride,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            root.AddChild(obj);pool.Add(obj);
        }
        var result=pool[index];result.Visible=true;return result;
    }
    void Gem(V at,float y,float scale,float angle,float roll=0)
    {
        var obj=Take(crystals,shard,used++);
        obj.Position=Clearing.Ground(at,y);
        obj.Rotation=new(.12f*Sin(angle),angle,roll);
        obj.Scale=Vector3.One*scale;
    }
    void Chip(Vector3 p,float yaw,float lean,float scale)
    {
        var obj=Take(pieces,splinter,small++);
        obj.Position=p;obj.Rotation=new(lean,yaw,0);
        obj.Scale=Vector3.One*Max(.012f,scale);
    }
    public void Show(Playfield game)
    {
        ink.Start();seals.Begin(game.Config.Reduced);
        used=small=panels=0;
        Flight(game);
        Steel(game);
        Meridian(game);
        Cantata(game);
        Understory(game);
        (el??=new ElementBrush(root)).Begin(glassRight,glassUp);
        NightWeave(game);
        ElementWeave(game);
        el.End();
        ink.End();
        skyglass.VisibleInstanceCount=panels;
        FloorMarks(game);Cinders(game);Splinters(game);
        Ornaments(game);Battlements(game);PitchTents(game);WorkshopShow(game);HikingShow(game);
        for(int i=used;i<crystals.Count;i++)crystals[i].Visible=false;
        for(int i=small;i<pieces.Count;i++)pieces[i].Visible=false;
    }
}
