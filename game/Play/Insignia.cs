using Godot;
using System;
using static System.MathF;

namespace Catallaxy.Play;

internal partial class Overlay
{
    // The bell, two swallows and the north point of the rose share
    // a centre. Draw by hand so the same mark works at window-icon size.
    void Insignia(Vector2 p,float scale)
    {
        Vector2 A(float x,float y)=>p+new Vector2(x,y)*scale;
        void Stroke(float x,float y,float a,float b,Color c,float width=1.6f)=>
            Line(A(x,y),A(a,b),c,width*scale);
        DrawArc(p,36*scale,-PI+.67f,-.67f,48,border,1.35f*scale,true);
        DrawArc(p,36*scale,.147f,PI-.147f,48,border,1.5f*scale,true);
        DrawArc(p,32*scale,.47f,PI-.47f,48,Fade(gold,.64f),.88f*scale,true);
        for(int s=-1;s<=1;s+=2)
        {
            void Feather(Color c,params (float X,float Y)[] points)=>
                DrawColoredPolygon(Array.ConvertAll(points,k=>A(s*k.X,k.Y)),c);
            Feather(gold,(19,6),(15,0),(24,-11),(37,-15),(59,-31),(52,-18),(41,-11),(26,-7));
            Feather(pale,(16,0),(24,-11),(37,-15),(59,-31),(38,-12),(25,-9));
            Feather(new("e89350"),(20,8),(29,-4),(47,-11),(39,-1),(27,3));
            Feather(gold,(21,12),(30,5),(40,3),(34,9));
            Feather(gold,(0,-19),(8,-16),(13,-8),(15,5),(21,15),(0,15),(0,9),(13,9),(9,2),(7,-9),(0,-14));
            Stroke(2*s,-8,2*s,4,gold,1);
            Stroke(5*s,27,17*s,22,gold);
            Stroke(22*s,19,30*s,13,gold,1);
            Diamond(A(23*s,-24),2.6f*scale,white);
            Diamond(A(44*s,-2),2.2f*scale,gold);
        }
        Diamond(A(0,-35),10*scale,pale,.61f);
        Diamond(A(0,-35),5*scale,new("1e8490"),.54f);
        Diamond(A(0,-22),3.7f*scale,gold);
        Diamond(A(0,23),6*scale,mint);
        Stroke(-21,15,21,15,pale,1);
        Stroke(-17,11,14,11,border,1);
        Stroke(0,30,0,45,gold,1.5f);
        Diamond(A(0,36),3.9f*scale,pale);
    }
    void Imprint()
    {
        DrawRect(new(0,0,1440,810),ink);
        if(Options.Has("--mark"))
        {
            Insignia(center,4.76f);return;
        }
        Insignia(center+new Vector2(0,-76),1.71f);
        LabelAt("Catallaxy",720,467,75,pale,true,1);
        LabelAt("T H E    W O R L D    W E    M A D E",720,541,17,gold,false,1);
        foreach(int s in new[]{-1,1})
        {
            Line(new(720+s*158,541),new(720+s*207,541),border);
            Diamond(new(720+s*158,541),3,gold);
        }
    }
}

internal partial class Playfield
{
    void ShowImprint()
    {
        ui.QueueRedraw();
        if(Clock==4)RenderingServer.FramePostDraw+=WriteImprint;
    }
    void WriteImprint()
    {
        RenderingServer.FramePostDraw-=WriteImprint;
        using var img=GetViewport().GetTexture().GetImage();
        int n=img.GetWidth(),h=img.GetHeight();
        var factor=h/810f;
        int w=Options.Has("--mark")?320:480;
        int v=Options.Has("--mark")?320:206;
        var box=new Rect2I(n/2-(int)(factor*w),h/2-(int)(factor*v),2*(int)(factor*w),2*(int)(factor*v));
        using var artwork=img.GetRegion(box);
        if(Options.Has("--mark"))artwork.Resize(256,256,Image.Interpolation.Lanczos);
        else artwork.Resize(800,344,Image.Interpolation.Lanczos);
        if(artwork.SavePng(Options.Value("--imprint"))!=Error.Ok){GetTree().Quit(1);return;}
        GD.Print($"INSIGNIA_OK {artwork.GetWidth()} {artwork.GetHeight()}");
        CloseGame();
    }
}
