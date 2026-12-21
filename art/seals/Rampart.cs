internal sealed partial class Brush
{
    void Spear(double x=50,double y=50,double size=1,double angle=42)
    {
        At(x,y,size,angle);
        Line("M0 -4 V94",Deep,13);Line("M0 -8 V93",Gold,7);
        Line("M3 9 V88","#ac522a",3);
        Path("M0 -56 L19 -17 13 0 0 -7 -12 0 -18 -17Z",Blade,Deep,3);
        Path("M0 -56 L-17 -17 -11 -12 0 -27Z",White);
        Path("M0 -54 L11 -17 0 -25Z",Metal);
        Path("M0 -37 L9 -13 0 9 -9 -12Z",Shade,Gold,2);
        Path("M0 -23 L4 -11 0 -2 -5 -11Z",White);
        Path("M-13 12 L13 12 9 19 -10 19Z",Metal,Deep,2);Star(4,12,8);Pop();
    }
    void Boot(double x=50,double y=50,double s=1,double angle=0)
    {
        At(x,y,s,angle);
        Path("M-37 -42 L5 -42 10 -8 19 2 Q42 3 42 21 L27 30 -28 30 -27 13 -20 2Z",Shade,Deep,3);
        Path("M-36 -41 L4 -42 3 -30 -27 -22Z M-25 -18 L5 -25 6 -12 -20 -6Z M-18 0 L6 -8 16 4 0 24 -25 20Z",Blade);
        Path("M23 7 Q37 5 41 18 L28 23 10 23Z M-25 -35 L-13 -2 -21 -7Z",Metal);
        Line("M-26 24 L28 27 42 21",White,3);
        Star(-9,6,9);Pop();
    }

    void Orren(int i)
    {
        switch(i)
        {
            case 0:
                Rush();Spear();
                Path("M5 46 L33 17 74 9 49 17 41 28 40 22 M75 50 L97 26 81 66 66 78Z",light);
                Star(74,21,10);break;
            case 1:
                Path("M4 23 L29 37 74 64 101 74 92 32 102 18 105 85 5 93Z",Body);
                Shield(53,50,1,16);Star(22,16,15);break;
            case 2:
                Rush(40,40,19);Spear(55,41,.86,68);
                Shield(49,62,.76,22);
                Line("M1 88 L38 82 24 92 L57 93 M5 60 L22 55",White,3);break;
            case 3:
                for(int s=0;s<5;s++)
                {
                    At(50,91,1,(s-2)*25);
                    Flag(13,-52,.49,0);Pop();
                }
                Shield(50,64,.77);Shine(50,75,27);break;
            case 4:
                Halo(52,52,36);
                Spear(50,33,.88,180);Rock(50,85);
                Shine(51,73,28);Star(50,73,16);break;
            case 5:
                Rush(40,51,25);Shield(40,49,.92,-16);
                Path("M98 11 L83 44 108 42 84 54 88 82 56 41Z",Blade);
                Shine(62,43,19);Star(62,43,16);break;
            case 6:
                Boot(43,54,1,-29);
                Path("M69 51 L91 17 85 48 109 40 75 78 81 58Z",light);
                Star(77,47,14,24);break;
            case 7:
                Rush();Chain(26,79,.62,41,3);Spear(53,43,.93,55);Orbit(50,57,38,61);break;
            case 8:
                Path("M-1 48 L65 37 105 80 61 74 28 103 -8 89Z",Blade);
                Boot(35,64,.69,28);Shield(63,39,.75,-8);Star(60,66,8);break;
            case 9:
                LinkBurst();break;
        }
    }

    void Grin(double x=50,double y=48,double scale=1,double angle=0)
    {
        At(x,y,scale,angle);
        Path("M-43 34 L-28 -20 Q-24 -38 3 -47 Q29 -38 31 -16 L42 34 8 26 -18 27Z",Body,Deep,3);
        Path("M-25 -9 Q-1 -27 25 -11 L20 25 0 42 -26 22Z",Deep);
        Path("M-25 12 L2 0 23 11 19 24 0 39Z",Shade);
        Path("M-23 -7 L-4 0 -12 4 -19 0 M22 -7 L4 0 12 4 20 0Z",White);
        Path("M-29 -2 Q-25 -25 3 -44 L-11 -24 9 -27Z",light);
        Line("M-34 25 L-27 -12 -4 -36 M24 -18 L35 21",color,3);Pop();
    }
    void Sickle(double x,double y,double size,double angle)
    {
        At(x,y,size,angle);
        Path("M-33 33 C-4 40 47 -7 0 -48 Q65 -21 29 28 L9 42 -36 43Z",Blade,Deep,3);
        Path("M0 -48 C50 -29 51 9 12 38 Q61 18 42 -20Z",White);
        Line("M-23 23 L-5 50",Deep,11);
        Line("M-23 23 L-5 50",Gold,5);
        Star(-17,31,9);Pop();
    }
    void Nyra(int i)
    {
        switch(i)
        {
            case 0:
                Sickle(53,51,1,-9);Sickle(47,49,1,171);Star(43,47,15,12);break;
            case 1:
                Halo(48,41,38,9);Grin(50,47,.87);
                Orbit(53,75,51,13);break;
            case 2:
                Rush();Grin(30,61,.64,-15);Grin(65,35,.68,5);
                Path("M17 7 Q67 34 93 73 L68 39 85 47 76 16 34 36Z",Blade,Deep,2);
                Line("M17 90 L61 84 45 93",White,2);break;
            case 3:
                Halo(50,45,38);
                Oval(50,45,31,31,Shade,light,2);
                Path("M76 16 Q15 54 88 97 L43 79 10 101 Q67 47 6 39 L37 47Z",Blade,Deep,2);
                Path("M50 66 L28 35 48 47 80 3Z",White);Star(50,58,14);break;
            case 4:
                Grin(48,48,.65);Sickle(46,45,1.08,38);Shine(81,19,21);break;
            case 5:
                Path("M48 4 Q61 20 73 43 C104 98 6 109 17 56 Q25 35 48 4Z",Body,Deep,3);
                Path("M47 13 Q22 49 23 61 L30 47 31 66 36 39Z",light);
                Line("M12 85 L85 18 M52 83 L78 54",Deep,10);
                Line("M12 85 L85 18 M52 83 L78 54",White,3);Star(53,48,13);break;
            case 6:
                for(int j=0;j<3;j++)
                {
                    At(50,32+j*18,.97,-14);
                    Path("M-74 -11 Q-43 10 -14 -5 T51 -7 Q21 -4 5 9 T-74 -11Z",j==1?Blade:Body,Deep,2.1);
                    Line("M-39 6 Q-25 -1 -9 -6 T26 -14",j==1?White:light,j==1?4:2);
                    Pop();
                }
                Star(22,70,10);Star(72,29,6);break;
            case 7:
                Rush();Boot(33,58,.68,26);Boot(67,38,.68,-16);
                Line("M8 83 L41 89 M57 36 L6 49",White,3);break;
            case 8:
                Halo(31,67,28);Sword(54,44,.95,-136);
                Shine(31,67,26);Star(31,66,17);break;
            case 9:
                Crystal(19,61,.58,-9);Crystal(81,43,.58,9);
                Line("M15 61 L83 43 M18 83 L80 19",Deep,7);
                Line("M15 61 L83 43 M18 83 L80 19",White,2.7);Star(50,52,12);break;
        }
    }
}
