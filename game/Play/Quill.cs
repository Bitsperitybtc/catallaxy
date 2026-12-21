using System;
using System.Collections.Generic;
using Godot;
using Catallaxy.World;
using Cursor=Godot.Input.CursorShape;
namespace Catallaxy.Play;

// Drawn once at the window's pixel density. The window system then moves the
// cursor independently of both the rendering rate and the 60 Hz simulation.
internal sealed class Quill : IDisposable
{
    internal enum Mark { Walk,Attack,Assist,Aim,Menu }
    static readonly Cursor[] shapes=[Cursor.Arrow,Cursor.Drag,Cursor.CanDrop,Cursor.Cross,Cursor.PointingHand];
    readonly Dictionary<Mark,ImageTexture> faces=[];
    int density;
    int current=-1;
    public int Pixels=>density;
    static Vector2 Hotspot(Mark mark)=>mark==Mark.Aim?new(24,24):new(3,3);
    static string Drawing(Mark mark)
    {
        const string ink="#061320",ice="#bdf5ff",sun="#ffca54",pearl="#fffadf",flame="#ff6546",green="#4bffd6";
        string Edge(string outline,string color,float width=2.8f)=>FormattableString.Invariant(
            $"<path stroke-linejoin='round' stroke-linecap='round' stroke='{ink}' stroke-width='{width}' fill='{color}' d='{outline}'/>");
        string Face(string path,string color)=>$"<path fill='{color}' d='{path}'/>";
        string body;
        if(mark==Mark.Aim)
        {
            body=$"<circle cx='24' cy='24' r='14' stroke='{ink}' stroke-width='5.5' fill='none'/>"+
                $"<circle cx='24' cy='24' r='14' stroke='{ice}' stroke-width='2.3' fill='none'/>";
            for(int i=0;i<4;i++)
                body+=$"<g transform='rotate({i*90} 24 24)'>"+Edge("M21 3 L27 3 L27 10 L24 16 L21 10Z",pearl,2.4f)+
                    Face("M23 4H26V10L24 13Z",sun)+"</g>";
            body+=Edge("M24 21L27 24L24 27L21 24Z",pearl,2);
        }
        else if(mark==Mark.Attack)
        {
            body=Edge("M3 3L17 7L34 24L39 20L44 24L35 33L43 41L39 45L31 37L24 44L20 40L25 33L7 17Z",flame,3.8f)+
                Face("M4 4L16 8L33 25L29 29Z",pearl)+Face("M5 6L29 29L26 32L8 16Z","#ff9f3c")+
                Face("M7 8L29 29L27 31Z","#c42838")+
                Edge("M20 38L38 20L44 22L39 29L29 39L22 44Z",sun,2.8f)+
                Face("M23 38L39 22L41 23L24 40Z",pearl)+Edge("M32 25L38 32L32 39L25 32Z","#ff4336",2.4f)+
                Face("M28 31L32 27L35 31Z",pearl);
        }
        else
        {
            bool link=mark==Mark.Menu;
            body=Edge("M3 3L40 20L25 25L20 40Z",pearl,4)+
                Face("M5 5L36 20L22 21L19 34Z",link?ice:sun)+
                Face("M6 6L22 21L19 34Z",link?"#3088bc":"#e58126")+
                Face("M7 6L37 19L22 19Z",pearl)+
                Edge("M18 18L32 22L39 35L34 40L22 32Z",link?ice:sun,2.9f)+
                Face("M20 20L31 24L37 35Z",pearl)+
                Edge("M29 22L37 30L29 38L21 30Z",link?sun:ice,2.7f)+
                Face("M23 30H35L29 36Z",link?"#c56716":"#217e9b")+
                Face("M25 29L29 24L29 29Z","#ffffff");
            if(mark==Mark.Assist)
                body+=Edge("M27 18H36V26H44V36H36V44H27V36H19V26H27Z",green,3.4f)+
                    Face("M29 20H34V28H42V30H29Z",pearl);
        }
        return "<svg xmlns='http://www.w3.org/2000/svg' width='48' height='48' viewBox='0 0 48 48'>"+body+"</svg>";
    }

    internal void Set(Mark mark,int size)
    {
        if(density!=size)
        {
            density=size;
            current=-1;
            foreach(var face in Enum.GetValues<Mark>())
            {
                using var im=new Image();
                if(im.LoadSvgFromString(Drawing(face),size/48f)!=Error.Ok)continue;
                var tex=ImageTexture.CreateFromImage(im);
                var tip=(Hotspot(face)*(size/48f)).Round();
                Input.SetCustomMouseCursor(tex,shapes[(int)face],tip);
                if(faces.Remove(face,out var old))old.Dispose();
                faces.Add(face,tex);
            }
        }
        if(current==(int)mark)return;
        current=(int)mark;
        Input.SetDefaultCursorShape(shapes[current]);
    }
    public void Dispose()
    {
        if(density==0)return;
        Input.SetDefaultCursorShape(Cursor.Arrow);
        foreach(var shape in shapes)Input.SetCustomMouseCursor(null,shape);
        foreach(var tex in faces.Values)tex.Dispose();
        faces.Clear();
        density=0;
    }
}

internal partial class Playfield
{
    readonly Quill quill=new();
    internal int CursorSize=>Config.CursorPixels!=0?Config.CursorPixels:
        Math.Clamp(2*(int)MathF.Round(GetWindow().Size.Y/40f),44,68);
    internal void ResizeCursor()
    {
        Config.CursorPixels=Config.CursorPixels switch {0=>38,38=>48,48=>60,60=>74,_=>0};
    }
    Quill.Mark PointerShape()
    {
        if(AtDoor || Pad.Panel is not (Layer.Game or Layer.Placement) || OnlineMode && !Linked)
            return ui.OverUi(Pointer)?Quill.Mark.Menu:Quill.Mark.Walk;
        if(Pad.Panel==Layer.Placement || Pad.Aiming!=Slot.None)return Quill.Mark.Aim;
        if(ui.AssistTarget(Pointer)!=null)return Quill.Mark.Assist;
        if(ui.OverUi(Pointer))return Quill.Mark.Menu;
        if(!Demo && Sim!=null && Hero!=null && Sim.At(Focus) is Unit u && u.Alive)
            return Sim.Enemies(Hero,u)?Quill.Mark.Attack:Quill.Mark.Assist;
        return Quill.Mark.Walk;
    }
    public override void _Process(double delta)
    {
        DisplayMotion();
        meter?.OnProcess();
        if(stopping>0 || !nativePointer)return;
        quill.Set(PointerShape(),CursorSize);
    }
    bool nativePointer;
}
