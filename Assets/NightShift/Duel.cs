using System;

public class Duel {
    public const int BufferTicks=8, OpeningTicks=6, ReadyTicks=30;
    // Negative ticks belong to the pre-round cue. Tick 0 precedes the first playable frame.
    public void Ready(){tick=-ReadyTicks;}
    public class Move {
        public string name,height;
        public int start,active,recovery,hit,block,damage,reach;
        public int Total=>start-1+active+recovery;
        public Move(string n,string h,int s,int a,int r,int plus,int guard,int dmg,int cm){
            name=n;height=h;start=s;active=a;recovery=r;hit=plus;block=guard;damage=dmg;reach=cm;
        }
    }
    public static readonly Move[] moves={
        new Move("Jab","High",10,1,12,6,1,7,93),
        new Move("Cross","Mid",13,2,17,4,-6,13,99),
        new Move("Shin kick","Low",17,2,21,2,-12,12,111),
        new Move("Rising kick","Mid",15,2,27,19,-16,18,94),
        new Move("WS kick","Mid",11,2,19,5,-8,14,108),
        new Move("Step hook","Mid",14,3,20,7,1,17,102),
        new Move("Sweep","Low",24,3,32,6,-22,21,116),
        new Move("Body jab","Special Mid",12,2,15,3,-5,8,93),
        new Move("Knee","Mid",16,2,19,6,-9,16,91),
        new Move("Overhand","Mid",18,3,24,10,-13,23,106),
        new Move("Charge kick","High",16,3,23,11,-8,21,120),
        new Move("Hip toss","Throw",12,2,24,10,0,25,90),
        new Move("One-two","High",9,2,16,5,-8,10,94),
        new Move("Finish hook","Mid",13,2,23,6,-13,16,96),
        new Move("Axe kick","Mid",21,3,22,7,-7,18,109),
        new Move("Uppercut","Mid",14,2,25,19,-15,17,94),
        new Move("Roundhouse","High",19,3,21,8,-6,20,117),
        new Move("Arm drag","Throw",12,2,24,10,0,25,90),
        new Move("Double jab","High",9,1,13,6,-4,6,94),
        new Move("Finish cross","Mid",13,2,24,6,-14,18,99),
        new Move("Rush punch","Mid",16,2,23,7,2,18,108),
        new Move("Finish kick","Mid",14,3,22,5,-12,16,109),
        new Move("Step straight","Mid",14,2,18,5,-8,13,105),
        new Move("Check hook","High",12,2,16,5,-5,11,95),
        new Move("Hopkick","Mid",15,2,25,19,-13,17,102),
        new Move("WS upper","Mid",15,2,25,19,-14,17,98),
        new Move("Rib check","Mid",13,2,16,5,-3,11,97),
        new Move("Heel reap","Low",23,2,32,9,-21,21,105),
        new Move("Front boot","Mid",20,2,23,9,-8,18,112),
        new Move("Collar drop","Throw",13,2,24,10,0,30,91),
        new Move("Shoulder","Mid",20,3,24,7,-14,18,102),
        new Move("Overdrive","Mid",16,3,25,14,-12,27,111),
        new Move("Last call","Mid",21,3,36,15,-25,33,106),
        new Move("Spin heel","High",16,2,20,6,-8,14,111),
        new Move("Ankle tap","Low",14,2,16,1,-9,7,101),
        new Move("Rising fist","Mid",15,2,27,19,-16,18,94)
    };

    public static readonly string[] notation = {
        "1","2","3 / d+4","4","WS+4 / WS+3","O pressure","O counter",
        "d+1","f+3","qcf+2","[b] f+4","1+3","1,2","1,2,1","uf+3",
        "df+2","qcb+4","2+4","1,1","1,1,2","f,f+2","1,2,3","f+2","b+1","uf+4","WS+2","df+1","db+4","f+4","1+2","b+2","E","Q","b+3","db+3","u+2"
    };
    public int special=5,combo,comboDamage;
    public string history="", command="";
    static readonly string[] directions={"","db","d","df","b","n","f","ub","u","uf"};
    readonly int[] dirs=new int[6], times=new int[6];
    int heldBack,chargedUntil=-100,breakButton,breakUntil=-1;
    int lastCombo=-999;
    bool Motion(int first,int middle,int end){
        return dirs[0]==end&&dirs[1]==middle&&dirs[2]==first&&tick-times[2]<=20;
    }
    public void PlayerInput(int dx,int dy,int buttons){
        if(tick < -OpeningTicks)return;
        int dir=5+dx+dy*3;
        bool changed=dir!=dirs[0];
        if(changed){
            for(int i=dirs.Length-1;i>0;i--){dirs[i]=dirs[i-1];times[i]=times[i-1];}
            dirs[0]=dir;times[0]=tick;
        }
        if(dx<0){if(++heldBack>=30)chargedUntil=tick+9;}
        else heldBack=0;
        if(changed||buttons!=0){
            string token=directions[dir];
            for(int k=0;k<5;k++)if((buttons&(1<<k))!=0)token+="+"+(k==4?"O":(k+1).ToString());
            if((buttons&32)!=0)token+="+E";
            if((buttons&64)!=0)token+="+Q";
            history=(history.Length==0?"":history+" ")+token;
            if(history.Length>40)history=history.Substring(history.IndexOf(' ')+1);
        }
        if(a.focus<=0)buttons&=~32;
        if(!a.CanLast)buttons&=~64;
        if(buttons==0)return;
        if((buttons&3)!=0){breakButton=buttons&3;breakUntil=tick+6;}
        bool plain=false;
        int move;
        if((buttons&32)!=0){if(!a.timed&&!a.Spend(31))return;move=31;}
        else if((buttons&64)!=0){if(!a.timed&&!a.Spend(32))return;move=32;}
        else if(buttons==3)move=29;
        else if(buttons==1&&dir==3)move=26;
        else if(buttons==8&&dir==1)move=27;
        else if(buttons==8&&dir==6&&tick>chargedUntil)move=28;
        else if(buttons==2&&dir==4)move=30;
        else if(buttons==4&&dir==4)move=33;
        else if(buttons==4&&dir==1)move=34;
        else if((buttons&5)==5)move=11;
        else if((buttons&10)==10)move=17;
        else if((buttons&16)!=0)move=special;
        else if(buttons==2&&Motion(2,3,6))move=9;
        else if(buttons==8&&Motion(2,1,4))move=16;
        else if(buttons==8&&dir==6&&tick<=chargedUntil){move=10;chargedUntil=-1;}
        else if(buttons==2&&Motion(6,5,6))move=20;
        else if(buttons==2&&dir==8)move=35;
        else if(buttons==2&&dir==3)move=15;
        else if(buttons==1&&dir==2)move=7;
        else if(buttons==1&&dir==4)move=23;
        else if(buttons==2&&dir==6)move=22;
        else if(buttons==4&&dir==6)move=8;
        else if(buttons==4&&dir==9)move=14;
        else if(buttons==8&&dir==9)move=24;
        else if(buttons==2&&dir==5&&a.duckMemory>0)move=25;
        else if(buttons==8&&dir==2)move=2;
        else if((buttons==8||buttons==4)&&a.duckMemory>0&&dy==0)move=4;
        else {
            plain=buttons==1||buttons==2||buttons==4||buttons==8;
            move=(buttons&1)!=0?0:(buttons&2)!=0?1:(buttons&4)!=0?2:3;
        }
        if(move<0)return;
        command=notation[move];
        a.Enqueue(move,plain,tick,(buttons&3)!=0,buttons==4?1:buttons==8?-1:0);
    }
    public static bool Engages(int id)=>id==5||id==6||id==9||id==20||id==22;
    public static string Track(int i){
        switch(i){
            case 6:case 16:case 21:case 33:return "Homing";
            case 5:case 13:case 23:return "Tracks left";
            case 2:case 10:return "Tracks right";
            default:return "Linear";
        }
    }
    public int Gap=>(int)Math.Round(Math.Sqrt((double)(a.x-b.x)*(a.x-b.x)+(a.z-b.z)*(a.z-b.z)));
    public void Swap(){
        a=new Body(44,-1){timed=a.timed};b=new Body(-44,1){ai=true};
    }
    // Unit vector along the camera's horizontal axis. +90 degrees points into the arena.
    public double ux=1,uz;
    static int R(double x)=>(int)Math.Round(x);
    public class Body {
        public const int HoldTicks=13; // Up to 12 ticks (200 ms) is a player tap.
        int HoldThreshold=>ai?6:HoldTicks;
        public int reactionTicks, reactionMove=-1;
        public int z,side,jump,forced,parry,jumpTotal=32,airTotal=36;
        public bool twist,wallLeap;
        bool hopReady,shortRequest,byWall;
        int jumpDir,wallSide;
        public bool Airborne=>jump>4&&jump<jumpTotal-4||id==24&&f>=6&&f<=20;
        public void Wall(double u,double v){
            byWall=(Math.Abs(x)>=209&&x*u*face< -90)||(Math.Abs(z)>=209&&z*v*face< -90);
            wallSide=(-x*v+z*u)>0?-1:1;
        }
        void TakeOff(int duration,int dir,bool wall=false){
            jump=jumpTotal=duration;jumpDir=dir;wallLeap=wall;
            dash=run=step=parry=duckMemory=0;canTap=second=hopReady=false;
        }
        public double aimX,aimZ;
        int lastX,lastY,taps,lastTap=-100,lastVert=-100,vertical,tapY,dash,step,stepDir,backGuard,run;
        bool second,canTap;
        // Store complete gestures. Only the head can start or confirm a string.
        class ActionInput {
            public int move=-1,x,y,hold,count,at,foot;
            public int parent=-1;
            public bool payable;
            public bool block,twice,plain;
        }
        readonly System.Collections.Generic.LinkedList<ActionInput> inputs=new System.Collections.Generic.LinkedList<ActionInput>();
        ActionInput held,breakInput;
        int rawX,rawY,pressX,pressY,xTime=-100,yTime=-100,countX;
        bool rawGuard,newAttack,rawInstant;
        public bool timed;
        public int PendingCount=>inputs.Count;
        public int Expired {get;private set;}
        // A completed string link has a separate contact-confirm window.
        bool Valid(ActionInput item,int now){
            if(item.at<0)return now-item.at<=OpeningTicks;
            if(!timed||now-item.at<=BufferTicks)return true;
            return item.parent>=0&&id==item.parent&&f<=M.start+7&&
                   (spent||f<M.start+M.active-1);
        }
        public int strikingFoot;
        public void Enqueue(int move,bool plain,int t,bool canBreak,int foot=0){
            // A completed motion owns its directional prefix.
            if(move==9||move==16||move==20||move==10){
                while(inputs.Last!=null){
                    var tail=inputs.Last.Value;
                    if(tail.move>=0||tail.block||t-tail.at>(move==10?int.MaxValue:20))break;
                    if(move==10&&tail.x*face>=0||move==20&&tail.x*face<=0)break;
                    inputs.RemoveLast();
                    if(move==10||move==20||tail.x==0)break;
                }
            }
            var input=new ActionInput{move=move,plain=plain,at=t,foot=foot,
                parent=plain&&Chain(move)>=0?id:-1,payable=timed&&(move==31||move==32)};
            inputs.AddLast(input);newAttack=true;
            if(canBreak)breakInput=input;
        }
        public void BreakThrow(){
            if(breakInput!=null)inputs.Remove(breakInput);
            breakInput=null;
        }
        int Chain(int k){
            if(id==0)return k==0?18:k==1?12:-1;
            if(id==18&&k==1)return 19;
            if(id==12)return k==0?13:k==2?21:-1;
            return -1;
        }
        public int Prepare(int t,ref int x,ref int y,ref bool block,bool instant){
            bool fx=x!=0&&x!=rawX,fy=y!=0&&y!=rawY;
            bool quick=instant&&y!=0&&!block&&(fy||!rawInstant);
            rawInstant=instant;
            bool fresh=fx||fy||block&&!rawGuard||quick;
            if(fx){
                countX=pressX==x&&t-xTime<=12?countX+1:1;
                pressX=x;xTime=t;
            }
            bool twice=!quick&&fy&&pressY==y&&t-yTime<=12;
            if(fy){pressY=y;yTime=t;}
            if(quick)yTime=-100;
            rawX=x;rawY=y;rawGuard=block;
            if(y==0||fy)held=null;
            if(held!=null){held.hold++;held.at=t;}
            if(timed&&inputs.Last!=null){
                var active=inputs.Last.Value;
                if(active.move<0&&active.block==block&&active.x==x&&active.y==y)
                    active.at=t;
            }
            bool locked=t<0||stun>0||jump>0||id>=0&&f<M.Total;
            bool back=step>0&&x*face<0&&!newAttack;
            bool capture=quick||locked||inputs.Count>0||step>0&&block;
            // Shift pressed just after the direction upgrades the same pending gesture.
            if(quick&&held!=null&&inputs.Contains(held)){
                held.hold=HoldTicks;held.twice=false;fresh=false;
            }
            if(capture&&fresh&&!newAttack&&!back){
                var input=new ActionInput{x=x,y=y,block=block,count=countX,twice=twice,hold=quick?HoldTicks:1,at=t};
                var tail=inputs.Last?.Value;
                if(tail!=null&&tail.move<0&&!tail.block&&!block&&
                   (fx&&countX>1&&tail.x==x&&tail.y==0||twice&&tail.y==y&&tail.x==0))
                    inputs.RemoveLast();
                inputs.AddLast(input);
                held=y==0?null:input;
            }
            newAttack=false;
            while(inputs.Count>0){
                var first=inputs.First.Value;
                if(Valid(first,t)&&(!first.payable||(first.move==31?focus>0:CanLast)))break;
                inputs.RemoveFirst();Expired++;
            }
            if(back||inputs.Count==0)return -1;
            var next=inputs.First.Value;
            int chain=next.plain&&spent&&id>=0&&f>=M.start+3&&f<=M.start+7?Chain(next.move):-1;
            if(locked&&chain<0)return -1;
            if(step>0&&(next.move>=0?step>33:next.block||next.hold>=HoldTicks)){
                x=y=0;block=false;return -1;
            }
            inputs.RemoveFirst();
            if(next.move>=0){
                if(next.payable&&!Spend(next.move))return -1;
                if(chain>=0){id=-1;f=0;}
                strikingFoot=next.foot;
                buffer=chain>=0?chain:next.move;
                if(next.plain&&duckMemory>0&&chain<0){
                    if(buffer==1)buffer=25;
                    else if(buffer==2||buffer==3)buffer=4;
                }
                ttl=1;
                return chain;
            }
            x=next.x;y=next.y;block=next.block;
            lastX=lastY=vertical=0;
            if(x!=0){taps=(next.count-1)*x*face;lastTap=t-1;}
            if(y!=0&&!block){
                if(x*face>0&&y>0&&held!=next&&next.hold<HoldTicks){shortRequest=true;y=0;}
                else if(next.twice&&held==next){tapY=y;lastVert=t-1;}
                else if(next.hold>=HoldTicks){lastY=y;vertical=HoldTicks-1;canTap=second=false;}
                else if(held!=next&&x==0){
                    lastY=y;canTap=y>0||forced>0||duckMemory==0;y=0;
                }else{
                    lastVert=-100;lastY=y;vertical=next.hold-1;
                    canTap=x==0&&(y>0||forced>0||duckMemory==0);
                }
            }
            return -1;
        }
        public int StepFrame {get;private set;}
        static readonly int[] stepSpeed={2,3,3,4,4,5,5,5,5,4,4,3,2,1};
        public string motion="";
        public void Read(int t,int x,int y,ref bool block,ref bool crouch){
            int h=x*face;
            bool df=h>0&&y<0;
            bool enterDF=df&&(lastX<=0||lastY>=0);
            bool enterUB=h<0&&y>0&&lastY<=0;
            if(parry>0)parry--;
            bool fresh=h!=0&&h!=lastX;
            bool eligible=stun==0&&(id<0||f==M.Total)&&ttl==0&&jump==0;
            side=StepFrame=0;motion="";
            if(forced>0)forced--;
            if(backGuard>0)backGuard--;
            if(!eligible){
                dash=step=run=backGuard=parry=0;canTap=second=hopReady=false;
                lastX=h;lastY=y;vertical=0;
                return;
            }
            if(fresh){
                taps=t-lastTap<=12&&Math.Sign(taps)==h?taps+h:h;
                lastTap=t;
                if(Math.Abs(taps)>=2)dash=8*h;
                if(taps>=3)run=12;
            }
            if(y!=0&&y!=lastY){
                vertical=0;second=y==tapY&&t-lastVert<=12&&(y>0||forced>0||duckMemory==0);
                canTap=h==0&&!block&&(y>0||forced>0||duckMemory==0);
                tapY=y;lastVert=t;
            }
            if(h!=0||block)canTap=false;
            if(y>0&&h>0&&!block&&vertical<HoldThreshold)hopReady=true;
            if(block||y<0||h<0)hopReady=false;
            bool shortHop=shortRequest||hopReady&&y==0&&vertical<HoldThreshold;
            shortRequest=false;
            bool wall=byWall&&enterUB&&taps<=-2&&t-lastTap<=12;
            if(!block&&(wall||shortHop)){
                TakeOff(wall?28:18,face,wall);
                crouch=false;lastX=h;lastY=y;return;
            }
            if(y==0&&lastY!=0&&canTap&&vertical<HoldThreshold){
                step=42;stepDir=lastY;canTap=false;
            }
            if(y!=0)vertical++;
            if(h<0&&(step>0||side!=0||second&&lastY!=0)){
                backGuard=5;step=dash=run=0;second=false;
            }
            if(y==0)second=false;
            lastX=h;lastY=y;
            if(second&&y!=0&&h==0){canTap=false;side=3*y;step=0;motion="SIDEWALK";}
            else if(step>0){
                StepFrame=43-step--;
                side=StepFrame<=stepSpeed.Length?stepDir*stepSpeed[StepFrame-1]:0;
                motion="STEP";
            }
            if(side!=0||StepFrame>0){
                motion+=(StepFrame>0?stepDir:side)*face>0?" L":" R";
                block=crouch=false;dash=run=0;return;
            }
            if(enterDF&&!block)parry=4;
            if(block||h<0||y>0)parry=0;
            block|=backGuard>0||y<0&&h<0;
            if(dash!=0&&y==0)duckMemory=0;
            crouch=forced>0||y<0&&(vertical>=HoldThreshold||block);
            if(y>0&&vertical==HoldThreshold&&!block)TakeOff(32,x);
            if(crouch||block){dash=run=0;return;}
            if(h<=0&&run<=1)run=0;
            if(dash>0&&h<0||dash<0&&h>0)dash=0;
        }
        int Speed(int dir){
            if(jump>0){
                motion=wallLeap?"WALL LEAP":jumpTotal==18?"HOP":"JUMP";
                if(wallLeap)side=wallSide*4;
                return wallLeap?2*face:3*jumpDir;
            }
            if(side!=0||StepFrame>0)return 0;
            if(run>0){
                motion="RUN";if(run>1||dir==0)run--;dash=0;return face*7;
            }
            if(dash!=0){
                int sign=Math.Sign(dash);dash-=sign;
                if(dash==0&&sign>0&&dir==face)run=1;
                motion=sign>0?"DASH":"BACKDASH";
                return face*sign*6;
            }
            return 3*dir;
        }
        public int forward;
        public void Travel(double u,double v){
            x=Limit(x+R(forward*u-side*v));z=Limit(z+R(forward*v+side*u));
        }
        static int Limit(int val)=>Math.Min(215,Math.Max(-215,val));
        public void Aim(double u,double v){
            u*=face;v*=face;
            if(id<0||f==1||Track(id)=="Homing"){aimX=u;aimZ=v;return;}
            double off=aimX*v-aimZ*u;
            if(f<M.start&&((Track(id)=="Tracks left"&&off>0)||(Track(id)=="Tracks right"&&off<0))){
                aimX=u;aimZ=v;
            }
        }

        public int thrown,downTicks,downTotal,carry,focus;
        public bool ignited,lastSpent,spun,launched;
        public int received;
        public void BeginTick(){
            if(stun==0||blocked){received=0;launched=spun=twist=false;}
        }
        public bool CanLast=>hp>0&&hp<=25&&!lastSpent;
        public bool Armor=>id==30&&f>=7&&f<20;
        public bool SlipsHigh=>(id==7||id==27)&&f>=4&&f<=M.start;
        public bool Spend(int move){
            if(move==31&&focus>0){focus=0;return true;}
            if(move==32&&CanLast){lastSpent=true;return true;}
            return false;
        }
        public string Meter=>(focus>0?"E  OVERDRIVE  "+((focus+59)/60)+"s":ignited?"Focus spent":"Focus ready")
            +(CanLast?"     Q  LAST CALL":lastSpent?"     Last call spent":"");
        public int x,face,hp=100,id=-1,f,stun,buffer=-1,ttl,air,duckMemory,walk;
        public bool spent,guard,duck,blocked;
        public Move M=>id<0?null:moves[id];
        public int Left=>id>=0?M.Total-f:stun;
        public string Phase=>downTicks>0?"DOWN":stun>0?(air>0?"AIR":blocked?"BLOCK":"HIT"):id<0?(guard?"GUARD":"READY"):f<M.start?"START":f<M.start+M.active?"ACTIVE":"RECOVER";
        public bool ai;
        public void Queue(int k){
            if(ai){buffer=k;ttl=6;}
            else Enqueue(k,false,0,false);
        }
        public Body(int pos,int dir){x=pos;face=dir;}
        public void Advance(int dir,bool g,bool low){
            walk=forward=0;
            bool landing=jump==1;
            if(jump>0)jump--;
            if(air>0)air--;
            if(thrown>0)thrown--;
            if(focus>0)focus--;
            if(downTicks>0)downTicks--;
            if(carry>0){carry--;forward=-face*2;}
            if(stun>0){stun--;return;}
            if(id>=0 && f==M.Total){id=-1;f=0;}
            if(id>=0){
                f++;
                if((id==20||id==22||id==5)&&f<=6)forward=face*(id==20?4:2);
                return;
            }
            if(duckMemory>0)duckMemory--;
            if(landing){low=true;g=false;wallLeap=false;vertical=HoldThreshold;canTap=false;}
            if(low)duckMemory=6;
            duck=jump==0&&low;guard=jump==0&&g;
            if(ttl>0&&jump==0&&!landing){
                id=buffer==2 && duckMemory>0 && !low?4:buffer;
                ttl=duckMemory=0;spent=guard=duck=false;f=1;
            }else if(!guard&&!duck){forward=Speed(dir);walk=side!=0?Math.Sign(side):Math.Sign(forward);}
        }
        public bool Connect(Body b){
            return id>=0&&!spent&&b.downTicks==0&&f>=M.start&&f<M.start+M.active&&(x-b.x)*(x-b.x)+(z-b.z)*(z-b.z)<=M.reach*M.reach
                &&(b.x-x)*aimX+(b.z-z)*aimZ>0
                &&Math.Abs((b.z-z)*aimX-(b.x-x)*aimZ)<=19
                &&!(b.Airborne&&(M.height=="Low"||M.height=="Throw"))
                &&!(b.SlipsHigh&&(M.height=="High"||M.height=="Throw"))
                &&!(b.duck&&M.height=="High")&&(M.height!="Throw"||(!b.duck&&b.air==0&&b.thrown==0));
        }
    }
    public Body a=new Body(-44,1),b=new Body(44,-1){ai=true};
    public int tick,adv,last=-1,contact;
    public string result="Awaiting contact";
    bool continuing;
    public void Step(int dx,bool guard,bool low,int dx2,bool guard2,bool low2,int vertical=0,int vertical2=0,bool instant=false){
        int y=vertical!=0?vertical:low?-1:0;
        if(tick < -OpeningTicks){tick++;return;}
        int chain=a.Prepare(tick,ref dx,ref y,ref guard,instant);
        if(tick<0){tick++;return;}
        if(chain>=0)command=notation[chain];
        low=y<0;
        a.Wall(ux,uz);
        a.Read(tick,dx,y,ref guard,ref low);
        b.Read(tick,dx2,vertical2!=0?vertical2:low2?-1:0,ref guard2,ref low2);

        a.BeginTick();b.BeginTick();
        continuing=b.stun>0&&!b.blocked;
        if(tick-lastCombo>90)combo=comboDamage=0;
        tick++;
        a.Advance(dx,guard,low);b.Advance(dx2,guard2,low2);
        a.Travel(ux,uz);b.Travel(ux,uz);
        double length=Math.Sqrt((b.x-a.x)*(b.x-a.x)+(b.z-a.z)*(b.z-a.z));
        if(length>0){ux=(b.x-a.x)*a.face/length;uz=(b.z-a.z)*a.face/length;}
        if(length<57){
            int ex=R(57*ux*a.face),ez=R(57*uz*a.face);
            a.x=Math.Max(-215+Math.Max(0,-ex),Math.Min(215-Math.Max(0,ex),R((a.x+b.x-ex)*.5)));
            a.z=Math.Max(-215+Math.Max(0,-ez),Math.Min(215-Math.Max(0,ez),R((a.z+b.z-ez)*.5)));
            b.x=a.x+ex;b.z=a.z+ez;
        }
        a.Aim(ux,uz);b.Aim(ux,uz);
        bool p=a.Connect(b),q=b.Connect(a);
        int i=a.id,j=b.id,af=a.f,bf=b.f;
        if(p)Strike(a,b,i,af);
        if(q)Strike(b,a,j,bf);
        if(p&&q){result="TRADE";adv=b.Left-a.Left;}
        // Player commands persist until consumed. AI retains its short reaction window.
        if(b.ttl>0)b.ttl--;
    }
    void Strike(Body src,Body dst,int id,int frame){
        var m=moves[id];src.spent=true;
        bool grab=m.height=="Throw";
        if(grab&&dst==a&&tick<=breakUntil&&(id==29?breakButton==3:(breakButton&(id==11?1:2))!=0)){
            dst.BreakThrow();
            src.id=dst.id=-1;src.f=dst.f=0;
            src.reactionTicks=dst.reactionTicks=8;src.reactionMove=dst.reactionMove=-1;
            src.stun=dst.stun=8;src.blocked=dst.blocked=true;
            last=id;contact=frame;adv=0;result="THROW BREAK";return;
        }
        if(m.height=="Low"&&dst.parry>0&&dst.stun==0&&dst.id<0&&!dst.guard){
            src.id=-1;src.f=0;src.reactionTicks=32;src.reactionMove=-1;
            src.stun=src.air=src.airTotal=32;
            src.blocked=src.guard=src.duck=false;src.launched=src.twist=src.spun=true;
            dst.parry=0;last=id;contact=frame;adv=32;result="LOW PARRY";
            if(dst==a){combo=comboDamage=0;lastCombo=tick;}
            return;
        }
        if(dst.Armor&&(m.height=="Mid"||m.height=="High")&&dst.hp>m.damage){
            dst.hp-=m.damage;last=id;contact=frame;adv=dst.Left-src.Left;
            result="ARMOR";return;
        }
        bool floated=dst.Airborne;
        bool juggle=dst.air>0&&dst.stun>0;
        bool spin=juggle&&id==33&&!dst.spun;
        bool block=!grab&&dst.guard&&(m.height=="Special Mid"||dst.duck==(m.height=="Low"));
        bool counter=dst.id>=0 && dst.f<dst.M.start;
        bool punish=dst.id>=0 && dst.f>=dst.M.start+dst.M.active;
        dst.blocked=block;dst.jump=dst.parry=0;dst.wallLeap=false;
        if(id==7&&block){dst.forced=m.block+m.recovery+m.active+7;dst.duck=true;}
        dst.stun=m.active-1+m.recovery+(block?m.block:m.hit);
        if(!block){
            int damage=Math.Max(1,m.damage*Math.Max(50,100-10*dst.received-(dst.twist?30:0))/100);
            dst.received++;
            if(src==a){
                if(!continuing)combo=comboDamage=0;

                combo++;comboDamage+=Math.Min(dst.hp,damage);lastCombo=tick;
            }
            dst.hp=Math.Max(0,dst.hp-damage);dst.duck=dst.guard=false;
            dst.thrown=grab?35:0;
            if(!src.ignited&&Engages(id)){
                src.ignited=true;src.focus=600;
            }
            bool launcher=id==35||id==3||id==15||id==24||id==25;
            if(juggle)dst.carry=6;
            bool knock=!grab&&(id==27||id==28||id==31||id==32||id==6||id==1&&punish);
            if(launcher&&dst.launched){
                knock=true;dst.stun=20;
            }
            if(launcher||floated||counter&&id==23)dst.launched=true;
            if(knock){
                dst.downTicks=dst.downTotal=dst.stun;
                dst.air=0;
            }else if(spin){
                dst.spun=dst.twist=true;
                dst.air=dst.airTotal=dst.stun=40;
            }else if(counter&&id==23){
                dst.air=dst.airTotal=dst.stun=38;
            }else if(floated){
                dst.stun=Math.Max(dst.stun,30);dst.air=dst.airTotal=30;
            }else if(launcher)dst.air=dst.airTotal=dst.stun;
            else if(juggle&&(id==0||id==12||id==18)){
                dst.air=dst.airTotal=dst.stun;
            }
            else dst.air=Math.Min(dst.air,dst.stun);
        }
        dst.id=-1;dst.f=0;
        dst.reactionMove=id;dst.reactionTicks=dst.stun;
        adv=dst.stun-(m.Total-frame);
        last=id;contact=frame;
        result=(src==a?"YOU  /  ":"LEON  /  ")+(block?"BLOCK":spin?"SPIN":floated?"FLOAT":counter?"COUNTER":punish?"PUNISH":"HIT");
    }
}
