using System;
using static System.MathF;
using Godot;
using Catallaxy.World;
namespace Catallaxy.Play;

internal partial class Overlay
{
    // Menus and screen-space HUD groups have their own transforms. Objects
    // drawn on the battlefield must continue to coincide with their hitboxes.
    Vector2 offset;
    float factor=1;
    readonly struct UiFrame : IDisposable
    {
        readonly Overlay canvas;
        readonly Vector2 oldOffset;
        readonly float oldFactor;
        internal UiFrame(Overlay owner,Vector2 origin,float scale)
        {
            canvas=owner;oldOffset=owner.offset;oldFactor=owner.factor;
            owner.TransformUi(oldOffset+oldFactor*origin,oldFactor*scale);
        }
        public void Dispose()=>canvas.TransformUi(oldOffset,oldFactor);
    }
    void TransformUi(Vector2 at,float scale)
    {
        if(offset==at && scale==factor)return;
        offset=at;factor=scale;
        DrawSetTransform(at,0,new(scale,scale));
    }
    UiFrame PanelZoom()=>Dock(center);
    UiFrame Dock(Vector2 anchor)=>new(this,anchor*(1-Config.Interface),Config.Interface);
    UiFrame PlaceAt(Vector2 position,float scale)=>new(this,position,scale);
    Vector2 Local(Vector2 raw)=>(raw-offset)/factor;
    Vector2 MenuPosition(Vector2 raw)=>center+(raw-center)/Config.Interface;
    internal Vector2 MapPixel(Vector2 raw)=>center+(raw-center)*Config.Interface;
    Rect2 Bounds(Rect2 area)=>new(offset+area.Position*factor,area.Size*factor);
    void Register(Rect2 area,Action action)=>buttons.Add((Bounds(area),action));
    void Shield(Rect2 area)=>Register(area,IgnoreClick);
    static void IgnoreClick(){}

    float InfoHeight=>Min(650,Floor(790-104*Config.Scale-27));
    int statusCount;
    void StatusLine(string text,Color color)
    {
        using var dock=Dock(new(1411,22));
        float y=131+statusCount++*27;
        float width=Min(355,Length(text,16)+26);
        Box(new Rect2(1411-width,y-12,width,24),Fade(ink,.85f),ink,4,0);
        LabelAt(text,1398,y,16,color,false,-1,width-21);
    }

    internal bool OverUi(Vector2 point)
    {
        for(int i=buttons.Count-1;i>=0;i--)
            if(buttons[i].area.HasPoint(point))return true;
        return false;
    }
}
