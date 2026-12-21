using static System.Math;

// Hand-drawn chapter openers. All geometry is in the 360 × 140 page.
// The colour of the sky follows the role. The costume is the class's.
internal sealed partial class Brush
{
    const string Cloth="url(#cloth)",Rim="url(#rim)",Face="url(#face)";
    const string Shadow="#101426",Armor="#192947",Seam="#a26946";
    static readonly string[] skies=["FSV","VCJ","YJG","APC","BFC","VBP","GYC","FSJ"];
    static readonly string[] capes=["#f8313d","#21deed","#0eb57d","#e94370","#298eda","#dc2c87","#fd6a3d","#f05626"];
    static readonly string[] tunics=["#780f37","#252178","#065452","#8e183f","#193976","#44113b","#146545","#823533"];
    int stance,hero;
    public string Story(int row,int column,int w,int h)
    {
        hero=row;stance=column;rng=new Random(5119+row*1937+column*31);
        var t=tones[skies[row][column]].Select(PaintBase).ToArray();
        night=t[0];second=t[1];color=t[2];light=t[3];sun=t[4];
        canvas.Append($"""<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 360 140"><defs>""");
        Linear("edge","94%","25%",White,light,color,second);
        Linear("body","28%","100%",light,color,second,night);
        Linear("shade","77%","100%",second,night,Deep);
        Linear("brass","30%","100%","#fff9bf","#ffdc87","#dc8a38","#763c39","#341832");
        Linear("cloth","43%","100%",capes[hero],tunics[hero],Shadow);
        Linear("rim","12%","100%",White,light,color,night);
        Linear("face","75%","30%",row==3?"#361935":"#742a34",row is 2 or 3 or 4?"#af4841":"#ed8363",row==3?"#db8457":"#ffdc9b");
        Linear("dawn","2%","100%",night,second,color,light,White,second);
        Linear("slope","30%","93%",second,night,Shadow);
        Linear("hill","0%","100%",night,Deep);
        Linear("mist","0%","100%",light,color,second);
        Linear("glint","20%","90%",White,"#85e2ff","#546699","#253054",Shadow);
        canvas.Append($"""<radialGradient id="air"><stop stop-color="{White}"/><stop offset=".18" stop-color="{light}" stop-opacity=".88"/><stop offset=".54" stop-color="{color}" stop-opacity=".56"/><stop offset="1" stop-color="{color}" stop-opacity="0"/></radialGradient>""");
        canvas.Append($"""<radialGradient id="aura"><stop stop-color="{White}"/><stop offset=".33" stop-color="{light}" stop-opacity=".81"/><stop offset="1" stop-color="{color}" stop-opacity="0"/></radialGradient>""");
        canvas.Append($"""<linearGradient id="fade" x2="0%" y2="100%"><stop stop-color="{Deep}" stop-opacity="0"/><stop stop-color="{Deep}" stop-opacity="0" offset=".68"/><stop stop-color="{Deep}" offset="1" stop-opacity=".72"/></linearGradient>""");
        canvas.Append("""</defs><rect width="360" height="140" fill="url(#dawn)"/>""");
        Evening();
        if(hero<4)FirstVolume();else SecondVolume();
        canvas.Append("""<rect width="360" height="140" fill="url(#fade)"/>""");
        for(int i=0;i<88;i++)
        {
            int x=rng.Next(1,360),y=rng.Next(8,141);
            if(x>120 && x<205 && y<103)continue;
            double radius=rng.NextDouble();
            if(i%11==1)Star(x,y,1+radius*3,-11,light);
            else Oval(x,y,radius+.28,.62*radius+.39,i%3==0?sun:White,"none",0,.43+.5*radius);
        }
        return canvas.Append("</svg>").ToString();
    }

    void Evening()
    {
        int cx=stance==0?202:stance==1?147:227,cy=stance==1?69:78;
        Oval(cx,cy,176,139,"url(#aura)");
        Oval(cx,cy,54,54,White,"none",0,.64);
        Ring(cx,cy,57,White,1,.75);Ring(cx,cy,64,light,.4);
        for(int i=0;i<40;i++)
        {
            At(cx,cy,1,i*9);Path("M0 -59 L1 -64 L0 -68 L-1 -64Z",White,"none",0,.55);Pop();
        }
        for(int z=0;z<19;z++)
        {
            int x=rng.Next(-30,309),y=rng.Next(-4,75);
            At(x,y,.38+.92*rng.NextDouble(),-4-rng.Next(9),false,.08+.23*rng.NextDouble());
            Path("M0 5 L26 2 Q31 -2 39 1 Q50 -8 74 1 L101 -4 L85 1 L135 -1 L78 5 L44 5 L12 8 L36 4 Z",z%4==0?light:White);
            Pop();
        }
        for(int i=0;i<13;i++)
        {
            At(rng.Next(0,364),0,.3+.81*rng.NextDouble(),0,false,.05+.16*rng.NextDouble());
            Path("M0 -5 L21 -5 L-128 171 L-106 145Z",White);
            Pop();
        }
        for(int k=0;k<3;k++)
        {
            string d="M-1 150 ";
            for(int x=-5;x<371;x+=7)
            {
                double h=98+11*k-Abs(x-180)*.157+Sin(x*.052+k*4)*10+rng.Next(-6,7);
                d+=$"L{x} {h:0.0} ";
            }
            Path(d+"L375 150Z",k==0?second:"url(#slope)","none",0,.28+.21*k);
        }
        // Three silhouettes of the same valley across the pages.
        for(int j=0;j<2;j++)
        {
            At(j==0?8:352,0,1,0,j==1);
            if(stance==0 && j==1 || stance==1 || stance==2 && j==0)
            {
                int dx=rng.Next(17,77);
                At(dx,rng.Next(36,67),.65+rng.NextDouble()*.39,0,false,.87);
                Path("M-13 70 L-10 14 L-15 12 L-12 8 L-8 9 L-7 -3 L-12 -2 L-5 -14 L0 -32 L5 -15 L13 -5 L8 -4 L9 6 L13 3 L15 12 L10 12 L13 38 L19 35 L21 21 L18 21 L25 7 L32 20 L29 19 L32 67 Z","url(#hill)");
                Line("M0 -26 L0 -43",Shadow,1.3);
                Path("M0 -43 Q-7 -50 -25 -36 L-14 -39 L-16 -35 Q-6 -40 0 -36Z",second,light,.38);
                for(int n=-1;n<=1;n++)Path($"M{4*n-1} 6 v-7 l1 -2 l1 2 v7Z",Gold);
                Pop();
            }
            for(int x=-10;x<141;x+=rng.Next(3,10))
            {
                int y=rng.Next(76,92)+x/4;
                At(x,y,Min(1.7,(1.6-x*.009)*(.35+.74*rng.NextDouble())),rng.Next(-4,7),false,.85);
                Path("M0 24 L-1 3 L-9 5 L-4 -1 L-10 1 L-2 -8 L-6 -7 L-1 -14 L-4 -13 L0 -24 L3 -14 L1 -16 L6 -9 L3 -10 L9 -4 L5 -6 L12 4 L1 3 L1 24Z","url(#hill)");
                Pop();
            }
            Path("M-10 144 L-12 82 L5 87 L12 79 L23 89 L35 88 L48 96 L62 94 L86 106 L121 111 L152 120 L202 144Z","url(#hill)");
            for(int x=-6;x<155;x+=rng.Next(3,9))
            {
                At(x,90+x*.29, .45+rng.NextDouble(),rng.Next(-22,43));
                Path("M0 7 Q0 -11 8 -16 Q6 -10 0 -5 L1 -9 Q-5 -9 -5 -18 L1 -12 L-1 -27 L-2 7Z",Deep);
                Pop();
            }
            Pop();
        }
        for(int i=0;i<8;i++)
        {
            At((stance==1?260:84)+rng.Next(-26,38),rng.Next(13,50),.45+.53*rng.NextDouble(),rng.Next(-20,25));
            Path("M-7 -2 Q-2 -2 0 0 Q1 -4 6 -4 Q1 -2 .5 2 L-1 2 Q-3 -1 -7 -2Z",night);Pop();
        }
    }
}
