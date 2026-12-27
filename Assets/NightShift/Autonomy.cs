using UnityEngine;
using static UnityEngine.Mathf;

public partial class Pier {
    const string AutoKey="Pier09.autonomy";
    int autonomy=1, wander, gesture=-1;
    float nextIdle, gestureTime;
    bool automatic,ambient;
    static readonly string[] autoLabels={"Auto: Off","Auto: Idle","Auto: Care"};
    void Interrupt(){
        if(automatic)CancelRoutine();
        nextIdle=Time.time+8;
    }
    void CycleAuto(){
        Interrupt();
        autonomy=(autonomy+1)%3;
        PlayerPrefs.SetInt(AutoKey,autonomy);
        PlayerPrefs.Save();
        note=autonomy==2?"Care uses time for low needs. Pauses before rent.":autonomy==1?"Idle movement only. No time or money spent.":"Manual control";
    }
    void Decide(){
        if(autonomy==0||tasks.Count!=0||phoneOpen||gesture>=0||Time.time<nextIdle)return;
        int action=0, lowest=46;
        if(r.food<lowest){action=15;lowest=r.food;}
        if(r.hygiene<lowest){action=16;lowest=r.hygiene;}
        if(r.fun<lowest){action=17;lowest=r.fun;}
        if(r.energy<lowest)action=14;
        if(action==0&&r.comfort<35)action=17;
        bool due=action!=0 && r.slot%9+(action==14?r.SleepBlocks:1)>=9;
        ambient=autonomy!=2||action==0||due;
        if(ambient)action=new[]{17,15,17,14}[wander++%4];
        automatic=true;
        tasks.Add(action);
        note=(due&&autonomy==2?"Care paused for rent":ambient?"Idle  /  Free time":"Self-care  /  Uses time")+"     /     Move or pick an action to take over";
    }
    void React(int id){
        gesture=id;gestureTime=0;nextIdle=Time.time+10;
    }
    void AnimateResident(){
        if(gesture<0)return;
        if(d.a.walk!=0||tasks.Count!=0){gesture=-1;return;}
        gestureTime+=Time.deltaTime/(gesture==20?1.1f:2.15f);
        if(gestureTime>=1){gesture=-1;return;}
        me.Gesture(gesture,gestureTime);
    }
    float fadeStart=-10;
    void Transition(){fadeStart=Time.unscaledTime;}
    void Fade(){
        float t=(Time.unscaledTime-fadeStart)/.32f;
        if(t<1)Box(0,0,1280,720,new Color(.03f,.05f,.07f,.84f*(1-SmoothStep(0,1,t))));
    }
    int held=-1;
    float clickedAt=-10;
    int clicked=-1;
    float ButtonMotion(Rect area,bool hover){
        int key=(int)area.x+2000*(int)area.y;
        var e=Event.current;
        if(hover&&e.type==EventType.MouseDown)held=key;
        if(e.rawType==EventType.MouseUp&&held==key){
            held=-1;
            if(hover){clicked=key;clickedAt=Time.unscaledTime;}
        }
        float t=(Time.unscaledTime-clickedAt)*4;
        if(held==key&&hover)return -3;
        if(clicked==key&&t<1)return 4*Sin(t*PI);
        return hover?1.6f+.9f*Sin(Time.unscaledTime*6):0;
    }
}
