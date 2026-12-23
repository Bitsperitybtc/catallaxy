#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

public static partial class Catalog
{
    // Numbers per rank live in the rules below. These rows carry the names,
    // the shapes for the input layer and the advice for both sides.
    static readonly Hero Thessa=new("Elementarmagierin","Stein steht, Wasser leitet, Wind friert, Feuer sprengt und der Blitz entlädt alles. Viele Zauber haben beim Halten eine zweite Form.","ff9b52",880,5.75f,34,40,7.2f,
    [
        new("Glutlanze",ElementBook.Arts[0].Idea,Shape.Ray,5,15,84,9,.36f,"Quer zur Flugbahn laufen, während sie auflädt",Holds:true),
        new("Quell",ElementBook.Arts[1].Idea,Shape.Disc,5,15,390,7,1.5f,"Den Teich verlassen, bevor der Strahl kommt",Holds:true),
        new("Steinring",ElementBook.Arts[2].Idea,Shape.Disc,5,15,470,7,1.3f,"Mit schwachen Schüssen die Steine verbrauchen, erst dann angreifen",Holds:true),
        new("Weltenklang",ElementBook.Arts[3].Idea,Shape.Disc,18,30,1500,9.4f,3.6f,"Sofort aus dem großen Kreis laufen"),
        new("Sphären",ElementBook.Arts[4].Idea,Shape.Ally,5,13,22,7.6f,.6f,"Bei vielen Sphären Abstand halten oder im letzten Moment ausweichen",Holds:true),
        new("Windsprung",ElementBook.Arts[5].Idea,Shape.Dash,8,10,520,4.4f,.5f,"Den Landepunkt bewachen"),
        new("Quellsegen",ElementBook.Arts[6].Idea,Shape.Ally,6,14,560,7.6f,.8f,"Warten, bis der Schild abläuft"),
        new("Steinwall",ElementBook.Arts[7].Idea,Shape.Disc,5,14,560,7,1.9f,"Außen herum laufen oder die Mauer zerschlagen",Holds:true),
        new("Feuerwand",ElementBook.Arts[8].Idea,Shape.Disc,5,14,600,7,2f,"Nicht durch die Flammen drängen lassen",Holds:true),
        new("Blitzschlag",ElementBook.Arts[9].Idea,Shape.Ally,6,14,360,8,.6f,"Trocken bleiben, Abstand zu Nassen und zu ihren Felsen halten"),
        new("Sog",ElementBook.Arts[10].Idea,Shape.Disc,6,14,900,7.5f,2.6f,"Früh nach außen laufen"),
        new("Eishülle",ElementBook.Arts[11].Idea,Shape.Ally,3,8,1200,7,.8f,"Weggehen, bevor das Eis bricht")
    ],
    [],
    [
        new("Sternenbogen","Ein freiwilliger Heimweg zu einem bekannten Wegstein."),
        new("Hinterhalt erkennen","Zeige allen nahe getarnte Monster."),
        new("Rückenwind","Einen schnellen Weg in Blickrichtung öffnen.")
    ]);
}

// Four verbs and a spark: stone stands, water conducts, wind pushes and
// freezes what is wet, fire bursts, lightning sets it all off. Spells leave things in the world, and everything else she
// does moves, freezes or blows up those things. Some spells are charged by
// holding the key. Tap and hold are two different spells. Whatever strikes hard
// or holds somebody announces itself for about four tenths of a second.
public sealed partial class Battle
{
    // Bits above the percentage of the charge.
    const int Prompt=128,Fateful=256,Turned=512;

    static bool Fated(Unit u)=>(u.Action.Charge&Fateful)!=0;
    static float Boost(Unit u)=>Fated(u)?u.Traits.CritPower:1;

    // --------------------------------------------------------------- charging
    public static int FullAt(Unit u)=>Math.Max(TapTime+6,(int)Round(FullCharge*u.Traits.Windup*(u.Eager?EagerCharge:1)));
    // Nothing for a tap, then a quarter that grows to one.
    public static float Charged(Unit u,int ticks)=>ticks<TapTime?0:Min(1,.25f+.75f*(ticks-TapTime)/(FullAt(u)-TapTime));
    public static bool Timely(Unit u,int ticks)=>ticks>=FullAt(u) && ticks<FullAt(u)+PerfectTime;
    static float Force(Unit u)=>(u.Action.Charge&127)*.01f;
    bool Charges(Unit u,Slot slot)=>Skilled(u,slot) is var art && (u.Kind==Kind.Nyra?art is Art.Cut or Art.Shade && NextNight(u,slot)==ActionStep.First:
        art is Art.Ember or Art.Flood or Art.Bulwark or Art.Blaze or Art.Orbs || art==Art.Rock && u.Stones==0);
    // The world counts the time, not the client. A dodge does not break the
    // hold, a stun or another spell does.
    void Gather(Unit u,ref Order cmd)
    {
        if(Charges(u,cmd.Cast))
        {
            cmd=cmd with {Charge=cmd.Cast==u.Holding?Math.Min(120,Now-u.DrawFrom):0};
            // Nyra's quick throw goes where the key went down, a flick after it does not matter.
            if(u.Kind==Kind.Nyra && cmd.Charge is >0 and <TapTime)cmd=cmd with {Aim=u.Lead};
            LetGo(u);
            if(Desire(u,cmd))cmd=cmd with {Cast=Slot.None};
            return;
        }
        if(!Charges(u,cmd.Held) || cmd.Cast is not (Slot.None or Slot.Dodge) && !Description(u,cmd.Cast,Next(u,cmd.Cast)).Rides || u.Stunned>Now ||
            u.Holding!=cmd.Held && (u.Timers[(int)cmd.Held]>Now || RankOf(u,cmd.Held)==0 || u.Gauge<Price(u,cmd.Held)))
        {
            LetGo(u);cmd=cmd with {Charge=0};return;
        }
        if(u.Holding==cmd.Held)return;
        u.Holding=cmd.Held;u.DrawFrom=Now;u.Lead=cmd.Aim;
    }
    static void LetGo(Unit u){u.Holding=Slot.None;u.DrawFrom=0;}

    // A well that already rose while the key was held has been paid for.
    static int MageCost(Unit u,Art art)=>art==Art.Flood && u.Well>0?0:MageTable.Row(art).Cost;
    Skill SpellSkill(Unit u,Slot slot,ActionStep step,Skill spec)
    {
        int n=RankOf(u,slot);
        int Rest(int ticks)=>(int)(ticks*u.Traits.Haste);
        int Lead(int ticks)=>Math.Max(4,(int)Round(ticks*u.Traits.Windup));
        // While a key is held the pointer already shows the charged spell.
        float q=u.Holding==slot && u.DrawFrom>0?Charged(u,Now-u.DrawFrom):0;
        if(slot==Slot.Basic)
        {
            int interval=(int)Round(u.Traits.Interval);
            return spec with {Reach=u.Traits.Reach,Rest=interval,Impact=Math.Min(Lead(10),interval/3),Duration=interval};
        }
        if(slot==Slot.Dodge)return spec with {Name="Windstoß",Action="Der Stoß schiebt Gegner und Felsen vor dir weg. Du fliegst zurück.",Reach=GustStep,
            Rest=GustRest-(u.Build.Rank(Art.Breeze)>=5?60:0)};
        var art=Skilled(u,slot);
        if(art==Art.None)return spec;
        if(art==Art.Rock && step==ActionStep.Follow)
            return spec with {Name="Ring zerbrechen",Action="Die Steine fliegen in alle Richtungen, wer nah steht, wird weggestoßen.",Shape=Shape.Self,Holds=false,Width=SunderReach,Impact=Lead(5)};
        var row=MageTable.Row(art);
        spec=spec with {Reach=row.Reach.At(n),Width=row.Width.At(n),Rest=Rest((int)row.Rest.At(n))};
        return art switch
        {
            Art.Ember when q>0=>spec with {Reach=float.Lerp(10,LanceReach(n),q),Width=spec.Width+.24f*q},
            Art.Bulwark or Art.Blaze=>spec with {Width=spec.Width*Spread(q)},
            Art.Vortex=>spec with {Width=VortexRadius(n)},
            Art.Orbs=>spec with {Impact=Lead(5)},Art.Bolt=>spec with {Impact=Lead(6)},
            _=>spec
        };
    }
    static float Spread(float q)=>.55f+.45f*q;

    // Point and click. A click near a figure is as good as one on it.
    public Unit? OrbTarget(Unit u,V aim,int selected,Slot slot)
    {
        if(!Live(selected,out var v) || !Enemies(u,v))v=Nearest(u,aim,1.9f);
        return v!=null && Within(u,v,slot)?v:null;
    }
    bool Within(Unit u,Unit v,Slot slot)=>V.Distance(u.At,v.At)<=Description(u,slot,ActionStep.First).Reach+v.Radius && Sight(u,v);
    public Unit BlessTarget(Unit u,V aim,int selected,Slot slot)
    {
        float reach=Description(u,slot,ActionStep.First).Reach;
        if(!Live(selected,out var v) || !Ally(u,v))v=Nearest(u,aim,1.6f,true);
        return v!=null && V.Distance(u.At,v.At)<=reach && Sight(u,v)?v:u;
    }
    Outcome CheckThessa(Unit u,Order cmd,ActionStep step)
    {
        if(cmd.Cast is Slot.Dodge or Slot.Basic)return Outcome.Started;
        if(RankOf(u,cmd.Cast)==0)return Outcome.Unlearned;
        if(u.Gauge<Price(u,cmd.Cast))return Outcome.NoPower;
        var art=Skilled(u,cmd.Cast);
        if(art==Art.Orbs && u.OrbCount==0)return Outcome.NeedRunes;
        if(art==Art.Orbs && !OnSelf(u,cmd.Aim) && OrbTarget(u,cmd.Aim,cmd.Selected,cmd.Cast)==null)return Outcome.NoTarget;
        if(art==Art.Bolt && BoltTarget(u,cmd.Aim,cmd.Selected,cmd.Cast)==null)return Outcome.NoTarget;
        return Outcome.Started;
    }
    void StartThessa(Unit u,Order cmd)
    {
        ref var a=ref u.Action;
        int n=RankOf(u,a.Slot),ticks=Charges(u,a.Slot)?cmd.Charge:0,charge=(int)(100*Charged(u,ticks));
        if(Timely(u,ticks))charge|=Prompt;
        if(cmd.Turned)charge|=Turned;
        u.Gauge-=a.Step==ActionStep.Follow?0:Price(u,a.Slot);
        var art=Skilled(u,a.Slot);
        if(art is Art.Ember or Art.Flood or Art.Rock or Art.Concord or Art.Bolt)
        {
            u.CritMeter+=u.Traits.Crit;
            if(u.CritMeter>=100){u.CritMeter-=100;charge|=Fateful;}
        }
        a.Charge=charge;
        bool held=(charge&127)>0;
        if(held)u.Eager=false;
        // Orbs take the element of the spell before them.
        if(art!=Art.Gale)u.WishEnd=0;
        if(art is not (Art.Orbs or Art.Concord))u.Attuned=ElementBook.Of(art);
        if((charge&Prompt)!=0 && art!=Art.Orbs && u.Build.Rank(Art.Orbs)>=4)Load(u);
        ref int rest=ref u.Timers[(int)a.Slot];
        switch(art)
        {
            case Art.Ember:if(held)rest+=30;break;
            case Art.Flood:
                if(held && Fields.Find(f=>f.Id==u.Well && f.End>Now) is {} well)
                {
                    a.Step=ActionStep.Smash;a.Goal=Limit(well.A,cmd.Aim,well.Radius);
                }
                else a.Goal=Sighted(u,a.Goal);
                u.Well=0;
                break;
            case Art.Rock or Art.Concord or Art.Bulwark or Art.Blaze or Art.Vortex:a.Goal=Landing(u,a.Goal);break;
            case Art.Bolt:
                if(BoltTarget(u,cmd.Aim,cmd.Selected,a.Slot) is not {} node)break;
                a.Target=node.Unit;a.Goal=node.At;a.To=u.At;a.Direction=u.Face=Normal(node.At-u.At,u.Face);
                break;
            case Art.Orbs:
                if(held)rest+=40;
                if(OnSelf(u,cmd.Aim)){a.Target=u.Id;a.Goal=u.At;}
                else if(OrbTarget(u,cmd.Aim,cmd.Selected,a.Slot) is {} prey)
                {
                    a.Target=prey.Id;a.Goal=prey.At;a.Direction=u.Face=Normal(prey.At-u.At,u.Face);
                }
                break;
            case Art.Spring or Art.Shell:
                var friend=BlessTarget(u,cmd.Aim,cmd.Selected,a.Slot);
                a.Target=friend.Id;a.Goal=friend.At;
                if(friend!=u)a.Direction=u.Face=Normal(friend.At-u.At,u.Face);
                break;
            case Art.Gale:
                float length=Math.Clamp(V.Distance(cmd.Aim,u.At),1.4f,Description(u,a.Slot,a.Step).Reach);
                // Her leap freezes the water below it.
                for(float d=.9f;d<length+.5f;d+=1.7f)
                    if(u.At+a.Direction*d is var wet && Ground.Damp(wet))Ice(u,wet,1.35f);
                a.Goal=a.To=Glide(u,u.At,u.At+a.Direction*length);
                if(a.Step==ActionStep.Follow)u.AltEnd=0;
                Emit(Spark.Whirl,u,u.At,a.To-u.At,n);
                break;
        }
    }
    // Step by step, so that ice carries her over to the far bank.
    V Glide(Unit u,V from,V to)
    {
        int n=Math.Max(1,(int)Ceiling(V.Distance(from,to)/.25f));
        V p=from,step=(to-from)/n;
        for(int i=0;i<n;i++)p=Tread(u,p,p+step);
        return p;
    }
    // A well may rise in water, where nobody could stand.
    V Sighted(Unit u,V goal)
    {
        for(int i=0;i<10;i++)
        {
            var p=V.Lerp(goal,u.At,i/10f);
            if(Ground.Visible(u.At,p) || Ground.Deep(p) && Ground.Damp(p))return p;
        }
        return u.At;
    }

    // Once per tick for every living Thessa.
    void Tend(Unit u)
    {
        TendOrbs(u);
        bool shore=u.Build.Rank(Art.Tide)>=5 && (Ground.Damp(u.At) || Pool(u,u.At,0)!=null);
        Refund(u,u.Traits.Regen*(shore?2:1));
        if(u.Input.Finite && u.Input.Aim!=default)u.Pointer=u.Input.Aim;
        if(u.Stones>0 && u.StonesEnd<=Now){u.Stones=0;Emit(Spark.Crumble,u,u.At,u.Face);}
        TendWell(u);
    }

    bool Spell(Unit u,Unit v,float power,bool crit,V from)
    {
        if(!HitFrom(u,v,(int)power,false,false,from))return false;
        if(crit)Emit(Spark.Critical,u,v.At,Normal(v.At-from,u.Face),(int)power,v.Id);
        return true;
    }
    int Ring(Unit u,V at,float radius,float power,bool crit,Shot? direct=null)
    {
        int hits=0;
        foreach(var v in Actors)
            if(Enemies(u,v) && direct?.Seen.Contains(v.Id)!=true && V.Distance(v.At,at)<=radius+v.Radius-.48f && Spell(u,v,power,crit,at))hits++;
        return hits;
    }
    void Pull(Unit u,V at,float radius,float step)
    {
        // A steady drag, not a stun. Walking and dodging still work inside it.
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || v.Boss || v.Safe>Now || v.NoPush>Now || v.Immune>Now || v.Invulnerable)continue;
            float d=V.Distance(v.At,at);
            if(d>radius || d<.35f)continue;
            v.At=Ground.Path(v,v.At,v.At+(at-v.At)/d*Min(step*(v.Elite?.5f:1),d-.3f));
        }
    }

    // Several pieces of one blast stay dangerous but never delete somebody.
    bool Splinter(Unit u,Unit v,float power,bool crit)
    {
        if(v.KnotUntil<=Now)v.KnotHits=0;
        if(!Spell(u,v,power*(v.KnotHits switch {0=>1f,1=>.7f,2=>.45f,_=>.25f}),crit,v.At))return false;
        v.KnotHits++;v.KnotUntil=Now+75;
        return true;
    }
    Field Leave(Unit u,Element e,V a,V b,float radius)
    {
        // Two of a kind are enough. The oldest one goes first.
        Retire(u,FieldKind.Essence,2,(byte)e);
        var field=Make(u,FieldKind.Essence,a,b,radius,EssenceTime(u,e));
        field.Sort=(byte)e;
        return field;
    }
    void Retire(Unit u,FieldKind kind,int limit,byte sort=0)
    {
        Field? oldest=null;int count=0;
        foreach(var f in Fields)
            if(f.Kind==kind && f.Owner==u.Id && f.Sort==sort && !f.Flipped && f.End>Now){count++;oldest??=f;}
        if(count>=limit)Spend(oldest!);
    }
    // A wall takes its wings along.
    void Spend(Field f)
    {
        f.End=Now;
        foreach(var wing in Fields)if(wing.Kind==FieldKind.Essence && wing.Flipped && wing.Target==f.Id)wing.End=Now;
    }
    Field? Pool(Unit u,V at,float width)
    {
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Essence && f.Owner==u.Id && f.Element==Element.Water && f.End>Now && V.Distance(f.A,at)<=f.Radius+width)return f;
        return null;
    }

    void ThessaHit(Unit u)
    {
        ref var a=ref u.Action;
        int n=RankOf(u,a.Slot);
        V d=a.Direction;
        float boost=Boost(u),q=Force(u);bool crit=Fated(u),prompt=(a.Charge&Prompt)!=0;
        switch(Casting(u))
        {
            case Art.Ember:
            {
                float reach=q>0?float.Lerp(10,LanceReach(n),q):9+.1f*n,force=q>0?1+(LanceForce-1)*q:1;
                if(prompt)force*=PromptForce+(u.Build.Rank(Art.Flame)>=10?.1f:0);
                // Every shot takes a stone from the ring, a full lance all of them.
                int stones=u.Stones==0?0:q>0?(int)Ceiling(q*u.Stones):1;
                u.Stones-=(byte)stones;
                force*=q>0?1+StoneLance*stones:1+StoneLoad*stones;
                var s=Fire(u,ShotKind.Ember,u.At+d*.5f,d,EmberSpeed+.14f*q,reach-.5f,.32f+.01f*n+.24f*q+(n>=10?.1f*q:0),
                    (int)(MagePower(u,Art.Ember)*force*boost),q>=1 && n>=4);
                s.Critical=crit;s.Heat=q;s.Prompt=prompt && n>=7;s.Bounces=stones;
                break;
            }
            case Art.Flood when a.Step==ActionStep.Smash:Jets(u,a.Goal,n,q,prompt,boost,crit);break;
            case Art.Flood:Well(u,a.Goal,n);break;
            case Art.Rock when a.Step==ActionStep.Follow:Sunder(u,d);break;
            case Art.Rock when q>0:Gird(u,q,n);break;
            case Art.Rock:
            {
                var f=Make(u,FieldKind.Eruption,a.Goal,a.Goal,StoneHit,2,(int)(MagePower(u,Art.Rock)*boost),StoneDelay);
                f.Sort=(byte)Element.Earth;f.Move=d;f.Critical=crit;
                break;
            }
            case Art.Bulwark:RaiseWall(u,a.Goal,WallHalf(n)*Spread(q),(a.Charge&Turned)!=0,n);break;
            case Art.Blaze:
            {
                var (from,to)=Outline(u,a.Goal,BlazeHalf(n)*Spread(q),(a.Charge&Turned)!=0);
                Retire(u,FieldKind.Blaze,1);
                var f=Make(u,FieldKind.Blaze,from,to,.5f,BlazeTime(n));
                f.Move=Normal(Side(to-from),d);f.Health=12+2*n;
                Emit(Spark.Kindle,u,a.Goal,to-from,n);
                break;
            }
            case Art.Bolt:Strike(u,a.Target,a.Goal,boost,crit);break;
            case Art.Vortex:
            {
                Retire(u,FieldKind.Vortex,1);
                Make(u,FieldKind.Vortex,a.Goal,a.Goal,VortexRadius(n),VortexTime(n),0,12).Move=d;
                Emit(Spark.Suck,u,a.Goal,d,n);
                break;
            }
            case Art.Shell:Encase(u,At(a.Target) is {Alive:true} held?held:u,n);break;
            case Art.Concord:
            {
                var f=Make(u,FieldKind.Concord,a.Goal,a.Goal,Description(u,a.Slot,a.Step).Width,ConcordTime+EchoTime+2,(int)(MagePower(u,Art.Concord)*boost));
                f.Move=d;f.Critical=crit;
                Emit(Spark.Chord,u,a.Goal,d,n);
                break;
            }
            case Art.Orbs:if(a.Target==u.Id)Sip(u,q>0);else Volley(u,a.Target,q>0);break;
            case Art.Spring:
            {
                var friend=At(a.Target) is {Alive:true} x?x:u;
                Bless(u,friend,n,boost);
                if(n>=7 && Nearest(friend,friend.At,6,true) is {} second)Bless(u,second,n,boost*.7f);
                Leave(u,Element.Water,friend.At,friend.At,1.35f);
                break;
            }
            case Art.Gale:
            {
                bool second=a.Step==ActionStep.Follow;
                if(!second)Leave(u,Element.Air,a.Origin,a.Origin,1.15f);
                if(n>=4)
                {
                    Emit(Spark.Strike,u,u.At,d,n,-1,Slot.None,9);
                    foreach(var v in Actors)
                        if(Enemies(u,v) && V.Distance(v.At,u.At)<=1.9f+v.Radius && Ground.Visible(u.At,v.At))Push(u,v,Normal(v.At-u.At,d)*1.7f);
                }
                if(n>=7 && !second)u.AltEnd=Now+GaleWindow;
                break;
            }
        }
    }
    void Bless(Unit u,Unit v,int rank,float boost)
    {
        if(rank>=4){v.Rooted=v.Slow=0;}
        Protect(u,v,(int)(MagePower(u,Art.Spring)*boost),170+4*rank);
        if(rank>=10)Heal(u,v,(int)(46*u.Traits.Moon));
        Emit(Spark.Spring,u,v.At,default,rank,v.Id);
    }
    // ------------------------------------------------------------------ stone
    static bool Rampart(Field f)=>f.Kind==FieldKind.Essence && f.Sort==(byte)Element.Earth;
    // Unlike a shield a wall has no front. It stops both directions.
    static bool Pierced(Field f,V p,V q)
    {
        if(V.DistanceSquared(p,q)<.0000001f)return false;
        float a=V.Dot(p-f.A,f.Move),b=V.Dot(q-f.A,f.Move);
        if(a*b>0 || Abs(a-b)<.00001f)return false;
        return LineDistance(V.Lerp(p,q,a/(a-b)),f.A,f.B)<=f.Radius*.5f;
    }
    // Across the line of sight, or along it. Also drawn while the key is down.
    public static (V A,V B) Outline(Unit u,V at,float half,bool turned)
    {
        V dir=Normal(at-u.At,u.Face),axis=(turned?dir:Side(dir))*half;
        return (at-axis,at+axis);
    }
    void RaiseWall(Unit u,V at,float half,bool turned,int rank)
    {
        var (a,b)=Outline(u,at,half,turned);
        V dir=Normal(Side(b-a),u.Face);
        if(V.Dot(dir,at-u.At)<0)dir=-dir;
        V across=Normal(b-a,Side(dir));
        Emit(Spark.Raise,u,at,dir,(int)(V.Distance(a,b)*100));
        // No wall on the threshold of a refuge.
        if(Ground is Province && Province.Refuge(at))return;
        // It comes up without a warning, so it only shoves and slows.
        foreach(var v in Actors)
        {
            if(LineDistance(v.At,a,b)>(rank>=10 && !Enemies(u,v)?1.7f:.62f)+v.Radius)continue;
            if(!Enemies(u,v)){if(rank>=10 && v.Side==u.Side && v.Alive)Protect(u,v,(int)(70*u.Traits.Moon),200);continue;}
            Push(u,v,dir*(V.Dot(v.At-at,dir)>=0?.9f:-.9f),0);
            if(rank>=4)Chill(u,v,2,110);
        }
        var wall=Leave(u,Element.Earth,a,b,.34f);
        wall.Move=dir;wall.Health=(int)(WallHealth(u,Art.Bulwark)*(1+GirdWall*u.Stones));
        u.Stones=0;
        if(rank<7)return;
        for(int side=-1;side<=1;side+=2)
        {
            V foot=side<0?a:b;
            V tip=foot+Normal(dir+across*(side*.55f),dir)*1.25f;
            var wing=Make(u,FieldKind.Essence,foot,tip,.34f,wall.End-Now);
            wing.Sort=(byte)Element.Earth;wing.Flipped=true;wing.Target=wall.Id;wing.Health=wall.Health/2;
            wing.Move=Normal(Side(tip-foot)*side,dir);
        }
    }
    // Stone of either shape stops a shot from both sides.
    bool WallStops(Field f,Unit owner,Unit source,Shot s)
    {
        bool boulder=f.Kind==FieldKind.Boulder;
        if(boulder?LineDistance(f.A,s.At-s.Velocity,s.At)>f.Radius:!Rampart(f) || !Pierced(f,s.At-s.Velocity,s.At))return false;
        owner.Stats.Absorbed+=Math.Min(f.Health,s.Power);
        f.Health-=s.Power;
        Emit(f.Health<=0?Spark.Break:Spark.Guard,owner,s.At,f.Move,s.Power,source.Id,f.Source);
        if(f.Health>0)return true;
        Emit(Spark.Crumble,owner,(f.A+f.B)*.5f,Normal(f.Move,V.UnitX));
        if(f.Flipped)f.End=Now;else Spend(f);
        return true;
    }
    void Boulder(Unit u,V at,int rank)
    {
        if(Ground is Province && Province.Refuge(at))return;
        Retire(u,FieldKind.Boulder,StoneLimit(rank));
        var f=Make(u,FieldKind.Boulder,at,at,StoneRadius,StoneTime(u),(int)(MagePower(u,Art.Rock)*RollForce));
        f.Health=(int)(WallHealth(u,Art.Rock)*.8f);
    }
    // Anything hard right behind somebody who is being pushed.
    bool Cornered(Unit v,V dir)
    {
        for(float r=.15f;r<=v.Radius+.4f;r+=.15f)if(Ground.Solid(v.At+dir*r))return true;
        return Blocking(v,v.At,v.At+dir*.55f)!=null;
    }
    void Slam(Unit u,Unit v,V dir)
    {
        Emit(Spark.Pinned,u,v.At,dir,0,v.Id);
        Disable(u,v,u.Build.Rank(Art.Stone)>=10?SlamTime+14:SlamTime);
    }
    // Wind. She flies back, everything in front of her flies forward.
    void Gust(Unit u,V dir)
    {
        float extra=u.Build.Rank(Art.Breeze)>=10?1.25f:1;
        u.Attuned=Element.Air;
        Emit(Spark.Gust,u,u.At,dir,(int)(extra*100));
        foreach(var f in Fields)
        {
            if(f.Kind!=FieldKind.Boulder || f.Owner!=u.Id || !f.Active(Now) || V.Distance(f.A,u.At)>GustReach+f.Radius ||
                V.Distance(f.A,u.At)>f.Radius && !Arc(u.At,dir,f.A,GustReach+f.Radius,GustArc))continue;
            Shove(u,f,dir,(int)(20*extra));
        }
        // Wind on water is ice, on the ground and on whoever is soaked.
        for(int i=Fields.Count-1;i>=0;i--)
            if(Fields[i] is {Kind:FieldKind.Essence,Element:Element.Water} pool && pool.Owner==u.Id && pool.End>Now &&
                (V.Distance(pool.A,u.At)<=pool.Radius || Arc(u.At,dir,pool.A,GustReach+pool.Radius,GustArc)))
            {
                Ice(u,pool.A,pool.Radius);Spend(pool);
            }
        for(float d=1.4f;d<GustReach;d+=1.7f)
            if(Ground.Damp(u.At+dir*d) && Ground.Visible(u.At,u.At+dir*d))Ice(u,u.At+dir*d,1.6f);
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || !Arc(u.At,dir,v.At,GustReach+v.Radius,GustArc) || !Ground.Visible(u.At,v.At))continue;
            bool ripe=Ripe(v);
            var before=v.At;float far=3.2f*extra;
            if(!Push(u,v,dir*far))continue;
            if(ripe)Rime(u,v);
            else if(V.Distance(before,v.At)<far*.8f && Cornered(v,dir))Slam(u,v,dir);
            else if(v.Wet>Now)Chill(u,v,2,ChillTime);
        }
    }
    void Shove(Unit u,Field f,V dir,int ticks)
    {
        f.Move=dir*RollSpeed;f.Exposed=Now+ticks;f.Seen.Clear();
        Emit(Spark.Roll,u,f.A,dir);
    }
    void Roll(Unit u,Field f)
    {
        V dir=Normal(f.Move,V.UnitX),next=f.A+f.Move;
        bool crash=!Ground.Visible(f.A,next) || Ground.Solid(next+dir*(f.Radius*.7f));
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || V.Distance(v.At,next)>f.Radius+v.Radius)continue;
            if(f.Seen.Add(v.Id))
            {
                Spell(u,v,f.Power,false,f.A);
                if(v.Alive)Push(u,v,dir*.25f);
            }
            if(!v.Alive || v.Safe>Now)continue;
            if(!Swayed(u,v) || v.Elite){Disable(u,v,24);crash=true;continue;}
            if(Cornered(v,dir)){Slam(u,v,dir);crash=true;continue;}
            v.At=Walk(v,v.At,v.At+f.Move);
        }
        if(crash)
        {
            f.End=Now;Emit(Spark.Crumble,u,f.A,dir);
            return;
        }
        f.A=f.B=next;
        if(Ground.Deep(next) && !Frosted(next)){f.End=Now;Emit(Spark.Splash,u,next,dir);return;}
        if(Now>=f.Exposed)f.Move=default;
    }
    // Fire bursts stone. Every splinter flies on along the line of the flame.
    void Burst(Unit u,Field f,V dir,float q)
    {
        bool wall=f.Kind!=FieldKind.Boulder;
        int side=q>=.5f?3:1;
        V half=wall?(f.B-f.A)*.4f:Side(dir)*.35f,at=(f.A+f.B)*.5f;
        Spend(f);
        Emit(Spark.Shiver,u,at,dir,side*2+1);
        for(int i=-side;i<=side;i++)
        {
            var s=Fire(u,ShotKind.Magma,at+half*(i/(float)side)+dir*.3f,Rotate(dir,i*(wall?.07f:.15f)),.38f,5+2.4f*q,.38f,
                (int)(MagePower(u,Art.Rock)*ShardForce*(1+.5f*q)),true,child:true,slot:u.Build.Key(Art.Rock));
        }
    }

    // ------------------------------------------------------------------- fire
    // Her fire meets her own stone on its way. A tap is too weak for a wall.
    bool Kindle(Unit u,Shot s,V last)
    {
        if(s.Kind==ShotKind.Orb)return Touches(u,s,last);
        if(s.Kind!=ShotKind.Ember)return false;
        if(!s.Fanned && u.Build.Rank(Art.Blaze)>=7)
            foreach(var f in Fields)
            {
                if(f.Kind!=FieldKind.Blaze || f.Owner!=u.Id || !f.Active(Now) || LineDistance(s.At,f.A,f.B)>f.Radius+.3f)continue;
                s.Fanned=true;s.Power=Scale(s.Power,125);s.Radius+=.14f;s.Heat=Max(s.Heat,.5f);
                Emit(Spark.Kindle,u,s.At,s.Velocity,0);
                break;
            }
        foreach(var f in Fields)
        {
            bool boulder=f.Kind==FieldKind.Boulder;
            if(!boulder && (!Rampart(f) || f.Flipped) || f.Owner!=u.Id || !f.Active(Now) ||
                (boulder?LineDistance(f.A,last,s.At)>f.Radius:!Pierced(f,last,s.At)))continue;
            if(!boulder && s.Heat<.5f)return false;
            Burst(u,f,Normal(s.Velocity,u.Face),s.Heat);
            Explode(u,s,s.At);
            return true;
        }
        return false;
    }
    float Kindled(Unit u,Unit v,int power)=>v.Injured>Now && u.Build.Rank(Art.Flame)>=5?power*1.12f:power;
    // Burns weaken the next healing.
    void Sear(Unit v){if(v.Safe<=Now)v.Injured=Math.Max(v.Injured,Now+SearTime);}
    void Explode(Unit u,Shot s,V at)
    {
        int n=u.Build.Rank(Art.Ember);
        V dir=Normal(s.Velocity,u.Face);
        float radius=BlastRadius(n)*(1+.35f*s.Heat);
        Emit(Spark.Explode,u,at,dir,n,-1,s.Source,(int)(100*s.Heat));
        Ring(u,at,radius,s.Power*.6f,s.Critical,s);
        foreach(var v in Actors)
            if(Enemies(u,v) && V.Distance(v.At,at)<=radius+v.Radius-.48f)Sear(v);
        if(s.Heat>=.5f)Steam(u,at,radius);
        if(s.Bounces==0)return;
        // The stones it carried fly on.
        foreach(var v in Actors)if(Enemies(u,v) && V.Distance(v.At,at)<=radius+v.Radius-.48f)Push(u,v,dir*.7f);
        for(int i=0;i<s.Bounces;i++)
            Fire(u,ShotKind.Magma,at+dir*.3f,Rotate(dir,(i-(s.Bounces-1)*.5f)*.3f),.38f,3.6f,.36f,(int)(MagePower(u,Art.Rock)*ShardForce*.7f),child:true,slot:s.Source);
    }
    // A hot blast on water or ice becomes a cloud that hides whoever is inside.
    void Steam(Unit u,V at,float radius)
    {
        Field? source=null;
        foreach(var f in Fields)
            if(f.Owner==u.Id && f.End>Now && (f.Kind==FieldKind.Ice || f.Kind==FieldKind.Essence && f.Element==Element.Water) &&
                V.Distance(f.A,at)<=f.Radius+radius*.5f){source=f;break;}
        if(source==null && !Ground.Damp(at))return;
        if(source!=null)source.End=Now+1;
        Retire(u,FieldKind.Mist,2);
        Make(u,FieldKind.Mist,at,at,2.3f+.3f*radius,150);
        Emit(Spark.Steam,u,at);
    }
    bool Veiled(Unit a,Unit b)
    {
        foreach(var f in Fields)
            if(f.Kind==FieldKind.Mist && f.Active(Now) && f.Contains(b.At) && Live(f.Owner,out var u) && u.Side==b.Side && u.Side!=a.Side)return true;
        return false;
    }
    // Basic attacks are clicked, so they find their target like an arrow in
    // any good arena. Only a roll shakes them off.
    void Mote(Unit u)
    {
        var a=u.Action;
        float power=u.Kit!.Attack*u.Traits.Blade;
        bool locked=Live(a.Target,out var v) && Enemies(u,v);
        V dir=locked?Normal(v!.At-u.At,a.Direction):a.Direction;
        var s=Fire(u,ShotKind.Mote,u.At+dir*.4f,dir,.36f,u.Traits.Reach+.6f,.4f,(int)power,cmdTarget:locked?a.Target:-1,slot:Slot.Basic);
        s.Bounces=(int)u.Attuned;
        if(locked)s.End=Now+80;
        u.Face=dir;
    }
    void Home(Shot s)
    {
        if(!Seeks(s))return;
        if(!Live(s.Target,out var v)){s.End=Math.Min(s.End,Now+1);return;}
        s.Velocity=Normal(v.At-s.At,s.Velocity)*Min(s.Velocity.Length(),Max(.05f,V.Distance(v.At,s.At)));
    }

    // ------------------------------------------------------------------ water
    // A spring under the pointer. Harmless, but it wets and slows.
    Field Well(Unit u,V at,int rank)
    {
        // It puts out what burns there. Her own flames turn to steam.
        float radius=PoolRadius(rank);
        for(int i=Fields.Count-1;i>=0;i--)
        {
            var fire=Fields[i];
            if(fire.End<=Now || fire.Kind is not (FieldKind.Blaze or FieldKind.Flame) || LineDistance(at,fire.A,fire.B)>radius+fire.Radius)continue;
            if(fire.Owner==u.Id){Retire(u,FieldKind.Mist,2);Make(u,FieldKind.Mist,at,at,2.8f,150);Emit(Spark.Steam,u,at);}
            else if(!Live(fire.Owner,out var foe) || !Enemies(u,foe))continue;
            fire.End=Now;
        }
        Emit(Spark.Splash,u,at,u.Face);
        return Leave(u,Element.Water,at,at,radius);
    }
    // While the key is held the water comes first, then she lets it wait. Once
    // it is there it is spent, whether the jet follows or not.
    void TendWell(Unit u)
    {
        var key=u.Build.Key(Art.Flood);
        if(key==Slot.None){u.Well=0;return;}
        if(u.Holding==key)
        {
            if(u.Well>0 || Now-u.DrawFrom<TapTime)return;
            int n=u.Build.Rank(Art.Flood);
            V at=Sighted(u,Limit(u.At,u.Pointer,MageTable.Row(Art.Flood).Reach.At(n)));
            u.Gauge-=Price(u,key);
            var pool=Pool(u,at,0)??Well(u,at,n);
            pool.End=Math.Max(pool.End,Now+EssenceTime(u,Element.Water));
            u.Well=pool.Id;
        }
        else if(u.Well>0 && u.Input.Cast!=key && u.Queue is not {} waiting || u.Well>0 && u.Queue is {} other && other.Order.Cast!=key)
        {
            u.Well=0;u.Timers[(int)key]=Now+Description(u,key,ActionStep.First).Rest;
        }
    }
    void Jets(Unit u,V at,int rank,float q,bool prompt,float boost,bool crit)
    {
        float power=MagePower(u,Art.Flood)*(.7f+.3f*q)*(prompt?PromptForce:1)*boost;
        Jet(at,power);
        if(rank<7)return;
        for(int i=Fields.Count-1;i>=0;i--)
            if(Fields[i] is {Kind:FieldKind.Essence,Element:Element.Water} pool && pool.Owner==u.Id && pool.End>Now && V.Distance(pool.A,at)>pool.Radius)Jet(pool.A,power*.6f);
        void Jet(V where,float force)
        {
            var f=Make(u,FieldKind.Eruption,where,where,JetRadius+.03f*rank+(rank>=4?.25f:0),2,(int)force,JetDelay);
            f.Sort=(byte)Element.Water;f.Critical=crit;f.Move=u.Face;
        }
    }
    void Soak(Unit v)
    {
        if(v.Safe>Now || v.Invulnerable)return;
        if(v.Wet<=Now)v.WetFrom=Now;
        v.Wet=Math.Max(v.Wet,Now+WetTime);
    }
    // Soaked long enough for everybody to have seen it.
    public bool Ripe(Unit v)=>v.Wet>Now && Now-v.WetFrom>=SoakTime || Ground.Damp(v.At);
    bool Rime(Unit u,Unit v)
    {
        if(!Disable(u,v,FreezeTime))return false;
        v.Frozen=v.Stunned;v.Wet=0;
        Emit(Spark.Freeze,u,v.At,default,90,v.Id);
        return true;
    }
    void Ice(Unit u,V at,float radius)
    {
        Retire(u,FieldKind.Ice,3);
        Make(u,FieldKind.Ice,at,at,radius,330+10*u.Build.Rank(Art.Tide));
    }
    // The first hard hit breaks the ice, and is worth more for it. Time or
    // damage: whoever froze somebody has to choose.
    int Break(Unit from,Unit v,int damage)
    {
        if(v.Frozen<=Now || damage<25 && !from.Igniting)return damage;
        v.Frozen=0;v.Stunned=Math.Min(v.Stunned,Now+6);
        Emit(Spark.Thaw,from,v.At,Normal(v.At-from.At,from.Face),damage,v.Id);
        if(from.Kind==Kind.Thessa && from.Build.Rank(Art.Tide)>=10)
        {
            var shards=Make(from,FieldKind.Eruption,v.At,v.At,1.9f,2,(int)(MagePower(from,Art.Flood)*.6f),2);
            shards.Sort=(byte)Element.Water;shards.Target=v.Id;
        }
        return (int)(damage*ThawForce);
    }

    bool SpellField(Unit u,Field f)
    {
        int t=Now-f.Start;
        switch(f.Kind)
        {
            case FieldKind.Essence:Stand(u,f,t);return true;
            case FieldKind.Eruption:if(t==0)Erupt(u,f);return true;
            case FieldKind.Boulder:if(f.Move!=default)Roll(u,f);return true;
            case FieldKind.Current:Course(u,f);return true;
            case FieldKind.Shock:if(t==0)Jolt(u,f);return true;
            case FieldKind.Ice:return true;
            case FieldKind.Blaze:Burn(u,f);return true;
            case FieldKind.Scorch:Smoulder(u,f);return true;
            case FieldKind.Vortex:Swirl(u,f,t);return true;
            case FieldKind.Shell:Hold(u,f);return true;
            case FieldKind.Mist:
                foreach(var v in Actors)
                    if(Enemies(u,v) && v.Safe<=Now && f.Contains(v.At))v.Blind=Math.Max(v.Blind,Now+4);
                return true;
            case FieldKind.Concord:Sound(u,f,t);return true;
        }
        return false;
    }
    void Stand(Unit u,Field f,int t)
    {
        switch(f.Element)
        {
            case Element.Water:
                foreach(var v in Actors)
                {
                    if(!Enemies(u,v) || !f.Contains(v.At))continue;
                    Soak(v);
                    if(v.Safe<=Now)v.Slow=Math.Max(v.Slow,Now+8);
                }
                break;
            case Element.Air:
                if(u.Build.Rank(Art.Gale)>=10)Pull(u,f.A,3.1f,.045f);
                foreach(var v in Actors)
                    if((Ally(u,v) || v==u) && v.Player && f.Contains(v.At))v.Quick=Math.Max(v.Quick,Now+24);
                break;
            default:
                if(f.End==Now+1 && !f.Flipped)Emit(Spark.Crumble,u,(f.A+f.B)*.5f,f.Move);
                break;
        }
    }
    void Erupt(Unit u,Field f)
    {
        int n=u.Build.Rank(Art.Rock);
        Emit(Spark.Erupt,u,f.A,f.Move,n,f.Target,f.Source,f.Sort);
        switch(f.Element)
        {
            case Element.Water when f.Target<0:
                // The jet. It throws up who stayed.
                foreach(var w in Actors)
                {
                    if(!Enemies(u,w) || V.Distance(w.At,f.A)>f.Radius+w.Radius-.48f || !Spell(u,w,f.Power,f.Critical,f.A) || !w.Alive)continue;
                    Soak(w);Disable(u,w,JetLift);
                }
                if(u.Build.Rank(Art.Flood)>=10)
                    foreach(var w in Actors)if(Enemies(u,w) && V.Distance(w.At,f.A)<=3.2f+w.Radius){Soak(w);Chill(u,w,2,110);}
                return;
            case Element.Water:
                foreach(var w in Actors)
                    if(w.Id!=f.Target && Enemies(u,w) && f.Contains(w.At))Splinter(u,w,f.Power,false);
                return;
        }
        // A boulder comes out of the ground and throws up who stands on it.
        foreach(var w in Actors)
        {
            if(!Enemies(u,w) || V.Distance(w.At,f.A)>f.Radius+w.Radius-.48f)continue;
            if(!Spell(u,w,f.Power,f.Critical,f.A) || !w.Alive)continue;
            Disable(u,w,34);
            if(w.Boss)continue;
            V away=Normal(w.At-f.A,Normal(f.A-u.At,f.Move));
            w.At=Ground.Path(w,w.At,f.A+away*(StoneRadius+StoneGap+.9f));
        }
        if(n>=7)
            foreach(var w in Actors)if(Enemies(u,w) && w.Safe<=Now && V.Distance(w.At,f.A)<=2.6f+w.Radius)w.Slow=Math.Max(w.Slow,Now+70);
        Boulder(u,f.A,n);
    }
    // One thing of hers that joins the chord, and the ground it will strike.
    public readonly record struct Voice(Element Kind,V A,V B,float Radius,Field? Source);
    // The rules, both indicators and her rival ask the same question here.
    public List<Voice> Choir(Unit u,V at,float reach)
    {
        var all=new List<Voice>();
        foreach(var f in Fields)
        {
            if(f.Owner!=u.Id || !f.Active(Now) || LineDistance(at,f.A,f.B)>reach)continue;
            switch(f.Kind)
            {
                case FieldKind.Essence when f.Element==Element.Water:all.Add(new(Element.Water,f.A,f.A,f.Radius+.2f,f));break;
                case FieldKind.Essence when f.Element==Element.Air:all.Add(new(Element.Air,f.A,f.A,1.9f,f));break;
                case FieldKind.Essence when Rampart(f) && !f.Flipped:all.Add(new(Element.Earth,f.A,f.B,1.4f,f));break;
                case FieldKind.Boulder:all.Add(new(Element.Earth,f.A,f.A,1.9f,f));break;
                case FieldKind.Ice:all.Add(new(Element.Water,f.A,f.A,f.Radius+.2f,f));break;
                case FieldKind.Blaze:all.Add(new(Element.Fire,f.A,f.B,1.3f,f));break;
                case FieldKind.Vortex:all.Add(new(Element.Air,f.A,f.A,f.Radius,f));break;
            }
        }
        if(u.Stones>0 && V.Distance(u.At,at)<=reach)all.Add(new(Element.Earth,u.At,u.At,SunderReach,null));
        return all;
    }
    public static int Kinds(List<Voice> choir)
    {
        int mask=0;
        foreach(var v in choir)mask|=1<<(int)v.Kind;
        return System.Numerics.BitOperations.PopCount((uint)mask);
    }
    // Everything she has built inside the circle breaks loose at once.
    void Sound(Unit u,Field f,int t)
    {
        int n=u.Build.Rank(Art.Concord);
        if(t<ConcordTime)
        {
            if(n>=4)foreach(var v in Actors)if(Enemies(u,v) && v.Safe<=Now && f.Contains(v.At))v.Slow=Math.Max(v.Slow,Now+10);
            if(n<7 || t<ConcordTime/2)return;
            Pull(u,f.A,f.Radius+.4f,ChordPull);
            Herd(u,f.A,f.Radius,ChordPull,true);
            return;
        }
        int share=Crowd(u,f,75);
        if(t==ConcordTime+EchoTime)
        {
            Emit(Spark.Burst,u,f.A,f.Move,n,-1,f.Source,1);
            foreach(var v in Actors)
                if(Enemies(u,v) && f.Contains(v.At))Spell(u,v,Scale(f.Power,share)*ChordEcho,false,f.A);
            f.End=Now+1;
            return;
        }
        if(t!=ConcordTime)return;
        var choir=Choir(u,f.A,f.Radius);
        int kinds=Kinds(choir);bool comet=kinds>=CometKinds;
        if(!comet || n<10)f.End=Now+1;
        Emit(Spark.Burst,u,f.A,f.Move,n,-1,f.Source,kinds);
        foreach(var voice in choir)
        {
            Emit(Spark.Answer,u,(voice.A+voice.B)*.5f,voice.B-voice.A,(int)(voice.Radius*100),-1,Slot.None,(int)voice.Kind);
            if(voice.Source is {} spent)Spend(spent);else u.Stones=0;
        }
        foreach(var v in Actors)
        {
            if(!Enemies(u,v))continue;
            int mask=0;
            foreach(var voice in choir)if(LineDistance(v.At,voice.A,voice.B)<=voice.Radius+v.Radius-.48f)mask|=1<<(int)voice.Kind;
            bool inside=f.Contains(v.At);
            if(mask==0 && !inside)continue;
            // Three pools are still one element, and there is a limit for all.
            float part=(inside?ChordGust:0)+ChordVoice*System.Numerics.BitOperations.PopCount((uint)mask)+
                (comet && V.Distance(v.At,f.A)<=ConcordCore?ChordComet:0);
            if(!Spell(u,v,Scale(f.Power,share)*Min(ChordCap,part),f.Critical,f.A) || !v.Alive)continue;
            bool Hears(Element e)=>(mask&1<<(int)e)!=0;
            if(Hears(Element.Fire))Singe(u,v,SearTime);
            // Only one of them moves the body: water lifts, stone stuns, wind shoves.
            if(Hears(Element.Water)){Soak(v);Disable(u,v,JetLift);}
            else if(Hears(Element.Earth))Disable(u,v,24);
            else Push(u,v,Normal(v.At-f.A,f.Move)*(Hears(Element.Air)?2.2f:1.1f));
        }
    }

    // ------------------------------------------------------- the soft spells
    // Harm that cannot be dodged comes in small bites and never as a blow.
    void Wear(Unit u,Unit v,float power)
    {
        if(v.Safe>Now || v.Invulnerable || !v.Alive)return;
        v.Contact=u.Contact=Now;
        ApplyLoss(u,v,Math.Max(1,(int)(ContestPower(u,v,(int)power)*(1-v.Traits.Defence))),v.At);
    }
    // Somebody who burns, by the wall or by an orb. It never stacks.
    void Singe(Unit u,Unit v,int ticks,int rank=0)
    {
        Sear(v);
        var mark=Marked(u,v,FieldKind.Scorch);
        if(mark==null)
        {
            mark=Make(u,FieldKind.Scorch,v.At,v.At,.4f,ticks);
            mark.Target=v.Id;
        }
        mark.Health=Math.Max(mark.Health,rank);mark.End=Math.Max(mark.End,Now+ticks);
    }
    void Burn(Unit u,Field f)
    {
        int n=u.Build.Rank(Art.Blaze);
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || v.Safe>Now || LineDistance(v.At,f.A,f.B)>f.Radius+v.Radius)continue;
            Singe(u,v,100,n);
            // Creatures shy away from it, as often as the fire is strong.
            if(!Small(v) || f.Health<=0 || (Now+v.Id)%14!=0)continue;
            float side=V.Dot(v.At-f.A,f.Move);
            v.At=Walk(v,v.At,v.At+f.Move*(side>=0?1.1f:-1.1f));
            f.Health--;Emit(Spark.Kindle,u,v.At,f.Move,0,v.Id);
        }
    }
    void Smoulder(Unit u,Field f)
    {
        if(!Live(f.Target,out var v) || v.Wet>Now){f.End=Now;return;}
        f.A=f.B=v.At;
        if(f.Health>=10)v.Slow=Math.Max(v.Slow,Now+4);
        if((Now-f.Born)%15==0)Wear(u,v,MagePower(u,Art.Blaze)*(u.Build.Rank(Art.Flame)>=5?1.12f:1));
    }
    // Her own things drift along: stones always, water and fire if it is strong.
    void Herd(Unit u,V at,float reach,float speed,bool all)
    {
        foreach(var s in Fields)
        {
            if(s.Owner!=u.Id || s.End<=Now)continue;
            bool stone=s.Kind==FieldKind.Boulder && s.Move==default,rest=all && (s.Kind==FieldKind.Blaze || s.Kind==FieldKind.Essence && s.Element==Element.Water);
            if(!stone && !rest)continue;
            V mid=(s.A+s.B)*.5f;float d=V.Distance(mid,at);
            if(d>reach || d<.5f)continue;
            V step=(at-mid)/d*speed;
            if(Ground.Visible(mid,mid+step)){s.A+=step;s.B+=step;}
        }
    }
    void Swirl(Unit u,Field f,int t)
    {
        int n=u.Build.Rank(Art.Vortex);
        Pull(u,f.A,f.Radius,.058f+.002f*n);
        foreach(var v in Actors)
        {
            if(!Enemies(u,v) || V.Distance(v.At,f.A)>f.Radius)continue;
            if(Small(v))v.At=Ground.Path(v,v.At,Limit(v.At,f.A,.04f));
            if(t%20==10)Wear(u,v,MagePower(u,Art.Vortex));
        }
        Herd(u,f.A,f.Radius+1,.045f,n>=7);
        if(f.End!=Now+1)return;
        Emit(Spark.Release,u,f.A,f.Move,n,step:0);
        if(n<10)return;
        foreach(var v in Actors)if(Enemies(u,v) && V.Distance(v.At,f.A)<1.8f+v.Radius)Disable(u,v,30);
    }
    void Encase(Unit u,Unit v,int rank)
    {
        if(rank>=10){v.Rooted=v.Slow=v.ChillEnd=0;v.Chill=0;}
        int end=Now+ShellTime(rank);
        Interrupt(v);LetGo(v);
        v.Safe=Math.Max(v.Safe,end);v.Stunned=Math.Max(v.Stunned,end);v.Frozen=end;
        var f=Make(u,FieldKind.Shell,v.At,v.At,.9f,end-Now);
        f.Target=v.Id;f.Health=rank;
        Emit(Spark.Encase,u,v.At,default,rank,v.Id);
    }
    void Hold(Unit u,Field f)
    {
        if(!Live(f.Target,out var v)){f.End=Now;return;}
        f.A=f.B=v.At;
        if(f.Health>=4 && (Now-f.Born)%12==6)Heal(u,v,(int)(v.MaxHp*.012f));
        if(f.End!=Now+1)return;
        v.Frozen=0;
        Emit(Spark.Release,u,f.A,f.Move,f.Health,v.Id,step:1);
        foreach(var w in Actors)
        {
            if(!Enemies(u,w) || V.Distance(w.At,f.A)>2.9f+w.Radius)continue;
            Chill(u,w,2,150);
            if(f.Health>=7)Soak(w);
        }
    }
}
