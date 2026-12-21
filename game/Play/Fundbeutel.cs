#nullable enable
using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    static readonly Lazy<ImageTexture> keepsakes=new(()=>
    {
        using var img=Image.LoadFromFile("res://emblem/Keepsakes.png");
        if(img==null || img.GetSize()!=new Vector2I(1600,1280))
            throw new InvalidOperationException("Fundstücke fehlen · emblem/Keepsakes.png");
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    });

    internal bool BrowsingBag;
    Trinket picked;
    internal Trinket Studying=>picked;
    internal void BrowseBag(bool open,Trinket item=Trinket.None)
    {
        BrowsingBag=open;badges=false;
        if(!open)return;
        var bag=Game.View!.You.Data.Bag;
        picked=item!=0?item:bag.Latest==0?Trinket.Wax:bag.Latest;
    }
    void Token(Vector2 point,float size,int tile,float opacity=1,bool shade=false)
    {
        Rect2 cell=new(tile%5*320,tile/5*320,320,320);
        var bounds=new Rect2((point-Vector2.One*(size/2)).Round(),new Vector2(size,size));
        DrawTextureRectRegion(keepsakes.Value,bounds,cell,shade?Fade(muted,opacity):Fade(Colors.White,opacity));
    }
    void BagShortcut(Pouch bag)
    {
        var frame=new Rect2(349,22,65,84);
        var p=frame.GetCenter();
        bool hover=frame.HasPoint(Cursor);
        var item=Keepsake.Get(bag.Worn);
        var accent=item==null?gold:new Color(item.Hue);
        Box(frame,Fade(ink,hover?.99f:.9f),hover?pale:Fade(accent,.72f),8,hover?1.8f:1);
        Token(p-Vector2.Down*11,53,item?.Tile??9);
        LabelAt(Keys.Label(Button.Pouch),p.X,89,16,hover?pale:accent,true,1,55);
        Register(frame,()=>Game.WorldButton(Button.Pouch));
        if(hover)
        {
            Box(new(351,110,239,35),Fade(ink,.98f),border);
            LabelAt(item?.Name??"Fundbeutel",470,127,17,pale,true,1,220);
        }
    }
    void FindRibbon(Snapshot view)
    {
        if(view.You.Pickups is not {Count:>0} list || !Me.Alive)return;
        var p=list[^1];
        // Let a rare discovery finish ringing even when the next creature
        // in a pack falls straight away. All entries are already in the bag.
        foreach(var q in list)
            if(q.Pearl && Now-q.Tick<216)p=q;
        int age=Now-p.Tick;
        if(age<18 || age>289 || Keepsake.Get(p.Id) is not {} item)return;
        var col=p.Pearl?gold:new Color(item.Hue);
        float a=Min(Math.Clamp((age-18)/13f,0,1),Math.Clamp((290-age)/26f,0,1));
        using var dock=Dock(new(1411,22));
        float right=1410+(Config.Reduced?0:(1-a)*39);
        var tile=new Rect2(right-288,115,288,73);
        Box(tile,Fade(ink,.95f*a),Fade(col,.9f*a),9,1.36f);
        Token(new(right-250,151),60,item.Tile+(p.Pearl?10:0),a);
        string sub=p.Id==Trinket.Bell?"Zweite Glocke gefunden":p.Pearl?"Selten   ·   "+item.Spirit+" rufen":p.Auto?"Erster Fund   ·   Angelegt":
            p.Count==1?"Neu im Beutel":"Im Beutel   ×   "+p.Count;
        LabelAt(p.Pearl?item.Pearl:item.Name,right-209,138,20,Fade(col,a),true,0,195);
        LabelAt(Keys.Label(Button.Pouch)+"   "+sub,right-209,166,15,Fade(white,a),false,0,198);
        // This is a notice. An attack aimed through it still hits the world.
        statusCount+=3;
    }

    void BagPage(Character data)
    {
        var bag=data.Bag;
        var active=Keepsake.Get(bag.Worn);
        var wisp=Keepsake.Get(bag.Wisp);
        var current=Keepsake.Get(picked)??Keepsake.Auen[0];
        LabelAt("Glockenauen",196,188,23,pale,true);
        int pearls=bag.Items.Values.Count(e=>e.PearlAt>0);
        LabelAt(pearls+(pearls==1?" Perle":" Perlen"),753,188,17,muted,false,-1);
        if(bag.Has(Trinket.Bell))
        {
            Btn(401,162,211,44,"Zweite Glocke",()=>picked=Trinket.Bell,picked==Trinket.Bell,17);
            Token(new(423,184),39,8);
        }
        int position=0;
        foreach(var item in Keepsake.Auen)
        {
            var id=item.Id;
            var box=new Rect2(195+143*(position%4),217+149*(position/4),131,136);
            bool hover=box.HasPoint(Cursor),selected=item==current;
            var tint=new Color(item.Hue);
            bool got=bag.Items.TryGetValue(id,out var entry);
            var col=selected?gold:hover?white:bag.Worn==id?mint:Fade(muted,got?.47f:.25f);
            Box(box,hover?new("254352"):selected?new("1c3b46"):got?leather:Fade(slate,.38f),col,8,selected?2:1);
            var p=box.GetCenter()-Vector2.Down*14;
            if(got)
            {
                Light(p,81,Fade(tint,.21f));
                Token(p,83,item.Tile);
                if(entry!.PearlAt>0)Token(box.Position+new Vector2(108,20),30,10+item.Tile);
                if(id==bag.Worn)Diamond(box.Position+new Vector2(17,19),7,mint);
            }
            else
            {
                Token(p,71,item.Tile,.22f,true);
                TextAt("?",p,27,muted,true,1,50,true);
            }
            string text=got?item.Name:data.Bestiary.ContainsKey(item.Beast)?Catalog.Name(item.Beast):"Unentdeckt";
            TextAt(text,p+new Vector2(0,56),16,got?pale:muted,false,1,116);
            Register(box,()=>picked=id);
            position++;
        }
        void Strap(int x,string title,Keepsake? item,bool friend)
        {
            var box=new Rect2(x,550,274,88);
            bool hover=item!=null && box.HasPoint(Cursor);
            Box(box,hover?slate:leather,hover?pale:Fade(border,.68f));
            var p=new Vector2(x+46,594);
            if(item==null){Diamond(p,23,border);Diamond(p,21,leather);}
            else
            {
                Token(p,68,item.Tile+(friend?10:0));Register(box,()=>picked=item.Id);
            }
            LabelAt(title,x+90,577,15,muted);
            LabelAt(item==null?friend?"Ruht":"Freier Platz":friend?item.Spirit:item.Name,x+90,608,19,item==null?muted:mint,true,0,168);
        }
        Strap(195,"Angelegt",active,false);Strap(481,"Tiergeist",wisp,true);
        LabelAt("Deine Funde bleiben bei dir. In Gefechten ruht ihre Wirkung.",195,670,16,muted,false,0,561);
        Line(new(776,174),new(776,681),Fade(border,.8f));Diamond(new(776,428),5,gold);
        InspectFind(data,current);
    }
    void InspectFind(Character data,Keepsake gift)
    {
        var bag=data.Bag;
        var id=gift.Id;
        bool got=bag.Items.TryGetValue(id,out var entry);
        bool worn=bag.Worn==id,called=bag.Wisp==id;
        bool know=data.Bestiary.ContainsKey(gift.Beast);
        var tint=new Color(gift.Hue);
        float x=805;
        var p=new Vector2(881,247);
        DrawArc(p,68,0,Tau,74,Fade(tint,.44f),1.2f,true);
        for(int i=0;i<8;i++)Diamond(p+Vector2.FromAngle(i*PI*.25f)*68,i%2==0?4:2.1f,Fade(tint,.93f));
        Light(p,123,Fade(tint,got?.28f:.07f));
        Token(p,133,gift.Tile,got?1:.27f,!got);
        LabelAt(got?gift.Name:"Unbekannt",974,207,25,got?pale:muted,true,0,269);
        LabelAt(know?Catalog.Name(gift.Beast):Province.Name(Observation.Nest(gift.Beast)),974,244,18,tint,false,0,248);
        LabelAt(got?entry!.Count+"× gefunden":"Noch kein Fund",974,279,17,muted);
        if(!got)
        {
            string hint=gift.Beast switch
            {
                Kind.Bumble=>"Fliegende Sammler mögen die gelben Blumen hinter dem Apfeltor.",
                Kind.Boar=>"Wo die Äpfel fallen, hörst du manchmal ein zufriedenes Grunzen.",
                Kind.Crab=>"Nördlich der Stadt klappern Scherben zwischen den Pfeilern.",
                Kind.Heron=>"An den Stegen im Süden steht ein Licht im Schilf. Es hat Beine.",
                Kind.Moss=>"Hinter der Brücke im Osten raschelt ein großer Pilzhut.",
                Kind.Otter=>"Schau nach den nassen Pfoten hinter dem Farntor.",
                Kind.Root=>"In der Nähe vom Forsthaus blinzelt ein Baumstumpf.",
                _=>"Am Ende der Farnlichtung schläft eine uralte Weide."
            };
            Prose(Rows(hint,433,20),x,374,20,pale,27);
            Prose(Rows("Auf der Jagd bekommst du deinen eigenen Fund. Wer in deiner Gruppe in der Nähe ist, findet ebenfalls etwas.",432,17),x,481,17,muted,23);
            if(know && Lake.Surface(Me.At))Btn(x,604,434,49,"Zum Revier",()=>ShowDen(gift.Beast),true,18);
            else Btn(x,604,434,49,"Zur Tierwelt",()=>{species=gift.Beast;BrowsingBag=false;});
            return;
        }
        Prose(Rows(gift.Effect,432,18),x,346,18,white,24);
        void Wear(bool spirit)
        {
            int value=(spirit?called:worn)?0:(int)id;
            Game.Outgoing=new(Verb.Wear,spirit?1:0,value);
            if(Options.Has("--key-check"))GD.Print($"FIND_WEAR {id} spirit={spirit} value={value}");
        }
        Btn(x,425,434,47,worn?"Andenken ablegen":bag.Worn==0?"Anlegen":"Statt "+Keepsake.Get(bag.Worn)!.Name+" anlegen",()=>Wear(false),!worn,18,!Me.Alive);
        var home=Bellhouse.All[(int)gift.House];
        var row=new Rect2(x,488,434,105);
        Box(row,leather,Fade(border,.68f));
        if(entry!.PearlAt>0)
        {
            Token(new(x+51,540),81,gift.Tile+10);
            LabelAt(gift.Pearl,x+102,520,19,gold,true,0,190);
            LabelAt(gift.Spirit+"   ·   "+entry.PearlAt+". Fund",x+102,558,16,muted,false,0,180);
            Btn(x+298,518,122,44,called?"Ruhen":"Rufen",()=>Wear(true),!called,17,!Me.Alive);
        }
        else
        {
            Token(new(x+51,540),75,gift.Tile+10,.33f,true);
            LabelAt(gift.Pearl,x+101,519,18,gold,true,0,186);
            LabelAt("Selten",x+414,519,15,muted,false,-1);
            LabelAt("Mit Glück folgt dir ein kleiner Tiergeist.",x+101,557,16,white,false,0,312);
        }
        bool surface=Lake.Surface(Me.At);
        Btn(x,619,211,48,"Zum Revier",()=>ShowDen(gift.Beast),false,17,!surface);
        Btn(x+223,619,211,48,"Zu "+home.Room.Host,()=>ShowHint("@"+gift.House),false,17,!surface);
    }
}
