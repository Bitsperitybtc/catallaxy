using System;
using System.Collections.Generic;
using Catallaxy.World;
using Godot;
using static System.MathF;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    MeshInstance3D pavilion=null!;
    readonly List<MeshInstance3D> tents=[];
    void Tent()
    {
        var g=new Geometry();
        var rope=new Color("ffcb73");var leather=new Color("402d38");
        for(int s=-1;s<2;s+=2)
        {
            var a=P(s*1.52f,.01f,0);var n=P(s,.61f,0);
            for(int i=0;i<6;i++)
            {
                var off=P(0,0,(i-3)*.422f);
                var edge=off+P(0,0,.423f);
                var top=P(0,1.96f,0);
                g.Quad(a+off,a+edge,top+edge,top+off,i%2==0?new("277493"):new("287896"),n);
                g.Quad(a+off,a+edge,a.Lerp(top,.1f)+edge,a.Lerp(top,.1f)+off,rope,n);
            }
            var back=P(0,0,-1.25f);
            g.Tri(back,back+Vector3.Up*1.97f,back+a,new("223343"),Vector3.Forward);
            var peak=P(0,1.96f,s*1.26f);
            g.Pole(peak-Vector3.Up*1.96f,peak+Vector3.Up*.34f,.068f,.052f,leather);
            g.Pole(peak+Vector3.Up*.34f,peak+Vector3.Up*.54f,.109f,.004f,rope,5);
            g.Pole(P(0,1.978f,1.28f),P(a.X,0,1.28f),.048f,.046f,rope,6);
            g.Tri(P(0,1.965f,1.267f),P(a.X,0,1.267f),P(a.X*.475f,.14f,1.191f),new("a9313d"),Vector3.Back);
            g.Pole(peak,peak+P(0,-1.93f,s*.78f),.014f,.014f,rope,5);
        }
        g.Box(P(.11f,.039f,.286f),P(2.11f,.058f,1.813f),leather);
        for(int i=0;i<3;i++)
        {
            var p=P(1.397f,.14f,1.21f+i*.139f);
            g.Pole(p,p+P(.74f,.015f,.36f),.14f,.104f,leather,7);
            g.Pole(p,p+P(.057f,.001f,.024f),.121f,.118f,new("e8b47b"),7);
        }
        g.Pole(P(-1.519f,0,1.328f),P(-1.519f,1.285f,1.328f),.041f,.029f,leather);
        g.Pole(P(-1.53f,1.241f,1.328f),P(-1.03f,1.241f,1.328f),.051f,.042f,leather);
        g.Pole(P(-1.14f,.777f,1.328f),P(-1.14f,1.16f,1.328f),.115f,.135f,new("ffb747"),6);
        for(int i=0;i<2;i++)
            g.Pole(P(-1.14f,.738f+.418f*i,1.328f),P(-1.14f,.796f+.418f*i,1.328f),.153f,.16f,leather,6);
        pavilion=g.Build(root,false);pavilion.Visible=false;
    }
    void PitchTents(Playfield game)
    {
        int count=0;
        if(game.View!=null)
        foreach(var o in game.View.People.Offers)
        {
            if(o.Kind!=Service.Camp || V.DistanceSquared(o.At,game.Hero.At)>24*24)continue;
            var tent=Take(tents,pavilion,count++);
            tent.Position=Clearing.Ground(o.At-V.UnitY*1.337f);tent.Rotation=new(0,-.213f,0);
            tent.Scale=P(1,Max(.04f,Mathf.SmoothStep(44,63,game.Time-o.Started)),1);
        }
        for(int i=count;i<tents.Count;i++)tents[i].Visible=false;
    }
}

internal partial class Overlay
{
    readonly List<Rect2> labels=[];
    void FieldTag(V at,string label,Color col)
    {
        if(!OnScreen(at))return;
        Vector2 root=Point(at,3.54f),position=root+Vector2.Up*18;
        var bounds=new Vector2(Min(208,Length(label,15)+24),26);
        Rect2 place=new(position-bounds*.5f,bounds);
        for(int i=0;i<8;i++)
        {
            bool busy=position.Y<121 || labels.Exists(r=>r.Intersects(place)) ||
                tags.Exists(point=>place.Intersects(new(point-new Vector2(59,29),new(118,48))));
            if(!busy)break;
            position=root+Vector2.Up*(40+i*29);
            if(position.Y<121)position=root+new Vector2(149,26*i);
            place=new(position-bounds*.5f,bounds);
        }
        labels.Add(place);
        if(position.DistanceTo(root)>30)Line(position,root,Fade(col,.61f),1.25f);
        Box(place,Fade(ink,.89f),Fade(col,.72f),6);
        TextAt(label,position,15,col,true,1,bounds.X-12);
    }
    void FieldSigns(Snapshot frame,Offer o)
    {
        if(!OnScreen(o.At,320) && !OnScreen(o.Goal,110))return;
        var p=frame.You;
        bool close=o.Near(Me.At);
        string label=Catalog.Get((Kind)((int)o.Kind/3)).Travel[(int)o.Kind%3].Name;
        Color col=o.Kind is >=Service.Veil and <=Service.Distract?lilac:gold;
        float age=Now-o.Started;
        if(o.Kind==Service.Camp)
        {
            var lamp=Point(o.At+new V(-1.11f,-.21f),.956f);
            Light(lamp,Game.Zoom*(1.07f+.21f*Sin(age*.11f)),Fade(new Color("ffc060"),.89f));
            Diamond(lamp,4,pale);
            col=o.Id==p.Tent?mint:gold;
            if(o.Id==p.Tent)label="Lager vorgemerkt";
        }
        if(o.Kind==Service.Rest)
        {
            Disc(o.At,4,Fade(skyBlue,.85f),.048f);
            for(int j=0;j<7;j++)
            {
                float a=j*Tau/7;
                DrawPolyline(Ring(o.At,3.8f,.42f,5,a,.61f),Fade(skyBlue,.61f),2.15f,true);
                Diamond(Point(o.At+Battle.Rotate(V.UnitX,a+.31f)*3.81f,.42f),4,gold);
            }
        }
        if(o.Kind==Service.Exit)
        {
            var dir=Battle.Normal(o.Goal-o.At,V.UnitX);
            var a=Point(o.At,.31f);
            for(int j=-1;j<2;j++)
            {
                var b=a+Offset(dir)*j*.5f;
                Line(b,b+Offset(-dir+Battle.Side(dir))*.39f,gold,2.4f);
                Line(b,b+Offset(-dir-Battle.Side(dir))*.39f,gold,2.4f);
            }
        }
        if(o.Kind==Service.Veil)
        {
            Disc(o.At,1.36f,lilac,.13f);
            CurvedKnife(Point(o.At,1.13f),Game.Zoom*.63f,age*.018f,lilac,.82f);
        }
        if(o.Kind==Service.Reveal)
        {
            float t=age%125/125;
            Disc(o.At,1.86f,lilac,.086f);
            if(!Config.Reduced)Disc(o.At,1.86f+8.6f*t,Fade(lilac,.58f*(1-t)),0);
        }
        if(o.Kind==Service.Distract)
        {
            if(close)Rope(Point(o.At,.4f),Point(o.Goal,.4f),Fade(lilac,.63f));
            var pos=Point(o.Goal,1.15f+.22f*Sin(age*.075f));
            Light(pos,Game.Zoom*1.8f,Fade(lilac,.56f));
            CurvedKnife(pos,Game.Zoom*.61f,age*.037f,lilac,o.Triggered?1:.47f);
            Diamond(pos,7,mint);
        }
        if(!o.Triggered)FieldTag(o.At,label,col);
    }
}
