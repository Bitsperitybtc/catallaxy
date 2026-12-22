using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    Action CiderHoist(Pitch w)
    {
        var spindle=new Joinery(House.Mill);spindle.PressScrew();
        var ram=new Joinery(House.Mill);ram.PressPlate();
        var drips=new Joinery(House.Mill);drips.JuiceStream();
        return ()=>
        {
            var screw=MovingPart(spindle,w,default,5.291f);
            var plunger=MovingPart(ram,w,default,2.1f);
            var falls=MovingPart(drips,w,P(0,.485f,1.715f));
            var zero=screw.Position;
            turns.Add((w.At,tick=>
            {
                // The thread advances .468 m on every full turn.
                float progress=world.Config.Reduced?.142f:.5f-.5f*Cos(tick*(Tau/806));
                float turns=progress*1.275f;
                screw.Rotation=P(0,w.Yaw-turns*Tau,0);
                screw.Position=plunger.Position=zero+Vector3.Down*(turns*.468f);
                falls.Scale=P(.06f+.94f*Mathf.SmoothStep(.414f,.931f,progress),1,1);
                falls.Visible=progress>.45f;
            }));
        };
    }
}

internal sealed partial class Joinery
{
    internal void CiderMill()
    {
        var ground=P(0,.061f,0);
        // Two sunk sleepers and a circular open basket. A trough at the
        // front pours the first drops into an oval stone cistern.
        for(int i=-4;i<=4;i++)
        {
            var a=ground+P(i*.449f,.142f,0);
            g.Box(a,P(.433f,.308f,3.051f),Tint(lintel,R(.821f,1.033f)));
            g.Box(a+P(0,.083f,1.574f),P(.413f,.153f,.184f),brick);
        }
        Band(P(0,.269f,0),1.791f,.274f,walnut,20);
        Band(P(0,.386f,0),1.816f,.056f,brass,20);
        Band(P(0,.561f,0),1.665f,.156f,oak,20);
        Band(P(0,.709f,0),1.438f,.657f,cider,20);
        for(int i=0;i<32;i++)
        {
            float t=Tau*i/32;
            var at=P(1.527f*Sin(t),1.163f,1.527f*Cos(t));
            g.Box(at,P(.279f,1.285f,.154f),Tint(i%4==0?sienna:cedar,R(.801f,1.216f)),t);
            g.Box(at+P(0,.615f,0),P(.261f,.083f,.189f),pine,t);
            var side=at-Vector3.Up*at.Y;
            if(i%2==0)Nail(at+side*.082f+P(0,.341f,0),.052f,brass);
            if(i%2==0)Fallen(P(0,1.351f,0)+side*.804f,.128f,i);
        }
        for(int i=-1;i<=1;i++)
        {
            Band(P(0,1.119f+i*.41f,0),1.644f,.105f,ash,24);
            Band(P(0,1.132f+i*.41f,0),1.659f,.029f,brass,24);
        }
        for(int i=-5;i<=5;i++)
        {
            float r=.172f*i;
            Box(r,.267f,1.935f,.164f,.359f,.581f,lintel);
        }
        Box(0,.454f,1.909f,1.726f,.032f,.509f,cider);
        Box(0,.485f,2.201f,1.951f,.083f,.121f,cream);
        foreach(int s in new[]{-1,1})
        {
            Box(s*.906f,.478f,1.908f,.127f,.092f,.582f,cream);
            Box(s*.132f,.927f,1.739f,.056f,.188f,.483f,cedar);
        }
        Box(0,.903f,1.81f,.288f,.086f,.331f,walnut);
        foreach(int sign in new[]{-1,1})
        {
            // The shoulder partly wraps the post to protect the tenon.
            float x=2.213f*sign;
            Box(x,.293f,0,1.169f,.667f,1.22f,brick);
            Box(x,.692f,0,1.278f,.163f,1.296f,lintel);
            Box(x,3.281f,0,.736f,5.613f,.872f,shaft);
            Box(x-.068f,3.119f,.423f,.48f,4.582f,.069f,cedar);
            Box(x-.219f,2.861f,.46f,.047f,4.213f,.021f,oak);
            foreach(float y in new[]{.935f,1.348f,3.88f,5.548f})
            {
                Box(x,y,0,.913f,.24f,1.021f,ash);
                Box(x,y+.046f,0,.933f,.051f,1.041f,slate);
                for(int k=-1;k<=1;k+=2)Nail(P(x+.281f*k,y,.514f),.071f,brass);
            }
            foreach(int side in new[]{1,-1})
            {
                var end=P(sign*3.554f,.129f,1.16f*side);
                var high=P(x,2.882f,0);
                g.Box(end,P(.756f,.537f,.651f),lintel);
                Beam(high,end,.393f,cedar);
                var rib=high.Lerp(end,.772f);
                g.Box(rib,P(.491f,.163f,.518f),ash);
                Nail(rib+P(0,0,.259f),.076f,brass);
            }
            Beam(P(x,3.287f,0),P(.992f*sign,4.761f,0),.326f,cedar);
            Beam(P(x,3.289f,0),P(3.177f*sign,4.757f,0),.294f,oak);
            Line(P(x,5.242f,0),P(x,5.242f,1.386f),.126f,walnut);
            Line(P(x,4.68f,.427f),P(x,5.173f,1.07f),.074f,brass);
            Lantern(P(x,4.223f,1.197f),1.116f,rubin);
            Gable(P(x,5.797f,0),.988f,1.114f,.789f,roof,0,false,1.12f);
            var post=P(sign*3.142f,5.004f,.432f);
            Pennant(post,.731f,1.664f);
            Nail(post+P(0,.114f,0),.175f,brass);
            Tumble(P(x-.311f,5.565f,.559f),7,.041f);
            Tumble(P(x+.227f,5.594f,.527f),9,-.031f);
            Barrel(P(3.512f*sign,.029f,-.104f),.511f,1.236f);
            Apples(P(2.485f*sign,.018f,1.536f),1.011f,.616f,sign==1?rubin:apricot);
            Apples(P(1.604f*sign,.018f,1.814f),.693f,.482f,rubin);
            for(int i=0;i<12;i++)
                Fallen(P(sign*R(.971f,3.92f),.014f,R(2.081f,3.014f)),R(.083f,.174f),i);
        }
        Box(0,4.937f,0,6.904f,.699f,.897f,shaft);
        Box(0,5.136f,.444f,6.919f,.082f,.11f,pine);
        Box(0,4.681f,.437f,6.988f,.068f,.128f,brass);
        Band(P(0,5.219f,0),.716f,.263f,brass,12);
        Band(P(0,4.422f,0),.587f,.211f,ash,12);
        for(int i=-4;i<=4;i++)
            Nail(P(i*.609f,4.919f,.482f),.081f,i%2==0?slate:brass);
        var peak=P(0,4.953f,.597f);
        SunSign(peak,.619f,cream);
        g.Ball(peak+Vector3.Back*.173f,P(.353f,.368f,.172f),rubin,9,6);
        Leaf(peak+P(0,.328f,.223f),peak+P(.361f,.551f,.19f),.117f,sprout);
    }

    internal void PressPlate()
    {
        Band(P(0,2.037f,0),1.372f,.194f,shaft,20);
        Band(P(0,2.221f,0),1.409f,.119f,brass,20);
        Band(P(0,2.332f,0),1.336f,.137f,oak,20);
        for(int i=0;i<8;i++)
        {
            float t=Tau*i/8;
            g.Box(P(.696f*Sin(t),2.484f,.696f*Cos(t)),P(.334f,.194f,1.157f),cedar,t);
            Nail(P(1.092f*Sin(t),2.613f,1.092f*Cos(t)),.07f,ash);
        }
        Band(P(0,2.429f,0),.569f,.392f,walnut,12);
        Band(P(0,2.775f,0),.608f,.08f,brass,12);
    }

    internal void PressScrew()
    {
        Band(P(0,2.598f,0),.354f,5.211f,oak,16);
        Vector3 Thread(int i)
        {
            float t=Tau*i/16f;
            return P(.375f*Cos(t),2.82f+.468f*i/16f,.375f*Sin(t));
        }
        for(int i=0;i<151;i++)
        {
            var a=Thread(i);var b=Thread(i+1);
            Line(a,b,.094f,walnut,6);
            Line(a+Vector3.Up*.061f,b+Vector3.Up*.061f,.054f,pine,6);
        }
        Band(P(0,7.452f,0),.537f,.631f,ash,12);
        foreach(float y in new[]{7.446f,7.932f})Band(P(0,y,0),.587f,.114f,brass,12);
        Box(0,7.721f,0,8.816f,.356f,.431f,cedar);
        Box(0,7.88f,0,8.762f,.057f,.344f,oak);
        foreach(int s in new[]{-1,1})
        {
            for(int j=0;j<3;j++)
                Box(s*(3.897f+j*.212f),7.722f,0,.071f,.408f,.464f,j==1?slate:brass);
            Box(s*4.388f,7.729f,0,.239f,.501f,.556f,walnut);
            Nail(P(s*4.381f,7.899f,0),.164f,straw);
        }
        Band(P(0,8.061f,0),.343f,.488f,oak,12);
        Band(P(0,8.438f,0),.367f,.119f,brass,12);
        g.Pole(P(0,8.517f,0),P(0,8.957f,0),.564f,.044f,roof,12);
        Nail(P(0,8.971f,0),.143f,brass);
    }

    internal void JuiceStream()
    {
        Line(P(0,.469f,.204f),P(0,0,.294f),.053f,cider,7);
        g.Ball(P(0,.469f,.116f),P(.118f,.035f,.142f),beeswax);
        g.Ball(P(0,0,.273f),P(.185f,.048f,.093f),straw,9,4);
    }
}
