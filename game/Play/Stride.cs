using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// One cycle per skeleton, read through Godot from the same clips that
// play in a normal run. The bank retains only the transforms, never a rig.
internal sealed class Stride
{
    internal readonly int[] Bones;
    internal readonly int Spine;
    readonly Transform3D[,] frames=new Transform3D[25,8];
    readonly Transform3D[,]? vault;
    readonly int[] cloth=[];
    internal Stride(Skeleton3D rig,AnimationPlayer player)
    {
        Bones=Array.ConvertAll(new[]{"Root","Hips","ThighR","ShinR","FootR","ThighL","ShinL","FootL"},rig.FindBone);
        Spine=rig.FindBone("Spine");
        if(Array.Exists(Bones,i=>i<0) || Spine<0 || rig.GetBoneParent(Bones[0])!=-1 ||
           rig.GetBoneParent(Spine)!=Bones[1])throw new InvalidOperationException("Beinkette fehlt");
        player.Play("Run");
        for(int k=0;k<=24;k++)
        {
            player.Seek(k/60d,true);
            for(int j=0;j<Bones.Length;j++)frames[k,j]=rig.GetBonePose(Bones[j]);
        }
        if(rig.FindBone("String")>=0)
        {
            cloth=Array.ConvertAll(new[]{"SilkL0","SilkL1","SilkL2","SilkL3","SilkL4",
                "SilkR0","SilkR1","SilkR2","SilkR3","SilkR4"},rig.FindBone);
            vault=new Transform3D[17,Bones.Length+cloth.Length];
            player.Play("E");
            for(int k=0;k<=16;k++)
            {
                player.Seek(k/60d,true);
                for(int j=0;j<Bones.Length;j++)vault[k,j]=rig.GetBonePose(Bones[j]);
                for(int j=0;j<cloth.Length;j++)vault[k,j+Bones.Length]=rig.GetBonePose(cloth[j]);
            }
        }
        player.Stop();
    }
    public void Leap(Skeleton3D rig,int tick,Transform3D pivot)
    {
        if(vault==null)return;
        int k=Math.Clamp(tick,0,16);
        var aim=rig.GetBoneGlobalPose(Spine).Basis;
        for(int j=0;j<Bones.Length;j++)
            rig.SetBonePose(Bones[j],j==0?pivot*vault[k,j]:vault[k,j]);
        var spine=rig.GetBonePose(Spine);
        spine.Basis=rig.GetBoneGlobalPose(Bones[1]).Basis.Inverse()*aim;
        rig.SetBonePose(Spine,spine);
        for(int j=0;j<cloth.Length;j++)
            rig.SetBonePose(cloth[j],vault[k,j+Bones.Length]);
    }

    public void Drive(Skeleton3D rig,float phase,Transform3D pivot,float weight)
    {
        int f=Math.Clamp((int)(24*phase),0,23);
        float t=24*phase-f;
        // Transfer weight to the planted leg. Keep the world rotation of
        // the spine (and thus the shoulders, wrists and weapon) from the cast.
        var aim=rig.GetBoneGlobalPose(Spine).Basis;
        for(int j=0;j<Bones.Length;j++)
        {
            int i=Bones[j];
            var pose=frames[f,j].InterpolateWith(frames[f+1,j],t);
            if(j==0)pose=pivot*pose;
            if(weight<1)pose=rig.GetBonePose(i).InterpolateWith(pose,weight);
            rig.SetBonePose(i,pose);
        }
        var spine=rig.GetBonePose(Spine);
        spine.Basis=rig.GetBoneGlobalPose(Bones[1]).Basis.Inverse()*aim;
        rig.SetBonePose(Spine,spine);
    }
}

internal sealed partial class Body
{
    readonly Stride stride;
    readonly Transform3D rigToModel;
    bool reverseStride,walkingCast;
    float feetYaw,load;
    int previousStride=-100;
    void Footing(V delta,float distance,bool blend,bool run,int t,bool reset)
    {
        if(reset)
        {
            feetYaw=direction;reverseStride=false;load=0;previousStride=-100;
        }
        if(!blend && !run || distance<.001f || distance>.49f)
        {
            load=0;walkingCast=false;return;
        }
        float travel=Atan2(delta.X,delta.Y);
        float along=Cos(travel-direction);
        if(!blend || along>.16f)reverseStride=false;
        else if(along<-.16f || (!walkingCast && along<0))reverseStride=true;
        float heading=travel+(reverseStride?PI:0);
        if(!walkingCast)feetYaw=heading;
        else feetYaw+=Math.Clamp(Mathf.AngleDifference(feetYaw,heading),-.48f,.48f);
        if(blend)
        {
            gait=(gait+(reverseStride?-1:1)*distance/2.32f+1)%1;
            load=previousStride==t-1?Min(1,load+.34f):.33f;
            float diff=Mathf.AngleDifference(direction,feetYaw);
            var turn=new Transform3D(new Basis(Vector3.Up,diff),Vector3.Zero);
            stride.Drive(rig,gait,rigToModel.AffineInverse()*turn*rigToModel,load);
        }
        else
        {
            // The six-frame transition between two arm actions should not
            // interrupt an already planted foot.
            if(walkingCast && load>.99f && Abs(Mathf.AngleDifference(direction,travel))<.17f)
                stride.Drive(rig,gait,Transform3D.Identity,1);
            load=1;
        }
        previousStride=t;walkingCast=blend;
    }
}
