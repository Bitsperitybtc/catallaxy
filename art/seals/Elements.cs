using static System.Math;

// Thessa's row in the order of the Art enum. One element, one gesture and one
// strong diagonal per picture, readable at 40 px.
internal sealed partial class Brush
{
    const string Hot="#fff6c9",Flame="#ff8a1f",Coal="#c4260d",Sea="#2f9dff",Foam="#dcfbff",Abyss="#0c3f8a",Slate="#a5764e",Umber="#4d2c22",Gleam="#ffd277",Mist="#c9fff0";
    void Fire(double x,double y,double s=1,double angle=0,bool flip=false)
    {
        At(x,y,s,angle,flip);
        Path("M0 38 C-34 36 -34 2 -14 -14 C-14 -2 -6 0 -4 -6 C-10 -26 4 -38 12 -52 C10 -30 34 -18 30 10 C30 30 18 38 0 38Z",Coal,Deep,3);
        Path("M0 35 C-26 33 -26 6 -13 -5 C-10 5 -2 4 1 -4 C-2 -20 6 -28 10 -38 C12 -20 26 -8 23 12 C22 28 12 35 0 35Z",Flame);
        Path("M1 34 C-15 32 -16 14 -7 6 C-4 13 3 10 5 2 C6 -6 6 -10 8 -16 C11 -2 18 4 15 16 C14 28 8 34 1 34Z","#ffc744");
        Path("M2 33 C-7 31 -7 21 -1 15 C3 19 6 15 7 10 C12 20 11 32 2 33Z",Hot);
        Pop();
    }
    void Drop(double x,double y,double s=1,double angle=0)
    {
        At(x,y,s,angle);
        Path("M0 -34 C6 -16 22 -4 22 12 A22 22 0 0 1 -22 12 C-22 -4 -6 -16 0 -34Z",Sea,Deep,3);
        Path("M-15 11 A16 16 0 0 0 9 25 Q-8 22 -15 11Z",Foam);Oval(7,3,4,7,White,"none",0,.85);
        Pop();
    }
    void Spiral(double x,double y,double r,string ink,double w,double turns=2.2,double from=0)
    {
        var way=new System.Text.StringBuilder();
        for(int i=0;i<=44;i++)
        {
            double k=i/44.0,a=from+turns*2*PI*k,q=r*(.12+.88*k);
            way.Append($"{(i==0?"M":"L")}{x+Cos(a)*q:0.#} {y+Sin(a)*q*.82:0.#} ");
        }
        Line(way.ToString(),Deep,w+4,.7);Line(way.ToString(),ink,w);Line(way.ToString(),White,w*.35,.8);
    }
    void Orb(double x,double y,double r,string shade,string body,string light)
    {
        Oval(x,y,r,r,shade,Deep,3);Oval(x+r*.08,y-r*.1,r*.76,r*.76,body);Oval(x+r*.2,y-r*.26,r*.36,r*.36,light);
    }
    void Crag(double x,double y,double s=1,double angle=0,double glow=.0)
    {
        At(x,y,s,angle);
        Path("M-17 44 L-21 -8 -9 -40 5 -52 18 -26 21 12 16 44Z",Slate,Deep,3.4);
        Path("M-21 -8 L-9 -40 5 -52 1 -12 -4 44 -17 44Z","#d8a672");
        Path("M1 -12 L18 -26 21 12 6 18Z",Umber,"none",0,.55);
        if(glow>0)Line("M3 -34 L-3 -14 5 0 -3 18 4 38",Gleam,3.4,glow);
        Pop();
    }
    void Sign(double x,double y,int e,double r,string ink,double w=3)
    {
        int s=e is 0 or 2?-1:1;
        string way=$"M{x:0.#} {y+s*r:0.#} L{x-r*.9:0.#} {y-s*r*.55:0.#} L{x+r*.9:0.#} {y-s*r*.55:0.#}Z";
        if(e>1)way+=$" M{x-r*.6:0.#} {y+s*r*.1:0.#} H{x+r*.6:0.#}";
        Line(way,Deep,w+3.4);Line(way,ink,w);
    }
    void Thessa(int i)
    {
        switch(i)
        {
            case 0:
                Shine(60,42,50);
                Path("M-8 104 C10 66 24 52 48 30 L78 56 C52 74 34 84 -8 104Z",Coal,"none",0,.8);
                Path("M2 98 C20 72 32 60 50 40 L70 58 C48 72 30 84 2 98Z",Flame);
                Oval(63,39,29,29,Coal,Deep,3);Oval(65,37,23,23,Flame);Oval(68,34,16,16,"#ffc744");Oval(71,31,9,9,Hot);
                Fire(38,40,.42,-62);Fire(62,74,.42,-28);Star(84,16,9);break;
            case 1:
                Oval(50,86,46,13,Abyss,Deep,3);Oval(50,84,36,8,Sea);
                Path("M34 86 C40 60 34 44 22 26 C36 32 40 24 38 8 C48 20 54 18 62 4 C62 24 70 30 82 24 C68 44 60 62 66 86Z",Sea,Deep,3.2);
                Path("M43 84 C47 58 44 44 36 34 C46 36 48 28 48 20 C54 28 58 28 62 22 C60 42 54 60 58 84Z",Foam);
                Drop(16,42,.33,-20);Drop(86,48,.36,18);Drop(75,8,.24,10);break;
            case 2: // one rock bursts out of the ground
                Path("M50 96 L12 104 -4 78 20 74 8 56 34 66 50 84 66 66 92 56 80 74 104 78 88 104Z",Umber,Deep,3);
                Crag(50,50,1.2,5,1);Crag(20,70,.42,-34);Crag(82,68,.42,32);
                Line("M10 40 L20 50 M90 38 L80 48 M50 2 V-6",Gleam,3.4);break;
            case 3:
                Shine(50,50,60);
                Path("M50 50 L50 -8 A58 58 0 0 1 108 50Z",Coal,"none",0,.85);Path("M50 50 L108 50 A58 58 0 0 1 50 108Z",Abyss,"none",0,.85);
                Path("M50 50 L50 108 A58 58 0 0 1 -8 50Z",Umber,"none",0,.9);Path("M50 50 L-8 50 A58 58 0 0 1 50 -8Z","#127a70","none",0,.85);
                Ring(50,50,42,Deep,8);Ring(50,50,42,Gleam,3.6);
                Sign(73,27,0,11,"#ffb14a");Sign(73,73,1,11,"#8fd0ff");Sign(27,73,3,11,"#ffd9a0");Sign(27,27,2,11,Mist);
                Burst(50,50,17);break;
            case 4:
                Shine(50,50,52);
                Line("M14 66 A40 40 0 1 1 86 64",Deep,9,.7);Line("M14 66 A40 40 0 1 1 86 64",Gleam,3.4);
                Orb(14,62,14,"#127a70","#4fd9b4",Mist);Orb(27,25,15,Umber,Slate,Gleam);Orb(67,17,15,Abyss,Sea,Foam);Orb(90,50,14,"#127a70","#4fd9b4",Mist);
                Path("M34 104 C36 84 38 74 50 58 L66 74 C54 84 46 92 34 104Z",Flame,Deep,2.6);
                Orb(54,62,22,Coal,Flame,Hot);Star(60,54,8);break;
            case 5:
                Spiral(40,62,42,"#4fd9b4",8,2.1,.4);
                Path("M40 66 C54 34 70 22 96 12 C88 34 78 52 58 74Z",Mist,Deep,3);Line("M46 66 C58 44 72 30 90 18",White,3);
                Line("M8 24 Q34 10 58 16 M-2 40 Q14 28 30 28",White,3.4,.8);break;
            case 6:
                Shine(50,54,48);Drop(50,46,1.18);Ring(50,54,41,Foam,3.4,.9);Ring(50,54,46,Sea,2,.8);
                Path("M45 42 H55 V52 H65 V62 H55 V72 H45 V62 H35 V52 H45Z",White,Abyss,2.4);break;
            case 7: // a wall across the way
                for(int k=0;k<4;k++)Crag(11+k*26,58+k%2*4,.84,k*4-6);
                Path("M-6 92 Q24 80 50 90 T106 86 V106 H-6Z",Umber,Deep,3);Line("M-4 94 Q24 83 50 93 T104 89",Gleam,2.4,.7);break;
            case 8:
                Path("M-6 90 Q50 76 106 90 V106 H-6Z",Coal,Deep,3);
                Fire(16,56,.72,-5);Fire(84,56,.72,5);Fire(50,50,1.02);Line("M-4 95 Q50 82 104 95",Hot,3);break;
            case 9: // the bolt jumps
                Path("M58 -8 L22 46 H44 L30 104 L80 38 H54 L76 -8Z",Deep,Deep,7);Path("M58 -8 L22 46 H44 L30 104 L80 38 H54 L76 -8Z","#8fd8ff","#eaffff",2);
                Path("M62 -4 L34 40 H52 L42 82 L68 44 H48 L70 -4Z",White);
                Line("M66 58 L82 66 78 76 98 88",Deep,9);Line("M66 58 L82 66 78 76 98 88","#bff0ff",4);Drop(12,86,.34);Drop(88,94,.3);break;
            case 10:
                Spiral(50,52,48,"#4fd9b4",8,2.6,.2);Oval(50,52,12,10,Deep);
                Crag(14,26,.3,-20);Crag(88,34,.27,26);Crag(80,86,.3,60);
                Line("M8 80 L24 70 M92 60 L78 56",White,3,.8);break;
            case 11:
                Path("M50 2 L82 24 88 66 62 100 34 100 12 64 20 24Z","#bfefff",Deep,3.4);Path("M50 2 L20 24 12 64 34 100 42 58Z",White);Path("M50 2 L82 24 88 66 58 54Z","#7cc4f0","none",0,.8);
                Path("M42 58 L58 54 62 100 34 100Z",Sea,"none",0,.5);Figure(51,62,.52,Abyss,Foam);
                Line("M2 40 L10 44 M98 38 L91 42 M6 88 L16 84",Foam,3);break;
            case 12:Halo(50,52,40);Fire(49,57,1.02);break;
            case 13:
                Halo(50,50,40);
                Path("M8 74 C14 30 52 14 80 34 C64 32 56 42 62 52 C70 62 86 56 90 46 C94 78 66 92 40 88 C26 86 14 82 8 74Z",Sea,Deep,3.2);
                Path("M18 74 C26 44 48 28 66 34 C50 42 48 58 62 66 C46 66 34 66 18 74Z",Foam,"none",0,.85);
                Line("M26 80 Q48 90 74 78",White,3,.8);break;
            case 14:Halo(50,50,40);Spiral(50,50,32,"#5fe6c0",7,2.4,1.2);break;
            case 15:
                Halo(50,50,40);
                Path("M50 14 L78 32 76 66 50 86 24 66 22 32Z",Slate,Deep,3.4);Path("M50 14 L78 32 52 44 22 32Z","#e0b17c");Path("M52 44 L78 32 76 66 50 86Z",Umber,"none",0,.75);
                Line("M52 45 L50 84 M52 45 L24 33 M52 45 L76 34",Gleam,3);break;
        }
    }
    void Roads(int i)
    {
        switch(i)
        {
            case 0:
                Path("M16 104 V40 A34 34 0 0 1 84 40 V104Z",Slate,Deep,3.4);Path("M28 104 V42 A22 22 0 0 1 72 42 V104Z",Deep);
                Spiral(50,58,21,"#9ff5ff",5,2,0);Sign(50,14,0,7,Gleam,2.4);break;
            case 1:
                Path("M4 50 Q50 6 96 50 Q50 94 4 50Z",Foam,Deep,3.6);Oval(50,50,21,21,Sea,Deep,2.6);Oval(50,50,10,10,Deep);Oval(43,42,5,5,White);
                Line("M50 6 V-4 M20 16 L14 8 M80 16 L86 8",Gleam,3.4);break;
            case 2:
                Path("M-4 74 Q40 70 104 30 L104 58 Q50 92 -4 94Z","#127a70",Deep,3);
                Line("M-4 80 Q44 74 104 38 M-4 88 Q48 84 104 50",Mist,3);Spiral(68,26,17,"#7df0cc",4.4,1.8,2);Line("M4 50 Q30 48 48 34 M-4 34 Q18 34 34 22",White,3.2,.8);break;
        }
    }
}
