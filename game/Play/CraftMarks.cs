using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;
internal sealed partial class Joinery
{
    void CraftMarks()
    {
        switch(kind)
        {
            case House.Gauges:HeaderTank();break;
            case House.Boats:Shipwright();break;
            case House.Kiln:Pottery();break;
            case House.Lodge:Forester();break;
        }
    }

    // Elevated cistern, exposed float tube and water pipes that run
    // down to the three scales. The wet line climbs towards the roof.
    void HeaderTank()
    {
        var p=P(1.37f,3.8f,-.412f);
        for(int i=0;i<8;i++)
        {
            var a=p+Vector3.Back.Rotated(Vector3.Up,i*Tau/8)*.562f;
            var b=p+Vector3.Back.Rotated(Vector3.Up,(i+1)*Tau/8)*.562f;
            Line(a-P(0,1.42f,0),a,.091f,walnut,6);
            Beam(a-P(0,.881f,0),b-P(0,.031f,0),.081f,cedar);
        }
        Band(p-P(0,.101f,0),.81f,.15f,shaft,16);
        Band(p,.712f,1.053f,oak,20);
        for(int i=0;i<20;i++)
        {
            float t=Tau*i/20;
            var c=p+Vector3.Back.Rotated(Vector3.Up,t)*.699f;
            g.Box(c+Vector3.Up*.512f,P(.191f,1.029f,.056f),Tint(i%5==1?pine:cedar,R(.89f,1.12f)),t);
        }
        foreach(float y in new[]{.02f,.21f,.814f,.945f})
            Band(p+P(0,y,0),.773f,.062f,y<.07f || y>.9f?brass:slate,20);
        Steeple(p+P(0,1.156f,0),.928f,.738f,roof,12);
        var spout=p+P(.582f,.288f,0);
        Vector3[] pipe=[spout,spout+P(.578f,0,0),P(2.53f,2.074f,-.412f),P(2.53f,2.074f,1.631f),P(2.345f,2.074f,1.855f),P(2.345f,.115f,1.855f)];
        for(int i=1;i<pipe.Length;i++)
        {
            Line(pipe[i-1],pipe[i],.091f,turquoise,12);
            g.Ball(pipe[i],Vector3.One*.132f,brass,8,4);
        }
        foreach(int sign in new[]{-1,1})
        {
            Box(sign*1.35f,.671f,1.963f,1.071f,.247f,.407f,slate);
            Box(sign*1.35f,.788f,1.977f,1.098f,.082f,.431f,lintel);
            Box(sign*1.35f,.839f,2.016f,.963f,.016f,.279f,turquoise);
            var baseMark=P(1.973f*sign,.56f,2.091f);
            g.Box(baseMark+Vector3.Up*.851f,P(.266f,1.865f,.156f),walnut);
            g.Box(baseMark+P(0,.851f,.078f),P(.221f,1.784f,.028f),silk);
            g.Box(baseMark+P(.061f*sign,.535f,.096f),P(.067f,1.113f,.018f),turquoise);
            for(int i=0;i<14;i++)
                g.Box(baseMark+P(-sign*.036f,.026f+i*.119f,.111f),P(i%3==0?.166f:.079f,.037f,.024f),i%3==0?wine:walnut);
            Nail(baseMark+P(.06f*sign,1.104f,.147f),.083f,honey);
            Nail(baseMark+P(0,1.809f,0),.118f,brass);
        }
        Box(0,2.487f,2.133f,1.181f,.122f,.106f,brass);
        var top=P(0,4.031f,1.894f);
        Line(top,top+P(0,0,.808f),.043f,brass);
        var jewel=top+P(0,-.55f,.729f);
        g.Pole(jewel,jewel+P(0,.563f,0),.229f,.029f,skyBlue,9);
        g.Ball(jewel,Vector3.One*.23f,skyBlue,9,5);
        Nail(jewel+P(-.093f,.06f,.19f),.05f,silk);
        for(int i=0;i<24;i++)
        {
            Vector3 At(int n)=>jewel+P(Sin(Tau*n/24),Cos(Tau*n/24),0)*.421f;
            Line(At(i),At(i+1),.023f,brass);
        }
    }

    void Pottery()
    {
        // Hollow, fire-blackened bottle kilns. The brick courses narrow
        // individually, with every other course turned half a brick.
        void Stack(Vector3 p,float s)
        {
            float Radius(float y)=>s*(.343f+.483f*(1-Mathf.SmoothStep(.31f,1.882f,y))+.076f*Mathf.SmoothStep(2,2.77f,y));
            const int count=19;
            for(int k=0;k<count;k++)
            {
                float y=k*.153f;
                var a=p+Vector3.Up*(y*s);
                float r=Radius(y);
                g.Pole(a,a+Vector3.Up*.153f*s,r,Radius(y+.153f),umber,16);
                for(int n=0;n<16;n++)
                {
                    float t=(n+.5f*(k%2))*Tau/16;
                    var q=a+P(r*Sin(t),.077f*s,r*Cos(t));
                    g.Box(q,P(.389f*r,.142f*s,.128f*s),Tint(k>16?ash:k<13?brickred:shingle,R(.714f,1.143f)),t);
                }
                if(k is 4 or 10 or 14 or 17)
                {
                    Band(a,r+.103f*s,.094f*s,slate,16);
                    Band(a+Vector3.Up*.054f*s,r+.111f*s,.024f*s,brass,16);
                }
            }
            var crown=p+Vector3.Up*(count*.153f*s);
            Band(crown,.538f*s,.119f*s,brickred,16);
            Band(crown+Vector3.Up*.12f*s,.392f*s,.024f*s,black,16);
        }
        Stack(P(-1.162f,2.39f,-.782f),1.221f);
        Stack(P(1.343f,2.36f,.225f),.855f);
        WallPlate(P(.004f,2.963f,2.025f),.481f,skyBlue);
        foreach(int s in new[]{1,-1})
        {
            var shelf=P(1.353f*s,.758f,1.937f);
            g.Box(shelf,P(1.24f,.122f,.49f),walnut);
            g.Box(shelf+P(0,.041f,.199f),P(1.27f,.071f,.146f),pine);
            for(int i=-1;i<=1;i++)
            {
                var place=shelf+P(.403f*i,.091f,0);
                if(i==0)
                {
                    for(int j=0;j<5;j++)Band(place+Vector3.Up*.049f*j,.185f,.037f,j%2==0?china:skyBlue,12);
                }
                else WallPlate(place+P(0,.161f,.063f),.181f,i==-s?wine:turquoise);
            }
            WallPlate(P(s*1.227f,2.473f,1.941f),.225f,skyBlue);
        }
    }
void Shipwright()
    {
        // A reefed mainsail and fish vane on top of a very low roof.
        var mast=P(.116f,3.54f,-.176f);
        Line(mast,mast+P(0,2.257f,0),.059f,pine);
        for(int i=0;i<5;i++)
            Band(mast+P(0,.451f*i+.125f,0),.093f,.07f,i%2==0?brass:turquoise);
        Vector3 Sail(float u,float v)
        {
            float x=(.133f+1.231f*u)*(1-.855f*v);
            return mast+P(x,.346f+.16f*u+v*(1.412f-.157f*u),.213f*x+.182f*Sin(u*PI)*Cos(v*1.41f));
        }
        for(int j=0;j<6;j++)
        for(int i=0;i<5;i++)
        {
            float u=i*.2f,v=j/6f;
            Vector3 a=Sail(u,v),b=Sail(u+.2f,v),c=Sail(u+.2f,v+.1667f),d=Sail(u,v+.1667f);
            var col=i==0 || i==4?crest:j==2?wine:cream;
            g.Quad(a,b,c,d,col,Vector3.Back);
            g.Quad(a,b,c,d,col,Vector3.Forward);
            if(i%2==0)Line(a,d,.012f,brass);
        }
        Line(mast+Vector3.Up*.327f,Sail(1,0),.041f,shaft);
        Line(mast+Vector3.Up*1.943f,Sail(1,1),.027f,brass);
        foreach(int s in new[]{-1,1})
        {
            var a=mast+P(0,2.043f,0);
            Line(a,P(s*2.013f,2.826f,-.112f),.013f,pine,4);
            var oar=P(s*1.377f,.196f,2.059f);
            g.Box(oar+Vector3.Up*.47f,P(1.259f,.122f,.312f),cedar);
            for(int j=-1;j<2;j++)
            {
                var bouy=oar+P(j*.343f,.636f,.077f);
                g.Ball(bouy,P(.166f,.221f,.166f),j==0?cream:wine,10,5);
                Band(bouy-P(0,.042f,0),.169f,.075f,j==0?skyBlue:cream);
                Nail(bouy+P(0,.225f,0),.054f,brass);
                Line(bouy+Vector3.Up*.216f,oar+P(s*.355f,1.968f,0),.011f,oak,4);
            }
            var upper=P(2.15f*s,3.081f,2.143f);
            Line(oar-P(.568f*s,0,0),upper,.042f,pine);
            g.Box(upper-P(s*.197f,.393f,0),P(.236f,.876f,.067f),cedar,0,-.441f*s);
            g.Box(upper-P(s*.083f,.167f,-.01f),P(.234f,.119f,.092f),cream,0,-.441f*s);
        }
        var fish=mast+P(-.066f,2.331f,0);
        g.Ball(fish,P(.439f,.218f,.126f),brass,12,6);
        for(int s=-1;s<2;s+=2)
        {
            g.Pole(fish-P(.315f,0,0),fish+P(-.643f,.196f*s,.012f),.044f,.122f,brass,6);
            Nail(fish+P(.231f,.079f,.088f*s),.051f,walnut);
        }
        RoofWheel(P(0,2.899f,1.988f),.386f);
        for(int i=0;i<8;i++)
        {
            var hand=Vector3.Right.Rotated(Vector3.Back,i*PI*.25f);
            Line(P(0,2.899f,1.988f)+hand*.329f,P(0,2.899f,1.988f)+hand*.549f,.036f,pine);
            Nail(P(0,2.899f,1.988f)+hand*.549f,.06f,brass);
        }
    }

    void Forester()
    {
        Pennant(P(-1.91f,2.796f,1.922f),.488f,1.291f);
        var shield=P(0,3.818f,2.139f);
        g.Box(shield,P(.665f,.665f,.167f),brass,0,.785f);
        g.Box(shield+P(0,0,.087f),P(.581f,.581f,.11f),crest,0,.785f);
        foreach(int s in new[]{-1,1})
        {
            var a=shield+P(0,.026f,.141f);
            var b=a+P(s*.282f,.312f,.038f);
            var c=b+P(s*.536f,.239f,.013f);
            var d=c+P(s*.369f,.432f,0);
            Vector3[] prongs=[a,b,c,d,d+P(.078f*s,.557f,0)];
            for(int i=0;i<4;i++)g.Pole(prongs[i],prongs[i+1],.104f-i*.023f,.081f-i*.023f,cream,8);
            for(int i=1;i<=3;i++)
            {
                var point=prongs[i];
                var tip=point+P(-s*.083f,.312f,0);
                g.Pole(point,tip,.06f,.045f,cream,8);
                g.Pole(tip,tip+P(-s*.121f,.242f,.028f),.045f,.004f,straw,7);
            }
            for(int j=0;j<7;j++)
            {
                var root=P(s*(.381f+.272f*j),4.691f-.391f*j,-.74f);
                float y=2.382f+2.797f*Pow(1-Abs(root.X)/2.581f,1.38f);
                root.Y=y;
                Tumble(root,5);
            }
        }
        Nail(shield+P(0,0,.18f),.142f,honey);
    }
}
