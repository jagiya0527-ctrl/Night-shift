using UnityEngine;

public partial class Pier
{
    bool phoneOpen;
    int phonePage;
    static readonly string[] phoneTabs={"Club","Home","Gym"};

    // The entire phone stays in the open strip between the two HUD panels.
    void LifeOverlay()
    {
        if(Tile(1060,119,196,48,7,phoneOpen?"Close phone":"Phone",""))
            {Interrupt();phoneOpen=!phoneOpen;React(19);}
        if(!phoneOpen)return;
        Panel(860,176,396,346);
        for(int i=0;i<3;i++)
            if(Tile(876+124*i,186,116,43,12+i,phoneTabs[i],"",phonePage==i)){phonePage=i;React(19);}

        switch(phonePage)
        {
            case 0:
                L(878,235,"LOW TIDE    /    Nightclub",18,mint,true);
                L(878,264,"Aya   "+r.aya+" trust      Events hosted   "+r.events,15,soft);
                Row(298,"Meet Aya   -$10","+"+(r.skill==1?2:1)+" trust",6);
                Row(355,"Host   +$"+r.ClubPay,r.aya<3?"Requires 3 trust":"-25 energy, -15 food",7);
                Row(412,"Roll dice   $10","1-3 lose $10, 4-6 win $10",8);
                L(878,472,"One block each   /   In-game cash only",15,gold);
                break;
            case 1:
                L(878,235,"BLOCK C    /    Your apartment",18,mint,true);
                L(878,264,"Equipment    "+((r.kitchenette?1:0)+(r.prepTable?1:0)+(r.mat?1:0))+" of 3 installed",15,soft);
                Row(298,"Kitchen   $150","Rest also fills food",9,r.kitchenette);
                Row(355,"Prep table   $240","+$12 per diner shift",10,r.prepTable);
                Row(412,"Mat   $100","Half drill energy cost",11,r.mat);
                L(878,472,"Instant delivery   /   Permanent upgrades",15,gold);
                break;
            default:
                L(878,235,"PIER 09    /    Training",18,mint,true);
                L(878,264,"Leon   "+r.leonTrust+" trust      "+(75-r.xp%75)+" XP to next level",15,soft);
                Row(298,"Watch tape","+"+(r.skill==1?2:1)+" Leon trust",13);
                Row(355,"Drills   +"+r.DrillXP+" XP","-"+r.DrillCost+" energy, -10 food",12);
                L(878,410,r.leonTrust>=3?"Coaching active   /   +10 drill XP":"Reach 3 trust for +10 XP per drill",15,gold);
                L(878,470,"One block each   /   Frame lab stays free",15,soft);
                break;
        }
    }
    void Row(int y,string title,string effect,int id,bool owned=false)
    {
        if(owned)L(878,y+6,"Installed",16,mint,true);
        else if(Tile(876,y,158,45,id==8?15:id==6?12:id==7?0:id==9?1:id==10?13:14,title,""))Action(id);
        L(1040,y+6,effect,15,soft);
    }
}

