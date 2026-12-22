using System;
using Catallaxy.World;
using Godot;
namespace Catallaxy.Play;

internal partial class Overlay
{
    internal Loadout StudySheet=>page;
    internal bool ReadingRank(int path,int depth)=>leafTab==Leaf.Talents && selectedBranch==path && selectedRank==depth;
    internal bool ReadingArt(int id)=>leafTab==Leaf.Techniques && selectedArt==id;
    internal void StudyDraft(Loadout kit)=>Recall(kit);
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
        // --hero X --single checks one class, so that eight can run at once.
        bool single=Options.Has("--single");
        int turn=(Clock-1)/steps,n=turn+(single?(int)Options.Hero:0),t=(Clock-1)%steps;
        if(turn==(single?1:Catalog.Available))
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
        if(Catalog.Sheeted((Kind)n)){InspectSheet((Kind)n,t,Click,Tap,Need,At);Present(false);return;}
        if(t is >=1 and <=30)Need(Pad.Panel==Layer.Book && Hero.Build==first && !Hero.Input.HasAction,"draft is isolated");
        switch(t)
        {
            case 0:
                Train((Kind)n,Exercise.Free,first);Tap(Key.B);break;
            case 1:
                Need(ui.StudySheet==first,"start");break;
            case 2:ui.StudyDraft(last);break;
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
            case 37:ui.StudyDraft(last);break;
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

    // Every node, every attribute and every button of the sheet, through the
    // same mouse events a player sends.
    void InspectSheet(Kind kind,int t,Action<float,float> click,Action<Key> tap,Action<bool,string> need,Func<float,float,Vector2> at)
    {
        var start=Sheet.Suggest(Sheet.Novice(kind),600);
        Loadout Page()=>ui.StudySheet;
        void Drag(Vector2 from,Vector2 to)
        {
            var a=at(from.X,from.Y);var b=at(to.X,to.Y);
            void Press(Vector2 p,bool down)
            {
                using var ev=new InputEventMouseButton{Position=p,ButtonIndex=MouseButton.Left,Pressed=down};
                GetViewport().PushInput(ev,true);
            }
            PointerAt(a);Press(a,true);PointerAt(b);Press(b,false);
        }
        switch(t)
        {
            case 0:Train(kind,Exercise.Free,start);tap(Key.B);break;
            case 1:need(Pad.Panel==Layer.Book && Page()==start,"sheet opens");Snap("Skills");break;
            case >=2 and <=17:
                if(t-2>=Sheet.Count(start))break;
                var node=Overlay.NodeAt((Art)(t-2),kind);
                click(node.X-50,node.Y+25);need(Page()==start,"node only selects");
                if(t is 3 or 5 or 6 or 12 or 16)Snap("Skill-"+(t-2));
                break;
            case 20:
                var plus=Overlay.NodeAt(Art.Cut,kind);click(plus.X+49,plus.Y-2);
                need(Page()==start.With(Art.Cut,start.Rank(Art.Cut)+1),"plus");break;
            case 22:Snap("Gelernt");break;
            case 24:
                var minus=Overlay.NodeAt(Art.Cut,kind);click(minus.X+11,minus.Y-2);need(Page()==start,"minus");break;
            case 26:click(651,688);need(Page()!=start,"undo");break;
            case 28:click(783,688);need(Page()==start,"restore");break;
            case 30:click(765,108);break;
            case 32:Snap("Status");click(707,228);need(Page()==start.With(Stat.Str,start.Value(Stat.Str)+1),"raise strength");break;
            case 34:Snap("Status-Entwurf");click(634,228);need(Page()==start,"lower strength");break;
            case 36:click(579,108);break;
            case 38:
                click(929,688);need(Page()==Sheet.Veteran(kind),"recommendation");break;
            case 40:Snap("Meister");need(Hero.Build==start,"draft is isolated");click(1155,688);break;
            case 42:need(Pad.Panel==Layer.Game && Hero.Build==Sheet.Veteran(kind) && Config.Custom[kind]==Sheet.Veteran(kind),"save");tap(Key.B);break;
            case 44:tap(Key.Escape);break;
            case 46:need(Pad.Panel==Layer.Game,"close");break;
            // Drag the second technique onto the last key, then back over the first.
            case 50:tap(Key.B);break;
            case 52:Drag(Overlay.NodeAt(Art.Shade,kind)+new Vector2(-45,-12),Overlay.KeyCenter(Slot.S));break;
            case 53:need(Page().On(Slot.S)==Art.Shade,"drag from the tree");Snap("Ziehen");break;
            case 55:Drag(Overlay.KeyCenter(Slot.S),Overlay.KeyCenter(Slot.Q));break;
            case 56:need(Page().On(Slot.Q)==Art.Shade,"drag between keys");break;
            case 58:tap(Key.Escape);break;
            case 113:GD.Print($"BOOK_REVIEWED {Hero.Kind} arts={Sheet.Count(start)} stats={Sheet.Stats}");break;
        }
    }
}
