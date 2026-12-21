internal sealed partial class Brush
{
    void Sword(double x,double y,double size=1,double angle=42)
    {
        At(x,y,size,angle);
        Path("M0 -55 L12 -31 9 21 5 26 5 49 -5 49 -5 26 -11 17 -13 -30 Z",Shade,Deep,5);
        Path("M0 -55 L12 -31 9 21 0 27 -11 17 -13 -30Z",Blade,light,2);
        Path("M0 -55 L2 19 -8 19 -10 -29 Z",White);
        Path("M0 -44 L8 -26 6 14 0 20Z",Shade);
        Path("M1 -40 L2 -2 6 -14",light);
        Path("M-29 5 L-12 16 0 13 12 16 28 4 22 21 0 31 -21 22Z",Metal,Deep,3);
        Line("M-28 6 L-19 18 0 23 19 18 26 8",White,2);
        Path("M0 10 L10 20 0 34 -10 20Z",Body,Gold,2);
        Star(0,20,7);
        Line("M-4 35 L5 32 M-4 41 L5 38 M-4 47 L5 44",Gold,3);
        Pop();
    }

    void Shield(double x=50,double y=49,double size=1,double angle=0)
    {
        At(x,y,size,angle);
        Path("M0 -43 C8 -34 26 -31 37 -31 Q39 26 0 45 Q-39 26 -37 -31 Q-17 -32 0 -43Z",Metal,Deep,3);
        Path("M0 -36 Q13 -26 31 -25 Q30 18 0 38 Q-30 20 -31 -25 Q-15 -25 0 -36Z",Shade,White,1.4);
        Path("M0 -31 L25 -21 Q26 10 0 31Z",Body);
        Path("M-26 -21 L-4 -28 -13 -16 -22 5Z",color);
        Path("M-34 -20 L-11 -7 0 -29 10 -7 33 -20 11 4 0 23 -11 4Z",Blade,Deep,2.1);
        Path("M0 -16 L9 -1 0 13 -9 -1Z",Metal);
        Star(0,-2,9);
        Line("M-33 -25 Q-33 10 -8 32 M7 -35 L31 -28",White,2.1);
        Pop();
    }
    void Chain(double x=50,double y=50,double s=1,double a=41,int n=3)
    {
        At(x,y,s,a);
        for(int i=0;i<n;i++)
        {
            At(0,(i-(n-1)*.5)*27,1,0,i%2==0);
            const string rim="M-11 0 L-11 -9 C-11 -24 11 -24 11 -9 L11 9 C11 24 -11 24 -11 9Z";
            Path(rim,Shade,Deep,12);Line(rim,color,6.6);
            Line("M-10 6 L-10 -10 Q-7 -26 8 -16 M11 -8 L11 9 Q10 15 5 18",White,3);
            if(i!=0)
            {
                Line("M0 -22 L0 -5",Deep,10);
                Line("M-1 -22 L-1 -5",Gold,6);
                Line("M-3 -23 L-3 -7",White,2.4);
            }
            Pop();
        }
        Pop();
    }
    void Flag(double x=51,double y=45,double scale=1,double angle=8)
    {
        At(x,y,scale,angle);
        Line("M-20 61 V-29",Deep,10);Line("M-20 61 V-29",Gold,5);
        Path("M-17 -26 Q0 -42 16 -28 T43 -33 L36 -8 44 14 Q27 28 8 15 T-17 21Z",Body,Deep,3);
        Path("M-13 -23 Q0 -35 15 -24 T38 -27 L34 -17 Q23 -12 12 -21 T-13 -14Z",White);
        Path("M17 -26 Q32 -17 42 -29 L32 3 38 13 Q24 18 20 14 Q26 -6 17 -26",Shade);
        Star(3,-5,14,12);
        Path("M-20 -45 L-12 -32 -20 -21 -28 -32Z",Metal,White,2);
        Pop();
    }
    void Rock(double x=50,double y=86,double s=1)
    {
        At(x,y,s);
        Path("M-68 1 L-32 -11 -26 -7 -12 -15 3 -8 18 -13 33 -7 56 -4 68 27 -68 27Z",Shade,light,2);
        Path("M-50 -4 L-32 -11 -22 -8 -33 4 -29 -6 M-21 -10 L-9 -16 4 -9 -8 -7 -12 6 -14 -6 M4 -8 L17 -13 32 -6 13 -7 9 6",light);
        Pop();
    }
    void LinkBurst()
    {
        for(int j=0;j<2;j++)
        {
            At(50,50,1,180*j);
            Chain(-28,27,.91,38,2);
            Path("M-3 10 L-42 -15 -10 -7 -15 -27 4 -7 35 -18 13 9Z",light);
            Pop();
        }
        Shine(50,50,37);Star(50,50,22,20);
    }

    void Kael(int i)
    {
        switch(i)
        {
            case 0:
                Path("M-4 94 Q-13 9 104 8 Q22 22 10 100Z",Red);
                Path("M-2 82 Q11 9 106 8 C-8 12 -3 73 -2 82",White);
                Rush();Sword(48,52,1.04);Shine(85,10,19);Star(85,10,10);
                break;
            case 1:
                Shield(51,48,1.02,-12);
                Path("M-2 78 L27 30 54 22 37 40 -3 88 M34 22 L62 -13 69 -8 49 15Z",White);
                Shine(33,28,32);Star(33,28,17,28);
                break;
            case 2:
                Rush();Chain(39,61,1.03,44,3);
                At(71,28,.98,36);
                Path("M-4 27 L-14 3 -11 -19 0 -27 20 -23 23 -6 12 2 13 -12 1 -12 -3 2 6 24Z",Metal,Deep,3);
                Line("M-9 12 Q-20 -28 6 -24 L16 -21",White,3);Pop();Star(88,16,11);
                break;
            case 3:
                Halo(50,47,45);
                Path("M3 78 L-2 16 27 47 17 -2 41 22 46 -14 61 24 99 -1 81 43 109 22 81 78 47 90Z",Body);
                Path("M24 69 L13 35 33 49 31 16 51 35 69 17 64 46 94 13 77 69 42 95Z",light);
                Sword(50,44,.95,180);
                Path("M50 81 L-3 46 3 63 24 75 4 78 13 93 47 89 83 92 109 76 72 78 105 53Z",Blade);
                Shine(50,78,42);Star(50,78,20);
                break;
            case 4:
                Rush(52,51,24);
                Path("M-9 90 L9 42 Q41 6 67 18 L86 39 61 87 27 100Z",Body,Deep,4);
                Path("M6 48 Q37 5 67 18 L78 32 43 27 20 45 4 73Z",Metal);
                Path("M2 85 L25 51 46 36 73 42 37 49 21 76 8 88 M11 95 L34 66 66 55 42 67 29 91",Blade);
                Path("M72 68 L84 42 76 25 86 31 102 -4 96 41 108 49 88 60 66 101Z",White);Star(85,45,17);
                break;
            case 5:
                Rush(50,44,86);Sword(43,57,.95,27);
                Path("M108 0 L60 42 80 38 99 45 69 49 59 42 96 -2Z",Metal,White,2);
                Path("M65 45 Q91 52 112 94 L86 74 105 78 Q84 60 65 45",color);
                Shine(59,43,33);Star(59,43,20,18);
                break;
            case 6:
                Halo(49,54,39,-24);Flag(52,48,.84,8);
                Path("M-6 69 Q14 88 57 74 L50 59 91 61 74 99 65 86 Q13 108 -6 69Z",Blade,Deep,2);
                Star(24,79,10);break;
            case 7:
                Path("M0 21 L48 54 99 13 73 59 105 50 50 91 -7 46 30 61Z",Metal);
                Shield(50,42,.85);Rock();Star(51,72,17);break;
            case 8:
                Chain(26,24,.87,-39,3);
                Path("M17 86 Q59 73 51 44 L47 25 65 16 C99 68 80 95 17 86Z",Blade,Deep,3);
                Path("M18 86 Q99 91 65 17 C120 65 69 105 18 86",White);
                Path("M47 24 L78 19 66 8 43 9 35 24 48 36Z",Metal,Deep,3);Star(68,78,9);break;
            case 9:
                Halo(50,51,43,19);
                Oval(50,51,30,31,Shade,light,2.5);
                Chain(50,49,.7,-41,3);Chain(50,52,.71,50,3);
                Shine(50,52,22);Star(50,51,13);break;
        }
    }
}
