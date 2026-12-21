internal sealed partial class Brush
{
    void SecondVolume()
    {
        switch(hero)
        {
            case 4: Standard();break;
            case 5: ShadeWalker();break;
            case 6: Hunter();break;
            case 7: Tinker();break;
        }
    }

    void Spear(int x,int y,int angle)
    {
        At(x,y,1,angle);
        Line("M-82 0 H63",Shadow,6);
        Line("M-82 -1 H63",Metal,3);
        Path("M37 0 L54 -4 L51 -9 L66 -8 L96 0 L65 8 L50 7 L55 4Z",Steel,Metal,1.8);
        Path("M49 1 L95 0 L58 4Z",Deep);
        Path("M29 -4 L34 -2 L28 13 L14 18 L23 6Z",Cloth,Gold,.8);
        Shine(80,0,15);Star(79,-2,7);Pop();
    }
    void Standard()
    {
        if(stance==0)for(int j=0;j<4;j++)Aegis(230+j*36,87-j*7,4);
        if(stance==1)
        {
            for(int j=0;j<21;j++)
            {
                At(276+rng.Next(-21,45),69+rng.Next(-60,67),rng.Next(3,14)*.09,rng.Next(-90,90));
                Path("M0 -14 L15 -18 L9 1 L-3 16Z",Steel,Gold,1);Pop();
            }
            Line("M291 -12 Q241 75 295 167",White,2.4);
        }
        if(stance==2)
        {
            Ring(263,78,43,Gold,2);Ring(263,78,46,White,1);
            At(261,97,.65,-6,true);Costume(true);Locks();Pop();
            Line("M188 78 L274 86",light,5.2);
            Line("M188 78 L274 86",White,1.5);
            Star(259,82,16);
        }
        bool rush=stance==1;
        At(147,114,1,rush?18:2);Mantle();Costume();Helm(true);
        Reach(14,-24,42,-19,false);
        Spear(rush?33:-13,rush?-19:-9,rush?-21:-57);Reach(-16,-23,rush?33:-13,rush?-19:-9,true);Pop();
        if(rush)
        {
            Aegis(205,92,-7);
            Path("M27 94 L198 78 L273 72 L339 51 L288 86 L195 88Z",Blade,"none",0,.85);
            Shine(269,77,34);Star(273,72,16);
        }
        else Aegis(198,88,4);
    }

    void ShadeWalker()
    {
        if(stance==1)
        {
            for(int i=0;i<2;i++)
            {
                At(252+i*63,100-i*19,.8-.19*i,-14,true,.72);
                Mantle();Costume();Locks();
                Brandish(24,-7,-15,true);Reach(-12,-27,24,-7,true);Pop();
                Shine(250+i*63,56-i*14,28);Star(250+i*63,56-i*14,8);
            }
            Line("M52 136 Q193 80 350 38",light,2.5);
        }
        if(stance==2)
        {
            At(271,83);
            Ring(0,0,36,White,2);Ring(0,0,39,light,1.5);
            for(int i=0;i<8;i++)
            {
                At(0,0,1,45*i);
                Path("M-4 -46 L6 -46 L14 -24 L6 -27 L-2 -17 L-16 -23Z",Shade,Gold,1.15);Pop();
            }
            Path("M-25 -14 L0 -22 L22 -11 L19 7 L5 23 L-10 21 L-21 7 L-10 2 L-26 -1Z",Cloth,White,1.5);Pop();
        }
        At(stance==1?124:148,103,1,stance==0?25:9);
        Mantle();Costume();Locks();
        Brandish(48,-23,-39,true);Reach(10,-22,48,-23,false);
        if(stance==2){Brandish(30,-3,14,true);Reach(-10,-24,30,-3,true);}
        else{Brandish(-44,-11,156,true);Reach(-15,-21,-44,-11,true);}
        Pop();
        if(stance==0 || stance==2)
        {
            Path("M59 149 Q247 130 339 -21 Q292 98 144 142Z",Blade,White,1.2,.89);
            Path("M212 -6 Q226 80 331 142 Q267 119 231 63Z",Blade,light,1);
            Shine(250,79,32);Star(248,74,16);
        }
    }
    void Cat(double x,double y,double z,bool rest)
    {
        At(x,y,z);
        Path(rest?"M-6 10 Q-18 25 -15 61 L5 61 L7 18Z M14 13 Q24 44 14 67 L29 65 L21 8Z":
           "M-3 7 Q32 27 66 8 L78 14 L69 20 L24 28 L-3 19Z M5 10 Q12 34 39 40 L43 49 L10 43 L-9 22Z",Shadow,Deep,1);
        Path("M-2 -23 Q-36 -27 -59 -3 L-83 9 Q-66 16 -45 11 L-32 19 L-20 11 L-19 31 L-7 22 L5 36 L11 22 L26 19 L22 9 L32 9 L40 -2 L29 -7 L26 -17 L34 -39 L12 -31 L0 -35 L-19 -54 L-18 -26Z",Steel,Shadow,1.9);
        Path("M-12 -43 L-5 -23 L3 -28Z M20 -27 L29 -34 L23 -19Z",Cloth,Gold,.78);
        Path("M9 -17 L20 -10 L25 -10 L16 -7 L17 -3 L3 -6Z M-15 -18 L7 -10 L-8 -7Z M-19 -8 L4 -3 L-12 3Z M28 -5 L39 -3 L35 2Z",Deep);
        Path("M13 -12 L23 -10 L18 -9Z",Ice);
        Path("M-17 1 L-4 9 L11 4 L17 10 L7 21 L-6 16Z",Metal,Shadow,1.2);
        Line("M9 10 L25 7 L33 8",Shadow,1.2);
        Shine(19,-10,11);Star(20,-10,4);Pop();
    }
    void Hunter()
    {
        if(stance==1)
        {
            for(int j=0;j<5;j++)
            {
                At(185+j*39,115-j*17,.73,-20+j*17);
                Oval(0,0,8,7,Body,White,1.25);
                for(int k=-1;k<=1;k++)Oval(6*k,-11+2*k*k,2.6,4,White);
                Pop();
            }
        }
        if(stance==2)
        {
            Ring(245,125,94,White,2);
            Oval(245,125,91,91,Shade,light,2,.48);
        }
        At(125,99,1,stance==0?20:1);Mantle();Reach(8,-25,41,-29,false);Costume();Locks();
        Spear(10,-6,stance==0?-35:-15);Reach(-14,-24,10,-6,true);Pop();
        if(stance==0)
        {
            Cat(249,76,1.09,false);
            for(int j=0;j<3;j++)
            {
                At(333,66+j*14,1,-17+j*4);
                Path("M-29 5 L4 -3 L16 -1 L-25 7Z",Blade,White,1);Pop();
            }
        }
        else if(stance==1)Cat(251,91,.76,true);
        else{Cat(245,96,1.18,true);Aegis(311,106,-3);}
    }
    void Machine()
    {
        At(235,103);
        Path("M-38 33 L-23 -7 L19 -3 L41 33 H31 L11 18 L15 35 H-22 L-11 13 L-31 34Z",Steel,Shadow,2);
        Path("M-25 -4 L-21 -31 L4 -42 L25 -31 L32 -2 L20 11 L-16 11Z",Cloth,Shadow,2);
        Path("M-28 -29 L-20 -32 L-19 -54 L-10 -52 L-13 -33 L15 -41 L22 -30 L2 -24Z",Metal,Shadow,1.6);
        Path("M11 -32 L44 -42 L53 -26 L15 -7Z",Steel,Deep,1.5);
        Oval(50,-34,6,12,Shadow,Gold,2);Oval(50,-34,3,7,light);
        Ring(-7,-8,13,Metal,5);
        for(int i=0;i<6;i++)
        {
            At(-7,-8,1,i*60);Path("M-2 -16 H3 V-11 H-2Z",Gold);Pop();
        }
        Shine(-7,-8,17);Star(-7,-8,7);
        Pop();
    }

    void Tinker()
    {
        Machine();
        At(128,105,1,stance==1?15:2);Mantle();Reach(11,-27,53,-21,false);Costume();Locks();
        Reach(-17,-25,12,-7,true);
        Path("M1 3 L-2 -10 L28 -24 L38 -10 L35 -3Z",Steel,Shadow,2);
        Oval(33,-13,7,13,Shadow,Gold,2);Oval(35,-13,5,8,Blade);Pop();
        if(stance==0)
        {
            Path("M277 70 L366 15 V66Z",Blade,White,1.5,.87);
            Line("M267 74 L370 36",White,7);Shine(287,68,33);Star(287,70,21);
        }
        if(stance==1)
        {
            for(int j=0;j<3;j++)
            {
                At(275+37*j,110-j*13,.93,-8);
                Path("M-18 40 L-18 -23 L-12 -30 L11 -31 L18 -25 L18 40Z",Shade,Gold,2);
                Path("M-16 -9 L0 -19 L15 -10 L16 -1 L1 -7 L-15 2Z",Metal,Shadow,1.3);
                Pop();
            }
        }
        if(stance==2)
        {
            for(int j=0;j<3;j++)Oval(223,98,73+j*21,23+j*7,"none",light,2-j*.38);
            for(int j=0;j<3;j++)
            {
                At(206+j*57,48+j*16,.65+j*.13);
                Path("M-4 -15 H4 V-4 H15 V4 H4 V15 H-4 V4 H-15 V-4 H-4Z",Gold,White,1.21);
                Shine(0,0,25);Pop();
            }
        }
    }
}
