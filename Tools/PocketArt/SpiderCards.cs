using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

public static partial class PocketArt
{
    // Eight columns of 64 x 96 cards, with the four backs following the 52 faces.
    // The top 24 units are the index exposed under the next card.
    public static void RenderSpider(string path)
    {
        folder=path;
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        string[] colors={"35D7E1","65A1FF","FFCC3B","FF68AB"};
        Output("Cards/Spider",512,672,3,()=>{
            for(int i=0;i<56;i++)
                G(i%8*64,i/8*96,1,0,()=>{
                    if(i>=52) SpiderBack(i-52);
                    else SpiderFace(i%13+1,i/13,colors[i/13]);
                });
        });
    }

    static void SpiderFace(int rank,int suit,string tint)
    {
        string val=rank==1?"A":rank==11?"J":rank==12?"Q":rank==13?"K":rank.ToString();
        var index=new FormattedText(val,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),
            23,B(white),1.0).BuildGeometry(new Point());
        var box=index.Bounds;
        G(5-box.X,12-box.Y-box.Height/2,1,0,()=>d.DrawGeometry(B(white),null,index));
        Action<double,double,double> pip=(x,y,s)=>G(x,y,s,0,()=>Suit(suit,tint));
        pip(51,12,.44);
        if(rank==1) { pip(32,58,1.26); return; }
        if(rank>10) { G(32,58,1,0,()=>SpiderCourt(rank,tint)); return; }
        if(rank<=3) {
            pip(32,37,.43);pip(32,79,.43);
            if(rank==3) pip(32,58,.43);
            return;
        }
        int rows=rank<=5 ? 2 : rank<=8 ? 3 : 4;
        double size=rank<=6 ? .40 : .35;
        for(int i=0;i<rows;i++) {
            double y=34+48.0*i/(rows-1);
            pip(16,y,size);pip(48,y,size);
        }
        if(rank==5 || rank==9) pip(32,58,size);
        if(rank==7 || rank==8) pip(32,46,size);
        if(rank==8) pip(32,70,size);
        if(rank==10) { pip(32,42,size);pip(32,74,size); }
    }

    static void SpiderCourt(int rank,string color)
    {
        if(rank==11) {
            // A knight in profile, with the visor cut out of the silhouette.
            P("M-24 -2 Q-26 -23 -9 -23 Q2 -23 8 -13 Q-7 -17 -13 -7 L-13 -14Z",color);
            P("M-13 4 Q-14 -14 3 -14 Q16 -14 20 -3 L23 1 L4 4 L10 9 L20 6 L17 17 L6 12 L-7 20 Q-10 12 -13 4Z",color);
            P("M-12 25 L-5 21 L4 16 L14 21 L15 25Z",color);
        }
        else if(rank==12) {
            // A scalloped tiara and a floating jewel.
            P("M0 -26 L7 -17 L0 -8 L-7 -17Z",color);
            D(-18,-9,4,color);D(18,-9,4,color);
            P("M-25 -1 Q-14 9 -9 -6 L0 4 L9 -6 Q14 9 25 -1 L17 15 Q0 8 -17 15Z",color);
            L("M-15 21 Q0 15 15 21",color,5);
        }
        else {
            P("M-24 -9 L-10 0 L0 -14 L10 0 L24 -9 L18 14 H-18Z M0 -2 L-5 5 L0 11 L5 5Z",color);
            D(0,-21,4,color);D(-23,-16,3.3,color);D(23,-16,3.3,color);
            R(-18,18,36,6,2,color);
        }
    }

    static void SpiderBack(int style)
    {
        string[] field={"174B99:132856","6636B9:291565","A12656:460F42","046B83:052250"};
        string[] edge={"45D7FE","CE89FF","FF856A","34EEE0"};
        string[] accent={"FFD358","FF7FC4","FFCE57","60B2FF"};
        // Broad bands and a single crest stay readable in a stack of ten columns.
        R(3,3,58,90,4,field[style],edge[style],2);
        R(8,9,48,78,2,null,accent[style],3);
        P("M21 9 L32 18 L43 9Z M21 87 L32 78 L43 87Z",accent[style]);
        D(32,48,25,ink,edge[style],2);
        G(32,48,.65,0,()=>Motif(style));
    }
}
