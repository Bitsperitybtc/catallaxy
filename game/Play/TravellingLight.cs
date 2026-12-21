#nullable enable
using System;
using static System.MathF;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    int heardDrop=-1;
    Trinket lastCharm,lastWisp;
    void PocketSound(bool reset)
    {
        if(View?.You is not {} p || InMatch)return;
        if(reset || Time<heardDrop)
        {
            heardDrop=-1;
            lastCharm=p.Data.Bag.Worn;lastWisp=p.Data.Bag.Wisp;
        }
        bool newDrop=false;
        if(p.Pickups is {Count:>0} list)
        {
            bool rare=false;
            int last=heardDrop;
            foreach(var drop in list)
            {
                if(drop.Tick<=heardDrop || drop.Tick+17>Time)continue;
                last=Math.Max(last,drop.Tick);
                if(drop.Tick+35<Time)continue;
                rare|=drop.Pearl;newDrop=true;
                if(Options.Has("--key-check"))GD.Print($"FIND_CAUGHT {drop.Id} n={drop.Count} pearl={drop.Pearl} t={Time}");
            }
            if(newDrop && !Muted)audio.Play(rare?Cue.Pearl:Cue.Satchel,(rare?.89f:.69f)*Config.Sound,true);
            heardDrop=last;
        }
        var bag=p.Data.Bag;
        if((lastWisp!=bag.Wisp || lastCharm!=bag.Worn) && !newDrop &&
           !(p.Pickups is {Count:>0} stack && Time-stack[^1].Tick<18 && stack[^1].Auto) && !Muted)
            audio.Play(lastWisp!=bag.Wisp && bag.Wisp!=0?Cue.Pearl:Cue.Clink,.585f*Config.Sound,true);
        lastWisp=bag.Wisp;lastCharm=bag.Worn;
    }
}
internal sealed partial class Landscape
{
    Vector3 lamp;
    void FeatherLight(V player,int time)
    {
        bool on=world.View?.You.Data.Bag.Worn==Trinket.Feather && world.Hero.Alive && !world.InMatch;
        var source=on?new Vector3(player.X+.51f,player.Y+.131f,world.Config.Reduced?.85f:1):Vector3.Zero;
        if(source==lamp)return;
        lamp=source;
        ground.SetShaderParameter("plume",lamp);
    }
}

internal partial class Overlay
{
    // Private to the hunter. No click area and no influence on targeting.
    void FlightOf(Pickup drop)
    {
        float age=Now-drop.Tick;
        if(age<1 || age>72 || Keepsake.Get(drop.Id) is not {} item)return;
        bool rare=drop.Pearl;
        var hue=rare?gold:new Color(item.Hue);
        float arcScale=Config.Reduced?.47f:1;
        V a=drop.From,b=Me.At;
        if(V.DistanceSquared(a,b)>32*32)return;
        Vector2 At(float t)
        {
            var u=Mathf.SmoothStep(29,63,t);
            var airborne=Max(0,Sin(PI*Math.Clamp(t/31,0,1)));
            float y=.435f+arcScale*(airborne*1.589f+Sin(u*PI)*1.76f)+u*.9f;
            V kick=Battle.Rotate(V.UnitY,drop.Unit*2.35f)*Mathf.SmoothStep(0,26,t)*.745f;
            return Point(V.Lerp(a+kick,b,u),y);
        }
        var p=At(age);
        float fade=Mathf.SmoothStep(0,7,age)*(1-Mathf.SmoothStep(54,66,age));
        int num=Config.Reduced?3:12;
        float size=(rare?44:38)*arcScale*(1+.07f*Sin(age*.29f));
        if(Config.Reduced)size=29;
        var shade=Point(a,.13f);
        if(age<33)
        {
            float t=age/33;
            for(int j=0;j<num;j++)
            {
                float phase=j*2.399f+drop.Unit;
                V v=Battle.Rotate(V.UnitX,phase);
                var foot=Point(a+v*(.34f+t*(.57f+(j%3)*.33f)),.19f+Sin(PI*t)*(.44f+.17f*(j%4)));
                Diamond(foot,(4.8f+j%3)*(1-t),Fade(hue,1-t));
            }
            Light(shade,42,Fade(hue,(1-t)*.479f));
        }
        var end=p;
        for(int i=1;i<=num;i++)
        {
            float q=1-i/(float)(num+1);
            var mid=At(Max(0,age-i*1.1f));
            Line(end,mid,Fade(hue,q*fade*.75f),q*6+.4f);
            if(i%3==0)Diamond(mid+Vector2.FromAngle(i*2.1f)*7,q*4,Fade(pale,q*fade));
            end=mid;
        }
        Light(p,56,Fade(hue,.79f*fade));
        DrawCircle(p,size*.492f,Fade(ink,.55f*fade));
        Token(p,size,item.Tile+(rare?10:0),fade);
        if(age>53)
        {
            float t=(age-53f)/19f;
            for(int i=0;i<6;i++)Diamond(p+Vector2.FromAngle(i*Tau/6)*(.57f+t)*20,(1-t)*5,Fade(hue,1-t));
        }
    }

    readonly Footpath homeFlight=new();
    V lastNest,towards;
    int compassTick;
    void GoldBees(V end,Trinket id)
    {
        float distance=V.Distance(Me.At,end);
        if(distance<1.6f || Me.At.Y is >120 or <-120)return;
        if(Now<compassTick || Now>=compassTick+(id==Trinket.Wax?9:18) || V.DistanceSquared(lastNest,end)>1 || V.DistanceSquared(Me.At,towards)<1)
        {
            compassTick=Now;lastNest=end;
            towards=homeFlight.Toward(Me.At,end);
        }
        var delta=Battle.Limit(Me.At,towards,7.46f)-Me.At;
        if(delta.LengthSquared()<.36f)return;
        var dir=V.Normalize(delta);
        var side=Battle.Side(dir);
        int n=Config.Reduced?2:4;
        for(int i=0;i<n;i++)
        {
            float t=(Now/133f+i/(float)n)%1;
            float w=Pow(Sin(PI*t),.592f);
            float wing=Now*.095f+4.2f*i;
            V at=Me.At+(.19f+.81f*t)*delta+side*(Sin(wing*.61f+t*4+i)*.246f*w);
            var p=Point(at,.42f+.19f*Sin(wing*.85f));
            var trail=Offset(dir).Normalized();
            if(id==Trinket.Sprout)
            {
                Paw(p,.6f,Fade(laurel,w),trail.Angle()+PI/2);
                continue;
            }
            // Readable movement at the farthest zoom without painting a line
            // all the way to town. Each pair of wings beats at a different phase.
            var cross=trail.Orthogonal();
            float beat=Config.Reduced?.42f:.27f+.25f*Cos(wing*6.53f);
            Light(p,23,Fade(gold,w*.612f));
            for(int j=1;j<=6;j++)
            {
                var dust=p-trail*(5+j*3.81f)+cross*Sin(j*.7f+wing)*2.1f;
                DrawCircle(dust,3.15f-.4f*j,Fade(warmHoney,w*.93f));
                DrawCircle(dust,2.52f-.36f*j,Fade(gold,w));
            }
            Line(p-trail*3,p+trail*3,Fade(ink,w),7.4f);
            Line(p-trail*2.7f,p+trail*2.5f,Fade(gold,w),5.1f);
            for(int k=-1;k<=1;k+=2)
            {
                var tip=p+cross*k*(5.2f+beat*6)-trail*(3-beat*4);
                Line(p,tip,Fade(ink,w),5.2f);
                Line(p,tip,Fade(pale,w),3.5f);
            }
            DrawCircle(p+trail*.8f,.93f,Fade(warmHoney,w));
        }
    }
    readonly Color warmHoney=new("96462c");
void GlassLens(Snapshot frame)
    {
        float nearest=38*38;
        V location=default;
        var data=frame.You.Data;
        void Consider(V at)
        {
            float cost=V.DistanceSquared(at,Me.At);
            if(cost>=nearest)return;
            location=at;nearest=cost;
        }
        foreach(var house in Bellhouse.All)if(!house.Knows(data))Consider(house.Apron);
        foreach(var leaf in Bellwalk.Leaves)if(!leaf.Known(data))Consider(leaf.Site.At);
        foreach(var stop in Province.Sites)
            if(stop.Hidden && !data.Memories.Contains(Province.Memory(stop.Id)))Consider(stop.At);
        if(nearest==38*38 || nearest<3.6f)return;
        var p=Point(location,1.56f);
        var delta=p-center;
        float factor=Min(1,Min(577/Max(.01f,Abs(delta.X)),218/Max(.01f,Abs(delta.Y))));
        p=center+delta*factor;
        float pulse=Config.Reduced?.37f:.5f+.5f*Sin(Now*.069f);
        DrawCircle(p,13.2f,Fade(ink,.94f));
        Light(p,36,Fade(aqua,.31f));
        DrawArc(p,13.2f,0,Tau,36,aqua,1.56f,true);
        var u=delta.Normalized();var v=u.Orthogonal();
        Diamond(p,7+2*pulse,pale);
        Diamond(p,3,aqua);
        if(factor<1)
        {
            DrawColoredPolygon([p+u*24,p+u*12+v*6,p+u*12-v*6],aqua);
            TextAt(Ceiling(Sqrt(nearest))+" m",p+new Vector2(0,u.Y>0?-29:29),15,pale,false,1,77,true);
        }
        if(!Config.Reduced)DrawArc(p,16+4*pulse,0,Tau,36,Fade(aqua,.63f-.57f*pulse),1.25f,true);
    }
    void Scent(Snapshot view)
    {
        float cost=60*60;Unit? chosen=null;
        foreach(var u in Sim.Actors)
        {
            if(!u.Alive || !u.Wild || u.Hidden)continue;
            var q=V.DistanceSquared(u.At,Me.At);
            if(q>=cost || Keepsake.From(u.Kind) is not {} item || view.You.Data.Bag.Has(item.Id,true))continue;
            cost=q;chosen=u;
        }
        if(chosen==null)return;
        GoldBees(chosen.At,Trinket.Sprout);
    }
    void OnTheRoad(Snapshot frame)
    {
        if(frame.You.Pickups is {} drops)foreach(var drop in drops)FlightOf(drop);
        if(!Me.Alive || Me.InCombat(Now) || Lake.Below(Me.At))return;
        var d=frame.You.Data;
        var gift=d.Bag.Worn;
        if(gift==0)return;
        if(gift==Trinket.Wax)
        {
            if(frame.You.RouteEnd<=Now && frame.You.EscortEnd<=Now)
                GoldBees(Province.Place(Stone.Town).At,gift);
        }
        else if(gift==Trinket.Eye)GlassLens(frame);
        else if(gift==Trinket.Sprout && frame.You.RouteEnd<=Now)Scent(frame);
        else if(gift==Trinket.Feather)
        {
            var p=Point(Me.At+new V(.633f,.131f),1.38f+.11f*Sin(Now*.061f));
            Light(p,31,Fade(mint,.489f));
            Diamond(p,5,pale);Diamond(p,3,mint);
        }
        else if(gift==Trinket.Cap && Me.Hp<Me.MaxHp)
        {
            for(int i=0;i<3;i++)
            {
                float t=(Now/52f+i/3f)%1;
                var p=Point(Me.At+Battle.Rotate(V.UnitY,i*2.39f+t*1.6f)*.51f,.21f+1.23f*t);
                float w=Sin(PI*t);
                Light(p,14,Fade(mint,.42f*w));
                Diamond(p,3.8f,Fade(mint,w));Diamond(p,1.88f,Fade(pale,w));
            }
        }
        else if(gift is Trinket.Tusk or Trinket.Pebble or Trinket.Root &&
            V.DistanceSquared(Me.Prev,Me.At)>.0001f && (gift==Trinket.Root?Me.NoticeScale==.75f:
            gift==Trinket.Tusk?Me.TravelBoost==1.14f:Me.TravelBoost==1.22f || Province.Ford(Me.At)))
        {
            var face=Battle.Normal(Me.At-Me.Prev,Me.Face);var side=Battle.Side(face);
            Color glow=gift==Trinket.Tusk?gold:gift==Trinket.Pebble?aqua:laurel;
            int n=Config.Reduced?2:6;
            for(int i=0;i<n;i++)
            {
                float h=(Now/18f+i/(float)n)%1;
                var pt=Point(Me.At-face*(h*1.27f+.16f)+side*((i%2*2-1)*(.13f+h*.27f)),.109f+.111f*Sin(PI*h));
                Diamond(pt,3.31f*(1-h),Fade(glow,1-h));
            }
        }
    }
}
