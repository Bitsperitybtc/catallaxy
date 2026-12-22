using static System.Math;

// Nyra's tree in the order of the Art enum. Every picture answers one
// question at 40 px: what does the blade do to the ground.
internal sealed partial class Brush
{
    void Moon(double x=50,double y=50,double r=36,double angle=0)
    {
        Shine(x,y,r*1.5,.55);
        At(x,y,r/36,angle);
        Oval(0,0,36,36,"#fff2c4",Deep,2.4);
        Path("M-36 0 A36 36 0 0 0 36 0 Q20 25 -4 23 T-36 0Z","#e8b86e","none",0,.55);
        Oval(-12,-12,7,6,"#f0cf8d");Oval(13,3,9,7,"#f0cf8d");Oval(-6,16,5,4,"#e4bb76");Oval(16,-18,4,3.4,"#f0cf8d");
        Path("M-31 -18 A36 36 0 0 1 18 -31 Q-8 -32 -31 -18Z",White);
        Pop();
    }
    // A cut that stays: hot core, wide glow, cross stitches.
    void Naht(double x1,double y1,double x2,double y2,double w=1,int stitches=5)
    {
        double dx=x2-x1,dy=y2-y1,l=Sqrt(dx*dx+dy*dy),nx=-dy/l,ny=dx/l;
        string way=$"M{x1:0.#} {y1:0.#} L{x2:0.#} {y2:0.#}";
        Line(way,Deep,15*w,.75);Line(way,color,11*w,.75);Line(way,light,6*w);
        for(int i=1;i<=stitches;i++)
        {
            double t=i/(stitches+1.0),cx=x1+dx*t,cy=y1+dy*t,h=8*w,s=3.2*w;
            string tie=$"M{cx+nx*h-dx/l*s:0.#} {cy+ny*h-dy/l*s:0.#} L{cx-nx*h+dx/l*s:0.#} {cy-ny*h+dy/l*s:0.#}";
            Line(tie,Deep,5.4*w);Line(tie,sun,2.7*w);
        }
        Line(way,White,2.5*w);
    }
    // Curved twin blade, tip up.
    void Fang(double x,double y,double size=1,double angle=0,bool flip=false)
    {
        At(x,y,size,angle,flip);
        Path("M-9 24 C-17 -8 -7 -36 21 -58 C18 -30 21 -2 7 26Z",Blade,Deep,3.4);
        Path("M21 -58 C-4 -34 -10 -7 -4 22 L-9 24 C-17 -8 -7 -36 21 -58Z",White);
        Path("M15 -39 C7 -22 7 -2 3 17",Shade,Deep,1.4);
        Path("M-19 22 Q-3 32 17 22 L20 29 Q0 41 -22 30Z",Metal,Deep,2.6);
        Path("M-8 34 L7 34 4 57 -5 57Z",Shade,Deep,2.6);
        Line("M-7 40 L5 38 M-6 47 L5 45",sun,2.6);
        Oval(-1,60,4.6,4.6,Metal,Deep,2);
        Pop();
    }
    void Cat(double x,double y,double s=1,double angle=0,bool shade=false)
    {
        At(x,y,s,angle);
        Path("M-34 8 L-38 -40 -15 -26 Q0 -32 15 -26 L38 -40 34 8 Q30 38 0 41 Q-30 38 -34 8Z",shade?Body:Shade,Deep,3.4);
        Path("M-32 -29 L-28 -10 -19 -21Z M32 -29 L28 -10 19 -21Z",shade?light:color);
        Path("M-34 8 Q-30 -20 0 -25 Q30 -20 34 8 L22 0 13 7 4 -6 -8 8 -18 -2Z",shade?second:Body);
        Path("M-24 12 Q-15 1 -5 14 Q-15 21 -24 12Z M24 12 Q15 1 5 14 Q15 21 24 12Z",shade?White:sun,Deep,1.6);
        Line("M-14 8 V18 M14 8 V18",Deep,3);
        Path("M-30 23 Q0 34 30 23 Q24 42 0 44 Q-24 42 -30 23Z",shade?night:color,Deep,2);
        Line("M-34 -34 L-20 -25 M-25 -16 Q-12 -25 5 -25",White,2);
        Pop();
    }
    void Burst(double x,double y,double r)
    {
        Shine(x,y,r*1.5);
        At(x,y,r/20);
        for(int i=0;i<8;i++){At(0,0,i%2==0?1:.62,i*45);Path("M0 -28 L4 -6 0 0 -4 -6Z",i%2==0?White:sun);Pop();}
        Pop();
        Star(x,y,r*.62);
    }

    // Her silhouette, hooded, blades low.
    void Figure(double x,double y,double s,string fill,string edge,double alpha=1)
    {
        At(x,y,s,0,false,alpha);
        Path("M-24 50 Q-26 10 -10 -4 Q-17 -32 0 -40 Q17 -32 10 -4 Q26 10 24 50 L10 40 0 52 -10 40Z",fill,edge,3);
        Path("M-7 -22 L-1 -19 -6 -17Z M7 -22 L1 -19 6 -17Z",edge);
        Pop();
    }
    void Gash(double x1,double y1,double x2,double y2,double w=1)
    {
        double mx=(x1+x2)/2,my=(y1+y2)/2,dx=(x2-x1),dy=(y2-y1),l=Sqrt(dx*dx+dy*dy),nx=-dy/l*7*w,ny=dx/l*7*w;
        Path($"M{x1} {y1} L{mx+nx:0.#} {my+ny:0.#} {x2} {y2} {mx-nx:0.#} {my-ny:0.#}Z","#c4122c","#22040a",2.4);
        Line($"M{x1} {y1} L{x2} {y2}","#ffd9d2",1.8*w);
    }
    void Nyra(int i)
    {
        const string ice="#cfe0ff",steelBlue="#5f7fb8";
        switch(i)
        {
            case 0: // the ricochet
                Path("M66 -6 L106 -6 106 106 78 106 72 60Z","#141c2e",Deep,3);Line("M66 -6 L72 60 78 106",ice,2.4);
                Line("M-4 88 L70 46 L6 4",Deep,13);Line("M-4 88 L70 46 L6 4",steelBlue,8);Line("M-4 88 L70 46 L6 4",White,2.6);
                Star(70,46,17);Fang(32,38,.78,-56);break;
            case 1: // two places at once
                Figure(28,60,.86,"#0b1120",steelBlue);Figure(72,56,.96,ice,Deep);
                Line("M20 16 Q50 -10 80 14",Deep,9);Line("M20 16 Q50 -10 80 14",White,3.6);Path("M90 20 L70 17 83 3Z",White,Deep,2);
                Line("M6 92 L44 74 M56 96 L96 70",steelBlue,3,.8);break;
            case 2: // the thread to the wall
                Path("M74 -6 H106 V106 H82 L68 56Z","#141c2e",Deep,3);Line("M74 -6 L68 56 82 106",ice,2.4);
                Line("M-6 104 Q30 74 66 34",Deep,9);Line("M-6 104 Q30 74 66 34",White,3);
                for(int k=0;k<4;k++)Oval(6+k*16,92-k*15,2.6,2.6,steelBlue,Deep,1);
                At(66,34,1.15,40);Path("M-5 18 L-6 -10 Q-4 -26 10 -30 Q24 -30 24 -14 Q18 -20 11 -17 Q6 -14 7 -4 L6 18Z",Blade,Deep,3);Path("M-6 -6 Q-22 -8 -24 8 Q-15 0 -5 6Z",Blade,Deep,3);Pop();
                Star(72,22,13);break;
            case 3:
                Moon(50,46,38);Gash(4,96,98,2,1.5);Gash(8,6,94,94,1.1);break;
            case 4:
                for(int k=0;k<5;k++)
                {
                    At(50,54,1-.13*k,k*68-30);
                    Path("M-46 6 A46 46 0 0 1 32 -33 A54 54 0 0 0 -46 6Z",k%2==0?Blade:"#22304e",Deep,2);
                    Pop();
                }
                Fang(37,40,.6,28);Fang(63,66,.6,208);break;
            case 5: // there and not there
                Moon(68,32,22);Figure(48,60,1.02,"#0b1120",ice,.9);
                Path("M-6 74 Q20 56 48 74 T106 68 V106 H-6Z","#26334f","none",0,.95);Line("M-4 74 Q22 56 48 74 T104 66",ice,2.4);
                Line("M-4 88 Q24 74 52 88 T104 82",steelBlue,2.4,.8);break;
            case 6: // night under a bell
                Path("M4 82 A46 58 0 0 1 96 82Z","#05070f",ice,3.4);Path("M14 78 A36 46 0 0 1 58 27 Q30 44 26 80Z","#1b2743");
                Oval(50,82,46,10,"#0b1120",steelBlue,3);
                Path("M33 62 L45 66 36 71Z M67 62 L55 66 64 71Z","#e2404e");
                for(int k=0;k<5;k++)Star(16+k*17,12+k%2*9,4.5);break;
            case 7: // steel on steel
                Fang(34,60,.92,38);At(70,42);Path("M-44 -30 L36 18 30 26 -48 -20Z","#8a94a8",Deep,3);Path("M-44 -30 L36 18 33 21Z",White);Pop();
                Burst(50,42,17);Path("M88 60 A40 40 0 0 1 52 96","none",ice,4,.9);Path("M42 96 L56 88 57 103Z",ice,Deep,2);break;
            case 8: // a hand on somebody's shield
                Path("M52 10 Q74 18 92 12 Q96 54 70 80 Q50 60 52 10Z",Metal,Deep,3.4);Path("M60 20 Q73 25 85 21 Q86 48 70 67 Q60 50 60 20Z","#5d2a34");
                Path("M-6 104 L20 62 Q16 44 28 44 L36 56 38 34 Q46 28 48 38 L49 54 54 32 Q63 28 63 40 L60 57 68 44 Q77 44 73 55 L62 78 Q50 96 24 106Z","#141c2e",ice,3);
                Line("M30 8 L46 16 M20 22 L38 28",White,3,.8);break;
            case 9: // dripping steel
                Fang(52,42,1.02,30);
                foreach(var (x,y,q) in new[]{(28.0,62.0,.44),(44.0,84.0,.52),(70.0,78.0,.36)})
                {
                    At(x,y,q);Path("M0 -34 C6 -16 20 -4 20 12 A20 20 0 0 1 -20 12 C-20 -4 -6 -16 0 -34Z","#5fbf3a",Deep,5);Oval(-6,10,5,9,"#e6ffb0");Pop();
                }
                Path("M76 6 C64 24 52 44 46 66 C56 44 68 28 82 14Z","#8be05a","none",0,.8);break;
            case 10:
                for(int k=0;k<3;k++)
                {
                    double x=20+k*29,r=11+k*4,y=62-k*12;
                    Shine(x,y,r*1.5,.3+.2*k);Oval(x,y,r,r,k==2?"#fff2c4":"#dfe9ff",Deep,2.4);
                    if(k<2)Oval(x+r*(k==0?.55:.95),y-r*.12,r*.98,r*.98,"#0d1424");
                }
                Gash(60,70,98,6,.9);break;
            case 11:
                Fang(45,56,1.18,26);Gash(8,94,92,60,.7);Star(78,12,14);break;
            case 12:
                for(int k=0;k<6;k++)
                {
                    double q=k*PI/3-PI/2,x=50+36*Cos(q),y=50+36*Sin(q);
                    Path($"M{x} {y-12} Q{x+11} {y+2} {x} {y+10} Q{x-11} {y+2} {x} {y-12}Z",ice,Deep,2.2);
                    Oval(x,y+3,3.2,3.6,"#c4122c");
                }
                Fang(49,54,.72,22);break;
            case 13:
                for(int k=0;k<3;k++)
                {
                    At(18+k*26,82-k*24,.62+k*.16,28);
                    Path("M-16 22 L-20 -8 -8 -22 2 -10 14 -14 20 8 26 20 24 27 -14 28Z",k==2?Blade:"#22304e",Deep,3);
                    Line("M-14 22 H22",k==2?"#c4122c":steelBlue,3.4);Pop();
                }
                Path("M4 52 Q18 28 44 14 M-2 34 Q10 14 30 4","none",ice,3,.75);break;
        }
    }
}
