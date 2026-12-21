#nullable enable
using System;
using Catallaxy.World;
using static System.MathF;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    static readonly Lazy<ImageTexture> sounding=new(()=>
    {
        using var img=Image.LoadFromFile("res://emblem/HangingLake.png");
        if(img==null || img.GetSize()!=new Vector2I(2760,2352))
            throw new InvalidOperationException("Wasserkarte fehlt · emblem/HangingLake.png");
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    });

    static readonly (LakeKey Key,Vector2 Note)[] pagesOfWater=[
        (LakeKey.Leave,new(785,647)),(LakeKey.Chime,new(798,602)),(LakeKey.Paper,new(417,523)),
        (LakeKey.Lotus,new(408,408)),(LakeKey.Porcelain,new(839,412)),
        (LakeKey.Rope,new(460,242)),(LakeKey.Spill,new(476,187))
    ];
    V? waterPin;
    LakeKey waterChoice;
    void OpenSoundings()
    {
        mapTab=0;
        waterPin=null;waterChoice=LakeKey.None;
        if(Game.View?.People.Lake is not {} v)return;
        var here=Lake.NextTo(Me.At);
        if(here!=LakeKey.None){SelectPoint(here);return;}
        var key=Lake.RoomAt(Me.At) switch
        {
            Basin.Shaft=>LakeKey.Leave,
            Basin.Garden=>LakeKey.Chime,Basin.Hidden=>LakeKey.Paper,
            Basin.Lotus=>LakeKey.Lotus,Basin.Porcelain=>LakeKey.Porcelain,
            Basin.Overflow=>LakeKey.Spill,
            _=>v.Water.West==0?LakeKey.Lotus:v.Water.East==0?LakeKey.Porcelain:
                v.Water.Returned>0?LakeKey.Spill:LakeKey.Rope
        };
        SelectPoint(key);
    }
    void SelectPoint(LakeKey point)
    {
        waterChoice=point;waterPin=Lake.Point(point);
    }
    static string LedgerHint(LakeKey k,LakeView lake,Character data)
    {
        bool done=lake.Completed(k,data);
        return k switch
        {
            LakeKey.Leave=>"Die Stufen hinter dir führen zurück ans Tageslicht im Quellbruch.",
            LakeKey.Chime=>done?"Die Stufen tragen. Rechts bleibt der trockene Weg offen.":"Die kleine Glocke weckt die versunkenen Stufen.",
            LakeKey.Paper=>done?"Auf der Flosse steht Tessas Name. Die Mühle liegt am Markt.":"Hinter dem Wasserfall liegt etwas im Schilf.",
            LakeKey.Lotus=>done?"Der westliche Kanal führt Wasser zur Flutwarte.":"Am ersten Schlag außen, beim zweiten wieder an der Lilie stehen.",
            LakeKey.Porcelain=>done?"Der östliche Kanal führt Wasser zur Flutwarte.":"Die freie Scherbe wechselt die Seite. Durch die Mitte ist der Weg kürzer.",
            LakeKey.Rope=>done?"Die Glocke hat geantwortet. Licht fällt durch die Rosette.":lake.Water.West==0 || lake.Water.East==0?
                "Beide Schalen bringen das Wasser bis ans Tor.":"Das Seil ruft Iria. Nach dem Rückstrom öffnet sie die Kiemen.",
            LakeKey.Spill=>lake.Water.Returned>0?"Das kleine Mühlrad trägt dich nach Brückenhain.":"Unter dem Glas schlummert der Weg zur Mühle.",
            _=>"Deine Markierung bleibt auch nach der Rückkehr erhalten."
        };
    }

    void DrawLakeMap(Snapshot scene,LakeView lake)
    {
        var water=lake.Water;
        var d=scene.You.Data;
        Framed(new(266,68,1024,674));
        LabelAt("Der hängende See",301,105,27,pale,true);
        Btn(680,87,135,39,"Wasserkarte",IgnoreClick,true,16);
        Btn(827,87,143,39,"Entdeckungen",()=>Findings(1),false,16);
        Btn(982,87,134,39,"Chronik",()=>mapTab=2,false,16);
        Btn(1129,87,135,39,"Schließen",()=>Game.Open(Layer.Game),false,16);
        var sheet=new Rect2(299.4f,137.68f,653.2f,556.64f);
        DrawTextureRect(sounding.Value,sheet,false);

        void Walkway(LakeWay way,V start,V stop)
        {
            var c=water.Flows(way,Now)?mint:new Color("94a6aa");
            bool closed=!water.Flows(way,Now);
            var p=Plot(start);var q=Plot(stop);
            if(closed)
            {
                Line(p,q,Fade(ink,.818f),13);
                for(float x=.077f;x<1;x+=.211f)Line(p.Lerp(q,x),p.Lerp(q,x+.103f),c,1.71f);
            }
            else
            {
                Line(p,q,Fade(ink,.519f),6);
                Line(p,q,Fade(c,.87f),2.71f);
            }
            var b=p.Lerp(q,.5f);
            if(closed)
            {
                DrawCircle(b,9,ink);
                Line(b+new Vector2(-4,-4),b+new Vector2(4,4),rose,2);
                Line(b+new Vector2(-4,4),b+new Vector2(4,-4),rose,2);
            }
        }
        Walkway(LakeWay.Steps,Lake.UpperStep,Lake.LowerStep);
        Walkway(LakeWay.Gallery,Lake.GardenLip,Lake.HallLip);
        Walkway(LakeWay.Gallery,Lake.At(0,-35),Lake.At(0,-45));
        Walkway(LakeWay.Overflow,Lake.At(.1f,-80),Lake.At(.46f,-86));

        Register(sheet,()=>
        {
            var mouse=MenuPosition(Game.Pointer);
            foreach(var pin in d.Pins)
                if(Chart.SamePage(Me.At,pin) && mouse.DistanceTo(Plot(pin))<=10)
                {waterPin=pin;waterChoice=LakeKey.None;return;}
            foreach(var (k,_) in pagesOfWater)
                if(mouse.DistanceTo(Plot(Lake.Point(k)))<15)
                {SelectPoint(k);return;}
            if(Paper.Valid(Pair(mouse),Me.At,Sim.Ground as Province))
            {
                waterPin=Paper.Read(Pair(mouse));waterChoice=LakeKey.None;
            }
        });
        int i=0;
        foreach(var (k,label) in pagesOfWater)
        {
            var mark=Plot(Lake.Point(k));
            bool ready=k switch
            {
                LakeKey.Spill=>water.Flows(LakeWay.Overflow,Now),
                LakeKey.Leave=>true,_=>lake.Completed(k,d)
            };
            bool yes=waterChoice==k;
            string name=k==LakeKey.Paper && !ready?"Vorhang":Lake.HandleName(k);
            var row=new Rect2(973,183+i++*41,289,39);
            float w=Length(name,15,true)+23;
            var box=new Rect2(label.X-w/2,label.Y-14,w,28);
            bool hover=row.HasPoint(Cursor) || box.HasPoint(Cursor) || mark.DistanceTo(Cursor)<14;
            var hue=yes?gold:hover?white:ready?mint:muted;
            var link=label+Vector2.Right*(mark.X>label.X?1:-1)*w*.5f;
            Line(mark,link,Fade(ink,.92f),3.38f);Line(mark,link,hue,1.21f);
            DrawCircle(mark,7,ink);Diamond(mark,5,hue);
            Box(box,Fade(ink,.93f),Fade(hue,.65f),6);
            TextAt(name,label,15,hue,true,1);
            Register(box,()=>SelectPoint(k));
            if(yes || hover)Box(row,yes?new("254352"):leather,hue,4);
            else Line(row.Position+Vector2.Down*39,row.End,Fade(border,.49f),1);
            var point=row.Position+new Vector2(20,19);
            Diamond(point,6,ready?mint:hue);
            if(!ready)Diamond(point,4,ink);
            TextAt(name,point+Vector2.Right*21,16,hue,true,0,234);
            Register(row,()=>SelectPoint(k));
        }
        MapCompany(scene);
        LabelAt("Wasserläufe",980,158,20,pale,true);
        Box(new(974,489,287,205),leather,border,7);
        var at=waterPin??Me.At;
        bool has=d.Pins.Contains(at);
        bool stand=Sim.Ground is Province province && province.CanStand(at);
        string title=waterChoice!=LakeKey.None?Lake.HandleName(waterChoice):has?"Markierung":"Eigener Ort";
        if(waterChoice==LakeKey.Paper && !d.Memories.Contains(Lake.Fold))title="Hinter dem Vorhang";
        LabelAt(title,989,515,18,gold,true,0,260);
        Prose(Rows(LedgerHint(waterChoice,lake,d),255,16),989,551,16,pale,21);
        if(waterPin.HasValue)
        {
            var target=Plot(at);
            DrawArc(target,13.7f,0,Tau,41,ink,4,true);
            DrawArc(target,13.7f,0,Tau,41,gold,2,true);
        }
        Btn(988,636,259,42,has?"Markierung entfernen":stand?"Ort markieren":"Noch unter Wasser",
            ()=>Game.Outgoing=new(Verb.Pin,Index:has?-1:0,Aim:at),has,16,!has && !stand);
        Diamond(new(315,716),6,gold);
        LabelAt("Du   ·   "+Province.Name(Me.At),331,716,16,pale,false,0,261);
        LabelAt(Keys.Label(Button.Ping)+"   Markieren       Gruppe in Türkis       ×   Weg unter Wasser",944,716,15,muted,false,-1,371);
    }
}
