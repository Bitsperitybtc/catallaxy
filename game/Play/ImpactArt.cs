using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class SpellArt
{
    const int Limit=176;
    MultiMesh? flecks;

    // A single draw for spinning metal, chips of glass and lifting leaves.
    // Close specks may disappear behind a body or a barricade. The action
    // confirmation is drawn separately so it always remains readable.
    void PrepareFlecks()
    {
        var g=new Geometry();
        g.Pole(new(0,0,-.52f),new(0,0,.19f),.002f,.13f,new("b9a595"),4);
        g.Pole(new(0,0,.19f),new(0,0,.49f),.13f,.001f,new("ffffff"),4);
        var blade=g.Build(root,false);
        blade.Visible=false;
        flecks=new MultiMesh
        {
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,
            Mesh=blade.Mesh,InstanceCount=Limit,VisibleInstanceCount=0
        };
        root.AddChild(new MultiMeshInstance3D
        {
            Multimesh=flecks,MaterialOverride=blade.MaterialOverride,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    void Splinters(Playfield game)
    {
        int count=0;
        var list=game.Feedback;
        var me=game.Hero;
        // Reserve the first part of the batch for the player's own strikes.
        for(int pass=0;pass<2 && !game.Config.Reduced;pass++)
        for(int k=list.Count-1;k>=0 && count<Limit;k--)
        {
            var f=list[k];
            bool local=f.Actor==me.Id || f.Target==me.Id;
            if(local!=(pass==0))continue;
            int age=game.Time-f.Tick;
            if(age<0 || age>30 || V.DistanceSquared(me.At,f.At)>21*21)continue;
            if(f.Spark is not (Spark.Contact or Spark.Guard or Spark.Absorbed or Spark.Heal or Spark.Obstructed))continue;
            bool glass=f.Spark is Spark.Guard or Spark.Absorbed;
            bool life=f.Spark==Spark.Heal;
            if(!local && game.InMatch && (life || age>11 || f.Amount<62))continue;
            var author=game.Sim.At(f.Actor);
            bool heavy=f.Spark==Spark.Guard || f.Amount>=88 || f.Slot==Slot.R;
            bool magus=author?.Kind==Kind.Iven;
            int pieces=local?life?8:heavy?15:7:heavy?6:3;
            float strength=heavy?1.09f:.74f;
            V d=Battle.Normal(f.Direction,V.UnitX);
            Vector3 origin=Clearing.Ground(f.At,life?.38f:1.28f);
            Color tone=glass?new("83caff"):life?new("4dffc3"):author?.Side!=me.Side?new("ff6a3b"):
                magus?new("5eeaff"):author.Kind==Kind.Liora?new("53f7bf"):new("ff982d");
            for(int i=0;i<pieces && count<Limit;i++)
            {
                float seed=f.Tick*1.173f+f.Target*3.86f+i*137.508f*(PI/180);
                float pace=.56f+.44f*Abs(Sin(134.37f*seed));
                float t=age/(float)(life?30:heavy?24:16)/pace;
                if(t>=1)continue;
                Color pigment=i%4==0?new("fff8df"):i%3==0?tone.Lightened(.47f):tone;
                float angle=Atan2(d.Y,d.X)+Sin(seed)*(i%4==0?3.14f:1.54f)+(glass?PI:0);
                float length=.24f+pace*strength*(1-Pow(1-t,2.1f))*(life?.67f:1.88f);
                float y=life?t*1.81f:pace*(t*(2.93f+2.1f*Cos(seed*3))-5.25f*t*t);
                if(life)angle+=t*2.7f;
                Vector3 p=origin+new Vector3(Cos(angle)*length,y,Sin(angle)*length);
                if(p.Y<.02f)continue;
                float spin=life?t*6:glass || magus?t*9:0;
                Vector3 z=new Vector3(Cos(angle+spin),.49f+.94f*Cos(seed*3)-t*2.27f,Sin(angle+spin)).Normalized();
                Vector3 x=Vector3.Up.Cross(z).Normalized();var basis=new Basis(x,z.Cross(x),z);
                float scale=strength*(.1f+.49f*pace)*Sqrt(1-t);
                var shape=life?new Vector3(1,.41f,.59f):glass || magus?new Vector3(.66f,.66f,.55f):new Vector3(.37f,.37f,1);
                var transform=new Transform3D(basis.ScaledLocal(shape*scale),p);
                flecks!.SetInstanceTransform(count,transform);
                flecks.SetInstanceColor(count++,pigment);
            }
        }
        flecks!.VisibleInstanceCount=count;
    }
}
