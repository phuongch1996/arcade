// Source panoramas for the Home horizon and the matching cards in Shop.
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

public static partial class PocketArt {
    public static void ThemeSet(string path){
        folder=path;
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Output("Themes/Sky",360,480,1,()=>{
            // A transparent wash behind the title. Tint comes from the active palette.
            R(0,0,360,480,0,"D0FFFFFF:00FFFFFF");
            var rng=new Random(314);
            for(int i=0;i<66;i++){
                int x=rng.Next(4,356),y=rng.Next(4,472);
                if(i%9==0)Twinkle(x,y,3,"90FFFFFF");
                else D(x,y,rng.Next(1,4)*.45,"60FFFFFF");
            }
        });
        Panorama("Classic","142446:3276F7",NeonCity);
        Panorama("Midnight","20133D:965AEF",MoonLake);
        Panorama("Lagoon","08294B:1EDADF",IslandBay);
        Panorama("Forest","082E32:3CD489",PineValley);
    }

    static void Panorama(string name,string sky,Action draw){
        Output("Themes/"+name,720,272,1.5,()=>{
            var fade=new LinearGradientBrush(C("00FFFFFF"),C("FFFFFF"),new Point(0,0),new Point(0,1));
            fade.MappingMode=BrushMappingMode.Absolute;
            fade.EndPoint=new Point(0,78);
            d.PushOpacityMask(fade);
            R(0,0,720,272,0,sky);
            var random=new Random(36);
            for(int i=0;i<60;i++){
                int x=random.Next(6,714),y=random.Next(34,164);
                if(i%8==0)Twinkle(x,y,random.Next(4,8),"C5F6FFFF");
                else D(x,y,random.Next(1,4)*.6,"AAFFFFFF");
            }
            draw();
            d.Pop();
        });
    }

    static void Halo(double x,double y,double radius,string color){
        var light=new RadialGradientBrush(C(color),C("00"+color.Substring(color.Length-6)));
        d.DrawEllipse(light,null,new Point(x,y),radius,radius);
    }

    static void NeonCity(){
        Halo(355,150,161,"BFFF66C0");
        D(355,153,73,"FFF796:FF387A");
        for(int i=0;i<6;i++)Line(281,155+11*i,429,155+11*i,"6741B2",2+i);
        var random=new Random(871);
        for(int plane=0;plane<2;plane++){
            int x=-2;
            while(x<720){
                int w=random.Next(20,48);
                int y=126+random.Next(-10,47)+plane*31;
                if(x>=259 && x<=432)y+=44;
                string wall=plane==0?"313A88":"101945";
                R(x,y,w,272-y,0,wall);
                string edge=x%3==0?"FD79C5":"33DBFF";
                if(w>34){
                    Line(x+w*.5,y,x+w*.5,y-20,wall,4);
                    D(x+w*.5,y-20,2.5,edge);
                }
                if(plane==1)Ledge(x,y,w,edge);
                for(int j=x+5;j<x+w-4;j+=8)
                    for(int k=y+8;k<213;k+=11)
                        if(random.Next(4)==0)R(j,k,4,6,1,plane==1?edge:"4D7CCC");
                x+=w-1;
            }
        }
        R(0,219,720,54,0,"272A79:0F153C");
        for(int i=-10;i<=10;i++)Line(360+i*29,219,360+i*65,274,"5542BF",2);
        foreach(int y in new[]{220,229,244,266})Line(0,y,720,y,"8558EA",2);
        Line(0,219,720,219,"42CDFF",3);
        // A pixel heart over the skyline.
        G(588,112,4,0,()=>{
            string[] pixels={"01110001110","11111011111","10111111111","11111111111","01111111110","00111111100","00011111000","00001110000","00000100000"};
            for(int y=0;y<pixels.Length;y++)for(int x=0;x<pixels[y].Length;x++)
                if(pixels[y][x]=='1')R(x,y,1,1,0,"84FFF6");
        });
    }
    static void Ledge(int x,int y,int w,string col){
        Line(x,y,x+w,y,col,2);Line(x,y,x,y+12,col,2);
    }

    static void MoonLake(){
        Halo(480,120,170,"AEDE8FFF");
        P("M486 66 C402 81 424 203 504 184 Q546 175 552 131 C496 170 448 108 486 66Z","FFFECD:FFBE57");
        Twinkle(516,104,14,"FFF8BF");Twinkle(404,124,8,white);Twinkle(566,89,7,white);
        L("M103 117L191 73 M71 131L92 121","74B8C9FF",3);
        Twinkle(103,117,7,white);
        P("M0 123L59 150 141 110 245 180 324 146 439 192 530 184 613 137 669 164 720 125V225H0Z","8655CB:51348B");
        P("M0 137L100 186 216 143 343 201 445 210 530 198 605 178 720 141V224H0Z","48368D:362565");
        R(0,205,720,67,0,"A772F1:271853");
        for(int i=0;i<8;i++)Line(454+i%3*12,208+i*7,503+i%4*9,208+i*7,"B6FFCD87",4-i*.35);
        L("M146 215H209 M267 224H379 M307 232H366 M570 218H642 M202 251H286 M444 264H526","886ABF",3);
        P("M0 159Q140 164 229 222L159 230 295 272H0Z M720 183L586 224 658 229 556 272H720Z","21184A");
        G(128,173,.76,0,()=>{
            R(-33,-23,66,57,3,"1D183E");
            P("M-38 -22 Q-38 -83 0 -83 Q38 -83 38 -22Z","21184A");
            L("M10 -65L38 -95","21184A",15);
            Line(34,-100,44,-90,"FFDA83",5);
            R(-20,-9,12,20,2,"F6B575");R(6,-9,12,20,2,"FEB982");
        });
    }

    static void IslandBay(){
        Halo(246,135,180,"B3FFFFAC");
        D(246,149,62,"FFF6A3:FFA156");
        L("M29 145H132 M85 133H161 M279 138H383 M327 128H431","9FFFFFD5",5);
        P("M0 114Q50 116 129 177L183 197H0Z M720 137Q655 123 575 162Q520 147 437 192H720Z","13738B");
        R(0,182,720,90,0,"24E2D6:074E87");
        L("M50 198H127 M105 209H181 M321 213H437 M396 195H533 M495 238H575 M304 254H389 M12 249H92","6CD5FFFF",4);
        for(int i=0;i<8;i++)Line(190+i*4,185+i*8,300-i%3*17,185+i*8,"BCFFF39D",5-i*.46);
        P("M0 222 Q51 204 106 234Q156 259 240 272H0Z M720 211 Q608 199 472 272H720Z","063452");
        G(97,230,.82,0,Palm);
        G(640,230,1.27,0,()=>Scale(-1,1,Palm));
        G(585,244,.62,-10,Palm);
        G(409,202,1,0,()=>{
            P("M-31 0H35L20 13H-22Z","093056");
            Line(0,-66,0,0,"102856",3);
            P("M-4 -63V-5H-29Q-26 -30 -4 -63Z",cream);
            P("M4 -52L31 -5H4Z",rose);
        });
    }
    static void Palm(){
        const string shade="052742";
        P("M-5 15Q-1 -64 17 -100H22Q10 -47 10 15Z",shade);
        G(20,-95,1,0,()=>{
            foreach(int a in new[]{-68,-26,11,40,144,187,216})
                G(0,0,1,a,()=>P("M0 0Q31 -29 66 6L43 1 39 -5 38 1Q19 -3 0 5Z",shade));
        });
    }

    static void PineValley(){
        Halo(349,151,205,"BBFFFF72");
        D(349,162,57,"FFFFCA:FFDA53");
        P("M0 110Q100 84 235 158T472 159Q640 93 720 135V272H0Z","348765");
        P("M0 94Q133 129 251 196Q345 155 415 177Q552 130 720 177V272H0Z","206562");
        var random=new Random(46);
        for(int i=0;i<50;i++){
            double x=random.Next(0,720);
            G(x,229,random.Next(28,79)/100.0,0,()=>Pine("104C47"));
        }
        P("M0 192Q156 160 308 204Q429 146 720 206V272H0Z","103D40");
        P("M0 186Q136 180 374 255L720 174V272H0Z","092A37");
        foreach(int x in new[]{12,48,106,165,191,258,450,533,592,643,690,716})
            G(x,245,random.Next(64,148)/100.0,0,()=>Pine("082830"));
        for(int i=0;i<26;i++){
            int x=random.Next(0,720),y=random.Next(134,267);
            Halo(x,y,14,"8868FF66");D(x,y,random.Next(14,29)/10.0,"D5FF78");
        }
        Twinkle(312,166,7,"FFFF9E");Twinkle(508,201,6,"A2FF68");
    }
    static void Pine(string shade){
        P("M0 -115L17 -79H10L25 -55H16L33 -28H23L40 -7H5V15H-5V-7H-40L-22 -28H-32L-16 -55H-24L-10 -79H-17Z",shade);
    }
}
