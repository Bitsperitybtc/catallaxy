#nullable enable
using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    internal Bellhouse? Conversation {get;set;}
    internal Resident Host(Node3D owner,Bellhouse house)=>new(owner,house,bank.Skin,bank.Contact);
}

internal sealed class Resident
{
    readonly Node3D model;
    readonly AnimationPlayer player;
    readonly Bellhouse home;
    bool noticed;
    int wave=-200;
    float facing;
    string clip="";
    public Resident(Node3D owner,Bellhouse h,Shader shader,Texture2D contact)
    {
        home=h;
        using var doc=new GltfDocument();
        using var data=new GltfState();
        string file="res://residents/"+h.Room.Host+".glb";
        var error=doc.AppendFromFile(file,data);
        if(error!=Error.Ok)throw new System.IO.IOException($"{file} {error}");
        model=(Node3D)doc.GenerateScene(data,60,false,false);
        owner.AddChild(model);
        float stature=h.Id switch{HomeId.Guild=>.814f,HomeId.Gauges=>.912f,HomeId.Inn=>.856f,
            HomeId.Herbalist=>.839f,HomeId.Lodge=>.811f,HomeId.Boats=>.904f,_=>.865f};
        model.Scale=Vector3.One*(stature/h.Scale);
        model.Position=P(h.Room.At.X,.053f,h.Room.At.Y);
        Pixels.Shadow(owner,contact,model.Position+Vector3.Up*.01f,.652f);
        var mesh=(MeshInstance3D)model.FindChild("Traveller",true,false);
        var surface=new ShaderMaterial{Shader=shader};
        surface.SetShaderParameter("atlas",((StandardMaterial3D)mesh.GetActiveMaterial(0)).AlbedoTexture);
        mesh.MaterialOverride=surface;
        player=(AnimationPlayer)model.FindChildren("*","AnimationPlayer",true,false)[0];
        player.CallbackModeProcess=AnimationMixer.AnimationCallbackModeProcess.Manual;
        foreach(string name in new[]{"Idle","Speak","Wave"})
            if(!player.HasAnimation(name))throw new InvalidOperationException(h.Name+" "+name);
    }
    public void Visit(V guest,int t,bool greet,bool talking)
    {
        if(greet && !noticed && t-wave>132)wave=t;
        noticed=greet;
        int n=(int)home.Id;
        var q=home.Model(guest)-home.Room.At;
        float angle=Math.Clamp(Atan2(q.X,q.Y),-1.026f,1.026f);
        float weight=talking?.862f:.683f;
        float yaw=angle*weight-.074f;
        facing=clip==""?yaw:facing+Math.Clamp(yaw-facing,-.04f,.04f);
        model.Rotation=P(0,facing,0);
        bool greeting=t-wave is >=0 and <84;
        string motion=talking?"Speak":greeting?"Wave":"Idle";
        if(motion!=clip){clip=motion;player.Play(clip);}
        int frame=talking?(t+17*n)%144:greeting?t-wave:(t+37*n)%216;
        player.Seek(frame/60d,true);
    }
}
