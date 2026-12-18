using System;
public static partial class PocketArt {
    static void Covers(){
        Icon("Game2048",()=>{
            G(37,51,1,-17,()=>{R(-23,-29,46,58,9,blue,ink);Text("2",0,0,34,white);});
            G(79,56,1,17,()=>{R(-22,-27,44,54,9,scarlet,ink);Text("4",0,0,34,white);});
            R(20,57,80,49,12,ink,ink,3);R(20,54,80,48,12,gold,white,2);
            Text("2048",60,78,29,ink);Twinkle(62,19,10,white);Twinkle(12,61,6,aqua);
        });
        Icon("Arrows",()=>{
            L("M18 81V49Q18 34 32 34H62",aqua,13);
            P("M53 16L79 34 53 52Z",aqua);
            L("M100 44V69Q100 84 87 84H53",scarlet,13);
            P("M61 66L35 84 61 102Z",scarlet);
            D(18,81,4,white);D(100,44,4,white);Twinkle(80,62,8,gold);
        });
        Icon("Balloon",()=>{
            L("M32 60 Q61 80 50 107 M64 55Q60 83 50 106 M87 76L50 107",cream,2);
            Balloon(32,46,-18,aqua);Balloon(86,58,17,gold);Balloon(60,34,3,scarlet);
            G(61,39,.58,-10,()=>Bolt(white));Twinkle(26,13,7,gold);Twinkle(99,88,7,white);
        });
        Icon("Rhythm",()=>{
            L("M20 69V54Q20 19 57 19Q96 19 96 55V71",plum,12);
            L("M23 45Q27 22 55 22",white,3);
            R(9,50,24,43,10,aqua,ink);R(84,50,24,43,10,aqua,ink);
            D(58,71,30,deep,ink);D(58,71,29,null,scarlet,3);
            G(58,71,1,0,()=>Note(gold));Twinkle(18,26,7,white);
        });
        Icon("Bounce",()=>{
            R(8,88,41,18,6,blue);R(71,71,40,35,6,plum);R(71,71,40,9,4,aqua);
            L("M23 82 L16 76 32 70 18 64 34 58",gold,4);
            G(44,41,1.08,-18,()=>Buddy(scarlet,false));D(75,33,3,white);D(84,40,3,white);D(90,51,3,white);
        });
        Icon("BubbleShooter",()=>{
            Pearl(30,39,18,plum);Pearl(63,28,18,scarlet);Pearl(86,55,17,aqua);Pearl(49,59,17,gold);
            G(62,92,1,-24,()=>{R(-14,-19,28,34,7,blue,ink);R(-18,-22,36,11,5,aqua,ink,2);});
            R(36,96,53,11,5,plum,ink);D(62,94,12,blue,ink);D(62,94,6,white);Twinkle(22,80,8,white);
        });
        Icon("Coreball",()=>{
            for(int i=0;i<7;i++){
                G(59,56,1,24+i*45,()=>{Line(0,0,0,-41,cream,4);D(0,-42,7,i%2==0?gold:aqua,ink,2);});
            }
            D(59,56,26,scarlet,ink);D(59,56,17,null,white,3);D(59,56,7,gold,ink,2);
            Line(59,86,59,107,white,4);D(59,105,8,gold,ink,2);
        });
        Icon("Dino",()=>{
            D(53,58,43,"FCF800:FC6200");L("M8 87H48 M15 97H42",gold,4);
            G(62,62,1.07,-6,()=>Dinos(false));L("M25 83L9 78 13 89 5 95 28 95",scarlet,5);
            Twinkle(16,30,7,white);
        });
        Icon("DotsAndBoxes",()=>{
            G(56,64,.95,-5,()=>{
                R(-36,-36,36,36,6,scarlet);R(0,0,36,36,6,aqua);
                for(int i=-36;i<=36;i+=36){Line(i,-36,i,36,cream,4);Line(-36,i,36,i,cream,4);}
                for(int i=-36;i<=36;i+=36)for(int j=-36;j<=36;j+=36)D(i,j,6,gold,ink,2);
                G(-18,-18,.46,0,()=>Heart(white));Twinkle(18,18,11,white);
            });
        });
        Icon("FallDown",()=>{
            R(7,22,37,10,5,aqua);R(80,42,30,10,5,plum);R(7,76,30,10,5,scarlet);R(62,96,45,10,5,aqua);
            L("M54 13V26 M67 17V29",gold,4);G(59,55,.97,20,()=>Buddy(gold,true));
            L("M40 91L48 99 56 91",white,4);
        });
        Icon("FreeCell",()=>{
            Card(45,57,-17,plum,()=>G(-3,0,.85,0,()=>Spade(white)));
            Card(68,68,9,blue,()=>Crown());
            G(29,85,.69,-15,()=>{D(0,0,27,gold,ink);P("M0 -17L13 0 0 17 -13 0Z",scarlet,ink,2);});
        });
        Icon("FruitMerge",()=>{
            G(38,44,.95,-13,()=>Berry(scarlet));G(77,71,1.14,15,()=>Berry(gold));Twinkle(26,87,9,white);
        });
        Icon("Gomoku",()=>{
            R(13,22,90,86,14,"550DCA:272853",plum,3);
            for(int i=0;i<5;i++){Line(24,28+i*17,92,28+i*17,"8E9ECD",2);Line(24+i*17,28,24+i*17,96,"8E9ECD",2);}
            for(int i=0;i<5;i++)Pearl(24+17*i,28+17*i,9,scarlet);
            Pearl(24,62,9,gold);Pearl(41,79,9,gold);Pearl(58,96,9,gold);Pearl(75,45,9,gold);
            L("M20 24L96 100",white,2.4);
        });
        Icon("Headcount",()=>{
            P("M20 55 V94 H96V55",blue,ink);R(70,18,13,29,3,gold);
            L("M10 57L55 22 106 57",scarlet,12);L("M13 54L55 21 102 54",shine,3);
            D(55,44,7,cream);G(38,82,.8,0,()=>Kid(false,false));G(78,84,.79,0,()=>Kid(true,false));
        });
        Icon("Horse",()=>{
            D(52,57,42,blue);L("M10 70H34 M12 81H35 M24 92H45",aqua,4);
            G(60,60,1.05,0,()=>HorseHead());Twinkle(19,22,9,gold);
        });
        Icon("Klondike",()=>{
            Card(44,58,-18,scarlet,()=>G(-2,-8,.9,0,()=>Heart(white)));
            Card(70,68,9,cream,()=>{G(0,5,1,0,()=>Spade(ink));Text("A",-13,-23,14,ink);});
            Twinkle(59,15,8,gold);Twinkle(31,93,8,gold);
        });
        Icon("SlidingPuzzle",()=>{
            Pearl(38,50,29,red);G(38,50,.9,0,()=>Fire(white));
            Pearl(79,72,29,blue);G(79,72,.9,0,()=>Drop(white));
            Twinkle(32,95,9,gold);Twinkle(76,21,10,aqua);
        });
    }
    static void Kid(bool alien,bool girl){
        R(-19,8,38,21,10,alien?plum:girl?scarlet:blue,ink);
        if(alien){
            L("M-10 -18L-17 -32 M10 -18L17 -32",green,4);D(-17,-32,4,gold);D(17,-32,4,gold);
            R(-23,-24,46,38,18,green,ink);G(-9,-5,1,-24,()=>O(0,0,5,8,ink));G(9,-5,1,24,()=>O(0,0,5,8,ink));
            L("M-4 6H4",ink,2);
        }else{
            if(girl) {D(-18,-13,10,plum);D(18,-13,10,plum);}
            R(-21,-23,42,39,17,"FFEDB4:FFAC77",ink);
            P("M-22 -4 Q-25 -32 1 -28 Q22 -30 22 -5 Q4 -8 2 -16 Q-9 -6 -22 -4Z",girl?plum:"AD5864:702E55",ink,2);
            O(-8,-1,2.8,4,ink);O(8,-1,2.8,4,ink);L("M-4 7Q0 11 4 7",ink,2);
        }
    }
    static void Berry(string col){
        G(2,-22,.65,14,()=>Leaf(green));
        Pearl(0,4,27,col);O(-9,4,3,5,ink);O(9,4,3,5,ink);L("M-5 12 Q0 17 5 12",ink,2.6);
    }
    static void Balloon(double x,double y,double a,string c){
        G(x,y,1,a,()=>{P("M0 17 L-5 28 H5Z",c,ink,2);O(0,0,19,23,c,ink,2.5);L("M-12 0Q-12 -11 -5 -14",shine,4);});
    }

}
