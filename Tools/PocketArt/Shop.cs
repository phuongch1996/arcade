using System;
using System.Globalization;

public static partial class PocketArt {
    const string brass="AF510C", lavender="BB9AFF:8238FC", pinkTicket="FF9ED1:FF337D";

    public static void ShopSet(string path){
        folder=path;
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Action<string,Action> item=(name,draw)=>Output("Shop/"+name,120,120,2,draw);
        item("Store",()=>{
            R(15,36,90,72,10,ocean,ink,4);
            R(25,63,31,45,4,"203466",ink,3);D(48,85,3,gold);
            R(63,64,32,31,5,aqua,white,3);
            L("M68 80L78 69 M73 91L90 74",shine,4);
            R(9,104,102,8,4,cream,ink,3);
            P("M9 41L21 13H99L111 41V47Q102 65 91 52 Q81 65 70 52 Q60 65 50 52 Q39 65 29 52 Q18 65 9 47Z",scarlet,ink,5);
            P("M29 41L37 13H53L50 41V47Q40 61 29 47Z M70 41L67 13H83L91 41V47Q81 61 70 47Z",cream);
            L("M12 40H108",shine,4);
        });
        item("Gold",()=>G(60,58,1.15,0,Coin));
        item("Ticket",()=>G(60,60,1.1,-29,Pass));
        item("Palette",()=>{
            P("M62 109C-9 107 -6 18 55 10 C112 3 135 71 89 72 C56 72 101 109 62 109Z","FFFDC4:FFAC45",ink,4);
            D(34,42,12,scarlet);D(61,29,11,plum);D(88,43,11,ocean);D(30,71,11,green);D(58,89,8,ink);
        });
        for(int i=0;i<2;i++){
            bool ticket=i==1;
            string key=ticket?"Ticket":"Gold";
            item("Gift"+key,()=>{
                Twinkle(14,39,9,aqua);Twinkle(108,16,9,gold);
                G(57,62,1,-9,()=>{
                    L("M0 -22C-46 -20 -25 -76 0 -24 C26 -75 50 -21 0 -22",ink,14);
                    L("M0 -22C-46 -20 -25 -76 0 -24 C26 -75 50 -21 0 -22",gold,9);
                    R(-39,-10,78,55,7,ticket?plum:scarlet,ink,4);
                    R(-39,-10,78,10,1,dark);
                    R(-45,-23,90,20,5,ticket?lavender:rose,ink,3);
                    R(-10,-22,20,66,1,gold);D(0,-24,10,gold,ink,2);
                    Line(-40,-18,-17,-18,shine,3);
                });
                RewardBadge(ticket,86,86,.61);
            });
            item("Bonus"+key,()=>{
                D(49,64,42,ocean,ink,4);D(49,64,34,cream,ink,3);
                G(49,64,1,0,()=>{
                    for(int j=0;j<12;j++)G(0,0,1,30*j,()=>Line(0,-26,0,-29,ink,j%3==0?4:2));
                    L("M0 -19V0L-13 8",ink,6);D(0,0,5,scarlet);
                });
                R(36,8,26,11,5,gold,ink,3);R(43,16,12,7,2,gold,ink,2);
                Twinkle(96,25,11,gold);
                RewardBadge(ticket,82,79,.76);
            });
            item("Expand"+key,()=>{
                G(58,64,1,-7,()=>{
                    R(-47,-31,94,69,8,"7948D1:4522AE",ink,4);
                    RewardBadge(ticket,0,-21,.67);
                    R(-47,-15,94,58,8,lavender,ink,4);
                    L("M-38 -7H14 M-38 33H17",shine,3);
                    R(13,1,39,23,8,"5622AF",ink,2);D(26,12,6,gold);
                });
                D(91,87,23,green,ink,3);L("M91 74V100 M78 87H104",white,7);
                Twinkle(14,19,9,aqua);
            });
            item("To"+key,()=>{
                RewardBadge(!ticket,32,40,.64);
                RewardBadge(ticket,83,80,.73);
                L("M65 18Q96 18 99 43 M87 37L99 46 108 34",aqua,7);
                L("M53 102Q22 102 20 76 M9 84L20 73 32 82",green,7);
            });
        }
        item("Chest",()=>{
            R(13,26,94,58,14,"D44C22:7E222B",ink,4);
            R(14,28,92,20,8,red);R(14,50,92,27,5,"492042",gold,4);
            G(40,46,.53,-22,Coin);G(78,44,.64,18,Pass);
            R(10,62,100,45,8,"FF7351:C52131",ink,4);
            R(17,62,12,44,3,gold,brass,2);R(91,62,12,44,3,gold,brass,2);
            R(6,57,108,13,4,gold,ink,3);R(45,62,30,27,7,gold,brass,2);
            D(60,73,5,ink);Line(60,73,60,81,ink,5);
            Twinkle(15,23,10,white);Twinkle(73,13,8,gold);
        });
        item("Unlimited",()=>{
            G(60,60,1.14,-14,()=>{
                PassBase(); L("M0 0C-35 -43 -35 43 0 0C35 -43 35 43 0 0",white,6);
            });
        });
        // Monochrome glyphs keep action labels readable on both bright and disabled buttons.
        item("Claim",()=>{
            L("M60 43C0 43 29 -11 60 39C91 -11 120 43 60 43",white,11);
            R(9,46,45,20,3,white);R(66,46,45,20,3,white);
            R(16,73,38,36,3,white);R(66,73,38,36,3,white);
        });
        item("Trade",()=>L("M13 38H98L75 15 M107 82H22L45 105",white,13));
        item("Plus",()=>L("M60 18V102 M18 60H102",white,16));
        item("Lock",()=>{L("M31 52V38C31 4 89 4 89 38V52",white,13);R(17,48,86,59,12,white);});
        item("Cart",()=>{
            L("M7 12H23L40 79H96",white,11);
            P("M28 28H112L98 62H38Z",white);
            D(47,99,10,white);D(88,99,10,white);
        });
        item("Open",()=>{
            P("M12 62H47V77H73V62H108V103H12Z",white);
            G(57,34,1,-16,()=>R(-49,-9,98,20,6,white));
            Twinkle(96,47,12,white);
        });
        ShopThemes(item);
    }

    static void Coin(){
        D(0,3,44,brass,ink,3);D(0,0,43,gold,"FFDE5C",2);
        D(0,0,33,"FFBC00:FF9900",brass,2);
        Text("G",0,2,49,brass);Text("G",0,-1,49,"FFFF96");
        L("M-34 -16Q-29 -28 -16 -34",white,4);
    }
    static void PassBase(){
        P("M-45 -26H45V-9Q30 0 45 9V26H-45V9Q-30 0 -45 -9Z",pinkTicket,ink,4);
        L("M-38 -20H38 M-38 20H38",shine,2.6);
    }
    static void Pass(){
        PassBase();
        P("M-6 -18L0 -6 13 -5 3 4 6 17 -6 11 -18 17 -15 4 -25 -5 -12 -6Z",white);
        for(int k=-1;k<=1;k++)Line(23,12*k-2,23,12*k+2,ink,3);
    }
    static void RewardBadge(bool ticket,double x,double y,double scale){
        G(x,y,scale,ticket?-23:0,()=>{if(ticket)Pass();else Coin();});
    }
    static void ShopThemes(Action<string,Action> item){
        item("Classic",()=>{
            D(60,60,51,"4165A4:1C284A",ink,3);Twinkle(83,27,9,gold);Twinkle(23,61,6,aqua);
            R(18,73,84,24,9,ocean,ink);R(18,66,84,19,9,aqua,ink);
            R(66,57,24,13,6,gold,ink,2);D(47,74,10,ink);Line(47,71,39,40,ink,13);
            Line(47,71,39,37,cream,7);Pearl(37,36,18,scarlet);
        });
        item("Midnight",()=>{
            D(60,60,51,"7736B5:261543",ink,3);
            P("M66 22 C26 20 13 85 64 89 Q91 87 95 62 C66 78 42 39 66 22Z",gold);
            Twinkle(82,42,12,white);Twinkle(46,92,8,aqua);Twinkle(26,39,5,white);
        });
        item("Lagoon",()=>{
            D(60,60,51,"00DACE:164581",ink,3);
            D(70,54,28,gold);
            P("M11 71Q33 53 57 69T108 68 Q94 107 60 110Q27 109 11 71Z",ocean);
            L("M15 69Q35 55 57 69T104 70",cream,5);
            L("M33 85Q45 77 55 84T84 88",aqua,5);Twinkle(30,43,8,white);
        });
        item("Forest",()=>{
            D(60,60,51,"45D890:0B5547",ink,3);D(78,37,14,gold);
            for(int i=0;i<2;i++)G(i==0?76:43,i==0?71:61,i==0?.76:1,0,()=>{
                R(-6,18,12,20,2,"BD572D",ink,2);
                P("M0 -37L20 -7H13L25 9H17L29 26H-29L-17 9H-25L-13 -7H-20Z",i==0?aqua:green,ink,2);
            });
            Twinkle(87,79,7,white);
        });
    }
}
