using System;
public static partial class PocketArt {
    public static void PairSet(string path){
        folder=path;
        System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
        for(int i=0;i<28;i++){
            int id=i;
            Glyph("Pairs/"+id,()=>G(50,50,1,0,()=>PairFace(id)));
        }
    }
    static void PairFace(int id){
        const string pink="FFACDA:FF237E",stem="235A22",choc="883922",lime="BDFA38:55B90B";
        switch(id){
        case 0: D(0,6,34,red,ink);L("M0 -25 L-8 -38",stem,5);O(10,-30,15,7,green,ink,2);O(-15,-6,7,10,shine);break;
        case 1: P("M-40 -15 H40 Q35 35 0 37 Q-35 35 -40 -15Z",green,ink);P("M-36 -15H36 Q29 28 0 28 Q-29 28 -36 -15",white);P("M-34 -15H34 Q27 23 0 23 Q-27 23 -34 -15",scarlet);for(int j=-1;j<=1;j++)O(j*17,6-j*j*8,2,4,ink);break;
        case 2: L("M-24 10 Q-1 -10 7 -35 Q28 -11 19 19",stem,5);O(20,-31,15,7,lime,ink,2);Pearl(-19,12,18,scarlet);Pearl(19,22,17,scarlet);break;
        case 3: O(0,6,30,36,pink,ink);O(-14,3,10,17,shine);G(16,-26,.7,23,()=>Leaf(green));break;
        case 4: D(0,0,37,choc,ink);D(0,0,32,lime);D(0,0,14,cream);for(int i=0;i<12;i++)G(0,0,1,i*30,()=>O(0,21,2,4,ink));break;
        case 5: G(0,0,1,38,()=>P("M0 -43 Q4 -34 15 -30 C34 -22 34 22 15 30 Q4 34 0 43 Q-4 34 -15 30 C-34 22 -34 -22 -15 -30 Q-4 -34 0 -43Z",gold,ink));O(-12,-6,5,11,shine);break;
        case 6: P("M-33 13 Q-33 0 -19 -14 Q-15 -35 0 -35 Q15 -35 19 -14 Q33 0 33 13 C33 48 -33 48 -33 13Z",lime,ink);L("M0 -31L9 -43",choc,5);O(-13,6,6,12,shine);break;
        case 7: G(0,-24,.95,0,()=>Leaf(green));for(int k=0;k<3;k++)for(int j=0;j<=k;j++)Pearl(j*24-k*12,29-22*k,13,plum);break;
        case 8: P("M0 -25 C-54 -49 -41 25 -15 35 Q0 29 15 35 C41 25 54 -49 0 -25Z",scarlet,ink);L("M0 -22L-4 -39",choc,5);O(14,-31,13,7,green,ink,2);O(-21,-7,5,10,shine);break;
        case 9: P("M0 42 Q-10 42 -30 6 C-53 -50 53 -50 30 6 Q10 42 0 42Z",scarlet,ink);P("M0 -29 L20 -39 14 -28 34 -20 10 -18 0 -6 -9 -18 -33 -21 -14 -29 -23 -39Z",green,ink);for(int i=-1;i<=1;i++)O(i*16,14-15*i*i,3,5,gold);break;
        case 10: case 11: case 12: case 13:
            int petals=id==10?5:id==11?12:id==12?7:9;
            for(int j=0;j<petals;j++)G(0,0,1,j*360.0/petals,()=>O(0,-24,83.0/petals,18,id==10?pink:id==11?gold:id==12?cream:plum,ink,2));
            D(0,0,id==11?20:12,id==11?choc:id==13?aqua:gold,ink,2);break;
        case 14: L("M0 35V-10",stem,7);P("M0 34 Q-35 36 -36 5 Q-10 5 0 34 M0 34 Q35 36 36 5 Q10 5 0 34",lime,ink);
            P("M-29 -38 L-11 -23 0 -42 12 -22 29 -38 Q33 8 0 8 Q-32 8 -29 -38",pink,ink);break;
        case 15: O(-12,11,15,30,lime,ink);O(11,11,15,30,green,ink);
            for(int i=0;i<5;i++)D((i%2==0?9:-9),i*10-33,11,plum,ink,2);break;
        case 16: L("M-20 -4 L4 38 22 -4",stem,8);
            for(int i=-1;i<=1;i++)G(i*23,-24+13*i*i,.81,0,()=>{D(0,0,22,i==0?scarlet:i==1?gold:pink,ink);D(0,0,8,white);});
            P("M0 19L-21 7V31L0 19 21 7V31Z",red,ink);break;
        case 17: L("M0 34V-5",stem,6);O(14,22,17,9,lime,ink);
            D(0,-11,30,scarlet,ink);L("M-23 -2 Q13 14 18 -15 C20 -39 -27 -31 -13 -10 Q-6 -2 4 -12",ink,4);break;
        case 18: G(0,0,1.8,0,()=>Drop(aqua));break;
        case 19: G(0,0,1.8,0,()=>Fire(red));G(0,12,.76,0,()=>Drop(gold));break;
        case 20: G(0,0,2,0,()=>Heart(scarlet));O(-17,-12,6,4,white);break;
        case 21: G(0,0,1.7,0,Crown);break;
        case 22: G(0,0,1.75,0,()=>Note(plum));break;
        case 23: G(0,0,1.8,0,()=>Bolt(gold));break;
        case 24: G(0,0,1.22,0,Fox);break;
        case 25: G(0,0,1.9,0,()=>Leaf(green));break;
        case 26: P("M0 -40 L11 -14 42 -11 18 10 25 39 0 24 -25 39 -18 10 -42 -11 -11 -14Z",gold,ink);break;
        case 27: P("M18 -39 C-53 -39 -49 51 14 39 Q34 35 40 12 C-1 28 -27 -17 18 -39",gold,ink);Twinkle(20,-12,16,white);break;
        }
    }
}
