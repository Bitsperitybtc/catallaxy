using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class Critter
{
    Node3D rudder=null!,whiskers=null!;
    static readonly Color fur=new("a85236"),mane=new("572a2a"),russet=new("cf7840"),cuff=new("502925");

    void RiverAnimal()
    {
        rudder=new();whiskers=new();
        var g=new Geometry();
        g.Ball(P(0,.485f,0),P(.358f,.498f,.347f),fur,14,9);
        g.Ball(P(0,.448f,.161f),P(.291f,.378f,.245f),muzzle,13,9);
        for(int j=0;j<12;j++)
        {
            float t=Tau*j/12;
            g.Ball(P(Cos(t)*.311f,.718f+.082f*Sin(t),Sin(t)*.295f),P(.142f,.147f,.129f),
                j%3==0?pine:teal,7,5);
        }
        g.Ball(P(0,.656f,.447f),P(.093f,.122f,.061f),amber);
        g.Build(hips);
        head.Position=P(0,1.091f,.059f);
        g=new();
        g.Ball(default,P(.507f,.432f,.497f),russet,15,10);
        g.Ball(P(0,-.106f,.12f),P(.483f,.329f,.457f),muzzle,15,8);
        for(int i=0;i<2;i++)
        {
            int s=SignOf(i);
            g.Ball(P(s*.255f,.069f,.362f),P(.161f,.189f,.137f),fur,10,7);
            g.Ball(P(s*.107f,-.113f,.494f),P(.173f,.128f,.164f),glint);
            g.Ball(P(s*.337f,-.087f,.448f),P(.087f,.035f,.028f),blush);
            g.Pole(P(s*.161f,.205f,.414f),P(s*.316f,.204f,.362f),.031f,.024f,muzzle);
            var h=new Geometry();
            ears[i].Position=P(s*.389f,.236f,-.021f);
            h.Ball(default,P(.174f,.177f,.1f),mane);
            h.Ball(P(0,.02f,.049f),P(.129f,.126f,.068f),new("de8152"));
            h.Ball(P(0,.015f,.088f),P(.086f,.095f,.034f),cuff);
            h.Build(ears[i]);
            h=new();
            arms[i].Position=P(s*.26f,.652f,.126f);
            h.Pole(default,P(s*.064f,-.36f,.118f),.137f,.089f,fur);
            h.Ball(P(s*.058f,-.387f,.129f),P(.127f,.112f,.146f),cuff);
            for(int j=-1;j<=1;j++)h.Ball(P(.052f*s+j*.039f,-.419f,.239f),P(.032f,.037f,.043f),amber);
            h.Build(arms[i]);
            h=new();
            h.Ball(P(0,.122f,0),P(.181f,.181f,.198f),mane);
            for(int j=-1;j<=1;j++)h.Ball(P(j*.093f,.082f,.167f),P(.067f,.073f,.182f),cuff);
            h.Build(feet[i]);
        }
        g.Ball(P(0,-.022f,.612f),P(.129f,.081f,.073f),coal,11,7);
        g.Ball(P(-.033f,.016f,.672f),P(.042f,.021f,.017f),glint);
        g.Ball(P(0,-.222f,.517f),P(.078f,.055f,.054f),mane);
        g.Ball(P(0,-.235f,.55f),P(.046f,.036f,.029f),blush);
        g.Build(head);
        Face(.238f,.083f,.109f,.474f,new("3c6053"));
        eyes.Position=P(0,.054f,0);
        head.AddChild(whiskers);
        g=new();
        for(int s=-1;s<=1;s+=2)for(int j=-1;j<=1;j++)
            g.Pole(P(s*.203f,-.103f+j*.058f,.607f),P(s*(.611f+.052f*j),-.149f+j*.149f,.59f-j*.046f),.013f,.004f,muzzle,4);
        g.Build(whiskers,false);
        g=new();
        g.Ball(default,P(.144f,.087f,.12f),new("475866"));
        g.Pole(P(-.1f,.041f,.058f),P(.083f,.017f,.096f),.018f,.012f,new("b9d1c5"));
        g.Build(trinket);
        tail.Position=P(0,.34f,-.183f);
        g=new();
        g.Pole(default,P(0,0,-.655f),.178f,.154f,fur,10);
        g.Build(tail);
        tail.AddChild(rudder);rudder.Position=P(0,0,-.62f);
        g=new();
        g.Pole(default,P(0,.15f,-.76f),.154f,.046f,mane,10);
        g.Ball(P(0,.065f,-.51f),P(.195f,.105f,.384f),fur);
        g.Ball(P(0,.15f,-.785f),P(.122f,.091f,.19f),muzzle);
        g.Build(rudder);
    }
    void RiverPose(Unit u,float time,float run,float alert,float cast,float hit,float hurt,float fall)
    {
        float rise=Sin(time*.106f);
        float toss=Pulse(12,40,65,time%102);
        float plunge=Rise(.26f,.81f,cast)*(1-Rise(2,34,hit));
        float strike=Pulse(-1,6,36,hit);
        float lean=Max(.94f*run,plunge);
        hips.Position=P(0,run*.242f+.097f*Abs(Sin(gait))*run-.159f*plunge+.16f*fall+.058f*rise,.02f);
        hips.Rotation=P(1.09f*lean-.071f*rise-.175f*hurt-.21f*strike,0,.041f*rise+1.5f*fall);
        head.Rotation=P(-.17f-.53f*(1-alert)-.27f*toss*(1-alert)-.45f*lean-.11f*rise+.35f*strike,
            .187f*Sin(time*.031f)*(1-alert),.117f*rise+.1f*hurt);
        float wave=Sin(time*.15f);
        whiskers.Rotation=P(0,.072f*wave,0);
        trinket.Position=P(.025f*wave,.143f+.61f*toss,.608f+.162f*toss);
        trinket.Rotation=P(.4f*wave,0,toss*Tau);
        trinket.Visible=alert==0 && fall==0 && hurt==0;
        tail.Rotation=P(-.3f-.145f*wave-.73f*lean,.488f*wave,0);
        rudder.Rotation=P(.382f+.315f*rise,.449f*Sin(time*.15f-1),0);
        for(int j=0;j<2;j++)
        {
            int s=SignOf(j);
            ears[j].Rotation=P(.33f*plunge,0,-s*(.12f+.104f*rise-.94f*hurt));
            arms[j].Rotation=P(-.844f-.285f*rise-.412f*run*s*Sin(gait),0,s*(.337f+.131f*rise+plunge*.91f));
            feet[j].Position=P(s*.193f,.027f+.161f*Max(0,s*Cos(gait))*run,-.142f*lean+.261f*Sin(gait)*s*run);
            feet[j].Rotation=P(-.72f*lean,s*.23f,0);
        }
    }
}
