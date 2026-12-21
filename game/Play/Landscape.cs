using Godot;
using System;
using System.Collections.Generic;
using Catallaxy.World;
using static System.MathF;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// Render in cells, with absolute coordinates for the ground brush and game logic.
// The central plaza, water mill and landmark meshes don't depend on the stream.
internal sealed partial class Landscape
{
    readonly Playfield world;
    readonly Forest forest;
    readonly ShaderMaterial ground=new();
    readonly Dictionary<(int,int),Cell> cells=[];
    sealed class Facade(ShaderMaterial surface,V at,float scale=1,V reach=default)
    {
        public readonly ShaderMaterial Surface=surface;
        readonly Vector4[] sightLines=new Vector4[8];
        int used;
        public void Follow(Playfield world,V player)
        {
            int count=0;bool moved=false;
            void Protect(V pos,float width)
            {
                float gap=at.Y-pos.Y;
                if(Abs(at.X-pos.X)>reach.X+7.51f || gap< -3.4f-reach.Y || gap>17+reach.Y)return;
                width*=scale;
                int index=count++;
                if(index>=sightLines.Length)return;
                float inv=1/(width*width);
                Vector4 oval=new(pos.X,pos.Y,inv,scale<.7f?.512f:scale<.8f?.336f:.351f*inv);
                if(oval==sightLines[index])return;
                moved=true;
                sightLines[index]=oval;
            }
            Protect(player,1.87f);
            if(Abs(at.X-player.X)<36+reach.X && Abs(at.Y-player.Y)<41+reach.Y)
                foreach(var u in world.Sim.Actors)
                    if(u!=world.Hero && u.Alive && !u.Hidden &&
                        Abs(u.At.X-at.X)<reach.X+8 && Abs(u.At.Y-at.Y)<reach.Y+18 && world.Sim.Sight(world.Hero,u))
                        Protect(u.At,1.21f+u.Radius);
            if(moved)Surface.SetShaderParameter("people",sightLines);
            if(count==used)return;
            Surface.SetShaderParameter("occupied",count);
            used=count;
        }
    }
    readonly List<Facade> faces=[];
    readonly List<ShaderMaterial> paint=[];
    ShaderMaterial clockFace=null!;
    Texture2D grainTexture=null!;
    ShaderMaterial Dress(MeshInstance3D mesh,V center,bool trace=false,float bounce=0)
    {
        var surface=Joinery.Finish(grainTexture);
        if(bounce!=0)surface.SetShaderParameter("reflected",bounce);
        if(candlelight>0)surface.SetShaderParameter("lanterns",candlelight);
        mesh.MaterialOverride=surface;
        mesh.Position=Clearing.Ground(center);
        paint.Add(surface);
        if(trace)faces.Add(new(surface,center));
        return surface;
    }
    readonly DirectionalLight3D sun;
    readonly Godot.Environment sky;
    readonly List<MeshInstance3D> vanes=[];
    MeshInstance3D wheel=null!;
    readonly List<Dial> stones=[];
    private sealed class Cell
    {
        public readonly Node3D Site=new();
        public readonly List<(Sprite3D,V,float)> Crowns=[];
    }
    const int Width=24;
    int hereX=-1000,hereY=-1000;
    ulong landscapeFrame=ulong.MaxValue;
    bool firstVisit;
    readonly Queue<(int X,int Y)> pending=new();
    readonly Geometry meadow=new(),shingle=new();
    internal Landscape(Playfield field,bool staged=false)
    {
        world=field;
        sky=new Godot.Environment{
            BackgroundMode=Godot.Environment.BGMode.Color, BackgroundColor=new("385e58"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,
            AmbientLightColor=new("cbd8ff"),AmbientLightEnergy=.54f
        };
        sun=new DirectionalLight3D{
            RotationDegrees=new(-43,-122,0),LightEnergy=.54f, LightColor=new("fff0d3"),
            ShadowEnabled=true,DirectionalShadowMaxDistance=75,ShadowOpacity=.79f,ShadowBias=.049f,ShadowNormalBias=.36f
        };
        world.AddChild(new WorldEnvironment{Environment=sky});
        world.AddChild(sun);
        forest=new(world,true);
        world.meter?.Load("wald");
        byte[] grain=new byte[65536];
        new Random(32219).NextBytes(grain);
        ground.Shader=ResourceLoader.Load<Shader>("res://Play/ground.gdshader");
        var stipple=ImageTexture.CreateFromImage(Image.CreateFromData(256,256,false,Image.Format.L8,grain));
        ground.SetShaderParameter("grain",stipple);
        ground.SetShaderParameter("wash_grain",stipple);
        ground.SetShaderParameter("wind_strength",field.Config.Reduced?0f:1f);
        mistBrush.Shader=ResourceLoader.Load<Shader>("res://Play/steam.gdshader");
        mistBrush.SetShaderParameter("grain",stipple);
        steam.MaterialOverride=mistBrush;
        world.AddChild(steam);
        world.AddChild(millLamp);
        world.AddChild(new MeshInstance3D{Mesh=new PlaneMesh{Size=new(1512,842)}, Position=P(536,-.007f,222),
            MaterialOverride=ground,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        ground.SetShaderParameter("occlusion",ContactMap());
        world.meter?.Load("schatten");
        ValeInk.Bind(ground);
        world.meter?.Load("druck");
        grainTexture=stipple;
        if(!staged)foreach(string _ in Assemble()){}
    }
    internal IEnumerable<string> Assemble()
    {
        foreach(var part in Village())yield return part;
        world.meter?.Load("stadt");
        yield return "Die vier Tore";
        Causeways();
        yield return "Die vier Tore";
        Ringwall();world.meter?.Load("mauer");
        yield return "Gärten und Ufer";
        InBloom();
        ReedDyes();
        PaintBracken();
        world.meter?.Load("auen");
        District();world.meter?.Load("bezirk");
        yield return "Die Landstraßen";
        Outlands();
        yield return "Die Landstraßen";
        Carillons();Ravines();world.meter?.Load("ferne");
    }

    internal void Visit(V player,int time)
    {
        ulong drawing=Engine.GetProcessFrames();
        firstVisit=!world.OnlineMode || landscapeFrame!=drawing;
        landscapeFrame=drawing;
        if(BelowLake(player,time))return;
        FeatherLight(player,time);
        int x=(int)Floor(player.X/Width),y=(int)Floor(player.Y/Width);
        if(hereX!=x || hereY!=y)
        {
            bool jump=Abs(x-hereX)>1 || Abs(y-hereY)>1;
            hereX=x;hereY=y;
            Stream(x,y,player,jump);
        }
        else if(firstVisit && pending.TryDequeue(out var tile))LoadCell(tile);
        world.meter?.Section("boden");
        foreach(var cell in cells.Values)
        foreach(var (tree,at,size) in cell.Crowns)
        {
            float dz=at.Y-player.Y;
            if(Abs(dz)>20 || Abs(at.X-player.X)>30)continue;
            bool overlaps=dz>-.34f && dz<size*12.7f && Abs(at.X-player.X)<size*2.7f+.47f;
            if(!overlaps && dz>-8 && dz<18)
                foreach(var u in world.Sim.Actors)
                {
                    if(!u.Alive || u.Hidden || Abs(u.At.X-at.X)>size*2.88f+u.Radius || u.At.Y>at.Y+1.6f || u.At.Y<at.Y-12.7f*size)continue;
                    overlaps=true;break;
                }
            // Soft transparency keeps foreground boughs from hiding actors.
            if(overlaps && tree.AlphaCut!=SpriteBase3D.AlphaCutMode.Disabled)tree.AlphaCut=SpriteBase3D.AlphaCutMode.Disabled;
            float target=overlaps?.104f:1;
            var col=tree.Modulate;
            if(Abs(col.A-target)>.001f)
            {
                col.A=Mathf.MoveToward(col.A,target,.16f);tree.Modulate=col;
            }
        }
        OpenHouse(player,time);
        world.meter?.Section("haeuser");
        Headlands(player);
        RaiseFields(player,time);
        world.meter?.Section("felder");
        SpringWind(player,time);
        Lacustrine(player,time);
        foreach(var face in faces)face.Follow(world,player);
        HangBridges(player,time);
        ObserveStars(player,time);
        PaperLights(player,time);Canopies(player,time);CanalLife(player,time);GardenLife(player,time);
        Front(player,time);Heat(player,time);Above(player,time);Watch(player,time);Pennants(player,time);
        if(Abs(player.X-7.5f)<35 && Abs(player.Y+10.7f)<40)
            clockFace.SetShaderParameter("hands",new Vector2(time%3600*(Tau/3600),time%43200*(Tau/43200)+5.24f));
        wheel.Rotation=P(-time*WheelStep,WheelYaw,0);
        foreach(var wind in vanes)wind.Rotation=P(0,0,time*.012f);
        foreach(var dial in stones)
            if(V.DistanceSquared(dial.Stop.At,player)<42*42)dial.Update(world,time);
    }

    void LoadCell((int X,int Y) at)
    {
        var cell=new Cell();
        cells.Add(at,cell);
        Paint(cell,at.X,at.Y);
        world.AddChild(cell.Site);
        world.meter?.Section($"zelle_{at.X}_{at.Y}");
    }

    void Stream(int cx,int cy,V player,bool jump)
    {
        // Keep the square around the water mill while on the aqueduct.
        // The overflow returns there immediately. The cap is sixteen
        // cells, released on the overland road beyond the vale.
        pending.Clear();
        foreach(var (key,cell) in cells)
        {
            if(Abs(key.Item1-cx)<=3 && Abs(key.Item2-cy)<=3)continue;
            if(Abs(cx)<=4 && Abs(cy)<=5 && key.Item1 is >=-2 and <=1 && key.Item2 is >=-2 and <=1)continue;
            cell.Site.QueueFree();cells.Remove(key);
        }
        // Cover the complete projection on arrival, including crowns just
        // outside the lens. During ordinary walks the old ring reaches 48 m
        // ahead, so grow the next one gradually.
        float reach=world.Lens.Size*.89f+3.42f;
        float back=world.Lens.Size*.712f+7.61f;
        for(int x=cx-2;x<=cx+2;x++)
        for(int y=cy-2;y<=cy+2;y++)
        {
            if(y>=5 || cells.ContainsKey((x,y)))continue;
            bool near=Abs(x-cx)<2 && Abs(y-cy)<2;
            if(jump && world.OnlineMode)
                near=Abs((x+.5f)*Width-player.X)<reach+Width*.5f && Abs((y+.5f)*Width-player.Y)<back+Width*.5f;
            else if(jump)near=true;
            if(near)LoadCell((x,y));
            else pending.Enqueue((x,y));
        }
    }
    static bool InLane(float x,float z,float width)
    {
        if(x<Bellvale.Join)
        {
            // Indoor planks support a visitor but never a tuft or a tree.
            if(Bellhouse.HouseAt(new(x,z))!=null || Bellvale.Built(new(x,z),Min(width*.682f,2.25f)))return true;
            if(ValeInk.Road(x,z)<width-.88f || Abs(Bellvale.WallDistance(new(x,z)))<width+.52f)return true;
            if(Abs(z)>21 || x< -23)
            {
                if(Bellvale.OnPier(new(x,z)))return true;
                foreach(var marker in Bellvale.Places)
                    if(V.DistanceSquared(marker.At,new(x,z))<34)return true;
                return false;
            }
        }
        if(Abs(z-Province.Trail(x))<width)return true;
        if(x is >980 and <1021 && z is >-15 and <6.72f)return true;
        if(x>170 && (x is >631 and <785 && Pass.Gap(x,z)<Min(width+.33f,3.54f) ||
            Abs(x-253+Sin(.24f*z)*2.34f)<width || Abs(x-386)<width || Abs(x-867)<width ||
            Abs(x-484)<width || Abs(x-798)<width || Abs(x-810)<width))return true;
        if(x<13 && x>-23 && (Abs(x-Posies.X)<2.78f && Abs(z-Posies.Y)<1.9f
            || Abs(x-Orchard.X)<2.85f && Abs(z-Orchard.Y)<1.94f))return true;
        if(x<29 && (x*x+z*z<61 || Abs(x-7.5f)<width || Abs(z+5.25f)<width || Abs(z-10)<width))return true;
        if(x is >30 and <100 && Abs(x-78+(z+7)*.335f)<width && z<2)return true;
        if(x is >105 and <172 && (Abs(x-151+Sin(z*.35f)*1.6f)<width || Abs(x-120+.2f*z)<width
            || Abs(z+7)<width || Abs(z+20)<width))return true;
        return false;
    }
    void Paint(Cell cell,int tx,int ty)
    {
        float x0=tx*Width,y0=ty*Width;
        Random r=new(unchecked(421+tx*513271+ty*2187));
        float R(float a,float b)=>a+(b-a)*r.NextSingle();
        var g=meadow;var gravel=shingle;
        g.Clear();gravel.Clear();
        var root=cell.Site;
        GroveRow(cell,tx,ty,g);
        LongField(cell,tx,ty);
        Waterline(cell,tx,ty);
        Bracken(cell,tx,ty);
        world.meter?.Section("bepflanzen");
        void Scatter(float x,float z,bool bush,bool deep)
        {
            float s=bush?R(.34f,.93f):R(.78f,1.3f);
            bool high=x>550;
            if(x is >560 and <776 && Abs(z-Province.Trail(x)+5.5f-Sin(x*.061f))<1.78f)return;
            if(high && x>638)
            {
                if(!bush && x<784 && Sin(x*.34f+z*.44f)+Cos(x*.27f-z*.38f)<.29f)return;
                s*=.81f+.159f*Cos(x*.14f+z*.106f);
            }
            if(high && (z<Province.NorthernDrop(x)+1.9f || !bush && z<Province.NorthernDrop(x)+13 && x is >853 and <1113))return;
            if(x>180 && (Province.Ford(new(x,z)) || Province.Talus(new(x,z))))return;
            foreach(var spot in Province.Sites)
                if(Abs(spot.At.X-x)<5.4f && Abs(spot.At.Y-z)<5)return;
            if(!bush && x is >39 and <187 && z is > -42 and <58 && (x>115 || z<24) && r.Next(100)<79)
            {
                float spring=s*(x>112?1.043f:.893f);
                var birch=Osier(root,P(x,.022f,z),spring,r.Next(71));
                cell.Crowns.Add((birch,new(x,z),spring*1.229f));return;
            }
            if(!bush && z< -31 && x is >-62 and <97 && r.Next(100)<83)
            {
                float height=s*.893f;
                var pine=Treeline(root,P(x,.017f,z),height,r.Next(139)*4,false);
                pine.Modulate=new(.819f,.963f,.989f);
                cell.Crowns.Add((pine,new(x,z),height*1.41f));return;
            }
            if(!bush && x>174 && (high || r.Next(100)<88))
            {
                var fir=Treeline(root,P(x,.017f,z),s,r.Next(137),high);
                cell.Crowns.Add((fir,new(x,z),s*(high?1.12f:1.41f)));return;
            }
            var grass=forest.Foliage(root,P(x,.022f,z),s,r.Next(100),bush);
            if(x>540)grass.Modulate=new(.77f,.83f,.976f);
            else if(deep || x>178)grass.Modulate=new(.63f,.83f,.89f);
            if(!bush)cell.Crowns.Add((grass,new(x,z),s));
        }
        for(int j=0;j<7;j++)
        for(int i=0;i<7;i++)
        {
            float x=x0+(i+R(.12f,.88f))*Width/7,z=y0+(j+R(.12f,.88f))*Width/7;
            var p=new V(x,z);
            float d=Abs(z-Province.Trail(x));
            bool deep=!Bellvale.Bounds(p);
            if(x<Bellvale.Join)
            {
                if(deep && Bellvale.Outline.Edge(p)<4.817f)continue;
                if(OrchardCountry(p) && !deep || !deep && KeepView(p))continue;
                if(deep && z>25 || Bellvale.Flooded(p) || Bellvale.Rampart(p))continue;
                if(!deep && Bellvale.Part(p)==Ward.City)continue;
                if(!deep && (x<-31 || Abs(z)>25))
                {
                    if(InLane(x,z,3.8f) || !Province.Open(p))continue;
                    float rate=x>71 && z is >-41 and <48?.352f:z>34?.12f:z< -41?.54f:x< -46?.24f:.308f;
                    if(r.NextSingle()<rate)Scatter(x,z,false,false);
                    continue;
                }
            }
            if(x>553 && r.NextSingle()<.61f)continue;
            if(!deep && (InLane(x,z,3.8f) || !Province.Open(p) || Province.Refuge(p) && x>30))continue;
            if(!deep && x is >33 and <113 && z-Province.Trail(x) is >1 and <13.9f)continue;
            if(!deep && x<29 && (Abs(x)<9 || d<5))continue;
            if(deep || r.NextSingle()<(d>15?.78f:x<179?.18f:.52f))
                Scatter(x,z,false,deep);
        }
        if(x0>=Bellvale.Join?(y0+Width<Province.Trail(x0)-52 || y0>Province.Trail(x0)+52):
            y0+Width< -112 || y0>100 || x0+Width< -133)return;
        for(int j=0;j<89;j++)
        {
            float x=x0+R(0,Width),z=y0+R(0,Width);
            if(InLane(x,z,2.38f) || !Province.Open(new(x,z)))continue;
            if(x>180 && Province.Ford(new(x,z)))continue;
            if(x<Bellvale.Join && Bellvale.Part(new(x,z))==Ward.City && j>26)continue;
            if(x>550 && j<46)continue;
            if(z>31 && x is > -68 and <83 && j%2==0)continue;
            if(x is >44 and <165 && z is >-32 and <45 && j%3!=0)continue;
            if(x< -31 && OrchardCountry(new(x,z)) && j%4!=0)continue;
            if(j<53)Scatter(x,z,true,false);
            else
            {
                float s=R(.13f,.64f);
                var a=P(x,.04f,z);
                Color shade=x>550?new("657083"):new("777566");
                gravel.Ball(a,P(1,.67f,1.11f)*s,Tint(shade,R(.75f,1.25f)),7,5);
                gravel.Ball(a+P(.754f,.096f,.417f)*s,P(.57f,.476f,.495f)*s,Tint(shade,1.106f),6,4);
                if(s>.233f)Pixels.Shadow(root,treeShadow,a,2.2f*s);
                if(x>550 && j%2==1)
                    gravel.Ball(a+P(.05f,.499f,-.076f)*s,P(.77f,.193f,.835f)*s,new("ccdfed"),7,4);
            }
        }
        world.meter?.Section("baeume");
        for(int j=0;j<2860;j++)
        {
            float x=x0+R(0,Width),z=y0+R(0,Width);
            if(InLane(x,z,R(.91f,2.38f)) || !Province.Open(new(x,z)))continue;
            if(x>181 && (Province.Ford(new(x,z)) || Province.Talus(new(x,z)) || x>554 && j%3!=0))continue;
            Color color=x>554?new(r.Next(2)==0?"a6c1cc":"586959"):
                x>181?new(r.Next(2)==0?"546c4f":"336049"):new(r.Next(3) switch {0=>"9ab455",1=>"608548",_=>"b7be65"});
            var a=P(x,.014f,z);
            for(int i=-1;i<=1;i++)
                g.Tri(a+P(-.027f,0,0),a+P(.027f,0,0),a+P(i*.087f,R(.05f,.24f),-.022f),color,P(0,1,1));
            if(j%29==0)
            {
                var petal=new Color(r.Next(4) switch{0=>"fff6ba",1=>"fd915f",2=>"d7b4f4",_=>"fffafb"});
                for(int k=0;k<4;k++)
                {
                    var q=a+P(R(-.23f,.23f),R(.081f,.23f),R(-.12f,.26f));
                    g.Quad(q+P(-.051f,0,0),q+P(0,.076f,-.021f),q+P(.051f,0,0),q-P(0,.032f,0),petal,P(0,1,1));
                }
            }
        }
        if(gravel.Filled)gravel.Build(root).MaterialOverride=engraved;
        if(g.Filled)g.Build(root,false);
    }
}
