internal sealed partial class Brush
{
    void Dash(int row)
    {
        Rush(60,53,24);
        for(int i=0;i<2;i++)
        {
            At(27+i*37,51,.93,-12);
            Path("M-26 -34 L0 -34 26 0 -12 34 -35 34 3 0Z",Blade,Deep,3);
            Line("M-22 -32 H-1 L23 0 -12 31",White,2.4);Pop();
        }
    }

    void Waystone()
    {
        Rock();
        Path("M49 10 L73 39 64 79 37 78 28 37Z",Shade,Gold,3);
        Crystal(50,49,.62);Star(50,47,10);
    }

    void Service(int row,int slot)
    {
        if(row==8){Roads(slot);return;}
        switch(row*3+slot)
        {
            case 0:
                Sword(48,50,1,44);
                Path("M4 86 L63 50 89 59 79 78 22 107Z",Shade,Gold,3.8);
                Shine(51,60);Star(51,60,14);break;
            case 1:
                Wings(51,43);Shield(49,58,.69);
                Path("M-3 93 H80 L72 81 96 87 80 103 83 98 H-5Z",White);break;
            case 2:
                Line("M-2 68 L99 67",Metal,7);
                Line("M28 42 V65 M50 48 V70 M73 39 V65",White,3);
                Chain(50,40,.7,85,5);
                Crystal(12,48,.85);Crystal(88,48,.85);Star(52,68,11);break;
            case 3:
                Oval(50,79,44,13,Shade,light,2.5);
                Oval(50,78,32,8,Body,White,1.8);
                Path("M17 79 Q3 9 50 6 Q96 11 82 79 Q73 87 17 79Z",Shade,sun,2.7);
                Path("M21 79 Q9 15 50 13 Q91 15 79 79 Q50 85 21 79Z",Body,light,3);
                Path("M36 81 L46 54 32 59 58 26 51 51 67 47 56 81Z",Shade);
                Shine(50,41,20);Star(50,42,15);break;
            case 4:
                Halo(51,51,33,-8);
                Path("M43 32 H57 V42 H69 V52 H57 V71 L75 62 68 55 95 39 88 71 82 66 50 91 15 66 9 73 4 41 29 55 22 61 43 71 42 52 28 52 28 42 43 42Z",Metal,Deep,2.7);
                Ring(50,23,11,Deep,12);Ring(50,23,11,Gold,6);Star(50,46,10);break;
            case 5:
                Line("M48 13 V96",Deep,14);Line("M48 13 V96",Gold,7);
                Path("M12 25 L68 20 85 33 67 48 14 54Z M74 53 L20 59 6 76 25 86 76 78Z",Body,Deep,3);
                Line("M21 35 L61 31 M29 69 L66 66",White,3);
                Star(55,17,11);break;
            case 6:
                Wings(50,52,1.07);Eye(51,55,.73);Star(42,47,9);break;
            case 7:
                Path("M-11 65 Q37 75 54 45 T109 17 Q80 19 62 58 T-10 94Z",Blade);
                Star(22,76,15,12);Star(53,53,12,8);Star(80,21,19,17);break;
            case 8:
                for(int i=0;i<3;i++)
                {
                    At(50,26+i*24,1,-17);
                    Path("M-53 0 Q-31 -8 3 -6 C36 -7 33 -21 19 -16 C47 -38 55 -5 19 0 Q-11 4 -53 0Z",Blade);
                    Pop();
                }
                Feather(56,58,.83,33);break;
            case 9:
                Wings(50,54);Path("M40 11 H60 V33 H81 V51 H60 V85 H40 V51 H21 V33 H40Z",Metal,White,2);
                Shine(50,43);Star(50,43,17);break;
            case 10:
                Oval(50,48,31,34,Shade,sun,2);
                Path("M56 12 Q24 49 81 67 Q50 96 19 64 Q4 22 56 12Z",Blade);
                Note(68,40,.82,13);Star(33,38,12);break;
            case 11:
                Wings(50,50);Waystone();Orbit(50,72,48,-4);break;
            case 12:
                Rock();
                Path("M47 13 L94 79 8 79Z",Metal,Deep,3);
                Path("M47 22 L77 78 H31Z",Shade);
                Line("M35 10 L82 84 M60 10 L11 84",White,3.8);Flag(30,31,.46);break;
            case 13:
                Halo(51,51,43);
                Shield(48,50,.92,-9);Leaves(68,67,.77,-17);break;
            case 14:
                Halo(50,53,44,7);Flag(41,54,.96,2);
                Path("M69 63 L28 59 44 45 4 61 39 84 32 72 69 77Z",Blade,Deep,2);break;
            case 15:
                Grin(47,45,.85);
                Path("M-14 40 Q21 77 105 27 Q78 71 26 70 L-4 84 M0 91 Q42 60 105 68 L93 87 52 81 7 100Z",Blade);
                Star(77,47,9);break;
            case 16:
                Halo();Eye(49,50,.91,-18);Crystal(49,50,.42,19,true);break;
            case 17:
                Grin(54,48,.95,14);Note(26,60,.75,-29);Star(84,26,10);break;
            case 18:
                Paw(49,43,.71,-10);
                Ring(43,43,31,Deep,10);Ring(43,43,31,Gold,5);
                Line("M66 64 L96 95",Deep,14);Line("M66 64 L96 95",Gold,9);
                Star(22,17,9);break;
            case 19:
                Lynx(34,58,.65,-18);Note(71,37,.8,17);Star(55,19,8);break;
            case 20:
                Leaves(50,32,1.45,0);Eye(50,62,.91,4);Star(71,20,11);break;
            case 21:
                Ring(46,45,29,Gold,6);
                Oval(47,64,32,24,Metal,Deep,3);Oval(46,42,31,11,Shade,light,3);
                Line("M20 78 L72 92 M78 81 L27 95",White,4);
                Leaves(54,35,.69);Shine(37,34,18);break;
            case 22:
                Gear(33,64,.77,17);
                At(48,51,1,43);
                Path("M-8 49 V-10 C-32 -19 -22 -44 -10 -46 V-28 L0 -20 11 -28 10 -46 Q36 -29 10 -9 L8 49Z",Metal,Deep,3.2);
                Line("M-3 38 V-10",White,2.7);Pop();Star(54,45,11);break;
            case 23:
                Wings(49,36,.94,0);Gear(50,56,.79);Eye(50,53,.71);break;
        }
    }
}
