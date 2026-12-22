using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
namespace Catallaxy.Play;

internal partial class Overlay
{
    // One painting per ability, shared by every layout and loadout. The
    // four-pixel bleed stays outside the crop even on the smallest HUD.
    static readonly Lazy<ImageTexture> paintings=new(()=>{
        using var img=Image.LoadFromFile("res://emblem/Arts.png");
        if(img==null || img.GetSize()!=new Vector2I(Columns*120,1080))
            throw new InvalidOperationException("Fähigkeitsbilder fehlen · emblem/Arts.png");
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    });

    const int Columns=19,Services=16,Plain=99;
    internal static int ArtId(Slot slot,Loadout sheet)=>slot switch
    {
        Slot.Dodge when sheet.Sheet=>sheet.A==1?Plain:(int)Art.Paws,
        >=Slot.Q and <=Slot.S when sheet.Sheet=>(int)sheet.On(slot),
        >=Slot.Q and <=Slot.R=>(int)slot-1,
        Slot.D or Slot.F=>4+sheet.Technique(slot),
        Slot.Dodge=>10,
        _=>throw new ArgumentOutOfRangeException(nameof(slot))
    };

    static readonly Vector2[] cutTile=[
        new(.11f,0),new(.89f,0),new(1,.11f),new(1,.89f),
        new(.89f,1),new(.11f,1),new(0,.89f),new(0,.11f)];
    static readonly Color[] pigment=[Colors.White];
    static readonly Vector2[][] sources=Coordinates();
    static Vector2[][] Coordinates()
    {
        var uv=new Vector2[Columns*Catalog.Available][];
        for(int i=0;i<uv.Length;i++)
        {
            var origin=new Vector2(i%Columns*120+4,i/Columns*120+4);
            uv[i]=Array.ConvertAll(cutTile,p=>(origin+p*112)/new Vector2(Columns*120,1080));
        }
        return uv;
    }
    readonly Vector2[] tile=new Vector2[8];
    void Painting(Kind kind,int column,Rect2 r,float brightness=1)
    {
        if(column==Plain){kind=Kind.Iven;column=10;}
        for(int j=0;j<tile.Length;j++)tile[j]=r.Position+cutTile[j]*r.Size;
        DrawPolygon(tile,brightness>=1?pigment:[new Color(brightness,brightness,brightness)],sources[Columns*(int)kind+column],paintings.Value);
    }

    void ArtTile(Vector2 p,float side,int column,Color frame,float brightness=1)
    {
        Rect2 slot=new(p-Vector2.One*(side*.5f),Vector2.One*side);
        Box(slot.Grow(1),ink,frame,side*.11f,1.3f);
        Painting(Me.Kind,column,slot,brightness);
    }

    void Binding(Vector2 p,string label,Color foreground,float space=54)
    {
        if(label.Length==0)return;
        float width=Math.Clamp(Length(label,15)+12,23,space);
        Box(new Rect2(p-new Vector2(width*.5f,10),new(width,19)),Fade(ink,.98f),new("526572"),4,1);
        TextAt(label,p,15,foreground,false,1,width-6);
    }

    // Sweep clockwise as the ability returns. Keep the key and the last
    // fraction of a second readable on both hot and cold paintings.
    void Cooling(Rect2 r,Vector2 p,int ticks,int total)
    {
        float left=Math.Clamp(ticks/(float)Max(1,total),0,1);
        Box(r.Grow(-1),Fade(ink,.37f),ink,6,0);
        const float radius=21;
        if(left>.002f && left<.998f)
        {
            int steps=Math.Max(1,(int)Ceiling(36*left));
            var arc=new Vector2[steps+2];
            arc[0]=p;
            for(int j=0;j<=steps;j++)arc[j+1]=p+Vector2.Up.Rotated(-Tau*left*j/steps)*radius;
            DrawColoredPolygon(arc,Fade(ink,.84f));
            DrawArc(p,radius,-PI*.5f-Tau*left,-PI*.5f,steps+1,Fade(pale,.78f),1.6f,true);
        }
        else if(left>=.998f)DrawCircle(p,radius,Fade(ink,.84f));
        float duration=ticks>180?Ceiling(ticks/60f):Ceiling(ticks/6f)/10f;
        TextAt(duration.ToString(ticks>180?"0":"0.0"),p,20,white,false,1,44,true);
    }
}
