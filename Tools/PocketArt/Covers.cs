using System;
public static partial class PocketArt {
    public static void HomeSet(string path){
        folder=path;
        System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
        Covers();
    }

    static void Covers(){
        PuzzleCovers();
        ArcadeCovers();
        Icon("Game2048",()=>{
            G(34,38,1,-12,()=>Square(0,0,43,blue,"2",white));
            G(77,42,1,12,()=>Square(0,0,43,scarlet,"4",white));
            R(17,62,84,46,10,ink,ink,3);R(17,59,84,46,10,gold,white,2);
            Text("2048",59,82,29,ink);Twinkle(58,15,9,white);Twinkle(10,60,6,aqua);
        });
        Icon("Arrows",()=>{
            P("M11 81V49Q11 27 32 27H53V15L80 34 53 53V41H33Q25 41 25 49V81A7 7 0 0 1 11 81Z",aqua);
            P("M107 44V69Q107 91 86 91H61V103L34 84 61 65V77H85Q93 77 93 69V44A7 7 0 0 1 107 44Z",scarlet);
            D(18,81,4,white);D(100,44,4,white);Twinkle(80,62,8,gold);
        });
        Icon("Balloon",()=>{
            Balloon(29,55,-19,aqua);Balloon(88,58,16,plum);Balloon(58,33,1,scarlet);
            Line(58,83,58,107,gold,6);
            P("M58 61L45 89 58 84 71 89Z",gold,ink,2);
            L("M37 88L34 96 M81 88L84 96",white,3);
            Twinkle(23,18,8,gold);
        });
        Icon("Rhythm",()=>{
            L("M20 69V54Q20 19 57 19Q96 19 96 55V71",plum,12);
            L("M23 45Q27 22 55 22",white,3);
            R(9,50,24,43,10,aqua,ink);R(84,50,24,43,10,aqua,ink);
            D(58,71,30,deep,ink);D(58,71,29,null,scarlet,3);
            G(58,71,1,0,()=>Note(gold));Twinkle(18,26,7,white);
        });
        Icon("Bounce",()=>{
            R(8,88,41,18,6,blue);R(71,71,40,35,6,blue);R(71,71,40,9,4,aqua);
            L("M23 82 L16 76 32 70 18 64 34 58",gold,4);
            G(44,41,1.08,-18,()=>Buddy(scarlet,false));D(75,33,3,white);D(84,40,3,white);D(90,51,3,white);
        });
        Icon("BubbleShooter",()=>{
            Pearl(22,28,14,plum);Pearl(50,25,14,scarlet);Pearl(78,27,14,aqua);
            Pearl(36,51,14,gold);Pearl(64,49,14,aqua);
            G(94,96,1,-32,()=>{
                Line(0,-13,0,-32,aqua,5);
                P("M0 -39L-10 -25 0 -28 10 -25Z",aqua);
                Pearl(0,0,15,aqua);
            });
            Pearl(62,101,10,scarlet);Twinkle(25,86,10,white);
        });
        Icon("Coreball",()=>{
            for(int i=-3;i<=3;i++)
                G(57,54,1,i*46,()=>{Line(0,0,0,-40,cream,3.5);D(0,-40,7,i%2==0?gold:aqua,ink,2);});
            D(57,54,23,scarlet,ink);D(57,54,19,null,shine,1.8);
            Text("13",57,54,22,white);
            Line(57,84,57,108,white,4);D(57,105,8,gold,ink,2);
        });
        Icon("Dino",()=>{
            D(53,59,42,"FCF800:FC6200");
            L("M10 80H27 M6 89H30 M16 98H34",scarlet,5);
            G(60,62,1.07,-5,()=>{
                Dinos(false);
                P("M-32 -23Q-31 -46 -15 -46H11Q21 -46 24 -27L33 -24V-21H-32Z",scarlet,ink,2.5);
                Line(-13,-22,34,-22,gold,4);Twinkle(2,-34,8,white);
            });
            Twinkle(14,32,7,white);
        });
        Icon("DotsAndBoxes",()=>{
            G(55,64,1,5,()=>{
                R(-36,-36,36,36,6,scarlet);R(0,0,36,36,6,aqua);
                for(int i=-36;i<=36;i+=36){Line(i,-36,i,36,cream,4);Line(-36,i,36,i,cream,4);}
                for(int i=-36;i<=36;i+=36)for(int j=-36;j<=36;j+=36)D(i,j,6,gold,ink,2);
                Twinkle(-18,-18,10,white);Twinkle(18,18,10,white);
            });
        });
        Icon("FallDown",()=>{
            R(7,22,37,10,5,aqua);R(80,42,30,10,5,plum);R(7,76,30,10,5,scarlet);R(62,96,45,10,5,aqua);
            L("M54 13V26 M67 17V29",gold,4);G(59,55,.97,20,()=>Buddy(gold,true));
            L("M40 91L48 99 56 91",white,4);
        });
        Icon("FreeCell",()=>{
            // Four reserve cells distinguish this game from Klondike and Spider.
            for(int i=0;i<4;i++)R(9+21*i,10,17,22,4,i==0?gold:deep,i==0?white:aqua,2);
            G(17.5,21,.34,0,()=>Spade(ink));
            G(36,72,.8,-12,()=>Card(0,0,0,plum,()=>G(0,0,1,0,()=>Heart(white))));
            G(76,74,.8,9,()=>Card(0,0,0,blue,Crown));
        });
        Icon("FruitMerge",()=>{
            G(38,44,.95,-13,()=>Berry(scarlet));G(77,71,1.14,15,()=>Berry(gold));Twinkle(26,87,9,white);
        });
        Icon("Gomoku",()=>{
            R(12,23,87,85,14,"304E99:272853",ocean,3);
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
            D(54,55,40,blue);
            G(64,56,1.02,0,()=>HorseHead());Twinkle(19,22,8,gold);
            G(33,87,1,-10,()=>{
                R(-20,-20,40,40,8,scarlet,ink);
                L("M-8 -10C-24 18 24 18 8 -10 M-12 -10H-5 M5 -10H12",white,5);
            });
        });
        Icon("Klondike",()=>{
            Card(42,58,-13,scarlet,()=>G(-7,-10,.8,0,()=>Heart(white)));
            Card(75,69,8,cream,()=>{G(0,5,1,0,()=>Spade(ink));Text("A",-13,-23,14,ink);});
            Twinkle(62,14,8,gold);Twinkle(28,98,8,gold);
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
