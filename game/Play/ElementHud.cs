using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// What Thessa's player reads: how far a spell is charged, when to let go,
// and where the wall would stand.
internal partial class Overlay
{
    // The alchemical signs: fire up, water down, air and earth with a bar.
    void ElementSign(Vector2 p,Element e,float r,Color c,float w=1.8f)
    {
        float s=e is Element.Fire or Element.Air?-1:1;
        Vector2 a=p+new Vector2(0,s*r),b=p+new Vector2(-r*.88f,-s*r*.55f),d=p+new Vector2(r*.88f,-s*r*.55f);
        DrawPolyline([a,b,d,a],c,w,true);
        if(e is Element.Air or Element.Earth)Line(p+new Vector2(-r*.6f,s*r*.12f),p+new Vector2(r*.6f,s*r*.12f),c,w);
    }

    void ChargeBar()
    {
        if(Me.Holding==Slot.None || Battle.Skilled(Me,Me.Holding)==Art.Orbs || Me.DrawFrom<=0)return;
        int held=Now-Me.DrawFrom,full=Battle.FullAt(Me),end=full+Battle.PerfectTime+14;
        bool prompt=Battle.Timely(Me,held);
        var c=SpellArt.Dye(ElementBook.Of(Battle.Skilled(Me,Me.Holding)));
        // Right below her feet, where the eyes are during a fight.
        var p=Point(Me.At,-.1f)+new Vector2(0,26);
        const float w=128;
        float At(int tick)=>p.X-w/2+w*Math.Clamp(tick/(float)end,0,1);
        Box(new(p.X-w/2-3,p.Y-6,w+6,13),Fade(ink,.92f),prompt?Colors.White:Fade(c,.8f),5,prompt?2.4f:1.2f);
        DrawRect(new(At(full),p.Y-3,At(full+Battle.PerfectTime)-At(full),7),Fade(moonYellow,prompt?1:.45f));
        DrawRect(new(p.X-w/2,p.Y-3,At(held)-(p.X-w/2),7),Fade(held<Battle.TapTime?muted:c,prompt?.35f:.95f));
        Line(new(At(held),p.Y-6),new(At(held),p.Y+7),Colors.White,2);
        if(prompt)TextAt("Jetzt!",p+new Vector2(0,20),17,moonYellow,true,1);
    }
    // The orbs in the order they will fly, above the skill bar.
    void OrbStock()
    {
        if(Me.Build.Key(Art.Orbs)==Slot.None)return;
        for(int i=0;i<Battle.OrbLimit;i++)
        {
            var p=new Vector2(-60+i*30,-120);
            if(i>=Me.OrbCount){DrawCircle(p,5,Fade(new Color("0c1626"),.85f));DrawArc(p,6,0,Tau,20,Fade(muted,.5f),1.2f,true);continue;}
            var e=Battle.OrbAt(Me,i);var c=SpellArt.Dye(e);
            DrawCircle(p,12,Fade(ink,.9f));DrawCircle(p,12,Fade(c,.3f));DrawArc(p,12,0,Tau,26,i==0?Colors.White:c,i==0?2.2f:1.4f,true);
            ElementSign(p,e,6.5f,c.Lightened(.45f),1.8f);
        }
    }
    void OrbAim()
    {
        // The click she still remembers, running out around the target.
        if(Me.WishEnd>Now && Sim.At(Me.WishTarget) is {Alive:true} v)
        {
            var p=Point(v.At,1);float left=(Me.WishEnd-Now)/(float)Battle.WishTime;
            DrawArc(p,40,0,Tau,40,Fade(ink,.7f),6,true);
            DrawArc(p,40,-PI/2,-PI/2+Tau*left,40,SpellArt.Dye(Battle.OrbAt(Me,0)).Lightened(.25f),3.4f,true);
            TextAt("Gemerkt",p+new Vector2(0,60),15,pale,true,1);
        }
        if(Battle.Skilled(Me,Me.Holding)!=Art.Orbs || Me.DrawFrom<=0 || Me.OrbCount==0)return;
        bool all=Now-Me.DrawFrom>=Battle.TapTime;
        TextAt((all && Me.OrbCount>1?$"Alle {Me.OrbCount}":"Eine")+(Sim.OnSelf(Me,Game.Aim)?" trinken":""),Point(Me.At,-.1f)+new Vector2(0,30),17,all?moonYellow:pale,true,1);
    }
    void ElementHints()
    {
        if(Me.Kind!=Kind.Thessa || !Me.Alive)return;
        ChargeBar();
        OrbAim();
    }
    void ElementWords()
    {
        foreach(var f in Game.Feedback)
        {
            if(f.Spark is not (Spark.Thaw or Spark.Pinned) || Sim.At(f.Actor) is not {Kind:Kind.Thessa} u || Crowded && u!=Me)continue;
            int age=Now-f.Tick;
            if(age is <0 or >50)continue;
            float grow=Config.Reduced?1:age<7?Mathf.Lerp(1.7f,1,age/7f):1,fade=1-Mathf.SmoothStep(32,50,age);
            TextAt((f.Spark==Spark.Thaw?"Zersplittert":"Aufgeprallt")+" !!",Point(f.At,4.4f+(Config.Reduced?0:age*.016f)),(int)(24*grow),
                Fade(f.Spark==Spark.Thaw?new Color("bfeaff"):gold,fade),true,1,320,true);
        }
    }

    Color Tone(Art art)=>!Elements?thread:art==Art.Concord?gold:SpellArt.Dye(ElementBook.Of(art)).Lightened(.12f);
    void ElementColumns()
    {
        Element[] order=[Element.Fire,Element.Water,Element.Air,Element.Earth];
        for(int i=0;i<4;i++)
        {
            float x=TreeX-14+StepX*i;var c=SpellArt.Dye(order[i]);
            Box(new(x-76,157,152,404),Fade(c,.055f),Fade(c,.16f),8,1);
            string name=ElementBook.Names[(int)order[i]];
            float w=Length(name,16);
            ElementSign(new(x-w/2-6,172),order[i],7,c,1.8f);
            LabelAt(name,x+8,172,16,c.Lightened(.3f),true,1);
        }
    }

    // Small top views of each spell in the colours of the world.
    void ElementEmblem(Art art,int rank,Vector2 o,float a)
    {
        Color fire=Fade(SpellArt.Dye(Element.Fire),a),water=Fade(SpellArt.Dye(Element.Water),a),wind=Fade(SpellArt.Dye(Element.Air),a),
            earth=Fade(SpellArt.Dye(Element.Earth),a),hot=Fade(new Color("ffe9a8"),a);
        Vector2 P(float x,float y)=>o+new Vector2(x,y);
        void Ball(float x,float y,float r,Color c){DrawCircle(P(x,y),r*1.5f,Fade(c,c.A*.25f));DrawCircle(P(x,y),r,c);DrawCircle(P(x-r*.2f,y-r*.2f),r*.45f,Fade(pale,a));}
        void Hoop(float x,float y,float r,Color c,float w=2)=>DrawArc(P(x,y),r,0,Tau,30,c,w,true);
        void Slab(float x,float y,float turn,float half,Color c)
        {
            var d=new Vector2(Cos(turn),Sin(turn));
            for(int i=-2;i<=2;i++)Diamond(P(x,y)+d*half*i/2f,half*.34f,c,1);
        }
        void Swirl(float x,float y,float r,Color c)
        {
            for(int i=0;i<3;i++)DrawArc(P(x,y),r*(1-.28f*i),i*1.9f,i*1.9f+4.2f,22,Fade(c,c.A*(1-.2f*i)),2.2f,true);
        }
        switch(art)
        {
            case Art.Ember:
                if(rank>=10)
                {
                    Vector2[] body=new Vector2[14];
                    for(int i=0;i<14;i++)body[i]=P(-40+i*5,Sin(i*.75f)*9);
                    DrawPolyline(body,fire,9,true);DrawPolyline(body,hot,3,true);Ball(32,0,9,fire);
                    Line(P(30,-7),P(20,-16),hot,2.5f);Line(P(30,7),P(20,16),hot,2.5f);break;
                }
                Line(P(-34,0),P(0,0),Fade(fire,a*.5f),6);Ball(6,0,8+rank*.35f,fire);
                if(rank>=4)Line(P(14,0),P(40,0),hot,4);
                if(rank>=7)Hoop(6,0,19,hot,1.6f);
                break;
            case Art.Flood:
                DrawCircle(P(0,14),17+rank*.5f,Fade(water,a*.35f));Hoop(0,14,17+rank*.5f,water);
                for(int i=-1;i<=1;i++)Line(P(i*5,14),P(i*(rank>=4?13:7),i==0?-28:-18),i==0?Fade(pale,a):water,rank>=4?5:3.5f);
                if(rank>=7)for(int i=-1;i<=1;i+=2){Hoop(i*32,18,7,water);Line(P(i*32,18),P(i*32,-2),Fade(pale,a),2.6f);}
                if(rank>=10)Hoop(0,0,31,Fade(pale,a*.8f),3);
                break;
            case Art.Rock:
                Hoop(0,0,25,Fade(earth,a*.5f),1.6f);Ball(0,0,6,hot);
                for(int i=0;i<Battle.GirdLimit(rank);i++){var d=Vector2.Up.Rotated(Tau*i/Battle.GirdLimit(rank))*25;Ball(d.X,d.Y,7+rank*.15f,earth);}
                if(rank>=7)Hoop(0,0,35,Fade(earth,a*.7f),2);
                break;
            case Art.Bulwark:
                Slab(0,0,0,24+rank*.8f,earth);Line(P(0,30),P(0,16),hot,2);
                if(rank>=7){Slab(-30,-12,1.9f,9,earth);Slab(30,-12,1.25f,9,earth);}
                if(rank>=10)Hoop(0,20,9,Fade(pale,a),2);
                break;
            case Art.Blaze:
                for(int i=0;i<5;i++)ElementSign(P(-28+i*14,Abs(i-2)*2),Element.Fire,7+rank*.35f,i%2==0?fire:hot,2.6f);
                Line(P(-36,13),P(36,13),fire,3);
                if(rank>=7){Ball(0,-18,7,fire);Line(P(0,26),P(0,-8),Fade(hot,a*.6f),2);}
                if(rank>=10)Line(P(-24,24),P(24,24),wind,2);
                break;
            case Art.Bolt:
                Vector2[] zig=[P(-34,-20),P(-14,-6),P(-20,4),P(4,2)];DrawPolyline(zig,Fade(water,a),5,true);DrawPolyline(zig,Fade(pale,a),2,true);
                Ball(6,2,6,water);DrawPolyline([P(8,2),P(18,-8),P(20,-2),P(32,-12)],Fade(pale,a),2,true);Ball(33,-13,5,water);
                if(rank>=4){DrawPolyline([P(8,4),P(18,12),P(28,14)],Fade(pale,a),2,true);Ball(30,15,5,water);}
                if(rank>=7)Hoop(-30,18,7,wind,2);
                if(rank>=10)Hoop(6,2,15,Fade(pale,a),2.4f);
                break;
            case Art.Vortex:
                Swirl(0,0,20+rank,wind);
                for(int i=0;i<4;i++){var d=Vector2.Right.Rotated(.5f+i*Tau/4)*34;Line(P(0,0)+d,P(0,0)+d*.68f,hot,2);}
                if(rank>=7){Ball(-26,16,4,fire);Ball(26,-16,4,water);}
                if(rank>=10){Line(P(0,6),P(0,-20),Fade(pale,a),3);Line(P(-6,-13),P(0,-21),Fade(pale,a),3);Line(P(6,-13),P(0,-21),Fade(pale,a),3);}
                break;
            case Art.Shell:
                var six=new Vector2[7];for(int i=0;i<7;i++)six[i]=o+Vector2.Up.Rotated(Tau*i/6)*(20+rank*.5f);
                DrawPolyline(six,Fade(pale,a),3,true);Ball(0,2,6,hot);Hoop(0,0,32,Fade(water,a*.7f),2);
                if(rank>=4){Line(P(0,-12),P(0,-4),Fade(mint,a),3);Line(P(-4,-8),P(4,-8),Fade(mint,a),3);}
                if(rank>=7)for(int i=0;i<4;i++)Ball(Cos(i*PI/2+.7f)*32,Sin(i*PI/2+.7f)*32,3,water);
                break;
            case Art.Concord:
                Hoop(0,0,33,hot,1.4f);
                for(int i=0;i<4;i++){var e=(Element)i;var d=Vector2.Up.Rotated(Tau*i/4)*21;ElementSign(o+d,e,8,Fade(SpellArt.Dye(e),a),2);}
                if(rank>=4)Hoop(0,0,28,Fade(water,a*.7f),1.6f);
                if(rank>=7)DrawArc(o,13,0,4.6f,24,wind,2,true);
                if(rank>=10)Ball(0,0,8,fire);else Diamond(o,5,hot,1);
                break;
            case Art.Orbs:
                DrawArc(P(-14,0),24,0,Tau,34,Fade(pale,a*.35f),1.4f,true);
                for(int i=0;i<4;i++){var d=Vector2.Right.Rotated(.9f+i*1.25f)*24;Ball(-14+d.X,d.Y,5.5f,Fade(SpellArt.Dye((Element)i),a));}
                Line(P(12,-2),P(26,-2),Fade(fire,a*.5f),5);Ball(29,-2,7,fire);
                if(rank>=4)Hoop(-14,0,9,hot,2);
                if(rank>=7){Line(P(34,3),P(41,15),fire,2.5f);Ball(41,17,4,fire);}
                if(rank>=10)DrawArc(P(6,2),30,-2.4f,-.7f,18,hot,2.4f,true);
                break;
            case Art.Gale:
                Swirl(-26,8,13,wind);DrawArc(P(0,14),32,-2.5f,-.7f,24,Fade(pale,a),2,true);Ball(27,-6,5,hot);
                if(rank>=4)Hoop(27,-6,13,wind,2);
                if(rank>=7){DrawArc(P(34,14),20,-1.7f,-.5f,14,wind,2,true);}
                if(rank>=10)for(int i=0;i<3;i++){var d=Vector2.Right.Rotated(2.2f+i*1.3f);Line(P(-26,8)+d*24,P(-26,8)+d*16,hot,2);}
                break;
            case Art.Spring:
                DrawCircle(o,19,Fade(water,a*.25f));Hoop(0,0,19,water,2.6f);DrawArc(o,14,-2.5f,-1.2f,12,Fade(pale,a),2.4f,true);Ball(0,2,5,hot);
                if(rank>=4){DrawArc(P(-29,14),5,.8f,5.2f,12,hot,2,true);DrawArc(P(-20,17),5,-2.2f,2.2f,12,hot,2,true);}
                if(rank>=7)Hoop(31,-6,10,water,2);
                if(rank>=10){Line(P(0,-26),P(0,-14),Fade(mint,a),3);Line(P(-6,-20),P(6,-20),Fade(mint,a),3);}
                break;
            default:
                var kind=ElementBook.Of(art);var tone=Fade(SpellArt.Dye(kind),a);
                if(kind==Element.Air)Swirl(0,0,16+rank*.7f,tone);else DrawCircle(o,14+rank*.7f,Fade(tone,a*.3f));
                ElementSign(o,kind,13+rank*.6f,rank>=5?hot:tone,2.6f);
                if(rank>=5)Hoop(0,0,24+rank*.4f,tone,2);
                if(rank>=10)for(int i=0;i<4;i++)Diamond(o+Vector2.Up.Rotated(Tau*i/4)*32,4,hot,1);
                break;
        }
    }
}
