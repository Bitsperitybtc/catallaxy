using System.Runtime.InteropServices;
using System.Text;
using static System.Math;

// Offline only. Regenerate from the project root on Linux with
// dotnet run --project art/seals -c Release -- game/emblem/Arts.png
// The client loads the finished atlas. It does not need librsvg or Cairo.
internal static class Program
{
    const int Cell=120,Pad=4,Side=Cell-2*Pad,Sample=3,Resolution=Side*Sample;
    const int Across=19,Rows=9,Stories=8;
    static void Main(string[] args)
    {
        if(args.Length==0)throw new ArgumentException("destination.png [row]");
        if(args.Length>1 && args[1]=="--paths"){PathArt(args[0]);return;}
        if(args is [var dest,"--sheet",var file,var width,var height])
        {
            int x=int.Parse(width),y=int.Parse(height);
            var raw=Rasterize(File.ReadAllText(file),x,y);
            Write(raw,x,y,dest);
            Console.WriteLine($"SHEET_OK {dest} {x}x{y}");
            return;
        }
        int only=args.Length>1?int.Parse(args[1]):-1;
        int w=Across*Cell,h=Cell*(only>=0?1:Rows);
        var data=new byte[w*h*4];
        int count=only>=0?Across:Rows*Across;
        Parallel.For(0,count,new ParallelOptions{MaxDegreeOfParallelism=6},i=>{
            int row=only>=0?only:i/Across,col=i%Across;
            if(!Brush.Used(row,col))return;
            string vector=new Brush().Paint(row,col,Resolution);
            var ink=Rasterize(vector);
            var color=Light(ink);
            for(int y=0;y<Cell;y++)for(int x=0;x<Cell;x++)
            {
                int s=(Clamp(y-Pad,0,Side-1)*Side+Clamp(x-Pad,0,Side-1))*4;
                int t=((i/Across*Cell+y)*w+i%Across*Cell+x)*4;
                color.AsSpan(s,4).CopyTo(data.AsSpan(t,4));
            }
        });
        Write(data,w,h,args[0]);
        Console.WriteLine($"SEALS_OK {count} cells · {w}x{h}");
    }

    static void Write(byte[] data,int w,int h,string dest)
    {
        var sheet=cairo_image_surface_create(0,w,h);
        try
        {
            Marshal.Copy(data,0,cairo_image_surface_get_data(sheet),data.Length);
            cairo_surface_mark_dirty(sheet);
            if(cairo_surface_write_to_png(sheet,dest)!=0)throw new IOException(dest);
        }
        finally{cairo_surface_destroy(sheet);}
    }

    // Three illuminated headpieces for each hero. Bleed around the edge
    // of every illustration to keep mipmap filtering within its frame.
    static void PathArt(string dest)
    {
        const int dw=720,dh=280,dx=dw+8,dy=dh+8,scale=2;
        const int w=dx*3,h=dy*Stories;
        var data=new byte[w*h*4];
        Parallel.For(0,Stories*3,new ParallelOptions{MaxDegreeOfParallelism=5},i=>{
            int row=i/3,col=i%3;
            var vector=new Brush().Story(row,col,dw*scale,dh*scale);
            var pixel=Rasterize(vector,dw*scale,dh*scale);
            var rng=new Random(7471+i);
            for(int y=0;y<dy;y++)for(int x=0;x<dx;x++)
            {
                int a=Clamp(x-4,0,dw-1),b=Clamp(y-4,0,dh-1);
                int t=((row*dy+y)*w+col*dx+x)*4;
                int p=(b*dw*scale+a)*4*scale;
                double paper=(rng.NextDouble()+rng.NextDouble()-1)*9;
                for(int c=0;c<3;c++)
                {
                    int s=p+c,r=s+dw*scale*4;
                    double v=(pixel[s]+pixel[s+4]+pixel[r]+pixel[r+4])*.25;
                    data[t+c]=(byte)Clamp(v+paper+.5,0,255);
                }
                data[t+3]=255;
            }
        });
        Write(data,w,h,dest);
        Console.WriteLine($"PATH_ART_OK {3*Stories} scenes · {w}x{h}");
    }

    static byte[] Rasterize(string vector,int width=Resolution,int height=Resolution)
    {
        var utf=Encoding.UTF8.GetBytes(vector);
        var glyph=rsvg_handle_new_from_data(utf,(nuint)utf.Length,IntPtr.Zero);
        if(glyph==IntPtr.Zero)throw new InvalidDataException(vector);
        var surf=cairo_image_surface_create(0,width,height);
        var ctx=cairo_create(surf);
        try
        {
            if(!rsvg_handle_render_cairo(glyph,ctx))throw new InvalidDataException("vector");
            cairo_surface_flush(surf);
            var dots=new byte[width*height*4];
            Marshal.Copy(cairo_image_surface_get_data(surf),dots,0,dots.Length);
            return dots;
        }
        finally{cairo_destroy(ctx);cairo_surface_destroy(surf);g_object_unref(glyph);}
    }

    // Sift highlights into two soft airbrush passes. Keep silhouettes sharp.
    static byte[] Light(byte[] ink)
    {
        var data=new byte[Side*Side*4];
        var glow=new float[Side*Side*4];
        for(int y=0;y<Side;y++)for(int x=0;x<Side;x++)
        {
            int p=(y*Side+x)*4;
            int peak=0;
            for(int c=0;c<3;c++)
            {
                int sum=0;
                for(int v=0;v<Sample;v++)for(int u=0;u<Sample;u++)
                    sum+=ink[4*((y*Sample+v)*Resolution+x*Sample+u)+c];
                int value=sum/(Sample*Sample);
                data[p+c]=(byte)value;peak=Max(peak,value);
            }
            data[p+3]=255;
            for(int c=0;c<3;c++)glow[p+c]=data[p+c]*Clamp((peak-158)/97f,0,1);
        }
        float[] Blur(float[] src,int radius,int step)
        {
            var dst=new float[src.Length];
            for(int y=0;y<Side;y++)for(int x=0;x<Side;x++)
            {
                int p=(y*Side+x)*4;
                int where=step==1?x:y;
                for(int i=-radius;i<=radius;i++)
                {
                    if(where+i<0 || where+i>=Side)continue;
                    float weight=(radius+1-Abs(i))/((radius+1f)*(radius+1));
                    for(int c=0;c<3;c++)dst[p+c]+=weight*src[p+c+step*i*4];
                }
            }
            return dst;
        }
        var near=Blur(Blur(glow,5,1),5,Side);
        var far=Blur(Blur(near,13,1),13,Side);
        var rng=new Random(3225);
        for(int y=0;y<Side;y++)for(int x=0;x<Side;x++)
        {
            int p=(y*Side+x)*4;
            float dist=MathF.Pow((x+.5f)*2/Side-1,2)+MathF.Pow((y+.5f)*2/Side-1,2);
            float shade=1-.33f*Clamp(dist-.5f,0,1);
            float grain=(rng.NextSingle()-.5f)*7;
            for(int c=0;c<3;c++)
            {
                float v=data[p+c];
                v+=(1-v/255)*(.44f*near[p+c]+.54f*far[p+c]);
                data[p+c]=(byte)Clamp(v*shade+grain+.5f,0,255);
            }
        }
        return data;
    }
    const string Rsvg="librsvg-2.so.2",Cairo="libcairo.so.2";
    [DllImport(Rsvg)]static extern IntPtr rsvg_handle_new_from_data(byte[] bytes,nuint length,IntPtr error);
    [DllImport(Rsvg)]static extern bool rsvg_handle_render_cairo(IntPtr handle,IntPtr ctx);
    [DllImport("libgobject-2.0.so.0")]static extern void g_object_unref(IntPtr obj);
    [DllImport(Cairo)]static extern IntPtr cairo_image_surface_create(int type,int width,int height);
    [DllImport(Cairo)]static extern IntPtr cairo_image_surface_get_data(IntPtr surface);
    [DllImport(Cairo)]static extern IntPtr cairo_create(IntPtr surface);
    [DllImport(Cairo)]static extern void cairo_surface_flush(IntPtr surface);
    [DllImport(Cairo)]static extern void cairo_surface_mark_dirty(IntPtr surface);
    [DllImport(Cairo)]static extern void cairo_surface_destroy(IntPtr surface);
    [DllImport(Cairo)]static extern void cairo_destroy(IntPtr ctx);
    [DllImport(Cairo)]static extern int cairo_surface_write_to_png(IntPtr surface,string path);
}
