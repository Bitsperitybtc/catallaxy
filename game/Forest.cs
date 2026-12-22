#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using static System.MathF;
using static Catallaxy.Geometry;

namespace Catallaxy;

enum Growth { Crown,Tall,Bush,Fir,Orchard }

// Everything that grows, for the open world, the keep and the practice yard:
// trees built from leaf cards, and lawns of single tufts.
sealed class Forest
{
    const int Bushes=6,Firs=9,Orchards=12,Kinds=14;
    static ArrayMesh[]? shapes;
    static ArrayMesh? tuft,flower;
    static ImageTexture? twig,spray;
    readonly ShaderMaterial leaf=new(),needle=new(),grass=new(),bloom=new();
    readonly List<MultiMeshInstance3D> lawns=[];
    int quality=2;

    internal Forest(bool calm=false)
    {
        Shader Load(string name)=>ResourceLoader.Load<Shader>("res://Play/"+name+".gdshader");
        leaf.Shader=needle.Shader=Load("foliage");grass.Shader=Load("grass");bloom.Shader=Load("bloom");
        leaf.SetShaderParameter("twig",twig??=Twig());needle.SetShaderParameter("twig",spray??=Spray());
        Hour("wind",calm?.15f:1);
        shapes??=[..Enumerable.Range(0,Kinds).Select(Grow)];
        tuft??=Tuft();flower??=Flower();
    }
    internal void Hour(string name,float value)
    {
        foreach(var ink in new[]{leaf,needle,grass,bloom})ink.SetShaderParameter(name,value);
    }
    internal void Walkers(Vector3[] feet)=>grass.SetShaderParameter("walkers",feet);

    // Mostly greens. A golden tree now and then gives the eye a place to rest.
    internal static (Vector3 Low,Vector3 High) Greens(int variant)=>(variant*7%11) switch {
        0=>(new(.52f,.33f,.16f),new(.95f,.76f,.33f)),
        1 or 2=>(new(.1f,.32f,.31f),new(.44f,.68f,.45f)),
        3 or 4=>(new(.24f,.38f,.19f),new(.72f,.77f,.33f)),
        _=>(new(.15f,.35f,.24f),new(.56f,.72f,.31f))
    };
    internal MeshInstance3D Plant(Node3D owner,Growth kind,Vector3 foot,float size,int variant,
        (Vector3 Low,Vector3 High)? dye=null,float frost=0)
    {
        int shape=kind switch {
            Growth.Crown=>variant%4,Growth.Tall=>4+variant%2,Growth.Bush=>Bushes+variant%3,
            Growth.Fir=>Firs+variant%3,_=>Orchards+(variant%4==0?1:0)};
        var tree=new MeshInstance3D{Mesh=shapes![shape],MaterialOverride=kind==Growth.Fir?needle:leaf,Position=foot,
            Rotation=new(0,variant*2.399f,0),Scale=Vector3.One*size,ExtraCullMargin=.5f};
        owner.AddChild(tree);
        var (low,high)=dye??Greens(variant);
        tree.SetInstanceShaderParameter("low",low);tree.SetInstanceShaderParameter("high",high);
        tree.SetInstanceShaderParameter("rime",frost);tree.SetInstanceShaderParameter("veil",0f);
        return tree;
    }
    // Boughs over somebody thin out in a fine grid instead of hiding them.
    internal static void Veil(MeshInstance3D tree,bool hides)
    {
        float veil=(float)tree.GetInstanceShaderParameter("veil"),wish=hides?.8f:0;
        if(veil!=wish)tree.SetInstanceShaderParameter("veil",Mathf.MoveToward(veil,wish,.09f));
    }

    internal static void Blade(List<float> list,Random r,float x,float z,float size,float tall,Color note)
    {
        float a=r.NextSingle()*Tau,c=Cos(a)*size,s=Sin(a)*size;
        list.AddRange([c,0,s,x, 0,tall,0,0, -s,0,c,z, note.R,note.G,note.B,note.A]);
    }
    internal static void Tussock(List<float> list,Random r,float x,float z,float tall)=>
        Blade(list,r,x,z,.85f+.4f*r.NextSingle(),tall,new(r.NextSingle(),r.Next(9)==0?1:0,0,0));
    static readonly Color[] petals=[new(1,.98f,.93f),new(.99f,.83f,.4f),new(.72f,.66f,.95f),new(.97f,.62f,.6f)];
    internal static void Bloom(List<float> list,Random r,float x,float z,int kind)
    {
        float s=.8f+.5f*r.NextSingle();
        Blade(list,r,x,z,s,s*(.9f+.4f*r.NextSingle()),petals[(kind%4+4)%4]);
    }
    internal void Lawn(Node3D root,List<float> blades,List<float> blooms)
    {
        MultiMeshInstance3D? Lay(List<float> data,ArrayMesh mesh,ShaderMaterial ink)
        {
            if(data.Count==0)return null;
            var many=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,Mesh=mesh,InstanceCount=data.Count/16};
            many.Buffer=[..data];
            var lawn=new MultiMeshInstance3D{Multimesh=many,MaterialOverride=ink,ExtraCullMargin=1,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            root.AddChild(lawn);return lawn;
        }
        if(Lay(blades,tuft!,grass) is {} green)
        {
            Thin(green);
            lawns.RemoveAll(x=>!GodotObject.IsInstanceValid(x));lawns.Add(green);
        }
        Lay(blooms,flower!,bloom);
    }
    internal void Detail(int level)
    {
        quality=level;
        lawns.RemoveAll(x=>!GodotObject.IsInstanceValid(x));
        foreach(var lawn in lawns)Thin(lawn);
    }
    // Tufts come in random order, so a thinner lawn just draws fewer.
    void Thin(MultiMeshInstance3D lawn)=>
        lawn.Multimesh.VisibleInstanceCount=lawn.Multimesh.InstanceCount*(quality switch{0=>3,1=>7,_=>10})/10;

    // Plain arrays: position, normal, uv and colour. Colour is openness to the
    // sky, chance, substance (leaf 0, fruit .5, bark 1) and reach in the wind.
    sealed class Sprout
    {
        readonly List<Vector3> at=[],up=[];readonly List<Vector2> uv=[];readonly List<Color> ink=[];
        internal void Add(Vector3 p,Vector3 n,Vector2 t,Color c){at.Add(p);up.Add(n);uv.Add(t);ink.Add(c);}
        internal ArrayMesh Mesh()
        {
            using var arrays=new Godot.Collections.Array();arrays.Resize((int)Godot.Mesh.ArrayType.Max);
            arrays[(int)Godot.Mesh.ArrayType.Vertex]=at.ToArray();arrays[(int)Godot.Mesh.ArrayType.Normal]=up.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.TexUV]=uv.ToArray();arrays[(int)Godot.Mesh.ArrayType.Color]=ink.ToArray();
            var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles,arrays);return mesh;
        }
        internal void Limb(Vector3 a,Vector3 b,float r,float end,float open)
        {
            var axis=(b-a).Normalized();var x=axis.Cross(Abs(axis.Y)>.9f?Vector3.Right:Vector3.Up).Normalized();var z=axis.Cross(x);
            const int sides=9;
            for(int i=0;i<sides;i++)
            {
                Vector3 N(int k)=>x*Cos(k*Tau/sides)+z*Sin(k*Tau/sides);
                void V(int k,bool top)=>Add(top?b+N(k)*end:a+N(k)*r,N(k),new(k/(float)sides,(top?b:a).Y),new(open,0,1,Math.Clamp((top?b:a).Y*.06f,0,1)));
                V(i,false);V(i+1,false);V(i+1,true);V(i,false);V(i+1,true);V(i,true);
            }
        }
        // The lower edge of a card takes the first colour, the upper the second.
        internal void Card(Vector3 mid,Vector3 x,Vector3 y,Vector3 n,Color low,Color high)
        {
            void V(float a,float b)=>Add(mid+x*a+y*b,n,new(a*.5f+.5f,.5f-b*.5f),b<0?low:high);
            V(-1,-1);V(1,-1);V(1,1);V(-1,-1);V(1,1);V(-1,1);
        }
        internal void Fruit(Vector3 p,float r)
        {
            var c=new Color(.6f,0,.5f,Math.Clamp(p.Y*.16f,0,1));
            Vector3[] d=[Vector3.Right,Vector3.Back,Vector3.Left,Vector3.Forward];
            for(int i=0;i<4;i++)foreach(var pole in new[]{Vector3.Up,Vector3.Down})
                foreach(var n in new[]{d[i],d[(i+1)%4],pole})Add(p+n*r,n,default,c);
        }
    }
    static ArrayMesh Tuft()
    {
        var w=new Sprout();var r=new Random(5);
        for(int i=0;i<7;i++)
        {
            float a=i*2.4f,h=.3f+.2f*r.NextSingle(),lean=.05f+.11f*r.NextSingle(),d=.03f+.1f*r.NextSingle();
            var dir=P(Cos(a),0,Sin(a));var side=P(-Sin(a),0,Cos(a))*.03f;var foot=dir*d;
            var mid=foot+dir*lean*.35f+Vector3.Up*h*.55f;var tip=foot+dir*lean+Vector3.Up*h;
            void V(Vector3 p,float up)=>w.Add(p,Vector3.Up,new(0,up),Colors.White);
            V(foot-side,0);V(foot+side,0);V(mid+side*.8f,.55f);V(foot-side,0);V(mid+side*.8f,.55f);V(mid-side*.8f,.55f);
            V(mid-side*.8f,.55f);V(mid+side*.8f,.55f);V(tip,1);
        }
        return w.Mesh();
    }
    static ArrayMesh Flower()
    {
        var w=new Sprout();var head=P(.02f,.4f,0);
        void V(Vector3 p,float up,Color c)=>w.Add(p,Vector3.Up,new(0,up),c);
        var stem=new Color(0,0,0);
        V(P(-.012f,0,0),0,stem);V(P(.012f,0,0),0,stem);V(head,1,stem);
        for(int i=0;i<5;i++)
        {
            float a=i*Tau/5;var d=P(Cos(a),.22f,Sin(a));var s=P(-Sin(a),0,Cos(a))*.036f;
            var inner=new Color(1,.86f,0);var outer=new Color(1,1,0);
            V(head,1,inner);V(head+d*.055f-s,1,outer);V(head+d*.055f+s,1,outer);
            V(head+d*.055f-s,1,outer);V(head+d*.095f,1,outer);V(head+d*.055f+s,1,outer);
        }
        for(int i=0;i<4;i++)
        {
            float a=i*Tau/4,b=a+Tau/4;var gold=new Color(0,0,1);var c=head+Vector3.Up*.014f;
            V(c,1,gold);V(c+P(Cos(a),0,Sin(a))*.021f,1,gold);V(c+P(Cos(b),0,Sin(b))*.021f,1,gold);
        }
        return w.Mesh();
    }
    static ImageTexture Stencil(int n,byte[] px)
    {
        using var image=Image.CreateFromData(n,n,false,Image.Format.Rgba8,px);image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
    static void Leaf(byte[] px,int n,float cx,float cy,float turn,float len,float wide,byte tone)
    {
        for(int y=(int)Max(0,cy-len);y<Min(n,cy+len);y++)
        for(int x=(int)Max(0,cx-len);x<Min(n,cx+len);x++)
        {
            float u=((x-cx)*Cos(turn)+(y-cy)*Sin(turn))/len,v=(-(x-cx)*Sin(turn)+(y-cy)*Cos(turn))/wide;
            if(Abs(u)>1 || Abs(v)>(1-u*u)*(1-.25f*u))continue;
            int o=(y*n+x)*4;px[o]=(byte)Math.Clamp(tone+(v>0?-26:14),0,255);px[o+3]=255;
        }
    }
    // A brush stroke of overlapping leaves. Alpha is the shape, red the light
    // on each single leaf.
    static ImageTexture Twig()
    {
        const int n=256;var px=new byte[n*n*4];var r=new Random(77);
        for(int i=0;i<n*n;i++)px[i*4]=140;
        for(int k=0;k<58;k++)
        {
            float a=r.NextSingle()*Tau,d=Sqrt(r.NextSingle())*88,cx=128+Cos(a)*d,cy=128+Sin(a)*d;
            float turn=a+(r.NextSingle()-.5f)*1.5f,len=24+13*r.NextSingle();
            Leaf(px,n,cx,cy,turn,len,len*.44f,(byte)r.Next(70,256));
        }
        return Stencil(n,px);
    }
    // A bough of needles. It hangs from the lower edge and points up.
    static ImageTexture Spray()
    {
        const int n=256;var px=new byte[n*n*4];var r=new Random(41);
        for(int i=0;i<n*n;i++)px[i*4]=140;
        for(int k=0;k<76;k++)
        {
            float t=k/76f;int side=k%2==0?1:-1;
            float len=(1-.62f*t)*(58+12*r.NextSingle())*Min(1,.62f+t*2.4f),lean=-PI/2+side*(1.12f-.62f*t+.16f*r.NextSingle());
            float x=128+Cos(lean)*len*.72f,y=250-t*196+Sin(lean)*len*.72f;
            Leaf(px,n,x,y,lean,len*.84f,10+3*r.NextSingle(),(byte)r.Next(84,250));
        }
        return Stencil(n,px);
    }

    static ArrayMesh Grow(int shape)=>shape is >=Firs and <Orchards?GrowFir(shape):GrowCrown(shape);
    static ArrayMesh GrowFir(int shape)
    {
        var w=new Sprout();var r=new Random(812+shape*31);
        float R(float a,float b)=>a+(b-a)*r.NextSingle();
        int tiers=9+shape%3;float step=.7f,spread=2.25f-.2f*(shape%3),top=1.15f+tiers*step;
        w.Limb(P(0,-.1f,0),P(0,top-.4f,0),.3f,.04f,.35f);
        for(int i=0;i<4;i++){float a=i*Tau/4+shape;w.Limb(P(0,.26f,0),P(Cos(a)*.6f,-.06f,Sin(a)*.6f),.15f,.05f,.5f);}
        for(int k=0;k<tiers;k++)
        {
            float f=k/(float)tiers,y=1.15f+k*step,reach=spread*Pow(1-f,.82f)+.24f;
            int boughs=6+(int)(reach*3.4f);
            // Every tier has a drooping skirt and a flatter layer on top.
            for(int layer=0;layer<2;layer++)
            for(int i=0;i<boughs;i++)
            {
                float a=(i+layer*.5f)*Tau/boughs+k*1.3f+R(-.13f,.13f),long_=reach*R(.86f,1.1f)*(layer==0?1:.8f);
                var d=P(Cos(a),0,Sin(a));var along=(d-Vector3.Up*(layer==0?R(.42f,.6f):R(.12f,.28f))).Normalized();
                var side=P(-Sin(a),0,Cos(a)).Rotated(along,R(-.3f,.3f));
                var mid=P(0,y+layer*.3f+R(-.08f,.08f),0)+along*long_*.52f;
                var normal=(d*.62f+Vector3.Up*.55f).Normalized();
                float chance=r.NextSingle(),open=.12f+.34f*f+layer*.13f,wind=Math.Clamp(y*.11f,0,1);
                w.Card(mid,side*(.26f+long_*.33f),along*long_*.53f,normal,new(open*.45f,chance,0,wind),new(Min(1,open+.4f),chance,0,wind));
            }
        }
        for(int i=0;i<3;i++)
        {
            float a=i*Tau/6;
            w.Card(P(0,top+.12f,0),P(Cos(a),0,Sin(a))*.36f,Vector3.Up*.62f,(P(-Sin(a),0,Cos(a))+Vector3.Up).Normalized(),new(.45f,.5f,0,.9f),new(1,.5f,0,1));
        }
        return w.Mesh();
    }
    // Shapes 0..3 broad crowns, 4 and 5 tall ones, bushes, and low orchard trees.
    static ArrayMesh GrowCrown(int shape)
    {
        var w=new Sprout();var r=new Random(300+shape*17);
        float R(float a,float b)=>a+(b-a)*r.NextSingle();
        bool bush=shape is >=Bushes and <Firs,tall=shape is 4 or 5,orchard=shape>=Orchards;
        var puffs=new List<(Vector3 At,float R)>();
        if(bush)
        {
            for(int i=0;i<4;i++){float a=i*1.9f+shape;puffs.Add((P(Cos(a)*.42f,R(.3f,.52f),Sin(a)*.42f),R(.42f,.62f)));}
        }
        else
        {
            float height=tall?R(3.4f,3.9f):orchard?1.7f:R(2.5f,3.1f);
            var fork=P(R(-.25f,.25f),height,R(-.25f,.25f));
            w.Limb(P(0,-.1f,0),fork*.5f,.4f,.27f,.6f);w.Limb(fork*.5f,fork,.27f,.21f,.4f);
            for(int i=0;i<5;i++){float a=i*Tau/5+shape;w.Limb(P(0,.32f,0),P(Cos(a)*.78f,-.06f,Sin(a)*.78f),.2f,.06f,.55f);}
            int arms=tall?7:6;
            for(int i=0;i<arms;i++)
            {
                float a=i*Tau/arms+R(-.3f,.3f)+shape,reach=tall?R(.7f,1.15f):R(1.5f,2.1f);
                float up=tall?-.5f+i*.62f:orchard?R(.5f,1.1f):R(.3f,1.3f);
                var end=fork+P(Cos(a)*reach,up,Sin(a)*reach);
                w.Limb(fork+Vector3.Up*Min(0,up*.6f),end,.14f,.05f,.25f);
                puffs.Add((end,tall?R(.95f,1.25f):orchard?R(.85f,1.1f):R(1.15f,1.5f)));
            }
            puffs.Add((fork+P(0,tall?3.9f:orchard?1.5f:1.9f,0),tall?1.05f:orchard?1.3f:1.6f));
            if(tall)puffs.Add((fork+P(0,2.2f,0),1.35f));
        }
        var middle=Vector3.Zero;foreach(var p in puffs)middle+=p.At/puffs.Count;
        float floor=puffs.Min(p=>p.At.Y-p.R),top=puffs.Max(p=>p.At.Y+p.R);
        foreach(var (at,size) in puffs)
        {
            int cards=(int)((bush?62:80)*size*size)+(bush?16:12);
            for(int i=0;i<cards;i++)
            {
                // Even spread over the ball, the turn between two points is golden.
                float y=1-2*(i+.5f)/cards,ring=Sqrt(1-y*y),a=i*2.39996f+R(-.2f,.2f);
                var n=P(Cos(a)*ring,y,Sin(a)*ring);
                var p=at+n*size*R(.8f,1.02f);
                bool buried=false;
                foreach(var (other,far) in puffs)if(other!=at && p.DistanceTo(other)<far*.72f)buried=true;
                if(buried)continue;
                var x=n.Cross(Abs(n.Y)>.9f?Vector3.Right:Vector3.Up).Normalized();var z=n.Cross(x);
                float turn=R(0,Tau),s=(bush?.3f:.52f)*R(.8f,1.2f);
                var u=(x*Cos(turn)+z*Sin(turn)+n*R(-.45f,.45f)).Normalized()*s;var v=(z*Cos(turn)-x*Sin(turn)+n*R(-.45f,.45f)).Normalized()*s;
                var soft=(n*.6f+(p-middle).Normalized()*.4f+Vector3.Up*.15f).Normalized();
                float open=Math.Clamp((p.Y-floor)/(top-floor)*.62f+(n.Y*.5f+.5f)*.38f,0,1);
                var ink=new Color(open,r.NextSingle(),0,Math.Clamp(p.Y*.16f,0,1));
                w.Card(p,u,v,soft,ink,ink);
                if(shape==Orchards+1 && i%13==5)w.Fruit(p+n*.24f,.13f);
            }
        }
        return w.Mesh();
    }
}
