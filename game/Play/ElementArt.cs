using System;
using Catallaxy.World;
using Godot;

using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;

// Thessa's magic. Every picture is a function of the battle state and the age
// of an event. Radii come from the rules, richness from the rank: a novice
// throws a ball of fire, a master a dragon.
internal sealed partial class SpellArt
{
    static readonly Color fireDye=new("ff6416"),goldDye=new("ffb02a"),waterDye=new("2596ff"),windDye=new("7df0cc"),
        stoneDye=new("b89a86"),amberDye=new("ffb23c"),mudDye=new("8a5c34"),steamDye=new("e8f4ff"),smokeDye=new("6d5a62"),flashDye=new("ff8a34");
    static readonly Color[] elementDye=[fireDye,waterDye,windDye,amberDye];
    internal static Color Dye(Element e)=>elementDye[(int)e];
    // What her hands hold while she casts
    internal static Color Hold(Unit u,ActionState a)=>a.Slot==Slot.Basic?Dye(u.Attuned):Battle.Skilled(u,a.Slot) switch
    {
        Art.Orbs=>Colors.White,Art.Concord=>goldDye,Art.Bolt=>boltDye,Art.Shell=>iceDye,var art=>Dye(ElementBook.Of(art))
    };
    static readonly Color boltDye=new("8fc8ff"),rockDye=new("8d7d74");
    ElementBrush el=null!;
    static float Chance(int i,float seed=0){float v=Sin(i*12.9898f+seed*78.233f)*43758.547f;return v-Floor(v);}
    static Vector3 Around(float a,float r=1)=>new(Cos(a)*r,0,Sin(a)*r);

    // Sparks, drops or flames thrown from one place, on real parabolas.
    void Shower(Puff kind,Vector3 at,int count,int seed,float age,float life,float speed,float rise,float size,Color c,
        float gravity=11,float stretch=1,float heat=.5f,bool back=false,V push=default)
    {
        if(age<0 || age>life)return;
        for(int i=0;i<count;i++)
        {
            float r=Chance(i,seed),q=Chance(i+91,seed),t=age/60*(.8f+.4f*q),k=age/(life*(.55f+.45f*r));
            if(k>=1)continue;
            var fly=Around(i*2.39996f+seed,speed*(.35f+.65f*r))+new Vector3(push.X,0,push.Y);
            var p=at+fly*t+Vector3.Up*(rise*(.5f+.5f*q)*t-gravity*.5f*t*t);
            if(p.Y<at.Y-.2f)continue;
            float s=size*(.6f+.6f*q)*(kind is Puff.Smoke or Puff.Flame or Puff.Splash?.7f+k*.8f:1-k*.7f);
            if(kind is Puff.Spark or Puff.Drop && stretch>1)
            {
                var v=fly+Vector3.Up*(rise*(.5f+.5f*q)-gravity*t);
                el.Beam(kind,p-v*(.02f*stretch),p+v*.012f*stretch,s,c,1-k*k,r,heat);
            }
            else el.Mote(kind,p,s,s*stretch,c,1-k*k*.6f,r+q,kind is Puff.Flame or Puff.Smoke or Puff.Splash?k:0,heat,back?r*6:(r-.5f)*.7f,back);
        }
    }
    void ElementWeave(Playfield game)
    {
        var sim=game.Sim;int now=sim.Now;var me=game.Hero;
        bool crowd=game.InMatch && game.View?.People.Arena?.Fort is {Small:false};
        bool Near(V at)=>V.DistanceSquared(at,me.At)<26*26;
        foreach(var f in sim.Fields)
        {
            if(f.Kind is not (FieldKind.Essence or FieldKind.Blaze or FieldKind.Scorch or FieldKind.Vortex or FieldKind.Shell or FieldKind.Eruption or FieldKind.Concord or
                    FieldKind.Boulder or FieldKind.Ice or FieldKind.Mist or FieldKind.Current or FieldKind.Shock) ||
                f.End<=now || !Near(f.A) || sim.At(f.Owner) is not {Kind:Kind.Thessa} u)continue;
            bool low=game.Config.Reduced || crowd && u!=me && f.Kind!=FieldKind.Concord;
            switch(f.Kind)
            {
                case FieldKind.Essence:Standing(f,u,now,low);break;
                case FieldKind.Eruption:Swelling(f,u,now,low);break;
                case FieldKind.Boulder:Rock(f,u,now,low);break;
                case FieldKind.Current:Running(f,game,u,now,low);break;
                case FieldKind.Shock:Crackling(f,now,low);break;
                case FieldKind.Ice:Sheet(f,now,low);break;
                case FieldKind.Mist:Fog(f,now,low);break;
                case FieldKind.Blaze:Firewall(f,u,now,low);break;
                case FieldKind.Scorch:Smoulder(f,now,low);break;
                case FieldKind.Vortex:Maelstrom(f,u,now,low);break;
                case FieldKind.Shell:Casket(f,now,low);break;
                case FieldKind.Concord:
                    // The day itself holds its breath.
                    if(!game.Config.Reduced && V.Distance(f.A,me.At)<17 && now-f.Start<=Battle.ConcordTime)
                        el.Dusk(ChordDusk(Battle.Kinds(sim.Choir(u,f.A,f.Radius)))*Soft(-2,26,now-f.Start));
                    GreatChord(sim,f,u,now,low);break;
            }
        }
        foreach(var s in sim.Shots)
        {
            if(s.Kind is not (ShotKind.Ember or ShotKind.Magma or ShotKind.Mote or ShotKind.Orb) || !Near(s.At) || sim.At(s.Owner) is not {} u)continue;
            Hurled(s,u,now,game.Config.Reduced || crowd && u!=me);
        }
        foreach(var u in sim.Actors)
            if(u.Kind==Kind.Thessa && u.Alive && Near(u.At) && game.Figures.TryGetValue(u.Id,out var model) && model.Parent.Visible && model.Body is {} body)
                Aura(u,body,now,game.Config.Reduced || crowd && u!=me);
        foreach(var v in sim.Actors)if(v.Alive && Near(v.At))Afflicted(v,now,game.Config.Reduced);
        for(int i=game.Feedback.Count-1;i>=0;i--)
        {
            var e=game.Feedback[i];int age=now-e.Tick;
            if(age>=0 && Near(e.At) && sim.At(e.Actor) is {Kind:Kind.Thessa} u)
                Struck(game,e,u,age,game.Config.Reduced || crowd && u!=me);
        }
    }

    // ------------------------------------------------------------ things in flight
    void Hurled(Shot s,Unit u,int now,bool low)
    {
        var d=Axis(Battle.Normal(s.Velocity,V.UnitX));var side=new Vector3(-d.Z,0,d.X);
        int age=now-s.Start,n=u.Build.Rank(Art.Ember),tier=Tier(n);
        var p=Clearing.Ground(s.At,1.05f);
        float travelled=age*s.Velocity.Length();
        if(s.Kind==ShotKind.Orb)
        {
            var e=(Element)(s.Bounces&3);var c=Dye(e);float wide=s.Child?1.15f:1.65f;
            p=Clearing.Ground(s.At,1.15f);
            for(int i=1;i<(low?5:13);i++)
            {
                float k=i/13f;if(i*.2f>travelled)break;
                var q=p-d*(i*.2f)+side*Sin((now-i)*.55f+s.Id)*.1f*k;
                el.Mote(e==Element.Fire?Puff.Flame:Puff.Star,q,wide*.5f*(1-k),wide*.55f*(1-k),c,1-k,Chance(i,s.Id),k,.4f,0,i>4);
            }
            el.Beam(Puff.Spark,p-d*Min(2.4f,travelled),p,.3f*wide,c,.8f);
            Sphere(p,e,wide,s.Id,now,low);
            return;
        }
        if(s.Kind==ShotKind.Mote)
        {
            var c=elementDye[s.Bounces&3];
            el.Mote(Puff.Glow,p,1.1f,1.1f,c,.8f);
            el.Mote(Puff.Star,p,.95f,.95f,c,1,0,0,0,now*.2f);
            for(int i=1;i<(low?4:9);i++)
            {
                float k=i/9f;if(i*.17f>travelled)break;
                var q=p-d*(i*.17f)+Vector3.Up*Sin((now-i)*.7f)*.09f+side*Cos((now-i)*.7f)*.09f;
                el.Mote(Puff.Star,q,.42f*(1-k),.42f*(1-k),c,1-k);
            }
            return;
        }
        if(s.Kind==ShotKind.Magma)
        {
            float bob=.55f+.28f*Abs(Sin(age*.34f));
            p=Clearing.Ground(s.At,bob);
            el.Rock(Rubble.Boulder,p,Vector3.One*.33f,new(age*.31f,s.Id,age*.17f),new Color("5a4448"),1,0,Chance(s.Id));
            el.Mote(Puff.Glow,p,1.7f,1.7f,fireDye,.75f);
            el.Flat(Puff.Glow,Clearing.Ground(s.At,.12f),.9f,fireDye,.7f);
            for(int i=1;i<(low?3:8);i++)
                if(i*.2f<travelled)el.Mote(Puff.Flame,p-d*(i*.2f)+Vector3.Up*.04f*i,.62f-.055f*i,.72f-.055f*i,fireDye,1,Chance(i,s.Id),i/9f,.5f,0,i>3);
            return;
        }
        var fire=s.Critical?goldDye:tier==3?new Color("ff7a1a"):fireDye;
        // The shot carries its charge in its width.
        float heat=Math.Clamp((s.Radius-.42f)*4,0,1),size=s.Child?.2f:.22f+.012f*n+.3f*heat;
        el.Flat(Puff.Glow,Clearing.Ground(s.At,.12f),2.1f+.1f*n,fire,.75f);
        el.Mote(Puff.Glow,p,size*7,size*7,fire,.6f);
        bool dragon=tier==3 && heat>.6f;
        if(!s.Child)el.Lamp(p+Vector3.Up*.5f,fire,3.6f+2.6f*heat,1.6f+1.8f*heat);
        if(dragon)
        {
            // The dragon: a head with open jaws and a body that swims behind it.
            float swim(float k)=>Sin((now*.33f)-k*.75f);
            int links=low?8:15;
            for(int i=links;i>=1;i--)
            {
                float back=i*.27f;if(back>travelled+.3f)continue;
                float k=i/(float)links,r=.36f*(1-k*.8f);
                var q=p-d*back+side*swim(i)*.34f*Min(1,i*.3f)+Vector3.Up*(.16f*Cos(now*.3f-i*.7f)+.1f);
                el.Body(Mass.Ember,q,Vector3.One*r,fire,1,Chance(i,2),.02f,.5f);
                el.Mote(Puff.Flame,q+Vector3.Up*r*1.1f-d*.1f,r*2.1f,r*3.1f,goldDye,.95f,Chance(i,s.Id),.12f,.7f);
                if(i%4==0)for(int w=-1;w<=1;w+=2)el.Beam(Puff.Spark,q+side*w*r,q+side*w*(r+.5f)-d*.35f-Vector3.Up*.1f,.16f,goldDye,.9f);
            }
            el.Head(p+Vector3.Up*.08f+side*swim(0)*.05f,d,.66f+.06f*Sin(now*.5f),new("ff8a22"));
            el.Mote(Puff.Star,p+d*.55f+Vector3.Up*.25f,1.3f,1.3f,goldDye,.8f);
        }
        else
        {
            el.Body(Mass.Ember,p,Vector3.One*size,fire,1,Chance(s.Id),0,.55f,now*.1f);
            el.Body(Mass.Ember,p,Vector3.One*size*.62f,goldDye,1,Chance(s.Id,4),0,.3f);
        }
        int tail=low?5:s.Child?7:12+n;
        for(int i=1;i<tail;i++)
        {
            float back=i*.16f,k=i/(float)tail;
            if(back>travelled+.2f)break;
            var q=p-d*back+(side*(Chance(i,now/3)-.5f)+Vector3.Up*(Chance(i+7,now/3)-.42f))*(.3f*k+.05f);
            el.Mote(Puff.Flame,q,size*(2.5f-1.5f*k),size*(2.9f-1.5f*k),fire,1,Chance(i,s.Id),k*.85f,.75f-.5f*k,0,k>.5f);
            if(i%4==0 && !low)el.Mote(Puff.Smoke,q+Vector3.Up*.25f*k,size*2.2f,size*2.2f,smokeDye,.35f*(1-k),Chance(i),k,0,i,true);
        }
        if(low)return;
        if(tier>=1 && heat>.2f && !dragon)
            for(int w=0;w<tier+1;w++)
                for(int i=0;i<9;i++)
                {
                    float back=i*.15f;if(back>travelled)break;
                    float a=(now-i*1.1f)*.55f+w*Tau/(tier+1),r=size*1.55f;
                    el.Mote(Puff.Star,p-d*back+(side*Cos(a)+Vector3.Up*Sin(a))*r,.34f-.03f*i,.34f-.03f*i,goldDye,1-i/9f);
                }
        Shower(Puff.Spark,p-d*.5f,5+n/2,s.Id+now/9,now%9*2,18,1.6f,1.5f,.07f,goldDye,5,2);
    }

    // ------------------------------------------------------------ standing elements
    void Standing(Field f,Unit u,int now,bool low)
    {
        int age=now-f.Born,left=f.End-now;
        float grow=Soft(-2,9,age),fade=Soft(0,20,left);
        float seed=Chance(f.Id);
        var at=Clearing.Ground(f.A,.09f);
        switch(f.Element)
        {
            case Element.Water:
                el.Body(Mass.Ground,at,new(f.Radius*1.06f,1,f.Radius*1.06f),new(waterDye,f.Radius),grow,seed,0,fade);
                el.Flat(Puff.Glow,at+Vector3.Up*.03f,f.Radius*1.3f,waterDye,.28f*fade);
                if(low)break;
                for(int i=0;i<6;i++)
                {
                    float t=(now*.016f+Chance(i,f.Id))%1;
                    var q=at+Around(i*2.4f+f.Id+Floor(now*.016f+Chance(i,f.Id))*1.7f,f.Radius*.72f*Chance(i+3,f.Id));
                    if(i<3)el.Flat(Puff.Ring,q+Vector3.Up*.03f,.5f*t+.08f,new("bfe9ff"),.75f*fade,0,t);
                    else el.Mote(Puff.Drop,q+Vector3.Up*(.9f*t),.11f*(1-.5f*t),.11f*(1-.5f*t),waterDye.Lightened(.2f),Sin(PI*t)*fade);
                }
                break;
            case Element.Air:Whirlwind(at,f.Radius*grow,2.5f+.1f*u.Build.Rank(Art.Gale),0,seed,now,fade*grow,u.Build.Rank(Art.Gale)>=10,low);break;
            default:Rampart(f,u,now,low);break;
        }
    }
    void Whirlwind(Vector3 at,float r,float height,float fire,float seed,int now,float alpha,bool pull,bool low)
    {
        var c=fire>.5f?fireDye:windDye;
        el.Body(Mass.Whirl,at,new(r*1.25f,height,r*1.25f),new(c,alpha),1,seed,fire,fire>.5f?1.7f:1.25f);
        el.Body(Mass.Whirl,at,new(r*.72f,height*.92f,r*.72f),new(fire>.5f?goldDye:new Color("d8fff0"),alpha*.9f),1,seed+.4f,fire,2.1f);
        el.Flat(Puff.Glow,at+Vector3.Up*.03f,r*1.8f,c,(fire>.5f?.75f:.35f)*alpha);
        el.Flat(Puff.Ring,at+Vector3.Up*.05f,r*(1.1f-.5f*(now*.03f%1)),c,.75f*alpha,seed,.25f+.5f*(now*.03f%1));
        int bits=low?5:16;
        for(int i=0;i<bits;i++)
        {
            float t=(now*.014f+Chance(i,seed))%1,a=now*.21f+i*2.4f+t*5,w=r*(.45f+.85f*t);
            var p=at+Around(a,w)+Vector3.Up*(height*t*.9f+.1f);var q=at+Around(a-.42f,w*.97f)+Vector3.Up*(height*(t-.035f)*.9f+.1f);
            el.Beam(Puff.Spark,q,p,fire>.5f?.09f:.06f,fire>.5f?goldDye:i%3==0?new("b9e27a"):new("eafff6"),Sin(PI*t)*alpha);
            if(fire>.5f && i%2==0)el.Mote(Puff.Flame,p,.75f,.95f,fireDye,.9f*alpha,Chance(i,seed),t*.7f,.5f);
        }
        if(!pull || low)return;
        for(int i=0;i<10;i++)
        {
            float t=(now*.021f+Chance(i,9))%1,a=i*.628f+t*1.3f,w=3.1f*(1-t)+r*.5f;
            el.Beam(Puff.Spark,at+Around(a-.22f,w+.35f)+Vector3.Up*.25f,at+Around(a,w)+Vector3.Up*.3f,.07f,windDye,Sin(PI*t)*alpha*.9f);
        }
    }
    void Rampart(Field f,Unit u,int now,bool low)
    {
        int n=u.Build.Rank(Art.Bulwark),tier=Tier(n),age=now-f.Born,left=f.End-now;
        V d=Battle.Normal(f.B-f.A,V.UnitX);
        float length=V.Distance(f.A,f.B),tall=(f.Flipped?.78f:1)*(1.62f+.06f*n),hurt=1-Math.Clamp(f.Health/Max(1,Battle.WallHealth(u,Art.Bulwark)*(f.Flipped?.5f:1)),0,1);
        int count=Math.Max(3,(int)(length/(low?.62f:.43f)));
        var dye=rockDye;
        for(int i=0;i<=count;i++)
        {
            float t=i/(float)count,mid=1-Abs(t-.5f)*2,r=Chance(i,f.Id),q=Chance(i+40,f.Id);
            float delay=(1-mid)*5+r*2;
            float x=Math.Clamp((age-delay)/7,0,1),rise=x>=1?1:1-Pow(1-x,3)*Cos(x*4.2f);
            float sink=Soft(-2,13,left-r*4);
            float h=tall*(.72f+.42f*mid+.3f*r)*rise*sink*(1-.3f*hurt*q);
            var p=Clearing.Ground(f.A+d*(t*length)+f.Move*((q-.5f)*.22f),-.06f);
            el.Rock(Rubble.Pillar,p,new(.33f+.1f*q,Max(.02f,h),.33f+.09f*r),new((q-.5f)*.22f,r*6.3f,(r-.5f)*.2f),dye.Lightened(.1f*(q-.5f)),0,tier==3?1:tier==2?.35f:0,r);
            if(low)continue;
            for(int s=-1;s<=1;s+=2)
                if(Chance(i+s*13,f.Id)>.35f)
                    el.Rock(Rubble.Boulder,p+Axis(f.Move)*(s*(.36f+.1f*r))+Vector3.Up*.1f,Vector3.One*(.13f+.12f*q)*rise*sink,new(r*5,q*6,r),dye.Darkened(.08f),0,0,q);
            if(tier>=1 && i%2==0 && !f.Flipped)
                for(int s=-1;s<=1;s+=2)
                {
                    // Crystals from rank four. They are what slows.
                    float grow=Soft(7,17,age-delay)*sink;
                    el.Rock(Rubble.Crystal,p+Axis(f.Move)*(s*.42f),new(.09f+.03f*q,(.5f+.3f*r+.03f*n)*grow,.09f+.03f*q),new(s*f.Move.Y*.55f,r*3,-s*f.Move.X*.55f),amberDye,0,1,r);
                    if(i%4==0)el.Mote(Puff.Star,p+Axis(f.Move)*(s*.62f)+Vector3.Up*.6f*grow,.5f,.5f,amberDye,(.4f+.4f*Sin(now*.1f+i))*grow);
                }
        }
        if(tier==3)el.Beam(Puff.Glow,Clearing.Ground(f.A,.3f),Clearing.Ground(f.B,.3f),1.5f,amberDye,.4f*Soft(0,20,left));
    }

    // ------------------------------------------------------------ warnings
    void Swelling(Field f,Unit u,int now,bool low)
    {
        if(f.Start<=now)return;
        float q=Math.Clamp((now-f.Born)/(float)Math.Max(1,f.Start-f.Born),0,1),seed=Chance(f.Id);
        var at=Clearing.Ground((f.A+f.B)*.5f,.1f);
        switch(f.Element)
        {
            case Element.Water:
                el.Body(Mass.Ground,at,new(f.Radius,1,f.Radius),new(waterDye,f.Radius),.25f+.75f*q,seed,0,.35f+.5f*q);
                el.Flat(Puff.Rune,at+Vector3.Up*.05f,f.Radius*.98f,new("8fdcff"),.55f+.45f*q,seed,Min(.99f,.2f+q),1);
                for(int i=0;i<(low?6:16);i++)
                {
                    float t=(q*1.7f+Chance(i,f.Id))%1,a=i*2.4f+t*2.6f;
                    el.Mote(Puff.Drop,at+Around(a,f.Radius*(1.05f-t))+Vector3.Up*(.12f+.5f*t*t),.13f,.13f,waterDye.Lightened(.25f),Sin(PI*t));
                }
                el.Mote(Puff.Splash,at+Vector3.Up*.45f*q,1.3f*q,1.1f*q,waterDye,q,seed,.25f,0);
                break;
            case Element.Fire:
                el.Mote(Puff.Glow,at+Vector3.Up*.5f,1+2.4f*q,1+2.4f*q,fireDye,q);
                el.Body(Mass.Ember,at+Vector3.Up*.45f,Vector3.One*(.15f+.35f*q),goldDye,1,seed,.1f,.5f);
                break;
            default:
                Shower(Puff.Smoke,at,low?4:10,f.Id,q*24,30,2.4f,1.6f,.8f,stoneDye,3,1,0,true);
                el.Flat(Puff.Crack,at,f.Radius*1.7f,amberDye,.9f,seed,.2f,q);
                break;
        }
    }
    // A boulder that came out of the ground, or rolls on the wind.
    void Rock(Field f,Unit u,int now,bool low)
    {
        int age=now-f.Born;
        float rise=Soft(-1,7,age),sink=Soft(0,16,f.End-now),r=f.Radius,x=Chance(f.Id);
        bool rolls=f.Move!=default;
        var at=Clearing.Ground(f.A,.05f);
        float turn=rolls?age*.34f:0;var d=Axis(Battle.Normal(f.Move,V.UnitX));
        var dye=rockDye;
        el.Rock(Rubble.Boulder,at+Vector3.Up*(r*.72f*rise*sink-.1f),new Vector3(r*1.02f,r*1.12f,r*.98f)*(.3f+.7f*rise)*sink,new(turn*d.Z,x*6,-turn*d.X),dye,0,.12f,x);
        for(int i=0;i<(low?3:7) && !rolls;i++)
            el.Rock(Rubble.Boulder,at+Around(i*2.4f+x,r*(.85f+.25f*Chance(i,f.Id)))+Vector3.Up*.08f,Vector3.One*(.13f+.14f*Chance(i+3,f.Id))*sink,new(i,i*2,0),dye.Darkened(.12f),0,0,Chance(i));
        if(rolls)
        {
            Shower(Puff.Smoke,at,low?3:8,f.Id+now/7,now%7*3,24,2,1.6f,1.1f,stoneDye.Lightened(.1f),2,1,0,true);
            for(int i=0;i<(low?3:9);i++)
            {
                var q=at-d*(.5f+i*.22f)+new Vector3(-d.Z,0,d.X)*((Chance(i,now/3)-.5f)*1.7f)+Vector3.Up*(.3f+1.3f*Chance(i+6,now/3));
                el.Beam(Puff.Spark,q-d*.9f,q,.08f,windDye,.8f*(1-i/9f));
            }
        }
        float hurt=1-Math.Clamp(f.Health/(Battle.WallHealth(u,Art.Rock)*.8f),0,1);
        if(hurt>.05f)el.Flat(Puff.Crack,at+Vector3.Up*.02f,r*1.8f,amberDye,hurt,x,.2f,.6f);
    }
    static readonly Color iceDye=new("bfeaff"),frostDye=new("7fd2ff");
    // The current: a ball of light on its perch, with its tail behind it.
    void Running(Field f,Playfield game,Unit u,int now,bool low)
    {
        int past=now-f.Exposed;bool rests=past>=0;
        var at=Clearing.Ground(f.A,1.15f);var from=Clearing.Ground(f.B,1.15f);
        float beat=1+.18f*Sin(now*.9f);
        el.Lamp(at,boltDye,4.5f,2.4f*(.75f+.4f*Chance(now/2,f.Id)));
        el.Mote(Puff.Glow,at,2*beat,2*beat,boltDye,.8f);
        el.Mote(Puff.Star,at,1.2f*beat,1.2f*beat,Colors.White,1,0,0,0,now*.35f);
        float tail=rests?1-Soft(0,8,past):1;
        if(tail>.02f && (at-from).Length()>.2f)Bolt(from,at,.075f,boltDye,tail,f.Id+now/2*31,low);
        if(!rests)return;
        // It crawls over whatever carries it and shows how long it will stay.
        for(int i=0;i<(low?1:3);i++)
        {
            float a=now/3*1.7f+i*2.1f;
            Bolt(at+Around(a,.7f)-Vector3.Up*.7f,at+Around(a+1.5f,.6f)+Vector3.Up*.35f,.028f,boltDye,.9f,f.Id+i+now/3,true);
        }
        var foot=Clearing.Ground(f.A,.1f);float left=1-Math.Clamp(past/(float)Battle.StayTicks,0,1);
        el.Flat(Puff.Ring,foot,.55f+.75f*left,boltDye,.9f,.2f,.15f);
        // Only she sees where it wants to go next.
        if(u!=game.Hero || f.Health<=0 || game.Sim.Onward(u,f,game.Aim) is not {} next)return;
        var goal=Clearing.Ground(next.At,.1f);var way=goal-foot;int dots=Math.Clamp((int)(way.Length()/.45f),2,14);
        for(int i=1;i<dots;i++)el.Flat(Puff.Glow,foot+way*(i/(float)dots),.2f,boltDye,.35f+.65f*Max(0,Sin(now*.4f-i*.9f)));
        el.Flat(Puff.Rune,goal,.8f,boltDye,.8f,.3f,.99f,2);
    }
    // A charged pool: arcs over the water, closer and closer together.
    void Crackling(Field f,int now,bool low)
    {
        if(f.Start<=now)return;
        float q=Math.Clamp((now-f.Born)/(float)Math.Max(1,f.Start-f.Born),0,1),r=f.Radius;
        var at=Clearing.Ground(f.A,.14f);
        el.Body(Mass.Ground,at,new(r*1.05f,1,r*1.05f),new(waterDye,r),1,Chance(f.Id),1,.45f+.55f*q);
        el.Lamp(at+Vector3.Up*.8f,boltDye,r*2.6f,(1+2.5f*q)*(.7f+.5f*Chance(now/2,f.Id)));
        for(int i=0;i<(low?2:4+(int)(6*q));i++)
        {
            float a=i*2.4f+now/3*1.9f;
            Bolt(at+Around(a,r*(.35f+.6f*Chance(i,now/3))),at+Around(a+1.1f,r*(.3f+.65f*Chance(i+9,now/3)))+Vector3.Up*.15f,.03f+.02f*q,boltDye,.55f+.45f*q,f.Id+i+now/3,true);
        }
    }
    // The jet: a column of water with whoever it caught on its crown.
    internal static float Crest(int age)=>age<0 || age>Battle.JetLift?0:3.1f*Sin(PI*age/Battle.JetLift);
    void Geyser(Vector3 at,float r,int seed,int age,bool low)
    {
        const int life=46;
        if(age>life)return;
        float q=age/(float)life,fade=1-Soft(Battle.JetLift-6,life,age),burst=1-Soft(0,9,age);
        float height=.3f+.7f*Crest(age)+.5f*burst,thin=.68f-.14f*Crest(age)/3.1f;
        el.Lamp(at+Vector3.Up*1.4f,waterDye,5.5f,2.2f*fade);
        el.Body(Mass.Column,at,new(r*thin,height,r*thin),new(waterDye,fade),1,Chance(seed),1.25f,.7f);
        el.Body(Mass.Column,at,new(r*thin*.55f,height*1.1f,r*thin*.55f),new(new Color("8fd4ff"),fade),1,Chance(seed+1),1.25f,1.3f);
        // Fast threads climb along the outside.
        for(int i=0;i<(low?4:14);i++)
        {
            float k=(age*.075f+Chance(i,seed))%1,a=i*2.4f+age*.13f;
            var p=at+Around(a,r*thin*(.95f+.25f*k))+Vector3.Up*(height*k);
            el.Beam(Puff.Spark,p-Vector3.Up*.55f,p+Vector3.Up*.55f,.1f,new("e6f7ff"),Sin(PI*k)*fade);
        }
        // Foam boils on the crown and around the foot, soft and never still.
        var foam=new Color("dff3ff");
        for(int i=0;i<(low?7:18);i++)
        {
            float a=i*2.39996f+seed+age*.06f,k=(age*.05f+Chance(i,seed+2))%1,w=r*(.2f+.75f*k)*(.6f+.4f*Chance(i,seed));
            el.Mote(Puff.Smoke,at+Around(a,w)+Vector3.Up*(height+.3f*Sin(PI*k)-.7f*k*k),.7f+.3f*k,.5f+.3f*k,i%3==0?waterDye.Lightened(.45f):foam,.75f*fade*(1-k*k),Chance(i,seed),.12f+.55f*k,0,i);
            if(i%2==0)el.Mote(Puff.Smoke,at+Around(a,r*(.6f+.55f*k))+Vector3.Up*(.18f+.3f*Sin(PI*k)),.8f,.6f,foam,.7f*fade*(1-k*k),Chance(i,seed+4),.15f+.6f*k,0,i);
        }
        Shower(Puff.Drop,at+Vector3.Up*.4f,low?8:30,seed,age,life,3.6f,10,.15f,waterDye.Lightened(.3f),16,1.8f);
        Shower(Puff.Drop,at+Vector3.Up*height,low?5:18,seed+8,age-6,34,3,2.4f,.13f,waterDye.Lightened(.35f),13,1.6f);
        el.Flat(Puff.Ring,at+Vector3.Up*.03f,r*(.8f+.7f*Soft(0,20,age)),new("bfe9ff"),.8f*(1-q),Chance(seed),.55f+.4f*q);
    }
    // Stones on their way around her, low and heavy, below the bright orbs.
    void Girdle(Unit u,int now,bool low)
    {
        if(u.Stones==0)return;
        var foot=Clearing.Ground(u.At,.1f);float fade=Soft(0,40,u.StonesEnd-now),rise=Soft(-1,14,Battle.GirdTime-(u.StonesEnd-now));
        for(int i=0;i<u.Stones;i++)
        {
            float a=-now*.03f+i*Tau/u.Stones,x=Chance(i,u.Id);
            var p=foot+Around(a,Battle.GirdReach)+Vector3.Up*((.72f+.1f*Sin(now*.06f+i*2))*rise);
            el.Rock(Rubble.Boulder,p,new Vector3(.4f,.47f,.36f)*(.85f+.3f*x)*(.4f+.6f*fade),new(now*.02f+i,a,.3f*x),rockDye,0,.35f,x);
            // Crumbs follow each block and drop off.
            for(int k=1;k<(low?1:4);k++)
                el.Rock(Rubble.Boulder,p+Around(a+.2f*k+.05f*Sin(now*.1f+k),.12f*Chance(i+k,3))-Vector3.Up*(.06f*k),Vector3.One*(.1f-.02f*k)*fade,new(now*.09f+k,i,k),rockDye.Darkened(.1f),0,0,Chance(i+k));
        }
        el.Flat(Puff.Ring,foot,Battle.GirdReach+.12f,amberDye,.4f*fade,.4f,.6f);
    }
    void Sheet(Field f,int now,bool low)
    {
        float grow=Soft(-3,8,now-f.Born),fade=Soft(0,30,f.End-now),r=f.Radius*grow,x=Chance(f.Id);
        var at=Clearing.Ground(f.A,.11f);
        el.Body(Mass.Ground,at,new(r*1.04f,1,r*1.04f),new(new Color("a5dcf5"),r),1,x,0,.95f*fade);
        el.Flat(Puff.Crack,at+Vector3.Up*.03f,r*1.1f,new("f2fbff"),.65f*fade,x,.12f,.35f);
        el.Flat(Puff.Glow,at+Vector3.Up*.02f,r*1.15f,iceDye,.4f*fade);
        int teeth=low?6:14;
        for(int i=0;i<teeth;i++)
        {
            float q=Chance(i,f.Id),a=Tau*i/teeth+q*.3f;
            el.Rock(Rubble.Crystal,at+Around(a,r*.97f)-Vector3.Up*.05f,new(.07f,(.16f+.24f*q)*fade*grow,.07f),new(Sin(a)*.5f,a,-Cos(a)*.5f),iceDye,0,.75f,q);
            if(i%3==0)el.Mote(Puff.Star,at+Around(a*2.3f,r*q)+Vector3.Up*.1f,.3f,.3f,Colors.White,Max(0,Sin(now*.05f+i*2))*fade);
        }
    }
    void Fog(Field f,int now,bool low)
    {
        float fade=Soft(-2,14,now-f.Born)*Soft(0,34,f.End-now),r=f.Radius;
        var at=Clearing.Ground(f.A,.2f);
        int puffs=low?12:34;
        for(int i=0;i<puffs;i++)
        {
            float q=Chance(i,f.Id),a=i*2.39996f+now*.003f*(q+.4f),w=r*.92f*Sqrt((i+.5f)/puffs);
            el.Mote(Puff.Smoke,at+Around(a,w)+Vector3.Up*(.35f+1.15f*q+.12f*Sin(now*.03f+i)),2,1.7f,steamDye,.62f*fade,q,.25f+.12f*Sin(now*.02f+i),0,i,i%2==0);
        }
    }
    // Wet, cold and frozen show on the body, whoever wears it.
    void Afflicted(Unit v,int now,bool low)
    {
        var foot=Clearing.Ground(v.At,.08f);float wide=v.Radius+.18f;
        if(v.Frozen>now)
        {
            float left=Soft(0,8,v.Frozen-now);
            for(int i=0;i<(low?5:9);i++)
            {
                float a=Tau*i/9+v.Id,q=Chance(i,v.Id);
                el.Rock(Rubble.Crystal,foot+Around(a,wide*(.7f+.3f*q)),new(.2f+.05f*q,(1.25f+.8f*q)*left,.18f),new(Sin(a)*.2f,a,-Cos(a)*.2f),frostDye,0,.3f,q,.8f);
            }
            el.Mote(Puff.Glow,foot+Vector3.Up,2.6f,3,frostDye,.2f);
            el.Flat(Puff.Rune,foot,wide+.5f,iceDye,.9f,.3f,.99f,1);
            return;
        }
        if(v.ChillEnd>now && v.Chill>0)
        {
            for(int i=0;i<2+2*v.Chill;i++)
            {
                float t=(now*.012f+Chance(i,v.Id))%1;
                el.Mote(Puff.Star,foot+Around(i*2.4f+t*2,wide)+Vector3.Up*(1.9f*(1-t)),.26f,.26f,iceDye,Sin(PI*t));
            }
            el.Flat(Puff.Ring,foot,wide+.15f+.12f*v.Chill,frostDye,.5f+.15f*v.Chill,.4f,.2f);
        }
        if(v.Wet<=now)return;
        // Soaked through: the wind can freeze them now.
        bool ripe=now-v.WetFrom>=Battle.SoakTime;
        if(ripe)el.Flat(Puff.Ring,foot,wide+.22f,waterDye.Lightened(.2f),.75f,.3f,.15f+.1f*Sin(now*.12f));
        for(int i=0;i<(low?2:ripe?8:4);i++)
        {
            float t=(now*.026f+Chance(i,v.Id+3))%1;
            el.Mote(Puff.Drop,foot+Around(i*2.4f+Floor(now*.026f+Chance(i,v.Id+3)),wide*.8f)+Vector3.Up*(1.7f*(1-t*t)),.12f,.16f,waterDye.Lightened(.25f),.95f);
        }
    }
    // ------------------------------------------------------------ the great chord
    static float ChordDusk(int kinds)=>Min(.72f,.2f+.18f*kinds);
    // Nothing here is decoration: every light belongs to something of hers that
    // will break loose, and the comet only comes for three kinds of them.
    void GreatChord(Battle sim,Field f,Unit u,int now,bool low)
    {
        int t=now-f.Start,n=u.Build.Rank(Art.Concord);
        if(t<0)return;
        float R=f.Radius,seed=Chance(f.Id),q=Min(1,t/(float)Battle.ConcordTime);
        var at=Clearing.Ground(f.A,.1f);
        if(t>Battle.ConcordTime)
        {
            // The last echo draws itself together before it rings out.
            float e=(t-Battle.ConcordTime)/(float)Battle.EchoTime;
            el.Flat(Puff.Ring,at+Vector3.Up*.06f,R*(1.1f-.5f*e),goldDye,.4f+.6f*e,seed,.2f);
            el.Flat(Puff.Rune,at+Vector3.Up*.04f,R*.8f,goldDye,.5f*e,seed,.99f,4);
            return;
        }
        var choir=sim.Choir(u,f.A,R);int kinds=Battle.Kinds(choir);
        el.Flat(Puff.Glow,at,R*1.4f,goldDye,.18f+.12f*kinds*q);
        el.Flat(Puff.Rune,at+Vector3.Up*.06f,R,new("ffd98a"),.55f+.15f*kinds,seed,Min(.99f,.25f+t/22f),4);
        // The mark of every element lights up on the rim once it is there.
        for(int i=0;i<4;i++)
        {
            bool here=choir.Exists(v=>(int)v.Kind==i);var tint=elementDye[i];
            var p=at+Around(Tau*i/4+PI*.25f,R);
            el.Mote(Puff.Glow,p+Vector3.Up*.3f,here?1.5f:.5f,here?1.5f:.5f,tint,here?.9f:.3f);
            if(here)el.Mote(Puff.Star,p+Vector3.Up*.5f,1.1f+.2f*Sin(t*.3f+i),1.1f,tint.Lightened(.4f),.9f);
        }
        foreach(var voice in choir)
        {
            var tone=Dye(voice.Kind);var p=Clearing.Ground((voice.A+voice.B)*.5f,.12f);float s=Chance((int)(voice.A.X*91+voice.A.Y*37));
            // It hums louder and louder, and a thread of light ties it to the middle.
            el.Lamp(p+Vector3.Up,tone,voice.Radius*2.2f,1+3*q*q);
            el.Flat(Puff.Ring,p,voice.Radius*(1.05f-.45f*(t*.035f%1)),tone,.3f+.6f*q,s,.3f+.5f*(t*.035f%1));
            int pearls=low?4:12;
            for(int i=0;i<pearls;i++)
            {
                float k=(t*.022f+i/(float)pearls)%1;
                var a=p.Lerp(at,k)+Vector3.Up*(.2f+1.5f*Sin(PI*k));var b=p.Lerp(at,Min(1,k+.09f))+Vector3.Up*(.2f+1.5f*Sin(PI*Min(1,k+.09f)));
                el.Beam(Puff.Spark,a,b,.12f,tone.Lightened(.3f),Sin(PI*k)*(.4f+.6f*q));
            }
            for(int i=0;i<(low?2:7);i++)
            {
                float k=(t*.03f+Chance(i,3))%1;var w=p+Around(i*2.4f+s,voice.Radius*.6f)+Vector3.Up*(2.2f*k);
                switch(voice.Kind)
                {
                    case Element.Fire:el.Mote(Puff.Flame,w,.7f,1.1f,tone,Sin(PI*k)*q,s,k,.5f);break;
                    case Element.Water:el.Mote(Puff.Drop,w,.2f,.26f,tone.Lightened(.2f),Sin(PI*k));break;
                    case Element.Earth:el.Rock(Rubble.Boulder,w,Vector3.One*(.1f+.1f*Chance(i,7)),new(t*.1f,i,0),stoneDye,.4f*q,0,Chance(i));break;
                    default:el.Beam(Puff.Spark,w,w+Around(i*2.4f+1.4f,.7f),.08f,tone,Sin(PI*k));break;
                }
            }
        }
        if(n>=7 && t>=Battle.ConcordTime/2)
        {
            float wind=Soft(0,14,t-Battle.ConcordTime/2);
            el.Body(Mass.Whirl,at,new(R*(1.1f-.3f*q),2.2f*wind,R*(1.1f-.3f*q)),new(windDye,.35f*wind),1,seed,.12f,.9f);
        }
        if(kinds<Battle.CometKinds)return;
        // The comet is on its way as long as three kinds are there.
        float c=(t-26)/(Battle.ConcordTime-26f);
        if(c<0)return;
        float size=.95f+.075f*n;
        Vector3 Path(float k)=>at+new Vector3(-7.5f*(1-k),1+17*(1-k*k*.55f-k*.45f),-7*(1-k));
        el.Lamp(Path(c),fireDye,9+5*c,3+4*c);el.Lamp(at+Vector3.Up*1.5f,goldDye,R*2,1.6f+1.2f*c);
        var head=Path(c);var way=(Path(c+.02f)-head).Normalized();
        el.Flat(Puff.Glow,at+Vector3.Up*.08f,1.2f+2.9f*c,fireDye,.5f+.5f*c);
        el.Flat(Puff.Ring,at+Vector3.Up*.09f,Battle.ConcordCore*(2.3f-1.3f*c),goldDye,1,seed,.15f);
        el.Rock(Rubble.Boulder,head,Vector3.One*size*.88f,new(t*.09f,1,t*.06f),new Color("5a4448"),1,0,seed);
        el.Body(Mass.Ember,head,Vector3.One*size*1.12f,fireDye,1,seed,.47f,.5f);
        el.Mote(Puff.Glow,head,size*7,size*7,fireDye,.8f);
        int trail=low?9:30;
        for(int i=0;i<trail;i++)
        {
            float k=i/(float)trail;
            var p=head-way*(k*7.5f+.1f)+(glassRight*(Chance(i,t/2)-.5f)+glassUp*(Chance(i+5,t/2)-.5f))*(.5f+1.1f*k);
            if(i%3==2)el.Mote(Puff.Smoke,p,size*(1.9f+2*k),size*(1.9f+2*k),smokeDye,.5f*(1-k),Chance(i),k*.8f,0,i,true);
            else el.Mote(Puff.Flame,p,size*(2.5f-1.1f*k),size*(2.6f-1.1f*k),k<.3f?goldDye:fireDye,1,Chance(i,seed),k*.85f,.8f-.5f*k,2.35f,k>.4f);
        }
    }

    // ------------------------------------------------------------ the five orbs
    // Four materials, one size: ember, water, whirl and stone.
    void Sphere(Vector3 p,Element e,float size,int id,int now,bool low)
    {
        var c=Dye(e);
        el.Mote(Puff.Glow,p,.95f*size,.95f*size,c,.7f);
        switch(e)
        {
            case Element.Fire:
                el.Body(Mass.Ember,p,Vector3.One*.15f*size,fireDye,1,Chance(id),0,.4f);
                if(!low)el.Mote(Puff.Flame,p+Vector3.Up*.12f*size,.36f*size,.52f*size,goldDye,.9f,Chance(id,now/5),.15f,.6f);
                break;
            case Element.Water:
                el.Mote(Puff.Drop,p,.36f*size,.36f*size,waterDye);
                el.Mote(Puff.Drop,p+(glassUp-glassRight)*.055f*size,.13f*size,.13f*size,Colors.White,.9f);
                for(int i=0;i<(low?0:3);i++)
                    el.Mote(Puff.Drop,p+Around(now*.13f+i*2.1f,.21f*size)+Vector3.Up*Sin(now*.1f+i*2)*.08f*size,.09f*size,.09f*size,waterDye.Lightened(.35f));
                break;
            case Element.Air:
                el.Body(Mass.Whirl,p-Vector3.Up*.22f*size,new(.2f*size,.46f*size,.2f*size),new(windDye,1),1,.6f,0,1.8f);
                el.Mote(Puff.Star,p,.4f*size,.4f*size,new("eafff6"),.8f,0,0,0,now*.16f);
                break;
            default:
                el.Rock(Rubble.Boulder,p,Vector3.One*.15f*size,new(now*.04f,now*.055f+id,.2f),stoneDye,0,1,.4f);
                el.Mote(Puff.Star,p,.42f*size,.42f*size,amberDye,.75f,0,0,0,now*.03f);
                break;
        }
    }
    // Every orb keeps its place on the ring until it is sent.
    void Orbit(Unit u,int now,bool low)
    {
        if(u.OrbCount==0)return;
        bool ready=u.OrbCount==Battle.OrbLimit,held=u.Holding!=Slot.None && Battle.Skilled(u,u.Holding)==Art.Orbs;
        var foot=Clearing.Ground(u.At,.1f);
        float r=held?1.65f:1.4f;
        for(int i=0;i<u.OrbCount;i++)
        {
            float a=now*.042f+(u.OrbFirst+i)%Battle.OrbLimit*Tau/Battle.OrbLimit;
            float lift=1.15f+.14f*Sin(now*.05f+i*1.3f)+(held?.35f:0);
            var e=Battle.OrbAt(u,i);
            Sphere(foot+Around(a,r)+Vector3.Up*lift,e,i==0?1.95f:1.65f,u.OrbFirst+i,now,low);
            if(low || !ready && !held)continue;
            for(int k=1;k<8;k++)
                el.Mote(Puff.Star,foot+Around(a-k*.12f,r)+Vector3.Up*lift,.6f-.065f*k,.6f-.065f*k,Dye(e),1-k/8f);
        }
        if(ready)el.Flat(Puff.Ring,foot,1.5f,Dye(Battle.OrbAt(u,0)),.5f,.2f,.35f);
    }
    void Impact(Vector3 p,Element e,V dir,int seed,int age,bool low)
    {
        const int life=26;
        if(age>life)return;
        var c=Dye(e);var ground=p-Vector3.Up*1.0f;float q=age/(float)life,fade=1-q;
        if(age<7)el.Mote(Puff.Star,p,1.7f*(1-age/7f),1.7f*(1-age/7f),Colors.White.Lerp(c,.45f),1-age/7f,0,0,0,seed);
        el.Mote(Puff.Ring,p,.5f+1.3f*Sqrt(q),.5f+1.3f*Sqrt(q),c,.8f,Chance(seed),.45f+.55f*q);
        switch(e)
        {
            case Element.Fire:
                Shower(Puff.Flame,p,low?4:11,seed,age,life,3.2f,2.6f,.85f,fireDye,3,1,.6f);
                Shower(Puff.Spark,p,low?4:12,seed+3,age,life,6,5,.1f,goldDye,13,2);
                el.Flat(Puff.Crack,ground,1.1f,fireDye,1,Chance(seed),q,.9f);break;
            case Element.Water:
                Shower(Puff.Drop,p,low?5:15,seed,age,life,4,4.5f,.17f,waterDye.Lightened(.2f),13,1.6f);
                Shower(Puff.Splash,p,low?2:6,seed+5,age,life,2.2f,1.6f,.8f,waterDye,5);break;
            case Element.Air:
                el.Body(Mass.Surge,ground,new(.4f+1.2f*Sqrt(q),1.3f,.4f+1.2f*Sqrt(q)),windDye,q,Chance(seed),3);
                for(int i=0;i<(low?3:9);i++)
                {
                    var way=Axis(dir);var side=Axis(Battle.Side(dir));
                    var at=p+way*(3.4f*q+.5f*Chance(i,seed))+side*(Chance(i+3,seed)-.5f)*1.3f+Vector3.Up*(Chance(i+6,seed)-.5f);
                    el.Beam(Puff.Spark,at-way*.8f,at+way*.5f,.1f,i%3==0?new("eafff6"):windDye,fade);
                }
                break;
            default:
                for(int i=0;i<(low?4:9);i++)
                {
                    float t=age/60f,x=Chance(i,seed);
                    var at=p+Around(i*2.4f,(2+3*x)*t+.2f)+Vector3.Up*((2.5f+2*x)*t-11*t*t);
                    if(at.Y>ground.Y)el.Rock(Rubble.Boulder,at,Vector3.One*(.07f+.07f*x),new(age*.2f+i,i,age*.15f),stoneDye,0,1,x);
                }
                Shower(Puff.Smoke,p,low?2:6,seed,age,life,2,1.2f,.8f,stoneDye,2,1,0,true);
                el.Flat(Puff.Crack,ground,1.3f,amberDye,1,Chance(seed),q,.95f);break;
        }
    }

    // ------------------------------------------------------------ on her body
    void Aura(Unit u,Body body,int now,bool low)
    {
        var a=u.Action;
        var art=Battle.Casting(u);
        bool great=art==Art.Concord && !a.Landed && !a.Ready;
        var foot=Clearing.Ground(u.At,.1f);
        if(great)
            for(int i=0;i<4;i++)
            {
                var p=foot+Around(now*.085f+i*PI*.5f,1.45f)+Vector3.Up*1.72f;
                el.Mote(Puff.Glow,p,.85f,.85f,elementDye[i],.75f);el.Mote(Puff.Star,p,.6f,.6f,elementDye[i]);
            }
        Girdle(u,now,low);
        Orbit(u,now,low);
        if(u.Holding!=Slot.None && u.DrawFrom>0 && Battle.Skilled(u,u.Holding)!=Art.Orbs)Gathering(u,body,now,low);
        if(a.Ready || a.Landed || a.Slot is Slot.Dodge or Slot.None)
        {
            if(!a.Ready && a.Slot!=Slot.Dodge && art==Art.Gale)Gusting(u,a,now,low);
            if(!a.Ready && a.Landed && art==Art.Ember && (a.Charge&127)>0)Muzzle(body,a,now-a.Impact,low);
            return;
        }
        // The spell gathers at the ring of her staff.
        float q=Math.Clamp((now-a.Start)/(float)Math.Max(1,a.Impact-a.Start),0,1);
        var tip=body.Tip;var hue=Hold(u,a);
        el.Mote(Puff.Glow,tip,.7f+1.5f*q,.7f+1.5f*q,hue,.35f+.65f*q);
        el.Mote(Puff.Star,tip,.5f+1.1f*q,.5f+1.1f*q,hue,q,0,0,0,now*.1f);
        for(int i=0;i<(low?3:9);i++)
        {
            float k=(q+Chance(i,a.Start))%1,b=i*2.4f+k*2;
            var p=tip+(glassRight*Cos(b)+glassUp*Sin(b))*(1.15f*(1-k));
            el.Mote(art is Art.Ember or Art.Blaze?Puff.Flame:Puff.Star,p,.3f,.34f,hue,Sin(PI*k),Chance(i),.2f,.5f);
        }
        if(great)
        {
            for(int i=0;i<4;i++)
                el.Beam(Puff.Glow,foot+Around(now*.085f+i*PI*.5f,1.45f)+Vector3.Up*1.7f,tip,.34f,elementDye[i],.8f*q);
            el.Flat(Puff.Rune,foot,1.7f,new("ffd98a"),q,.1f,Min(.99f,q+.2f),4);
        }
    }
    // What she gathers grows at the staff. The perfect moment is a white star.
    void Gathering(Unit u,Body body,int now,bool low)
    {
        int held=now-u.DrawFrom;float q=Battle.Charged(u,held);
        if(q<=0)return;
        var art=Battle.Skilled(u,u.Holding);
        var c=art switch {Art.Ember or Art.Blaze=>fireDye,Art.Flood=>waterDye,_=>amberDye};
        var tip=body.Tip;var foot=Clearing.Ground(u.At,.1f);
        el.Lamp(tip,c,2.6f+2*q,1.7f*q*(.88f+.12f*Sin(now*.7f)));
        el.Mote(Puff.Glow,tip,.9f+1.6f*q,.9f+1.6f*q,c,.35f+.45f*q);
        if(art is Art.Ember or Art.Blaze or Art.Flood)
            // The ground answers: dust and drops are drawn towards her.
            for(int i=0;i<(low?0:8);i++)
            {
                float t=(now*.026f+Chance(i,u.Id+4))%1,b=i*2.4f+t*1.6f,w=.35f+1.5f*(1-t);
                var p=foot+Around(b,w)+Vector3.Up*(.08f+.7f*t*t);
                el.Beam(Puff.Spark,p,foot+Around(b+.16f,w-.22f)+Vector3.Up*(.12f+.8f*t*t),.05f+.03f*q,c,Sin(PI*t)*q);
            }
        else if(art==Art.Rock || art==Art.Bulwark)
            // Splinters come loose and hang in the air, higher with every moment.
            for(int i=0;i<(low?3:9);i++)
            {
                float x=Chance(i,u.DrawFrom),b=i*2.4f+now*.015f;
                el.Rock(Rubble.Boulder,foot+Around(b,.8f+.55f*x)+Vector3.Up*(q*(.25f+.8f*x)+.06f*Sin(now*.2f+i)),Vector3.One*(.06f+.1f*Chance(i+5,u.DrawFrom))*Min(1,q*2),new(now*.05f+i,i,now*.03f),rockDye,0,.6f*q,x);
            }
        el.Flat(Puff.Rune,foot,.9f+.35f*q,c,.35f+.55f*q,.2f,Min(.99f,q),1);
        for(int i=0;i<(low?4:12);i++)
        {
            float t=(now*.035f+Chance(i,u.Id))%1,b=i*2.4f+t*3;
            var p=tip+(glassRight*Cos(b)+glassUp*Sin(b))*((.6f+.9f*q)*(1-t));
            el.Mote(art is Art.Ember or Art.Blaze?Puff.Flame:Puff.Star,p,.22f+.2f*q,.26f+.24f*q,c,Sin(PI*t),Chance(i),.2f,.5f);
        }
        switch(art)
        {
            case Art.Ember or Art.Blaze:el.Body(Mass.Ember,tip,Vector3.One*(.1f+.26f*q),q>=1?goldDye:fireDye,1,.2f,0,.5f,now*.1f);break;
            case Art.Flood:el.Mote(Puff.Drop,tip,.3f+.5f*q,.3f+.5f*q,waterDye);el.Mote(Puff.Drop,tip+(glassUp-glassRight)*.08f*q,.12f+.16f*q,.12f+.16f*q,Colors.White,.9f);break;
            default:el.Rock(Rubble.Boulder,tip,Vector3.One*(.1f+.2f*q),new(now*.05f,now*.07f,0),stoneDye,0,.5f,.3f);break;
        }
        if(!Battle.Timely(u,held))return;
        float beat=(held-Battle.FullAt(u))/(float)Battle.PerfectTime;
        el.Mote(Puff.Star,tip,2.1f-.7f*beat,2.1f-.7f*beat,Colors.White,1,0,0,0,now*.05f);
        el.Flat(Puff.Ring,foot,1.75f-.5f*beat,Colors.White.Lerp(c,.25f),.9f,.3f,.68f);
    }
    // A full lance kicks: a cone of fire and a ring that stays behind it.
    void Muzzle(Body body,ActionState a,int age,bool low)
    {
        if(age is <0 or >12)return;
        float q=age/13f,force=(a.Charge&127)/100f;var d=Axis(a.Direction);var side=Axis(Battle.Side(a.Direction));var tip=body.Tip;
        el.Lamp(tip+d,flashDye,5,4*force*(1-q));
        for(int i=0;i<(low?4:11);i++)
        {
            float x=Chance(i,a.Start)-.5f,y=Chance(i+7,a.Start);
            var way=(d+side*x*1.1f+Vector3.Up*(y-.4f)*.5f).Normalized();
            el.Beam(Puff.Spark,tip+way*(.3f+1.1f*q),tip+way*(.9f+1.3f*q*(.5f+y))*(.6f+.6f*force),.15f*(1-q),i%2==0?goldDye:fireDye,1-q);
        }
        el.Mote(Puff.Ring,tip+d*.4f,(.7f+1.7f*q)*force,(.7f+1.7f*q)*force,goldDye,1-q,.3f,.5f+.45f*q,.8f);
        Shower(Puff.Smoke,tip,low?2:5,a.Start,age,13,1.6f,1,.6f,smokeDye,0,1,0,true,-a.Direction*1.5f);
    }
    void Gusting(Unit u,ActionState a,int now,bool low)
    {
        var d=Axis(a.Direction);var side=Axis(Battle.Side(a.Direction));
        var p=Clearing.Ground(u.At,.2f);var from=Clearing.Ground(a.Origin,.2f);
        float length=(p-from).Length();
        el.Body(Mass.Whirl,p,new(.8f,2.1f,.8f),new(windDye,.85f),1,.3f,0,2.2f);
        for(int i=0;i<(low?4:12);i++)
        {
            float r=Chance(i,a.Start),h=.2f+1.6f*Chance(i+5,a.Start);
            var q=from+d*length*r+side*(Chance(i+9,a.Start)-.5f)*1.3f+Vector3.Up*h;
            el.Beam(Puff.Spark,q-d*.7f,q+d*.8f,.1f,i%3==0?new("eafff6"):windDye,.9f);
        }
    }

    // ------------------------------------------------------------ moments
    void Struck(Playfield game,Flash e,Unit u,int age,bool low)
    {
        V dir=Battle.Normal(e.Direction,u.Face);
        var at=Clearing.Ground(e.At,.12f);
        int n=e.Amount,seed=e.Tick+e.Actor*7;
        switch(e.Spark)
        {
            case Spark.Explode:Fireburst(at,Battle.BlastRadius(n)*(1+.35f*e.Step/100f),e.Step>50?n:2,seed,age,low);break;
            case Spark.Erupt when Battle.Skilled(u,e.Slot)!=Art.Concord:
                switch((Element)e.Step)
                {
                    case Element.Water when e.Target>=0:Shatter(at,1.9f,seed,age,low);break;
                    case Element.Water:Geyser(at,Battle.JetRadius+.03f*n+(n>=4?.25f:0),seed,age,low);break;
                    default:Quake(at,dir,Battle.StoneHit,n,seed,age,low);break;
                }
                break;
            case Spark.Raise:
                if(age<30)
                {
                    float half=n*.005f;
                    for(int i=-2;i<=2;i++)
                        Shower(Puff.Smoke,at+Axis(Battle.Side(dir))*(i*half*.45f),low?2:5,seed+i,age,30,2.6f,2.2f,1,stoneDye.Lightened(.1f),4,1,0,true,dir*1.2f);
                    Shower(Puff.Spark,at,low?4:14,seed,age,26,4.5f,6,.1f,amberDye,14,1.6f);
                    for(int i=0;i<(low?4:12);i++)
                    {
                        float t=age/60f;var fly=Around(i*2.4f,2.6f*Chance(i,seed))+Axis(dir)*1.5f;
                        var p=at+Axis(Battle.Side(dir))*((Chance(i+3,seed)-.5f)*2*half)+fly*t+Vector3.Up*(6*Chance(i+7,seed)*t-9*t*t+.2f);
                        if(p.Y>at.Y)el.Rock(Rubble.Boulder,p,Vector3.One*(.08f+.1f*Chance(i,seed)),new(age*.3f,i,age*.2f),stoneDye);
                    }
                }
                break;
            case Spark.Crumble when age<34:
                for(int i=0;i<(low?5:16);i++)
                {
                    float t=age/60f,r=Chance(i,seed);
                    var p=at+Axis(Battle.Side(dir))*((r-.5f)*3.2f)+Axis(dir)*((n>=10?4.2f:1.2f)*t*(.4f+Chance(i+5,seed)))+Vector3.Up*(1.2f*Chance(i+2,seed)+2*t-8*t*t);
                    if(p.Y>at.Y-.1f)el.Rock(Rubble.Boulder,p,Vector3.One*(.14f+.18f*r)*(1-age/40f),new(age*.2f,i,age*.15f),stoneDye);
                }
                Shower(Puff.Smoke,at,low?4:12,seed,age,34,2.6f,1.5f,1.3f,stoneDye.Lightened(.1f),2,1,0,true);
                break;
            case Spark.Strike when e.Step==9:
                if(age<20)
                {
                    el.Body(Mass.Surge,at,new(.4f+1.6f*Soft(0,14,age),1.1f,.4f+1.6f*Soft(0,14,age)),windDye,age/20f,Chance(seed),3);
                    el.Flat(Puff.Ring,at+Vector3.Up*.05f,.5f+1.6f*Soft(0,14,age),windDye,1,Chance(seed),age/20f);
                    Shower(Puff.Smoke,at,low?3:8,seed,age,20,4,1,.9f,new("e6fff4"),2,1,0,true);
                }
                break;
            case Spark.Orbhit:Impact(at+Vector3.Up*1.05f,(Element)e.Step,dir,seed,age,low);break;
            case Spark.Whirl:
                if(age<22)
                {
                    el.Body(Mass.Surge,at,new(.4f+1.1f*Soft(0,16,age),.8f,.4f+1.1f*Soft(0,16,age)),new(windDye,.6f),.2f+.8f*age/22f,Chance(seed),3);
                    el.Flat(Puff.Rune,at,1.15f,windDye,1-age/22f,.3f,.99f,2);
                }
                break;
            case Spark.Kindle when age<32:
                if(e.Target>=0 || n==0)
                {
                    Shower(Puff.Flame,at+Vector3.Up*.5f,low?3:8,seed,age,20,2.4f,2.2f,.6f,fireDye,3,1,.6f,false,dir*1.5f);
                    Shower(Puff.Spark,at+Vector3.Up*.6f,low?3:8,seed+3,age,20,4,4,.08f,goldDye,12,2);
                    break;
                }
                // The line catches from the middle outwards.
                for(int i=0;i<(low?5:13);i++)
                {
                    float k=(i/(low?4f:12f)-.5f)*2,born=Abs(k)*7;
                    var p=at+Axis(e.Direction)*(k*.5f);
                    if(age>=born)Shower(Puff.Spark,p,low?1:4,seed+i,age-born,22,1.8f,6,.1f,goldDye,11,2);
                    if(age>=born && age<born+7)el.Mote(Puff.Glow,p+Vector3.Up*.5f,2.6f,2.6f,flashDye,1-(age-born)/7f);
                }
                break;
            case Spark.Zap:Thunder(at,dir*e.Direction.Length(),e.Step,n,seed,age,low);break;
            case Spark.Discharge:Blast(at,n*.01f,seed,age,low);break;
            case Spark.Gird:
                Shower(Puff.Smoke,at,low?4:12,seed,age,28,3.4f,1.6f,1.1f,stoneDye.Lightened(.1f),3,1,0,true);
                if(age<26)el.Flat(Puff.Crack,at,Battle.GirdReach*1.5f,amberDye,1-age/26f,Chance(seed),age/26f,.9f);
                break;
            case Spark.Sunder:
            {
                var dye=e.Step==1?mudDye:rockDye;
                if(age<30)
                {
                    float q=age/30f,far=Battle.SunderReach*Soft(-1,11,age);
                    el.Flat(Puff.Crack,at,Battle.SunderReach*1.15f,e.Step==1?mudDye:amberDye,1-q,Chance(seed),q,1);
                    el.Flat(Puff.Ring,at+Vector3.Up*.04f,far,dye.Lightened(.35f),.9f*(1-q),Chance(seed),.35f+.6f*q);
                    // Dust runs ahead of the blocks along the ground.
                    int puffs=low?8:20;
                    for(int i=0;i<puffs;i++)
                    {
                        float a=Tau*i/puffs+seed,x=Chance(i,seed);
                        el.Mote(Puff.Smoke,at+Around(a,far*(.7f+.3f*x))+Vector3.Up*(.25f+.7f*q*x),.9f+.7f*q,.75f+.6f*q,dye.Lightened(.2f),.75f*(1-q),x,.1f+.7f*q,0,i,true);
                    }
                    for(int i=0;i<(low?6:15);i++)
                    {
                        float x=Chance(i+3,seed),s=age/60f,a=i*2.4f+seed;
                        var p=at+Around(a,Battle.GirdReach*.7f+(7+3*x)*s)+Vector3.Up*(.7f+(2+2.5f*x)*s-15*s*s);
                        if(p.Y<at.Y+.05f)p.Y=at.Y+.05f;
                        float size=(i%3==0?.34f:.14f)*(1-Soft(16,30,age));
                        el.Rock(Rubble.Boulder,p,Vector3.One*size,new(age*.31f+i,a,age*.22f),dye,0,1-q,x);
                    }
                }
                Shower(Puff.Spark,at+Vector3.Up*.5f,low?5:14,seed+3,age,22,7,4,.08f,amberDye,14,2);
                break;
            }
            case Spark.Sip when age<30:
            {
                // It sinks into her and rises as light.
                float q=age/30f;var c=Dye((Element)e.Step);var body=Clearing.Ground(u.At,1.1f);
                el.Mote(Puff.Glow,body,2.4f*(1-q),2.8f*(1-q),c,1-q);
                el.Mote(Puff.Ring,body,1.8f*(1-q)+.2f,1.8f*(1-q)+.2f,c,1-q,Chance(seed),.2f);
                for(int i=0;i<(low?4:12);i++)
                    el.Mote(Puff.Star,body+Around(i*2.4f+age*.14f,.75f*(1-q))+Vector3.Up*(1.7f*q-.6f+.5f*Chance(i,seed)),.4f*(1-q),.4f*(1-q),c,1-q);
                break;
            }
            case Spark.Suck when age<24:
                el.Flat(Puff.Rune,at,Battle.VortexRadius(n)*(1.1f-.25f*age/24f),windDye,1-age/24f,.3f,.99f,2);
                break;
            case Spark.Encase:Freezing(at,1.5f,seed,age,low);break;
            case Spark.Release when e.Step==0 && age<26:
                el.Body(Mass.Surge,at,new(.5f+2.2f*Soft(0,18,age),1.6f,.5f+2.2f*Soft(0,18,age)),windDye,age/26f,Chance(seed),3);
                Shower(Puff.Smoke,at+Vector3.Up*.3f,low?4:12,seed,age,26,5,2.5f,1,new("e6fff4"),4,1,0,true);
                break;
            case Spark.Release when e.Step==1:Shatter(at,2.9f,seed,age,low);break;
            case Spark.Spring:Bubble(game.Sim.At(e.Target)?.At??e.At,n,seed,age,low);break;
            case Spark.Gust:Blow(at,dir,n*.01f,seed,age,low);break;
            case Spark.Freeze:Freezing(at,n*.01f,seed,age,low);break;
            case Spark.Thaw:Shatter(at,1.2f,seed,age,low);break;
            case Spark.Shiver:Fireburst(at,1.25f,5,seed,age,low);break;
            case Spark.Splash when age<36:
                el.Flat(Puff.Ring,at,.5f+1.6f*Soft(0,24,age),iceDye,1,Chance(seed),age/36f);
                Shower(Puff.Drop,at+Vector3.Up*.2f,low?5:18,seed,age,34,3.2f,5,.15f,waterDye.Lightened(.2f),14,1.4f);
                break;
            case Spark.Steam when age<30:
                Shower(Puff.Smoke,at+Vector3.Up*.4f,low?5:16,seed,age,30,3.4f,3,1.7f,steamDye,0,1,Max(0,.6f-age/20f),true);
                break;
            case Spark.Pinned when age<24:
                el.Mote(Puff.Star,at+Vector3.Up*1.1f,4*(1-age/24f),4*(1-age/24f),goldDye,1-age/24f);
                el.Flat(Puff.Crack,at,1.5f,amberDye,1,Chance(seed),age/25f,.9f);
                Shower(Puff.Smoke,at,low?4:11,seed,age,24,3.4f,2,1.2f,stoneDye.Lightened(.1f),3,1,0,true);
                break;
            case Spark.Burst:
            {
                float R=MageTable.Row(Art.Concord).Width.At(n);
                if(!game.Config.Reduced && V.Distance(e.At,game.Hero.At)<17)el.Dusk(ChordDusk(e.Step)*(1-Soft(3,34,age)));
                if(e.Step>=Battle.CometKinds){Cometfall(at,R,n,seed,age,low);break;}
                // Without the comet only the wind runs out, stronger with every element.
                if(age>30)break;
                float k=age/30f,w=R*(.2f+.9f*Soft(-2,20,age));
                el.Body(Mass.Surge,at,new(w,.7f+.5f*e.Step,w),new(windDye,.6f+.2f*e.Step),k,Chance(seed),3);
                el.Flat(Puff.Ring,at+Vector3.Up*.05f,w*1.05f,goldDye,.5f+.25f*e.Step,Chance(seed),k);
                Shower(Puff.Smoke,at,low?3:9,seed,age,28,R*1.8f,1,1,new("e6fff4"),2,1,0,true);
                break;
            }
            case Spark.Answer:
            {
                float r=n*.01f;
                switch((Element)e.Step)
                {
                    case Element.Water:Geyser(at,r*.8f,seed,age,low);break;
                    case Element.Earth:Quake(at,dir,r,10,seed,age,low);break;
                    case Element.Fire:
                        // The whole wall flares up, not only its middle.
                        for(int i=-1;i<=1;i++)Fireburst(Clearing.Ground(e.At+e.Direction*(i*.36f),.12f),r*.8f,4,seed+i,age-Math.Abs(i)*3,low || i!=0);
                        break;
                    default:
                        if(age<26)
                        {
                            el.Body(Mass.Whirl,at,new(r*(1-age/40f),4*Soft(-2,10,age),r*(1-age/40f)),new(windDye,1-age/26f),1,Chance(seed),.12f,1.4f);
                            el.Flat(Puff.Ring,at+Vector3.Up*.05f,r*Soft(-2,14,age),windDye,1,Chance(seed),age/26f);
                        }
                        break;
                }
                break;
            }
            case Spark.Critical when age<20:
            {
                float q=age/20f;var p=at+Vector3.Up*1.2f;
                el.Mote(Puff.Star,p,4.6f*(1-q),4.6f*(1-q),goldDye,1-q,0,0,0,.4f);
                el.Mote(Puff.Ring,p,1.2f+3*q,1.2f+3*q,goldDye,1,Chance(seed),q);
                break;
            }
        }
    }
    // A wall of fire: a glowing crack, tongues in three depths, heat above.
    void Firewall(Field f,Unit u,int now,bool low)
    {
        int n=u.Build.Rank(Art.Blaze),tier=Tier(n),age=now-f.Born;
        float length=V.Distance(f.A,f.B),left=Soft(0,34,f.End-now),seed=Chance(f.Id);
        V d=Battle.Normal(f.B-f.A,V.UnitX);var way=Axis(d);var out1=Axis(f.Move);
        int count=(int)(length/(low?.5f:.27f))+1;
        for(int row=low?0:-1;row<=(low?0:1);row++)
            for(int i=0;i<count;i++)
            {
                float k=(i+.5f+.3f*row)/count,r=Chance(i,f.Id+row*17),far=Abs(k-.5f)*2;
                float lit=Soft(-1,6,age-far*7)*left*(1-.35f*Pow(far,5));
                if(lit<.03f)continue;
                float t=(now*(.028f+.012f*r)+r*7)%1,sway=.13f*Sin(now*.11f+i*1.3f);
                float h=(1.55f+.055f*n+.7f*r)*lit*(row==0?1:.62f);
                var foot=Clearing.Ground(V.Lerp(f.A,f.B,k),.04f)+out1*(row*.26f);
                // Each tongue lives, thins out and is born again below.
                el.Mote(Puff.Flame,foot+Vector3.Up*(h*(.42f+.25f*t))+way*sway,(1.05f-.35f*t)*(.8f+.4f*r),h*(1.25f-.2f*t),row==0?fireDye:fireDye.Darkened(.12f),1-.55f*t*t,r,.08f+.5f*t,.55f,sway*.6f,row<0);
                if(row==0)el.Mote(Puff.Flame,foot+Vector3.Up*h*.28f,.62f,h*.72f,goldDye,.95f*lit,Chance(i+7,now/6),.1f,.9f);
                if(row==0 && !low && i%2==0)
                {
                    float q=(now*.017f+r)%1;
                    el.Mote(Puff.Spark,foot+Vector3.Up*(.4f+(2.6f+r)*q)+way*(.35f*Sin(q*7+i))+out1*(.3f*(r-.5f)),.1f*(1-q),.13f*(1-q),goldDye,lit*(1-q));
                    if(i%6==0)el.Mote(Puff.Smoke,foot+Vector3.Up*(1.7f+1.8f*q),1.3f+q,1.3f+q,smokeDye,.32f*Sin(PI*q)*lit,r,q,0,i,true);
                }
            }
        int lumps=Math.Max(2,(int)(length/.8f));
        for(int i=0;i<=lumps;i++)
        {
            var p=Clearing.Ground(V.Lerp(f.A,f.B,i/(float)lumps),.06f);
            el.Flat(Puff.Glow,p,1.35f,fireDye,.5f*left);
            el.Flat(Puff.Crack,p,.95f,fireDye,.95f*left,Chance(i,f.Id),.2f,.95f);
            if(tier>=2 && !low)el.Rock(Rubble.Boulder,p+out1*((Chance(i+3,f.Id)-.5f)*.9f),Vector3.One*(.1f+.08f*Chance(i,3)),new(i,i*2,0),new Color("5a4448"),1,0,Chance(i));
        }
        float flicker=left*Soft(-1,12,age)*(.85f+.15f*Sin(now*.37f)*Sin(now*.23f));
        el.Lamp(Clearing.Ground(V.Lerp(f.A,f.B,.25f),1),fireDye,3.2f+.4f*length,2.2f*flicker);
        el.Lamp(Clearing.Ground(V.Lerp(f.A,f.B,.75f),1),fireDye,3.2f+.4f*length,2.2f*flicker);
        if(tier==3)el.Beam(Puff.Glow,Clearing.Ground(f.A,.8f),Clearing.Ground(f.B,.8f),2.6f,goldDye,.3f*left);
    }
    void Smoulder(Field f,int now,bool low)
    {
        float left=Soft(0,20,f.End-now);var foot=Clearing.Ground(f.A,.1f);
        for(int i=0;i<(low?2:5);i++)
        {
            float t=(now*.03f+Chance(i,f.Id))%1;
            el.Mote(Puff.Flame,foot+Around(i*2.4f+f.Id,.36f)+Vector3.Up*(.35f+1.1f*t),.42f*(1-.4f*t),.6f*(1-.3f*t),fireDye,(1-t)*left,Chance(i),t*.7f,.6f);
        }
        if(!low)el.Mote(Puff.Spark,foot+Around(now*.1f,.3f)+Vector3.Up*(1.2f+(now*.02f+f.Id)%1),.08f,.1f,goldDye,.9f*left);
    }
    // Everything turns towards one point: wind, leaves, dust and light.
    void Maelstrom(Field f,Unit u,int now,bool low)
    {
        int n=u.Build.Rank(Art.Vortex),age=now-f.Born;
        float grow=Soft(-2,16,age),left=Soft(0,10,f.End-now),R=f.Radius,a=grow*left,seed=Chance(f.Id);
        var at=Clearing.Ground(f.A,.08f);
        el.Flat(Puff.Glow,at,R*.75f,new("12302c"),.75f*a,seed);
        el.Flat(Puff.Smoke,at,R*.62f,new("1d3d3a"),.8f*a,seed,.3f);
        el.Body(Mass.Whirl,at,new(R*.34f*grow,2.6f+.1f*n,R*.34f*grow),new(windDye,.75f*a),1,seed,0,2.4f);
        el.Body(Mass.Whirl,at,new(R*.16f*grow,2.1f+.08f*n,R*.16f*grow),new(new Color("e9fff8"),a),1,seed+.5f,0,3.4f);
        for(int i=0;i<3;i++)
        {
            float k=(now*.022f+i/3f)%1;
            el.Flat(Puff.Ring,at+Vector3.Up*.03f,R*(1.05f-.9f*k),windDye,.7f*Sin(PI*k)*a,seed+i*.3f,.62f);
        }
        int arms=low?3:6,links=low?5:11;
        for(int arm=0;arm<arms;arm++)
            for(int i=0;i<links;i++)
            {
                // Logarithmic arms on the ground, they wind inwards.
                float k=i/(float)links,b=arm*Tau/arms+now*.075f+k*2.9f,w=R*(1-k)*.98f+.15f,b2=b+.27f,w2=R*(1-k-1f/links)*.98f+.15f;
                el.Beam(Puff.Spark,at+Around(b,w)+Vector3.Up*(.12f+.5f*k*k),at+Around(b2,w2)+Vector3.Up*(.12f+.5f*(k+.09f)*(k+.09f)),.16f*(1-.5f*k),i%3==0?new("f0fffa"):windDye,(.35f+.6f*k)*a);
            }
        for(int i=0;i<(low?5:16);i++)
        {
            float t=(now*.015f+Chance(i,f.Id))%1,b=i*2.4f+t*6,w=R*(1-t)*1.05f;
            var p=at+Around(b,w)+Vector3.Up*(.2f+1.5f*t*t+.3f*Chance(i));
            if(i%3==0)el.Rock(Rubble.Boulder,p,Vector3.One*(.05f+.06f*Chance(i,5)),new(now*.2f+i,i,now*.13f),stoneDye.Darkened(.2f),0,0,Chance(i));
            else el.Mote(Puff.Star,p,.24f,.24f,i%3==1?new Color("b9e27a"):new Color("eafff6"),Sin(PI*t)*a,0,0,0,now*.2f+i);
        }
    }
    // A body inside clear ice. Facets grow from the feet, a rune holds them.
    void Casket(Field f,int now,bool low)
    {
        float grow=Soft(-1,8,now-f.Born),left=f.End-now,pulse=left<16?.6f+.4f*Sin(left*1.4f):1;
        var foot=Clearing.Ground(f.A,.04f);
        for(int i=0;i<6;i++)
        {
            float a=Tau*i/6+.3f,q=Chance(i,f.Id);
            el.Rock(Rubble.Crystal,foot+Around(a,.62f),new(.33f+.05f*q,(1.75f+.65f*q)*grow,.3f),new(Sin(a)*.13f,a,-Cos(a)*.13f),frostDye,0,.7f,q,.9f);
        }
        for(int i=0;i<(low?4:9);i++)
        {
            float a=Tau*i/9,q=Chance(i+20,f.Id);
            el.Rock(Rubble.Crystal,foot+Around(a,1.02f),new(.12f,(.4f+.5f*q)*grow,.11f),new(Sin(a)*.55f,a,-Cos(a)*.55f),frostDye,0,.35f,q);
        }
        el.Body(Mass.Shell,foot+Vector3.Up*1.2f,new(1.05f*grow,1.5f*grow,1.05f*grow),iceDye,.38f*pulse,Chance(f.Id));
        el.Flat(Puff.Rune,foot+Vector3.Up*.05f,1.35f,iceDye,.9f*pulse,.2f,.99f,1);
        el.Mote(Puff.Glow,foot+Vector3.Up*1.2f,3.2f,3.6f,frostDye,.14f*pulse);
        if(f.Health<4 || low)return;
        for(int i=0;i<5;i++)
        {
            float t=(now*.014f+i*.2f)%1;
            el.Mote(Puff.Star,foot+Around(i*2.4f+t,.55f)+Vector3.Up*(.3f+2.1f*t),.42f,.42f,new("9dffcf"),Sin(PI*t));
        }
    }
    // A jagged way between two points, new every second tick.
    void Bolt(Vector3 a,Vector3 b,float width,Color c,float alpha,int seed,bool low)
    {
        int parts=Math.Clamp((int)((b-a).Length()/.6f),3,low?6:16);
        var last=a;var side=(b-a).Normalized().Cross(Vector3.Up);if(side.LengthSquared()<.1f)side=Vector3.Right;
        var lift=side.Normalized().Cross((b-a).Normalized());
        for(int i=1;i<=parts;i++)
        {
            float k=i/(float)parts,wild=i==parts?0:Min(.42f,(b-a).Length()*.09f);
            var p=a.Lerp(b,k)+side*((Chance(i,seed)-.5f)*2*wild)+lift*((Chance(i+40,seed)-.5f)*2*wild);
            // Each stretch reaches into the next, so the way has no gaps.
            var over=(p-last)*.42f;
            el.Beam(Puff.Glow,last-over,p+over,width*6,c,.5f*alpha);
            el.Beam(Puff.Spark,last-over,p+over,width*2,c,alpha);
            el.Beam(Puff.Spark,last-over,p+over,width*.9f,Colors.White,alpha);
            if(!low && Chance(i+80,seed)>.62f)
            {
                var tip=p+(side*(Chance(i+3,seed)-.5f)*2+lift*(Chance(i+6,seed)-.5f)*2+(b-a).Normalized()*.7f)*(.5f+.5f*Chance(i+9,seed));
                el.Beam(Puff.Spark,p,tip,width*.8f,c,.8f*alpha);
            }
            last=p;
        }
    }
    void Thunder(Vector3 at,V way,int step,int n,int seed,int age,bool low)
    {
        // Every station lights up. The blow itself is Blast.
        if(age>26)return;
        float fade=1-Soft(3,14,age),q=age/26f;var body=at+Vector3.Up*1.1f;
        if(age<14)
        {
            var from=body-Axis(way)+Vector3.Up*(step==0?.55f:0);
            Bolt(from,body,(step==0?.085f:.06f)+.004f*n,boltDye,fade,seed+age/2*31+step*7,low);
        }
        if(age<8)
        {
            el.Lamp(body,boltDye,5.5f,4*(1-age/8f));
            el.Mote(Puff.Glow,body,(step==0?3:2.2f)*(1-age/8f),(step==0?3:2.2f)*(1-age/8f),boltDye,1-age/8f);
            el.Mote(Puff.Star,body,2*(1-age/8f),2*(1-age/8f),Colors.White,1-age/8f,0,0,0,seed);
        }
        el.Flat(Puff.Crack,at,1.25f,boltDye,.9f*(1-q),Chance(seed),q,.5f);
        el.Flat(Puff.Ring,at+Vector3.Up*.03f,.4f+1.1f*Soft(0,16,age),boltDye,.8f*(1-q),Chance(seed),.5f+.5f*q);
        Shower(Puff.Spark,body,low?4:12,seed,age,24,5,5,.08f,new("d8f0ff"),13,2);
        for(int i=0;i<(low?1:4) && age<22;i++)
        {
            // It keeps crawling over the body.
            var a=at+Around(age/3*1.7f+i*1.6f,.5f)+Vector3.Up*(.3f+1.4f*Chance(i,age/3));
            Bolt(a,at+Around(age/3*1.7f+i*1.6f+1.3f,.5f)+Vector3.Up*(.3f+1.4f*Chance(i+5,age/3)),.03f,boltDye,.9f*(1-q),seed+i+age/3,true);
        }
    }
    // The discharge: the sky answers, and the ground lights up as far as it hits.
    void Blast(Vector3 at,float r,int seed,int age,bool low)
    {
        const int life=30;
        if(age>life)return;
        float q=age/(float)life,fade=1-Soft(4,16,age);var body=at+Vector3.Up*.9f;
        if(age<16)
        {
            for(int i=0;i<(low?1:3);i++)Bolt(at+Vector3.Up*9+Around(seed+i*2.1f,1.3f),at+Around(i*2.1f+seed,.25f*i),i==0?.17f:.07f,boltDye,fade,seed+age/2*17+i*5,low);
            for(int i=0;i<(low?3:9);i++)
            {
                float a=i*Tau/9+seed;
                Bolt(at+Vector3.Up*.2f,at+Around(a,r*(.8f+.25f*Chance(i,seed)))+Vector3.Up*.12f,.05f,boltDye,fade,seed+i*3+age/2*11,true);
            }
        }
        el.Lamp(at+Vector3.Up*1.3f,boltDye,4+2.6f*r,7*fade*(age<16?.55f+.6f*Chance(age/2,seed):.4f));
        if(age<7)
        {
            float k=1-age/7f;
            el.Mote(Puff.Glow,body,(1.8f+1.4f*r)*k,(1.8f+1.4f*r)*k,boltDye,k);el.Mote(Puff.Star,body,(1.4f+1*r)*k,(1.4f+1*r)*k,Colors.White,k,0,0,0,seed);
        }
        el.Flat(Puff.Glow,at,r*1.4f,boltDye,.6f*(1-q));
        el.Flat(Puff.Crack,at+Vector3.Up*.02f,r*1.15f,boltDye,1-q,Chance(seed),q,.9f);
        el.Flat(Puff.Ring,at+Vector3.Up*.03f,r*(.4f+.6f*Soft(0,9,age)),new("d8f0ff"),1-q,Chance(seed),.45f+.5f*q);
        Shower(Puff.Spark,body,low?8:28,seed,age,life,8,6,.1f,new("d8f0ff"),14,2.4f);
    }
    void Fireburst(Vector3 at,float r,int n,int seed,int age,bool low)
    {
        if(age>50)return;
        float g=Soft(-3,10,age),x=Chance(seed);
        el.Flat(Puff.Crack,at,r*1.45f,fireDye,1,x,age/51f,.95f);
        el.Lamp(at+Vector3.Up*1.1f,flashDye,3+2.4f*r,(3+.35f*n)*(1-Soft(3,30,age)));
        if(age<9)el.Mote(Puff.Glow,at+Vector3.Up*.6f,r*4.4f,r*4.4f,flashDye,1-age/9f);
        if(age<13)el.Mote(Puff.Star,at+Vector3.Up*.7f,r*2.2f*(1-age/13f)+.3f,r*2.2f*(1-age/13f)+.3f,goldDye,1-age/13f);
        if(age<20)
        {
            el.Body(Mass.Ember,at+Vector3.Up*.25f,new(r*.9f*g,r*.95f*g,r*.9f*g),fireDye,1,x,.2f+.62f*age/20f,.38f);
            el.Flat(Puff.Ring,at+Vector3.Up*.05f,r*(.35f+.8f*g),goldDye,1,x,age/20f,1);
        }
        if(age<22)el.Body(Mass.Surge,at,new(r*(.3f+.72f*g),.8f+.05f*n,r*(.3f+.72f*g)),fireDye,age/22f,x,0);
        Shower(Puff.Flame,at+Vector3.Up*.3f,low?7:14+2*n,seed,age,30,r*3.1f,4.6f,.85f+.03f*n,fireDye,7,1.25f,.8f);
        Shower(Puff.Smoke,at+Vector3.Up*.5f,low?3:11,seed+3,age-3,46,r*1.6f,3.1f,1.15f+.4f*r,smokeDye,-.5f,1,Max(0,.9f-age/22f),true);
        Shower(Puff.Spark,at+Vector3.Up*.3f,low?6:16+2*n,seed+5,age,34,r*4.4f,8,.1f,goldDye,15,2);
        if(n>=10 && !low)
            // Rank ten leaves the print of claws: four tongues in a cross.
            for(int i=0;i<4;i++)
            {
                float a=i*PI*.5f+.785f,k=Soft(0,12,age);
                el.Mote(Puff.Flame,at+Around(a,r*k)+Vector3.Up*.6f,1,1.9f,goldDye,1,Chance(i,seed),age/26f,.7f);
            }
    }
    void Blow(Vector3 at,V dir,float force,int seed,int age,bool low)
    {
        if(age>24)return;
        float q=age/24f,far=Battle.GustReach*force*(.25f+.85f*Soft(0,13,age));
        float mid=Atan2(dir.Y,dir.X),half=Battle.GustArc;
        int lines=low?9:26;
        for(int i=0;i<lines;i++)
        {
            float a=mid+half*(2*((i+.5f)/lines)-1),r=far*(.7f+.3f*Chance(i,seed));
            var d=Around(a);var p=at+d*r+Vector3.Up*(.2f+1.2f*Chance(i+4,seed));
            el.Beam(Puff.Spark,p-d*1.3f*(1-q*.5f),p,.11f,i%3==0?new("f2fffa"):windDye,1-q);
            if(i%4==0)el.Mote(Puff.Smoke,p-d*.5f,1.5f+q,1.1f+.6f*q,new("e6fff4"),.34f*(1-q),Chance(i),.2f+.7f*q,0,i,true);
        }
        el.Flat(Puff.Ring,at,1+1.1f*q,windDye,.7f*(1-q),Chance(seed),.55f+.44f*q);
    }
    void Freezing(Vector3 at,float r,int seed,int age,bool low)
    {
        if(age>40)return;
        float g=Soft(-2,9,age),fade=1-Soft(22,40,age);
        el.Lamp(at+Vector3.Up,frostDye,2.5f+2*r,2.4f*(1-Soft(2,26,age)));
        if(age<9)el.Mote(Puff.Glow,at+Vector3.Up*.6f,r*2.8f,r*2.8f,iceDye,1-age/9f);
        el.Flat(Puff.Ring,at+Vector3.Up*.05f,r*g,iceDye,fade,Chance(seed),.5f+.49f*age/41f);
        int spikes=low?8:20;
        for(int i=0;i<spikes;i++)
        {
            float x=Chance(i,seed),a=i*2.4f,w=r*.93f*Sqrt((i+.5f)/spikes);
            el.Rock(Rubble.Crystal,at+Around(a,w)-Vector3.Up*.1f,new(.1f+.05f*x,(.5f+.8f*x)*g*fade,.1f),new(Sin(a)*.4f,a,-Cos(a)*.4f),iceDye,0,.8f,x);
        }
        Shower(Puff.Star,at+Vector3.Up*.3f,low?5:18,seed,age,36,r*1.3f,3.4f,.4f,iceDye,5);
    }
    void Shatter(Vector3 at,float r,int seed,int age,bool low)
    {
        if(age>32)return;
        if(age<10)el.Mote(Puff.Star,at+Vector3.Up,r*1.9f*(1-age/10f),r*1.9f*(1-age/10f),Colors.White,1-age/10f);
        el.Flat(Puff.Ring,at,r*(.3f+.7f*Soft(0,14,age)),iceDye,1,Chance(seed),age/33f);
        for(int i=0;i<(low?7:20);i++)
        {
            float t=age/60f,x=Chance(i,seed);
            var p=at+Around(i*2.4f,(2.5f+4*x)*t+.3f)+Vector3.Up*(.9f+(4+3*Chance(i+5,seed))*t-12*t*t);
            if(p.Y>at.Y)el.Rock(Rubble.Crystal,p,new(.07f,.22f+.16f*x,.07f),new(age*.3f+i,i,age*.2f),iceDye,0,.9f,x);
        }
        Shower(Puff.Spark,at+Vector3.Up*.8f,low?5:14,seed,age,26,6,5,.08f,iceDye,13,2);
    }
    void Quake(Vector3 at,V dir,float half,int n,int seed,int age,bool low)
    {
        if(age>50)return;
        var side=Axis(Battle.Side(dir));var ahead=Axis(dir);
        el.Flat(Puff.Crack,at,half*1.25f,amberDye,1,Chance(seed),age/51f,.95f);
        int spikes=low?7:17;
        for(int i=0;i<spikes;i++)
        {
            float r=Chance(i,seed),q=Chance(i+31,seed),k=Soft(-1,5,age-q*4)*(1-Soft(26,42,age-r*5));
            var p=at+side*((i/(spikes-1f)-.5f)*2*half)+ahead*((q-.5f)*1.9f)-Vector3.Up*.1f;
            el.Rock(Rubble.Pillar,p,new(.24f,(.8f+1.1f*r)*k,.22f),new(dir.Y*.6f,r*6,-dir.X*.6f),rockDye,0,1,r);
        }
        for(int i=-2;i<=2;i++)Shower(Puff.Smoke,at+side*(i*half*.45f),low?1:3,seed+i,age,30,3.6f,1.7f,.95f,stoneDye,3,1,0,true,dir*2);
        Shower(Puff.Spark,at,low?5:18,seed,age,30,6,7,.11f,amberDye,14,2);
    }
    void Bubble(V where,int n,int seed,int age,bool low)
    {
        if(age>50)return;
        int tier=Tier(n);
        var foot=Clearing.Ground(where,.1f);float g=Soft(-2,9,age),fade=1-Soft(34,50,age);
        var pop=1+.12f*Sin(Min(1,age/14f)*PI);
        el.Body(Mass.Shell,foot+Vector3.Up*1.2f,new(1.12f*g*pop,1.5f*g*pop,1.12f*g*pop),waterDye,fade,Chance(seed));
        el.Flat(Puff.Rune,foot,1.4f,new("8fdcff"),fade,.2f,Min(.99f,.3f+age/14f),1);
        for(int w=0;w<2+tier;w++)
            for(int i=0;i<(low?4:9);i++)
            {
                float t=age/26f-i*.028f;if(t is <0 or >1)continue;
                float a=w*Tau/(2+tier)+t*7.5f;
                el.Mote(Puff.Drop,foot+Around(a,1.15f-.25f*t)+Vector3.Up*(2.9f*t),.24f-.018f*i,.24f-.018f*i,waterDye.Lightened(.2f),1-t*t);
            }
        for(int i=0;i<(low?4:8);i++)
        {
            float a=Tau*i/8+.3f,k=age/30f;
            el.Mote(Puff.Splash,foot+Around(a,.9f+.35f*k)+Vector3.Up*.35f,.75f,1,waterDye.Lightened(.15f),1,Chance(i,seed),k,0,-Cos(a)*.7f);
        }
        if(tier==3)
            for(int i=0;i<6;i++)
            {
                float t=(age/50f+i*.16f)%1;
                el.Mote(Puff.Star,foot+Around(i*2.4f,.7f)+Vector3.Up*(.3f+2.4f*t),.6f,.6f,new("9dffcf"),Sin(PI*t)*fade);
            }
    }
    void Cometfall(Vector3 at,float R,int n,int seed,int age,bool low)
    {
        if(age>51)return;
        float x=Chance(seed),g=1-Pow(1-Math.Clamp(age/15f,0,1),3);
        el.Flat(Puff.Crack,at,R*1.5f,fireDye,1,x,age/52f,.97f);
        el.Flat(Puff.Rune,at+Vector3.Up*.05f,R*(1+.25f*g),goldDye,1-age/30f,x,.99f,4);
        el.Lamp(at+Vector3.Up*2.2f,flashDye,R*4,9*(1-Soft(4,48,age)));
        if(age<14)el.Mote(Puff.Glow,at+Vector3.Up*1.5f,R*4.4f,R*4.4f,flashDye,1-age/14f);
        if(age<18)el.Mote(Puff.Star,at+Vector3.Up*1.2f,R*4.2f*(1-age/18f),R*4.2f*(1-age/18f),new("fff0b0"),1-age/18f);
        if(age<28)
        {
            el.Body(Mass.Ember,at,new(R*.86f*g,R*.92f*g,R*.86f*g),fireDye,1,x,.2f+.66f*age/28f,.34f);
            el.Body(Mass.Ember,at,new(R*.5f*g,R*1.25f*g,R*.5f*g),goldDye,1,x+.3f,.18f+.66f*age/22f,.3f);
        }
        // One wall per element runs outwards, one after the other.
        for(int i=0;i<4;i++)
        {
            float k=(age-i*5)/26f;if(k is <0 or >=1)continue;
            float w=R*(.25f+(1.02f+.09f*i)*Soft(0,.75f,k));
            el.Body(Mass.Surge,at,new(w,2.1f-.25f*i,w),i switch {0=>fireDye,1=>waterDye,2=>windDye,_=>stoneDye},k,x+i*.27f,i switch {0=>0,1=>1,2=>3,_=>2});
        }
        for(int i=0;i<3;i++){float k=(age-i*4)/24f;if(k is >0 and <1)el.Flat(Puff.Ring,at+Vector3.Up*(.06f+.02f*i),R*(.3f+1.1f*k),i==1?waterDye:goldDye,1,x+i*.3f,k,1);}
        Shower(Puff.Flame,at+Vector3.Up*.4f,low?14:46,seed,age,38,R*2.9f,8,1.5f,fireDye,9,1.3f,.9f);
        Shower(Puff.Spark,at+Vector3.Up*.5f,low?12:54,seed+2,age,46,R*3.7f,12,.15f,goldDye,15,2);
        Shower(Puff.Drop,at+Vector3.Up*.5f,low?6:20,seed+4,age,44,R*2.6f,10,.2f,waterDye.Lightened(.2f),15,1.5f);
        for(int i=0;i<(low?8:28);i++)
        {
            float t=age/60f,q=Chance(i,seed);
            var p=at+Around(i*2.4f,(2+6*q)*t+.6f)+Vector3.Up*((7+7*Chance(i+9,seed))*t-13*t*t+.3f);
            if(p.Y<at.Y)continue;
            el.Rock(Rubble.Boulder,p,Vector3.One*(.13f+.26f*q),new(age*.2f,i,age*.17f),new Color("5a4a50"),1-age/60f,0,q);
        }
        // A mushroom of smoke with fire in its belly
        for(int i=0;i<(low?6:22);i++)
        {
            float q=Chance(i,seed+8),k=age/52f,cap=i<13?1:0;
            var p=at+Around(i*2.4f,(cap>0?.5f+1.9f*Soft(0,.7f,k):.45f)*(.4f+.6f*q)*R*.33f)+Vector3.Up*(cap>0?1+4.8f*Soft(-.1f,.8f,k)+.5f*q:4*k*q+.3f);
            el.Mote(Puff.Smoke,p,2.7f+1.9f*k,2.6f+1.9f*k,smokeDye.Lerp(new("a0705c"),q*(1-k)),.88f*Soft(10,20,age),q+x,.05f+.9f*k*k,1.5f*(1-Soft(.15f,.7f,k)),i,i%3!=0);
        }
    }

    // ------------------------------------------------------------ marks on the floor
    // Every contour is the area that hits, for her and for her enemies.
    void ElementMarks(Playfield game)
    {
        var sim=game.Sim;int now=sim.Now;
        foreach(var f in sim.Fields)
        {
            if(f.Kind is FieldKind.Blaze or FieldKind.Vortex && f.End>now && sim.Live(f.Owner,out var maker))
            {
                bool threat=sim.Enemies(game.Hero,maker);
                var hue=threat?new Color("ff5138"):f.Kind==FieldKind.Blaze?fireDye:windDye;
                if(f.Start>now)Trace(new(f.A,f.B,f.Radius),(now-f.Born)/(float)Math.Max(1,f.Start-f.Born),threat,hue,threat?1:.7f,false,game.Config.Reduced);
                else seals.Put(f.A,f.B,f.Radius,new Color(hue,threat?1:.6f),SealStyle.Range);
                continue;
            }
            if(f.Kind is not (FieldKind.Eruption or FieldKind.Shock or FieldKind.Concord or FieldKind.Mist) || f.End<=now || !sim.Live(f.Owner,out var u))continue;
            bool danger=sim.Enemies(game.Hero,u);
            var c=danger?new Color("ff5138"):f.Kind==FieldKind.Concord?goldDye:f.Kind==FieldKind.Mist?steamDye:f.Kind==FieldKind.Shock?boltDye:Dye(f.Element);
            float strength=danger?1:.62f;
            if(f.Kind==FieldKind.Concord)
            {
                bool echo=now-f.Start>Battle.ConcordTime;
                float q=Math.Clamp(echo?(now-f.Start-Battle.ConcordTime)/(float)Battle.EchoTime:(now-f.Start)/(float)Battle.ConcordTime,0,1);
                Trace(Reach.Circle(f.A,f.Radius),q,danger,c,strength,false,game.Config.Reduced);
                if(echo)continue;
                // Friend and foe see exactly what is going to break loose.
                var choir=sim.Choir(u,f.A,f.Radius);
                foreach(var voice in choir)Trace(new(voice.A,voice.B,voice.Radius),q,danger,danger?c:Dye(voice.Kind),strength,false,game.Config.Reduced);
                if(Battle.Kinds(choir)>=Battle.CometKinds)Trace(Reach.Circle(f.A,Battle.ConcordCore),q,danger,c,strength,false,game.Config.Reduced);
                continue;
            }
            if(f.Start<=now)
            {
                if(f.Kind==FieldKind.Mist)Trace(new(f.A,f.B,f.Radius),1,danger,c,.55f,false,game.Config.Reduced);
                continue;
            }
            if(f.Kind==FieldKind.Eruption && f.Target>=0)continue;
            float p=Math.Clamp((now-f.Born)/(float)Math.Max(1,f.Start-f.Born),0,1);
            Trace(new(f.A,f.B,f.Radius),p,danger,c,strength,false,game.Config.Reduced);
        }
    }
}
