using System;
public static partial class PocketArt {
    static void Motif(int id){
        if (id==0) Fox();
        if (id==1){
            for(int i=0;i<8;i++)G(0,0,1,45*i,()=>P("M0 -35 Q17 -15 0 -4 Q-17 -15 0 -35Z",plum,ink,2));
            D(0,0,16,gold,ink,2);Twinkle(0,0,12,white);
        }
        if(id==2){
            P("M-26 -2 L-28 -25 -11 -16 Q0 -19 11 -16 L28 -25 26 -2 Q34 24 0 25 Q-34 24 -26 -2Z",scarlet,ink,3);
            P("M-21 -16L-15 -13 -20 -8Z M21 -16L15 -13 20 -8Z",white);
            L("M-17 1Q-12 -5 -7 1 M7 1Q12 -5 17 1",ink,3);
            O(0,10,13,8,white);D(0,6,3,ink);L("M-6 11Q-3 14 0 10 Q4 14 6 11",ink,2);
            L("M-18 8L-34 6 M-17 12L-33 15 M18 8L34 6 M17 12L33 15",cream,2);
        }
        if(id==3){
            P("M-31 -8L-16 -25H16L31 -8 0 30Z",aqua,ink,3);
            P("M-31 -8H31L0 30Z",blue);P("M-14 -8 L0 -25 14 -8 0 29Z",aqua);
            L("M-27 -8H27 M-14 -8L0 -23 14 -8",white,2);
            Twinkle(17,-18,11,white);Twinkle(-17,15,6,white);
        }
    }
    static void Suit(int i,string c){
        if(i==0){D(0,-9,10,c);D(-10,5,10,c);D(10,5,10,c);P("M0 -4 L-8 19 H8Z",c);}
        if(i==1)P("M0 -22 L17 0 0 22 -17 0Z",c);
        if(i==2)Heart(c);
        if(i==3)Spade(c);
    }
    static void Cards(){
        string[] accents={gold,"EA91FF:B04AFF","FFB849:FF6726",aqua};
        string[] fields={"5224C9:140763","0036CA:230875","9D0717:4A041C","007ECD:130374"};
        for(int i=0;i<4;i++){
            Output("Cards/Back"+i,100,150,3,()=>{
                R(1.5,1.5,97,147,10,fields[i],accents[i],3);
                R(7,7,86,136,6,null,"64FFFFFF",1.6);
                for(int k=-2;k<=2;k++){
                    double x=50+k*15;
                    Twinkle(x,20+Math.Abs(k)*2,k==0?8:4,k==0?white:accents[i]);
                    Twinkle(x,130-Math.Abs(k)*2,k==0?8:4,k==0?white:accents[i]);
                }
                P("M50 30L90 75 50 120 10 75Z",dark,accents[i],2);
                D(50,75,33,"161A40",accents[i],2);G(50,75,.91,0,()=>Motif(i));
            });
            for(int suit=0;suit<4;suit++){
                Output("Cards/Suit"+i+"_"+suit,100,150,3,()=>{
                    G(82,17,.45,0,()=>Suit(suit,white));
                    G(50,89,1,0,()=>{
                        if(i==1)for(int j=0;j<8;j++)G(0,0,1,45*j,()=>P("M0 -40Q9 -35 0 -28Q-9 -35 0 -40Z","99FFFFFF"));
                        if(i==2){L("M-22 -10L-27 -31 -8 -20 M22 -10L27 -31 8 -20",white,4);}
                        if(i==3){P("M0 -38 L33 0 0 38 -33 0Z",null,white,3);}
                        G(0,1,i==0?1.42:1.06,0,()=>Suit(suit,"FFFFFF:C7C7EB"));
                        if(i==0)Twinkle(24,-25,6,white);
                        if(i==2){O(-6,0,2.5,4,ink);O(6,0,2.5,4,ink);L("M-3 6Q0 9 3 6",ink,2);}
                    });
                    R(32,137,36,3,1.5,"80FFFFFF");
                });
            }
        }
        for(int r=1;r<=13;r++){
            string val=r==1?"A":r==11?"J":r==12?"Q":r==13?"K":r.ToString();
            Output("Cards/Rank"+r,100,150,3,()=>{
                Text(val,r==10?25:17,18,29,white);
                if (r>=11)G(50,52,.34,0,()=>Crown());
            });
        }
    }
    static void Controls(){
        Action<string,Action> Add=(name,fun)=>Glyph("UI/"+name,fun);
        Add("home_48",()=>{
            P("M6 46L46 10Q50 6 54 10L94 46Q98 53 89 57L82 52V86Q82 92 76 92H60V65H40V92H24Q18 92 18 86V52L11 57Q2 56 6 46Z",white);
            D(50,43,8,ink);
        });
        Add("info_48",()=>{L("M34 86 L19 92 21 77 A40 40 0 1 1 34 86Z",white,9);D(50,31,6,white);R(45,44,10,28,4,white);});
        Add("pause_48",()=>{R(19,12,23,76,10,white);R(58,12,23,76,10,white);});
        Add("right_48",()=>P("M21 18 Q21 6 33 13 L88 44 Q97 50 88 56 L33 87 Q21 94 21 82Z",white));
        Add("left_48",()=>P("M79 18 Q79 6 67 13 L12 44 Q3 50 12 56 L67 87 Q79 94 79 82Z",white));
        Add("up_48",()=>{L("M14 59L50 23 86 59 M31 77L50 58 69 77",white,13);});
        foreach(string n in new[]{"redo_48","reset_48","undo_48"})
            Add(n,()=>{L("M18 37 Q41 4 72 27 A34 34 0 1 1 26 77 M14 12V40H42",white,11);});
        Add("tick_48",()=>L("M13 52L39 77 87 22",white,15));
        Add("cross_48",()=>L("M20 20L80 80 M80 20L20 80",white,14));
        Add("backspace_48",()=>{L("M30 20H91V80H30L6 50Z M48 37L74 63 M48 63L74 37",white,8);});
        Add("checkbox_off_l_48",()=>R(12,12,76,76,16,null,white,7));
        Add("checkbox_on_48",()=>{R(12,12,76,76,16,null,white,7);L("M29 51L44 65 71 34",white,9);});
        Add("star_48",()=>P("M50 2 Q54 2 65 32 L95 36 Q100 38 95 44 L73 64 78 93 Q77 98 71 95 L50 82 26 95 Q20 98 20 91 L25 64 4 44 Q-1 37 6 36 L36 32Q46 2 50 2Z",white));
        Add("ticket_48",()=>G(50,50,1,-31,()=>{
            P("M-44 -23 Q-44 -29 -38 -29 H38 Q44 -29 44 -23 V-10 A10 10 0 0 0 44 10 V23 Q44 29 38 29 H-38 Q-44 29 -44 23 V10 A10 10 0 0 0 -44 -10Z M-7 -18L-21 1H-10L-13 17 4 -3H-7Z M15 -24H20V-13H15Z M15 -6H20V6H15Z M15 13H20V24H15Z",white);
        }));
        Add("coin_48",()=>{D(50,50,46,gold,ink,3);D(50,50,35,null,"FF6800",6);G(50,50,1.3,0,()=>Bolt("AE531B"));Twinkle(74,18,10,white);});
        Add("human_96",()=>{D(50,30,21,white);P("M12 89 Q12 56 50 56 Q88 56 88 89Z",white);L("M39 68L50 76 61 68",ink,4);});
        Add("bot_96",()=>{D(50,11,8,white);Line(50,12,50,30,white,6);R(11,25,78,60,17,white);R(21,37,58,31,12,ink);D(36,52,6,white);D(64,52,6,white);R(1,42,7,28,3,white);R(92,42,7,28,3,white);});
        Add("list_48",()=>{for(int i=0;i<3;i++){D(15,21+i*29,7,white);R(33,16+i*29,58,10,5,white);}});
        Add("book_48",()=>L("M50 25Q34 13 9 16V78Q34 75 50 85Q65 75 91 78V16Q65 13 50 25V84",white,7));
        Add("stopwatch_48",()=>{D(50,57,34,null,white,8);L("M50 38V56L63 66 M40 8H60 M50 9V21 M76 31L85 22",white,8);});
        Add("wand_48",()=>{L("M13 88L61 40",white,12);Twinkle(71,25,21,white);Twinkle(81,61,11,white);Twinkle(34,25,10,white);});
    }
    static void Pieces(){
        Glyph("Tile",()=>{R(1,1,98,98,17,"FFFFFF:CECEDD");R(4,4,92,84,15,"FFFFFF:EDEDF5");L("M11 21 Q11 10 23 10H54",white,4);});
        Glyph("Stone",()=>{D(50,50,50,"FFFFFF:A4A4BD");D(50,46,44,"FFFFFF:DDDEEF");O(34,22,13,6,white);});
        Glyph("Hub",()=>{D(50,50,50,"FFFFFF:B2A6CA");D(50,50,44,null,white,2);for(int i=0;i<12;i++) G(50,50,1,i*30,()=>Line(0,-41,0,-38,"90FFFFFF",2));});
        Glyph("Bubble",()=>{D(50,50,50,"FFFFFF:AFA7D1");D(50,46,43,"FFFFFF:DFDEF6");L("M16 39Q23 17 45 14",white,6);D(76,74,5,white);});
        Output("Balloon",90,100,2,()=>{P("M45 80L34 99H56Z","C3BED5");O(45,44,44,44,"FFFFFF:B2A4C8");L("M13 40 Q16 17 39 12",white,6);D(67,60,5,white);});
        Glyph("Arrow",()=>P("M4 5L98 50 4 95 24 50Z",white));
        Glyph("Down",()=>G(50,50,2.1,0,()=>Buddy(gold,true)));
        Output("Jump",56,96,3,()=>{R(1,1,54,94,14,scarlet);R(7,16,45,28,11,ink);O(23,29,4,7,white);O(42,29,4,7,white);G(27,69,.78,0,()=>Bolt(gold));L("M10 10L23 10",shine,4);});
        Glyph("Box",()=>{R(1,1,98,98,12,"FFFFFF:C1BED4");Twinkle(50,50,26,"83FFFFFF");R(9,9,82,82,8,null,"AAFFFFFF",3);});
        for(int i=0;i<8;i++)Glyph("Beat"+i,()=>G(50,50,1.34,0,()=>{
            if(i==0)G(0,0,1.4,0,()=>Note(aqua));
            if(i==1){D(0,0,33,scarlet);D(0,0,23,null,white,5);D(0,0,10,white);}
            if(i==2){D(0,0,26,plum);G(0,0,1,-30,()=>O(0,0,36,11,null,gold,4));}
            if(i==3)G(0,0,1.5,0,()=>Bolt(gold));
            if(i>=4)Motif(i-4);
        }));
        for(int i=1;i<=6;i++)Glyph("Orb"+i,()=>G(50,50,1.45,0,()=>{
            if(i==1)Fire(ink);if(i==2)Leaf(ink);if(i==3)Drop(ink);
            if(i==4){D(0,0,12,ink);for(int j=0;j<8;j++)G(0,0,1,j*45,()=>Line(0,-18,0,-23,ink,4));}
            if(i==5)P("M0 -22 A22 22 0 1 0 22 6 Q-11 13 0 -22",ink);
            if(i==6){D(0,0,20,null,ink,4);L("M0 -13V0L10 6",ink,4);}
        }));
        Glyph("Hoof",()=>{L("M31 18C-30 122 130 122 69 18",white,18);L("M20 14H39 M61 14H80",white,10);D(32,71,4,ink);D(68,71,4,ink);});
        Glyph("Gem",()=>{G(50,50,1.32,0,()=>Motif(3));});
    }
    static void Characters(){
        for(int i=0;i<4;i++)Glyph(i<2?(i==0?"People":"Woman"):(i==2?"Alien":"AlienWoman"),()=>{
            R(33,62,14,34,6,deep);R(54,62,14,34,6,deep);
            R(28,90,20,7,3,cream);R(54,90,20,7,3,cream);
            G(50,43,1.14,0,()=>Kid(i>=2,i%2==1));
            if(i==3)Twinkle(50,23,6,scarlet);
        });
        Glyph("House",()=>{
            R(73,13,11,44,1,red,ink,1);R(71,10,15,6,1,cream,ink,1);
            R(13,45,74,40,2,"FFF3BF:F3AB65",ink,1.4);
            P("M9 46L50 14 91 46Z",blue,ink,1.6);L("M6 47L50 12 94 47",red,6);
            D(50,33,7,aqua,cream,2);L("M50 27V39 M44 33H56",white,1);
            R(13,45,74,5,1,cream);R(60,57,21,28,5,"88476C:503260",white,1.4);D(65,72,1.7,gold);
            for(int i=0;i<2;i++){
                int x=20+i*19;R(x,58,14,15,1,aqua,white,1.6);Line(x+7,59,x+7,72,white,1);Line(x,65,x+14,65,white,1);
            }
            R(9,84,82,4,2,green);
        });
        for(int k=0;k<8;k++){
            bool duck=k==5||k==6;
            string[] files={"DinoIdle","DinoBlink","DinoAir","DinoLeft","DinoRight","DinoDuckLeft","DinoDuckRight","DinoDead"};
            Output(files[k],duck?118:88,94,1,()=>{
                int y=duck?32:0;
                G(0,y,1,0,()=>{
                    double v=duck?0:32;
                    P("M3 18Q26 42 43 14L57 35 Q27 57 3 18Z",green,ink,2);
                    R(24,14,40,36,16,green,ink,2);
                    if(!duck){O(40,51,20,20,green);O(48,53,12,15,cream);}
                    double foot=duck?56:88;
                    int run=k==3||k==5?1:k==4||k==6?-1:0;
                    Line(33,40+v*.6,30-run*10,foot-(k==2?13:0),green,13);
                    Line(51,40+v*.6,54+run*10,foot-(k==2?10:0),aqua,12);
                    R(26-run*10,foot-3-(k==2?13:0),18,8,4,green);
                    R(50+run*10,foot-3-(k==2?10:0),18,8,4,aqua);
                    G(duck?85:55,duck?27:31,.78,0,()=>Dinos(k==1||k==7));
                    if(!duck){
                        P("M29 18Q29 0 39 0H65Q73 0 75 10L85 13V16H41Z",scarlet,ink,2);
                        R(36,0,33,4,2,"FF6750");
                        Line(46,15,83,15,gold,4);
                        Twinkle(58,7,6,white);
                    }
                });
            });
        }
        for(int i=0;i<2;i++)Output(i==0?"DinoWingUp":"DinoWingDown",92,80,1,()=>{
            P("M5 43 L22 31 Q39 18 51 35L87 24 74 42 89 51 56 51Q30 65 20 47Z",plum,ink,3);
            P("M2 44 L22 36 19 48Z",gold);D(29,36,5,white);D(28,36,3,ink);
            P(i==0?"M37 40Q42 6 83 2L62 18H74L47 43Z":"M35 39Q30 68 15 75L23 81 H65L57 71L75 74L51 40Z",scarlet,ink,2);
        });
        for(int i=0;i<2;i++)Output(i==0?"CactusLarge":"DinoPair",i==0?48:68,i==0?100:70,1,()=>{
            for(int j=0;j<=i;j++)G(i==0?0:34*j,0,i==0?1:.7,0,()=>{
                R(14,6,20,94,10,green,ink,2);L("M18 63Q6 62 6 53V37 M30 49Q42 48 42 35V25",green,10);
                Line(21,28,21,86,shine,3);Twinkle(23,10,10,scarlet);
            });
        });
    }
    static void Extras(){
        Output("Race",960,1280,1,()=>{
            for(int frame=0;frame<12;frame++){
                double angle=frame*Math.PI/6;
                double lift=6*Math.Cos(angle*2);
                G(frame%3*320+153,frame/3*320+170+lift,1,0,()=>{
                    for(int i=0;i<4;i++){
                        bool front=i%2==1;
                        double a=angle+(front?2.1:0)+(i<2?Math.PI:0);
                        double x=front?42:-50;
                        double foot=x+45*Math.Sin(a),y=95-lift-36*Math.Max(0,Math.Cos(a));
                        double knee=x+(foot-x)*.5+(front?1:-1)*(10+14*Math.Max(0,Math.Cos(a)));
                        var tint=i<2?"9441FF":"E8E9FF";
                        Line(x,9,knee,50,tint,19);
                        Line(knee,50,foot,y,tint,12);
                        Line(foot-1,y,foot+10,y+2,deep,13);
                    }
                    G(-51,-13,1,9*Math.Sin(angle),()=>P("M0 0 C-42 -24 -42 20 -85 16 Q-43 55 -20 14 L-6 17Z",plum,ink,3));
                    O(0,0,75,36,cream,ink,3);
                    P("M24 -15Q35 -51 67 -73 L92 -45 67 12 45 19Z",cream);
                    G(87,-56,1.34,3*Math.Sin(angle),()=>HorseHead());
                    P("M-41 -33 Q-13 -26 22 -34 L13 -6Q-10 9 -34 -6Z",scarlet,ink,3);
                    Twinkle(-11,-18,12,white);
                    D(-50,-7,4,plum); D(-59,-16,3,blue);
                });
            }
        });
        Output("Road",396,54,2,()=>{
            R(0,17,396,14,0,"1841E4:37477F");R(0,15,396,5,0,aqua);
            for(int i=0;i<14;i++) R(8+28*i,34+(i%3)*4,10+(i%4)*2,3,1.5,"7797CA");
            for(int i=0;i<3;i++)G(47+113*i,14,.6,0,()=>{L("M-10 -7L0 0 9 -14 M0 0L-4 -16",green,4);});
        });
        Output("BeatBoard",720,640,1,()=>{
            L("M360 5 L85 163 V478 L360 636 635 478V163Z M85 163L360 321 635 163 M360 321V636","8690E0",7);
            L("M223 86L497 242V558 M497 86L223 242V558 M85 321L360 480 635 321","5880B2",5);
            foreach(int x in new[]{85,360,635})D(x,x==360?321:163,8,aqua);
            D(360,480,6,scarlet);D(360,162,6,gold);
        });
        Output("Cloud",92,27,2,()=>P("M4 25 Q1 16 19 15 Q25 1 39 8 Q58 -8 71 13 Q90 13 91 25Z",cream));
        Output("Sand",2400,24,1,()=>{R(0,2,2400,4,0,gold);for(int i=0;i<95;i++)R(i*25,10+(i%4)*3,7+i%7,3,1,"CA684F");});
        Glyph("Hint",()=>{P("M36 63 Q-2 21 48 9 Q97 14 65 62 L63 70 H37Z",white);R(37,78,26,7,3,white);R(41,89,18,6,3,white);L("M40 40L50 50 60 40 M50 50V64",ink,5);});
        Glyph("Spark",()=>G(50,50,1.55,0,()=>Bolt(white)));
    }
}
