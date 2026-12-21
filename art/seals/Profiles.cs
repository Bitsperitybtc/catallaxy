using static System.Math;
internal sealed partial class Brush
{
    const string Steel="url(#glint)";

    // Negative x is the back, the waist is the origin. Turn the upper body
    // and both hands independently so the weapon leads each gesture.
    void Mantle()
    {
        At(-8,-27,1,stance==0?-5:stance==1?-17:7);
        Path("M5 -1 C-48 21 -70 -42 -143 -6 C-96 -19 -112 16 -164 29 C-92 35 -117 47 -59 38 C-96 61 -108 56 -136 56 C-83 79 -42 62 -8 42 L3 20Z",Cloth,Deep,2);
        Path("M-12 8 C-54 21 -75 -28 -131 -9 C-78 -33 -52 14 -6 -3 L-27 4Z",capes[hero]);
        Path("M-21 17 Q-83 -7 -92 11 C-63 7 -59 36 -118 30 Q-62 57 -21 17Z",capes[hero],"none",0,.42);
        Line("M-4 14 C-43 19 -50 61 -108 58 M-13 9 C-44 19 -69 -26 -130 -10",Gold,1.25);
        Path("M-2 2 Q-15 17 -71 18 Q-40 24 -4 12Z",Shadow);
        Pop();
        if(hero==2 || hero==6)
        {
            At(-22,-17,1,-29);
            Path("M-8 -21 L8 -26 L6 24 L-8 22Z",Shadow,Seam,2);
            for(int j=-1;j<2;j++)
            {
                At(5*j,0,1,j*7);
                Line("M0 -43 V-18",Gold,1.3);
                Path("M0 -56 L-4 -46 L0 -38 L4 -46Z",Blade,Deep,.65);Pop();
            }
            Pop();
        }
    }

    void Costume(bool gown=false)
    {
        Path("M-14 -1 L-43 11 L-68 56 L-42 47 L-21 22 L-11 20 L12 31 L29 56 L48 57 L32 22 L7 -3Z",Shadow,Deep,1.6);
        Path("M-33 10 L-22 16 L-48 38 L-44 20Z M7 11 L31 22 L36 32 L17 27Z",Steel);
        Line("M-44 25 L-38 17 L-30 20 M16 20 L32 25 L40 37",Gold,1);
        if(gown)
        {
            Path("M-15 -6 Q-21 9 -67 32 L-49 32 L-65 39 L-36 37 L-28 47 L-13 44 L-1 67 L16 31 L28 40 L32 29 L42 31 Q18 6 11 -7Z",Cloth,Metal,2.1);
            Path("M0 -6 L-19 38 L0 60 L12 22 L28 36 L11 -7Z",hero==3?"#ffd494":Steel);
            Line("M-35 22 L-28 38 L-22 31 L-1 58 L14 24 L31 32",Gold,1.8);
        }
        Path("M-12 -37 L9 -36 L20 -23 L13 -9 L15 1 L0 8 L-17 3 L-14 -9 L-22 -24Z",Cloth,Deep,1.8);
        Path("M-12 -31 L16 -31 L20 -20 L7 -13 L-14 -19Z",Steel);
        Path("M-12 -25 L6 -18 L20 -26 L18 -19 L8 -14 L-9 -18Z",Shadow);
        Line("M-13 -21 L8 -14 L19 -20 M-11 -15 L8 -9 L16 -14 M-17 -5 L8 0 L14 -3",Metal,2.3);
        Path("M-1 -8 L7 -6 L10 -1 L5 7 L-4 2Z",Metal,Deep,1.1);
        Path("M1 -4 L6 -3 L5 2 L1 0Z",light);
        if(!gown)
        {
            Path("M-13 1 L0 3 L-13 25 L-22 12 L-36 11Z M9 5 L15 0 L27 23 L16 18 L14 25Z",Cloth,Metal,1.3);
            Line("M-6 7 L-15 18 L-19 8",capes[hero],2.7);
        }
    }
    void Scarf()
    {
        Path("M-18 -38 L-7 -40 L14 -35 L17 -31 L9 -26 L-12 -27 L-19 -31Z",Cloth,Deep,1.3);
        Line("M-16 -37 L6 -32 L15 -34 M-14 -32 L6 -28 L12 -31",capes[hero],2.4);
        Path("M-15 -39 L-10 -34 L-15 -29 L-20 -34Z",Metal);
    }
    void Helm(bool shield=false)
    {
        At(0,-37,1,stance==1?-4:4);
        Path("M-8 -26 C-26 -45 -41 -23 -64 -29 Q-52 -31 -57 -41 Q-67 -36 -76 -44 C-52 -47 -20 -67 0 -33Z",Cloth,Deep,1.5);
        Path("M-72 -44 Q-25 -65 -2 -32 Q-27 -52 -49 -38 Q-44 -44 -36 -46Z",capes[hero]);
        Line("M-51 -49 Q-14 -57 -3 -32",Gold,.95);
        Path("M-7 -38 L4 -37 L7 -30 L-10 -26Z",Metal,Deep,1);
        Path("M-18 -7 L-16 -20 Q-8 -36 9 -27 L15 -20 L16 -10 L11 4 L-5 -2 L-10 3Z",Steel,Deep,2);
        Path("M-12 -18 L-5 -10 L18 -15 L13 -8 L-2 -3Z",Deep);
        Path("M-6 -15 L13 -10 L6 -9 L-4 -10Z",light);
        Line("M-15 -21 L7 -16 L23 -25 L16 -16 L7 -15 L-12 -20",Gold,1.55);
        Path("M-12 -14 L-26 -35 L-7 -22 L12 -17 L3 -16Z",Metal,Shadow,.7);
        Path("M3 -25 L15 -31 L11 -21 L19 -17 L10 -16Z",Metal,Deep,.75);
        Path("M-8 -12 L-15 2 L2 -2 L12 5 L15 -8 L8 -5Z",Armor,Metal,1);
        if(shield)Path("M-8 -11 Q2 -1 15 -7 L11 3 Q-1 3 -8 -11Z",Face,Seam,1);
        else Line("M-1 -7 L2 -2 M3 -7 L5 -1 M8 -6 L10 -1",Gold,1);
        Shine(12,-11,11,.8);Star(13,-11,5);
        Pop();Scarf();
    }
    void Locks()
    {
        string hair=hero is 1 or 5 or 6?"#afc9f6":hero==2?"#f65a17":hero==3?"#643254":"#ec6a23";
        string dark=hero is 1 or 5 or 6?"#48568e":hero==2?"#8b2325":hero==3?"#341a37":"#83352a";
        At(0,-36,1,stance==0?4:stance==1?-7:1);
        Path("M-16 -8 Q-8 -33 12 -22 L14 -13 L18 -8 L15 -7 L14 -1 L9 1 L1 0 L1 6 L-11 2 L-12 -8Z",Face,Shadow,1.4);
        Path("M-13 -3 L-22 -9 L-25 -19 Q-32 -19 -35 -24 L-20 -24 Q-10 -36 8 -28 L14 -25 L13 -22 L21 -15 L15 -17 L17 -10 L9 -16 L1 -12 L8 -18 L1 -17 L-6 -1 L-9 -4 L-16 7Z",dark,Shadow,1.3);
        Path("M-29 -21 Q-10 -23 -4 -28 Q8 -29 17 -18 L12 -20 L14 -16 L7 -21 Q5 -16 -3 -15 L0 -19 Q-5 -15 -10 -10 L-7 -21 Q-19 -9 -27 -14 L-19 -19Z",hair);
        Line("M-22 -22 Q0 -33 9 -24 L15 -20 M-19 -15 L-7 -21 L-10 -15",Gold,.85);
        Path("M-7 -11 L-19 -17 L-12 -6 L-7 -6Z",Face,Shadow,.9);
        Line("M5 -10 L13 -12 M11 -11 L11 -8",Shadow,1.5);
        Oval(10,-9,1.4,1.5,Ice,Deep,.5);
        if(hero==1 || hero==6)
        {
            Path("M-6 -26 Q-23 -37 -43 -21 L-52 -24 Q-49 -20 -46 -19 L-86 -19 Q-61 -14 -51 -16 L-66 -10 Q-36 -14 -26 -19 L-43 -8 Q-22 -9 -8 -20Z",hair,dark,.9);
            Line("M-65 -17 Q-31 -28 -14 -25 M-40 -11 L-17 -21",White,1);
        }
        if(hero==2)
        {
            At(-16,-23,1,-7);
            Path("M4 -2 Q-10 -22 -42 -11 Q-61 -3 -85 -8 Q-74 -1 -48 -4 L-67 4 Q-46 -1 -30 -5 Q-17 -2 -2 6Z",dark,Deep,1.2);
            Path("M-3 -5 Q-24 -20 -45 -8 Q-23 -10 -10 -1 L-21 -10Z",hair);Pop();
            Path("M-10 -21 L-24 -39 L-9 -32 L-5 -22 L8 -15 L19 -26 L14 -16 L9 -13Z",Metal);
            Path("M-13 -24 L-23 -49 L-12 -41 L-8 -27Z",Blade,Gold,.8);
        }
        if(hero==3)
        {
            for(int i=0;i<5;i++)
            {
                At(-22-i*6,-20+i*4,1-i*.061);
                Oval(0,0,9,10,dark,Shadow,1);Line("M-7 -1 Q-6 -8 2 -8",hair,3);
                Line("M-4 6 L6 4",Gold,2);Pop();
            }
            Path("M-18 -27 L-20 -38 L-10 -30 L-6 -42 L1 -31 L11 -39 L10 -27 L20 -32 L14 -21 L1 -17Z",Metal,Seam,.8);
            Path("M-4 -31 L3 -26 L-1 -19 L-8 -24Z",capes[hero],Gold,1);
            Oval(-8,-6,2,5,Gold);Star(-7,-3,4);
        }
        if(hero==1)
        {
            Ring(-18,-16,19,Metal,2.8);
            Path("M-18 -39 L-13 -34 L-18 -29 L-23 -34Z",Ice,Gold,.9);
            Star(-18,-34,6);
        }
        if(hero==5 || hero==6)
        {
            Path("M-14 -26 L-21 -48 L-5 -37 L-2 -30 L6 -43 L11 -25Z",Shadow,Metal,1);
            Path("M-12 -28 L-17 -41 L-7 -35Z",capes[hero]);
            if(hero==6)Path("M-12 -27 L-19 -43 L-6 -34 L4 -42 L3 -26 L-4 -19Z",White,Gold,1);
            else Path("M-8 -4 L15 -9 L13 -2 L1 1 L-11 2Z",Cloth,Deep,1);
        }
        if(hero==7)
        {
            Path("M-22 -18 L-22 -27 Q-12 -37 5 -33 L16 -26 L18 -19 L2 -17Z",Cloth,Deep,1);
            Line("M-19 -26 Q-6 -34 11 -26 M-5 -34 L-1 -19",hair,3);
            Line("M-21 -14 L13 -11",Shadow,5);
            Oval(11,-12,8,7,Blade,Shadow,3);
            Ring(11,-12,7,Gold,1.4);Star(13,-14,5);
            Oval(-15,-12,6,8,Metal,Deep,1.5);
        }
        Pop();Scarf();
    }

    void Reach(double x,double y,double tx,double ty,bool leading)
    {
        double d=Sqrt(Pow(tx-x,2)+Pow(ty-y,2)),angle=Atan2(ty-y,tx-x)*180/PI;
        At(x,y,1,angle);
        Path($"M0 -8 L{d-7:0.##} -5 L{d:0.##} 1 L{d-6:0.##} 6 L{d*.45:0.##} 10 L-1 9Z",leading?Cloth:Shadow,Deep,1.6);
        Path($"M{d*.45:0.##} -6 H{d-6:0.##} V5 L{d*.5:0.##} 10Z",leading?Steel:Metal,Shadow,1.2);
        Line($"M{d-11:0.##} -7 V7",Gold,2);
        if(leading)
        {
            Path("M-11 5 Q-10 -12 1 -13 Q13 -14 18 -1 L12 12 L-9 12Z",Steel,Shadow,1.7);
            Path("M-10 -1 Q0 -19 18 -2 L13 -1 L7 -6Z",Metal);
            Line("M-9 10 L11 9 L17 0",Gold,1.45);
            Path("M-6 1 L0 -6 L7 1 L0 7Z",Metal,Deep,.85);
            Path("M-3 1 L0 -3 L3 1 L0 4Z",light);
        }
        Pop();Oval(tx,ty,5.9,5.6,Armor,Deep,1.2);
    }
}
