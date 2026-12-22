using System;

public static partial class PocketArt {
    static void ArcadeCovers(){
        Icon("Pong",()=>{
            for(int j=0;j<6;j++)Line(59,16+16*j,59,21+16*j,"46628E",3.5);
            for(int i=0;i<2;i++){
                G(18+82*i,71-9*i,1,0,()=>{
                    R(-8,-31,16,62,6,i==0?rose:gold,ink);
                    Line(-4,-23,-4,8,shine,2);
                });
            }
            G(69,52,1,-28,()=>{
                L("M-37 0H0 M-26 9H0 M-26 -9H0",lagoon,4);
                Pearl(0,0,15,aqua);
            });
            L("M78 33L73 26 M84 30L84 22 M90 35L94 32",white,3);
        });
        Icon("Snake",()=>{
            for(int j=0;j<5;j++)for(int i=0;i<(j==0?4:5);i++)D(16+i*21,17+j*21,1.6,"256CA7");
            const string bend="M37 96H78 Q97 96 97 78 Q97 61 78 61 H40 Q20 61 20 43 Q20 25 40 25 H46";
            L(bend,"D08208",21);L(bend,gold,16);
            P("M37 85.5 L7 96 37 106.5Z","D08208");P("M37 88 L13 96 37 104Z","FFB700");
            R(35,11,34,28,13,gold,"D08208",2);
            for(int j=-1;j<=1;j+=2){
                D(56,25+j*7,4,ink);D(57,24+j*7,1.4,white);
            }
            L("M28 55Q33 57 40 57H58",shine,2.8);
            Pearl(84,25,9,rose);
        });
        Icon("SpinAround",()=>{
            D(56,60,43,null,"1D3A78",16);
            D(56,59,43,null,ocean,12);
            P("M30 17 A49 49 0 0 1 82 17 L75 27 A37 37 0 0 0 37 27Z",aqua);
            P("M50 10H62L60 23H52Z",gold);
            G(56,59,1,-18,()=>R(-6,-56,12,28,3,rose,ink,2));
            D(56,59,22,gold,"E58103",2);G(56,59,.73,0,()=>Bolt(ink));
            L("M22 76Q28 90 43 95",shine,3);
        });
        Icon("StepUp",()=>{
            for(int i=0;i<4;i++){
                double x=9+24*i,y=93-15*i;
                R(x,y,26,13,3,ocean,ink,2);
                R(x,y,26,5,2,aqua);
            }
            G(38,51,1,17,()=>{
                R(-15,-24,30,48,8,rose,ink);
                Line(-10,-16,-10,1,shine,3);
                O(7,-11,3.6,5.2,white);
            });
            L("M52 25Q61 15 75 20 M68 11L78 20 68 28",gold,5);
            L("M12 61L16 52 M22 77L23 70",white,3);
        });
        Icon("Tetris",()=>{
            Action<int,int,string> brick=(x,y,col)=>Square(19+20*x,17+20*y,18,col,null,white);
            for(int j=0;j<3;j++){brick(j,1,plum);brick(j,4,gold);}
            brick(1,2,plum);brick(0,3,gold);
            for(int j=0;j<4;j++)brick(3+j%2,3+j/2,aqua);
            L("M19 10V20 M39 8V20 M59 10V20",white,3);
            Twinkle(88,47,9,rose);
        });
        Icon("TowerStack",()=>{
            G(60,89,1,0,()=>TowerFloor("FF458C","CD225E","990F50"));
            G(60,78,1,0,()=>TowerFloor("FF7149","F23C31","CA253B"));
            G(60,67,1,0,()=>TowerFloor("FFC619","FF8C11","D95F08"));
            G(60,56,1,0,()=>TowerFloor("DCFF29","FFCE14","DA9509"));
            G(46,30,1,0,()=>TowerFloor("8AFF31","48E021","13AB35"));
            L("M11 38H20 M8 44H14",aqua,3);
            Twinkle(105,44,7,white);
        });
        Icon("Zuma",()=>{
            string[] balls={rose,rose,gold,gold,aqua,aqua,rose,ocean,ocean,gold};
            for(int i=0;i<balls.Length;i++){
                G(58,59,1,128+i*24,()=>Pearl(0,-45,10,balls[i]));
            }
            G(58,58,1,40,()=>{
                O(0,5,24,23,"4B8495:223254",ink);
                O(0,-6,23,16,"9ED4D9:458DA5",ink);
                for(int i=-1;i<=1;i+=2){
                    D(i*16,-13,9,cream,ink,2);
                    D(i*15,-16,4.5,ink);D(i*14,-17,1.6,white);
                }
                Pearl(0,10,10,gold);Pearl(0,-25,11,rose);
            });
        });
    }
    static void TowerFloor(string top,string left,string right){
        P("M-40 -6L0 12 40 -6V5L0 23 -40 5Z",ink,ink,2);
        P("M-40 -6L0 12V23L-40 5Z",left);
        P("M40 -6L0 12V23L40 5Z",right);
        P("M-40 -6L0 -24 40 -6 0 12Z",top);
        L("M-34 -6L0 9 34 -6",shine,1.6);
    }
}
