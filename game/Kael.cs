using Godot;
using System;
using static System.MathF;
using V = System.Numerics.Vector2;

namespace Catallaxy;

internal interface ICombatant
{
    Vector3 Grip {get;}
    Vector3 Edge {get;}
    Vector3 Hand {get;}
    void Pose(Fighter f,float time,bool empowered,bool linked,bool reset);
}

internal sealed class Kael : ICombatant
{
    readonly Node3D body;
    readonly Node3D shadow=new();
    readonly Skeleton3D rig;
    readonly MeshInstance3D shard,chain;
    readonly AnimationPlayer player;
    readonly ShaderMaterial finish=new();
    readonly Transform3D[] source;
    readonly int sword,hand;
    string clip="";
    float yaw,runPhase,fall;
    int blend,total;
    V previous;
    Transform3D Blade=>rig.GlobalTransform*rig.GetBoneGlobalPose(sword);
    public Vector3 Grip=>Blade.Origin;
    public Vector3 Edge=>Grip+Blade.Basis.Y*(shard.Visible?2.75f:1.99f);
    public Vector3 Hand=>rig.ToGlobal(rig.GetBoneGlobalPose(hand).Origin);

    public Kael(Node3D world)
    {
        // Runtime GLB loading keeps a new checkout independent of the editor's import cache.
        var doc=new GltfDocument();
        var state=new GltfState();
        var result=doc.AppendFromFile("res://kael.glb",state);
        if(result!=Error.Ok)throw new InvalidOperationException($"kael.glb: {result}");
        body=(Node3D)doc.GenerateScene(state,60,false,false);
        world.AddChild(body);
        world.AddChild(shadow);
        Pixels.Shadow(shadow,Pixels.Shade(),Vector3.Zero,1.12f);
        rig=(Skeleton3D)body.FindChildren("*","Skeleton3D",true,false)[0];
        player=(AnimationPlayer)body.FindChildren("*","AnimationPlayer",true,false)[0];
        player.CallbackModeProcess=AnimationMixer.AnimationCallbackModeProcess.Manual;
        sword=rig.FindBone("Fang");
        hand=rig.FindBone("HandL");
        source=new Transform3D[rig.GetBoneCount()];
        foreach(string name in new[]{"Idle","Run","Cut","Reverse","Lift","Parry","Counter","Dash","Hook","Awaken"})
            if(!player.HasAnimation(name))throw new InvalidOperationException($"Missing Kael clip {name}");
        if(hand<0 || sword<0)throw new InvalidOperationException("Missing Kael hand or blade");
        MeshInstance3D Part(string name)=>(MeshInstance3D)body.FindChild(name,true,false);
        shard=Part("Restored");
        chain=Part("Shackle");
        var knight=Part("Knight");
        var mat=(StandardMaterial3D)knight.GetActiveMaterial(0);
        finish.Shader=new Shader{Code=System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://kael.gdshader"))};
        finish.SetShaderParameter("atlas",mat.AlbedoTexture);
        knight.MaterialOverride=chain.MaterialOverride=shard.MaterialOverride=finish;
        GD.Print($"KAEL_READY {rig.GetBoneCount()} bones, {player.GetAnimationList().Length} clips");
    }

    public void Pose(Fighter f,float time,bool empowered,bool linked,bool reset)
    {
        var heading=Atan2(f.Face.X,f.Face.Y);
        if(reset){previous=f.Position;runPhase=fall=0;yaw=heading;clip="";}
        float distance=V.Distance(previous,f.Position);
        previous=f.Position;
        yaw=Mathf.LerpAngle(yaw,heading,f.Action==Act.Idle?.31f:.65f);
        if(f.Action==Act.Down)fall=Min(1,fall+.04f);
        body.Position=Clearing.Ground(f.Position,.27f*fall+f.Height);
        body.Rotation=new Vector3(-.013f*f.Flash,yaw,fall*1.52f);
        shadow.Position=Clearing.Ground(f.Position);
        shard.Visible=empowered;
        chain.Visible=!linked;
        finish.SetShaderParameter("charge",empowered?1f:0f);
        finish.SetShaderParameter("impact",f.Flash*.07f);
        string next=f.Action switch {
            Act.Idle=>distance>.001f?"Run":"Idle",Act.Basic=>"Cut",Act.Pull=>"Dash",Act.Down=>"Idle",
            _=>f.Action.ToString()
        };
        if(next!=clip)
        {
            for(int i=0;i<source.Length;i++)source[i]=rig.GetBonePose(i);
            total=next is "Run" or "Idle"?6:3;
            blend=reset?0:total;
            clip=next;
            player.Play(clip);
        }
        if(clip=="Run")runPhase=(runPhase+distance/2.32f)%1;
        double frame=clip switch {
            "Run"=>runPhase*24,
            "Idle"=>(time*60)%150,
            "Cut" when f.Action==Act.Basic=>f.Frame<=9?f.Frame*10/9f:f.Frame+1,
            "Dash" when f.Action==Act.Pull=>14*f.Phase,
            _=>f.Frame
        };
        player.Seek(frame/60,true);
        if(blend>0)
        {
            float weight=Mathf.SmoothStep(0,1,1-(--blend)/(float)total);
            for(int i=0;i<source.Length;i++)
                rig.SetBonePose(i,source[i].InterpolateWith(rig.GetBonePose(i),weight));
        }
    }
}
