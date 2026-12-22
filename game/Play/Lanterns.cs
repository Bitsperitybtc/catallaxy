using Godot;
using System;
using System.Linq;
using static System.MathF;
using static Catallaxy.Geometry;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    readonly MeshInstance3D?[] flowers=new MeshInstance3D[12];
    readonly ShaderMaterial mistBrush=new();
    readonly MeshInstance3D steam=new(){Mesh=new QuadMesh{Size=new Vector2(6.5f,6.6f)},
        Position=P(-8.52f,1.97f,-7.24f),Rotation=P(-Clearing.Pitch,0,0),
        CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Visible=false};
    internal int PaperMask {get;private set;}
    float evening;
    internal float Evening=>evening;
    internal static readonly Color[] Colours=[new("ffbc61"),new("ff99af"),new("55d6e5")];
    static MeshInstance3D Fold(Node3D owner,int part)
    {
        var g=new Geometry();
        var c=Colours[part];
        g.Pole(P(0,0,0),P(0,.082f,0),.267f,.342f,beam,8);
        g.Pole(P(0,.08f,0),P(0,.144f,0),.342f,.33f,brass,8);
        for(int i=0;i<8;i++)
        {
            float a=Tau*i/8f;
            var v=P(Cos(a),0,Sin(a));
            var w=P(-Sin(a),0,Cos(a));
            Vector3 p=v*.234f+P(0,.14f,0),edge=p+v*.165f+Vector3.Up*(i%2==0?.23f:.163f);
            var b=c.Lerp(paper,i%2==0?.1f:.41f);
            g.Tri(p-w*.124f,p+w*.124f,edge,b,v);
            g.Tri(p-w*.124f,p+w*.124f,edge,b,-v);
            if(i%2==0)g.Pole(v*.165f+P(0,.12f,0),v*.165f+P(0,.588f,0),.019f,.019f,red,4);
        }
        g.Pole(P(0,.138f,0),P(0,.536f,0),.167f,.184f,paper,8);
        g.Pole(P(0,.51f,0),P(0,.548f,0),.221f,.182f,c,8);
        g.Ball(P(0,.549f,0),P(.077f,.129f,.079f),new("fffadc"),6,4);
        return g.Build(owner,false);
    }

    // The server shares a song clock. Floats, light and reflection all follow it.
    public static V FloatSpot(int time,int index,int part,V origin,out float y,out float size)
    {
        float age=time-index*Realm.Bar;
        if(age<0){size=0;y=0;return origin;}
        float t=age%(Realm.Bar*4)/(Realm.Bar*4);
        if(V.DistanceSquared(origin,Province.Mill)<22*22)
        {
            float z=-4.82f+t*13.41f+.158f*part;
            float sink=1-Mathf.SmoothStep(1.78f,2.52f,Abs(z));
            size=Mathf.SmoothStep(0,.043f,t)*Mathf.SmoothStep(0,.085f,1-t);
            y=.025f+.04f*Sin(t*Tau*5+part)-sink*.95f;
            return new(Province.River(z)+(part-1)*.637f+.103f*Cos(t*Tau+part),z);
        }
        y=.13f+2.42f*t;
        size=Mathf.SmoothStep(0,.14f,t)*Mathf.SmoothStep(0,.24f,1-t)*.57f;
        return origin+Battle.Rotate(V.UnitY,index*1.572f+.38f*part+t*1.991f)*(2+part*.743f);
    }

    void PaperLights(V p,int now)
    {
        var view=world.View;
        var song=view?.People.Offers.FirstOrDefault(x=>x.Kind==Service.Chorus && V.DistanceSquared(x.At,p)<25*25);
        float dusk=song==null?0:Mathf.SmoothStep(29,128,now-song.Started);
        if(evening!=dusk)
        {
            evening=Mathf.MoveToward(evening,dusk,.011f);
            sun.RotationDegrees=new(-43+evening*21,-122-evening*173,0);
            sun.ShadowOpacity=.79f-.04f*evening;
            sun.LightColor=new Color("fff0d3").Lerp(new Color("ffbf7e"),evening);
            sky.AmbientLightColor=new Color("cbd8ff").Lerp(new Color("d591b5"),evening);
            ground.SetShaderParameter("dusk",evening*.74f);forest.Hour("twilight",evening);
        }
        Candlelight();
        bool light=evening>.005f && !world.Config.Reduced && V.DistanceSquared(p,Dock)<30*30;
        if(light)millLamp.LightEnergy=3.56f*evening;
        bool vapour=!world.Config.Reduced && V.DistanceSquared(p,Dock)<33*33;
        if(vapour)
        {
            mistBrush.SetShaderParameter("age",now/60f);
            mistBrush.SetShaderParameter("dusk",evening);
        }
        if(steam.Visible!=vapour)steam.Visible=vapour;
        if(millLamp.Visible!=light)millLamp.Visible=light;
        Span<int> beats=stackalloc int[3];
        beats.Fill(int.MaxValue);
        if(song!=null)
            foreach(var p1 in view!.People.Players)
                if(p1.Choir==song.Id && p1.Part is >=0 and <3)beats[p1.Part]=Math.Min(beats[p1.Part],p1.Beat);
        PaperMask=0;
        for(int i=0;i<12;i++)
        {
            int part=i/4;
            if(song==null || beats[part]>=now)
            {
                if(flowers[i] is {Visible:true} last)last.Visible=false;
                continue;
            }
            var piece=flowers[i]??=Fold(world,part);
            var at=FloatSpot(now-beats[part],i%4,part,song.At,out float y,out float size);
            piece.Visible=size>.02f && y>-.63f;
            if(!piece.Visible)continue;
            PaperMask|=1<<part;
            piece.Position=Clearing.Ground(at,y);
            piece.Rotation=P(.116f*Cos(i+now*.081f),.27f*i+.0052f*now,.107f*Sin(i+now*.052f));
            piece.Scale=Vector3.One*size;
        }
    }
}

internal partial class Overlay
{
    void CommunityArt(Snapshot scene,Offer o)
    {
        bool close=o.Near(Me.At);
        if(o.Kind==Service.Chorus)
        {
            if(V.DistanceSquared(Me.At,o.At)>27*27)return;
            var self=scene.People.Players.First(x=>x.Id==Me.Id);
            float pulse=Now%40/40f;
            int mask=0;
            Span<int> beats=stackalloc int[3];
            foreach(var p in scene.People.Players)
            {
                if(p.Choir!=o.Id || p.Part<0 || p.Beat>Now || Sim.At(p.Id) is not Unit body)continue;
                Color tone=Landscape.Colours[p.Part];
                beats[p.Part]=(mask&(1<<p.Part))==0?p.Beat:Math.Min(beats[p.Part],p.Beat);
                mask|=1<<p.Part;
                var v=Point(body.At,1.98f);
                for(int j=0;j<3;j++)
                {
                    float d=((Now+37*j)%111)/111f;
                    Vector2 loc=v+new Vector2(30+16*Sin(d*5+j),8-46*d);
                    Diamond(loc,4.76f*Sin(d*PI),tone);
                    Light(loc,18,Fade(tone,.368f*Sin(d*PI)));
                }
            }
            for(int i=0;i<3;i++)
            {
                if((mask&(1<<i))==0)continue;
                var tint=Landscape.Colours[i];
                for(int j=0;j<4;j++)
                {
                    var q=Landscape.FloatSpot(Now-beats[i],j,i,o.At,out float y,out float size);
                    if(y<-.63f || size<.02f)continue;
                    float a=size*Mathf.SmoothStep(0,42,Now-o.Started-113);
                    Light(Point(q,.42f+y),Game.Zoom*1.42f,Fade(tint,a*.719f));
                    if(V.DistanceSquared(o.At,Province.Mill)<22*22)
                    {
                        var basePoint=Point(q,.065f);
                        for(int k=1;k<7;k++)
                        {
                            var v=basePoint+new Vector2(Sin(Now*.093f+k*1.6f)*3,k*2.7f);
                            var padding=Vector2.Right*(8-k);
                            Line(v-padding,v+padding,Fade(tint,a*.565f*(1-k/7f)),1.78f);
                        }
                    }
                }
            }
            if(!close || Game.Singing)return;
            bool rest=self.Gesture is Gesture.Song or Gesture.Sit && !Me.InCombat(Now);
            if(Pad.Panel==Layer.Game)
            {
                Box(new(1067,147,343,94),Fade(ink,.882f),border);
                LabelAt("Abendchor",1085,170,19,pale,true);
                for(int j=0;j<3;j++)
                {
                    var c=Landscape.Colours[j];
                    bool sounding=(mask&(1<<j))!=0;
                    var dot=new Vector2(1300+j*34,171);
                    Diamond(dot,8+(sounding && !Config.Reduced?(1-pulse)*3:0),sounding?c:border);
                    if(!sounding)Diamond(dot,5,ink);
                }
                float time=Realm.RestTime(Me,rest,Now,scene.You.Data.Bag.Worn==Trinket.Cap)/60f;
                string status=time>0?$"Voll erholt in {time:0.0} s":"Voll erholt";
                string extra=self.Choir!=0 && self.Part>=0?
                    self.Beat>Now?$"Einstieg in {(self.Beat-Now)/60f:0.0} s":"Stimme "+(1+self.Part):
                    rest?"Stille Rast":Keys.Label(Button.Sit)+"   Rasten";
                LabelAt(status+"    ·    "+extra,1085,198,16,mint,false,0,309);
                LabelAt(Keys.Label(Button.Use)+"   Mitsingen oder aufhören"+(Config.SilentChoir?"     ·     Ton aus":""),1085,222,15,muted);
            }
            return;
        }
        if(o.Kind==Service.Wind && (close || scene.You.Wind==o.Id))
        {
            var dir=V.Normalize(o.Goal-o.At);var side=new V(dir.Y,-dir.X);
            float length=V.Distance(o.At,o.Goal);
            for(float i=Now%60/30f;i<length;i+=2)
            {
                var point=o.At+dir*i;
                foreach(float sign in new[]{-1f,1f})
                    Line(Point(point+side*sign*.61f),Point(point+dir*.68f),Fade(mint,.685f),2.65f);
            }
        }
        else if(o.Id==scene.You.RouteHelp || o.Owner==Me.Id)
        {
            var path=o.Trail;
            Color trace=o.Kind==Service.Scout?gold:aqua;
            for(int i=0;i<path.Count;i++)
            {
                if(!OnScreen(path[i]))continue;
                var point=Point(path[i],.14f);
                if(i>0)Line(Point(path[i-1],.14f),point,Fade(trace,.699f),2.5f);
                Diamond(point,3.8f+1.6f*Sin(i*.71f-.065f*Now),trace);
                Light(point,12,Fade(trace,.358f));
            }
        }
        if(OnScreen(o.At))
        {
            Diamond(Point(o.At,.31f),10,gold);
            TextAt(Catalog.Get(Kind.Liora).Travel[(int)o.Kind%3].Name,Point(o.At,5.08f),16,pale,true,1,199,true);
        }
    }

    void Steam()
    {
        if(Game.Land==null || Config.Reduced || !OnScreen(Province.Mill,380))return;
        var hub=new V(Landscape.Hub.X,Landscape.Hub.Z);
        float zoom=Game.Zoom,dusk=Game.Land.Evening;
        var axis=Landscape.Axle;var flow=Landscape.Flow;
        if(dusk>0)
        {
            var lamp=Point(Landscape.Dock,2.805f);
            Light(lamp,zoom*.965f,Fade(new("ffb456"),dusk*.56f));
            Light(lamp,zoom*.41f,Fade(pale,dusk*.93f));
        }
        // One group of drops per bucket on the rising side of the wheel.
        // Age zero corresponds to the outer lip emerging from the water.
        const float spacing=Tau/Landscape.Buckets;
        float age=(Now*Landscape.WheelStep-Acos(Landscape.Hub.Y/1.93f))/spacing;
        age-=Floor(age);
        for(int i=0;i<42;i++)
        {
            float u=(i%2)+age-.22f*(.5f+.5f*Cos(i*7.91f));
            if(u<=0 || u>1.78f)continue;
            var loc=hub+axis*(.637f*Sin(17.73f*i))+flow*(1.145f+.54f*u);
            float a=u*spacing+.66f;
            float y=Landscape.Hub.Y-1.93f*Cos(a)-(.13f+.27f*(.5f+.5f*Cos(i*3.51f)))*u*u;
            var pt=Point(loc,y);
            if(y>0)DrawLine(pt,pt+new Vector2(0,zoom*.068f),Fade(pale,.78f*Sin(u*PI/1.78f)),1.28f,true);
        }
        for(int i=0;i<3;i++)
        {
            float t=(i+age)/3;
            var loc=hub+flow*(1.21f+t*.32f)+V.UnitY*(t*1.84f);
            DrawPolyline(Ring(loc,.08f+t*.75f,.006f,22,.55f,1.98f),Fade(pale,.59f*(1-t)),1.23f,true);
        }
    }
}
