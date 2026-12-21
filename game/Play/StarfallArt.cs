using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    // At tick 48 the quartz hangs above the centre. It cracks on tick 74.
    // The outer contour keeps its radius for both halves of the warning.
    void FallingStar(Field mark,int now,bool foe,bool low)
    {
        float q=(now-mark.Born)/(float)(mark.Start-mark.Born);
        float flight=1-Pow(q,3.8f);
        float phase=2.69f+q*(2.1f+.74f*q);
        var dye=foe?roseFire:glacier;
        var dark=foe?redIce:indigo;
        var ground=Clearing.Ground(mark.A,.113f);
        var peak=ground+loft*6.085f;
        var comet=ground.Lerp(peak,flight);
        Sky(comet,(.44f+1.93f*flight)*2.25f,1+q,0,foe,low?.69f:.97f);
        Sky(ground,mark.Radius*2.4f,1,1,foe,low?.41f:1);
        Dial(comet,glassRight,glassUp,.44f+1.93f*flight,phase,dye,.89f);
        Dial(ground,glassRight,Vector3.Back,mark.Radius*(1-.82f*q),-phase,dye,.79f);
        ink.Stroke(ground,peak,default,1.55f,dark,.51f,Nib.Mist);
        ink.Stroke(ground,comet,default,.127f,dye,.83f,Nib.String);
        ink.Stroke(comet-loft*1.49f,comet+loft*.964f,default,1.054f,dye,1,Nib.Quartz);
        Glint(comet,1.43f+flight*.54f,dye,.94f);
        if(!low)
        {
            var r=.93f+flight*1.12f;
            Orbit(comet,glassRight*r,new Vector3(0,.35f,1)*r,phase*1.7f,PI*1.77f,.114f,electrum,.89f);
            Orbit(comet,glassRight*r,new Vector3(0,.85f,.25f)*r,-phase*1.9f,PI*1.77f,.094f,dye,.92f);
        }
        int count=low?3:7;
        for(int i=0;i<count;i++)
        {
            float turn=phase+i*Tau/count;
            var off=Axis(new V(Cos(turn),Sin(turn)));
            float radius=.39f+1.54f*flight;
            var start=peak+off*radius;
            var tip=comet+off*radius+loft*(.31f*Sin(turn*2));
            Chip(tip,turn,-.246f*flight,.33f+q*.17f);
            ink.Stroke(tip,start+loft*.83f,off.Cross(loft)*.34f,.23f,i%2==0?dye:electrum,.9f);
            if(!low)
            {
                ink.Stroke(ground+off*mark.Radius,tip,off*.34f,.076f,dye,.67f);
                var high=peak-off*radius*.43f;
                ink.Stroke(tip,high,off.Cross(loft)*.94f,.7f,dark,.41f,Nib.Mist);
            }
        }
    }

    void CrystalBreak(Vector3 at,float radius,float q,Color shade,Color dark,bool low)
    {
        if(q<0 || q>1)return;
        float flash=1-Mathf.SmoothStep(0,.41f,q);
        float fade=1-Mathf.SmoothStep(.22f,1,q);
        float breadth=radius*(.07f+.96f*(1-Pow(1-q,4)));
        float peak=radius*(.39f+.55f*flash);
        Sky(at,radius*2.48f,q,2,shade==roseFire,fade*(low?.51f:1));
        var center=at+loft*.68f;
        if(flash>0)
        {
            Glint(center,radius*(.52f+.55f*flash),shade,flash,1.46f);
            Dial(at,glassRight,Vector3.Back,breadth*1.1f,q*.51f,electrum,flash*.63f);
            ink.Stroke(at,center+loft*peak*1.27f,default,1.21f,shade,flash*.78f);
        }
        ink.Arc(at,breadth,.081f,0,Tau,.13f+.27f*flash,shade,.92f*fade,Nib.String,8);
        if(!low)
        {
            ink.Arc(at+loft*.08f,breadth*.82f,.151f,0,Tau,.19f,dark,fade,Nib.String,8);
            ink.Arc(at+loft*.12f,breadth*.97f,.241f,0,Tau,.99f,shade,.38f*fade,Nib.Mist,8);
        }
        int count=low?7:16;
        for(int i=0;i<count;i++)
        {
            float k=i*2.399963f;
            float scale=.49f+.51f*Abs(Sin(k*3.93f));
            var dir=new Vector3(Cos(k),0,Sin(k));
            float height=radius*Max(0,q*3.97f*scale-4.1f*q*q);
            var position=at+dir*(radius*(.07f+1.21f*q)*scale)+loft*height;
            float force=.27f+.71f*scale;
            var tone=i%4==0?electrum:i%3==0?dark:shade;
            if(height>0 && !low)
            {
                Chip(position,k,k*.672f+q*4.74f,.52f*force*(1-q));
                var velocity=dir*1.21f*scale+loft*(scale*3.97f-8.2f*q);
                ink.Stroke(position-velocity*.313f,position,loft*.06f,.121f,tone,fade);
            }
            if(i%2==0 || low)
            {
                var basePoint=at+dir*breadth*(.29f+.44f*scale);
                var lateral=dir.Cross(loft)*Sin(k*7.31f)*.38f;
                float age=Mathf.Clamp(q*1.7f-i%3*.065f,0,1);
                var tip=basePoint+(loft*(.8f+1.25f*scale)+dir*.94f+lateral)*Sin(age*PI)*radius*.374f;
                ink.Stroke(basePoint-loft*.36f,tip,default,.67f*scale,tone,fade,Nib.Quartz);
                if(!low)
                {
                    ink.Stroke(at,basePoint+dir*.497f,lateral,.259f,tone,fade,Nib.Crack);
                    Glint(tip,.42f,tone,fade*.9f);
                }
            }
        }
    }

    void LoomBurst(Flash e,Unit u,int now,bool foe,bool low)
    {
        int age=now-e.Tick;
        if(age<0 || age>35)return;
        var shade=foe?roseFire:glacier;
        var dark=foe?redIce:indigo;
        var at=Clearing.Ground(e.At,.138f);
        float t=age/20f;float off=1-Mathf.SmoothStep(.15f,1,t);
        var tip=at+loft*.92f;
        if(e.Spark==Spark.Burst)
        {
            if(e.Amount>0)
            {
                float radius=e.Slot!=Slot.R?2.1f:u.Build.C==4?4.2f:3.55f;
                CrystalBreak(at,radius,age/(e.Slot==Slot.R?35f:22f),shade,dark,low);
                return;
            }
            if(u.Build.A==4 || u.Build.B==4 || u.Build.C==4 || age>=23)return;
            var dir=Axis(e.Direction);
            if(dir.Length()<1.29f)CrystalBreak(at,2.12f,age/23f,shade,dark,low);
            else for(int i=0;i<8;i++)
            {
                var p=at+dir*(i/7f);
                var col=i%2==0?shade:electrum;
                ink.Stroke(p-loft*.316f,p+loft*(1.121f+2.34f*off),default,.756f,col,off,Nib.Quartz);
                if(!low)Glint(p+loft*.616f,.939f,col,off);
            }
            return;
        }
        if(e.Spark is Spark.Refraction or Spark.Reprise)
        {
            float flash=1-Mathf.SmoothStep(.04f,.59f,t);
            var center=tip+loft*.116f;
            if(e.Spark==Spark.Reprise)
            {
                var ray=Axis(e.Direction);
                var normal=ray.Cross(loft);
                center+=ray*(.83f*t);
                Dial(center,normal,loft,.52f+t*.67f,t*.67f,foe?roseFire:electrum,off);
                ink.Stroke(center,center+ray*1.33f,default,.741f,shade,flash);
            }
            Glint(center,1.48f+flash*.23f,foe?roseFire:electrum,off);
            return;
        }
        if(e.Spark==Spark.Pin)
        {
            float fade=Mathf.SmoothStep(0,7,e.Amount-age);
            float radius=1.38f-.73f*Mathf.SmoothStep(0,6,age);
            for(int i=-1;i<=1;i+=2)
            {
                var edge=Vector3.Right*radius;
                var across=(loft*.588f*i+Vector3.Back)*radius;
                Orbit(tip,edge,across,t*.776f*i,Tau,.146f,i==1?shade:electrum,fade,Nib.String,7);
            }
            if(!low)Glint(tip,1.37f,shade,off);
            return;
        }
        if(age>=20)return;
        if(e.Spark==Spark.Chain && e.Slot==Slot.E)
        {
            var ray=Axis(e.Direction);
            var end=tip+ray;
            ink.Stroke(tip,end,loft*.17f,.82f,dark,off,Nib.StringVibration);
            ink.Stroke(tip,end,loft*.17f,.214f,shade,off,Nib.String);
            for(int i=0;i<2;i++)
            {
                var p=tip.Lerp(end,i==0?t:1-t);
                Glint(p,.79f,i==0?shade:electrum,off);
            }
        }
        if(e.Spark is Spark.Carve or Spark.Deflect)
        {
            Dial(at,glassRight,Vector3.Back,.47f+Sqrt(t)*1.14f,t,shade,off);
            ink.Stroke(at,tip+loft*(1.49f*off),default,.526f,shade,off);
            Glint(at,.89f+off*.75f,shade,off);
        }
        if(e.Spark is Spark.Fold or Spark.Shunt)
        {
            if(e.Direction==default)
            {
                ink.Arc(at,3*Sqrt(t),.51f*off,0,Tau,.33f,shade,off,Nib.String,9);
                return;
            }
            var end=tip+Axis(e.Direction);
            for(int i=-1;i<=1;i++)
            {
                var bend=loft*(.62f*i);
                ink.Stroke(tip,end,bend,.44f,i==0?shade:dark,off);
            }
            Glint(tip,1,shade,off);Glint(end,1.46f,electrum,off);
        }
    }
}
