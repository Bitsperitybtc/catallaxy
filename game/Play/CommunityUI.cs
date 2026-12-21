using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    internal string Draft="";
    internal Audience To=Audience.Nearby;
    internal bool Naming;
    internal void Talk(bool naming=false)
    {
        if(View==null)return;
        Naming=naming;
        if(!naming)To=InMatch?Audience.Company:To==Audience.Company?Audience.Nearby:To;
        Draft="";Open(Layer.Chat);
    }
    internal void Post()
    {
        if(!string.IsNullOrWhiteSpace(Draft))
            Send(new(Naming?Verb.CreateGuild:Verb.Chat,Index:(int)To,Text:Draft));
        else Open(Naming?Layer.Guild:Layer.Game);
        Draft="";
    }
    internal void CycleChannel()
    {
        if(View==null)return;
        var me=View.People.Players.First(x=>x.Id==Hero.Id);
        for(int i=1;i<=4;i++)
        {
            var next=(Audience)(((int)To+i)%4);
            if(next==Audience.Nearby || next==Audience.Company && InMatch ||
                next==Audience.Party && me.Group>=0 || next==Audience.Guild && me.Guild!="")
            {To=next;return;}
        }
    }
    bool WriteMessage(InputEvent e)
    {
        if(!Linked || e is not InputEventKey k || !k.Pressed)return false;
        Key code=k.Keycode!=Key.None?k.Keycode:k.PhysicalKeycode;
        if(Pad.Panel!=Layer.Chat)
        {
            if(!k.Echo && code is Key.Enter or Key.KpEnter && Pad.Panel==Layer.Game)
            {Talk();return true;}
            return false;
        }
        if(k.Echo && code!=Key.Backspace)return true;
        switch(code)
        {
            case Key.Escape:Draft="";Open(Naming?Layer.Guild:Layer.Game);break;
            case Key.KpEnter:case Key.Enter:Post();break;
            case Key.Tab:if(!Naming)CycleChannel();break;
            case Key.Backspace:if(Draft.Length>0)Draft=Draft[..^1];break;
            default:
                if(k.Unicode is >=32 and <65536 && Draft.Length<(Naming?21:118))
                {
                    char letter=(char)k.Unicode;
                    if(letter==' ' || Realm.Clean(letter.ToString())!="")Draft+=letter;
                }
                break;
        }
        return true;
    }
}

internal partial class Overlay
{
    int leaf,history;
    long warnLeader=-2;
    readonly List<(Rect2 area,int id)> targets=[];
    internal void ResetPage(){leaf=0;warnLeader=-2;}
    internal Unit? AssistTarget(Vector2 at)
    {
        if(Pad.Panel!=Layer.Game || Game.View==null)return null;
        foreach(var b in targets)
            if(b.area.HasPoint(at) && Sim.At(b.id) is Unit u && u.Side==Me.Side)return u;
        return null;
    }
    void Pages(int total,int per,float left,float right,float y)
    {
        leaf=Math.Clamp(leaf,0,Math.Max(0,(total-1)/per));
        if(total<=per)return;
        Btn(left,y,101,32,"Zurück",()=>leaf--,false,15,leaf==0);
        LabelAt($"{leaf+1}   /   {(total+per-1)/per}",(left+right)/2,y+16,16,gold,false,1);
        Btn(right-101,y,101,32,"Weiter",()=>leaf++,false,15,(leaf+1)*per>=total);
    }
    static string Channel(Audience a)=>a switch {
        Audience.Guild=>"Gilde",Audience.Party=>"Gruppe",Audience.Company=>"Team",_=>"Nähe"
    };
    Color Letter(Audience a)=>a switch {
        Audience.Guild=>gold,Audience.Party=>mint,Audience.Company=>aqua,_=>white
    };

    void Conversation(Snapshot view)
    {
        var open=Pad.Panel==Layer.Chat;
        bool title=open && Game.Naming;
        if(!open && Pad.Panel!=Layer.Game)return;
        using var panel=open?PanelZoom():Dock(new(25,530));
        if(title)
        {
            Framed(new(361,278,718,230));
            LabelAt("Eine Gilde gründen",398,322,25,gold,true);
            LabelAt("Wähle einen Namen mit 2 bis 21 Zeichen. Die Gilde ist offen für alle.",399,362,17,muted);
            Box(new(397,404,446,54),leather,border);
            LabelAt(Game.Draft+"│",413,431,21,white,false,0,411);
            Btn(856,404,180,54,"Gründen",Game.Post,true,18,Game.Draft.Trim().Length<2);
            Btn(929,300,111,38,"Abbruch",()=>Game.Open(Layer.Guild));
            return;
        }
        if(open)
        {
            Framed(new(232,188,976,457));
            LabelAt("Nachrichten",267,229,24,gold,true);
            LabelAt("Tab    Kanal wechseln       Enter    Senden       Esc    Schließen",1168,232,16,muted,false,-1);
            Btn(264,533,164,58,Channel(Game.To),Game.CycleChannel,true,17);
            Btn(1016,533,155,58,"Senden",Game.Post,true,17,Game.Draft.Trim()=="");
            Box(new(442,533,560,58),leather,border);
            LabelAt(Game.Draft.Length<=60?Game.Draft+"│":"… "+Game.Draft[^58..]+"│",457,562,17,white,false,0,528);
            LabelAt($"{Game.Draft.Length} / 118",1172,612,14,muted,false,-1);
            if(view.You.Posts.Count>7)
            {
                Btn(263,600,103,30,"Älter",()=>history=7,false,14,history>0);
                Btn(380,600,103,30,"Neuer",()=>history=0,false,14,history==0);
            }
            if(view.You.Posts.Count==0)
                LabelAt("Noch keine Nachrichten in diesem Spiel.",720,384,18,muted,false,1);
        }
        else history=0;
        if(!open && Config.NoChat)return;
        var letters=view.You.Posts.Where(x=>open || Now-x.Tick<555).Reverse().Skip(history).Take(open?7:3).ToArray();
        int y=open?499:530;
        foreach(var letter in letters)
        {
            if(!open)Box(new(25,y-13,461,26),Fade(ink,.77f),ink,4,0);
            var col=Letter(letter.To);
            string prefix=Channel(letter.To)+"  ·  "+letter.Name;
            LabelAt(prefix,open?268:35,y,open?16:14,col,false,0,open?198:132);
            LabelAt(letter.Body,open?481:177,y,open?17:15,white,false,0,open?689:295);
            y-=open?35:27;
        }
    }

    void GuildPanel(Snapshot view)
    {
        using var panel=PanelZoom();
        Framed(new(322,104,794,572));
        var self=view.You.Data;
        bool member=self.Guild!="";
        var roster=view.People.Guilds;
        var here=roster.FirstOrDefault(x=>x.Name==self.Guild);
        bool head=here!=null && here.Head==self.Id;
        LabelAt(member?self.Guild:"Gilden von Brückenhain",360,150,26,pale,true,0,450);
        Btn(827,128,119,42,"Gruppe",()=>{ResetPage();Game.Open(Layer.Social);});
        Btn(955,128,124,42,"Schließen",()=>Game.Open(Layer.Game));
        if(!member)
        {
            LabelAt("Tritt einer offenen Gilde bei oder gründe deine eigene.",361,206,18,muted);
            Pages(roster.Length,6,361,1072,531);
            int i=0;
            foreach(var group in roster.Skip(leaf*6).Take(6))
            {
                int y=255+i++*45;
                LabelAt(group.Name,361,y,19,white,true,0,242);
                LabelAt($"{group.Members}   ·   Leitung   {group.Leader}",616,y,16,muted,false,0,280);
                Btn(913,y-18,160,36,"Beitreten",()=>Game.Send(new(Verb.JoinGuild,Text:group.Name)));
            }
            if(roster.Length==0)LabelAt("Noch keine Gilden gegründet",719,353,20,muted,false,1);
            Btn(361,586,712,48,"Gilde gründen",()=>Game.Talk(true),true,18);return;
        }
        LabelAt($"Leitung   {here?.Leader}     ·     {here?.Members} Mitglied(er)     ·     Enter und Tab für Gildenchat",360,209,17,muted,false,0,703);
        var online=view.People.Players.Where(x=>x.Guild==self.Guild && !x.Bot).ToArray();
        Pages(online.Length,6,361,1073,531);
        int row=0;
        foreach(var p in online.Skip(leaf*6).Take(6))
        {
            var u=Sim.Actors[p.Id];int y=254+row++*45;
            Diamond(new(366,y),4,mint);
            LabelAt(u.Name,383,y,18,white,true,0,235);
            LabelAt(u.Kind+"    ·    "+Province.Name(Province.Zone(u.At)),626,y,16,muted,false,0,235);
            if(head && p.Id!=Me.Id)
                Btn(876,y-18,196,37,warnLeader==p.Id?"Jetzt übergeben":"Leitung geben",()=>{
                    if(warnLeader==p.Id)Game.Send(new(Verb.Transfer,p.Id));else warnLeader=p.Id;
                },warnLeader==p.Id);
        }
        Btn(361,586,359,48,"Gildenchat",()=>{Game.Talk();Game.To=Audience.Guild;},true,18);
        Btn(738,586,335,48,warnLeader==-1?"Austritt bestätigen":"Gilde verlassen",()=>{
            if(warnLeader==-1)Game.Send(new(Verb.QuitGuild));else warnLeader=-1;
        },warnLeader==-1,17);
    }

    void Companions(Snapshot scene)
    {
        targets.Clear();
        if(Pad.Panel!=Layer.Game)return;
        var presence=scene.People.Players.FirstOrDefault(p=>p.Id==Me.Id);
        if(presence==null)return;
        using(Dock(new(25,118)))
        {
            int line=0;
            foreach(var info in scene.People.Players)
            {
                if(info.Id==Me.Id || Sim.At(info.Id) is not Unit body || body.Side!=Me.Side || body.Hidden)continue;
                if(Game.InMatch)
                {
                    if(scene.People.Arena?.Parties.Contains(info.Id)!=true)continue;
                    if(info.Group!=presence.Group && scene.People.Arena.Mode!=WarMode.Bridge)continue;
                }
                else if(presence.Group<0 || info.Group!=presence.Group)continue;
                float y=153+line++*52;
                var bounds=new Rect2(25,y,232,45);
                bool hover=bounds.HasPoint(Cursor);
                targets.Add((Bounds(bounds),info.Id));
                Shield(bounds);
                var tint=!body.Alive?rose:hover?gold:mint;
                Box(bounds,Fade(ink,.87f),hover?gold:border);
                LabelAt(body.Name,38,y+16,16,white,false,0,153);
                LabelAt($"{V.Distance(Me.At,body.At):0} m",240,y+16,15,tint,false,-1);
                Meter(new(38,y+31,202,5),body.Hp/(float)body.MaxHp,tint);
                if(hover && body.Alive)Diamond(Local(Point(body.At,3.54f)),10/factor,gold);
                if(line>=3)break;
            }
        }
        foreach(var mark in scene.You.Markers)
        {
            int age=Now-mark.Until+360;
            var p=Point(mark.At,.32f);
            var pin=new Vector2(Math.Clamp(p.X,89,1352),Math.Clamp(p.Y,146,621));
            if(!Config.Reduced)DrawArc(pin,8+age%50*.45f,0,Tau,30,Fade(gold,1-(age%50)/50f),2.6f,true);
            Diamond(pin,11,gold);Diamond(pin,5,ink);
            TextAt(mark.Label,pin+Vector2.Up*29,15,pale,true,1,145,true);
        }
    }
}
