internal sealed partial class Brush
{
    void Crystal(double x,double y,double size=1,double angle=0,bool fire=false)
    {
        At(x,y,size,angle);
        Path("M0 -43 L20 -10 19 16 0 42 -20 16 -19 -9Z",fire?Metal:Body,Deep,3);
        Path("M0 -43 L-9 5 -19 -9Z",White);
        Path("M0 -43 L8 0 -7 4Z",fire?Gold:Ice);
        Path("M0 -43 L19 -10 8 0Z",fire?Red:color);
        Path("M-19 -9 L-7 4 0 42 -19 16Z",Shade);
        Path("M-7 4 L8 0 0 42Z",fire?Metal:Blade);
        Line("M-18 13 L0 39 19 14 M-20 -9 L-7 5 9 0 20 -10",light,1.9);
        Line("M-16 -13 L0 -43 10 -27",White,2.1);
        Star(-7,4,8);Pop();
    }
    void Orbit(double x,double y,double r,double angle=0)
    {
        At(x,y,r/42,angle);
        Path("M-44 4 C-47 -13 7 -29 34 -20 C-1 -26 -51 -1 -36 2 Q-32 10 -14 10 Q37 2 45 -14 Q46 8 -14 16 Q-43 18 -44 4Z",Blade);
        Line("M-38 2 Q-26 15 18 2 Q36 -4 45 -14",White,2.9);
        Star(24,2,7);Pop();
    }
    void Iven(int i)
    {
        switch(i)
        {
            case 0:
                Rush();
                Path("M-2 74 L90 9 29 92 44 65 6 86 55 38 6 74 75 13Z",light);
                Crystal(59,40,1.02,47);
                Crystal(23,51,.34,50);Crystal(55,83,.26,58);
                Star(88,12,10);break;
            case 1:
                Oval(50,70,42,18,Shade,sun,2.2);Oval(50,70,31,11,"none",Ice,2.6);
                Path("M50 4 L83 41 73 74 50 86 29 75 17 42Z",Body,Deep,3);
                Path("M49 10 L24 43 33 70 50 78 72 67 75 42Z",Shade,color,2);
                Path("M50 23 L69 46 49 71 33 46Z",Body,Ice,3.8);
                Path("M50 30 L57 45 50 62 43 45Z",White);
                Star(49,45,12);Line("M32 9 V24 M68 9 V25",sun);
                break;
            case 2:
                Line("M-8 61 L27 71 75 28 111 42",night,16);
                Line("M-8 61 L27 71 75 28 111 42",color,8);
                Line("M-8 61 L27 71 75 28 111 42",White,3);
                Line("M0 68 Q35 40 95 50 M16 90 Q52 50 87 28",light,1.4);
                Crystal(23,67,.7,-13);Crystal(78,29,.68,-13);
                Shine(51,50,24);Star(51,50,16,12);
                break;
            case 3:
                At(50,50,1,39);
                Path("M-38 -88 Q-41 -2 -32 18 L-11 38 5 44 27 31 Q42 13 27 -92 L15 -46 8 -100 -6 -37 -13 -88 -20 -38Z",Body);
                Path("M-22 -62 L-21 7 0 37 23 14 26 -41 12 -23 11 -55 -8 -9Z",light);
                Crystal(1,7,.92,172,true);Pop();
                Orbit(44,47,51,24);Shine(25,75,21);Star(25,75,14);
                break;
            case 4:
                Path("M-10 73 L57 32 37 -8 71 23 112 -1 76 41 111 72 61 52 5 113Z",Blade);
                Path("M8 85 L65 37 49 1 77 30 98 18 79 46 98 61 64 50 27 107Z",White);
                Path("M42 20 L86 74 12 77Z",Shade,light,4.1);
                Path("M42 20 L46 61 12 77Z",Body);
                Path("M42 20 L86 74 46 61Z",Body);
                Line("M12 77 L46 61 86 74 M42 20 L46 61",White,2);Star(44,59,9);break;
            case 5:
                for(int j=0;j<4;j++)
                {
                    At(50,50,1,45+90*j);
                    Path("M-18 -62 Q-25 -14 0 -5 L21 -40 2 -26 9 -67 -5 -41 -4 -66Z",Body);
                    Path("M-13 -45 L-3 -26 11 -42 0 -5Z",White);
                    Pop();
                }
                Halo(50,50,24);Crystal(50,50,.56);Shine(50,50,20,.61);break;
            case 6:
                Path("M-1 67 Q22 63 18 26 C36 65 10 76 1 78 M6 85 C50 90 81 47 62 17 L87 25 48 -5 43 40 56 24 Q56 79 6 85Z",Blade,Deep,2);
                Line("M20 95 Q87 90 86 48 M23 78 C40 68 52 59 44 35",White,3);
                Crystal(80,57,.48,12);Star(57,18,10);break;
            case 7:
                Path("M7 64 Q11 9 59 17 C103 18 109 88 60 94 Q21 95 23 65 Q30 85 61 69 C93 33 28 20 25 64 L47 49 17 89 -4 45Z",Blade,Deep,3);
                Path("M24 64 Q27 21 65 34 C82 39 83 63 59 70 Q73 45 50 45Z",White);
                Line("M11 45 Q24 4 67 14",light,2.7);Crystal(53,54,.36,20,true);break;
            case 8:
                Halo();Shield(50,48,.88);Orbit(50,53,49,-18);Shine(54,48,20);break;
            case 9:
                Path("M71 -8 L26 48 53 53 18 105 85 36 58 34 85 -11Z",White,color,4);
                Path("M60 -11 L19 34 8 66 40 21 M99 35 L88 78 50 97 81 59Z",Shade);
                Crystal(75,77,.53,36);Crystal(22,25,.45,35);Star(51,48,12);break;
        }
    }
}
