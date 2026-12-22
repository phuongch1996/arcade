// Source for the Pocket Arcade vector artwork. Rebuild with Tools/BuildPocketArt.ps1.
// All coordinates are logical units. The game's sprites are rendered offline, without editor dependencies.
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
public static partial class PocketArt {
    const string ink="151B38",deep="202D58",white="FFFDF5",gold="FFFF51:FFAD00",scarlet="FF5142:FA0000",
        red="FF9700:FA3300",blue="3882FF:0000FB",aqua="49F8FF:00C5E4",green="8DFF29:00BE00",
        plum="C34AFF:7900F4",cream="FFFDF6:C9DAFF",shine="9AFFFFFF",dark="49070732",clear="00000000";
    static DrawingContext d;
    static string folder;
    static Color C(string s){ return (Color)ColorConverter.ConvertFromString("#"+s); }
    static Brush B(string s){
        if (s==null) return null;
        if (!s.Contains(":")) return new SolidColorBrush(C(s));
        var a=s.Split(':');
        return new LinearGradientBrush(C(a[0]),C(a[1]),new Point(.3,0),new Point(.58,1));
    }
    static Pen PenOf(string c,double w){
        if (c==null||w==0) return null;
        return new Pen(B(c),w){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
    }
    static void P(string path,string fill,string edge=null,double w=3){ d.DrawGeometry(B(fill),PenOf(edge,w),Geometry.Parse(path)); }
    static void L(string path,string c,double w){P(path,null,c,w);}
    static void R(double x,double y,double w,double h,double radius,string c,string edge=null,double ew=3){
        d.DrawRoundedRectangle(B(c),PenOf(edge,ew),new Rect(x,y,w,h),radius,radius);
    }
    static void O(double x,double y,double rx,double ry,string c,string edge=null,double w=3){
        d.DrawEllipse(B(c),PenOf(edge,w),new Point(x,y),rx,ry);
    }
    static void D(double x,double y,double r,string c,string edge=null,double w=3){O(x,y,r,r,c,edge,w);}
    static void Line(double x,double y,double a,double b,string c,double w){d.DrawLine(PenOf(c,w),new Point(x,y),new Point(a,b));}
    static void G(double x,double y,double scale,double angle,Action draw){
        d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new RotateTransform(angle));
        d.PushTransform(new ScaleTransform(scale,scale));draw();d.Pop();d.Pop();d.Pop();
    }
    static void Scale(double x,double y,Action draw){d.PushTransform(new ScaleTransform(x,y));draw();d.Pop();}
    static void Text(string val,double x,double y,double size,string c){
        var t=new FormattedText(val,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
              new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.Black,FontStretches.Normal),size,B(c),1.0);
        var path=t.BuildGeometry(new Point());var b=path.Bounds;
        G(x-b.X-b.Width/2,y-b.Y-b.Height/2,1,0,()=>d.DrawGeometry(B(c),null,path));
    }
    static void Output(string name,int width,int height,double factor,Action art) {
        var vis=new DrawingVisual();
        using(d=vis.RenderOpen()){
            d.PushTransform(new ScaleTransform(factor,factor));art();d.Pop();
        }
        var bmp=new RenderTargetBitmap((int)(width*factor),(int)(height*factor),96,96,PixelFormats.Pbgra32);
        bmp.Render(vis);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        var path=Path.Combine(folder,name+".png");Directory.CreateDirectory(Path.GetDirectoryName(path));
        using(var file=File.Create(path))png.Save(file);
    }
    static void Icon(string name,Action draw){Output("Home/"+name,120,120,3,draw);}
    static void Glyph(string name,Action draw){Output(name,100,100,2,draw);}
    static void Twinkle(double x,double y,double r,string c){
        G(x,y,r/10,0,()=>P("M0 -11 Q2 -2 10 0 Q2 2 0 11 Q-2 2 -10 0 Q-2 -2 0 -11Z",c));
    }
    static void Pearl(double x,double y,double r,string color){
        D(x,y+1,r,ink,ink,3);D(x,y,r,color);
        O(x-r*.34,y-r*.43,r*.28,r*.18,shine);
        D(x+r*.36,y+r*.29,r*.1,white);
    }
    static void Bolt(string color){P("M5 -22 L-15 3 H-3 L-7 22 L15 -5 H3Z",color);}
    static void Heart(string c){P("M0 17 C-3 13 -21 3 -19 -8 Q-16 -23 0 -12 Q16 -23 19 -8 C21 3 3 13 0 17Z",c);}
    static void Spade(string c){P("M0 -20 C-5 -14 -19 -7 -18 3 Q-15 17 -3 9 L-7 19 H7 L3 9 Q16 17 18 3 C19 -8 6 -14 0 -20Z",c);}
    static void Fox(){
        P("M0 27 L-24 13 -32 -24 -12 -16 Q0 -21 12 -16 L32 -24 24 13Z",gold,ink,3);
        P("M-27 -17 L-18 -12 -25 -6Z M27 -17 L18 -12 25 -6Z",ink);
        P("M-25 2 Q-11 0 0 13 Q11 0 25 2 L23 12 0 25 -23 12Z",white);
        O(-12,-3,2.8,4,ink);O(12,-3,2.8,4,ink);
        P("M-6 10 Q0 7 6 10 Q4 17 0 17 Q-4 17 -6 10",ink);
    }
    static void Crown(){P("M-22 -12 L-9 -3 0 -18 9 -3 22 -12 16 10 H-16Z",gold,ink,2);R(-16,13,32,5,2,gold);D(0,1,4,scarlet);}
    static void Card(double x,double y,double angle,string col,Action motif){
        G(x,y,1,angle,()=>{
            R(-29,-41,58,84,8,ink,ink,4);R(-29,-43,58,83,8,col,white,2);
            R(-24,-38,48,73,5,null,"70FFFFFF",1);
            motif();D(-18,-31,2.4,white);D(18,28,2.4,white);
        });
    }
    static void Buddy(string col,bool diver){
        R(-21,-20,42,43,11,ink,ink,3);R(-21,-22,42,41,11,col);
        L("M-14 -15 Q-12 -17 -8 -17 H7",shine,3);
        R(-14,-9,31,18,8,ink);
        O(-4,0,2.5,5,white);O(9,0,2.5,5,white);
        if(diver) {L("M-6 13 L0 17 6 13",ink,3);}
    }
    static void Dinos(bool shut){
        P("M-27 -7 L-28 -23 -19 -19 -15 -31 -5 -24 5 -35 14 -22",gold,ink,3);
        P("M-36 27 Q-32 16 -28 -14 Q-26 -31 3 -29 Q18 -29 20 -13 L30 -12 Q39 -11 39 0 V8 Q35 12 20 12 L2 9 Q6 18 26 17 L28 24 Q22 32 -1 28 L-3 35Z",green,ink,3);
        P("M-5 34 L2 19 Q10 25 24 23 Q14 29 2 28 L-2 35",cream);
        P("M7 10 L11 16 16 11 M20 12 L24 17 28 12",white);
        D(29,-4,2.3,ink);
        if(shut)L("M-13 -7 Q-7 -12 -1 -7",ink,3);
        else{O(-6,-10,9,11,white);O(-3,-9,5,8,ink);D(-1,-13,2,white);}
        O(-15,4,5,3,"50EE695A");D(-23,10,2,"4678A4");D(-20,16,2.7,"4678A4");
        L("M-32 19 Q-12 30 0 23",scarlet,7);
    }
    static void HorseHead(){
        P("M-33 32 Q-16 16 -14 -15 L-21 -34 -3 -24 8 -40 12 -23 Q24 -21 25 -9 L42 11 Q42 26 27 27 L7 17 -5 41Z",cream,ink,3);
        P("M-11 -22 Q-33 -23 -43 -5 L-30 -7 Q-45 3 -44 15 L-30 10 -42 30 Q-15 30 -6 0 L3 -15Z",plum,ink,3);
        P("M-13 -19 Q10 -32 26 -17 L16 -17 20 -10 Q4 -8 -13 -19",plum);
        P("M25 0 Q44 4 40 19 Q35 28 25 23 L17 19Z","FFA9AB");
        O(10,-3,3.6,5,ink);D(11,-5,1.1,white);D(33,12,2,ink);
        L("M-3 2 L23 12 M26 4 L18 18",blue,4);D(0,4,4,gold,ink,1.6);
    }
    static void Note(string c){P("M-10 -14 L19 -21 V9 C19 22 -2 21 3 10 Q5 5 13 6 V-10 L-4 -6 V15 C-4 27 -25 25 -21 14 Q-18 8 -10 10Z",c);}
    static void Leaf(string c){P("M-14 14 Q-25 -10 18 -20 Q25 14 -9 18 L9 -8Z",c);}
    static void Fire(string c){P("M0 -23 Q17 -16 10 -3 L18 -9 C29 9 12 21 2 21 Q14 12 1 2 Q-12 15 -2 21 C-19 20 -28 0 -13 -11 L-11 -1 Q0 -11 0 -23",c);}
    static void Drop(string c){P("M0 -21 Q25 5 13 16 Q0 26 -13 16 Q-25 5 0 -21Z",c);L("M-10 5 Q-10 10 -5 12",ink,3);}
    public static void Render(string path){
        folder=path;CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Covers(); ShopSet(path); ThemeSet(path); Cards(); RenderSpider(path); Controls(); Pieces(); Characters();Extras();PairSet(path);
    }
}
