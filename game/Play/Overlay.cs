using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay : Control
{
    internal Playfield Game=null!;
    internal Battle Sim=>Game.Sim;
    Unit Me=>Game.Hero;
    Controls Pad=>Game.Pad;
    Keymap Keys=>Pad.Keys;
    Preferences Config=>Game.Config;
    Vector2 Cursor=>Local(Game.Pointer);
    int Now=>Sim.Now;
    readonly SystemFont serif=new(){FontNames=["DejaVu Serif","Georgia","serif"],FontWeight=700};
    readonly SystemFont sans=new(){FontNames=["Lato","DejaVu Sans"],FontWeight=700};
    readonly Color ink=new("091827"),leather=new("142837"),slate=new("233d47"),border=new("8d7652"),
        gold=new("f5ce79"),pale=new("fff0cb"),white=new("faf8ed"),muted=new("bdd0cf"),mint=new("60f3c6"),
        aqua=new("72dffa"),rose=new("ff8466"),berry=new("d77394"),cold=new("818ede");
    static readonly Vector2 center=new(720,405);
    internal string ProfileName=>(Keys.Profile==Profile.Wasd?"WASD":"Maus")+"   ·   "+(Keys.Variant switch {
        Layout.Shift=>"B   Umschalt",Layout.Reference=>"Referenz",_=>"A   Direkt"});
    static Color Fade(Color c,float a)=>new(c,Math.Clamp(a,0,1));
    float Length(string s,int size,bool title=false)=>(title?serif:sans).GetStringSize(s,fontSize:size).X;

    void TextAt(string line,Vector2 p,int size,Color color,bool title=false,int align=0,float max=0,bool shade=false)
    {
        if(line.Length==0)return;
        var font=title?serif:sans;
        if(max>0)
        {
            float width=Length(line,size,title);
            if(width>max)size=Math.Max(11,(int)(size*max/width));
        }
        if(align!=0)p.X-=Length(line,size,title)*(align<0?1:.5f);
        p.Y+=size*.342f;p=p.Round();
        if(shade)DrawStringOutline(font,p+Vector2.Down,line,HorizontalAlignment.Left,-1,size,4,Fade(new Color("08121b"),color.A*.86f));
        DrawString(font,p,line,HorizontalAlignment.Left,-1,size,color);
    }
    void LabelAt(string text,float x,float y,int size,Color c,bool title=false,int align=0,float max=0)=>
        TextAt(text,new(x,y),size,c,title,align,max);

    void Line(Vector2 a,Vector2 b,Color c,float width=1.5f)=>DrawLine(a,b,c,width,true);
    void Diamond(Vector2 p,float r,Color tint,float wide=.76f)
    {
        var screen=offset+p*factor;
        if(r<.49f || screen.X< -r || screen.X>1440+r || screen.Y< -r || screen.Y>810+r)return;
        DrawPrimitive([p+Vector2.Up*r,p+Vector2.Right*(r*wide),p+Vector2.Down*r,p+Vector2.Left*(r*wide)],[tint],[],null);
    }
    void Box(Rect2 rect,Color fill,Color edge,float cut=7,float stroke=1)
    {
        Vector2 a=rect.Position,b=rect.End;
        float c=Min(cut,Min(rect.Size.X,rect.Size.Y)*.49f);
        Vector2[] path=[new(a.X+c,a.Y),new(b.X-c,a.Y),new(b.X,a.Y+c),new(b.X,b.Y-c),
            new(b.X-c,b.Y),new(a.X+c,b.Y),new(a.X,b.Y-c),new(a.X,a.Y+c),new(a.X+c,a.Y)];
        DrawColoredPolygon(path[..^1],fill);
        if(stroke>0)DrawPolyline(path,edge,stroke,true);
    }
    void Framed(Rect2 panel)
    {
        Box(new(panel.Position+new Vector2(1,5),panel.Size),Fade(ink,.52f),ink,14);
        Box(panel,Fade(ink,.965f),border,14,2);
        Box(panel.Grow(-5),Colors.Transparent,Fade(gold,.28f),11);
        foreach(var p in new[]{panel.Position+new Vector2(10,10),panel.End-new Vector2(10,10),
            panel.Position+new Vector2(panel.Size.X-10,10),panel.End-new Vector2(panel.Size.X-10,10)})
            Diamond(p,3,gold);
    }
    void Meter(Rect2 r,float ratio,Color c)
    {
        DrawRect(r.Grow(2),new Color("07131f"));
        r.Size*=new Vector2(Math.Clamp(ratio,0,1),1);
        DrawRect(r,c);
        DrawRect(new(r.Position,new(r.Size.X,r.Size.Y*.3f)),Fade(white,.28f));
    }

    readonly List<(Rect2 area,Action call)> buttons=[];
    bool Btn(float x,float y,float w,float h,string txt,Action click,bool on=false,int font=16,bool off=false)
    {
        var rect=new Rect2(x,y,w,h);
        bool over=rect.HasPoint(Cursor) && !off;
        Box(rect,off?leather:over?new("37535b"):on?new("22444e"):new("172c39"),
            off?Fade(muted,.2f):over?pale:on?gold:new("49636a"),5,on?1.7f:1);
        LabelAt(txt,x+w/2,y+h/2,font,off?Fade(muted,.62f):on?gold:over?white:muted,false,1,w-10);
        if(!off)Register(rect,click);
        else Shield(rect);
        return over;
    }
    bool clicked;
    internal Slot HoverSlot=>combatHover;
    public bool Click(Vector2 p)
    {
        // Keep the hit areas until the next draw. A second press on a stale
        // button must not place a service or send an attack into the ground.
        if(clicked)return OverUi(p) || Pad.Panel!=Layer.Game;
        for(int i=buttons.Count-1;i>=0;i--)
            if(buttons[i].area.HasPoint(p)){clicked=true;buttons[i].call();return true;}
        if(Pad.Panel==Layer.Placement){Game.Place();return true;}
        if(Pad.Panel==Layer.Wheel)
        {
            int index=Segment(MenuPosition(p));
            if(index>=0)Game.PickService(index);else Game.Open(Layer.Game);
            return true;
        }
        return Pad.Panel!=Layer.Game;
    }
    Skill? hint;
    public void Reset(){lastWords.Clear();movingWords.Clear();targets.Clear();clicked=false;buttons.Clear();hint=null;travelHover=-1;combatHover=Slot.None;}

    public override void _Draw()
    {
        Ground?.Begin(Config.Reduced);
        clicked=false;buttons.Clear();hint=null;travelHover=-1;combatHover=Slot.None;
        if(Game.ChoosingLesson){Lessons();return;}
        if(Game.AtDoor){if(Options.Has("--imprint"))Imprint();else FrontPage();return;}
        if(Game.Connecting!="")
        {
            if(!Game.RetryAllowed){ArrivalPage();return;}
            using var zoom=PanelZoom();
            Framed(new(315,304,810,202));
            LabelAt("Verbindung",720,342,21,gold,true,1,748);
            LabelAt(Game.Connecting,720,385,18,pale,false,1,736);
            Btn(402,426,308,46,"Enter    Erneut verbinden",Game.ConnectWorld,true);
            Btn(730,426,308,46,Game.BackAvailable?"Esc    Zur Auswahl":"Esc    Beenden",Game.ReturnFromGame);
            return;
        }
        if(Pad.Panel==Layer.Book){DrawBook();return;}
        if(Pad.Panel==Layer.Game && Game.Riding){Ride(Game.View!.People.Whale!);return;}
        SkyWeather();
        Steam();
        if(Game.Postcard)return;
        if(!Game.InMatch && Game.View is { } scene)
        {
            ServiceEffects(scene);
            if(Pad.Panel==Layer.Game)OnTheRoad(scene);
        }
        if(Game.InMatch && Game.View?.People.Arena is {Fort:{} keep} war)Stations(keep,war);
        Battlefield();
        OrdersOnGround();ShowThresholds();
        if(Game.study==null || !Options.Has("--hunt-film") || Game.Clock>=121)Tags();
        ElementHints();ImpactWords();NightWords();ElementWords();
        if(Game.TrialPage){DrillPanel();return;}
        if(Game.Room!=null)PracticeHUD();
        if(Game.Replay!=null)FilmStrip(Game.Replay);
        if(Game.Example!=null)ExampleHud(Game.Example);
        if(Game.study is Observation obs)
        {
            Box(new(24,22,295,72),Fade(ink,.91f),border);
            Diamond(new(42,40),4,gold);
            LabelAt(obs.Subject.Name,55,43,21,pale,true);
            LabelAt(obs.Stage,41,73,16,muted);
        }
        if(Game.Singing){Rehearsal(Game.View!);return;}
        if(Game.study!=null && Options.Has("--hunt-film"))return;
        AbilityRow();
        if(Game.View!=null)WorldHUD(Game.View);
        if(Pad.Panel==Layer.Wheel)Wheel();
        if(Pad.Panel==Layer.Placement)
        {
            var service=Me.Kit!.Travel[Game.WorldSlot];
            V goal=Game.Aim;
            if(Game.OnlineMode && Me.Kind==Kind.Nyra)
            {
                goal=Battle.Limit(Me.At,goal,14);
                Disc(goal,8.8f,lilac,.04f);
                Disc(Me.At,14,Fade(lilac,.41f),0);
            }
            string hint=service.Name;
            if(Game.OnlineMode && Me.Kind==Kind.Fenna)
            {
                float radius=Game.WorldSlot==1?13:19;
                Disc(Me.At,radius,Fade(laurel,.67f),0);
                hint+=Game.WorldSlot==1?"   ·   Normales Tier":"   ·   Ruhendes Tier";
                Disc(goal,1.24f,laurel,.07f);
            }
            if(Game.OnlineMode && Me.Kind==Kind.Tamo)
            {
                var fork=Province.NextFork(Me.At,goal);
                hint+=fork==null?"   ·   Kein Abzweig":(fork.Value.X<Me.At.X?"   ·   West":"   ·   Ost")+
                    $"   ·   {V.Distance(Me.At,fork.Value):0} m";
                if(fork.HasValue)Line(Point(Me.At),Point(Battle.Limit(Me.At,fork.Value,11)),copper,2.4f);
            }
            var point=Game.Screen(goal);
            DrawArc(point,17,0,Tau,30,gold,2,true);
            if(Game.Room?.Mode==Exercise.Guard)
                TextAt(hint+" gewählt   ·   Du kannst weiter parieren",new(720,607),19,gold,true,1,669,true);
            else TextAt(hint+"   ·   Linksklick oder Esc",new(Math.Clamp(point.X,189,1251),point.Y<174?point.Y+42:point.Y-37),17,pale,true,1,370,true);
        }
        if(Pad.Panel==Layer.Menu){buttons.Clear();Settings();}
        if(Pad.Panel==Layer.Game && hint==null && travelHover<0)ActionReply();
        if(Pad.Panel==Layer.Game && hint!=null)Tooltip(hint);
        if(Pad.Panel==Layer.Game && travelHover>=0)ServiceTip(travelHover);
        if(Game.Until>Now && !SameLakeHint())
        {
            float w=Min(895,Length(Game.Message,17)+45);
            float y=Pad.Panel==Layer.Game || Game.Room?.Mode==Exercise.Guard && Pad.Panel is Layer.Placement or Layer.Wheel?112:12;
            Box(new(720-w/2,y,w,37),Fade(ink,.95f),gold);
            LabelAt(Game.Message,720,y+18,17,pale,false,1,w-18);
        }
    }

    void PracticeHUD()
    {
        var room=Game.Room!;
        if(room.Course is CombatLesson lesson){CourseHud(lesson);return;}
        if(room.Duel is PracticeDuel bout){DuelHud(bout);return;}
        string mode=room.Mode switch {Exercise.Guard=>"Paraden",Exercise.Hunt=>"Bewegte Ziele",Exercise.Chain=>"Konter und Stoß",_=>"Übungshof"};
        using(Dock(new(24,22)))
        {
            Box(new(24,22,295,72),Fade(ink,.91f),border);
            Diamond(new(42,40),4,gold);
            LabelAt(mode,55,43,21,pale,true);
            LabelAt(ProfileName,41,73,16,muted);
            if(room.Mode==Exercise.Free && !Game.Demo && Pad.Panel==Layer.Game && Game.Steps==null)
            {
                bool master=CombatLesson.Supports(Me.Kind);
                if(master)Btn(24,105,295,36,"Meisterprobe   ·   "+Me.Kind,()=>Game.Train(Me.Kind,Exercise.Master),true);
                Btn(24,master?148:105,295,36,Keys.Shortcut("F9")+"   Duell gegen eine Klasse",Game.StartSparring);
                Btn(24,master?191:148,295,36,"Alle Übungen",Game.ShowLessons);
            }
        }
        if(room.Chain is {} chain){ChainHud(chain);return;}
        if(room.Mode==Exercise.Guard)
        {
            ShowWindup(room);
            var results=room.Results;
            string summary=results.Count==10?"Die Auswertung folgt gleich":$"Zehn Stöße   ·   {results.Count} / 10";
            Box(new(496,16,448,74),Fade(ink,.96f),gold);
            LabelAt(summary,720,38,19,pale,true,1);
            for(int i=0;i<10;i++)
            {
                var p=new Vector2(571+i*33,66);
                if(i>=results.Count)Diamond(p,9,slate);
                else if(results[i].Success)
                {
                    Line(p+new Vector2(-7,0),p+new Vector2(-2,5),mint,3);
                    Line(p+new Vector2(-2,5),p+new Vector2(7,-6),mint,3);
                }
                else
                {
                    Line(p-new Vector2(5,5),p+new Vector2(5,5),rose,3);
                    Line(p-new Vector2(-5,5),p+new Vector2(-5,5),rose,3);
                }
            }
            if(room.SelectPrompt && Pad.Panel==Layer.Game)
                TextAt($"Jetzt mit {Keys.Label(Button.Travel)} den Feldschliff wählen",new(720,607),22,pale,true,1,680,true);
            if(results.Count<10 && Pad.Panel is Layer.Game or Layer.Placement)
                TextAt($"{Keys.Label(Button.W)}   kurz vor dem Treffer",new(720,644),17,white,false,1,456,true);
            return;
        }
        if(Game.Demo)return;
        if(Game.Steps!=null)FootworkPanel(Game.Steps);
        using(Dock(new(1413,22)))
        {
            Box(new(1107,22,306,130),Fade(ink,.91f),border);
            string Fn(int n)=>Keys.Shortcut("F"+n);
            LabelAt($"{Fn(1)}   Klasse     {Fn(2)}   Jagd     {Fn(3)}   Parade",1260,43,16,pale,false,1,282);
            LabelAt($"{Fn(4)}   Belegung     {Fn(5)}   Zurücksetzen",1260,72,16,muted,false,1,282);
            LabelAt($"{Keys.Label(Button.Book)}   {(Me.Build.Sheet?"Skills":"Talentbuch")}    ·    Esc   Optionen",1260,99,16,muted,false,1,282);
            LabelAt($"{Fn(7)}   Konter"+(room.Mode==Exercise.Free?$"     {Fn(8)}   Schritt":""),1260,127,16,gold,false,1,282);
        }
    }
    static string Problem(Outcome o)=>o switch {
        Outcome.NoPower=>"Dafür fehlt Kraft",Outcome.Unlearned=>"Noch nicht gelernt",
        Outcome.NoTarget=>"Kein passendes Ziel in Reichweite",Outcome.Locked=>"Noch gebunden",Outcome.Cooldown=>"Noch nicht bereit",
        Outcome.Consent=>"Warte auf Zustimmung",Outcome.Expired=>"Zeitfenster abgelaufen",Outcome.Dead=>"Kampfunfähig",
        Outcome.MissingPet=>"Dein Begleiter fehlt",Outcome.Overheat=>"Überhitzt   ·   auskühlen lassen",Outcome.Gap=>"Kein freier Weg oder zu wenig Platz",
        Outcome.Disabled=>"Gerät ausgeschaltet",Outcome.Interrupted=>"Unterbrochen",_=>"Aktion nicht möglich"
    };

    readonly List<Vector2> tags=[];
    void Tags()
    {
        tags.Clear();tagPlaces.Clear();silhouettes.Clear();
        if(Keep is {} siege)ArmyTags(siege);
        else for(int i=-1;i<Sim.Actors.Count;i++)
        {
            if(i==Me.Id)continue;
            var u=i<0?Me:Sim.Actors[i];
            if(!u.Alive || !Game.Figures.TryGetValue(u.Id,out var model) || !model.Parent.Visible)continue;
            if(Game.View?.People.Whale?.Riding(u.Id)==true)continue;
            if(u.Wild && u.Target<0 && Game.study==null && Game.Focus!=u.Id && !u.InCombat(Now))continue;
            if(u.Pet && Game.Focus!=u.Id && !u.InCombat(Now) && u.Hp==u.MaxHp && u.Duty!=Duty.Cooling)continue;
            float tagHeight=u.Pet?2.45f:u.Player?3.68f:u.Boss?6.72f:u.Elite?5.77f:u.Kind is Kind.Stag or Kind.Cairn or Kind.Heron?4.25f:u.Kind==Kind.Bumble?3.77f:3.26f;
            if(u.Action.Slot==Slot.R && !Crowded && u.Kind is Kind.Kael or Kind.Iven or Kind.Sera)
                tagHeight+=1.46f*Mathf.SmoothStep(0,7,Math.Min(Now-u.Action.Start,u.Action.End-Now));
            if(u.Kind==Kind.Matriarch && !u.Action.Ready)
                tagHeight+=2.1f*Sin(PI*Mathf.SmoothStep(.508f,.997f,Math.Clamp((Now-u.Action.Start)/(float)(u.Action.Impact-u.Action.Start),0,1)));
            tagHeight+=model.Risen(Now);
            var p=Game.Screen(Game.Shown(u),tagHeight);
            if(p.X<0 || p.X>1440 || p.Y<0 || p.Y>850)continue;
            bool self=u==Me, enemy=Sim.Enemies(Me,u);
            bool onDeck=u.Rooted>Now && Game.View?.People.Players.FirstOrDefault(x=>x.Id==u.Id)?.Bridge>0;
            bool statusVisible=!onDeck && (u.Stunned>Now || u.Rooted>Now || u.Revealed>Now && (u.Invisible>Now || u.Kind==Kind.Nyra || u.Burrow) || u.MarkEnd>Now || u.Blind>Now || u.Injured>Now || u.Immune>Now);
            Feat title=u.Player && !u.InCombat(Now)?Game.View?.People.Players.FirstOrDefault(x=>x.Id==u.Id)?.Title??Feat.None:Feat.None;
            Color c=self?mint:enemy?rose:aqua;
            float w=self?92:u.Pet?45:77;
            var original=p;
            p=PlaceTag(p,u,w,title,statusVisible);
            if(p.DistanceSquaredTo(original)>64)Line(p,original,Fade(ink,.52f));
            tags.Add(p);
            var start=p-new Vector2(w/2,3);
            if(title!=Feat.None)TextAt(Distinctions.Title(title),p+new Vector2(0,-35),14,gold,true,1,151,true);
            if(!u.Pet || Game.Focus==u.Id)TextAt(u.Name,p+new Vector2(0,-17),15,Game.Focus==u.Id?gold:white,false,1,152,true);
            Meter(new(start,new(w,7)),u.Hp/(float)u.MaxHp,c.Darkened(.16f));
            LostHealth(u,start,w,7);
            if(enemy)VerdictNotch(u,start,w,7);
            for(int j=1;j<5;j++)Line(start+new Vector2(w*j/5,0),start+new Vector2(w*j/5,7),ink,1);
            if(u.Shield>0)Meter(new(start+Vector2.Up*5,new(w,2)),u.Shield/(u.MaxHp*.2f),aqua);
            if(Config.Symbols)
            {
                var a=start+new Vector2(-8,3);
                if(enemy)DrawColoredPolygon([a-Vector2.One*5,a+new Vector2(5,-5),a+Vector2.Down*6],c);
                else Diamond(a,5,c);
            }
            if(statusVisible)
            {
                string status=u.Frozen>Now?"Eingefroren":u.Stunned>Now?"Betäubt":u.Kind==Kind.Kael && u.Guard>Now?"Standfest":u.Rooted>Now?"Gebunden":u.Blind>Now?"Geblendet":u.Injured>Now?"Wunde":u.Immune>Now?"Standhaft":u.Revealed>Now?"Entdeckt":"Gezeichnet";
                TextAt(status,p+new Vector2(0,16),13,pale,false,1,120,true);
            }
        }
        ReleaseBand();
    }

    void AbilityRow()
    {
        float s=Config.Scale;
        var anchor=new Vector2(720,790);
        using var zoom=PlaceAt(anchor,s);
        var spot=Cursor;
        if(Pad.Panel==Layer.Game)Shield(new(-Wing,-104,2*Wing,105));
        Box(new(-Wing,-104,2*Wing,105),Fade(ink,.96f),border,12,1.8f);
        LabelAt(Me.Name,19-Wing,-84,17,pale,true,0,96);
        Meter(new(-127,-91,Wing-26,10),Me.Hp/(float)Me.MaxHp,mint.Darkened(.25f));
        LabelAt($"{Me.Hp} / {Me.MaxHp}",Wing-22,Me.Build.Sheet?-91:-85,Me.Build.Sheet?15:16,white,false,-1);
        if(Me.Kind==Kind.Kael)
            SwordBar();
        else if(Me.Kind==Kind.Liora)
        {
            Meter(new(-127,-76,233,4),Me.Gauge/100,Me.Gauge==100?gold:mint);
            if(Me.ChainTime>Now)
                for(int j=0;j<3-Me.ChainStep;j++)Diamond(new(-242+j*13,-69),5,mint);
        }
        else if(Me.Kind==Kind.Sera)CantorBar();
        else if(Me.Kind==Kind.Nyra)NightBar();
        else if(Me.Kind==Kind.Thessa)NightBar();
        else if(Me.Kind==Kind.Orren)
            Meter(new(-127,-76,233,4),Me.Gauge/100,skyBlue);
        else if(Me.Kind is Kind.Fenna or Kind.Tamo)
        {
            var pet=Sim.Follower(Me);
            bool cat=Me.Kind==Kind.Fenna;
            var col=cat?laurel:Me.Renew>Now || Me.Gauge>=84?rose:copper;
            Meter(new(-127,-76,233,4),Me.Gauge/100,col);
            if(pet!=null)Meter(new(-239,-75,79,3),pet.Hp/(float)pet.MaxHp,col);
            else if(cat && Me.Recall>Now)Meter(new(-239,-75,79,3),1-(Me.Recall-Now)/435f,muted);
            if(!cat)for(int i=0;i<Me.Supply;i++)Diamond(new Vector2(137+12*i,-77),4,mint);
        }
        else if(Me.Kind==Kind.Iven)LoomBar();
        foreach(var slot in BarKeys)
        {
            int i=(int)slot;
            bool tech=slot is Slot.D or Slot.F;
            bool adjust=slot==Slot.R && Battle.CanReaim(Me,Now);
            bool conducting=slot==Slot.R && Me.Kind==Kind.Sera && Battle.NextPulse(Me,Now+1)>0;
            var next=adjust || conducting?ActionStep.Follow:Sim.Next(Me,slot);
            var skill=Sim.Description(Me,slot,next);
            float x=SlotX(slot);
            var place=new Rect2(x-28,-65,56,56);
            bool hover=place.HasPoint(spot);
            bool disabled=Me.Build.Sheet?slot!=Slot.Dodge && Battle.Skilled(Me,slot)==Art.None:tech && (Keys.Variant==Layout.Reference || !Game.InMatch && Game.View?.You.Data is Character ability && (ability.Learned&(1<<Me.Build.Technique(slot)))==0);
            if(hover){hint=skill;combatHover=slot;}
            var hue=SkillTone(slot);
            if(next!=ActionStep.First)hue=mint;
            var p=new Vector2(x,-41);
            Box(place,new Color("153143"),hover?white:next!=ActionStep.First?mint:Fade(hue,.6f),7,1.45f);
            if(disabled && Me.Build.Sheet)Box(place.Grow(-8),Fade(ink,.5f),Fade(muted,.35f),5,1);
            else Painting(Me.Kind,ArtId(slot,Me.Build),place.Grow(-1.5f),disabled?.28f:1);
            int cd=next==ActionStep.Follow?0:Me.Timers[i]-Now;
            if(Me.Kind==Kind.Iven && slot==Slot.R && next==ActionStep.Follow &&
               Sim.Owned(Me,FieldKind.Dome) is {} dome)cd=dome.Born+36-Now;
            if(cd>0 && !disabled)
            {
                int interval=Me.Kind==Kind.Iven && slot==Slot.R && next==ActionStep.Follow?36:
                    slot==Slot.Q && Me.Kind==Kind.Liora && Me.Build.C==4 && Me.ChainTime<=Now?114:
                    slot==Slot.Q && Me.Kind==Kind.Kael && next is ActionStep.Second or ActionStep.Third?21:skill.Rest;
                Cooling(place,p,cd,interval);
            }
            if(Me.Kind==Kind.Iven && !disabled)LoomSlot(slot,p,next);
            if(next!=ActionStep.First)
            {
                int remaining=Me.Kind==Kind.Nyra?NightLeft(slot):slot==Slot.Q?Me.Window-Now:Me.Kind is Kind.Liora or Kind.Thessa?Me.AltEnd-Now:Me.LinkEnd-Now;
                if(Me.Kind==Kind.Kael)SwordWindow(slot,p);
                else if(Me.Kind==Kind.Sera)CantorWindow(slot,p);
                else if(adjust)
                {
                    float left=(Me.Action.Impact-Battle.FinalAim-Now+1f)/(Me.Action.Impact-Me.Action.Start-Battle.FinalAim+1);
                    Meter(new(x-22,-63,44,4),left,gold);
                }
                else if(Me.Kind!=Kind.Iven)Meter(new(x-19,-63,38,2),remaining/100f,gold);
                Diamond(p+new Vector2(20,-15),5,mint);
            }
            SlotSignal(slot,place,disabled,cd);
            if(Me.Build.Sheet && slot!=Slot.Dodge)RankMark(slot,place);
            Binding(new(x,-11),Keys.Label((Button)slot),disabled?muted:next!=ActionStep.First?mint:white,57);
        }
        WorldRow();
    }

    void Symbol(Vector2 p,int i,Color c,Kind? role=null)
    {
        var kind=role??Me.Kind;
        void Stroke(float x,float y,float a,float b,float w=3)=>Line(p+new Vector2(x,y),p+new Vector2(a,b),c,w);
        switch(i)
        {
            case 1 when kind==Kind.Fenna:
                Stroke(-14,12,8,-9);Diamond(p+new Vector2(8,-9),8,c);Stroke(-12,5,-12,11);break;
            case 2 when kind==Kind.Fenna:Paw(p,1.3f,c);break;
            case 3 when kind==Kind.Fenna:
                DrawArc(p,13,-2.14f,3.54f,28,c,2,true);Paw(p,.71f,c);Stroke(-12,-5,-9,-11);break;
            case 4 when kind==Kind.Fenna:
                Stroke(-14,11,12,-9);Stroke(14,11,-12,-9);
                Paw(p+new Vector2(-9,-7),.67f,pale);Diamond(p+new Vector2(10,-8),7,c);break;
            case 1 when kind==Kind.Tamo:
                for(int j=-1;j<=1;j++)Stroke(j*5-11,6-4*j,j*5, -4-4*j);Diamond(p+new Vector2(8,-6),8,pale);break;
            case 2 when kind==Kind.Tamo:Wheel(p,13,.4f,c);break;
            case 3 when kind==Kind.Tamo:Wheel(p-new Vector2(6,0),9,.4f,c);
                Stroke(6,0,15,0);Stroke(9,-7,15,0);Stroke(9,7,15,0);break;
            case 4 when kind==Kind.Tamo:
                Wheel(p,14,.2f,c);Stroke(-6,13,6,-14,4);Diamond(p,5,pale);break;
            case 1 when kind==Kind.Orren:Stroke(-13,13,9,-9);Diamond(p+new Vector2(9,-9),7,c);break;
            case 2 when kind==Kind.Orren:
                DrawPolyline([p+new Vector2(-13,-12),p+new Vector2(13,-12),p+new Vector2(10,6),
                    p+new Vector2(0,14),p+new Vector2(-10,6),p+new Vector2(-13,-12)],c,2,true);Diamond(p,7,c);break;
            case 3 when kind==Kind.Orren:
                for(int j=-1;j<2;j++){Stroke(-12,j*8,j==0?11:4,j*8);}Stroke(5,-6,12,0);Stroke(5,6,12,0);break;
            case 4 when kind==Kind.Orren:
                for(int j=-2;j<3;j++){int h=13-2*Math.Abs(j);Stroke(6*j,-h,6*j,h);}break;
            case 1 when kind==Kind.Thessa:
                for(int j=0;j<4;j++)Diamond(p+Vector2.Up.Rotated(Tau*j/4)*9,6,c);Diamond(p,4,pale);break;
            case 1 when kind==Kind.Nyra:CurvedKnife(p,14,-.59f,c,1);break;
            case 2 when kind==Kind.Nyra:
                for(int j=-1;j<=1;j++)Diamond(p+new Vector2(j*9,-Math.Abs(j)*3),9,j==0?pale:c);break;
            case 3 when kind==Kind.Nyra:
                Stroke(-13,-13,-13,13);Stroke(-12,8,10,-9);Stroke(10,-9,1,-9);Stroke(10,-9,9,0);break;
            case 4 when kind==Kind.Nyra:CurvedKnife(p,15,2,c,1);Diamond(p+new Vector2(2,1),7,pale);break;
            case 1 when kind==Kind.Liora:
                Stroke(-14,12,12,-13);Stroke(-11,5,-11,11);Stroke(11,-12,4,-12);Stroke(11,-12,11,-4);
                DrawArc(p+new Vector2(-9,9),19,-1.77f,.31f,16,c,2,true);break;
            case 1 when kind==Kind.Sera:
                for(int j=0;j<3;j++)DrawArc(p+new Vector2(-12,0),9+7*j,-.89f,.89f,16,c,2.1f,true);break;
            case 2 when kind==Kind.Sera:Stroke(0,-13,0,13,7);Stroke(-13,0,13,0,7);break;
            case 2 when kind==Kind.Liora:
                DrawArc(p,13,.1f,Tau-.1f,18,c,2.75f,true);Stroke(-9,9,10,-10);Stroke(-9,-9,10,10);break;
            case 4 when kind==Kind.Sera:
                DrawArc(p,10,PI,Tau,18,c,2.4f,true);Stroke(10,0,12,8);Stroke(-10,0,-12,8);Stroke(-13,8,13,8);Diamond(p+Vector2.Down*12,4,c);break;
            case 1 when kind==Kind.Kael:
                Stroke(-12,13,11,-12,4);Stroke(-12,0,0,11);Stroke(11,-12,12,-5);Stroke(11,-12,4,-11);break;
            case 1: Diamond(p,15,c);Diamond(p+Vector2.Left*10,8,c);Diamond(p+Vector2.Right*10,8,c);break;
            case 2:
                for(int j=0;j<5;j++)
                    Line(p+Vector2.Up.Rotated(Tau*j/5)*15,p+Vector2.Up.Rotated(Tau*(j+1)/5)*15,c,2.4f);
                Diamond(p,7,c);break;
            case 3:DrawArc(p+new Vector2(-7,6),7,0,Tau,20,c,2,true);DrawArc(p+new Vector2(7,-6),7,0,Tau,20,c,2,true);Stroke(-6,6,6,-6);break;
            case 4:Diamond(p,16,c);Diamond(p,9,ink);Diamond(p,4,pale);Stroke(-16,5,-11,-7);Stroke(16,5,11,-7);break;
            case 5:Stroke(-12,10,5,-12);Stroke(-4,12,12,-10);Diamond(p+new Vector2(-11,-9),4,c);break;
            case 6:DrawArc(p,13,-1,4,26,c,3,true);Diamond(p,7,c);break;
            default:for(int j=-1;j<1;j++){Stroke(j*12,-12,j*12+10,0);Stroke(j*12,12,j*12+10,0);}break;
        }
    }
}
