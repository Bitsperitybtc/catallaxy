using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class Joinery
{
    // One crease for the belly. Neighbouring paper faces catch morning
    // light at different angles, even when the wind has been switched off.
    // The head points along +X. An eye appears on either side of the fold.
    internal void RiverKite(Vector3 q,float s,float yaw=0)
    {
        Vector3 At(float x,float y,float z)=>q+P(x,y,z).Rotated(Vector3.Up,yaw)*s;
        Color vermilion=Paint("e43c29",.273f),bell=Paint("ffd072",.413f),milky=Paint("fff3d4",.246f);
        var lip=At(.535f,-.027f,0);var nose=At(.286f,.207f,0);
        var top=At(.091f,.271f,0);var end=At(-.411f,.018f,0);
        var thread=At(-.331f,-.088f,0);var belly=At(.067f,-.199f,0);
        var chin=At(.294f,-.124f,0);
        foreach(int side in new[]{-1,1})
        {
            var outwards=P(0,0,side).Rotated(Vector3.Up,yaw);
            var ridge=At(.056f,.008f,side*.174f);
            var mouth=At(.284f,.018f,side*.121f);
            g.Tri(mouth,lip,nose,vermilion,outwards);
            g.Tri(mouth,lip,chin,brickred,outwards);
            g.Tri(mouth,nose,ridge,milky,outwards);
            g.Tri(mouth,ridge,chin,cream,outwards);
            g.Tri(nose,top,ridge,vermilion,outwards);
            g.Tri(top,end,ridge,bell,outwards);
            g.Tri(ridge,end,thread,vermilion,outwards);
            g.Tri(ridge,thread,belly,milky,outwards);
            g.Tri(ridge,belly,chin,straw,outwards);
            var point=At(-.173f,-.171f,.327f*side);
            g.Tri(ridge,point,belly,vermilion,Vector3.Up);
            g.Tri(ridge,point,belly,brickred,Vector3.Down);
            g.Tri(top,At(-.274f,.375f,0),At(-.21f,.1f,0),wine,outwards);
            var fin=At(-.787f,side*.306f,.043f*side);
            var center=At(-.622f,.003f,.075f*side);
            foreach(int face in new[]{-1,1})
            {
                g.Tri(end,center,fin,face>0?vermilion:brickred,outwards*face);
                g.Tri(end,thread,center,silk,outwards*face);
            }
            Line(end,fin,.016f*s,milky,4);
            var eye=At(.31f,.056f,.119f*side);
            Nail(eye,.061f*s,straw);
            Nail(eye+outwards*.023f*s,.049f*s,black);
            Nail(eye+outwards*.051f*s+Vector3.Up*.021f*s,.019f*s,silk);
        }
    }

    void FlourMarks()
    {
        // A damp trail in the flour leads back up the inner window frame.
        var fine=Paint("eecc96",.237f);
        var dark=Paint("634338",.381f);
        for(int i=0;i<60;i++)
        {
            var at=P(.738f+R(-.182f,.469f),.03f,R(.208f,1.179f));
            float r=R(.011f,.069f);
            g.Ball(at,P(r,.004f,r*.673f),i%4==0?cream:fine,6,3);
        }
        for(int j=0;j<21;j++)
        {
            float t=j/20f;
            float x=.741f-.187f*t-.124f*Sin(7.5f*t);
            var p=P(x,.037f,1.136f-2.552f*t);
            float r=R(.022f,.071f);
            g.Ball(p,P(r,.007f,1.252f*r),dark,8,3);
            g.Ball(p+Vector3.Up*.004f,P(.806f*r,.008f,r),turquoise,8,4);
            g.Ball(p+P(.249f*r,.012f,0),P(.172f*r,.004f,.451f*r),skyBlue,5,3);
        }
    }

    internal void MistGrain()
    {
        Nail(Vector3.Zero,.061f,Paint("67e5fa",.408f));
        Nail(P(-.018f,.024f,.043f),.026f,Paint("efffff",.422f));
    }
}

internal sealed partial class Landscape
{
    sealed class Fishsign(Node3D fish,Node3D[] drops)
    {
        public void Lift(int tick,bool reduced)
        {
            float seconds=tick/60f;
            float stage=(tick%327)/327f;
            float climb=Mathf.SmoothStep(.29f,.738f,stage);
            float blink=Mathf.SmoothStep(.002f,.134f,stage)*(1-Mathf.SmoothStep(.77f,.956f,stage));
            float x=reduced?.204f:.385f-.552f*climb+.038f*Cos(3.13f*seconds);
            float y=reduced?1.271f:.761f+.962f*climb+.059f*Sin(seconds*4.01f);
            fish.Position=P(x,y,-1.196f);
            fish.Scale=Vector3.One*.376f*(reduced?1:Max(.011f,blink));
            fish.Rotation=P(0,reduced?0:.331f*Sin(seconds*8.01f),reduced?.162f:2.081f+.611f*Sin(seconds*2.013f));
            for(int i=0;i<drops.Length;i++)
            {
                float f=(tick+23*i)%177/177f;
                drops[i].Position=P(.571f+.102f*Sin(i+f*7.493f),.075f+1.884f*f,-1.219f+.106f*Sin(i*4.11f+3*f));
                drops[i].Scale=Vector3.One*(.461f+.286f*Cos(i*65f))*Max(.044f,Sin(PI*f));
                drops[i].Visible=!reduced;
            }
        }
    }
    Fishsign MillFish(Node3D host)
    {
        var j=new Joinery(House.Mill);
        j.RiverKite(Vector3.Zero,1);
        var fish=j.Place(host);
        Dress(fish,default,false,.91f);
        var q=new Joinery(House.Mill);
        q.MistGrain();
        var drops=new Node3D[8];
        var original=q.Place(host);Dress(original,default,false,.919f);
        drops[0]=original;
        for(int i=1;i<drops.Length;i++)
        {
            var clone=new MeshInstance3D{Mesh=original.Mesh,MaterialOverride=original.MaterialOverride};
            host.AddChild(clone);drops[i]=clone;
        }
        return new Fishsign(fish,drops);
    }
}
