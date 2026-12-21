internal sealed partial class Brush
{
    void Lynx(double x=50,double y=50,double size=1,double angle=0)
    {
        At(x,y,size,angle);
        Path("M-41 -45 L-12 -26 11 -26 42 -45 31 -6 41 13 27 9 31 22 17 20 0 39 -19 20 -30 23 -26 9 -41 14 -33 -7Z",Body,Deep,3);
        Path("M-7 11 L0 17 10 11 26 19 0 35 -24 20Z",light);
        for(int i=0;i<2;i++)
        {
            At(0,0,1,0,i==1);
            Path("M-38 -37 L-31 -14 -21 -21 M-9 -18 L-4 -5 0 -21 -1 4 -11 -4 -28 -11 -17 -11Z",Shade);
            Path("M-31 -10 L-9 0 -6 9 -19 8Z",Deep);
            Path("M-25 -5 L-12 1 -11 5 -19 4Z",White);Pop();
        }
        Path("M-8 13 L0 10 8 13 0 20Z M-10 21 L0 18 10 21 0 23Z",Deep);
        Star(0,-11,11);Pop();
    }
    void Paw(double x,double y,double size=1,double angle=0)
    {
        At(x,y,size,angle);
        Path("M0 -7 C21 -7 38 25 24 31 Q18 35 0 30 Q-21 34 -24 31 C-38 25 -17 -7 0 -7Z",Blade,Deep,2.4);
        for(int j=0;j<4;j++)
        {
            double sign=j-1.5;
            At(sign*20,System.Math.Abs(sign)*12-31,1,sign*19);
            Oval(0,0,7,12,Blade,Deep,2);Pop();
        }
        Star(-10,14,9);Pop();
    }
    void Eye(double x=50,double y=50,double size=1,double angle=0)
    {
        At(x,y,size,angle);
        Path("M-45 3 Q-3 -42 45 0 Q0 44 -45 3Z",Shade,light,4);
        Oval(0,1,22,25,Body,Deep,2);
        Path("M0 -19 Q13 1 -1 21 Q-14 -1 0 -19Z",Deep);
        Star(6,-6,9);Pop();
    }
    void Fenna(int i)
    {
        switch(i)
        {
            case 0:
                Rush();Leaves(31,40,.75,-120);Leaves(64,68,.71,147);Spear(55,43,.93,43);break;
            case 1:
                Paw(22,77,.53,-8);Paw(53,50,.68,29);Paw(77,16,.47,36);break;
            case 2:
                Shield(51,48,1);Lynx(51,49,.55);
                Orbit(51,71,41,-17);break;
            case 3:
                Rush();Lynx(51,46,.89,2);
                Line("M-4 93 L88 17 M11 113 L102 34 M0 12 L93 87",Deep,6);
                Line("M-4 93 L88 17 M11 113 L102 34 M0 12 L93 87",White,2.7);Star(50,53,14);break;
            case 4:
                At(48,48,1,-29);
                Path("M-47 -7 Q-22 -3 24 -17 L36 -4 23 14 -49 5Z",Metal,Deep,3);
                Path("M-15 -4 L-6 10 8 -13 14 9 26 -6 26 11 -14 10Z",Shade);
                Oval(26,-2,7,16,Shade,Gold,3);
                Line("M35 -14 Q46 0 35 12 M44 -21 Q57 0 44 20",White,4);Pop();
                Paw(61,74,.44,13);break;
            case 5:
                Path("M-10 22 Q19 2 88 17 L87 34 Q66 68 49 75 L62 39 Q24 40 14 66 L8 36Z",Blade,Deep,3);
                Path("M6 80 Q43 66 66 84 L88 51 84 78 106 71 95 92 33 97Z",Metal,Deep,3);
                Star(61,64,16);break;
            case 6:
                Halo(50,50,37,8);Eye(50,47,1.05,-12);Paw(76,76,.48,18);break;
            case 7:
                Rush();Leaves(27,65,.92,74);Leaves(73,51,.88,167);Boot(52,42,.69,22);
                Leaves(33,18,.52,8);Star(63,68,13);break;
            case 8:
                Halo(49,54,37,-12);Lynx(49,55,.98);
                Line("M4 88 L94 71 M5 77 L81 61",White,2.7);break;
            case 9:
                Halo(50,50,46);Shield(49,50,.73);Paw(48,49,.41);Star(53,81,12);break;
        }
    }

    void Gear(double x,double y,double scale=1,double angle=0)
    {
        At(x,y,scale,angle);
        for(int j=0;j<8;j++)
        {
            At(0,0,1,j*45);Path("M-8 -25 L-9 -43 9 -43 8 -22Z",Metal,Deep,3);Pop();
        }
        Oval(0,0,32,32,Metal,Deep,2.5);
        Oval(0,0,23,23,Shade,Gold,2);Ring(0,0,17,light,2.1);
        Star(0,0,13);Pop();
    }
    void Turret(double x,double y,double size=1,double angle=0)
    {
        At(x,y,size,angle);
        Path("M-4 7 L-29 30 -38 28 -34 39 -12 30 1 43 21 41 12 27 34 31 31 23 4 7Z",Shade,Gold,3);
        Gear(-9,-7,.69);
        At(8,-16,1,51);
        Path("M-12 12 V-30 H14 V15Z",Body,Deep,3);
        Path("M-17 -21 V-35 H19 V-20Z M-15 13 V0 H16 V12Z",Metal,Deep,2.7);
        Line("M-12 -26 H16 M-10 5 H14",White,2);
        Pop();Star(29,-35,12);Pop();
    }
    void Tamo(int i)
    {
        switch(i)
        {
            case 0:
                Rush();Gear(23,78,.56);Arrow(56,44,.95,43,false);Shine(69,32,25);Star(74,25,11);break;
            case 1:
                Halo(50,53,39);Turret(48,54,1.04);break;
            case 2:
                Rush();Gear(25,78,.57);Turret(67,37,.74);
                Line("M39 79 Q71 83 92 54 M18 48 Q18 30 48 10",White,3);break;
            case 3:
                Path("M-15 78 L53 38 18 33 44 22 25 -5 70 9 65 -9 88 2 107 49 72 26 -1 94Z",light);
                Turret(40,61,1.1);Shine(73,22,29);Star(73,22,20,19);break;
            case 4:
                Gear(24,78,.7);Rush();Crystal(57,43,.58,40);
                Path("M66 3 L75 21 96 10 85 29 107 44 83 39 79 58 66 34 32 9 67 18Z",light);
                Star(78,28,21);break;
            case 5:
                Halo(66,33,29);Line("M-9 106 L70 29",color,20);
                Line("M-9 106 L70 29 M34 33 L98 33 M66 1 V63",White,4);
                Shine(66,33,26);Star(66,33,12);break;
            case 6:
                Oval(51,78,43,15,Shade,Gold,2.9);Oval(50,78,34,8,"none",Ice,2.3);
                Path("M49 4 L83 36 61 30 71 63 48 49 26 63 37 31 14 39Z",Blade,Deep,2.7);
                Path("M30 78 L50 59 70 78 51 70Z",White);Star(48,72,8);break;
            case 7:
                for(int s=0;s<2;s++)
                {
                    At(50,50,1,0,s==1);
                    Path("M5 32 Q12 11 27 7 Q51 3 19 -38 Q72 -1 29 21Z",Blade);
                    Line("M16 34 Q61 22 47 -8",light,3);Pop();
                }
                Gear(51,55,.6);Star(50,54,10);break;
            case 8:
                Gear(48,56,.82,18);
                for(int n=0;n<3;n++)Line($"M{22+n*22} 43 q11 -14 2 -23 t3 -17",White,4.4);
                break;
            case 9:
                Gear(49,47,.85);Shield(60,58,.68,17);
                Line("M-2 12 L31 50 -1 54",White,6);Shine(31,50,24);Star(30,50,15);break;
        }
    }
}
