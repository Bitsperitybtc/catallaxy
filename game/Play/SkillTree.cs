using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using Godot;
using static System.MathF;

namespace Catallaxy.Play;

// The window of a class with a character sheet. One page holds the skill
// tree, the other the six attributes. Both edit the same draft.
internal partial class Overlay
{
    const float TreeX=236,TreeY=230,StepX=158,StepY=96;
    const float CardW=146,CardH=84;
    Art[] allArts=>[..Enumerable.Range(0,Sheet.Count(page)).Select(i=>(Art)i)];
    static readonly Stat[] allStats=Enum.GetValues<Stat>();
    readonly Color moonlight=new("c9b6ff"),thread=new("a98bff");
    Art chosenArt=Art.Cut;
    int learnedAt=-1000;
    Art learnedArt;

    int ArtsLeft=>Sheet.ArtPoints(Study.Job)-Sheet.Spent(page);
    int StatsLeft=>Sheet.StatPoints(Study.Level)-Sheet.StatsSpent(page);

    ArtSpec Spec(Art art)=>Sheet.Spec(page,art);
    bool Elements=>Me.Kind==Kind.Thessa;
    Vector2 NodeAt(Art art)=>NodeAt(art,Me.Kind);
    internal static Vector2 NodeAt(Art art,Kind kind)
    {
        var spec=Sheet.Of(kind).Arts[(int)art];
        float column=spec.Column+(spec.Column>0 && kind==Kind.Thessa?1:2);
        return new(TreeX+StepX*column-14,TreeY+StepY*spec.Row);
    }

    string SheetBlocking()
    {
        if(!Study.CanSave(page))return "Die Punkte haben sich geändert. Öffne das Fenster erneut.";
        if(!Game.CanEdit)return "Nach dem Kampf kannst du deine Punkte verteilen.";
        if(Study.Student==null)return "";
        if(!Game.Linked)return "Verbindung zur Welt abwarten.";
        if(!Me.Alive || !Me.Action.Ready || Me.Stunned>Now || Game.Riding)return "Warte, bis du wieder handeln kannst.";
        return Province.Refuge(Me.At) || Sheet.Grows(Me.Build,page)?"":"Punkte zurücknehmen geht nur an einem Wegstein.";
    }

    void Train(Art art,int delta)
    {
        var next=Sheet.Learn(page,art,delta,Study.Level,Study.Job);
        // Holding Shift spends until the next stage of the technique.
        if(Input.IsKeyPressed(Key.Shift) && next is {} step)
            for(int i=0;i<9 && !Spec(art).Stages.Any(s=>s.Rank==step.Rank(art)) &&
                Sheet.Learn(step,art,delta,Study.Level,Study.Job) is {} more;i++)next=step=more;
        if(next is not {} kit)return;
        MarkDraft(kit);
        chosenArt=art;
        if(delta>0){learnedArt=art;learnedAt=Game.Clock;}
    }

    void SheetTabs()
    {
        LabelAt(Me.Kind+"   ·   "+Kit.Title,144,108,24,pale,true,0,330);
        void Tab(Leaf leaf,float x,string name,int free)
        {
            var r=new Rect2(x,84,178,49);
            bool on=leafTab==leaf,over=r.HasPoint(Cursor);
            if(on || over)Box(r.Grow(-2),on?slate:leather,on?gold:border,6,on?1.6f:1);
            LabelAt(name,x+(free>0?74:89),108,19,on?gold:over?white:muted,true,1,126);
            if(free>0)
            {
                float w=Length(free.ToString(),14)+14;
                Box(new(x+146-w/2,97,w,22),mint,mint,7,0);
                TextAt(free.ToString(),new(x+146,108),14,ink,false,1,40);
            }
            Register(r,()=>{leafTab=leaf;Game.LeafSound();});
        }
        Tab(Leaf.Skills,490,"Skills",ArtsLeft);
        Tab(Leaf.Status,676,"Status",StatsLeft);
        string rank=$"Base {Study.Level}   ·   Job {Study.Job}";
        LabelAt(versusBook?rank+"   ·   Wettkampf":Study.Student==null?rank+"   ·   Übungshof":rank,1142,108,17,gold,false,-1,270);
        Btn(1161,89,135,37,"Esc   Schließen",CloseBook,false,16);
        Line(new(139,144),new(1301,144),Fade(border,.57f),1);
    }

    void DrawSheet()
    {
        DrawRect(new Rect2(-20,-20,1480,850),Fade(ink,.64f));
        using var zoom=PanelZoom();
        Framed(new(112,65,1216,680));
        preview.Build=page;
        SheetTabs();
        if(leafTab==Leaf.Status)StatusPage();else TreePage();
        SheetFooter();
    }

    void SheetFooter()
    {
        string warning=SheetBlocking();
        bool allow=warning.Length==0,changed=page!=opened;
        string line=!allow && changed?warning:changed?"Entwurf. Erst mit Anwenden gilt er im Spiel.":
            leafTab==Leaf.Skills?ArtsLeft>0?"+ lernt den Skill. Mit Umschalt geht es bis zur nächsten Entwicklung.":"Alle Skillpunkte sind verteilt.":
            StatsLeft>0?"Hohe Werte kosten mehr Punkte. Umschalt vergibt zehn auf einmal.":"Alle Statuspunkte sind verteilt.";
        LabelAt(line,146,690,16,changed?allow?mint:rose:muted,false,0,430);
        Btn(590,666,122,44,"Rückgängig",UndoDraft,false,16,previous.Count==0);
        Btn(722,666,122,44,"Verwerfen",()=>MarkDraft(opened),false,16,!changed);
        Btn(854,666,150,44,"Empfehlung",()=>{
            MarkDraft(versusBook || Study.Student==null?Sheet.Veteran(Me.Kind):Sheet.Suggest(page,Study.Student!.Experience));
        },false,16);
        BookAction(new(1015,664,281,48),versusBook?"Für Wettkampf wählen":Study.Student==null?"Speichern und üben":"Anwenden",
            AcceptDraft,allow && (changed || Study.Student==null));
    }

    // Lines leave below the older node and always run through the gutters, so
    // that no line ever crosses a card.
    void Branch(Art from,Art to,int need)
    {
        var a=Spec(from);var b=Spec(to);
        bool met=page.Rank(from)>=need;
        Color c=met?Tone(from):new Color("3d4d63");
        float w=met?3:2;
        Vector2 p=NodeAt(from),q=NodeAt(to);
        List<Vector2> way=[];
        if(a.Row==b.Row)
        {
            float side=Sign(q.X-p.X);
            way.Add(p+new Vector2(side*CardW*.5f,0));way.Add(q-new Vector2(side*CardW*.5f,0));
        }
        else
        {
            bool Taken(int row)=>allArts.Any(x=>Spec(x).Column==b.Column && Spec(x).Row==row);
            float gutter=p.Y+StepY*.5f,x=q.X;
            way.Add(p+new Vector2(0,CardH*.5f));
            way.Add(new(p.X,gutter));
            for(int row=a.Row+1;row<b.Row;row++)if(Taken(row))x=q.X+Sign(p.X-q.X)*StepX*.5f;
            way.Add(new(x,gutter));
            if(x!=q.X){way.Add(new(x,q.Y-StepY*.5f));way.Add(new(q.X,q.Y-StepY*.5f));}
            way.Add(q-new Vector2(0,CardH*.5f));
        }
        for(int i=1;i<way.Count;i++)
            if(way[i].DistanceSquaredTo(way[i-1])>1)Line(way[i-1],way[i],c,w);
    }
    // What is still missing sits above the locked card.
    void NeedTag(Art to,Art from,int need)
    {
        var tag=NodeAt(to)-new Vector2(0,CardH*.5f+4);
        string text=Spec(from).Name+" "+need;
        float w=Length(text,12)+14;
        Box(new(tag.X-w/2,tag.Y-9,w,18),ink,Fade(gold,.7f),4);
        LabelAt(text,tag.X,tag.Y,12,gold,false,1,140);
    }

    void TreePage()
    {
        Box(new(133,153,646,501),new Color("0c1c2b"),new("2f4356"),9);
        KeyShelf();
        if(Elements)ElementColumns();
        for(int pass=0;pass<2;pass++)
        foreach(var art in allArts)
            foreach(var (need,rank) in Spec(art).Needs)
                if(page.Rank(need)>=rank==(pass==1))Branch(need,art,rank);
        foreach(var art in allArts)Node(art);
        foreach(var art in allArts)
            if(Spec(art).Needs.Where(n=>page.Rank(n.Art)<n.Rank).ToArray() is {Length:>0} open)NeedTag(art,open[0].Art,open[0].Rank);
        ArtPage(chosenArt);
        Carry();
    }

    void Node(Art art)
    {
        var spec=Spec(art);
        var c=NodeAt(art);
        var r=new Rect2(c-new Vector2(CardW,CardH)*.5f,new(CardW,CardH));
        int rank=page.Rank(art),before=opened.Rank(art);
        bool open=Sheet.Unlocked(page,art),over=r.HasPoint(Cursor),chosen=chosenArt==art;
        Register(r,()=>{chosenArt=art;Game.LeafSound();});
        var edge=chosen?gold:over?pale:rank==Sheet.MaxRank?gold:rank>0?Tone(art):new Color("3b4c60");
        Box(r,chosen?new("213650"):rank>0?new("182a42"):new("101f30"),edge,8,chosen?2.2f:1.1f);
        ArtTile(c+new Vector2(-41,-11),54,(int)art,edge,rank>0?1:open?.62f:.3f);
        float lit=(Game.Clock-learnedAt)/26f;
        if(learnedArt==art && lit is >=0 and <1)
        {
            DrawArc(c+new Vector2(-41,-11),30+24*lit,0,Tau,40,Fade(moonlight,1-lit),3*(1-lit)+.5f,true);
            for(int i=0;i<8;i++)
                Diamond(c+new Vector2(-41,-11)+Vector2.Up.Rotated(Tau*i/8)*(26+34*lit),5*(1-lit),pale);
        }
        LabelAt(rank.ToString(),c.X+13,c.Y-29,22,rank>before?mint:rank>0?white:muted,true,1);
        LabelAt("/ 10",c.X+29,c.Y-27,13,muted);
        var more=Sheet.Learn(page,art,1,Study.Level,Study.Job);
        var less=Sheet.Learn(page,art,-1,Study.Level,Study.Job);
        if(open)
        {
            Btn(c.X-4,c.Y-15,31,27,"−",()=>Train(art,-1),false,18,less==null);
            Btn(c.X+31,c.Y-15,37,27,"+",()=>Train(art,1),more!=null,20,more==null);
        }
        else LabelAt("Gesperrt",c.X+32,c.Y-2,13,muted,false,1,66);
        LabelAt(spec.Name,c.X,c.Y+25,14,rank>0?pale:muted,false,1,CardW-12);
        // Ten ticks. A stage where the technique changes is a diamond.
        for(int i=1;i<=Sheet.MaxRank;i++)
        {
            var at=new Vector2(c.X+(i-5.5f)*12.6f,c.Y+38);
            bool stage=spec.Stages.Any(s=>s.Rank==i),on=i<=rank;
            Color tone=on?i>before?mint:stage?gold:Tone(art):new Color("34475c");
            if(stage)Diamond(at,5,tone,1);
            else DrawRect(new(at-new Vector2(4,1.5f),new(8,3)),tone);
        }
        var slot=ArtNotes.Key(page,art);
        if(slot!=Slot.None)Binding(r.Position+new Vector2(13,8),Keys.Label((Button)slot),rank>0?white:muted,58);
    }

    void ArtPage(Art art)
    {
        const float x=804;const int w=478;
        var spec=Spec(art);
        int rank=page.Rank(art);
        Box(new(789,153,507,501),new("102534"),border,9,1.3f);
        ArtTile(new(x+31,190),58,(int)art,gold,rank>0?1:.6f);
        LabelAt(spec.Name,x+75,178,22,pale,true,0,270);
        string kind=spec.Passive?"Passiv":ArtNotes.Key(page,art) is var slot && slot!=Slot.None?Keys.Label((Button)slot):"Keine Taste belegt";
        LabelAt(kind+(rank==0?"   ·   Noch nicht gelernt":""),x+75,205,16,gold,false,0,270);
        LabelAt($"{rank}",x+437,186,34,rank==Sheet.MaxRank?gold:white,true,-1);
        LabelAt("/ 10",x+443,192,16,muted);
        var idea=Rows(spec.Idea,w,17);
        Prose(idea,x,238,17,white,21);

        // How the technique looks at each stage. The drawing follows the same
        // stages as the blade in the world.
        float y=250+idea.Length*21;
        int[] stages=[1,..spec.Stages.Select(s=>s.Rank)];
        float wide=(w-10*(stages.Length-1))/(float)stages.Length;
        for(int i=0;i<stages.Length;i++)
        {
            int at=stages[i];
            bool reached=rank>=at,current=reached && (i+1==stages.Length || rank<stages[i+1]);
            var r=new Rect2(x+i*(wide+10),y,wide,88);
            Box(r,reached?new("1c2c4c"):new("0c1a29"),current?gold:reached?Tone(art):new("33465a"),6,current?2:1);
            Emblem(art,at,r,reached);
            LabelAt("Lv "+at,r.Position.X+8,r.Position.Y+11,13,current?gold:reached?moonlight:muted);
        }
        y+=106;
        foreach(var (at,text) in spec.Stages)
        {
            bool on=rank>=at;
            if(on)TickMark(new(x+8,y),mint,.8f);else Diamond(new(x+8,y),4,new("4b5f75"));
            LabelAt($"Lv {at}",x+24,y,15,on?gold:muted);
            LabelAt(text,x+68,y,16,on?white:muted,false,0,w-68);
            y+=23;
        }
        y+=6;
        Line(new(x,y-9),new(x+w,y-9),Fade(border,.4f),1);
        var now=ArtNotes.Facts(Sim,preview,page.With(art,Math.Max(1,rank)),art);
        var next=rank is >0 and <Sheet.MaxRank?ArtNotes.Facts(Sim,preview,page.With(art,rank+1),art):now;
        preview.Build=page;
        bool compact=now.Count>4;
        for(int i=0;i<now.Count;i++)
        {
            float left=x+(compact?(i%2)*246:0),top=y+9+(compact?i/2:i)*23;
            float span=compact?232:w;
            LabelAt(now[i].Name,left,top,15,muted,false,0,compact?118:220);
            bool grows=next[i].Value!=now[i].Value;
            LabelAt(grows?$"{now[i].Value}  ›  {next[i].Value}":now[i].Value,left+span,top,15,grows?mint:white,false,-1,compact?122:230);
        }
        if(spec.Needs.Length>0 && !Sheet.Unlocked(page,art))
        {
            string needs=string.Join("   ·   ",spec.Needs.Where(n=>page.Rank(n.Art)<n.Rank).Select(n=>Spec(n.Art).Name+" Lv "+n.Rank));
            LabelAt("Benötigt   "+needs,x,630,16,gold,false,0,w);
            return;
        }
        if(!spec.Passive && rank>0)
            LabelAt(page.Key(art)==Slot.None?"Zieh das Symbol auf einen Platz unten":"Zieh das Symbol auf einen anderen Platz",x,634,15,muted,false,0,w);
    }

    // ------------------------------------------------ eight keys, by hand
    // An art is dragged from the tree onto a key. Two keys trade their arts,
    // dropping beside the shelf clears the key. Pressing a skill key while
    // the book is open lays the chosen art there.
    Art carried=Art.None;
    Vector2 grabbedAt;
    bool Carrying=>carried!=Art.None && Cursor.DistanceSquaredTo(grabbedAt)>64;
    static Rect2 KeyPlace(Slot slot)
    {
        int i=Array.IndexOf(eightKeys,slot);
        return new(262+i*62+(i>3?14:0),582,50,50);
    }
    internal static Vector2 KeyCenter(Slot slot)=>KeyPlace(slot).GetCenter();
    Slot KeyUnder(Vector2 p)
    {
        for(var slot=Slot.Q;slot<=Slot.S;slot++)if(KeyPlace(slot).Grow(6).HasPoint(p))return slot;
        return Slot.None;
    }
    internal void Grab(Vector2 pointer)
    {
        carried=Art.None;
        if(!Me.Build.Sheet || leafTab!=Leaf.Skills)return;
        grabbedAt=MenuPosition(pointer);
        if(KeyUnder(grabbedAt) is not Slot.None and var slot){carried=page.On(slot);return;}
        foreach(var art in allArts)
            if(!Spec(art).Passive && page.Rank(art)>0 && new Rect2(NodeAt(art)+new Vector2(-68,-38),new(54,54)).HasPoint(grabbedAt)){carried=art;return;}
    }
    internal void Drop(Vector2 pointer)
    {
        var art=carried;carried=Art.None;
        var at=MenuPosition(pointer);
        if(art==Art.None || at.DistanceSquaredTo(grabbedAt)<=64)return;
        var to=KeyUnder(at);var from=page.Key(art);
        if(to==from)return;
        if(to!=Slot.None)Lay(to,art);
        else if(KeyUnder(grabbedAt)!=Slot.None){MarkDraft(page.Clear(from));Game.LeafSound();}
    }
    internal bool LayKey(Slot slot)
    {
        if(!Me.Build.Sheet || leafTab!=Leaf.Skills || Spec(chosenArt).Passive || page.Rank(chosenArt)==0 || page.On(slot)==chosenArt)return false;
        Lay(slot,chosenArt);return true;
    }
    int laidAt=-1000;Slot laidOn;
    void Lay(Slot slot,Art art)
    {
        MarkDraft(page.Put(slot,art));chosenArt=art;laidAt=Game.Clock;laidOn=slot;Game.LeafSound();
    }
    void KeyShelf()
    {
        LabelAt("Leiste",146,600,17,pale,true,0,100);
        LabelAt("Symbole hierher",146,621,13,muted,false,0,112);
        foreach(var slot in eightKeys.AsSpan(0,8))
        {
            var key=slot;var r=KeyPlace(slot);var art=page.On(slot);
            bool over=r.Grow(6).HasPoint(Cursor),target=Carrying && over;
            float lit=laidOn==slot?1-Math.Clamp((Game.Clock-laidAt)/24f,0,1):0;
            Box(r.Grow(2),new Color("0a1623"),target?mint:Carrying?Fade(gold,.8f):art==Art.None?new Color("3b4c60"):Fade(Tone(art),.8f),7,target?3:1.4f);
            if(art!=Art.None)Painting(Me.Kind,(int)art,r,Carrying && carried==art?.35f:1);
            if(lit>0)Box(r.Grow(2+7*(1-lit)),Colors.Transparent,Fade(gold,lit),9,3);
            Binding(new(r.GetCenter().X,r.End.Y+4),Keys.Label((Button)slot),white,48);
            Register(r,()=>{if(page.On(key) is not Art.None and var known){chosenArt=known;Game.LeafSound();}});
        }
    }
    void Carry()
    {
        if(!Carrying || Pad.Panel!=Layer.Book)return;
        var p=Cursor;
        Box(new(p-new Vector2(29,24),new(58,58)),Fade(ink,.45f),Colors.Transparent,9,0);
        ArtTile(p,54,(int)carried,gold);
    }

    // Small top views of each technique. Ink, steel and one cold light.
    void Emblem(Art art,int rank,Rect2 box,bool lit)
    {
        var o=box.GetCenter()+new Vector2(0,5);
        float a=lit?1:.4f;
        Color line=Fade(new("9dbdf0"),a),hot=Fade(pale,a),dim=Fade(new("56698c"),a),foe=Fade(new("d43a4b"),a);
        Vector2 P(float x,float y)=>o+new Vector2(x,y);
        if(Elements){ElementEmblem(art,rank,o,a);return;}
        void Way(float x1,float y1,float x2,float y2,Color c,float w=2)=>Line(P(x1,y1),P(x2,y2),c,w);
        void Tip(float x,float y,float turn,Color c)
        {
            var d=Vector2.Right.Rotated(turn);var s=d.Orthogonal();
            DrawPrimitive([P(x,y)+d*7,P(x,y)-d*4+s*5,P(x,y)-d*4-s*5],[c],[],null);
        }
        void Wall(float x,float y1,float y2,int n)
        {
            for(int i=0;i<n;i++)
            {
                float y=Mathf.Lerp(y1,y2,(i+.5f)/n),h=Abs(y2-y1)/n*.62f;
                DrawPrimitive([P(x-5,y),P(x,y-h),P(x+5,y)],[Fade(new("26324d"),a)],[],null);
                DrawPrimitive([P(x-5,y),P(x,y+h),P(x+5,y)],[line],[],null);
            }
        }
        void Star(Vector2 p,float r,Color c){for(int i=0;i<4;i++){var d=Vector2.Right.Rotated(PI*i/4)*r;Line(p-d,p+d,c,1.8f);}}
        void Body(float x,float y,Color c){DrawCircle(P(x,y),5,c);DrawArc(P(x,y),8,0,Tau,18,Fade(c,c.A*.5f),1.2f,true);}
        void Crescent(float x,float y,float r,float full,Color c)
        {
            DrawCircle(P(x,y),r,c);
            if(full<1)DrawCircle(P(x+r*(.45f+full),y-r*.15f),r*.95f,Fade(new("101c30"),1));
        }
        switch(art)
        {
            case Art.Cut:
                Wall(6,-32,-22,2);
                Way(-34,16,6,-20,line,2.4f);Way(6,-20,32,8,hot,2.4f);
                if(rank>=4){Wall(34,6,18,2);Way(32,8,12,28,hot,2);}
                CurvedKnife(P(-28,12),10,-.6f,hot,1);
                if(rank>=7)Body(-6,-8,foe);
                if(rank>=10){Way(34,-24,-30,24,dim,1.6f);Tip(-30,24,2.5f,line);}
                break;
            case Art.Shade:
                Body(-26,8,hot);Body(24,-10,dim);
                Way(-18,5,14,-7,line,1.6f);Tip(15,-8,-.4f,line);
                Way(-26,2,-4,-28,hot,2);Way(24,-14,2,-30,dim,2);
                if(rank>=4)for(int i=0;i<2;i++)DrawArc(P(i==0?-26:24,i==0?8:-10),14,0,Tau,24,Fade(line,a*.7f),1.5f,true);
                if(rank>=7){DrawArc(P(-1,14),22,.4f,2.7f,20,line,2,true);Tip(-21,22,3.9f,line);}
                if(rank>=10)Way(24,-14,-2,-26,foe,2.6f);
                break;
            case Art.Hook:
                Wall(26,-32,28,6);
                Way(-34,18,20,-4,line,1.6f);Tip(21,-4,-.4f,hot);
                Way(20,-2,-8,-28,hot,2.6f);Tip(-10,-30,-2.3f,hot);
                if(rank>=4)DrawArc(P(20,-3),9,0,Tau,20,line,1.8f,true);
                if(rank>=7)Body(-10,8,foe);
                if(rank>=10){Way(-12,-30,-34,-10,line,1.6f);Tip(-35,-9,2.4f,line);}
                break;
            case Art.Rift:
                DrawArc(o,rank>=7?31:27,0,Tau,40,line,1.6f,true);
                Crescent(0,-2,17,1,hot);
                Way(-22,22,22,-24,foe,3);
                if(rank>=4)Way(-22,-24,22,22,foe,3);
                if(rank>=10)for(int i=0;i<6;i++){float q=Tau*i/6;Way(Cos(q)*27,Sin(q)*27,Cos(q)*35,Sin(q)*35,hot,2);}
                break;
            case Art.Dance:
                int hits=Battle.DanceHits(rank);
                for(int i=0;i<hits;i++)
                    DrawArc(P(-16,0),12+i*(26f/hits),-1.15f+(i%2)*.3f,1.15f-(i%2)*.3f,18,Fade(i==hits-1?hot:line,a*(.45f+.55f*i/hits)),i==hits-1?3.6f:2,true);
                break;
            case Art.Veil:
                for(int i=0;i<(rank>=7?6:4);i++)DrawCircle(P(-18+i*8,8+Sin(i*2.1f)*6),9,Fade(new("2c3a58"),a*.75f));
                Body(0,-2,Fade(hot,a*.45f));
                if(rank>=4)DrawArc(P(0,-2),15,0,Tau,24,line,1.6f,true);
                if(rank>=7)Body(26,-12,dim);
                if(rank>=10){Way(4,-2,34,16,foe,3);Tip(35,17,.5f,foe);}
                break;
            case Art.Dark:
                DrawCircle(o,24+rank*.6f,Fade(new("05080f"),a));DrawArc(o,24+rank*.6f,0,Tau,40,line,2.2f,true);
                Body(-8,2,hot);Body(10,-6,foe);
                if(rank>=4)for(int i=0;i<3;i++)Way(-30+i*3,8+i*6,-18+i*3,6+i*6,line,1.8f);
                if(rank>=7)DrawArc(P(10,-6),12,0,Tau,20,Fade(foe,a*.7f),1.6f,true);
                if(rank>=10)CurvedKnife(P(-2,19),9,-.6f,hot,1);
                break;
            case Art.Parry:
                Body(-14,8,hot);DrawArc(P(-14,8),19,-1.2f,.8f,20,hot,3.4f,true);
                Way(34,-20,10,0,foe,3);Tip(8,2,2.45f,foe);
                if(rank>=4)Star(P(6,2),9,line);
                if(rank>=7)DrawArc(P(6,0),30,-2.3f,-.4f,20,line,2,true);
                if(rank>=10)for(int i=0;i<4;i++)Diamond(P(-24+i*16,28),4,hot,1);
                break;
            case Art.Steal:
                Body(20,-8,foe);Body(-22,10,hot);
                DrawArc(P(20,-8),14,0,Tau,24,new Color(aqua,a),2.4f,true);
                Way(12,-4,-10,6,new Color(aqua,a),2.6f);Tip(-12,7,2.7f,new Color(aqua,a));
                if(rank>=4)Diamond(P(-22,-12),5,Fade(manaBlue,a),1);
                if(rank>=7)DrawArc(P(20,-8),21,-PI/2,2.4f,24,line,2,true);
                if(rank>=10){Body(30,16,foe);Body(4,-26,foe);}
                break;
            case Art.Venom:
                var toxic=Fade(new Color("8be05a"),a);
                CurvedKnife(P(-14,-2),19,-.55f,toxic,1);
                for(int i=0;i<(rank>=4?5:3);i++)DrawCircle(P(8+i%3*10,-14+i*8),4+i%2,toxic);
                if(rank>=7){Body(28,14,foe);Way(12,6,24,12,toxic,2);}
                if(rank>=10)Crescent(26,-20,8,.7f,hot);
                break;
            case Art.Twin:
                Crescent(-24,0,8,.1f,line);Crescent(-3,0,9,.55f,line);Crescent(22,0,12,1,hot);
                if(rank>=5)Way(10,14,34,-14,foe,2.4f);
                if(rank>=10)DrawArc(P(22,0),17,0,Tau,24,hot,1.4f,true);
                break;
            case Art.Edge:
                CurvedKnife(P(0,2),17+rank*.9f,-.55f,rank>=5?hot:line,1);
                if(rank>=5)DrawArc(P(0,2),25+rank*.5f,-1.9f,.6f,24,line,1+rank*.2f,true);
                if(rank>=10)Way(-30,22,30,-22,foe,1.8f);
                break;
            case Art.Thread:
                int souls=rank>=10?10:rank>=5?7:4;
                for(int i=0;i<souls;i++)
                {
                    float q=Tau*i/souls-PI/2;
                    Diamond(P(Cos(q)*24,Sin(q)*24),4,i%2==0?hot:line,1);
                }
                CurvedKnife(P(0,1),12,-.55f,foe,1);
                break;
            case Art.Paws:
                for(int i=0;i<(rank>=10?4:rank>=5?3:2);i++)Tip(-22+i*15,10-i*8,-.5f,Fade(hot,a*(.4f+.2f*i)));
                Way(-32,24,30,-10,line,1.6f);
                break;
        }
    }

    void StatusPage()
    {
        Box(new(133,153,646,501),new Color("0c1c2b"),new("2f4356"),9);
        int free=StatsLeft;
        LabelAt("Status",153,178,21,pale,true);
        LabelAt(free==1?"1 Punkt frei":free+" Punkte frei",760,178,17,free>0?mint:muted,false,-1);
        Color[] tones=[new("ff8f6b"),new("8be08f"),new("ffc868"),new("b79cff"),new("74d2f5"),new("ffe27a")];
        for(int i=0;i<allStats.Length;i++)
        {
            var stat=allStats[i];
            var spec=Sheet.Of(page).Stats[i];
            int value=page.Value(stat),old=opened.Value(stat),price=Sheet.Price(value);
            float y=201+i*74;
            Box(new(145,y,622,68),new("14283a"),new("30475b"),6);
            LabelAt(spec.Short,161,y+22,21,tones[i],true);
            LabelAt(spec.Name,224,y+22,16,pale,false,0,120);
            Prose(Rows(spec.Gives,384,14),161,y+43,14,muted,16);
            var bar=new Rect2(346,y+18,156,7);
            Meter(bar,value/99f,tones[i]);
            if(old!=value)DrawRect(new(bar.Position+new Vector2(bar.Size.X*old/99f-1,-3),new(2,13)),white);
            LabelAt(value.ToString(),574,y+27,27,value!=old?mint:white,true,1);
            int amount=Input.IsKeyPressed(Key.Shift)?10:1;
            var less=Sheet.Raise(page,stat,-amount,Study.Level,Study.Job);
            var more=Sheet.Raise(page,stat,amount,Study.Level,Study.Job);
            Btn(616,y+10,36,34,"−",()=>MarkDraft(less!.Value),false,20,less==null);
            Btn(660,y+10,94,34,price==0?"Voll":$"+   {price} P",()=>MarkDraft(more!.Value),more!=null,17,more==null);
            LabelAt(old!=value?$"vorher {old}":"",574,y+53,13,muted,false,1);
        }
        const float x=804,w=478;
        Box(new(789,153,507,501),new("102534"),border,9,1.3f);
        var d=Study.Student;
        LabelAt(d?.Name??Me.Kind.ToString(),x,178,21,pale,true,0,260);
        LabelAt(d==null?"Volle Ausbildung":$"{d.Experience} EP",x+w,178,16,muted,false,-1);
        void Level(float y,string name,int level,float part,Color c)
        {
            LabelAt(name,x,y,15,muted);LabelAt(level.ToString(),x+76,y,18,white,true,-1);
            Meter(new(x+92,y-4,w-92,8),part,c);
        }
        Level(205,"Base",Study.Level,d==null?1:Sheet.BaseProgress(d.Experience),aqua);
        Level(228,"Job",Study.Job,d==null?1:Sheet.JobProgress(d.Experience),gold);
        preview.Build=opened;
        var before=ArtNotes.Status(preview);
        preview.Build=page;
        var after=ArtNotes.Status(preview);
        for(int i=0;i<after.Length;i++)
        {
            float y=264+i*32.4f;
            if(i%2==0)Box(new(x-6,y-16,w+12,32),new("142c3d"),Colors.Transparent,4,0);
            bool changed=after[i].Value!=before[i].Value;
            LabelAt(after[i].Name,x+2,y,17,gold,true);
            LabelAt(changed?$"{before[i].Value}  ›  {after[i].Value}":after[i].Value,x+204,y,17,changed?mint:white,false,-1,140);
            LabelAt(after[i].Meaning,x+220,y,14,muted,false,0,w-222);
        }
    }
}
