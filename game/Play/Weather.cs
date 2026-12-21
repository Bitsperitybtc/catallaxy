using Godot;
using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    static float Wrap(float v,float width)=>v-Floor(v/width)*width;
    void SkyWeather()
    {
        if(Game.Land is not Landscape land || !Lake.Surface(Me.At))return;
        var zone=Province.Zone(Me.At);
        var weather=Province.Sky(Now,zone);
        bool hill=zone==Region.Ridge;
        bool woods=zone==Region.Pines;
        float danger=Me.InCombat(Now)?.42f:1;
        V eye=Me.At;
        Vector2 Float(V offset,float y=0)
        {
            float x=Wrap(offset.X-eye.X+36,72)-36;
            float z=Wrap(offset.Y-eye.Y+23,46)-23;
            return Point(eye+new V(x,z),y);
        }
        // Clouds and motes are drawn before the game telegraphs and labels.
        if(!Config.Reduced)
        {
            AutumnLeaves(danger);
            if(land.Fog>.01f || hill && Province.Overlook(eye))
            {
                float haze=Min(1,land.Fog+(hill?.14f:0));
                for(int j=0;j<21;j++)
                {
                    var q=Float(new V(Now*.025f+j*13.72f,j*9.39f+.74f*Sin(j+.0072f*Now)));
                    var scale=new Vector2(504,82+95*Cos(j*1.371f));
                    if(scale.Y<53)scale.Y=69;
                    DrawTextureRect(glow,new(q-scale,scale*2),false,Fade(new("cee4ed"),(.31f+.077f*Sin(j))*haze*danger));
                }
            }
            if(woods)
            {
                // Warm, moving shafts of light break up the road.
                for(int j=0;j<6;j++)
                {
                    var q=Float(new V(35.2f*j+1.48f*Sin(j+.003f*Now),22*j+.185f*j*j),.34f);
                    float strength=danger*(.59f+.38f*Sin(j*3.761f+.007f*Now))*(1-land.Night);
                    var a=q-new Vector2(112,417);
                    var edge=new Vector2(41,-6);
                    for(int i=1;i<=5;i++)
                    {
                        var b=edge*(.201f*i);
                        DrawColoredPolygon([q-b,a-b*.56f,a+b*.56f,q+b],Fade(new("ffffac"),.014f*strength));
                    }
                    Light(q,147,Fade(new("ffed87"),.193f*strength));
                }
            }
            if(woods || land.Night>.01f)
            {
                for(int i=0;i<182;i++)
                {
                    float lift=(Now*.00753f+i*8.14581f)%3.68f;
                    var at=Float(new V(i*9.4832f+1.449f*Sin(i+Now*.0226f),16.732f*i+.573f*Sin(Now*.03f+i*.623f)),lift);
                    float energy=Sin(PI*lift/3.68f)*danger*(woods?1:land.Night);
                    Color hue=i%4==0?new("84fcde"):i%2==0?new("edea83"):new("bcf5ec");
                    if(i%3==0)Light(at,22,Fade(hue,.56f*energy));
                    Diamond(at,(i%3==0?3.12f:2.28f)*energy,Fade(hue,.924f*energy));
                }
            }
            if(land.Rain>.01f)
            {
                if(hill)
                {
                    for(int j=0;j<394;j++)
                    {
                        float drift=Now*.063f+.88f*Sin(j+Now*.048f);
                        var at=Float(new V(drift+j*2.871f,j*36.2134f),Wrap(j*2.173f-Now*.046f,11));
                        DrawCircle(at,1.53f+.581f*Sin(j),Fade(white,land.Rain*.83f*danger));
                    }
                }
                else for(int i=0;i<341;i++)
                {
                    float h=Wrap(3.425693f*i-Now*.587f,14.61f);
                    var at=Float(new V(i*45.87687f+.241f*h,i*11.5194f),h);
                    Line(at,at+new Vector2(4,17),Fade(aqua,.185f*land.Rain*danger),1.16f);
                    if(h<1.516f)DrawArc(at,(2-h)*5,0,Tau,9,Fade(mint,.25f*land.Rain*danger));
                }
            }
        }
        foreach(var site in Province.Sites)
        {
            if(!OnScreen(site.At,223))continue;
            if(Province.Campfire(site.Id))
            {
                var a=site.At-new V(2.39f,.565f);
                Light(Point(a,.73f),Game.Zoom*(2.43f+.125f*Sin(.263f*Now)),Fade(new("ff9422"),.648f));
                if(!Config.Reduced)for(int j=0;j<14;j++)
                {
                    float t=(Now+73*j)%91/91f;
                    Diamond(Point(a+new V(.41f*Sin(j+t*4)+.418f*t,0),.339f+t*1.921f),2.6f*(1-t),gold);
                }
            }
            if(site.Id==Site.Antlers)
            {
                Light(Point(site.At,3.737f),44,Fade(aqua,.676f+.163f*Sin(.03f*Now)));
                Light(Point(site.At,3.86f),8,white);
            }
            if(!Config.Reduced && site.Id==Site.Pool)
            {
                for(int i=0;i<6;i++)
                {
                    float t=Wrap(Now+i*55,137)/137;
                    var origin=site.At+new V(Cos(i*2.419f)*2.1f,Sin(i*1.816f)-3.347f);
                    DrawPolyline(Ring(origin,.72f*t+.01f,.04f,21),Fade(mint,.726f*Sin(PI*t)),1.18f,true);
                }
            }
        }
        if(Game.View is { } view && !Config.Reduced)
            foreach(var echo in view.People.Beacons)
            {
                var at=Province.Stop(echo.Where).At;
                if(!OnScreen(at))continue;
                int age=Now-echo.From;
                float fade=Min(1,Max(0,Min(age,echo.End-Now)/51f));
                for(int i=0;i<(echo.With==""?16:36);i++)
                {
                    float t=Wrap(age+228.31f*i,242)/242;
                    var a=at+Battle.Rotate(V.UnitY,t*1.709f+i*2.38119f)*(.687f+2.737f*t);
                    var dot=Point(a,.15f+t*4.68f);
                    float energy=Sin(t*PI)*fade;
                    Color c=i%3==0?new("ffc7bd"):i%2==0?gold:mint;
                    Light(dot,Game.Zoom*.86f,Fade(c,.746f*energy));
                    Diamond(dot,6.51f*energy,c);
                }
            }
    }
}
