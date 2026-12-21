using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    void PlayStaves(Puppet model,Unit u,int now,bool foe,bool low)
    {
        var a=u.Action;
        var body=model.Body!;
        var tone=foe?emberWing:a.Charge==2?electrum:lagoon;
        var hue=foe?garnet:coral;
        var old=default(Puppet.Duet);int last=0;
        foreach(var knot in model.Staves)
        {
            float alpha=1-Mathf.SmoothStep(0,low?3:6,now-knot.Tick);
            if(last>0 && knot.Tick-last<=3 && alpha>.043f)
            {
                ink.Edge(old.Right,old.R,knot.Right,knot.R,Vector3.Zero,tone,alpha*.67f,alpha);
                ink.Edge(old.Left,old.L,knot.Left,knot.L,Vector3.Zero,hue,alpha*.67f,alpha);
            }
            last=knot.Tick;old=knot;
        }
        if(a.Ready || a.Slot==Slot.Dodge)return;
        float age=now-a.Start;
        int contact=a.Slot==Slot.R?Battle.NextPulse(u,now):a.Impact;
        float attack=1-Mathf.SmoothStep(0,9,Abs(now-contact));
        float finish=1-Mathf.SmoothStep(0,9,now-a.Impact);
        for(int s=0;s<2;s++)
        {
            var tip=body.BatonTip(s);
            var col=s==0?tone:foe?evening:pearl;
            if(attack>.1f)Glint(tip,.33f+attack*.39f,col,attack);
            if(low)continue;
            for(int i=0;i<2;i++)
            {
                var at=body.Chime(2*s+i);
                var bend=loft*(.175f-.25f*i+.125f*Sin(age*.171f+i));
                ink.Stroke(at,tip,bend,.046f+attack*.027f,col,.27f+attack*.39f,Nib.String);
                if(attack>.32f)Glint(at,.67f,col,attack*.64f);
            }
        }
        if(a.Slot==Slot.R || finish<.01f)return;
        float phase=Math.Clamp(age/Max(1,a.Impact-a.Start),0,1);
        var point=Clearing.Ground(a.Goal,.16f);
        if(a.Slot==Slot.E && a.Step==ActionStep.Follow)
        {
            var basePos=Clearing.Ground(a.Origin,.16f);
            var across=Axis(Battle.Side(a.Direction));
            for(int i=0;i<(low?2:5);i++)
            {
                float frac=phase*(.72f+i*.054f);
                var light=point.Lerp(basePos,frac)+loft*(1.81f-frac*.86f);
                var start=light+across*((i%2==0?1:-1)*.52f);
                ink.Stroke(point+loft*1.77f,start,loft*.48f,.119f,tone,finish*.72f);
                Glint(start,.52f,tone,finish);
            }
        }
        else if(a.Slot is Slot.W or Slot.E || u.Build.Technique(a.Slot)==3)
        {
            for(int i=0;i<2;i++)
            {
                var from=body.BatonTip(i);
                var ray=point-from;
                var side=ray.Cross(loft).Normalized()*(i==0?1:-1);
                var crest=loft*(1.25f+ray.Length()*.178f)+side*.97f;
                var note=from+ray*phase+crest*(4*phase*(1-phase));
                var coat=a.Slot==Slot.W?(i==0?tone:hue):i==0?electrum:tone;
                ink.Stroke(from,note,crest*(phase*phase),.139f,coat,.84f*finish);
                if(phase<1)Glint(note,.76f,coat,finish);
            }
        }
        else if(a.Slot==Slot.Q)
        {
            Vector3 x=Axis(Battle.Side(a.Direction)),axis=Axis(a.Direction);
            var center=Clearing.Ground(u.At,1.31f)+axis*(.33f+.47f*phase);
            Orbit(center,x,loft,age*.17f,5.87f,.11f,tone,finish,Nib.Silk,6);
        }
    }

    void Harmonic(Shot wave,int now,bool foe,bool low)
    {
        float age=now-wave.Start;
        var bearing=Battle.Normal(wave.Velocity,V.UnitX);
        Vector3 d=Axis(bearing),h=Axis(Battle.Side(bearing));
        var at=Clearing.Ground(wave.At,1.15f);
        float w=wave.Radius;
        Color warm=foe?roseFire:wave.Child?azalea:honey;
        Color cool=foe?garnet:wave.Child?iris:lagoon;
        float tail=Min(3.2f,.25f+age*Battle.NoteSpeed);
        for(int i=0;i<(low?1:3);i++)
        {
            var p=at-d*(i*.356f);
            var fade=1-i*.207f;
            float radius=w*(1-.09f*i);
            var left=p-h*radius-d*.57f;
            var right=p+h*radius-d*.57f;
            var bend=d*.767f+loft*(.112f*Sin(age*.26f));
            var color=i%2==0?warm:cool;
            ink.Stroke(left,right,bend,.462f-i*.082f,color,fade);
            ink.Stroke(left-loft*.114f,right-loft*.114f,bend,.113f,color,fade,Nib.String);
        }
        for(int i=-1;i<=1;i+=2)
        {
            var side=h*i;
            Vector3 basePoint=at-d*.39f+side*w*.91f;
            ink.Stroke(basePoint-d*tail+side*.16f,basePoint,loft*(.45f*i*Sin(age*.26f)),.232f,cool,.91f,Nib.Silk);
            if(low)continue;
            for(int k=0;k<4;k++)
            {
                float j=k*.25f;
                var end=basePoint-d*tail*(.63f+j*.52f)-side*(.21f+j*.76f);
                ink.Stroke(end,basePoint-side*(j*.44f),loft*.09f,.098f,k%2==0?warm:cool,.78f,Nib.StringVibration);
            }
        }
        Glint(at,.83f,warm,1);
        if(!low)Orbit(at-d*.21f,h,loft,age*.12f,Tau,.09f,cool,.62f,Nib.String,7);
    }

    void SongField(Field f,Unit u,int now,bool foe,bool low)
    {
        int age=now-f.Born;
        float end=Mathf.SmoothStep(0,13,f.End-now);
        var spot=Clearing.Ground(f.A,.119f);
        var hue=foe?garnet:coral;var accent=foe?roseFire:lagoon;
        float enter=Mathf.SmoothStep(0,10,age);
        float phase=age*.047f;
        switch(f.Kind)
        {
            case FieldKind.Blossom:
                Window(spot,glassRight,Vector3.Back,f.Radius*.99f,-phase*.22f,accent,end*.67f);
                Magnolia(spot,.58f+.83f*enter,.24f+.11f*Sin(phase),phase*.21f,hue,end,low);
                if(low)break;
                for(int s=0;s<5;s++)
                {
                    float t=(age/57f+s*.4f)%1;
                    var point=spot+Compass(s*1.38f+phase*.47f)*(1.73f-.38f*t)+loft*(.21f+1.52f*t);
                    Glint(point,.38f*Sin(t*PI),hue,end);
                }
                break;
            case FieldKind.Resonance:
                float visible=u.AltEnd>now?1:.53f;
                Window(spot,glassRight,Vector3.Back,1.1f,phase,accent,visible*.78f);
                var center=spot+loft*AnchorHeight(age);
                if(!low)
                {
                    Orbit(center,glassRight,glassUp,phase,5.85f,.092f,foe?roseFire:honey,visible);
                    ink.Stroke(spot,center,default,.063f,accent,.91f,Nib.String);
                    Glint(center+loft*.52f,.59f,honey,visible);
                }
                break;
            case FieldKind.Echo:
                Window(spot+loft*1.21f,glassRight,glassUp,.93f,-phase,foe?roseFire:iris,end*.92f);
                for(int i=0;i<2;i++)
                {
                    var p=spot+Compass(phase+i*PI)*.57f;
                    ink.Stroke(p,p+loft*2.6f,loft*.064f,1.41f,i==0?accent:hue,end,Nib.Organ);
                }
                break;
            case FieldKind.Trail:
                var axis=Battle.Normal(f.B-f.A,u.Face);
                var to=Clearing.Ground(f.B,.123f);
                for(int i=-1;i<=1;i+=2)
                {
                    var shift=Axis(Battle.Side(axis))*(i*f.Radius*.89f);
                    ink.Stroke(spot+shift,to+shift,loft*.033f,.21f,accent,end*.82f,Nib.String);
                }
                for(int i=0;i<(low?3:8);i++)
                {
                    float k=(age/58f+i*.283f)%1;
                    var foot=spot.Lerp(to,k)+Axis(Battle.Side(axis))*(.61f*Sin(i));
                    ink.Stroke(foot,foot+Axis(axis)*.48f+loft*.29f,loft*.15f,.174f,accent,end*Sin(PI*k),Nib.Petal);
                }
                break;
            case FieldKind.Refrain:
                Window(spot,glassRight,Vector3.Back,f.Radius,phase*.24f,hue,end*.81f);
                break;
        }
    }
}
