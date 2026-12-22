#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    internal Bellhouse? HoverHost()
    {
        if(Land?.Occupied is not {} h || InMatch || !Hero.Alive || Hero.InCombat(Time) ||
           Pad.Panel!=Layer.Game || Pad.Aiming!=Slot.None || Input.IsKeyPressed(Key.Ctrl))return null;
        var pos=Screen(h.Tenant,.864f);
        var q=(Pointer-pos)/ScaleAt(h.Tenant);
        if(Abs(q.X)<=.63f && Abs(q.Y)<=.932f)return h;
        var tag=Pointer-Screen(h.Tenant,2.1f)+new Vector2(0,13);
        return Abs(tag.X)<54 && Abs(tag.Y)<17?h:null;
    }

    internal void Speak(Bellhouse h)
    {
        if(h!=Land?.Occupied || Hero.InCombat(Time) || !Hero.Alive)return;
        ui.ResetPage();ui.TalkTopic=0;
        Conversation=h;
        Inspecting=0;OpenServices=false;
        Outgoing=new(Verb.Listen,(int)h.Id);
        Open(Layer.Dialog);
        if(Options.Has("--key-check"))GD.Print("VISIT_HOST "+h.Id);
    }
}
internal partial class Overlay
{
    sealed record Hint(string Question,string Text,string Place);
    static readonly Hint[][] voices=[
        [
            new("Woher kommt die Spur?",
                "Gestern hing ein Fisch im kleinen Fenster. Ich wollte ihm Wasser holen. Da schwamm er einfach den Balken hinauf. Zeig Jorik mal die nasse Stelle hier.","@Gauges"),
            new("Was summt im Obstgarten?",
                "Das sind meine dicken Mosthummeln. Werden die Hosen goldgelb, geh ihnen hinter den Rücken. Ein Nieser von denen fegt die ganze Terrasse leer.","pollen")
        ],
        [
            new("Ein kurzer Ausflug?",
                "Geh am Apfelwagen links durch die Mauer. Vor der Kelter teilt sich der Weg. Nimm auf dem Rückweg die untere Spur am langen Feld. Du kommst beim Bootshaus raus.","cider"),
            new("Und ein langer Weg?",
                "Erst durchs Farntor. Dann folgst du den nassen Pfoten bis zur Lichtung. May wohnt links über der Straße. Sie kennt jeden Pfad im Forst.","@Lodge")
        ],
        [
            new("Was gibt’s heute?",
                "Kesselsuppe mit kleinen Fischen aus Nudelteig. Meine Tochter hat ihnen allen Namen gegeben. Wenn du noch einen mit vier Flossen findest, sag mir Bescheid.","boat"),
            new("Wer war vor mir da?",
                "Eine Försterin. Hat im Sitzen geschlafen, mit beiden Händen um den Löffel. Im Osten soll eine Weide ihre Wurzeln quer über den Bach geworfen haben.","willow")
        ],
        [
            new("Warum leuchten die Gläser?",
                "In jedem steckt eine Feder vom Laternenschnabel. Ich gehe zum halben Rad, wenn ich welche suche. Bleib beim ersten Stich auf den Beinen. Es folgt noch einer.","wreck"),
            new("Wohin treiben die Blüten?",
                "Meine Lilien werfen die Samen morgens ab. Am Abend kleben sie auf der Insel an den Pfosten. Wenn ich eine Farbe vermisse, hole ich sie dort zurück.","isle")
        ],
        [
            new("Woher kommt das Knacken?",
                "Der Weidenkönig streckt sich. Seine ersten Wurzeln wecken die zweiten. Such die nächste Lücke, sobald du die erste siehst. Dann hast du Zeit für einen Hieb.","willow"),
            new("Was liegt hinter der Au?",
                "Nach der alten Brücke fangen die hohen Kiefern an. Wenn es da drinnen so still wird, dass du deinen eigenen Atem hörst, bist du im Flüsterforst.","roots")
        ],
        [
            new("Warum stehen hier drei Pegel?",
                "Der linke misst den Zulauf. Der mittlere den Bach. Den rechten hat meine Mutter an den leeren Schacht gesetzt. Sieh mal, welcher zuerst steigt.","spring"),
            new("Was schlägt unter der Stadt?",
                "Wir haben zwei Glocken gegossen. Für die zweite gab es nie einen Turm. Geh durchs Quelltor, am Wasser bergauf bis zum letzten Bogen. Da hörst du sie am besten.","arch")
        ],
        [
            new("Wer hat den Teller zerbrochen?",
                "Ein Krebs. Er nahm sich die blauen Stücke, ließ alle weißen liegen und lief seitwärts zur Tür hinaus. Jetzt fehlen mir noch vier Teller vom selben Muster.","bell"),
            new("Wie komme ich an ihm vorbei?",
                "Wenn er klappert, acht auf die großen Scheren. Wo sie weit auseinanderstehen, kannst du dazwischenschlüpfen. Die kleinen Striche auf meinen Tellern zeigen den Weg.","bell")
        ],
        [
            new("Wie komme ich zur Insel?",
                "Halt dich nach dem Kranichtor rechts. Wenn die Stege abzweigen, bleib auf der Seite der alten Obstgärten. Hinter der letzten Kurve siehst du die Blüten.","isle"),
            new("Und bei Nebel zurück?",
                "Lauf zum halben Schiffsrad. Siehst du von dort die lange Reihe der Körbe, folge ihr nach Westen zum Kai. Die Straße von dort führt geradewegs zu meiner Tür.","boat")
        ]
    ];
    internal int TalkTopic;
    void ShowHint(string id)
    {
        Game.Open(Layer.Map);
        mapTab=3;
        placePage=0;
        if(id.StartsWith('@'))
        {
            districtTab=1;
            choice=homes[(int)Enum.Parse<HomeId>(id[1..])];
        }
        else
        {
            districtTab=2;
            V spot=Bellvale.Places.First(x=>x.Id==id).At;
            int ix=Array.FindIndex(destinations,d=>d.Aim==spot);
            if(ix<5)throw new InvalidOperationException(id);
            choice=destinations[ix];
            placePage=(ix-5)/pageLength;
        }
    }

    void HostName(Bellhouse h)
    {
        var anchor=Point(h.Tenant,2.1f)+Vector2.Up*13;
        bool active=Game.HoverHost()==h && !OverUi(Game.Pointer);
        if(anchor.Y<104 || anchor.Y>633 || anchor.X<62 || anchor.X>1378)return;
        float width=active?143:99;
        Box(new(anchor.X-width/2,anchor.Y-14,width,28),Fade(ink,active?.97f:.89f),active?gold:border,9);
        if(active)TextAt(Keys.Label(Button.Use)+"   Sprechen",anchor,16,gold,true,1,132);
        else
        {
            TextAt(h.Room.Host,anchor+Vector2.Right*10,16,pale,true,1,70);
            var p=anchor-Vector2.Right*30;
            Box(new(p.X-8,p.Y-6,16,11),mint,mint,4);
            Diamond(p+new Vector2(-4,5),4,mint);
            for(int i=-1;i<=1;i++)DrawCircle(p+new Vector2(4*i,0),1.2f,ink);
        }
    }
    void HouseDialog(Snapshot view,Bellhouse h)
    {
        var speech=voices[(int)h.Id];
        var souvenir=Array.Find(Keepsake.Auen,k=>k.House==h.Id && view.You.Data.Bag.Has(k.Id));
        var d=view.You.Data;
        bool fold=h.Id==HomeId.Mill && d.Memories.Contains(Lake.Fold);
        bool bell=h.Id==HomeId.Mill && d.Bag.Has(Trinket.Bell);
        var fish=new Hint("Den Papierfisch entfalten",
            "Oh. Diesen hier hat Opa für mich gefaltet. Siehst du den Knick in der Flosse? Da hab ich ihn an die Fensterscheibe gedrückt, als das Wasser bis zum Fensterbrett stieg.","arch");
        var echo=new Hint("Die zweite Glocke zeigen",Keepsake.Echo.Remark,"@Gauges");
        if(TalkTopic==2 && souvenir==null || TalkTopic==3 && !fold || TalkTopic==4 && !bell)TalkTopic=0;
        var hint=TalkTopic==3?fish:TalkTopic==4?echo:TalkTopic==2?new Hint(souvenir!.Name+" zeigen",souvenir.Remark,h.Id switch{
            HomeId.Mill=>"pollen",HomeId.Guild=>"cider",HomeId.Herbalist=>"isle",HomeId.Boats=>"wreck",
            HomeId.Lodge=>"roots",HomeId.Inn=>"@Lodge",HomeId.Gauges=>"willow",_=>"@Mill"
        }):speech[TalkTopic];
        bool left=h.Room.At.X>.05f;
        int x=left?50:938;
        bool inn=h.Id==HomeId.Inn;
        using var note=Dock(new(left?30:1410,405));
        var sheet=new Rect2(x,171,452,440+(inn?49:0)+(souvenir==null?0:44)+(fold?44:0)+(bell?44:0));
        Shield(sheet);Framed(sheet);
        int l=x+26;
        LabelAt(h.Room.Host,l,211,28,gold,true);
        LabelAt(h.Room.Work,l+Length(h.Room.Host,28,true)+16,215,17,mint);
        Btn(x+314,194,111,39,"Tschüss",()=>Game.Open(Layer.Game));
        LabelAt(h.Name,l,246,16,muted,true);
        Line(new(l,269),new(l+400,269),Fade(border,.68f));
        Diamond(new(l+200,269),5,border);
        var prose=Rows("„"+hint.Text+"“",399,18);
        if(prose.Length>5 && Options.Has("--rooms"))throw new InvalidOperationException("Answer too long "+h.Name);
        Prose(prose,l,297,18,pale,23);
        for(int i=0;i<speech.Length;i++)
        {
            int topic=i;
            bool selected=i==TalkTopic;
            Btn(l,418+44*i,400,38,speech[i].Question,()=>TalkTopic=topic,selected,17);
        }
        int y=517;
        if(souvenir!=null)
        {
            Btn(l,506,400,38,souvenir.Name+" zeigen",()=>TalkTopic=2,TalkTopic==2,17);
            Token(new(l+25,525),36,souvenir.Tile);
            y+=44;
        }
        if(fold)
        {
            Btn(l,y-11,400,38,fish.Question,()=>TalkTopic=3,TalkTopic==3,17);
            y+=44;
        }
        if(bell)
        {
            Btn(l,y-11,400,38,echo.Question,()=>TalkTopic=4,TalkTopic==4,17);
            Token(new(l+25,y+8),36,Keepsake.Echo.Tile);
            y+=44;
        }
        if(inn)
        {
            bool hungry=Me.Hp<Me.MaxHp;
            Btn(l,y,400,40,hungry?"Kesselsuppe essen   ·   Voll heilen":"Bei Kräften   ·   Suppe im Topf",()=>
                Game.Outgoing=new(Verb.Listen,(int)h.Id,1),hungry,16,!hungry);
            y+=49;
        }
        Btn(l,y,216,39,"Auf der Karte zeigen",()=>ShowHint(hint.Place));
        Btn(l+224,y,176,39,"Zur Tür",()=>{Game.Open(Layer.Game);Game.WalkToDoor(h,true);});
        var nearby=new Rect2(l,y+45,400,33);
        Register(nearby,()=>{Game.Conversation=null;ResetPage();});
        LabelAt("Weitere Aktionen in der Nähe",l+200,y+60,15,nearby.HasPoint(Cursor)?white:muted,false,1);
    }
}
