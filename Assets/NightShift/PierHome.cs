using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;

public partial class Pier {
    [SerializeField] Transform studio;
    bool home;
    List<int> tasks=new List<int>();
    float progress;
    FighterRig guest;
    static readonly string[] routineNames={"Sleep","Breakfast","Shower","Watch TV","Mina"};
    static readonly int[] icons={2,1,8,9,10};
    static readonly string[] effects={"","Food","Hygiene","Fun",""};
    int Nearby=>pos.x< -1?(pos.z<0?17:14):pos.x>1?16:15;
    void Travel(){
        CancelRoutine();phoneOpen=false;Transition();React(20);
        if(!studio){
            studio=new GameObject("Block C").transform;
            Apartment.Build(studio);
        }
        home=!home;
        Apartment.Upgrades(studio,r);
        studio.gameObject.SetActive(home);
        hall.gameObject.SetActive(!home);
        pos=velocity=Vector3.zero;yaw=78;
        note=home?"Block C    /    Pick a routine or walk to a station. Esc returns to the pier.":"Back at Pier 09";
    }
    void CancelRoutine(){
        automatic=ambient=false;nextIdle=Time.time+8;tasks.Clear();progress=0;velocity=Vector3.zero;d.a.walk=0;
        if(guest!=null)guest.root.gameObject.SetActive(false);
        note="Routine cleared";
    }
    void QueueTask(int id){
        Interrupt();phoneOpen=false;gesture=-1;
        if(tasks.Count>=4){note="Queue full";return;}
        int slot=r.slot;
        foreach(int a in tasks)slot+=a==14?3-slot%3:1;
        if(id==18&&slot%3!=2){note="Mina is free at night. Plan dinner for the night block.";return;}
        tasks.Add(id);note="Queued   /   "+routineNames[id-14];
    }
    bool Routine(){
        if(Press(KeyCode.Escape)){Travel();return true;}
        if(Press(KeyCode.T)||Press(KeyCode.F)){StartMatch(Press(KeyCode.T));return true;}
        if(H(KeyCode.W)||H(KeyCode.A)||H(KeyCode.S)||H(KeyCode.D)||Press(KeyCode.E))Interrupt();
        Decide();
        if(tasks.Count==0)return false;
        int id=tasks[0];
        Vector3 goal=id==14?new Vector3(-2.45f,0,.92f):id==15?new Vector3(.35f,0,.98f):
            id==16?new Vector3(2.35f,0,.98f):id==17?new Vector3(-1.92f,0,-.96f):new Vector3(-.64f,0,0);
        velocity=Vector3.zero;
        Vector3 step=Vector3.MoveTowards(pos,goal,Time.deltaTime*2)-pos;
        if(step.sqrMagnitude>.000001f){
            yaw=MoveTowardsAngle(yaw,Atan2(-step.z,step.x)*Rad2Deg,Time.deltaTime*540);
            pos+=step;stride+=step.magnitude;d.a.walk=1;
        }else{
            d.a.walk=0;
            float facing=id==17?180:id==16?70:id==15?45:0;
            yaw=MoveTowardsAngle(yaw,facing,Time.deltaTime*540);
            if(Abs(DeltaAngle(yaw,facing))<1)progress+=Time.deltaTime/3.6f;
            if(progress>=1){
                if(!ambient)Action(id);else note="Free time   /   Choose a routine or move with WASD";
                tasks.RemoveAt(0);progress=0;
                automatic=ambient=false;nextIdle=Time.time+10;
                if(guest!=null)guest.root.gameObject.SetActive(false);
            }
        }
        return true;
    }
    void HomeView(){
        if(progress>0&&tasks.Count>0){
            int a=tasks[0];
            float w=SmoothStep(0,1,Min(progress,1-progress)*5);
            if(a==16)me.root.position+=new Vector3(0,.16f,1.1f)*w;
            if(a==17)me.root.position+=Vector3.back*.97f*w;
            if(a==18){
                if(guest==null){
                    guest=new FighterRig();guest.root.SetParent(studio,true);
                    guest.root.name="Mina";guest.Style(C(0xbd8462),C(0x953d31),2,.86f);
                }
                guest.root.gameObject.SetActive(true);
                guest.root.SetPositionAndRotation(new Vector3(.64f,0,0),Quaternion.Euler(0,180,0));
                guest.Pose(d.b,Time.time,0,false);guest.HomePose(a,1-progress);
            }
            Vector3? surface=null;
            if(a==14)surface=new Vector3(-2.45f,.68f,1.95f);
            if(a==17)surface=new Vector3(-1.35f,.495f,-1.93f);
            me.HomePose(a,progress,surface);
        }
        cam.transform.position=new Vector3(0,4.4f,-6.8f);
        cam.transform.LookAt(new Vector3(0,.84f,.3f));
    }
}
