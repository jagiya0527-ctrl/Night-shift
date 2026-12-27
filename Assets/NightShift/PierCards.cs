using UnityEngine;
using static UnityEngine.Mathf;
public partial class Pier {
    Texture2D art;
    bool Tile(float x,float y,float w,float h,int icon,string title,string hint,bool selected=false){
        if(!art)art=Resources.Load<Texture2D>("PierActions");
        Rect area=new Rect(x,y,w,h);
        bool hover=area.Contains(Event.current.mousePosition);
        float lift=ButtonMotion(area,hover);y-=lift;
        Box(x,y,w,h,hover?C(0x4c3928):selected?C(0x234941):C(0x1c2a32));
        float side=Min(h-6,72);
        if(art)GUI.DrawTextureWithTexCoords(new Rect(x+3,y+3,side,side),art,new Rect(icon%4*.25f,.75f-icon/4*.25f,.25f,.25f));
        float tx=x+side+10;
        L(tx,y+h/2-(hint==""?13:26),title,h<50?13:16,hover?gold:Color.white,true);
        if(hint!="")L(tx,y+h/2,hint,13,soft);
        Box(x,y+h-3,w,3,hover?gold:selected?mint:C(0x34454d));
        return GUI.Button(area,"",GUIStyle.none);
    }
    void Meter(int i,string title,int n){
        float x=392+i*110;
        L(x,31,title+"  "+n,14,soft);
        Box(x,62,95,5,C(0x34454d));Box(x,62,.95f*n,5,n<30?gold:mint);
    }
    void Hub(){
        Panel(24,18,1232,92);
        L(40,26,(home?"BLOCK C":"PIER 09")+"    /    DAY "+r.Day+"    "+r.Period.ToUpper(),15,mint,true);
        L(40,55,r.alias+"   $"+r.cash+"   /   "+r.Mood,18,null,true);
        Meter(0,"Energy",r.energy);Meter(1,"Food",r.food);Meter(2,"Hygiene",r.hygiene);
        Meter(3,"Social",r.social);Meter(4,"Fun",r.fun);Meter(5,"Comfort",r.comfort);
        L(392,73,r.Job+"   /   "+r.work+" shifts      Mina "+r.bond+"      "+classes[r.style]+"  Lv "+r.Level+"   "+r.xp+" XP   "+r.wins+"W "+r.losses+"L",14);
        L(1060,26,"Rent $60 in "+(9-r.slot%9)+" blocks",14,gold);
        if(!home && B(1060,57,174,"Profile",false,36)){editing=true;mode=Mode.Create;yaw=64;return;}
        if(home){
            if(B(1060,57,108,autoLabels[autonomy],autonomy>0,36))CycleAuto();
            if(B(1174,57,66,"Stop",false,36)){CancelRoutine();gesture=-1;}
            if(Tile(570,119,137,48,4,"T   Lab","")){StartMatch(true);return;}
            if(Tile(715,119,141,48,5,"F   Bout","")){StartMatch(false);return;}
            if(B(864,119,182,"Profile",false,48)){Travel();editing=true;mode=Mode.Create;yaw=64;return;}
            if(tasks.Count==0||automatic)LifeOverlay();
        }
        Panel(24,119,534,45);L(40,128,r.Schedule,15,soft);
        Panel(24,539,1232,68);
        L(40,542,note,16,mint,true);
        if(home){
            L(40,573,tasks.Count>0?"Routine    /    "+string.Join("   >   ",tasks.ConvertAll(a=>routineNames[a-14])):"WASD   Walk     E   "+(pos.x>2.8f&&Abs(pos.z)<.5f?"Leave":routineNames[Nearby-14])+"     /     Choose up to four tasks. Each takes one block except sleep.     T   Lab     F   Bout",15,soft);
            Box(24,603,1232*Clamp01(progress),4,gold);
            for(int i=0;i<5;i++)
                if(Tile(24+i*207,617,197,79,icons[i],routineNames[i],i==0?r.SleepBlocks+" to morning":i==4?"Night only":effects[i]))QueueTask(i+14);
            if(Tile(1059,617,197,79,11,"Pier 09","Leave home"))Travel();
        }else{
            LifeOverlay();
            L(40,573,"WASD   Walk     E   "+(pos.x<-1?"Work shift":pos.x>1?"Rest":"Practice")+"     /     Shift costs 25 energy and 15 food.    "+(r.Rank==2?"Top rank":(3-r.work%3)+" shifts to promotion")+"     /     Activities take one block.",15,soft);
            if(Tile(24,617,167,79,0,"Shift","+$"+r.Wage))Action(0);
            if(Tile(199,617,155,79,1,"Meal","Free"))Action(1);
            if(Tile(362,617,154,79,2,"Rest","Energy"))Action(2);
            if(Tile(524,617,180,79,3,"Coffee",r.bond+(r.skill==1?2:1)>=3?"Mina +$25":"Mina"))Action(3);
            if(Tile(712,617,178,79,6,"Home","Block C",true))Travel();
            if(Tile(898,617,164,79,4,"T   Lab","Free"))StartMatch(true);
            if(Tile(1070,617,186,79,5,"F   Bout","$45 - 110"))StartMatch(false);
        }
    }
}
