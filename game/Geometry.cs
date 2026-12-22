using Godot;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using static System.MathF;

namespace Catallaxy;

// One vertex-coloured mesh per moving part, plus a single batch for the landscape.
public sealed class Geometry
{
    readonly List<Vector3> vertices = [];
    readonly List<Vector3> normals = [];
    readonly List<Color> colors = [];
    public bool Filled=>vertices.Count>0;
    internal void Clear()
    {
        vertices.Clear(); normals.Clear(); colors.Clear();
    }
    public static Color Tint(Color c, float f) => new(c.R*f,c.G*f,c.B*f,c.A);
    public static Vector3 P(float x,float y,float z) => new(x,y,z);

    public void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint, Vector3 outward)=>Tri(a,b,c,outward,tint,tint,tint);
    public void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color first,Color second,Color third)
    {
        var n = (b-a).Cross(c-a);
        if(n.LengthSquared() < 1e-14f) return;
        // Godot front faces wind clockwise.
        if(n.Dot(outward) > 0) { (b,c)=(c,b); (second,third)=(third,second); n=-n; }
        n = -n.Normalized();
        vertices.Add(a); vertices.Add(b); vertices.Add(c);
        normals.Add(n);normals.Add(n);normals.Add(n);
        colors.Add(first);colors.Add(second);colors.Add(third);
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,Color tint,Vector3 normal)
    {
        Tri(a,b,c,tint,normal);
        Tri(c,d,a,tint,normal);
    }

    public void Box(Vector3 center,Vector3 size, Color tint, float yaw=0,float roll=0,float pitch=0)
    {
        var b = Basis.FromEuler(new(pitch,yaw,roll));
        var x = b.X*size.X*.5f;
        var y = b.Y*size.Y*.5f;
        var z = b.Z*size.Z*.5f;
        void Face(Vector3 offset,Vector3 u,Vector3 v)
        {
            var a=center+offset;
            Quad(a+u+v,a-u+v,a-u-v,a+u-v,tint,offset);
        }
        Face(y,x,z); Face(-y,x,z); Face(x,y,z); Face(-x,y,z); Face(z,x,y); Face(-z,x,y);
    }

    public void Pole(Vector3 a, Vector3 b, float r, float end, Color color, int sides=7)
    {
        var axis=(b-a).Normalized();
        var x=axis.Cross(Abs(axis.Y)>.95f?Vector3.Right:Vector3.Up).Normalized();
        var z=axis.Cross(x);
        Vector3 Rim(int i) => x*Cos(i*Tau/sides)+z*Sin(i*Tau/sides);
        for(int i=0;i<sides;i++)
        {
            var u=Rim(i); var v=Rim(i+1);
            Quad(a+u*r,a+v*r,b+v*end,b+u*end,color,u+v);
            Tri(a,a+u*r,a+v*r,color,-axis);
            Tri(b,b+u*end,b+v*end,color,axis);
        }
    }

    public void Ball(Vector3 p,Vector3 r,Color color,int steps=9,int rings=6)
    {
        Vector3 Vertex(int i, int j)
        {
            float a = (i+.35f*(j%2))*Tau/steps;
            float b = ((float)j/rings-.5f)*PI;
            return p+P(Cos(b)*Cos(a),Sin(b),Cos(b)*Sin(a))*r;
        }
        for(int j=0;j<rings;j++)
        for(int i=0;i<steps;i++)
        {
            var a=Vertex(i,j); var b=Vertex(i+1,j); var c=Vertex(i+1,j+1); var d=Vertex(i,j+1);
            Quad(a,b,c,d,Tint(color,.89f+.14f*(j+.5f)/rings),a+b+c+d-4*p);
        }
    }

    public void Ring(float inner,float outer,Color color,float from=0,float to=Tau,int steps=48)
    {
        Vector3 At(float t) => P(Sin(t),0,Cos(t));
        for(int i=0;i<steps;i++)
        {
            var a=At(Mathf.Lerp(from,to,(float)i/steps));
            var b=At(Mathf.Lerp(from,to,(float)(i+1)/steps));
            Quad(a*inner,a*outer,b*outer,b*inner,color,Vector3.Up);
        }
    }

    public MeshInstance3D Build(Node3D root,bool lit=true,Material? material=null)
    {
        // The native packed arrays make a copy. No managed array of
        // identical length is needed, especially for large grass batches.
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=CollectionsMarshal.AsSpan(vertices);
        arrays[(int)Mesh.ArrayType.Normal]=CollectionsMarshal.AsSpan(normals);
        arrays[(int)Mesh.ArrayType.Color]=CollectionsMarshal.AsSpan(colors);
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        material??=new StandardMaterial3D {
            VertexColorUseAsAlbedo=true, VertexColorIsSrgb=true, Roughness=1f,
            ShadingMode = lit ? BaseMaterial3D.ShadingModeEnum.PerPixel : BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        var inst=new MeshInstance3D {Mesh=mesh, MaterialOverride=material};
        if(!lit) inst.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        root.AddChild(inst);
        return inst;
    }
}
