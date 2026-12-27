using UnityEngine;
using static UnityEngine.Mathf;

public partial class Pier {
    static readonly Color mint=C(0x81e3c8), gold=C(0xf5af67), soft=C(0xafc0c4), ink=C(0x10181d);
    static string Signed(int v)=>v>0?"+"+v:v.ToString();
    static void Box(float x,float y,float w,float h,Color c){
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    static void Panel(float x,float y,float w,float h){
        var c=ink;c.a=.95f;Box(x,y,w,h,c);Box(x,y,w,2,mint);
    }
    static GUIStyle Font(int size,Color color,bool bold=false){
        var s=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,alignment=TextAnchor.MiddleLeft};
        s.normal.textColor=color;
        return s;
    }
    static void L(float x,float y,string t,int size=16,Color? c=null,bool bold=false){
        GUI.Label(new Rect(x,y,900,size+12),t,Font(size,c??Color.white,bold));
    }
    bool B(float x,float y,float w,string t,bool primary=false,float h=38){
        var rect=new Rect(x,y,w,h);
        bool hover=rect.Contains(Event.current.mousePosition);
        float lift=ButtonMotion(rect,hover);rect.y-=lift;
        Box(x,y-lift,w,h,hover?gold:primary?mint:C(0x28383f));
        var s=Font(15,hover||primary?ink:Color.white,true);s.alignment=TextAnchor.MiddleCenter;
        GUI.Label(rect,t,s);return GUI.Button(new Rect(x,y,w,h),"",GUIStyle.none);
    }
    int Choice(int y,string title,int n,string[] labels){
        L(702,y+4,title,15,soft);
        if(B(854,y,42,"<"))n=(n+labels.Length-1)%labels.Length;
        L(916,y+4,labels[n],16,null,true);
        if(B(1156,y,42,">"))n=(n+1)%labels.Length;
        return n;
    }
    void Creator(){
        Panel(670,26,560,668);
        L(702,48,"PIER   09     /     RESIDENT FILE",15,mint,true);
        L(702,79,editing?"Edit profile":"Create your character",30,null,true);
        L(702,144,"NAME",15,soft);
        var s=new GUIStyle(GUI.skin.textField){fontSize=20,alignment=TextAnchor.MiddleLeft};
        r.alias=GUI.TextField(new Rect(854,138,344,39),r.alias,16,s);
        int hash=r.hair+10*r.build+100*r.skin+1000*r.shirt;
        r.skin=Choice(198,"Skin tone",r.skin,new[]{"01","02","03","04","05"});
        r.hair=Choice(246,"Hair",r.hair,new[]{"Shaved","Crop","Topknot"});
        r.build=Choice(294,"Build",r.build,new[]{"Lean","Regular","Broad"});
        r.shirt=Choice(342,"Kit",r.shirt,new[]{"Petrol","Oxblood","Coal","Bone","Navy"});
        if(hash!=r.hair+10*r.build+100*r.skin+1000*r.shirt)Style();
        r.style=Choice(408,"Class",r.style,classes);
        L(854,449,new[]{"O   Step hook  /  advancing mid","O   Sweep  /  risky low","Pick a class later in Profile"}[r.style],15,mint);
        r.skill=Choice(493,"Starting skill",r.skill,skills);
        L(854,534,new[]{"+$15 every shift","Double trust from coffee","+10 XP per paid bout"}[r.skill],15,mint);
        if(B(702,602,496,editing?"Save changes":"Move into Block C",true,52)){
            if(string.IsNullOrWhiteSpace(r.alias))r.alias="Morgan";
            Save();City();
        }
        if(B(190,620,72,"<"))yaw-=25;
        if(B(274,620,134,"Turn model"))yaw=64;
        if(B(420,620,72,">"))yaw+=25;
    }
    string Target=>new[]{"Idle","Stand guard","Low guard","Rising fist","Shin kick","Homing","Throw","Hook","Sparring"}[dummy];
    void FightUI(){
        bool lab=mode==Mode.Lab;
        Panel(26,20,1228,92);
        L(48,29,r.alias+"   /   "+(d.a.Armor?"ARMOR":d.a.motion==""?d.a.Phase:d.a.motion)+"   "+d.a.Left+"f left",17,null,true);
        L(780,29,"Leon   /   "+(d.b.Armor?"ARMOR":d.b.Phase)+"   "+d.b.Left+"f left",17,null,true);
        Box(48,71,450,11,C(0x394347));Box(48,71,4.5f*d.a.hp,11,mint);
        Box(780,71,450,11,C(0x394347));Box(1230-4.5f*d.b.hp,71,4.5f*d.b.hp,11,gold);
        L(48,82,d.a.Meter,13,mint,true);
        L(780,82,d.b.Meter,13,gold,true);
        L(554,30,lab?"LAB    /    60 Hz":"R"+round+"     "+CeilToInt(timer/60f)+"s",20,mint,true);
        L(554,65,lab?"Tick   "+d.tick:"Score   "+us+"  -  "+them,15,soft);
        if(d.tick<0)L(532,210,d.tick>=-Duel.OpeningTicks?"BUFFER   "+(-d.tick)+"f":"READY   "+(-d.tick)+"f",24,gold,true);
        if(breakTicks>0)L(544,157,roundText,26,gold,true);
        if(lab){
            if(B(26,124,202,"Tab   /   "+Target))dummy=(dummy+1)%9;
            if(B(238,124,132,freeze?"P   Resume":"P   Pause",freeze))freeze=!freeze;
            if(B(380,124,115,"N   Step")){freeze=true;Tick();}
            if(B(505,124,108,"R   Reset"))NewRound();
            if(B(622,124,140,slow?"Speed   0.25x":"Speed   1x",slow))slow=!slow;
            L(782,129,"Gap "+d.Gap+" cm    Reach "+Duel.moves[selected].reach+" cm",15);
        }
        if(lab){
            if(B(981,124,127,"M   Moves"))list=!list;
            if(!list&&B(26,175,155,rightStart?"V   Right side":"V   Left side",false,30)){rightStart=!rightStart;NewRound();}
            if(!list&&B(26,211,155,"Test at 25 HP",false,30))d.a.hp=25;
            if(!list){
                if(B(26,247,155,fullQueue?"B   Full queue":"B   Buffer 8f",false,30))BufferMode();
                if(B(26,283,155,"G   Round start",false,30))OpeningDrill();
                L(28,316,"Queued "+d.a.PendingCount+"   Expired "+d.a.Expired,13,mint);
            }
            Panel(26,469,1228,37);
            L(44,473,d.history,15,mint);
            L(480,473,"Command  "+d.command+"     /     "+d.combo+" hits     "+d.comboDamage+" damage",16);
            L(944,473,Duel.Track(selected)+"   /   "+(d.a.face==1?"D":"A")+" forward",15,gold);
            if(list){
                Panel(26,167,1228,298);
                L(44,434,"*  Focus on hit     /     E  Overdrive within 10s     /     Q  Last call at 25 HP or less     /     1+2  Break collar drop     /     b+2  Armor f7-19     /     b+3  Air spin",14,gold);
                L(44,410,"db   Low guard     /     df   Low parry     /     Release crouch + J or K   WS     /     Tap uf   Hop     /     b,b,ub   Wall leap",14,mint);
                for(int i=0;i<Duel.moves.Length;i++){
                    var v=Duel.moves[i];int x=44+403*(i/12),y=166+i%12*20;
                    L(x,y,Duel.notation[i],14,mint);L(x+102,y,v.name+(Duel.Engages(i)?" *":""),14);
                    L(x+224,y,"i"+v.start+"  "+Signed(v.hit)+"/"+(v.height=="Throw"?"-":Signed(v.block)),13,gold);L(x+316,y,Duel.Track(i),12,mint);
                }
            }
        }
        if(B(1118,124,136,"Esc   Exit"))City();
        Panel(26,510,1228,193);
        var m=Duel.moves[selected];
        L(45,519,m.name+"   /   "+m.height,18,mint,true);
        L(290,519,"Startup "+m.start+"    Active "+m.active+"    Recovery "+m.recovery+"    Hit "+Signed(m.hit)+"    Block "+Signed(m.block),16);
        L(886,519,d.a.id>=0?"Frame "+d.a.f+" / "+m.Total:"Ready in "+d.a.Left+"f",16,gold,true);
        for(int i=1;i<=m.Total;i++){
            float w=727f/m.Total;
            Box(48+(i-1)*w,562,w-2,14,i<m.start?C(0x729aad):i<m.start+m.active?gold:mint);
            if(d.a.id>=0&&d.a.f==i)Box(48+(i-1)*w,557,w-2,24,Color.white);
        }
        L(793,553,d.result+(d.last<0?"":"   f"+d.contact+"   "+Signed(d.adv)+" attacker"),15,gold,true);
        L(45,592,"A D  Walk / double dash    |    W S  Tap step / double hold circle    |    Shift + W  Jump    |    Shift + S  Crouch    |    Back  Cancel step    |    Space  Guard",15,soft);
        string[] buttons={"1   U   Left jab","2   J   Right cross","3   I   Left shin kick","4   K   Right rising kick",r.style==2?"No class":r.style==0?"O    Step hook":"O    Sweep"};
        for(int i=0;i<5;i++){
            int id=i==4?(r.style==1?6:5):i;
            if(B(46+i*240,640,228,buttons[i],id==selected))InputMove(id);
        }
        if(mode==Mode.Result){
            Panel(365,209,550,245);
            L(398,237,us>them?"Victory":"Defeat",30,null,true);
            L(398,299,note,16,mint);
            if(B(398,368,230,"Rematch",true))StartMatch(false);
            if(B(642,368,230,"Return home"))City();
        }
    }
    void OnGUI(){
        float scale=Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
        if(GUIFocusReset){GUI.FocusControl(null);GUIFocusReset=false;}
        if(mode==Mode.Create)Creator();else if(mode==Mode.City)Hub();else FightUI();Fade();
    }
}

