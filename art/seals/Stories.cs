using static System.Math;
internal sealed partial class Brush
{
    void FirstVolume()
    {
        switch(hero)
        {
            case 0: Iron();break;
            case 1: Stars();break;
            case 2: Wind();break;
            case 3: Song();break;
        }
    }

    void Brandish(double x,double y,double angle,bool knife=false)
    {
        At(x,y,1,angle);
        At(0,0,knife?.72:1);
        Line("M-17 0 H22",Shadow,6);
        Line("M-14 -2 H10",Seam,1.8);
        Path("M-21 0 L-14 -4 L-11 0 L-14 4Z",Metal,Shadow,1);
        if(knife)
        {
            Path("M8 3 Q62 7 104 -25 Q66 22 9 10Z",Steel,Shadow,1.1);
            Path("M12 9 Q58 19 104 -25 Q60 24 11 11Z",White);
        }
        else
        {
            Path("M13 -8 L31 -9 L38 -6 L96 -5 L129 0 L96 5 L36 6 L28 9 L17 8Z",Steel,Deep,1.1);
            Path("M19 -4 L34 -1 L128 0 L35 2Z",Shadow);
            Path("M31 8 L36 5 L96 4 L129 0 L97 6Z",White);
        }
        Path("M12 -3 L7 -19 L15 -14 L19 -7 L29 0 L18 9 L13 16 L7 19 L12 4Z",Metal,Deep,1.2);
        Path("M10 -1 L16 -7 L22 0 L16 6Z",Blade,Gold,1);
        Shine(23,-2,18,.84);Star(27,-5,6);
        Pop();Pop();
    }
    void Aegis(int x,int y,int angle)
    {
        At(x,y,1,angle);
        Oval(0,0,33,67,"url(#air)");
        Path("M-12 -51 Q9 -33 25 -45 C31 2 22 37 -9 63 C-29 34 -30 -4 -28 -44 Q-22 -41 -12 -51Z",Body,White,1.75,.71);
        Path("M-10 -39 L16 -31 L18 0 L-7 43 L-19 6 L-23 -33Z",Shade,Gold,1.4,.94);
        Ring(0,0,14,Gold,2);
        Path("M-5 -31 L2 -9 L19 -4 L3 7 L-6 28 L-8 9 L-24 0 L-8 -8Z",Metal,Shadow,1.4);
        Path("M-10 -1 L-3 -10 L4 0 L-3 9Z",Blade,Gold,1);
        Shine(1,0,22);Star(0,0,12);Pop();
    }
    void Iron()
    {
        if(stance==0)
        {
            At(135,110,1,17);
            Mantle();Reach(8,-25,19,5,false);Costume();Helm();
            Brandish(29,-20,-42);Reach(-16,-23,29,-20,true);Pop();
            Path("M-5 136 Q218 163 339 -21 Q303 92 141 134Z",Blade,"none",0,.71);
            Line("M44 145 Q202 145 320 -10",White,2.1);
            Star(263,48,13,-16);Shine(265,45,36);
        }
        if(stance==1)
        {
            At(147,105,1,-2);Mantle();Reach(10,-22,49,-29,false);Costume();Helm();
            Brandish(9,-3,12);Reach(-15,-24,9,-3,true);Pop();
            Aegis(208,74,-4);
            for(int i=0;i<5;i++)
            {
                At(233+i*5,35+i*14,1,-14+i*4);
                Path("M-5 0 L17 -4 L13 -1 L90 0 L13 2 L17 5Z",Shade,White,.6);
                Shine(-5,0,22);Star(-7,1,7);Pop();
            }
        }
        if(stance==2)
        {
            At(127,106,1,22);Mantle();Reach(8,-24,43,-42,false);Costume();Helm();
            Brandish(-40,-4,184);Reach(-16,-21,-40,-4,true);Pop();
            At(185,80,1,-17);
            for(int i=0;i<11;i++)
            {
                Oval(13*i,0,9,i%2==0?4.7:1.55,"none",Shadow,5.1);
                Oval(13*i,0,9,i%2==0?4.7:1.55,"none",i%2==0?Gold:Ice,2.2);
            }
            Path("M138 0 L125 -16 L148 -6 L169 0 L144 4 L129 13Z",Metal,Shadow,1.4);
            Shine(154,0,32);Star(159,0,15);Pop();
            Line("M115 154 Q314 103 367 122",light,3);
            Line("M61 165 Q286 100 367 128",White,.9);
        }
    }

    void Rune(double x,double y,double size,double tilt)
    {
        At(x,y,size,tilt);
        Shine(0,0,43);
        Ring(0,0,22,White,1.35);
        Path("M0 -28 L14 -3 L10 12 L0 22 L-11 11 L-15 -4Z",Shade,White,1.6);
        Path("M0 -25 L11 -1 L-5 3Z M-3 6 L11 0 L1 20Z",Blade,Gold,.64);
        Line("M-12 -4 L-1 -8 L12 -2 M-9 10 L3 6 L9 10",light,1.4);
        Star(9,-11,6);Pop();
    }
    void Staff(double x,double y,double angle,bool bells=false)
    {
        At(x,y,1,angle);
        Line("M0 69 L0 -53",Shadow,6);Line("M-1 67 L-1 -50",Metal,3.8);
        Path("M0 -22 L6 -36 L0 -34 L-8 -39Z",Metal,Deep,1.3);
        if(bells){Peal(0,-50,1,0);Pop();return;}
        Ring(0,-55,19,Metal,5);
        Ring(0,-55,16,White,1.6);
        Oval(0,-55,24,7,"none",Gold,2.4);
        Path("M-25 -53 L-20 -66 L-16 -57 L0 -37 L17 -56 L23 -68 L23 -50 L4 -32 L-4 -31Z",Metal,Deep,.9);
        Path("M-8 -55 L0 -70 L9 -54 L0 -41Z",Body,White,1.1);Shine(0,-55,24);Star(0,-55,10);
        Pop();
    }
    void Stars()
    {
        if(stance==0)
        {
            At(128,101,1,12);Mantle();Reach(6,-29,55,-32,false);Costume(true);Locks();
            Staff(-27,-9,-18);Reach(-15,-23,-27,-9,true);Pop();
            Path("M367 2 L287 73 L243 83 L267 36 L316 -5Z",Blade,"none",0,.91);
            for(int j=0;j<6;j++)
            {
                At(272+rng.Next(-34,42),61+rng.Next(-15,26),.8,-39);
                Path("M0 0 L127 -4 L11 3Z",White);Pop();
            }
            Rune(264,64,1.33,30);Rune(208,107,.49,9);Rune(328,99,.63,19);
            Line("M190 82 L206 106 L330 99",Ice,1.6);Star(206,106,9);
        }
        if(stance==1)
        {
            At(158,109,1,-5);Mantle();Reach(10,-26,39,-40,false);Costume(true);Locks();
            Staff(25,-1,11);Reach(-13,-23,25,-1,true);Pop();
            for(int j=0;j<5;j++)
            {
                At(163+j*19,113-j*11,1-j*.06);
                Path("M-51 26 Q142 1 98 -34 Q120 -68 170 -49 Q113 -62 115 -26 Q153 16 75 28Z",Body,light,1.45,.78);
                Path("M52 18 Q146 1 107 -37 Q158 0 52 18Z",White);
                Pop();
            }
            Rune(221,76,.75,12);Rune(304,37,.58,15);
            Line("M220 76 L301 36",White,2.7);Star(261,56,8);
        }
        if(stance==2)
        {
            Oval(201,129,130,122,Shade,light,2.2,.36);
            Oval(201,129,125,117,"none",White,.72);
            for(int j=-2;j<3;j++)
            {
                At(201,129,1,j*27);Line("M0 -115 L36 7 M0 -115 L-36 7",light,.7,.5);Pop();
            }
            At(158,96,1,4);Mantle();Reach(9,-26,45,-29,false);Costume(true);Locks();
            Staff(-33,-17,-26);Reach(-16,-22,-33,-17,true);Pop();
            Line("M103 94 L228 50 L308 101",White,2.2);
            Rune(229,52,1.12,-6);Rune(105,92,.53,17);Rune(306,99,.65,-14);
        }
    }
    void Bow(double x,double y,double tilt,double target=95)
    {
        At(x,y,1,tilt);
        Path("M4 -62 Q31 -47 16 -33 L3 -9 L5 3 L29 31 Q42 46 4 65 Q30 40 14 29 L-1 7 L-3 -10 L10 -36 Q17 -46 4 -62Z",Metal,Shadow,1.5);
        Path("M4 -20 L24 -57 L24 -29 L11 -34Z M10 18 L35 27 L33 52 L17 30Z",Blade,Gold,1.3);
        Line("M4 -62 L-54 0 L5 65",White,1.3);
        Line($"M-58 0 H{target}",Shadow,3);
        Line($"M-58 -1 H{target}",light,1.7);
        At(target,0);Path("M-20 0 L-30 -6 L3 0 L-30 6Z",Metal,Deep,1);
        Shine(-5,0,23);Star(-8,0,9);Pop();Pop();
    }
    void Wind()
    {
        if(stance==0)
        {
            At(150,110,1,7);Mantle();Reach(11,-28,61,-42,false);Costume();
            Bow(61,-42,-13,134);Reach(-15,-25,8,-30,true);Locks();Pop();
            Path("M204 77 L355 55 L230 74 L363 78Z",White,"none",0,.74);
            Shine(266,69,34);Star(272,68,10);
        }
        if(stance==1)
        {
            At(139,113,1,13);Mantle();Reach(9,-29,53,-30,false);Costume();Locks();
            Bow(8,3,-47,71);Reach(-14,-24,8,2,true);Pop();
            for(int j=0;j<2;j++)
            {
                int x=215+j*86,y=110-j*38;
                Oval(x,y,46,15,Shade,light,2.1,.89);
                Oval(x,y,40,12,"none",White,1.4);
                At(x,y);
                for(int i=-2;i<=2;i++)
                    Path($"M{i*15-5} 6 l5 -16 l6 13Z",Metal,Deep,.8);
                Path("M0 5 Q-11 -9 -12 -37 L0 -14 L7 -51 L14 -30 L9 -15 L21 -21Z",Body,Gold,1.2);
                Star(0,0,9);Pop();
            }
            Line("M214 103 L302 67",light,4.7);Line("M214 102 L302 66",White,1.49);
        }
        if(stance==2)
        {
            At(141,93,1,19);Mantle();Reach(10,-28,59,-34,false);Costume();
            Bow(59,-34,-10,109);Reach(-14,-24,8,-26,true);Locks();Pop();
            for(int i=-1;i<2;i++)
            {
                At(194,74,1,13+i*19);
                Path("M23 1 L143 -2 L131 -7 L162 0 L125 6 L132 3Z",Blade,White,1);Star(133,0,7);Pop();
            }
            Line("M31 146 Q93 70 135 97 M-4 132 Q84 78 132 92",light,2.65);
        }
    }
    void Peal(double x,double y,double zoom,double tilt)
    {
        At(x,y,zoom,tilt);
        Shine(0,2,43);Oval(0,14,5,5,Metal,Shadow,1);Ring(0,-18,5,Gold,2);
        Path("M0 -16 C17 -13 8 4 19 10 Q0 16 -19 10 C-9 5 -19 -12 0 -16Z",Metal,Deep,1.56);
        Path("M-12 -5 Q-8 -13 2 -12 L-3 -9 L-7 4 L-12 5Z",White);
        Line("M-14 4 Q0 10 14 4",tunics[hero],3);Star(12,-5,9);Pop();
    }
    void Song()
    {
        int n=stance;
        for(int i=0;i<3;i++)
        {
            At(216,79+(n-1)*7,1,-18+i*19);
            Path("M-125 -20 Q-82 -90 23 0 Q103 58 147 -11 Q94 63 21 6 Q-78 -85 -125 -20Z",Rim,light,.8,.82);
            Pop();
        }
        At(155,102,1,stance==0?-5:stance==1?13:7);
        Mantle();Reach(12,-28,n==0?34:49,n==0?-60:-34,false);
        Costume(true);Locks();
        int hand=n==2?-25:n==1?15:-23;
        Staff(hand,-5,n==1?49:-38,true);Reach(-17,-27,hand,-4,true);Pop();
        if(n==0)
        {
            At(254,81,1,-7);
            for(int j=-4;j<=4;j++)
            {
                At(0,0,.83+.27*(j%2),j*27);
                Path("M0 4 Q-27 -19 0 -51 Q26 -23 0 4Z",Rim,White,1.3,.91);
                Line("M0 5 L1 -45",Gold,.95);Pop();
            }
            Shine(0,-3,52);Star(0,-3,22);Pop();
            Peal(198,30,.54,-15);Peal(317,68,.76,26);
        }
        if(n==1)
        {
            for(int i=0;i<4;i++)
            {
                At(244,77,1.29+i*.29,0,false,.9-i*.18);Oval(0,0,15,24,"none",White,1.4);Pop();
            }
            Peal(242,76,1.5,23);Peal(310,31,.77,-17);
            Line("M244 77 L355 31 M248 78 L368 112",White,3);
        }
        if(n==2)
        {
            Path("M16 141 Q236 128 257 52 Q303 30 380 20 Q301 61 282 74 Q276 133 176 146Z",Body,White,.92,.89);
            Peal(233,95,.74,-16);Peal(277,47,1.27,18);Peal(334,20,.43,-10);
            Star(188,129,13);Star(254,93,9);
        }
    }
}
