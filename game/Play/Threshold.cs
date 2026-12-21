#nullable enable
using System;
using System.Collections.Generic;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    // Each viewer lifts their own roof. The hall, host, street and other
    // visitors remain in the very same frame as the outdoor body.
    sealed class Lodging(Bellhouse home,MeshInstance3D shell,ShaderMaterial surface)
    {
        public readonly Bellhouse Plan=home;
        public readonly MeshInstance3D Shell=shell;
        public readonly ShaderMaterial Surface=surface;
        public Node3D? Staging;
        public float Open;
        public Node3D? Wheel,Grinder,Pendulum;
        public ShaderMaterial? Dial,Stove;
        public Resident? Host;
        public Fishsign? Fish;
    }
    readonly List<Lodging> lodgings=[];
    void Furnish(Lodging item)
    {
        var home=item.Plan;
        var stage=item.Staging=new Node3D{Position=Clearing.Ground(home.At),
            RotationDegrees=P(0,home.Yaw,0),Scale=Vector3.One*home.Scale,Visible=false};
        world.AddChild(stage);
        var j=new Joinery(WorkshopFor(home));
        j.Parlour(home);
        item.Host=world.Host(stage,home);
        var floor=j.Place(stage);
        var paintwork=Dress(floor,default,false,.795f);
        paintwork.SetShaderParameter("indoor",true);
        paintwork.SetShaderParameter("curb",.923f);
        faces.Add(new(paintwork,home.At,.581f,new(4.2f,3.8f)));
        if(home.Id is HomeId.Inn or HomeId.Kiln)item.Stove=paintwork;
        if(home.Id==HomeId.Guild)
        {
            var f=Array.Find(home.Room.Items,a=>a.Type==Fitting.Clock);
            var position=P(f.X,.028f,f.Z);
            var pend=item.Pendulum=new Node3D{Position=position+P(0,.888f,.271f)};
            stage.AddChild(pend);
            var a=new Joinery(House.Guild);
            a.SwingingBob();
            Dress(a.Place(pend),default,false,.807f);
            var clock=new Joinery(House.Guild);
            clock.SmallClock();
            var mesh=clock.Place(stage);
            item.Dial=Dress(mesh,default,false,.8f);
            mesh.Scale=Vector3.One*.469f;
            mesh.Position=position+P(0,1.274f-.469f*Joinery.clockY,.261f);
        }
        if(home.Id==HomeId.Mill)
        {
            item.Fish=MillFish(stage);
            foreach(bool upright in new[]{true,false})
            {
                var j2=new Joinery(House.Mill);
                j2.Gear(upright);
                var spin=new Node3D();
                stage.AddChild(spin);
                var gear=j2.Place(spin);
                Dress(gear,default,false,.91f);
                if(upright)
                {
                    spin.Position=P(1.38f,1.009f,-.851f);
                    gear.Rotation=P(0,PI/2,0);
                    item.Wheel=spin;
                }
                else
                {
                    spin.Position=P(1.33f,.789f,-.181f);
                    gear.Rotation=P(-PI/2,0,0);
                    item.Grinder=spin;
                }
            }
        }
    }
    static House WorkshopFor(Bellhouse home)=>Enum.Parse<House>(home.Id.ToString());

    internal IEnumerable<string> PrepareRooms()
    {
        foreach(var room in lodgings)
        {
            yield return room.Plan.Id==HomeId.Lodge?"Die Farnlichtung":"Gute Stuben und Werkstätten";
            Furnish(room);
        }
    }

    bool housesStarted;
    internal Bellhouse? Occupied;
    void OpenHouse(V player,int time)
    {
        var entered=Bellhouse.HouseAt(player);
        if(housesStarted && entered!=null && entered!=Occupied)world.HouseChime(entered);
        Occupied=entered;
        bool prepared=false;
        foreach(var room in lodgings)
        {
            var h=room.Plan;
            if(room.Open==0 && V.DistanceSquared(h.At,player)>18*18)continue;
            if(room.Staging==null)
            {
                if(world.OnlineMode && h!=entered && (prepared || !firstVisit || world.Clock<28) &&
                    V.DistanceSquared(h.Apron,player)>8*8)continue;
                Furnish(room);
                prepared=true;
            }
            var p=h.Model(player);
            // Begin the reveal as the head crosses the lintel. Walking
            // parallel to the street, even along the south wall, is quiet.
            bool opening=h==entered || p.Y>=Bellhouse.Depth && p.Y<Bellhouse.Depth+.582f &&
                Abs(p.X)<h.Jamb+.127f;
            float target=opening?1:0;
            if(room.Open!=target)
            {
                room.Open=world.Config.Reduced || !housesStarted?target:Mathf.MoveToward(room.Open,target,opening?.103f:.066f);
                room.Surface.SetShaderParameter("unroof",room.Open);
                room.Shell.Visible=room.Open<1;
                room.Staging!.Visible=room.Open>0;
            }
            if(room.Open>0)room.Host!.Visit(player,time,h==entered,world.Conversation==h);
            if(room.Open>0 && room.Stove!=null)room.Stove.SetShaderParameter("stove_clock",world.Config.Reduced?1f:time/60f+1);
            if(room.Dial!=null && room.Open>0)
            {
                room.Pendulum!.Rotation=P(0,0,.151f*Sin(time*PI/60));
                room.Dial.SetShaderParameter("hands",new Vector2(time%3600*(Tau/3600),time%43200*(Tau/43200)+5.24f));
            }
            if(room.Wheel!=null && room.Open>0)
            {
                room.Fish!.Lift(time,world.Config.Reduced);
                room.Wheel.Rotation=P(-time*WheelStep,0,0);
                room.Grinder!.Rotation=P(0,time*WheelStep*4/3,0);
            }
        }
        housesStarted=true;
    }
}
internal partial class Playfield
{
    int lastDoorNote=-82;
    internal void HouseChime(Bellhouse h)
    {
        if(Muted || Config.Ambience==0 || Clock-lastDoorNote<72)return;
        audio.Play(h.Id==HomeId.Guild?Cue.PathChime:Cue.Lintel,.78f*Config.Ambience);
        lastDoorNote=Clock;
    }
    float? streetZoom;
    float roomZoom;
    void Magnify(float direction)
    {
        float v=Math.Clamp(Lens.Size+direction,7,31);
        if(streetZoom.HasValue && Land?.Occupied!=null)roomZoom=v;
        else streetZoom=null;
        Lens.Size=v;
    }
    void RoomCamera(ref Vector3 center,bool reset)
    {
        if(Land==null || !OnlineMode && !Options.Has("--house-walk") && !Options.Has("--rooms"))return;
        if(Land.Occupied is {} h)
        {
            if(!streetZoom.HasValue)
            {
                streetZoom=Lens.Size;
                roomZoom=Min(Lens.Size,10.48f*h.Scale/1.53f);
            }
            center=center.Lerp(Clearing.Ground(h.At,.69f),.612f);
            Lens.Size=reset || Config.Reduced?roomZoom:Mathf.Lerp(Lens.Size,roomZoom,.094f);
        }
        else if(streetZoom is float outside)
        {
            Lens.Size=reset || Config.Reduced?outside:Mathf.Lerp(Lens.Size,outside,.091f);
            if(Abs(Lens.Size-outside)<.028f){Lens.Size=outside;streetZoom=null;}
        }
    }

    internal bool HoverDoor(out Bellhouse h,out bool leaving)
    {
        h=null!;leaving=false;
        if(Land==null || InMatch || !Hero.Alive || Focus>=0 && Sim.At(Focus) is Unit enemy && Sim.Enemies(Hero,enemy)
           || Pad.Panel!=Layer.Game || Pad.Aiming!=Slot.None || Input.IsKeyPressed(Key.Ctrl))return false;
        foreach(var home in Bellhouse.All)
        {
            if(V.DistanceSquared(home.At,Hero.At)>38*38)continue;
            bool inside=Land.Occupied==home;
            V step=home.Ground(new(0,Bellhouse.Depth+(inside?.152f:.203f)));
            var q=(Pointer-Screen(step,home.Scale*(inside?.08f:.824f)))/(Zoom*home.Scale);
            if(Abs(q.X)>(inside?.79f:.701f) || Abs(q.Y)>(inside?.406f:.748f))continue;
            h=home;leaving=inside;return true;
        }
        return false;
    }
    HomeId? checkDoor;
    void CheckDoorSight(bool first)
    {
        if(first)
        {
            checkDoor=null;
            foreach(var h in Bellhouse.All)
            {
                var point=Screen(h.Ground(new(0,Bellhouse.Depth+.203f)),h.Scale*.824f);
                GD.Print($"DOOR_AT {h.Id} {point.X:F0} {point.Y:F0}");
            }
        }
        var room=Land?.Occupied;
        if(checkDoor==room?.Id)return;
        checkDoor=room?.Id;
        if(room!=null)GD.Print($"ROOM_ENTER {room.Id} {Hero.At}");
        else GD.Print("ROOM_LEAVE");
    }

    internal Bellhouse? Threshold()
    {
        if(Land==null || Land.Occupied!=null || InMatch || !Hero.Alive || Hero.InCombat(Time))return null;
        foreach(var h in Bellhouse.All)
        {
            if(V.DistanceSquared(Hero.At,h.Door)>8.41f)continue;
            var p=h.Model(Hero.At);
            if(p.Y>Bellhouse.Depth && Abs(p.X)<=.996f)return h;
        }
        return null;
    }
    internal void WalkToDoor(Bellhouse h,bool leaving)
    {
        searching=chasing=draggingGround=false;
        V end=leaving?h.Apron:h.Landing(Sim,Hero);
        entering=!leaving && end==h.Hall?h:null;
        if(!PlanWalk(end)){Note("Der Weg zur Tür ist versperrt.");return;}
        AcknowledgedClick=Clock;
        Destination=ClickPoint=PathOrder.End;Shortened=PathOrder.Adjusted;
    }
}

internal partial class Overlay
{
    void ShowThresholds()
    {
        if(Game.Land==null || Pad.Panel!=Layer.Game || Game.InMatch || !Me.Alive ||
            Game.Demo && !Options.Has("--rooms") && !Options.Has("--house-walk"))return;
        if(Game.Land.Occupied is {} inside && !Me.InCombat(Now))HostName(inside);
        bool hover=Game.HoverDoor(out var hovered,out bool exit) && !OverUi(Game.Pointer);
        foreach(var h in Bellhouse.All)
        {
            if(!OnScreen(h.Door))continue;
            bool leaving=Game.Land.Occupied==h;
            var point=Point(h.Ground(new(0,Bellhouse.Depth+.235f)),leaving?.11f:1.04f*h.Scale);
            if(hover && h==hovered)
            {
                string key=Keys.Label(Button.Move);
                string button=key=="RMB"?"Rechtsklick":key;
                var text=exit?"Zurück auf die Straße":"Eintreten";
                var panel=point+Vector2.Up*(exit?63:Game.Zoom*h.Scale*.74f+47);
                panel=new(Math.Clamp(panel.X,169,1271),Math.Clamp(panel.Y,127,642));
                Box(new(panel.X-148,panel.Y-32,296,62),Fade(ink,.958f),gold);
                TextAt(h.Name,panel+Vector2.Up*12,18,gold,true,1,279);
                TextAt(button+"   ·   "+text,panel+Vector2.Down*11,15,pale,false,1,277);
                Disc(h.Door,.56f,Fade(mint,.88f),.113f,2);
            }
            else if(leaving)
            {
                var place=point+Vector2.Down*20;
                TextAt("Ausgang",place,15,pale,true,1,122,true);
            }
            else if(V.DistanceSquared(Me.At,h.Door)<14*14 && !Me.InCombat(Now))
            {
                var m=Point(h.Ground(new(0,Bellhouse.Depth+.2f)),1.837f*h.Scale);
                if(m.DistanceSquaredTo(Point(Me.At,2.1f))<66*66)continue;
                Diamond(m,5,ink);Diamond(m,3.11f,gold);
            }
        }
    }
}
