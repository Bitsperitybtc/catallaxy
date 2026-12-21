using System;
using Catallaxy.World;
using Godot;
namespace Catallaxy.Play;

// All routes use the same scenes as the original shortcuts. The choice of
// hero and profile belongs to the player even when an exercise lends a role.
internal readonly record struct LessonEntry(string Title,string Goal,Kind Icon,int Column,string[] Flags);

internal partial class Playfield
{
    internal const int Rows=6;
    internal bool ChoosingLesson;
    internal int FocusLesson=-1;
    internal int ActiveLesson=>Options.Number("--lesson-id",-1);
    internal LessonEntry Lesson(int id)
    {
        Kind chosen=Hero.Kind;
        return id switch
        {
            0=>new("Freier Übungshof","Talente wählen, Ziele angreifen und Verbündete stärken.",chosen,0,["--train"]),
            1 when CombatLesson.Supports(chosen)=>new("Meisterprobe mit "+chosen,chosen switch{
                Kind.Kael=>"Abfangen, umlenken und den Gegenwurf treffen.",
                Kind.Sera=>"Den richtigen Schlag treffen und Kael retten.",
                Kind.Liora=>"Im Sprung den perfekten Schuss lösen.",
                _=>"Runen verbinden und am Landepunkt brechen."
            },chosen,3,["--train","--master"]),
            1=>new("Meisterprobe mit Kael","Vier Aufgaben zur Parade und zum Gegenwurf.",Kind.Kael,3,
                ["--train","--master","--hero","Kael"]),
            2=>new("Duell mit Rücksprung","Gegner wählen und die letzten drei Sekunden neu spielen.",chosen,2,["--train","--spar"]),
            3=>new("Treffen und ausweichen","Nach dem Treffer sofort laufen. Schaffst du drei in Folge?",chosen,10,["--train","--footwork"]),
            4=>new("Bewegliche Ziele","Laufwege lesen und dem Ziel einen Schritt voraus sein.",chosen,1,["--train","--hunt"]),
            5=>new("Gegenwehr mit Liora","Mit dem Nadelpfeil den Zauber im Ansatz unterbrechen.",Kind.Liora,9,
                ["--train","--signature","--aim"]),
            6=>new("Kaels Parade","Zehn Stöße im richtigen Augenblick abwehren.",Kind.Kael,1,["--train","--guard"]),
            7=>new("Konter und Stoß","Mit Kael parieren, kontern und den Gegner verfolgen.",Kind.Kael,4,["--train","--chain"]),
            8=>new("Am Westtor","Zwischen acht Zaubern den sicheren Boden erkennen.",Kind.Iven,2,
                ["--country","--breach","--read"]),
            9=>new("Über die Schlucht","Kaels Geleit annehmen und den Kettensteg benutzen.",Kind.Kael,13,
                ["--country","--catwalk"]),
            10=>new("Abendchor","Mit Sera am Wasser singen und gemeinsam heilen.",Kind.Sera,12,
                ["--country","--choir","--sing"]),
            11=>new("Rundgang durch Brückenhain","Kamerafahrt mit Liora über den Markt. 22 Sekunden.",Kind.Liora,11,
                ["--country","--sights","--hero","Liora","--season","0","--stroll","--postcard"]),
            _=>throw new ArgumentOutOfRangeException(nameof(id))
        };
    }

    internal void ShowLessons()
    {
        if(stopping!=0)return;
        if(AtDoor)JourneyChoice=2;
        Pad.Clear();dragging=false;draggingGround=false;chasing=false;Destination=null;
        if(FocusLesson<0)FocusLesson=Math.Max(0,ActiveLesson);
        ChoosingLesson=true;
        ui.Reset();ui.QueueRedraw();
        if(Options.Has("--door-log"))GD.Print($"LESSONS_OPEN {Hero.Kind} current={FocusLesson} slot={SlotName}");
    }
    internal void DismissLessons()
    {
        ChoosingLesson=false;
        ui.Reset();ui.QueueRedraw();
    }
    internal void ChooseLesson(int index)
    {
        if(!ChoosingLesson || stopping!=0)return;
        var lesson=Lesson(index);
        if(AtDoor)SaveChoice();
        int slot=AtDoor?ProfileSlot:Options.Number("--return-slot");
        Options.MenuScene(["--chosen","--profile",SlotName,"--return-slot",slot.ToString(),
            "--journey-choice","2","--lesson-id",index.ToString(),"--return-kind",Hero.Kind.ToString(),
            ..lesson.Flags,"--hero",Hero.Kind.ToString()]);
        SwitchScene();
    }
    internal void FinishLesson()
    {
        if(ActiveLesson>=0 && BackAvailable)ReturnFromGame();
        else CloseGame();
    }
    void LessonKey(InputEvent evt)
    {
        if(evt is InputEventMouseMotion m)
        {
            Pointer=m.Position;
            int at=ui.LessonAt(Pointer);
            if(at>=0)FocusLesson=at;
            ui.QueueRedraw();return;
        }
        if(evt is InputEventMouseButton{Pressed:true} press)
        {
            Pointer=press.Position;
            if(press.ButtonIndex==MouseButton.Left)ui.Click(Pointer);
            else if(press.ButtonIndex==MouseButton.Right)DismissLessons();
            return;
        }
        if(evt is not InputEventKey{Pressed:true,Echo:false} k)return;
        int n=Math.Max(0,FocusLesson),column=n/Rows;
        switch(k.Keycode)
        {
            case Key.Escape:DismissLessons();return;
            case Key.Left:case Key.Right:case Key.Tab:FocusLesson=(1-column)*Rows+n%Rows;break;
            case Key.Up:FocusLesson=column*Rows+(n+Rows-1)%Rows;break;
            case Key.Down:FocusLesson=column*Rows+(n+1)%Rows;break;
            case Key.Enter:case Key.KpEnter:ChooseLesson(n);return;
            default:return;
        }
        ui.QueueRedraw();
    }
}
internal partial class Overlay
{
    static Rect2 LessonBox(int index)=>new(155+575*(index/Playfield.Rows),
        193+80*(index%Playfield.Rows),554,72);
    internal int LessonAt(Vector2 p)
    {
        p=MenuPosition(p);
        for(int i=0;i<Playfield.Rows*2;i++)
            if(LessonBox(i).HasPoint(p))return i;
        return -1;
    }
    void Lessons()
    {
        DrawRect(new Rect2(-20,-20,1480,850),Fade(ink,.64f));
        using var zoom=PanelZoom();
        Framed(new(121,69,1198,672));
        LabelAt("Übungen",157,113,31,pale,true);
        LabelAt("Hier kannst du alles ausprobieren. Dein Abenteuer bleibt gespeichert.",381,114,17,muted,false,0,710);
        Btn(1113,91,170,44,"Esc    Zurück",Game.DismissLessons,false,17);
        Line(new(153,146),new(1287,146),Fade(border,.68f));
        LabelAt("Kampf mit "+Me.Kind,157,170,19,gold,true);
        LabelAt("Gegenwehr und Zusammenspiel",732,170,19,gold,true);
        for(int i=0;i<Playfield.Rows*2;i++)
        {
            int id=i;
            var lesson=Game.Lesson(i);
            var area=LessonBox(i);
            bool on=Game.FocusLesson==i;
            var face=on?new Color("244751"):i%2==0?new Color("132939"):new Color("102330");
            var edge=on?gold:new Color("3b5361");
            Box(area,face,edge,6,on?2:1);
            float x=area.Position.X,y=area.Position.Y;
            var tile=new Rect2(x+10,y+10,52,52);
            Box(tile.Grow(1),ink,on?gold:border,5);
            Painting(lesson.Icon,lesson.Column,tile,on?1:.86f);
            LabelAt(lesson.Title,x+78,y+23,19,on?pale:white,true,0,443);
            LabelAt(lesson.Goal,x+78,y+49,16,on?white:muted,false,0,448);
            if(on)
            {
                var point=new Vector2(x+536,y+36);
                Diamond(point,6,gold);
                Diamond(point,3,ink);
            }
            Register(area,()=>Game.ChooseLesson(id));
        }
        LabelAt("Pfeile   Auswählen       Enter   Starten       Esc   Zurück",720,701,17,muted,false,1,985);
    }
}
