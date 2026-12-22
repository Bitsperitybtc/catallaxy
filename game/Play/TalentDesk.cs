using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Catallaxy.World;
using static System.MathF;
namespace Catallaxy.Play;

internal partial class Playfield
{
    internal void LeafSound(bool applied=false)
    {
        if(!Muted && Config.Sound>0)audio.Play(applied?Cue.RuneRise:Cue.Pin,(applied?.31f:.22f)*Config.Sound);
    }
}

internal partial class Overlay
{
    enum Leaf { Talents, Techniques, History, Skills, Status }
    Leaf leafTab;
    Loadout page,opened;
    readonly List<Loadout> previous=[];
    bool versusBook;
    int selectedBranch,selectedRank,selectedArt,confirmMask;
    int remarkedAt,hoverBegan,hoveredKey;
    bool idlePointer;
    string remark="";
    Unit preview=null!;
    StudyPlan Study=>new(versusBook?null:Game.View?.You.Data,versusBook);
    int Budget=>Study.Budget;
    Hero Kit=>Me.Kit!;

    public void Book(bool versus=false)
    {
        if(Game.Room?.Duel!=null){Game.Note("Im freien Training kannst du Talente wählen.");return;}
        versusBook=versus;
        Game.Open(Layer.Book);
        // A stationary pointer can be over a key when the page arrives.
        // Wait for entry before covering a path with a description.
        buttons.Clear();hoveredKey=-1;idlePointer=true;
        leafTab=Catalog.Sheeted(Me.Kind)?Leaf.Skills:Leaf.Talents;page=opened=versus?Fair(Versus):Me.Build;
        previous.Clear();confirmMask=0;remark="";
        preview=new Unit(-1,Me.Kind,Me.Side,default,page);
        SelectPath(FieldNotes.Dominant(page));selectedArt=page.First;
    }
    // The arena choice of a class with a sheet is never a talent page.
    Loadout Fair(Loadout kit)=>Catalog.Sheeted(Me.Kind)?Sheet.Normal(Me.Kind,kit):kit;
    void SelectPath(int path)
    {
        selectedBranch=path;selectedRank=Math.Clamp(page[path]+1,1,4);
    }
    public void CloseBook()
    {
        buttons.Clear();
        if(confirmMask!=0){confirmMask=0;return;}
        Game.Open(versusBook?Layer.War:Layer.Game);
    }

    void MarkDraft(Loadout next,string note="")
    {
        if(!Study.Fits(next))return;
        if(page!=next)
        {
            if(previous.Count==64)previous.RemoveAt(0);
            previous.Add(page);page=next;
            Game.LeafSound();
        }
        remark=note;remarkedAt=Game.Clock;confirmMask=0;
    }
    void Recall(Loadout target)
    {
        MarkDraft(target);SelectPath(FieldNotes.Dominant(page));selectedArt=page.First;
    }
    void UndoDraft()
    {
        if(previous.Count==0)return;
        page=previous[^1];previous.RemoveAt(previous.Count-1);
        selectedArt=page.First;remark="";
        Game.LeafSound();
    }

    string Blocking()
    {
        if(Catalog.Sheeted(Me.Kind))return SheetBlocking();
        if(Budget==0)return "Mit Stufe 2 erhältst du einen Talentpunkt und wählst dein erstes Technikpaar.";
        if(versusBook && page.Points<7)return "Für den Wettkampf alle sieben Talentpunkte verteilen.";
        if(!Study.CanSave(page))return "Die Auswahl hat sich geändert. Öffne das Buch erneut.";
        if(!Game.CanEdit)return "Nach dem Kampf kannst du deine Wahl übernehmen.";
        if(Study.Student!=null)
        {
            if(!Game.Linked)return "Verbindung zur Welt abwarten.";
            if(!Province.Refuge(Me.At))return "Zum Lernen musst du bei einem Wegstein stehen.";
            if(!Me.Alive || !Me.Action.Ready || Me.Stunned>Now || Game.Riding)return "Warte, bis du wieder handeln kannst.";
        }
        return "";
    }

    void AcceptDraft()
    {
        if(Blocking()!=""){confirmMask=0;return;}
        int fresh=page.Sheet?0:Study.NewArts(page);
        if(fresh!=0 && confirmMask!=fresh)
        {
            confirmMask=fresh;Game.LeafSound();return;
        }
        confirmMask=0;
        if(versusBook)
        {
            Versus=page;Game.Open(Layer.War);Game.LeafSound(true);return;
        }
        if(Study.Student!=null)
        {
            Game.Send(new(Verb.Build,Build:page));return;
        }
        // Never reinterpret an in-flight command as the new second technique.
        // Restart only the current training exercise with the chosen page.
        if(Game.Room is not {} room)return;
        Config.Custom[Me.Kind]=page;
        bool saved=Config.Save();
        Game.Train(Me.Kind,room.Mode,page);
        Game.Open(Layer.Game);Game.LeafSound(true);
        Game.Note(saved?FieldNotes.Summary(Me.Kind,page):Config.Warning);
    }

    string FreshNames(int mask)
    {
        string Name(int id)=>Kit.Skills[4+id].Name;
        bool first=(mask&(1<<page.First))!=0,second=(mask&(1<<page.Second))!=0;
        return first && second?Name(page.First)+" und "+Name(page.Second):first?Name(page.First):Name(page.Second);
    }

    void Commitment()
    {
        buttons.Clear();
        DrawRect(new Rect2(-170,-120,1780,1070),Fade(ink,.78f));
        Framed(new(353,244,734,322));
        LabelAt("Dauerhaft lernen?",720,290,28,pale,true,1);
        int[] news=new[]{(int)page.First,(int)page.Second}.Where(i=>(confirmMask&(1<<i))!=0).ToArray();
        for(int i=0;i<news.Length;i++)
        {
            int id=news[i];float x=news.Length==1?570:401+331*i;
            ArtTile(new(x+26,358),51,id+4,gold);
            LabelAt(Kit.Skills[id+4].Name,x+69,357,20,gold,true,0,241);
        }
        string message=news.Length==1?"Diese Technik bleibt gelernt.":"Beide Techniken bleiben gelernt.";
        int slots=Study.Free-news.Length;
        string room=slots==0?(Study.Known|confirmMask)==63?"Damit kennst du alle sechs Techniken.":"Mit der nächsten Stufe wird ein weiterer Lernplatz frei.":
            slots==1?"Du kannst danach noch eine Technik lernen.":$"Du kannst danach noch {slots} Techniken lernen.";
        LabelAt(message+" "+room,720,421,17,white,false,1,656);
        LabelAt("Talentpunkte und belegte Tasten kannst du am Wegstein jederzeit ändern.",720,453,17,muted,false,1,655);
        Btn(396,487,264,46,"Zurück zur Auswahl",()=>confirmMask=0,false,18);
        BookAction(new(678,487,366,46),"Lernen und anwenden",AcceptDraft,true);
    }
    void BookAction(Rect2 r,string text,Action act,bool enabled)
    {
        bool over=r.HasPoint(Cursor) && enabled;
        Color face=over?new("ffe7a7"):gold;
        Box(r,enabled?face:slate,enabled?pale:border,8,1.5f);
        if(enabled)
        {
            Register(r,act);
            Box(r.Grow(-4),Colors.Transparent,Fade(border,.68f),5);
        }
        LabelAt(text,r.GetCenter().X,r.GetCenter().Y,18,enabled?ink:muted,false,1,r.Size.X-22);
    }

    void DrawBook()
    {
        if(Catalog.Sheeted(Me.Kind)){DrawSheet();return;}
        DrawRect(new Rect2(-20,-20,1480,850),Fade(ink,.64f));
        using var zoom=PanelZoom();
        Framed(new(112,65,1216,680));
        if(confirmMask!=0 && (Study.NewArts(page)!=confirmMask || Blocking().Length!=0))confirmMask=0;
        preview.Build=page;
        TitleBar();
        switch(leafTab)
        {
            case Leaf.Talents:TalentPaths();break;
            case Leaf.Techniques:TechniqueCase();break;
            case Leaf.History:Remembered();break;
        }
        FinishPage();
        PlannedKeys();
        if(confirmMask!=0)Commitment();
    }

    void TitleBar()
    {
        LabelAt(Me.Kind+"   ·   "+Kit.Title,144,108,24,pale,true,0,332);
        void Tab(Leaf target,int x,int w,string name)
        {
            bool on=leafTab==target;
            var box=new Rect2(x,83,w,50);
            bool over=box.HasPoint(Cursor);
            if(on || over)Box(box.Grow(-2),on?slate:leather,on?border:slate,6);
            LabelAt(name,x+w*.5f,108,18,on?gold:over?white:muted,false,1,w-18);
            Register(box,()=>{leafTab=target;remark="";Game.LeafSound();});
        }
        Tab(Leaf.Talents,655,156,"Talente");
        Tab(Leaf.Techniques,814,164,"Techniken");
        if(Study.Student!=null)Tab(Leaf.History,981,166,"Gemerkt");
        Btn(1161,89,135,37,"Esc   Schließen",CloseBook,false,16);
        Line(new(139,144),new(1301,144),Fade(border,.57f),1);
        string info=leafTab switch
        {
            Leaf.Talents=>Budget==0?"Vorschau ab Stufe 2. Die Übungen nutzen deine vier Grundfähigkeiten.":
                "Klicke auf ein Talent für den Vergleich. Mit + und − verteilst du Punkte.",
            Leaf.Techniques=>Study.FirstPair?"Die ersten zwei Techniken lernst du als Paar. Wähle eine Taste aus.":
                "Wähle eine Technik für die Erklärung. Klicke auf eine Taste, um sie zu belegen.",
            _=>"Diese Verteilungen hast du bereits gespielt. Wähle eine als Ausgangspunkt."
        };
        if(leafTab==Leaf.Techniques && Keys.Variant==Layout.Reference)
            info="Im Vier-Tasten-Vergleich bleiben beide Plätze gesperrt. Wähle A oder B in den Optionen.";
        LabelAt(info,145,170,18,white,false,0,807);
        string scope=versusBook?"Wettkampf":Study.Student is {} d?"Stufe "+d.Level:"Übungshof";
        int left=Budget-page.Points;
        string how=left>0?(left==1?"1 Punkt frei":$"{left} Punkte frei"):(Budget==1?"1 Punkt":$"{Budget} Punkte");
        LabelAt(scope+"    ·    "+how,1296,170,18,left>0?mint:gold,false,-1,325);
    }

    void FinishPage()
    {
        int fresh=Study.NewArts(page);
        string warning=Blocking();
        bool allow=warning.Length==0;
        bool changed=page!=opened || fresh!=0;
        string status=warning.Length>0?warning:fresh!=0?"Dauerhaft lernen   ·   "+FreshNames(fresh):
            remark!="" && Game.Clock-remarkedAt<310?remark:
            !changed?"Aktuelle Wahl   ·   "+FieldNotes.Summary(Me.Kind,page):
            versusBook?"Diese Auswahl gilt nur im Wettkampf.":
            Study.Student!=null?"Am Wegstein kannst du Talentpunkte und gelernte Techniken jederzeit neu verteilen.":
            "Beim Anwenden startet die Übung mit dieser Auswahl neu.";
        if(!changed && Study.Student!=null && Study.Free>0 && fresh==0 && allow)
            status=Study.Free==1?"Unter Techniken kannst du eine weitere Technik lernen.":$"Unter Techniken kannst du {Study.Free} weitere Techniken lernen.";
        LabelAt(status,146,634,17,allow?fresh!=0?gold:muted:Budget==0?gold:rose,false,0,1147);
        Btn(144,662,155,48,"Verwerfen",CloseBook,false,17);
        Btn(311,662,164,48,"Rückgängig",UndoDraft,false,17,previous.Count==0);
        Btn(486,662,171,48,"Zurücksetzen",()=>Recall(opened),false,17,page==opened);
        string name=versusBook?"Für Wettkampf wählen":Study.Student==null?"Speichern und üben":
            fresh!=0?"Auswahl prüfen":Budget==0?"Ab Stufe 2":"Anwenden";
        BookAction(new(1015,662,281,48),name,AcceptDraft,allow && (changed || Study.Student==null));
        if(!changed && Study.Student!=null && Budget>0)
            LabelAt("Bereits aktiv",984,686,16,muted,false,-1);
        else if(changed)LabelAt("Entwurf   ·   "+FieldNotes.Style(Me.Kind,page),984,686,17,mint,false,-1,304);
    }
}
