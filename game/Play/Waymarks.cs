using Godot;
using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    Body? hiker;
    Node3D? practiceRoot;
    public void Lesson(Lesson? task,int time)
    {
        if(practiceRoot!=null)practiceRoot.Visible=task?.Slot==1;
        if(task?.Slot!=1)return;
        if(hiker==null)
        {
            practiceRoot=new();world.AddChild(practiceRoot);
            hiker=world.Guest(practiceRoot,Kind.Iven);
        }
        var state=traveller;
        state.At=task.At;
        state.Face=Battle.Normal(world.Hero.At-task.At,V.UnitY);
        hiker.Pose(state,time,false,"Wave",time%103);
    }
    readonly Unit traveller=new(0,Kind.Iven,1,default,Loadout.Template(2));
}
internal partial class Playfield
{
    public Body Guest(Node3D root,Kind kind)=>bank.Create(root,kind);
}
internal partial class Overlay
{
    void Directions(Snapshot scene)
    {
        var p=scene.You;var d=p.Data;
        bool camp=Province.Refuge(Me.At);
        if(!Me.Alive)return;
        bool show=Game.HoverStone(out var target) && (!Game.Demo || Options.Has("--stone-check")) && !OverUi(Game.Pointer);
        foreach(var stone in Province.Places)
        {
            bool hover=show && stone.Id==target.Id;
            var gap=V.Distance(Me.At,stone.At);
            if(!Province.StoneEnabled(stone.Id) || Me.InCombat(Now))continue;
            if(!hover && (gap>10 || gap>3 && d.Visited.Contains(stone.Id)))continue;
            var centre=Point(Landscape.Origin(stone),2.82f);
            var head=Point(Me.At,3.68f);
            if(Abs(head.X-centre.X)<(hover?228:151) && centre.Y>head.Y-54 && centre.Y<head.Y+48)
                centre.Y=head.Y-(hover?85:55);
            if(!hover)TextAt(stone.Name,centre,16,pale,true,1,206,true);
            else
            {
                var tip=Landscape.Approach(stone);
                Disc(tip,.42f,Fade(mint,.78f),.032f);
                string name=d.Home==stone.Id?"Rückkehrpunkt":d.Visited.Contains(stone.Id)?"Wegstein":"Neuer Wegstein";
                string walk=Keys.Label(Button.Move);
                string action=(walk=="RMB"?"Rechtsklick":walk)+"   ·   Hierher laufen";
                centre=new(Math.Clamp(centre.X,177,1263),Math.Clamp(centre.Y,138,646));
                Box(new(centre.X-164,centre.Y-44,328,65),Fade(ink,.957f),Fade(gold,.9f));
                TextAt(name+"   ·   "+stone.Name,centre+Vector2.Up*22,16,mint,true,1,308);
                TextAt(action,centre+Vector2.Down*3,15,pale,false,1,302);
            }
        }
        string label="",how="";
        if(p.Trial!=null)
        {
            var mark=p.Trial;
            bool wave=mark.Slot==1;
            var at=mark.At;
            CircleScript(at,wave?1.88f:1.28f,mint,Now*.022f,false);
            var anchor=Point(at,wave?3.5f:.87f);
            TextAt(wave?"Linde   ·   Übung":"Ankerpunkt",anchor,17,gold,true,1,204,true);
            label=Me.Kit!.Travel[mark.Slot].Name+" lernen";
            how=wave?"Lauf zu Linde und winke mit "+Keys.Label(Button.Beckon)+".":"Ziele auf den Ring und markiere ihn mit "+Keys.Label(Button.Ping)+".";
        }
        else if(Me.InCombat(Now))
        {
            if(d.Level==1)
            {
                label="Angriff und Ausweichen";
                how=Keys.Label(Button.Q)+"   zum Ziel      "+Keys.Label(Button.Dodge)+"   aus der Warnung";
            }
        }
        else if(Game.LookingForBridge && Me.At.X is >775 and <818)
        {
            label="Schieferbruch   ·   Probe mit zwei Bots";
            bool iron=scene.People.Offers.Any(o=>o.Kind==Service.Span && o.Near(Me.At));
            bool help=scene.People.Offers.Any(o=>o.Kind==Service.Guide && o.Near(Me.At));
            how=iron?Keys.Label(Button.Use)+"   Steg prüfen oder über die Brücke.":
                p.EscortEnd>Now?"Folge Kael zu den beiden Eisenringen.":
                help?Keys.Label(Button.Use)+"   Kael bietet Geleit an.":"Die große Brücke liegt im Norden.";
        }
        else if(Me.Kind==Kind.Kael && (d.WorldSkills&4)!=0 && Province.ClosestSpan(Me.At) is >=0 and var crossing &&
            !scene.People.Offers.Any(o=>o.Kind==Service.Span && o.Near(Me.At)))
        {
            label=Province.Crossings[crossing].Name+"   ·   Eisenringe";
            how=Keys.Label(Button.Travel)+"   Hier kannst du einen Steg spannen.";
        }
        else if(!Game.InMatch && Me.At.X is >628 and <785 && Me.At.Y<120 &&
            (Me.At.X<646 || Me.At.X>768 || Province.Talus(Me.At)))
        {
            label=Province.Talus(Me.At)?"Geröll   ·   Langsamer Tritt":"Abzweig zum Höhenweg";
            how="Die roten Wimpel führen um das Geröll.";
        }
        else if(Game.Land?.Occupied is {} room)
        {
            label=room.Name;
            how=Keys.Label(Button.Use)+"   Mit "+room.Room.Host+" sprechen";
        }
        else if(Game.Threshold() is {} home)
        {label=home.Name;how=Keys.Label(Button.Use)+"   Eintreten";}
        else if(!Game.InMatch && Me.At.X<Bellvale.Join && Lake.Surface(Me.At) &&
                AuenTip(d) is {} tip)
        {label=tip.Title;how=tip.Line;}
        else if(d.Sheeted && Sheet.Spent(d.Build)<Sheet.ArtPoints(Sheet.Job(d.Experience)))
        {
            label="Skillpunkte frei";
            how=Keys.Label(Button.Book)+"   Skills öffnen oder das + über der Leiste";
        }
        else if(!d.Sheeted && (d.Learned==0 || d.Build.Points<d.Budget || Mastery.Open(d)>0))
        {
            label=d.Learned==0?"Das erste Technikpaar":"Mehr Meisterschaft";
            how=camp?Keys.Label(Button.Book)+"   Talente und Techniken wählen":"Am Wegstein mit "+Keys.Label(Button.Book)+" lernen.";
        }
        else if(camp && (Mastery.CanStudy(d,1) && Mastery.Missing(d,1) || Mastery.CanStudy(d,2) && Mastery.Missing(d,2)))
        {label="Eine Wegprobe wartet";how=Keys.Label(Button.Use)+"   Weltfähigkeit lernen";}
        else if(Me.At.X is >113 and <166 && !d.Visited.Contains(Stone.Shrine))
        {label="Nasse Pfoten";how="Eine Spur führt am Ostufer nach Norden.";}
        if(label.Length==0)return;
        using var note=Dock(new(24,641));
        Box(new(24,566,361,75),Fade(ink,.867f),border);
        LabelAt(label,42,588,18,pale,true,0,324);
        LabelAt(how,42,618,16,muted,false,0,324);
    }
}
