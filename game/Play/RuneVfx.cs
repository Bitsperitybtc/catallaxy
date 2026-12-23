using Godot;
using System;
using System.Linq;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// Shapes use the same positions and radii as the simulation. Decorative strokes
// fade outwards after contact; the thin, stationary rim is the last safe boundary.
internal partial class Overlay
{
    readonly GradientTexture2D glow=new() {
        Width=96,Height=96, Fill=GradientTexture2D.FillEnum.Radial,FillFrom=new(.5f,.5f),FillTo=new(1,.5f),
        Gradient=new Gradient {Offsets=[0,.18f,.54f,1],
            Colors=[Colors.White,new Color(1,1,1,.62f),new Color(1,1,1,.116f),new Color(1,1,1,0)]}};
    Vector2 Point(V p,float y=0)=>Game.Screen(p,y);
    Vector2 Offset(V p)=>new Vector2(p.X,p.Y*Sin(Game.Tilt))*Game.Zoom;
    // Exact at any depth. For edges that decide who is hit.
    Vector2 Offset(V p,V at)=>Point(at+p)-Point(at);
    bool OnScreen(V p,float padding=80)
    {
        Vector2 xy=Point(p);
        return xy.X>=-padding && xy.X<1440+padding && xy.Y>=-padding && xy.Y<810+padding;
    }
    void Light(Vector2 p,float r,Color color)
    {
        if(Config.Reduced || r<.2f)return;
        DrawTextureRect(glow,new Rect2(p-Vector2.One*r,Vector2.One*2*r),false,color);
    }

    Vector2[] Ring(V p,float r,float y=0,int segments=36,float start=0,float arc=Tau)
    {
        var line=new Vector2[segments+1];
        for(int i=0;i<=segments;i++)
        {
            float a=start+arc*i/segments;
            line[i]=Point(p+new V(Cos(a),Sin(a))*r,y);
        }
        return line;
    }
    // Everything on the ground goes to the ground, below the figures.
    internal Seals? Ground;
    bool threat;
    float due;
    SealStyle Manner(float fill,bool flight=false)=>fill<=0?SealStyle.Range:threat?SealStyle.Foe:flight?SealStyle.Flight:SealStyle.Own;
    void Disc(V p,float radius,Color rim,float fill=.1f)=>Ground?.Put(p,p,radius,rim,Manner(fill),due);
    void Lane(V a,V b,float width,Color tint,float fill,float progress=0)=>
        Ground?.Put(a,b,width,tint,Manner(fill,V.DistanceSquared(a,b)>.0001f),progress);
    void Wedge(V at,V dir,float reach,float half,Color tint,float phase=0)=>
        Ground?.Put(at,at,reach,tint,threat?SealStyle.Foe:SealStyle.Own,phase,dir,half);

    void CircleScript(V at,float r,Color tint,float phase,bool detail)
    {
        Disc(at,r,tint,.085f);
        if(!detail)return;
        DrawPolyline(Ring(at,r*.78f,.04f,6,phase),Fade(tint,.63f),1.5f,true);
        DrawPolyline(Ring(at,r*.96f,.03f,3,-phase),Fade(tint,.4f),1.2f,true);
        for(int i=0;i<6;i++)
        {
            float t=phase+i*Tau/6;
            V d=new(Cos(t),Sin(t));
            Diamond(Point(at+d*r,.04f),i%2==0?4:2.5f,pale);
        }
    }

    void Forecast(Unit u)
    {
        var a=u.Action;
        if(a.Ready || a.Impact<=Now || a.Landed || a.Slot==Slot.Basic)return;
        bool enemy=Sim.Enemies(Me,u);
        float phase=(Now-a.Start)/(float)Math.Max(1,a.Impact-a.Start);
        Color tint=enemy?new("ff4a3c"):aqua;
        threat=enemy;due=phase;
        try{Foretell(u,a,phase,tint);}
        finally{threat=false;due=0;}
    }
    void Foretell(Unit u,ActionState a,float phase,Color tint)
    {
        bool enemy=threat;
        float fill=.064f+.161f*phase;
        if(Species.All.TryGetValue(u.Kind,out var creature))
        {
            ForecastWild(u,creature,phase,tint,fill);
            return;
        }
        if(u.Kind==Kind.Trainer)
        {
            Lane(a.Origin,a.Goal,.85f,tint,fill,phase);
            return;
        }
        if(u.Kind==Kind.Iven && a.Slot is Slot.W or Slot.E or Slot.R)return;
        if(a.Slot==Slot.R && (u.Kind==Kind.Liora || u.Kind==Kind.Kael && a.Step==ActionStep.Follow))return;
        if(u.Kind==Kind.Liora && a.Slot==Slot.E && u==Me)return;
        if(u.Kind==Kind.Liora && u.Build.Technique(a.Slot)==3)
        {
            float bearing=Atan2(a.Direction.Y,a.Direction.X);
            var fan=Ring(a.Origin,7.88f,.03f,18,bearing-Battle.FanAngle,Battle.FanAngle*2);
            DrawPolyline(fan,tint,1.8f,true);
            Line(Point(a.Origin),fan[0],tint);Line(Point(a.Origin),fan[^1],tint);
            return;
        }
        if(PartnerForecast(u,a,tint,phase,fill) || TwilightWarning(u,a,tint,phase,fill))return;
        if(u.Kind==Kind.Sera && a.Slot is Slot.Q or Slot.W or Slot.E or Slot.R)return;
        if(u.Kind==Kind.Kael && a.Slot==Slot.R)
        {
            DrawPolyline(Ring(u.At,1.7f-.91f*phase,.04f,20),gold,2.4f,true);
        }
        else if(u.Player && (enemy || a.Impact-a.Start>=11))
        {
            var spec=Sim.Description(u,a.Slot,a.Step);
            DrawShape(u,u.Kind==Kind.Kael && a.Slot==Slot.Q?a.To:a.Origin,a.Direction,a.Goal,spec,tint,fill,phase);
        }
    }

    void DrawShape(Unit u,V origin,V dir,V target,Skill skill,Color color,float fill,float phase)
    {
        switch(skill.Shape)
        {
            case Shape.Ray or Shape.Charge:
                Lane(origin,origin+dir*skill.Reach,skill.Width,color,fill,phase);break;
            case Shape.Arc:
                Wedge(origin,dir,skill.Reach,skill.Width,color,phase);break;
            case Shape.Disc or Shape.Ally:
                Disc(target,skill.Width,color,fill);break;
            case Shape.Dash:
                Line(Point(origin),Point(target),color,2);
                Disc(target,.51f,color,fill);break;
        }
    }

    // What the two sheets aim. Each area is the one the rules will use.
    Color SkillTone(Slot slot)=>Me.Build.Sheet?slot==Slot.Dodge?white:Me.Kind==Kind.Nyra?new Color("a9c4f2"):Tone(Battle.Skilled(Me,slot)):
        slot switch {Slot.Q=>gold,Slot.W=>mint,Slot.E=>aqua,Slot.R=>new("ff9960"),Slot.D=>cold,Slot.F=>new("e195d3"),_=>white};
    void Prey(Unit? v,Color tone)
    {
        if(v!=null)Disc(v.At,v.Radius+.4f,tone);
    }
    bool SheetAim(Slot slot,Skill info,Color tone)
    {
        if(!Me.Build.Sheet || slot==Slot.Dodge)return false;
        var goal=Battle.Limit(Me.At,Game.Aim,info.Reach);
        var dir=Battle.Normal(Game.Aim-Me.At,Me.Face);
        bool turned=Input.IsKeyPressed(Key.Shift);
        if(Me.Kind==Kind.Nyra)
            switch(Battle.Skilled(Me,slot))
            {
                // The thread draws its own way, see NightArt.cs.
                case Art.Hook or Art.Veil or Art.Parry:return true;
                // So do the bent throw and the mirror.
                case Art.Cut or Art.Shade when Me.Holding==slot && Now-Me.DrawFrom>=Battle.TapTime:return true;
                case Art.Cut:Lane(Me.At,Me.At+dir*info.Reach,info.Width,tone,.1f);return true;
                case Art.Shade:Disc(goal,.6f,tone);return true;
                case Art.Rift:
                    Disc(goal,info.Width,tone);Disc(goal,.95f,tone);
                    foreach(var f in Sim.Answering(Me,goal))Disc(f.A,Battle.AnswerRadius(f),tone);
                    return true;
                case Art.Steal:Prey(Sim.Prey(Me,Game.Aim,Game.Focus,info.Reach),tone);return true;
                case Art.Venom:if(Sim.Shadow(Me) is {} shade)Disc(shade.A,Battle.CoatRange,new Color("7fcf4a"));return true;
                default:return false;
            }
        switch(Battle.Skilled(Me,slot))
        {
            case Art.Bulwark or Art.Blaze:
                var (a,b)=Battle.Outline(Me,goal,info.Width,turned);
                Lane(a,b,Battle.Skilled(Me,slot)==Art.Blaze?.5f:.36f,tone,.1f);return true;
            // Once the water is there, the ring is the jet inside it.
            case Art.Flood:
                if(Me.Well>0 && Sim.Fields.Find(f=>f.Id==Me.Well) is {} well)Disc(Battle.Limit(well.A,Game.Aim,well.Radius),Battle.JetRadius+.03f*Me.Build.Rank(Art.Flood)+(Me.Build.Rank(Art.Flood)>=4?.25f:0),tone);
                else Disc(goal,info.Width,tone);
                return true;
            case Art.Rock when Me.Stones>0 || Me.Holding==slot && Battle.Charged(Me,Now-Me.DrawFrom)>0:Disc(Me.At,Me.Stones>0?Battle.SunderReach:Battle.GirdReach,tone);return true;
            case Art.Rock or Art.Vortex:Disc(goal,info.Width,tone);return true;
            case Art.Concord:
                Disc(goal,info.Width,tone);
                var choir=Sim.Choir(Me,goal,info.Width);
                if(Battle.Kinds(choir)>=Battle.CometKinds)Disc(goal,Battle.ConcordCore,tone);
                foreach(var voice in choir)
                    if(voice.A==voice.B)Disc(voice.A,voice.Radius,SpellArt.Dye(voice.Kind));else Lane(voice.A,voice.B,voice.Radius,SpellArt.Dye(voice.Kind),.1f);
                return true;
            case Art.Orbs when Sim.OnSelf(Me,Game.Aim):Prey(Me,mint);return true;
            case Art.Orbs:Prey(Sim.OrbTarget(Me,Game.Aim,Game.Focus,slot),tone);return true;
            case Art.Bolt:if(Sim.BoltTarget(Me,Game.Aim,Game.Focus,slot) is {} node)Disc(node.At,.9f,tone);return true;
            case Art.Spring or Art.Shell:Prey(Sim.BlessTarget(Me,Game.Aim,Game.Focus,slot),tone);return true;
            case Art.Gale:Disc(goal,.55f,tone);return true;
            default:return false;
        }
    }

    void IronRim(V at,Color tint)
    {
        float r=Sqrt(Sim.Ground is Catallaxy.World.Ring?Catallaxy.World.Ring.PostRangeSquared:
            Province.PostRangeSquared);
        Disc(at,r,tint);
    }
    void AnchorHint()
    {
        if(Game.Demo || !Me.Alive || Pad.Aiming!=Slot.None || Pad.Panel!=Layer.Game ||
            OverUi(Game.Pointer) || !Sim.Ground.Hook(Game.Aim,out var post))return;
        bool hunter=Me.Kind==Kind.Kael;
        bool cat=Me.Kind==Kind.Fenna;
        if(!hunter && !cat)return;
        bool trained=hunter?Me.Build.C>=2:Me.Build.First==3 || Me.Build.Second==3;
        if(!trained && Game.Room==null)return;
        bool close=V.DistanceSquared(Me.At,post)<3;
        if(close && Me.InCombat(Now))return;
        var tone=trained?gold:muted;
        IronRim(post,tone);
        if(Pad.AttackHeld || Me.InCombat(Now))return;
        string label=hunter?trained?Keys.Label(Button.E)+"   Kettenanker":"Anker   ·   Kettenjäger II":
            trained?Keys.Label(Me.Build.First==3?Button.D:Button.F)+"   Deckung":"Deckung   ·   Buschlauf";
        var loc=Point(post,1.01f);
        var width=Length(label,15)+24;
        loc.X=Math.Clamp(loc.X,16+width*.5f,1424-width*.5f);
        Box(new(loc.X-width*.5f,loc.Y-17,width,31),Fade(ink,.92f),Fade(tone,.82f));
        LabelAt(label,loc.X,loc.Y-1,15,tone,false,1);
    }
    void Battlefield()
    {
        AnchorHint();
        if(Me.Kind==Kind.Kael && Me.Alive)SideGuide();
        if(Me.Kind==Kind.Iven && Me.Alive)LoomGuide();
        if(Me.Kind==Kind.Sera && Me.Alive)SongGuide();
        if(Me.Kind==Kind.Kael && Pad.Aiming!=Slot.None)SwordAim(Pad.Aiming);
        else if(Me.Kind==Kind.Iven && Pad.Aiming!=Slot.None)LoomAim(Pad.Aiming);
        else if(Me.Kind==Kind.Sera && Pad.Aiming!=Slot.None)SongAim(Pad.Aiming);
        else if(Pad.Aiming==Slot.Q && Me.Kind==Kind.Liora && Me.Build.C<4)DrawBowLine();
        else if(Pad.Aiming!=Slot.None)
        {
            var info=Sim.Description(Me,Pad.Aiming,Sim.Next(Me,Pad.Aiming));
            var tone=SkillTone(Pad.Aiming);
            Disc(Me.At,info.Reach,Fade(tone,.8f),0);
            if(!SheetAim(Pad.Aiming,info,tone))
                DrawShape(Me,Me.At,Battle.Normal(Game.Aim-Me.At,Me.Face),
                    Battle.Limit(Me.At,Game.Aim,info.Reach),info,tone,.14f,0);
        }
        foreach(var f in Sim.Fields)
        {
            if(f.End<=Now || !OnScreen(f.Kind==FieldKind.Harmonic?f.A:(f.A+f.B)/2,500))continue;
            var owner=Sim.Actors[f.Owner];
            bool enemy=Sim.Enemies(Me,owner);
            var c=enemy?rose:aqua;
            threat=enemy;
            if(Crowded && owner!=Me && f.Source!=Slot.R && !enemy)
            {
                if(f.Kind is FieldKind.Footprints or FieldKind.Mirage or FieldKind.Shadow or FieldKind.Tracks or FieldKind.Search or FieldKind.Telltale or FieldKind.Lullaby)continue;
                if(f.Kind is FieldKind.Heal or FieldKind.Refrain or FieldKind.Song or FieldKind.Mender or FieldKind.Refuge or FieldKind.Rune or FieldKind.Echo)
                {
                    if(f.Radius>0)Disc(f.A,f.Radius,Fade(mint,.49f),0);
                    continue;
                }
            }
            float t=(Now-f.Born)*.023f;
            if(TwilightField(f,owner,enemy) || PartnerField(f,owner,enemy))continue;
            switch(f.Kind)
            {
                default:RoleField(f,owner,enemy);break;
                case FieldKind.Cutmark:if(owner==Me)Notch(f);break;
                case FieldKind.Standard:if(owner==Me)HomeGuide(f);break;
                case FieldKind.Thorns:RootWall(f);break;
                case FieldKind.Harmonic:Toll(f);break;
                case FieldKind.Flame or FieldKind.Steam:Boil(f);break;
                case FieldKind.Pollen:Pollen(f);break;
                case FieldKind.Rockfall:Scree(f);break;
                case FieldKind.Dome:
                    Meter(new(Point(f.A,2.1f)-new Vector2(26,0),new(52,5)),f.Health/(float)Battle.DomeHealth,c);
                    break;
                case FieldKind.Rune or FieldKind.Strand or FieldKind.Surge or FieldKind.Convergence or FieldKind.Prism:
                    break;
                case FieldKind.Snare:
                    Snare(f,enemy,owner==Me);break;
                case FieldKind.Ward or FieldKind.Crosswind:
                    if(owner.Kind!=Kind.Iven)CircleScript(f.A,f.Radius,c,t*.3f,!Config.Reduced);
                    break;
            }
        }
        threat=false;
        foreach(var u in Sim.Actors)
        {
            if(!u.Alive || !Game.Figures.TryGetValue(u.Id,out var model) || !model.Parent.Visible || !OnScreen(u.At,310))continue;
            if(u==Me || Game.Focus==u.Id)
            {
                Disc(u.At,.66f,u==Me?Fade(mint,.8f):gold,0);
                if(u==Me)Diamond(Point(u.At+u.Face*.84f),3.7f,mint);
            }
            bool own=u==Me || u.Id==Game.Focus;
            bool danger=u.Side!=Me.Side;
            bool signature=u.Action.Slot==Slot.R && !u.Action.Ready;
            if(Crowded && !own && !danger && !signature)continue;
            if(u.Shield>0 && (!Crowded || own) || u.Kind!=Kind.Kael && (u.Parry>Now || u.Guard>Now || u.Catch>Now))
            {
                var point=Point(u.At,1.16f);
                var color=u.Parry>Now?gold:mint;
                DrawArc(point,Game.Zoom*1.25f,-2.61f,2.41f,36,Fade(color,.73f),2,true);
                Diamond(point+Vector2.Up*Game.Zoom*1.27f,6,color);
            }
            if(u.LinkEnd>Now && u.Kind!=Kind.Kael)
            {
                V other=Sim.Live(u.Link,out var target)?target.At:u.LinkAt;
                Rope(model.Body!=null?Game.Screen(model.Body.Hand):Point(u.At,1),Point(other,1.05f),gold);
            }
            if(u.Kind==Kind.Cairn && (u.Target>=0 || Game.Focus==u.Id))
            {
                float a=Atan2(u.Face.Y,u.Face.X);
                DrawPolyline(Ring(u.At,1.42f,.044f,22,a-1.63f,3.26f),gold,2.77f,true);
                if(u.Action.Step==ActionStep.Smash && !u.Action.Ready)
                {
                    DrawPolyline(Ring(u.At,1.42f,.044f,20,a+PI-1.337f,2.674f),mint,3.18f,true);
                    for(int i=-1;i<=1;i++)Diamond(Point(u.At-Battle.Rotate(u.Face,.57f*i)*1.42f),4,mint);
                }
            }
            if(u.Kind==Kind.Crab && u.Action.Landed)Crack(u);
            PartnerAura(u);TwilightAura(u);
            RoleAura(u,model);
            Forecast(u);
            if(u.Kind is not (Kind.Kael or Kind.Iven or Kind.Nyra or Kind.Thessa) && ((!Config.Reduced && (!Crowded || signature || own)) || u==Me))Trail(model);
        }
        foreach(var s in Sim.Shots)
        {
            if(!OnScreen(s.At))continue;
            var owner=Sim.Actors[s.Owner];
            if(owner.Kind==Kind.Iven || s.Kind is ShotKind.Crescent or ShotKind.Homing or ShotKind.Ember or ShotKind.Magma or ShotKind.Mote or ShotKind.Orb or ShotKind.Thread)continue;
            if(owner.Kind==Kind.Kael && s.Kind is ShotKind.Chain or ShotKind.Riposte)continue;
            var color=Sim.Enemies(Me,owner)?rose:owner.Kind switch {Kind.Kael or Kind.Sera=>gold,Kind.Liora=>mint,_=>aqua};
            var p=Point(s.At,1.17f);
            if(PartnerShot(s,owner) || RoleShot(s,color))continue;
            if(s.Kind==ShotKind.Chain && Game.Figures.TryGetValue(owner.Id,out var model) && model.Body!=null)
                Rope(Game.Screen(model.Body.Hand),p,color);
            else
            {
                var start=Point(s.At-s.Velocity*3,1.17f);
                Line(start,p,Fade(color,.49f),7);Line(start,p,pale,2.1f);
            }
            Light(p,31,Fade(color,.91f));Diamond(p,s.Child?5:9,color);Diamond(p,4,pale);
        }
        foreach(var e in Game.Feedback)
        {
            if(Crowded && e.Actor!=Me.Id && e.Target!=Me.Id &&
                e.Slot!=Slot.R && e.Spark is not (Spark.Burst or Spark.Guard or Spark.Counter or Spark.Break))continue;
            if(OnScreen(e.At,220))Sparkles(e);
        }
    }

    void Rope(Vector2 from,Vector2 to,Color color)
    {
        Line(from,to,ink,3.8f);
        int n=(int)(from.DistanceTo(to)/7);
        if(n==0)return;
        for(int i=0;i<n;i++)Line(from.Lerp(to,i/(float)n),from.Lerp(to,(i+.78f)/n),color,i%2==0?2.4f:3.2f);
    }
    void Trail(Puppet p)
    {
        Vector2 grip=default,tip=default;
        foreach(var knot in p.Trail)
        {
            var a=Game.Screen(knot.Grip);var b=Game.Screen(knot.Tip);
            if(tip!=default && tip.DistanceSquaredTo(b)>.06f)
            {
                float x=(Now-knot.Born)/8f;
                var c=Fade(p.Kind==Kind.Orren?gold:p.Kind==Kind.Fenna?laurel:aqua,(1-x)*.43f);
                Triangle(tip,b,grip,c);Triangle(grip,a,b,c);
                Line(tip,b,Fade(pale,1-x),2.65f);
            }
            tip=b;grip=a;
        }
    }
    void Triangle(Vector2 a,Vector2 b,Vector2 c,Color tint)
    {
        // These are already triangles. Retriangulating thin subpixel
        // splinters at high screen coordinates loses their winding.
        if(Abs((b-a).Cross(c-a))>.1f)
            DrawPrimitive((ReadOnlySpan<Vector2>)[a,b,c],[tint,tint,tint],[],null!);
    }
    void Sparkles(Flash f)
    {
        int age=Now-f.Tick;
        if(age<0)return;
        var source=Sim.At(f.Actor);
        bool friend=source?.Side==Me.Side;
        Color col=!friend?rose:source?.Kind==Kind.Nyra?lilac:source?.Kind is Kind.Kael or Kind.Orren?gold:aqua;
        float px=Game.Zoom;
        bool detailed=!Config.Reduced && (f.Actor==Me.Id || f.Target==Me.Id || !Crowded && V.DistanceSquared(Me.At,f.At)<180);
        var p=Point(f.At,1.35f);
        if(f.Spark==Spark.Burst && source?.Kind==Kind.Kael && Game.Figures.TryGetValue(source.Id,out var kael) &&
            kael.Body!=null && kael.Parent.Visible)
        {
            OathFlash(f,kael.Body,detailed,age);
            return;
        }
        if(f.Spark==Spark.Break && Sim.At(f.Target)?.Stunned>f.Tick)
        {
            SpellBreak(p,age,f.Target==Me.Id || f.Actor==Me.Id);
            return;
        }
        if(f.Spark is Spark.Contact or Spark.Heal or Spark.Absorbed or Spark.Slipped or Spark.Obstructed)
        {
            Response(f,age,detailed,friend);
            return;
        }
        if(PartnerFlash(f,source,friend,age))return;
        if(source?.Kind==Kind.Nyra && f.Spark is not (Spark.Break or Spark.Guard or Spark.Fall or Spark.Counter))return; // see NightArt.cs
        if(source?.Kind==Kind.Thessa && f.Spark is not (Spark.Break or Spark.Guard or Spark.Fall or Spark.Counter))return; // see ElementArt.cs
        if(source?.Kind is Kind.Iven or Kind.Sera && f.Spark is Spark.Burst or Spark.Cast)return;
        if(source?.Kind==Kind.Liora && f.Slot==Slot.R && f.Spark==Spark.Burst)return;
        if(f.Spark==Spark.Burst && source!=null && ValeHunts.Local(source.Kind))return;
        // Dragged along by a blade: the steel tells that already.
        if(f.Spark==Spark.Lunge && Game.Feedback.Any(c=>c.Tick==f.Tick && c.Spark==Spark.Contact && c.Target==f.Actor && Sim.At(c.Actor)?.Kind==Kind.Nyra))return;
        bool big=f.Spark==Spark.Burst;
        int duration=big?34:18;
        if(age>duration)return;
        float progress=age/(float)duration,fade=1-progress;
        if(f.Spark is Spark.Break or Spark.Contact or Spark.Guard or Spark.Counter or Spark.Burst or Spark.Fall or Spark.Cast)
        {
            if(f.Spark==Spark.Guard)col=mint;
            int n=big?30:f.Spark==Spark.Cast?5:12;
            float radius=big?2.68f:f.Spark==Spark.Cast?.54f:1.04f;
            Light(p,radius*px*1.45f*fade,Fade(col,fade));
            if(detailed)
            {
                for(int i=0;i<n;i++)
                {
                    var ray=Vector2.Right.Rotated(f.Tick*.047f+i*2.39f);
                    float length=px*radius*(.54f+.46f*Abs(Sin(i*47f)))*(.07f+Sqrt(progress));
                    var end=p+ray*length+Vector2.Down*(8*progress*progress);
                    Line(end-ray*px*fade*(big?.73f:.31f),end,Fade(i%3==0?pale:col,fade),1.2f+1.9f*fade);
                }
            }
            if(big || f.Spark==Spark.Guard)
            {
                Disc(f.At,radius*(.52f+progress),Fade(col,fade*.75f),0);

            }

        }
        else if(f.Spark is Spark.Lunge or Spark.Step or Spark.Dodge or Spark.Swap && detailed)
        {
            var dir=Battle.Normal(f.Direction,V.UnitX);
            for(int i=-1;i<=1;i++)
            {
                var basePoint=f.At+Battle.Side(dir)*i*.29f;
                Line(Point(basePoint,1.04f+i*.21f),Point(basePoint+dir*(1.9f+progress),1.04f+i*.21f),Fade(col,fade),fade*2+1);
            }
        }
        else if(f.Spark==Spark.Chain && f.Slot==Slot.Basic)Line(p,Point(f.At+f.Direction,1.28f),Fade(gold,fade),3);
    }
}
