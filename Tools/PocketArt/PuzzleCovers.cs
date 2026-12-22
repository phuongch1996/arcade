using System;

public static partial class PocketArt {
    const string rose="FF87BB:FF2063",ocean="39BAFF:0950EC",lagoon="3DF5FB:0094B9";

    // Artwork uses a 120-unit square. Keep the upper-right corner clear for the favorite star.
    static void Square(double x,double y,double size,string color,string caption,string tint){
        double r=size*.17;
        G(x,y,1,0,()=>{
            R(-size/2,-size/2+2,size,size,r,ink,ink,2);
            R(-size/2,-size/2,size,size,r,color);
            Line(-size*.32,-size*.42,size*.32,-size*.42,"5DFFFFFF",1.5);
            if(caption!=null)Text(caption,0,0,size*.68,tint);
        });
    }

    static void PuzzleCovers(){
        Icon("Klotski",()=>{
            Square(31,40,40,lagoon,"1",white);
            Square(76,40,40,lagoon,"2",white);
            Square(31,85,40,lagoon,"3",white);
            R(56,65,40,40,8,deep,"39548A",2);
            L("M65 85H86 M78 77L87 85 78 93",gold,6);
            Twinkle(53,11,7,white);
        });
        Icon("LiquidSort",()=>{
            // A tilted glass pours onto the same colour in the upright glass.
            R(12,50,41,58,9,"344F7C:13294E",cream,3);
            R(15,72,35,33,6,aqua);R(15,70,35,18,0,gold);
            O(32.5,70,17.5,3,"FFFB64");
            Line(19,61,19,95,shine,3);
            R(9,46,47,7,3,cream,ink,1.5);
            L("M31 70V45Q31 41 35 38",gold,5);
            D(40,61,2.4,gold);
            G(68,40,1,-53,()=>{
                R(-21,-29,42,68,9,"344F7C:13294E",cream,3);
                R(-18,11,36,25,6,rose);
                R(-18,3,36,16,0,plum);
                P("M-18 -29 L18 -2 V5 H-18Z",gold);
                Line(-13,-15,-13,26,shine,3);
                R(-24,-33,48,7,3,cream,ink,1.5);
            });
            Twinkle(83,90,11,aqua);Twinkle(101,76,6,white);
        });
        Icon("MemoryCard",()=>{
            for(int i=0;i<2;i++)
                G(34+50*i,49+23*i,1,i==0?-12:10,()=>{
                    R(-24,-32,48,69,8,ink,ink);
                    R(-24,-34,48,67,8,i==0?ocean:plum,white,2);
                    G(0,0,.53,0,()=>PairFace(9));
                });
            Twinkle(69,18,10,gold);Twinkle(32,96,8,aqua);
        });
        Icon("MemoryKey",()=>{
            string[] colors={rose,gold,aqua,ocean};
            for(int i=0;i<4;i++) {
                double x=10+25*i,y=i==1?44:32;
                R(x,y,22,103-y,5,deep);
                R(x,y,22,93-y,5,colors[i]);
                R(x+4,y+4,14,3,1,shine);
            }
            L("M39 24L46 31 53 24 M46 14V28",white,4);
            G(78,21,.54,-10,()=>Note(aqua));
        });
        Icon("Minesweeper",()=>{
            Square(28,38,36,ocean,"1",white);Square(68,38,36,lagoon,"2",ink);
            Square(28,78,36,blue,null,ink);
            L("M34 90V65 M27 90H41",white,3.6);
            P("M34 64L15 71 34 78Z",gold);
            G(78,78,.94,17,()=>{
                for(int i=0;i<4;i++) G(0,0,1,i*45,()=>Line(0,-33,0,33,cream,6));
                D(0,0,24,"5F78A7:17203F",ink,3);
                O(-8,-10,7,4,white);D(6,5,7,rose);D(6,5,3,white);
            });
        });
        Icon("Quick100",()=>{
            Pearl(31,34,21,rose); Text("1",31,35,25,white);
            Pearl(72,31,18,ocean);Text("2",72,32,23,white);
            Pearl(64,77,33,gold);Text("100",64,79,27,ink);
            Twinkle(15,72,9,aqua);Twinkle(103,54,7,white);
            D(102,96,4,rose); D(28,98,4,plum);
        });
        Icon("Schulte",()=>{
            string[] colors={rose,lagoon,ocean,gold,ocean,rose,ocean,rose,lagoon};
            for(int i=0;i<9;i++)
                Square(24+30*(i%3),38+30*(i/3),27,colors[i],"685973412"[i].ToString(),i==3?ink:white);
        });
        Icon("Spider",()=>{
            // A single-suit run with a little eight-legged spider.
            G(48,56,.94,-12,()=>{
                R(-31,-45,62,87,8,plum,white,2);
                Text("K",-16,-31,20,white);G(16,-31,.44,0,()=>Spade(white));
                R(-31,-17,62,67,7,"404F8A:20264E",white,2);
                Text("Q",-16,-3,20,white);G(16,-3,.44,0,()=>Spade(white));
                R(-31,11,62,43,7,cream,white,2);
                G(-13,31,.72,0,()=>Spade(ink));
            });
            G(81,80,1,0,()=>{
                for(int i=-1;i<=1;i+=2)Scale(i,1,()=>{
                    L("M10 -10 L19 -21 25 -15 M13 -4 L25 -9 30 0 M14 4 L24 6 26 15 M9 9 L16 17 15 26",rose,4.5);
                });
                D(0,-4,18,plum,ink,2);O(0,3,17,13,ink);
                for(int i=-1;i<=1;i+=2){O(i*7,1,5.4,7,white);O(i*6,3,2.6,4,ink);}
            });
        });
        Icon("Storage",()=>{
            for(int row=0;row<2;row++){
                double y=29+41*row;
                R(8,y,102,41,6,"394B76:202944",ink,2);
                for(int j=0;j<3;j++){
                    R(12+33*j,y+4,28,34,4,"141E3E");
                    G(26+33*j,y+21,1,0,()=>{
                        if(row==0 && j==0) {
                            L("M-8 4 Q-11 10 -7 13 M0 4V12 M8 4 Q11 10 7 13",aqua,2.6);
                            P("M-12 4 Q-12 -12 0 -12 Q12 -12 12 4Z",aqua);
                            D(-4,-2,1.7,ink);D(4,-2,1.7,ink);
                        } else if(row==0 && j==2) {
                            D(4,-4,7,gold);P("M9 -6L15 -3 9 -2",red);D(6,-6,1.4,ink);
                            P("M-13 0 Q-5 4 9 -2 Q9 12 -3 10 Q-12 8 -13 0Z",gold);
                        } else {
                            string color=row==0?green:rose;
                            P("M-4 0L-13 -7V7Z",color);O(2,0,10,8,color);
                            D(6,-2,1.8,ink);O(-1,-3,3,1.7,shine);
                        }
                    });
                }
                R(6,y+37,106,6,3,row==0?ocean:gold);
            }
            Twinkle(43,69,7,white);
        });
        Icon("Sudoku",()=>{
            R(8,21,87,88,7,deep,lagoon,3);
            for(int i=0;i<9;i++){
                string v="5 83   2 "[i].ToString();
                Square(24+28*(i%3),37+28*(i/3),25,v==" "?lagoon:ocean,v==" "?null:v,white);
            }
            R(39,52,26,26,4,null,gold,3);
            G(88,72,.96,36,()=>{
                R(-8,-36,16,67,3,gold,ink,2.5);
                R(-8,-37,16,13,4,rose);R(-8,-26,16,6,1,cream);
                P("M-8 30 H8 L0 45Z","FFDF95",ink,2);P("M-4 38L0 45 4 38Z",ink);
                Line(-3,-14,-3,23,shine,3);
            });
        });
        Icon("TicTacToe",()=>{
            G(58,62,1,-7,()=>{
                for(int i=-1;i<=1;i+=2){
                    Line(-46,i*16,46,i*16,"7189AD",3.5);
                    Line(i*16,-46,i*16,46,"7189AD",3.5);
                }
                Line(-44,-44,44,44,"AAFF4388",4);
                for(int i=-1;i<=1;i++)
                    G(i*32,i*32,1,0,()=>L("M-9 -9L9 9 M-9 9L9 -9",rose,7));
                D(0,-32,10,null,gold,6);D(-32,0,10,null,gold,6);D(0,32,10,null,gold,6);
            });
        });
    }
}
