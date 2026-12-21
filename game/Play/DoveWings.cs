using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    static Color Back(int n)=>Feather(n switch {0=>"deceb8",1=>"7589a9",2=>"c9cedd",_=>"baa28f"});
    static Color Down(int n)=>Feather(n is 0 or 2?"fff6dd":"dee0e7");
    internal void Pigeon(Node3D body,Node3D neck,Node3D legs,Node3D tail,Node3D folded,ShaderMaterial surface,int n)
    {
        Color grey=Back(n),chest=Down(n),slaty=Feather("41465c"),violet=Feather("61649f"),
            mint=Feather("488e8f"),pink=Feather("d37159"),rust=Feather("932e2e");
        var breast=new Geometry();var head=new Geometry();var foot=new Geometry();
        var rest=new Geometry();var spread=new Geometry();
        breast.Ball(P(0,.222f,.017f),P(.171f,.163f,.236f),chest,9,7);
        breast.Ball(P(0,.266f,-.062f),P(.151f,.149f,.218f),grey,9,6);
        breast.Ball(P(0,.294f,.124f),P(.146f,.134f,.161f),n==0?chest:violet,10,6);
        breast.Build(body).MaterialOverride=surface;
        head.Pole(P(0,.053f,.031f),P(0,.209f,.088f),.14f,.104f,n==0?grey:mint,9);
        head.Pole(P(0,.095f,.042f),P(0,.148f,.061f),.133f,.122f,n==0?chest:slaty,9);
        var brow=P(0,.239f,.103f);
        head.Ball(brow,P(.122f,.132f,.125f),n==0?chest:n==1?slaty:grey,10,6);
        head.Pole(brow+P(0,-.013f,.083f),brow+P(0,-.055f,.218f),.051f,.009f,Feather("a36952"),6);
        head.Ball(brow+P(0,.006f,.128f),P(.04f,.04f,.037f),silk,6,4);
        for(int s=-1;s<=1;s+=2)
        {
            var eye=brow+P(s*.106f,.016f,.056f);
            head.Ball(eye,P(.026f,.034f,.031f),pink,6,4);
            head.Ball(eye+P(s*.012f,0,0),P(.022f,.027f,.026f),black,6,4);
            head.Ball(eye+P(s*.027f,.008f,.009f),P(.009f,.009f,.009f),silk,5,3);
            // Three front toes, a rear toe and a low hock.
            var toe=P(s*.078f,-.11f,0);
            foot.Pole(P(s*.062f,.042f,.031f),toe,.027f,.019f,rust,5);
            for(int j=-1;j<=1;j++)foot.Pole(toe,toe+P(.045f*j,-.012f,.114f-.026f*Abs(j)),.014f,.007f,pink,5);
            foot.Pole(toe,toe+P(s*.044f,0,-.067f),.018f,.006f,pink,4);
            rest.Ball(P(s*.134f,.249f,-.043f),P(.074f,.112f,.184f),grey,10,5);
            for(int k=0;k<4;k++)
            {
                var a=P(s*.125f,.192f+.042f*k,.037f-k*.048f);
                var b=a+P(-s*.024f,.014f,-.293f);
                rest.Pole(a,b,.061f,.032f,k%2==0?grey:k==1?slaty:chest,6);
            }
            rest.Pole(P(s*.208f,.194f,-.057f),P(s*.177f,.299f,-.118f),.02f,.017f,slaty,5);
        }
        head.Build(neck).MaterialOverride=surface;
        foot.Build(legs).MaterialOverride=surface;
        rest.Build(folded).MaterialOverride=surface;
        for(int i=-3;i<=3;i++)
        {
            var a=P(i*.015f,.046f,-.003f);
            var b=P(i*.044f,.054f,-.283f+.009f*Abs(i));
            spread.Pole(a,b,.042f,.034f,i%2==0?grey:slaty,5);
            spread.Pole(b,b+P(0,.005f,-.049f),.034f,.038f,chest,5);
        }
        spread.Build(tail).MaterialOverride=surface;
    }

    internal void FlightFeathers(Node3D arm,Node3D hand,int s,ShaderMaterial surface,int n)
    {
        var upper=new Geometry();var tips=new Geometry();
        var grey=Back(n);var white=Down(n);var dark=Feather(n==0?"8f7976":"4b516b");
        void Quill(Geometry g1,Vector3 start,Vector3 finish,float w,int j)
        {
            var side=(finish-start).Cross(Vector3.Up).Normalized()*w;
            var mid=start.Lerp(finish,.756f);
            var bar=start.Lerp(finish,.612f);
            Color c=Tint(j%3==0?white:grey,.983f+.081f*Sin(j*3.67f));
            var end=finish+P(0,-.023f,0);
            var lift=P(0,.019f,0);
            foreach(var normal in new[]{Vector3.Up,Vector3.Down})
            {
                g1.Quad(start-side*.71f,start+side*.71f,bar+side,bar-side,c,normal);
                g1.Quad(bar-side,bar+side,mid+side+lift,mid-side+lift,dark,normal);
                g1.Quad(mid-side+lift,mid+side+lift,end+side*.539f,end-side*.539f,c,normal);
                g1.Tri(end-side*.539f,end+side*.539f,end+(mid-start)*.104f,Tint(c,1.094f),normal);
            }
        }
        for(int j=0;j<7;j++)
        {
            var root=P(j*.038f*s,.008f*j,.036f+.006f*j);
            Quill(upper,root,root+P(.065f*s,.016f,-.331f-.026f*Sin(.36f*j)),.044f,j);
        }
        upper.Pole(P(0,0,.03f),P(s*.253f,.04f,.086f),.078f,.057f,white,8);
        for(int j=0;j<9;j++)
        {
            float a=j*.161f;
            var root=P(j*s*.0142f,.004f,.041f-.003f*j);
            Quill(tips,root,root+P(s*(.012f+.381f*Sin(a)),.044f*Sin(a),-.417f*Cos(a)),.057f,j);
        }
        tips.Pole(P(0,.032f,.037f),P(s*.378f,.03f,-.071f),.053f,.013f,white,6);
        upper.Build(arm).MaterialOverride=surface;
        tips.Build(hand).MaterialOverride=surface;
    }
}
