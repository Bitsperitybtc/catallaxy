using Godot;
using static System.Math;
namespace Catallaxy;

// Tiny palette drawing surface for original, nearest-filtered sprite frames.
internal sealed class Pixels(int w,int h)
{
    readonly byte[] rgba = new byte[4*w*h];
    internal void Dot(int x,int y,Color c)
    {
        if((uint)x>=w || (uint)y>=h)return;
        int n=(y*w+x)*4;
        rgba[n]=(byte)c.R8;rgba[n+1]=(byte)c.G8;rgba[n+2]=(byte)c.B8;rgba[n+3]=(byte)c.A8;
    }

    internal void Oval(int x,int y,int rx,int ry,Color c)
    {
        for(int j=-ry;j<=ry;j++)
        {
            int r=(int)Round(rx*Sqrt(1-j*j/(double)(ry*ry+.5)));
            for(int i=-r;i<=r;i++)Dot(x+i,y+j,c);
        }
    }

    internal void Line(int x,int y,int x2,int y2,Color c,int r=0)
    {
        int n=Max(1,Max(Abs(x-x2),Abs(y-y2)));
        for(int i=0;i<=n;i++)
        {
            int u=x+(x2-x)*i/n,v=y+(y2-y)*i/n;
            if(r==0) Dot(u,v,c); else Oval(u,v,r,r,c);
        }
    }

    internal void Outline(Color c)
    {
        var old=(byte[])rgba.Clone();
        for(int y=1;y<h-1;y++)
        for(int x=1;x<w-1;x++)
        {
            int n=(y*w+x)*4+3;
            if(old[n]==0 && (old[n-4]|old[n+4]|old[n-4*w]|old[n+4*w])!=0)Dot(x,y,c);
        }
    }

    internal ImageTexture Texture()
    {
        using var img=Image.CreateFromData(w,h,false,Image.Format.Rgba8,rgba);
        return ImageTexture.CreateFromImage(img);
    }

    internal static Sprite3D Place(Node3D world,Texture2D texture,float unit,Vector3 foot)
    {
        var sprite=new Sprite3D {
            Texture=texture, PixelSize=unit, Offset=new(0,texture.GetHeight()/2f),
            Rotation=new(-Clearing.Pitch,0,0), Position=foot,
            TextureFilter=BaseMaterial3D.TextureFilterEnum.Nearest,
            AlphaCut=SpriteBase3D.AlphaCutMode.Discard,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        };
        world.AddChild(sprite);
        return sprite;
    }

    static ImageTexture? shade;
    // One soft disc under every foot. Never dispose of it: all share it.
    internal static ImageTexture Shade()=>shade??=Disc();
    static ImageTexture Disc()
    {
        var p=new Pixels(64,64);
        for(int i=31;i>=1;i--)p.Oval(32,32,i,i,new Color(.07f,.13f,.19f,.58f*(1-i*i/1024f)));
        return p.Texture();
    }
    internal static void Shadow(Node3D world,Texture2D texture,Vector3 foot,float radius)
    {
        var s=Place(world,texture,radius/32,foot+Vector3.Up*.018f);
        s.Offset=Vector2.Zero;
        s.Rotation=new(-Mathf.Pi/2,0,0);
        s.AlphaCut=SpriteBase3D.AlphaCutMode.Disabled;
        s.Scale=new(1,.76f,1);
    }
}
