internal sealed partial class Brush
{
    void Arrow(double x=50,double y=50,double scale=1,double angle=47,bool fletch=true)
    {
        At(x,y,scale,angle);
        Line("M0 56 L0 -27",Deep,11);
        Line("M0 54 L0 -27",Gold,6);
        Line("M-1.6 45 L-1.6 -18",White,2);
        if(fletch)
        {
            Path("M0 32 L-12 21 -10 46 0 58 13 43 12 20Z",Body,Deep,2);
            Line("M-11 20 L0 33 12 20 M-11 34 L0 45 12 33 M0 32 L0 60",White,2.4);
        }
        Path("M0 -54 L21 -9 1 -19 -20 -10Z",Body,Deep,3);
        Path("M0 -54 L0 -25 -19 -11Z",White);
        Path("M0 -54 L20 -10 6 -21Z",light);
        Path("M0 -35 L7 -19 0 -7 -7 -19Z",Metal,Gold,1.3);
        Star(0,-18,8);Pop();
    }
    void Feather(double x=50,double y=50,double size=1,double angle=34)
    {
        At(x,y,size,angle);
        Path("M-7 34 Q-25 16 -18 -3 L-11 9 -14 -9 Q-13 -33 17 -49 Q9 -33 17 -14 L13 3 6 8 15 7 Q12 25 -7 34Z",Blade,Deep,2.7);
        Path("M-7 34 Q-19 8 8 -34 L17 -49 Q-9 -29 -14 -13 L-9 12 -18 -3 Q-19 26 -7 34Z",White);
        Path("M-12 50 L-3 -7 11 -39 -2 14 -6 46Z",Metal);
        Line("M-8 43 Q-6 7 11 -40",Gold,2);Pop();
    }
    void Leaves(double x,double y,double size=1,double angle=0)
    {
        At(x,y,size,angle);
        Path("M-18 17 Q-34 -11 24 -19 Q30 16 -18 17Z",Blade,Deep,2.4);
        Path("M-26 24 Q0 -3 23 -18 Q-6 -5 -26 24",White);
        Path("M-12 12 L-12 -7 -5 5 17 2 0 11Z",Shade);Pop();
    }
    void Liora(int i)
    {
        switch(i)
        {
            case 0:
                Rush();
                Path("M-6 11 Q9 46 40 56 L48 64 Q69 80 77 113 L82 79 Q49 40 19 32Z",Metal,Deep,3);
                Path("M4 13 Q24 49 69 67 Q23 35 4 13",White);
                Arrow(51,48,1.05);Star(80,21,11);break;
            case 1:
                Oval(50,65,41,20,Shade,Gold,5);Oval(50,66,34,13,"none",White,2);
                Path("M9 67 C3 23 71 24 72 49 S34 80 36 42 Q41 9 86 13 Q49 4 32 31 C11 80 80 94 82 48 C82 6 -8 19 9 67Z",Body,Deep,2);
                Line("M8 67 C4 23 71 25 72 49 Q72 62 56 65",light,3);
                Leaves(68,18,.64);Leaves(86,32,.5,34);Star(51,61,11);break;
            case 2:
                Path("M-9 65 Q19 -4 67 21 Q28 13 0 88 M1 89 Q24 38 65 37 Q28 54 12 102Z",light);
                Feather(61,52,1.11,16);Star(69,18,14);break;
            case 3:
                At(50,50,1,39);
                for(int s=0;s<2;s++)
                {
                    At(0,0,1,0,s==1);
                    Path("M7 39 L19 -11 52 -36 32 -2 47 -8 20 24 30 18Z",Blade,Deep,2);
                    Line("M9 21 L47 -28 M16 27 L38 -3",White,2.7);Pop();
                }
                Arrow(0,-1,1.05,0,false);Shine(0,-32,23);Star(0,-34,14);Pop();break;
            case 4:
                Flag(48,45,1.02,16);
                Path("M-12 55 Q18 57 41 67 Q66 76 90 60 C54 102 23 58 -12 66 M-3 72 Q24 61 48 81 L86 81 Q67 102 31 83Z",Blade);
                Star(74,33,10);break;
            case 5:
                Halo(66,33,27,17);Rush();Arrow(49,51,.88,46,false);
                Line("M4 91 L67 34",White,2);Star(68,32,14);break;
            case 6:
                Halo(47,58,34);
                Path("M25 92 Q44 67 34 47 C27 36 33 13 50 14 C67 13 76 31 65 49 Q60 68 86 89 Q70 97 55 88 L48 95Z",Shade,light,2.3);
                Path("M36 37 Q49 24 65 35 L58 42 48 41 39 44Z",Deep);
                Line("M38 35 L46 38 M53 38 L62 34",White,3);
                Feather(68,40,.69,22);break;
            case 7:
                for(int n=-2;n<=2;n++)
                {
                    At(50,91,1,n*28);
                    Arrow(0,-39,n==0?.79:.67,0,false);Pop();
                }
                Shine(50,88,22);Star(50,84,11);break;
            case 8:
                Arrow(44,23,.71,85,false);
                Path("M1 88 L80 47 77 57 29 85 64 77 36 90 -4 98Z",light);
                Feather(60,64,.81,64);
                Line("M9 92 H99 M41 86 H87",Gold,2);Star(70,84,9);break;
            case 9:
                Path("M-3 5 Q87 6 86 79 L78 61 Q64 23 7 22 L24 15 M67 3 L98 9 89 40Z",Gold);
                Rush();Arrow(43,54,.96,44);
                Line("M62 7 L89 33 M55 14 L84 43",White,4);
                Shine(73,24);Star(73,24,17,45);break;
        }
    }
}
