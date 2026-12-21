using System;
using Godot;
using Catallaxy.World;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class Body
{
    int cord=-1,airRelease=-1000;
    MeshInstance3D? shaft;
    internal Vector3 Nock=>cord<0?Grip:rig.ToGlobal(rig.GetBoneGlobalPose(cord).Origin);
    internal Vector3 PointOfArrow=>shaft?.Visible==true?shaft.ToGlobal(new(0,0,1.235f)):Grip;
    void Fletch()
    {
        cord=rig.FindBone("String");
        if(cord<0)throw new InvalidOperationException("Liora · Sehne fehlt");
        var g=new Geometry();
        Color bronze=new("9a4f26"),gold=new("ffb64f"),silver=new("fffae2");
        Color jade=new("13866b"),leaf=new("59ffc8");
        var z=Vector3.Back;
        g.Pole(-z*.047f,z*.98f,.017f,.016f,bronze);
        g.Pole(z*.048f,z*.204f,.021f,.02f,gold);
        g.Pole(z*.896f,z*.999f,.024f,.022f,gold);
        g.Pole(z*.956f,z*1.235f,.036f,0,silver);
        for(int i=0;i<3;i++)
        {
            var x=Vector3.Right.Rotated(z,i*Tau/3);
            var side=x.Cross(z);
            var fang=z*.915f+x*.093f;
            var ridge=z*1.024f+x*.04f;
            var end=z*1.235f;
            foreach(int sign in new[]{-1,1})
            {
                var keel=z*1.013f+side*(.018f*sign);
                g.Tri(z*.94f,fang,keel,sign>0?gold:bronze,side*sign);
                g.Tri(keel,fang,ridge,sign>0?jade:leaf,side*sign);
                g.Tri(keel,ridge,end,silver,side*sign);
                for(int j=0;j<4;j++)
                {
                    var r=z*(.046f+j*.059f);
                    var tip=r+x*(.099f-.014f*j)-z*.07f;
                    g.Quad(r,tip,tip+z*.043f,r+z*.076f,j==0?gold:j<3?jade:leaf,side*sign);
                }
            }
        }
        shaft=g.Build(model,false);shaft.Name="Gänsekiel";shaft.Visible=false;
    }

    void ArrowPose(Unit u,int t)
    {
        var a=u.Action;
        int age=t-a.Start;
        bool ready=u.DrawFrom>0 || !a.Landed && a.Impact>t && (a.Slot switch
        {
            Slot.Basic=>age>=2,Slot.Q=>true,Slot.R=>age>=22,
            Slot.D or Slot.F=>u.Build.Technique(a.Slot) is 1 or 3 or 5 && age>=1,
            _=>false
        });
        shaft!.Visible=ready && u.Alive && u.Stunned<=t;
        if(!shaft.Visible)return;
        var back=Nock;
        var top=Grip+new Vector3(0,.034f,0);
        var aim=top-back;
        if(aim.LengthSquared()<.0064f)aim=model.GlobalBasis.Z;
        aim=aim.Normalized();
        var side=Vector3.Up.Cross(aim);
        if(side.LengthSquared()<.06f)side=Vector3.Right.Cross(aim);
        side=side.Normalized();
        shaft.GlobalTransform=new Transform3D(new Basis(side,aim.Cross(side),aim),back);
    }
}
