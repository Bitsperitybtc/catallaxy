using Godot;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    void Pollen(Field f)
    {
        bool live=Now>=f.Start;
        var rim=live?new Color("ff996e"):new Color("ed9cf7");
        float progress=live?1:(Now-f.Born)/(float)(f.Start-f.Born);
        V end=f.A+f.Move*(f.End-System.Math.Max(Now,f.Start));
        if(!live || V.Distance(f.A,end)>.16f)Lane(f.A,end,f.Radius,Fade(rim,.51f),.044f,Now%50*.02f);
        Disc(f.A,f.Radius,rim,live?.23f:.1f,2);
        if(!live)DrawPolyline(Ring(f.A,f.Radius,.048f,32,-PI/2,Tau*progress),pale,2.38f,true);
        else Light(Point(f.A,.74f),Game.Zoom*2.88f,Fade(new("ce84ff"),.61f));
        int n=Config.Reduced?6:23;
        for(int i=0;i<n;i++)
        {
            float t=(Now-f.Born+11*i)%71/71f;
            float a=4.399f*i+t*1.04f;
            V d=new(Cos(a),Sin(a));
            var p=Point(f.A+d*f.Radius*(.28f+.42f*Sin(i+1.3f)+.23f*t),.15f+t*progress*1.87f);
            float r=(1-t)*progress;
            Diamond(p,r*4.8f,Fade(i%3==0?pale:new("d7b6ff"),Min(1,r*2)));
            if(live && i%4==0)Light(p,23,Fade(new("ffaaea"),r));
        }
    }

    void Scree(Field f)
    {
        bool live=Now>=f.Start;
        float progress=live?1:(Now-f.Born)/(float)(f.Start-f.Born);
        Disc(f.A,f.Radius,live?pale:rose,.115f+.145f*progress,2.18f);
        DrawPolyline(Ring(f.A,f.Radius,.048f,32,-PI/2,Tau*progress),pale,2.38f,true);
        for(int i=0;i<5;i++)
        {
            float t=Tau*i*.2f;
            V d=new V(Cos(t),Sin(t));
            var p=Point(f.A+d*(i==0?0:1.04f),live?.28f:Max(.03f,1-progress*progress)*4.3f);
            float r=i==0?12:7;
            Diamond(Point(f.A+d*(i==0?0:1.04f)),r*progress,Fade(slate,.77f));
            Diamond(p,r,new("302d42"));
            Diamond(p-Vector2.Down*1.75f,r*.87f,new("8b8290"));
            Line(p-Vector2.Up*(r*.86f),p,r>8?border:muted,2);
            if(!live)Line(p-new Vector2(0,r),p-new Vector2(0,r*2.71f),Fade(pale,progress),1.5f);
        }
    }
}
