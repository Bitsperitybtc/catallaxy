using System;
using Catallaxy.World;
using Godot;
namespace Catallaxy.Play;

internal partial class Overlay
{
    internal Loadout StudySheet=>page;
    internal bool ReadingRank(int path,int depth)=>leafTab==Leaf.Talents && selectedBranch==path && selectedRank==depth;
    internal bool ReadingArt(int id)=>leafTab==Leaf.Techniques && selectedArt==id;
    internal int InkChecks;
    void CheckInk(string section,bool fits)
    {
        if(!Options.Has("--book-check"))return;
        if(!fits)
        {
            GD.PushError($"INK_FAIL {Me.Kind} {leafTab} {section}");
            GetTree().Quit(1);
        }
        InkChecks++;
    }
}

internal partial class Playfield
{
    int studyTests;
    void InspectBook()
    {
        const int steps=114;
        int n=(Clock-1)/steps,t=(Clock-1)%steps;
        if(n==Catalog.Available)
        {
            GD.Print($"BOOK_INPUT_OK checks={studyTests} copy={ui.InkChecks} classes={n} nodes={n*12} techniques={n*6}");
            CloseGame();return;
        }
        Vector2 At(float x,float y)=>new(720+Config.Interface*(x-720),405+Config.Interface*(y-405));
        void Click(float x,float y)
        {
            foreach(bool down in new[]{true,false})
            {
                using var tap=new InputEventMouseButton{Position=At(x,y),ButtonIndex=MouseButton.Left,Pressed=down};
                GetViewport().PushInput(tap,true);
            }
        }
        void Tap(Key k)
        {
            foreach(bool down in new[]{true,false})
            {
                using var tap=new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=down};
                GetViewport().PushInput(tap,true);
            }
        }
        void Need(bool condition,string status)
        {
            if(condition){studyTests++;return;}
            GD.PushError($"BOOK_INPUT_FAIL {Hero.Kind} {status} step={t} page={ui.StudySheet} active={Hero.Build} panel={Pad.Panel}");
            GetTree().Quit(1);
        }
        var first=Loadout.Template(0);
        var last=Loadout.Template(2);
        PointerAt(At(1340,130));
        if(t is >=1 and <=30)Need(Pad.Panel==Layer.Book && Hero.Build==first && !Hero.Input.HasAction,"draft is isolated");
        switch(t)
        {
            case 0:
                Train((Kind)n,Exercise.Free,first);Tap(Key.B);break;
            case 1:
                Need(ui.StudySheet==first,"start");Snap("Wege");break;
            case 2:Click(1090,351);break;
            case 3:Need(ui.StudySheet==last,"select path");Snap("Auswahl");break;
            case 4:Click(716,109);break;
            case >=5 and <=16:
                int id=t-5;
                Click(287+248*(id/4),278+69*(id%4));
                Need(ui.ReadingRank(id/4,1+id%4) && ui.StudySheet==last,"inspect "+id);
                if(id%4==3 && (n<4 || id==11))Snap("Pfad-"+(1+id/4));
                break;
            case 17:
                Click(1063,478);
                Need(ui.StudySheet==last.Spend(2,-1),"return capstone");break;
            case 18:Click(359,216);Need(ui.StudySheet==last.Spend(2,-1).Spend(0,1),"spend");break;
            case 19:Click(387,681);Need(ui.StudySheet==last.Spend(2,-1),"undo");break;
            case 20:Click(577,681);Need(ui.StudySheet==first,"restore");break;
            case 21:Click(383,681);Need(ui.StudySheet==last.Spend(2,-1),"undo restore");break;
            case 22:Click(856,216);Need(ui.StudySheet==last,"regain");break;
            case 23:Click(889,106);break;
            case >=24 and <=29:
                int j=t-24;
                Click(183+372*(j%2),228+111*(j/2));
                Need(ui.ReadingArt(j) && ui.StudySheet==last,"inspect art "+j);
                if(j==3 || j==5 && n<4)Snap("Techniken-"+(j+1));
                break;
            case 30:Click(310,261);break;
            case 31:
                Need(ui.StudySheet==last with {First=0},"replace one");Click(1105,479);break;
            case 32:
                Need(ui.StudySheet==last with {First=5,Second=0},"swap only by explicit control");Snap("Tausch");break;
            case 33:Click(664,484);Need(ui.StudySheet==last with {First=5,Second=0},"occupied slot inert");break;
            case 34:Tap(Key.Q);Tap(Key.F1);Tap(Key.T);Tap(Key.C);break;
            case 35:Need(Pad.Panel==Layer.Book && (int)Hero.Kind==n && Hero.Build==first && Room!.Commands.Count==0,"no leakage");Tap(Key.Escape);break;
            case 36:Need(Pad.Panel==Layer.Game && Hero.Build==first,"cancel");Tap(Key.B);break;
            case 37:Click(1070,365);break;
            case 38:Click(1187,683);break;
            case 39:Need(Pad.Panel==Layer.Game && Hero.Build==last && Config.Custom[Hero.Kind]==last,"save");Tap(Key.B);break;
            case >=40 and <=105:
                PointerAt(At(240+194*((t-40)/11),575));
                if(t==83 && n<4)Snap("Vorschau");
                break;
            case 106:Click(1180,578);break;
            case 107:Need(ui.ReadingArt(last.Second),"quick inspect second");PointerAt(At(255,221));break;
            case 108:Click(243,578);break;
            case 109:Need(Pad.Panel==Layer.Book && ui.StudySheet==last,"inspect first");Tap(Key.B);break;
            case 110:Need(Pad.Panel==Layer.Game,"close on binding");break;
            case 111:Train((Kind)n,Exercise.Free);Need(Hero.Build==last,"persistent practice page");break;
            case 113:GD.Print($"BOOK_REVIEWED {Hero.Kind} nodes=12 techniques=6");break;
        }
        Present(false);
    }
}
