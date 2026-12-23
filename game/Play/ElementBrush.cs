using System;
using System.Collections.Generic;
using Godot;
using static System.MathF;

namespace Catallaxy.Play;

internal enum Puff { Glow, Flame, Smoke, Spark, Star, Drop, Splash, Ring, Rune, Crack, Luna }
internal enum Mass { Ember, Column, Whirl, Ground, Shell, Surge }
internal enum Rubble { Pillar, Boulder, Crystal }

// Paint for the four elements. Like Strokes it is refilled every frame from the
// state of the battle, so pausing, rewinding and a replay show the same picture.
internal sealed class ElementBrush
{
    const int Quads=3072,Rocks=420;
    readonly Node3D root=new();
    readonly MultiMesh under,over;
    readonly MultiMesh[] rocks=new MultiMesh[3];
    readonly int[] placed=new int[3];
    int low,high;
    readonly List<MeshInstance3D>[] bodies=new List<MeshInstance3D>[6];
    readonly int[] taken=new int[6];
    readonly Mesh[] forms=new Mesh[6];
    readonly ShaderMaterial[] paints=new ShaderMaterial[6];
    readonly MeshInstance3D[] heads=new MeshInstance3D[4];
    int dragons;
    readonly MeshInstance3D dusk;
    readonly ShaderMaterial shade;
    float dark;
    // Fire, water and lightning light up the ground and everyone near them.
    const int Lamps=8;
    readonly OmniLight3D[] lamps=new OmniLight3D[Lamps];
    int lit;
    Vector3 right=Vector3.Right,up=Vector3.Up,eye=Vector3.Back;

    static Shader Load(string name)=>new(){Code=System.IO.File.ReadAllText(ProjectSettings.GlobalizePath($"res://Play/{name}.gdshader"))};
    internal ElementBrush(Node3D world)
    {
        world.AddChild(root);
        shade=new ShaderMaterial{Shader=Load("dusk"),RenderPriority=-120};
        dusk=new MeshInstance3D{Mesh=new QuadMesh{Size=Vector2.One},MaterialOverride=shade,Visible=false,ExtraCullMargin=16000,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        root.AddChild(dusk);
        var grain=Grain();
        var puff=Load("puff");
        MultiMesh Batch(int priority)
        {
            var batch=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,UseCustomData=true,
                Mesh=new QuadMesh{Size=Vector2.One},InstanceCount=Quads,VisibleInstanceCount=0};
            var paint=new ShaderMaterial{Shader=puff,RenderPriority=priority};
            paint.SetShaderParameter("grain",grain);
            root.AddChild(new MultiMeshInstance3D{Multimesh=batch,MaterialOverride=paint,ExtraCullMargin=40,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            return batch;
        }
        under=Batch(2);over=Batch(8);
        var stone=new ShaderMaterial{Shader=Load("rubble")};
        stone.SetShaderParameter("grain",grain);
        for(int i=0;i<3;i++)
        {
            rocks[i]=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,UseCustomData=true,
                Mesh=Carve((Rubble)i),InstanceCount=Rocks,VisibleInstanceCount=0};
            root.AddChild(new MultiMeshInstance3D{Multimesh=rocks[i],MaterialOverride=stone,ExtraCullMargin=40});
        }
        for(int i=0;i<Lamps;i++)
        {
            lamps[i]=new OmniLight3D{Visible=false,ShadowEnabled=false,LightSpecular=0,OmniAttenuation=1.3f};
            root.AddChild(lamps[i]);
        }
        var body=Load("element");
        for(int i=0;i<6;i++)
        {
            bodies[i]=[];
            paints[i]=new ShaderMaterial{Shader=body,RenderPriority=i==(int)Mass.Ground?1:5};
            paints[i].SetShaderParameter("mode",i);paints[i].SetShaderParameter("grain",grain);
            forms[i]=(Mass)i switch
            {
                Mass.Ember or Mass.Shell=>new SphereMesh{Radius=1,Height=2,RadialSegments=72,Rings=40},
                Mass.Ground=>new PlaneMesh{Size=Vector2.One*2},
                _=>Pipe()
            };
        }
        var fire=new ShaderMaterial{Shader=body,RenderPriority=6};
        fire.SetShaderParameter("mode",0);fire.SetShaderParameter("grain",grain);
        var skull=Dragon();
        for(int i=0;i<heads.Length;i++)
        {
            heads[i]=new MeshInstance3D{Mesh=skull,MaterialOverride=fire,Visible=false,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            root.AddChild(heads[i]);
        }
    }
    internal void Begin(Vector3 cameraRight,Vector3 cameraUp)
    {
        right=cameraRight;up=cameraUp;eye=right.Cross(up).Normalized();
        low=high=dragons=lit=0;dark=0;Array.Clear(placed);Array.Clear(taken);
    }
    internal void End()
    {
        dusk.Visible=dark>.01f;
        if(dusk.Visible)shade.SetShaderParameter("amount",dark);
        under.VisibleInstanceCount=low;over.VisibleInstanceCount=high;
        for(int i=0;i<3;i++)rocks[i].VisibleInstanceCount=placed[i];
        for(int i=0;i<6;i++)for(int k=taken[i];k<bodies[i].Count;k++)bodies[i][k].Visible=false;
        for(int i=dragons;i<heads.Length;i++)heads[i].Visible=false;
        for(int i=lit;i<Lamps;i++)lamps[i].Visible=false;
    }
    internal void Lamp(Vector3 at,Color c,float range,float energy)
    {
        if(lit>=Lamps || energy<.03f)return;
        var lamp=lamps[lit++];
        lamp.Visible=true;lamp.Position=at;lamp.LightColor=c;lamp.OmniRange=range;lamp.LightEnergy=energy;
    }
    internal void Dusk(float amount)=>dark=Max(dark,Min(.8f,amount));
    void Put(Puff kind,Vector3 at,Vector3 x,Vector3 y,Color c,float alpha,float seed,float age,float heat,bool back)
    {
        ref int n=ref (back?ref low:ref high);
        if(n>=Quads || alpha<=.004f || age>=1)return;
        var z=x.Cross(y);
        if(z.LengthSquared()<1e-10f)return;
        var batch=back?under:over;
        batch.SetInstanceTransform(n,new(new Basis(x,y,z.Normalized()),at));
        batch.SetInstanceColor(n,new(c,Min(1,alpha)));
        batch.SetInstanceCustomData(n++,new((float)kind,seed-Floor(seed),Max(0,age),heat));
    }
    // Faces the camera
    internal void Mote(Puff kind,Vector3 at,float width,float height,Color c,float alpha=1,float seed=0,float age=0,float heat=0,float roll=0,bool back=false)
    {
        var (s,o)=SinCos(roll);
        Put(kind,at,(right*o+up*s)*width,(up*o-right*s)*height,c,alpha,seed,age,heat,back);
    }
    // Lies on the ground
    internal void Flat(Puff kind,Vector3 at,float radius,Color c,float alpha=1,float seed=0,float age=0,float heat=0,bool back=true)=>
        Put(kind,at,Vector3.Right*radius*2,Vector3.Forward*radius*2,c,alpha,seed,age,heat,back);
    // A streak between two points in space
    internal void Beam(Puff kind,Vector3 a,Vector3 b,float width,Color c,float alpha=1,float seed=0,float heat=0)
    {
        var y=b-a;var x=y.Cross(eye);
        if(x.LengthSquared()<1e-8f)return;
        Put(kind,(a+b)*.5f,x.Normalized()*width,y,c,alpha,seed,0,heat,false);
    }
    internal void Rock(Rubble form,Vector3 at,Vector3 scale,Vector3 turn,Color c,float heat=0,float sign=0,float seed=0,float glass=0)
    {
        int i=(int)form;
        if(placed[i]>=Rocks || scale.X<.01f || scale.Y<.01f)return;
        var batch=rocks[i];
        batch.SetInstanceTransform(placed[i],new(Basis.FromEuler(turn)*Basis.FromScale(scale),at));
        batch.SetInstanceColor(placed[i],c);
        batch.SetInstanceCustomData(placed[i]++,new(heat,sign,seed-Floor(seed),glass));
    }
    internal void Body(Mass form,Vector3 at,Vector3 scale,Color c,float life,float seed=0,float third=0,float fourth=0,float yaw=0)
    {
        int i=(int)form;
        if(scale.X<.01f || scale.Y<.0001f || c.A<.004f)return;
        if(taken[i]==bodies[i].Count)
        {
            var node=new MeshInstance3D{Mesh=forms[i],MaterialOverride=paints[i],ExtraCullMargin=6,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            root.AddChild(node);bodies[i].Add(node);
        }
        var body=bodies[i][taken[i]++];
        body.Visible=true;
        body.Transform=new(new Basis(Vector3.Up,yaw)*Basis.FromScale(scale),at);
        body.SetInstanceShaderParameter("tint",c);
        body.SetInstanceShaderParameter("state",new Vector4(life,seed-Floor(seed),third,fourth));
    }
    internal void Head(Vector3 at,Vector3 forward,float scale,Color c,float gone=0)
    {
        if(dragons>=heads.Length)return;
        var node=heads[dragons++];
        node.Visible=true;
        node.Transform=new(Basis.LookingAt(forward,Vector3.Up)*Basis.FromScale(Vector3.One*scale),at);
        node.SetInstanceShaderParameter("tint",c);
        node.SetInstanceShaderParameter("state",new Vector4(1,.3f,gone,.05f));
    }

    // Seamless noise: soft cloud in red, cell borders in green, fine cloud in blue.
    static ImageTexture Grain()
    {
        const int N=256;
        var data=new byte[N*N*3];
        static uint Mix(int x,int y,int s){uint h=(uint)(x*374761393+y*668265263+s*1274126177);h=(h^(h>>13))*1274126177;return h^(h>>16);}
        static float Dot(int x,int y,int s)=>(Mix(x,y,s)&0xffff)/65535f;
        static float Cloud(float x,float y,int cells,int s)
        {
            x*=cells;y*=cells;int i=(int)x,j=(int)y;float f=x-i,g=y-j;
            f=f*f*(3-2*f);g=g*g*(3-2*g);
            float a=Dot(i%cells,j%cells,s),b=Dot((i+1)%cells,j%cells,s),c=Dot(i%cells,(j+1)%cells,s),d=Dot((i+1)%cells,(j+1)%cells,s);
            return a+(b-a)*f+(c-a)*g+(a-b-c+d)*f*g;
        }
        static float Border(float x,float y,int cells,int s)
        {
            x*=cells;y*=cells;int i=(int)x,j=(int)y;float first=9,second=9;
            for(int v=-1;v<=1;v++)for(int u=-1;u<=1;u++)
            {
                int cx=(i+u+cells)%cells,cy=(j+v+cells)%cells;
                float dx=i+u+Dot(cx,cy,s)-x,dy=j+v+Dot(cx,cy,s+9)-y,d=Sqrt(dx*dx+dy*dy);
                if(d<first){second=first;first=d;}else if(d<second)second=d;
            }
            return Min(1,second-first);
        }
        System.Threading.Tasks.Parallel.For(0,N,y=>
        {
            for(int x=0;x<N;x++)
            {
                float u=x/(float)N,v=y/(float)N;
                float a=Cloud(u,v,5,1)*.5f+Cloud(u,v,11,2)*.28f+Cloud(u,v,23,3)*.15f+Cloud(u,v,47,4)*.07f;
                float b=Cloud(u,v,13,5)*.55f+Cloud(u,v,29,6)*.3f+Cloud(u,v,59,7)*.15f;
                int at=(y*N+x)*3;
                data[at]=(byte)(255*Math.Clamp((a-.5f)*1.5f+.5f,0,1));data[at+1]=(byte)(255*Border(u,v,9,8));
                data[at+2]=(byte)(255*Math.Clamp((b-.5f)*1.5f+.5f,0,1));
            }
        });
        var image=Image.CreateFromData(N,N,false,Image.Format.Rgb8,data);image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
    // Open pipe of unit radius and height, dense enough to bend.
    static ArrayMesh Pipe()
    {
        const int Around=36,Along=18;
        var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
        for(int j=0;j<=Along;j++)for(int i=0;i<=Around;i++)
        {
            float a=Tau*i/Around;
            tool.SetUV(new(i/(float)Around,1-j/(float)Along));tool.SetNormal(new(Cos(a),0,Sin(a)));
            tool.AddVertex(new(Cos(a),j/(float)Along,Sin(a)));
        }
        for(int j=0;j<Along;j++)for(int i=0;i<Around;i++)
        {
            int a=j*(Around+1)+i,b=a+1,c=a+Around+1,d=c+1;
            foreach(int k in new[]{a,c,b,b,c,d})tool.AddIndex(k);
        }
        return tool.Commit();
    }
    static Mesh Carve(Rubble form)
    {
        var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 heart)
        {
            var n=(b-a).Cross(c-a);
            if(n.LengthSquared()<1e-10f)return;
            if(n.Dot((a+b+c)/3-heart)>0){(b,c)=(c,b);}else n=-n;
            n=((a+b+c)/3-heart).Dot(n)<0?-n.Normalized():n.Normalized();
            foreach(var p in new[]{a,b,c}){tool.SetNormal(n);tool.AddVertex(p);}
        }
        var dice=new Random(41+(int)form);
        float R(float a,float b)=>a+(b-a)*(float)dice.NextDouble();
        if(form==Rubble.Boulder)
        {
            var ball=new Vector3[6,9];
            for(int j=0;j<6;j++)for(int i=0;i<8;i++)
            {
                float v=PI*j/5,a=Tau*(i+.5f*(j%2))/8,r=R(.78f,1.08f);
                ball[j,i]=j is 0 or 5?new(0,j==0?.92f:-.85f,0):new Vector3(Sin(v)*Cos(a),Cos(v),Sin(v)*Sin(a))*r;
                if(i==0)ball[j,8]=ball[j,0];
            }
            for(int j=0;j<5;j++)for(int i=0;i<8;i++)
            {
                Tri(ball[j,i],ball[j,i+1],ball[j+1,i],Vector3.Zero);Tri(ball[j,i+1],ball[j+1,i+1],ball[j+1,i],Vector3.Zero);
            }
            return tool.Commit();
        }
        bool crystal=form==Rubble.Crystal;
        int sides=crystal?6:7,rows=crystal?3:5;
        float[] height=crystal?[-.3f,.62f,1]:[-.4f,.25f,.55f,.86f,1];
        float[] wide=crystal?[.8f,1,.02f]:[1.12f,1,.9f,.74f,.34f];
        var grid=new Vector3[rows,sides+1];
        for(int j=0;j<rows;j++)
        {
            for(int i=0;i<sides;i++)
            {
                float a=Tau*(i+(crystal?0:R(-.18f,.18f)))/sides,r=wide[j]*(crystal?1:R(.82f,1.1f));
                grid[j,i]=new(Cos(a)*r,height[j]+(crystal || j==0?0:.09f*Cos(a+1)+R(-.03f,.03f)),Sin(a)*r);
            }
            grid[j,sides]=grid[j,0];
        }
        var crown=new Vector3(crystal?0:.08f,crystal?1:1.03f,0);
        for(int j=0;j<rows-1;j++)for(int i=0;i<sides;i++)
        {
            var heart=new Vector3(0,(height[j]+height[j+1])*.5f,0);
            Tri(grid[j,i],grid[j,i+1],grid[j+1,i],heart);Tri(grid[j,i+1],grid[j+1,i+1],grid[j+1,i],heart);
        }
        for(int i=0;i<sides;i++)Tri(grid[rows-1,i],grid[rows-1,i+1],crown,Vector3.Zero);
        return tool.Commit();
    }
    // Head of the fire dragon, looking along -Z.
    static Mesh Dragon()
    {
        var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
        void Horn(params (Vector3 At,float W,float H)[] rings)
        {
            const int n=10;
            for(int j=0;j<rings.Length;j++)
            {
                var d=(rings[Math.Min(j+1,rings.Length-1)].At-rings[Math.Max(j-1,0)].At).Normalized();
                var x=d.Cross(Abs(d.Y)>.9f?Vector3.Right:Vector3.Up).Normalized();var y=x.Cross(d);
                Vector3 P(int k,int i)
                {
                    var (at,w,h)=rings[k];float a=Tau*i/n;
                    return at+x*Cos(a)*w+y*Sin(a)*h;
                }
                if(j==rings.Length-1)continue;
                for(int i=0;i<n;i++)
                    foreach(var (k,q) in new[]{(j,i),(j,i+1),(j+1,i),(j,i+1),(j+1,i+1),(j+1,i)})
                    {
                        tool.SetNormal((P(k,q)-rings[k].At).Normalized());tool.AddVertex(P(k,q));
                    }
            }
        }
        Vector3 At(float x,float y,float z)=>new(x,y,z);
        Horn((At(0,.02f,.75f),.3f,.3f),(At(0,.1f,.3f),.42f,.38f),(At(0,.16f,-.1f),.4f,.34f),(At(0,.1f,-.5f),.25f,.17f),(At(0,.1f,-.95f),.19f,.12f),(At(0,.05f,-1.16f),.03f,.03f));
        Horn((At(0,-.16f,.2f),.28f,.12f),(At(0,-.3f,-.3f),.2f,.08f),(At(0,-.36f,-.78f),.12f,.06f),(At(0,-.33f,-.95f),.02f,.02f));
        for(int s=-1;s<=1;s+=2)
        {
            Horn((At(s*.2f,.4f,.1f),.1f,.1f),(At(s*.34f,.62f,.42f),.075f,.075f),(At(s*.42f,.7f,.85f),.045f,.045f),(At(s*.38f,.9f,1.25f),.004f,.004f));
            Horn((At(s*.36f,.1f,.2f),.08f,.1f),(At(s*.62f,.18f,.55f),.05f,.07f),(At(s*.72f,.16f,.95f),.004f,.004f));
            Horn((At(s*.22f,.3f,-.32f),.07f,.05f),(At(s*.3f,.36f,-.05f),.08f,.05f),(At(s*.34f,.46f,.25f),.004f,.004f));
            Horn((At(s*.13f,.0f,-.95f),.03f,.03f),(At(s*.13f,-.17f,-.98f),.004f,.004f));
        }
        for(int i=0;i<4;i++)Horn((At(0,.44f-.03f*i,.02f+.24f*i),.05f,.09f),(At(0,.72f-.05f*i,.3f+.26f*i),.004f,.004f));
        return tool.Commit();
    }
}
