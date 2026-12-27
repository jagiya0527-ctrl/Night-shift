using System;
[Serializable]
public class Resident {
    public string alias="Morgan";
    public int skin=2,shirt,hair=1,build=1,style,skill;
    public int cash=120,slot,energy=85,food=80,bond,work,xp,wins,losses;
    public int aya,leonTrust,events;
    public int hygiene=85,fun=70,social=70,comfort=80;
    public bool kitchenette,prepTable,mat;
    static readonly Random dice=new Random();
    public int ClubPay=>80+Math.Min(events,5)*8;
    public int DrillCost=>mat?10:20;
    public int DrillXP=>20+(skill==2?10:0)+(leonTrust>=3?10:0);
    public int Day=>1+slot/3;
    public int Rank=>Math.Min(2,work/3);
    public int Wage=>55+25*Rank+(skill==0?15:0)+(prepTable?12:0);
    public string Job=>new[]{"Kitchen hand","Cook","Shift lead"}[Rank];
    public string Period=>new[]{"Morning","Afternoon","Night"}[slot%3];
    public int Level=>1+xp/75;
    public int SleepBlocks=>3-slot%3;
    public bool MinaFree=>slot%3==2;
    public string Schedule=>slot%3==0 ? "Mina at diner  /  Leon running  /  Aya asleep"
        : MinaFree ? "Mina free for dinner  /  Leon home  /  Aya at club"
        : "Mina shopping  /  Leon at gym  /  Aya rehearsing";
    public string Mood {
        get {
            if(energy<25)return "Exhausted";
            if(food<20)return "Hungry";
            if(hygiene<25)return "Grimy";
            if(social<25)return "Lonely";
            if(fun<25)return "Bored";
            if(comfort<25)return "Tense";
            return energy>=70&&food>=60&&fun>=60&&social>=60?"Upbeat":"Steady";
        }
    }

    // These needs affect mood only. Bout upkeep stays automatic even on a loss.
    void UpdateNeeds(int action,int blocks){
        if(action==4||action==5){
            hygiene=Math.Max(hygiene,75);fun=Math.Max(fun,70);
            social=Math.Max(social,65);comfort=Math.Max(comfort,75);
            return;
        }
        bool strenuous=action==0||action==7||action==12;
        hygiene=Math.Max(0,hygiene-4*blocks-(strenuous?10:0));
        fun=Math.Max(0,fun-5*blocks);
        social=Math.Max(0,social-4*blocks);
        comfort=Math.Max(0,comfort-4*blocks-(strenuous?8:0));
        switch(action){
            case 2:comfort=Math.Min(100,comfort+45);break;
            case 3:case 6:case 13:
                social=Math.Min(100,social+45);fun=Math.Min(100,fun+20);break;
            case 7:social=Math.Min(100,social+25);break;
            case 8:fun=Math.Min(100,fun+25);break;
            case 14:comfort=100;break;
            case 15:comfort=Math.Min(100,comfort+20);break;
            case 16:hygiene=100;comfort=Math.Min(100,comfort+30);break;
            case 17:fun=100;comfort=Math.Min(100,comfort+35);break;
            case 18:social=100;fun=Math.Min(100,fun+40);break;
        }
    }
    public string Do(int action){
        string s;
        switch(action){
            case 0:
                if(energy<25||food<15)return "Refuel first. The staff kitchen and bench are free.";
                s="Shift complete  +$"+Wage;cash+=Wage;
                int rank=Rank;work++;energy-=25;food-=15;
                if(rank!=Rank)s+="   /   Promoted to "+Job;
                break;
            case 1:food=100;energy=Math.Min(100,energy+10);s="Staff meal   /   Hunger satisfied";break;
            case 2:
                energy=100;s="Rested   /   Energy restored";
                if(kitchenette){food=100;s+="   /   Breakfast included";}
                break;
            case 3:
                bond+=skill==1?2:1;s="Coffee with Mina   /   Trust "+bond;
                if(bond>=3){cash+=25;s+="   /   Catering referral +$25";}
                break;
            case 4:case 5:
                bool won=action==4;
                if(won)wins++;else losses++;
                int purse=won?110:45, earned=(won?50:25)+(skill==2?10:0);
                xp+=earned;cash+=purse;energy=food=100;
                s=(won?"Victory":"Defeat")+"   /   +$"+purse+"   /   +"+earned+" XP";
                break;
            case 6:
                if(cash<10)return "Cover charge is $10.";
                cash-=10;aya+=skill==1?2:1;
                s="Met Aya at Low Tide   /   Trust "+aya+(aya>=3?"   /   Event shifts available":"");
                break;
            case 7:
                if(aya<3)return "Get to know Aya first. She hires at trust 3.";
                if(energy<25||food<15)return "Grab a meal and rest before the event.";
                s="Hosted an event   /   +$"+ClubPay;cash+=ClubPay;events++;energy-=25;food-=15;
                break;
            case 8:
                if(cash<10)return "The house takes $10 per roll.";
                int roll=dice.Next(1,7);
                cash+=roll>=4?10:-10;
                s="Rolled "+roll+(roll>=4?"   /   Won $10":"   /   Lost $10");
                break;
            case 9:case 10:case 11:
                int price=action==9?150:action==10?240:100;
                if(action==9?kitchenette:action==10?prepTable:mat)return "Already installed at home.";
                if(cash<price)return "Short by $"+(price-cash)+"   /   No purchase made";
                cash-=price;
                if(action==9)kitchenette=true;else if(action==10)prepTable=true;else mat=true;
                return "Installed at home   /   -$"+price;
            case 12:
                if(energy<DrillCost||food<10)return "Rest and eat before drills.";
                energy-=DrillCost;food-=10;xp+=DrillXP;
                s="Footwork drills   /   +"+DrillXP+" XP";
                break;
            case 13:
                leonTrust+=skill==1?2:1;
                s="Reviewed tape with Leon   /   Trust "+leonTrust+(leonTrust>=3?"   /   Coaching bonus active":"");
                break;
            case 14:
                energy=100;
                if(kitchenette)food=100;
                s=kitchenette?"Slept until morning with breakfast":"Slept until morning";
                break;
            case 15:
                food=100;energy=Math.Min(100,energy+10);
                s=kitchenette?"Made eggs on toast":"Breakfast at home";
                break;
            case 16:s="Hot shower   /   Hygiene restored";break;
            case 17:s="Watched a late ferry documentary   /   Fun restored";break;
            case 18:
                if(!MinaFree)return "Mina is busy. Invite her at night.";
                food=100;bond+=skill==1?2:1;
                s="Shared dinner with Mina   /   Trust "+bond;
                break;
            default:throw new ArgumentException();
        }
        int blocks=action==14?SleepBlocks:1;
        UpdateNeeds(action,blocks);
        int oldCycle=slot/9;
        slot+=blocks;
        if(slot/9!=oldCycle){int paid=Math.Min(60,cash);cash-=paid;s+="   /   Rent -$"+paid;}
        return s;
    }
}
