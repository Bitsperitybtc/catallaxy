internal sealed partial class Brush
{
    void Bell(double x,double y,double size=1,double angle=0)
    {
        At(x,y,size,angle);
        Ring(0,-29,9,Deep,8);Ring(0,-29,9,Gold,5);
        Oval(0,30,10,10,Metal,Deep,2.4);
        Path("M-36 23 Q-21 17 -22 -3 C-22 -35 22 -35 22 -3 Q22 17 36 23 L36 30 Q0 35 -36 30Z",Metal,Deep,3);
        Path("M-23 13 Q-20 1 -21 -7 C-15 -27 13 -25 20 -7 Q21 6 24 10 Q0 4 -23 13Z",Body);
        Path("M-20 13 Q-21 -23 -5 -21 L-12 -13 -14 10Z",White);
        Path("M4 -22 Q16 -5 5 10 L21 10 Q17 1 17 -9Z",Shade);
        Line("M-26 16 Q0 6 26 16 M-34 25 Q0 21 34 25",White,2.7);
        Star(-6,11,10);Pop();
    }
    void Note(double x,double y,double scale=1,double angle=0)
    {
        At(x,y,scale,angle);
        Path("M-1 6 L-1 -33 Q11 -24 24 -25 Q24 -3 8 -4 V20 Q-4 39 -19 28 Q-28 19 -16 10 Q-11 5 -1 6Z",Blade,Deep,3);
        Path("M-1 9 Q-17 8 -18 25 L-9 13 3 12 M4 -26 L21 -20 9 -17Z",White);
        Star(2,-23,8);Pop();
    }
    void Wings(double x,double y,double size=1,double angle=0)
    {
        At(x,y,size,angle);
        for(int i=0;i<2;i++)
        {
            At(0,0,1,0,i==1);
            Path("M5 8 Q15 -15 31 -15 Q46 -18 48 -34 Q59 -14 39 -1 L48 -2 Q45 10 29 11 L35 15 Q29 23 10 17Z",Blade,Deep,2.7);
            Path("M8 13 Q18 -9 36 -11 L48 -28 Q51 -9 29 -6 L40 -6 22 3 36 1 22 9Z",White);
            Pop();
        }
        Pop();
    }
    void Bloom(double x=50,double y=49,double r=1)
    {
        At(x,y,r);
        for(int i=0;i<5;i++)
        {
            At(0,0,1,72*i);
            Path("M0 4 Q-23 -13 -11 -31 L0 -44 9 -34 Q24 -17 0 4Z",Blade,Deep,2.6);
            Path("M0 -1 L-3 -35 Q-21 -12 0 -1",White);
            Path("M0 0 L6 -22 Q10 -7 0 0Z",Red);
            Pop();
        }
        Shine(0,0,27);Star(0,0,18,42);Pop();
    }
    void Sera(int i)
    {
        switch(i)
        {
            case 0:
                At(52,51,1,32);
                Path("M-1 -58 Q37 -9 61 19 Q13 3 0 28 Q-27 2 -61 19 Q-36 2 -1 -58Z",Body,Deep,2);
                Path("M0 -55 Q27 2 65 13 Q23 10 0 -22 Q-28 12 -63 15 Q-27 2 0 -55Z",White);
                Path("M0 -17 Q-13 13 -34 22 L-11 17 0 44 14 16 41 23Z",Blade);
                Shine(0,5,21);Star(0,6,14);Pop();break;
            case 1:
                Oval(50,53,44,40,Shade,Gold,2);Halo(50,51,43,32);
                Bloom(50,49,.92);break;
            case 2:
                Bell(49,44,.96,17);
                Path("M92 37 Q100 91 29 80 L31 66 3 77 25 103 26 90 Q104 101 92 37Z",Blade,Deep,2.7);
                Line("M83 69 Q68 85 31 84",White,2.5);
                Star(27,22,10);break;
            case 3:
                Halo(50,54,44,9);Wings(50,47,1.08);Bell(50,37,.68);
                Bell(26,65,.56,17);Bell(75,65,.56,-17);
                Shine(50,70,23);Star(50,71,16);break;
            case 4:
                Shield(50,51,.93);
                Wings(50,45,.95,-2);
                Oval(50,45,11,15,Body,Deep,2.4);Star(50,45,16);break;
            case 5:
                Rush();Note(48,53,1.25,8);
                Line("M9 49 Q3 9 44 10 M71 72 Q84 67 86 41",light,3);
                Star(28,16,13);break;
            case 6:
                Note(51,48,1.23,-19);
                Line("M-4 59 L39 39 32 59 106 18",Deep,14);
                Line("M-4 59 L39 39 32 59 106 18",light,7);
                Line("M-4 59 L39 39 32 59 106 18",White,3);
                Shine(65,41,20);Star(65,41,12);break;
            case 7:
                Halo(51,54,39,-24);
                Note(31,42,.86,0);Note(65,54,1.04,7);
                Line("M20 78 Q41 73 42 48 M11 75 Q27 73 32 64",White,2.3);break;
            case 8:
                Path("M-5 75 Q31 20 60 17 L44 28 94 13 77 53 73 33 Q30 71 8 99Z",Body,Deep,2.8);
                Line("M3 79 Q49 23 84 19 M55 94 Q99 59 98 43",White,3);
                Note(59,64,.77,25);Star(76,24,12);break;
            case 9:
                for(int s=0;s<2;s++)
                {
                    At(50,50,1,0,s==1);
                    Path("M43 -41 Q33 -17 12 -12 Q33 -6 44 -1 L21 2 Q41 21 43 41 Q30 26 2 11 L-1 -10Z",Body);
                    Path("M49 -37 Q21 0 45 37 Q6 -2 49 -37",White);
                    Line("M53 -29 Q33 -2 51 24",light,2.9);Pop();
                }
                Bell(50,42,.74);Orbit(50,68,34,-8);Star(40,70,12);break;
        }
    }
}
