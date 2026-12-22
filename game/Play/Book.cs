using System.Collections.Generic;
using Godot;
using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay
{
    int settings;
    Vector2 WheelCenter=>new(720,405);
    Vector2 SegmentCenter(int j)=>WheelCenter+Vector2.Up.Rotated(Tau*j/3)*132;
    int Segment(Vector2 at)
    {
        if(at.DistanceTo(WheelCenter)<36 || at.DistanceTo(WheelCenter)>250)return -1;
        float min=float.MaxValue;int selected=-1;
        for(int i=0;i<3;i++)
        {
            float d=at.DistanceSquaredTo(SegmentCenter(i));
            if(d>=min)continue;
            min=d;selected=i;
        }
        return selected;
    }
    void Wheel()
    {
        using var zoom=PanelZoom();
        int selected=Segment(Cursor);
        var mid=WheelCenter;
        DrawCircle(mid,206,Fade(ink,.85f));
        for(int i=0;i<3;i++)
        {
            var point=SegmentCenter(i);
            bool active=i==selected;
            float offset=-PI*.5f+i*Tau/3;
            DrawArc(mid,168,offset-1.024f,offset+1.024f,40,active?gold:slate,active?6:3,true);
            Box(new(point-new Vector2(102,26),new Vector2(204,52)),ink,active?gold:muted,9);
            bool locked=Game.View?.You.Data is Character data && Mastery.Missing(data,i);
            var col=locked?muted:active?gold:white;
            ArtTile(point+Vector2.Left*76,38,Services+i,col,locked?.39f:1);
            TextAt(Me.Kit!.Travel[i].Name,point+Vector2.Right*17,20,col,true,1,152);
            if(locked)TextAt("Wegprobe   ·   Stufe "+(i+1),point+Vector2.Down*42,15,pale,false,1,175,true);
        }
        Diamond(mid,25,border);Diamond(mid,21,ink);
        TextAt("×",mid,24,pale,false,1);
        var caption=selected<0?"Mitte zum Schließen":Me.Kit!.Travel[selected].Action;
        // The caption must clear even the largest independently scaled bar.
        if(selected>=0)
        {
            Box(new(mid.X-369,mid.Y+140,738,68),Fade(ink,.98f),border,10);
            TextAt(caption,mid+Vector2.Down*161,18,pale,false,1,706);
            TextAt(RoleStatus(selected),mid+Vector2.Down*188,16,gold,false,1,706);
        }
        else
        {
            Box(new(mid.X-128,mid.Y+147,256,42),ink,border,9);
            TextAt(caption,mid+Vector2.Down*168,17,pale,false,1,239);
        }
    }
    internal static string ActionName(Button button)=>button switch {
        Button.Q=>"Klasse 1",Button.W=>"Klasse 2",Button.E=>"Klasse 3",Button.R=>"Signatur",
        Button.D=>"Technik 1",Button.F=>"Technik 2",Button.A=>"Technik 3",Button.S=>"Technik 4",Button.Dodge=>"Ausweichen",Button.Basic=>"Angriff",
        Button.Up=>"Vor",Button.Down=>"Zurück",Button.Left=>"Links",Button.Right=>"Rechts",
        Button.Move=>"Laufen",Button.Stop=>"Stopp",Button.Travel=>"Weltrad",Button.Use=>"Benutzen",
        Button.Service1=>"Welt 1",Button.Service2=>"Welt 2",Button.Service3=>"Welt 3",Button.Profile=>"Profil",
        Button.Book=>"Buch",Button.Map=>"Karte",Button.Social=>"Gruppe",Button.Beckon=>"Winken",
        Button.AttackMove=>"Angriffslauf",Button.Sit=>"Sitzen", Button.Point=>"Zeigen",Button.Pose=>"Pose",Button.Pouch=>"Fundbeutel",Button.Guide=>"Bestiarium",Button.Match=>"Gefechte",_=>button.ToString()
    };
    void Settings()
    {
        using var zoom=PanelZoom();
        Framed(new(225,74,990,659));
        LabelAt("Einstellungen",263,119,28,pale,true);
        Btn(714,97,135,40,"Spiel",()=>settings=0,settings==0);
        Btn(864,97,140,40,"Tasten",()=>settings=1,settings==1);
        Btn(1018,97,155,40,"Schließen",()=>{if(!Config.Save())Game.Note(Config.Warning);Game.Open(Layer.Game);});
        if(Config.Warning!="")LabelAt(Config.Warning,720,716,15,rose,false,1,868);
        if(settings==0)
        {
            LabelAt("Steuerung",266,182,21,gold,true);
            Btn(267,208,184,43,"Maus",()=>SetMap(Profile.Mouse,Keys.Variant),Keys.Profile==Profile.Mouse);
            Btn(461,208,173,43,"WASD",()=>SetMap(Profile.Wasd,Keys.Variant),Keys.Profile==Profile.Wasd);
            Btn(267,264,114,42,"A  Direkt",()=>SetMap(Keys.Profile,Layout.Direct),Keys.Variant==Layout.Direct);
            Btn(390,264,134,42,"B  Umschalt",()=>SetMap(Keys.Profile,Layout.Shift),Keys.Variant==Layout.Shift);
            Btn(533,264,101,42,"Referenz",()=>SetMap(Keys.Profile,Layout.Reference),Keys.Variant==Layout.Reference);
            Btn(267,322,367,43,"Zielen bis zum Loslassen",()=>Pad.Preview=Config.Preview=!Config.Preview,Config.Preview);
            LabelAt("Bild",266,409,21,gold,true);
            Btn(267,437,367,42,"Reduzierte Effekte",()=>Config.Reduced=!Config.Reduced,Config.Reduced);
            Btn(267,491,367,42,"Ruhige Kamera",()=>Config.NoShake=!Config.NoShake,Config.NoShake);
            Btn(267,545,367,42,"Teamsymbole",()=>Config.Symbols=!Config.Symbols,Config.Symbols);
            LabelAt("Ton",734,182,21,gold,true);
            Slider("Kampf",209,Config.Sound,x=>Config.Sound=x);
            Slider("Umgebung",269,Config.Ambience,x=>Config.Ambience=x);
            Slider("Musik",329,Config.Music,x=>Config.Music=x);
            Btn(735,396,405,41,"Alles stummschalten",()=>Config.Quiet=!Config.Quiet,Config.Quiet);
            Btn(735,449,196,40,"Chor aus",()=>Config.SilentChoir=!Config.SilentChoir,Config.SilentChoir);
            Btn(942,449,198,40,"Chat ausblenden",()=>Config.NoChat=!Config.NoChat,Config.NoChat);
            Slider("Menüs",509,Config.Interface,x=>Config.Interface=Round(x,2),.85f,1.15f,.05f);
            Slider("Leiste",556,Config.Scale,x=>Config.Scale=Round(x,2),.8f,1.3f);
            string quality=Config.Quality switch {0=>"Einfach",1=>"Mittel",_=>"Hoch"};
            Btn(267,599,367,42,"Grafik   ·   "+quality,()=>Game.Picture((Config.Quality+1)%3));
            string pointer=Config.CursorPixels==0?"Auto   ·   "+Game.CursorSize:Config.CursorPixels.ToString();
            Btn(267,653,367,42,"Mauszeiger   ·   "+pointer+" px",Game.ResizeCursor);
            LabelAt("Die Welt läuft bei geöffneten Menüs weiter.",934,662,14,muted,false,1,405);
            if(Game.BackAvailable)
            {
                Btn(730,610,204,41,Game.ActiveLesson>=0?"Zu den Übungen":"Zur Auswahl",Game.ReturnFromGame);
                Btn(945,610,195,41,"Spiel verlassen",()=>{Config.Save();Game.CloseGame();});
                LabelAt(Game.OnlineMode && Options.Has("--solo")?"Beim Verlassen endet die lokale Welt.":"Schließen speichert deine Einstellungen.",734,685,15,muted,false,0,408);
            }
            else
            {
                Btn(734,620,194,44,"Speichern",()=>{Config.Save();Game.Open(Layer.Game);},true);
                Btn(942,620,197,44,"Spiel verlassen",()=>{Config.Save();Game.CloseGame();});
            }
        }
        else
        {
            LabelAt(Game.Listening==Button.None?"Aktion wählen, dann eine Taste oder Maustaste drücken.":ActionName(Game.Listening)+"    ·    Neue Taste drücken",269,175,18,gold);
            int i=0;
            foreach(var b in Enum.GetValues<Button>())
            {
                if(!Keys.Keys.ContainsKey(b) && b is not (>=Button.Service1 and <=Button.Service3))continue;
                int x=267+i/11*303,y=209+i%11*40;
                LabelAt(ActionName(b),x,y+16,16,muted);
                bool removable=b is >=Button.Service1 and <=Button.Service3 && Keys.Keys.ContainsKey(b);
                Btn(x+128,y,removable?109:149,34,Keys.Label(b),()=>Game.Listening=b,Game.Listening==b);
                if(removable)Btn(x+242,y,35,34,"×",()=>Game.EraseServiceKey(b));
                i++;
            }
            Btn(270,666,279,38,"Standard wiederherstellen",Game.ResetKeys);
            LabelAt("Belegte F1–F8 starten Übungen mit Strg.",777,686,15,muted,false,1,411);
            LabelAt("Esc   ·   Abbrechen",1141,686,15,muted,false,-1);
        }
    }

    void SetMap(Profile p,Layout layout)
    {
        Game.Open(Layer.Game);Game.NewProfile(p,layout);Game.Open(Layer.Menu);
    }
    void Slider(string name,int y,float value,Action<float> apply,float min=0,float max=1,float step=.1f)
    {
        LabelAt(name,733,y+19,17,muted);
        Btn(895,y,45,38,"−",()=>apply(Max(min,value-step)));
        LabelAt($"{value:P0}",999,y+19,17,pale,false,1);
        Btn(1060,y,45,38,"+",()=>apply(Min(max,value+step)));
    }
}
