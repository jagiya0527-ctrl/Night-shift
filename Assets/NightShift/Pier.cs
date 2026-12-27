using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

public partial class Pier:MonoBehaviour {
    enum Mode {Create,City,Lab,Bout,Result}
    Mode mode;
    const string SaveKey="Pier09.v1";
    Resident r=new Resident();
    Duel d=new Duel();
    FighterRig me,leon;
    Camera cam;
    [SerializeField] Transform hall;
    [SerializeField] Volume grade;
    [SerializeField] Cubemap bounce;
    bool? rooftop;
    void ConfigureCamera(){
        cam.nearClipPlane=.16f;cam.farClipPlane=95;
        cam.allowHDR=true;
        var data=cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing=true;
        data.requiresColorOption=CameraOverrideOption.Off;
        data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality=AntialiasingQuality.High;
        data.dithering=true;
        grade=gameObject.AddComponent<Volume>();grade.isGlobal=true;grade.priority=50;
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();grade.sharedProfile=profile;
        profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bloom=profile.Add<Bloom>();bloom.threshold.Override(1.12f);bloom.intensity.Override(.18f);
        bloom.scatter.Override(.56f);bloom.highQualityFiltering.Override(false);
        var color=profile.Add<ColorAdjustments>();
        color.postExposure.Override(.26f);color.contrast.Override(4);color.saturation.Override(-6);
        // Broad sky, floor and wall values supply a stable, low-frequency specular environment.
        bounce=new Cubemap(16,TextureFormat.RGBAHalf,true){name="Dock bounce",filterMode=FilterMode.Trilinear};
        for(int side=0;side<6;side++){
            var pixels=new Color[256];
            for(int i=0;i<256;i++){
                float u=(i%16-7.5f)/8,v=(i/16-7.5f)/8;
                float y=(side==2?1:side==3?-1:-v)/Sqrt(1+u*u+v*v);
                pixels[i]=Color.Lerp(new Color(.044f,.032f,.025f),new Color(.34f,.46f,.61f),Clamp01(.42f+y*.66f));
            }
            bounce.SetPixels(pixels,(CubemapFace)side);
        }
        bounce.Apply(true,true);
        RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture=bounce;
        RenderSettings.reflectionIntensity=.64f;
    }
    void SetLook(bool fight){
        if(rooftop==fight)return;
        rooftop=fight;
        hall.gameObject.SetActive(!fight&&!home);
        RenderSettings.ambientSkyColor=C(fight?0x94abc6:0x9caaba);
        RenderSettings.ambientEquatorColor=C(fight?0x596777:0x786a60);
        RenderSettings.ambientGroundColor=C(fight?0x303742:0x4b3c35);
        RenderSettings.fog=fight;
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=13;RenderSettings.fogEndDistance=122;
        RenderSettings.fogColor=C(0x546880);
    }
    Ring ring;
    [SerializeField] Transform actors;
    // Unity retains scene objects across a script reload but drops the procedural wrappers.
    void RebuildActors(){
        if(actors){
            actors.gameObject.SetActive(false);
            Destroy(actors.gameObject);
        }
        actors=new GameObject("Live fighters and stage").transform;
        actors.SetParent(transform,false);
        ring=new Ring();
        ring.root.SetParent(actors,true);
        me=new FighterRig();leon=new FighterRig();
        me.root.SetParent(actors,true);
        leon.root.SetParent(actors,true);
        leon.Style(C(0xd39d76),C(0x67272a),0,1.1f);
        Style();
    }
    void OnEnable(){
        if(!Application.isPlaying||!cam)return;
        if(me!=null&&leon!=null&&ring!=null&&me.root&&leon.root&&ring.root)return;
        RebuildActors();
        if(mode==Mode.Lab||mode==Mode.Bout){
            // Restart only the unfinished exchange. Don't grant XP or charge another block.
            int current=round;NewRound();round=current;
        }else d=new Duel();
        Display();
    }
    bool rightStart;
    float viewAngle;
    int pulseY,pulseX;
    bool pulseGuard;
    int Axis(KeyCode plus,KeyCode minus)=>(H(plus)?1:0)-(H(minus)?1:0);
    Vector3 pos,velocity;
    float yaw=64,stride,otherStride;
    double due;
    int dummy=8,selected,round,timer,us,them,breakTicks;
    bool freeze,editing,slow;
    string note="Welcome to Pier 09",roundText="";
    static readonly string[] classes={"Pressure","Counter","Undeclared"};
    static readonly string[] skills={"Cooking","Rapport","Technique"};
    static readonly int[] skins={0xf0c3a1,0xd79871,0xaa6749,0x794632,0x482a23};
    static readonly int[] colors={0x246760,0x922f32,0x33383d,0xe3d7bd,0x384e72};
    static readonly KeyCode[] keys={KeyCode.U,KeyCode.J,KeyCode.I,KeyCode.K,KeyCode.None,KeyCode.O};
    static Color C(int hex)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Pier09")return; new GameObject("Pier 09").AddComponent<Pier>();}
    void Awake(){
        autonomy=Clamp(PlayerPrefs.GetInt(AutoKey,1),0,2);cam=Camera.main;
        if(!cam)cam=new GameObject("Main Camera").AddComponent<Camera>();
        ConfigureCamera();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C(0x141b20);
        hall=new Venue().Root;
        if(PlayerPrefs.HasKey(SaveKey)){
            JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(SaveKey),r);
            City();
        }
        RebuildActors();Display();
    }
    void Style()=>me.Style(C(skins[r.skin]),C(colors[r.shirt]),r.hair,.85f+.15f*r.build);
    void Save(){PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(r));PlayerPrefs.Save();}
    void City(){
        mode=Mode.City;d=new Duel();freeze=false;due=0;pos=velocity=Vector3.zero;stride=0;yaw=60;
        if(!home)Travel();
        phoneOpen=false;gesture=-1;Transition();GUIFocusReset=true;
    }
    bool GUIFocusReset;
    void Action(int n){
        int slot=r.slot,cash=r.cash;
        note=r.Do(n);
        if(slot==r.slot&&cash==r.cash)return;
        if(mode==Mode.City&&n<14){
            phoneOpen=false;React(n);
            if(home)Apartment.Upgrades(studio,r);
        }
        Save();
    }
    void StartMatch(bool practice){
        if(home)Travel();phoneOpen=false;gesture=-1;Transition();mode=practice?Mode.Lab:Mode.Bout;
        us=them=round=0;freeze=false;NewRound();
    }
    bool fullQueue;
    void BufferMode(){
        fullQueue=!fullQueue;NewRound();
    }
    void OpeningDrill(){
        NewRound();d.Ready();
    }
    void NewRound(){
        samples=new System.Collections.Generic.Queue<Sample>();previous=default;
        pulseGuard=false;pulseX=pulseY=0;viewAngle=0;pending=0;list=false;round++;timer=3600;breakTicks=0;d=new Duel();if(mode==Mode.Bout||dummy==8){d.a.x=-95;d.b.x=95;}if(rightStart&&mode==Mode.Lab){d.Swap();if(dummy==8){d.a.x=95;d.b.x=-95;}}stride=otherStride=0;due=0;selected=0;
        d.a.timed=!fullQueue;
        if(mode==Mode.Bout)d.Ready();
    }
    int pending;
    struct Sample { public int x,y,buttons; public bool guard,instant; }
    System.Collections.Generic.Queue<Sample> samples=new System.Collections.Generic.Queue<Sample>();
    Sample previous;
    static bool QuickHold()=>H(KeyCode.LeftShift)||H(KeyCode.RightShift)||Press(KeyCode.LeftShift)||Press(KeyCode.RightShift);
    void Capture(){
        var s=new Sample{x=pulseX!=0?pulseX:Axis(KeyCode.D,KeyCode.A),
            y=pulseY!=0?pulseY:Axis(KeyCode.W,KeyCode.S),
            buttons=pending,instant=QuickHold(),guard=pulseGuard||H(KeyCode.Space)};
        if(s.buttons!=0||s.x!=previous.x||s.y!=previous.y||s.guard!=previous.guard||s.y!=0&&s.instant!=previous.instant)
            samples.Enqueue(s);
        previous=s;
        pulseX=pulseY=pending=0;pulseGuard=false;
    }
    bool list;
#if ENABLE_INPUT_SYSTEM
    static UnityEngine.InputSystem.Controls.KeyControl Button(KeyCode k) {
        if(UnityEngine.InputSystem.Keyboard.current==null || !System.Enum.TryParse<UnityEngine.InputSystem.Key>(k.ToString(),out var key))return null;
        return UnityEngine.InputSystem.Keyboard.current[key];
    }
    static bool H(KeyCode k)=>Button(k)?.isPressed==true;
    static bool Press(KeyCode k)=>Button(k)?.wasPressedThisFrame==true;
#else
    static bool H(KeyCode k)=>Input.GetKey(k);
    static bool Press(KeyCode k)=>Input.GetKeyDown(k);
#endif
    void Update(){
        if(mode==Mode.City){
            if(!home&&Press(KeyCode.Escape)){Travel();Display();return;}
            if(home && Routine()){Display();return;}
            Vector3 v=new Vector3((H(KeyCode.D)?1:0)-(H(KeyCode.A)?1:0),0,(H(KeyCode.W)?1:0)-(H(KeyCode.S)?1:0)).normalized;
            Vector3 prev=pos;
            velocity=Vector3.MoveTowards(velocity,v*1.65f,Time.deltaTime*(v==Vector3.zero?21:15));
            pos+=velocity*Time.deltaTime;
            pos.x=Clamp(pos.x,-3,3);pos.z=Clamp(pos.z,-1.2f,1.2f);
            float dist=(pos-prev).magnitude;stride+=dist;d.a.walk=dist>0?1:0;
            if(v.sqrMagnitude>0)yaw=MoveTowardsAngle(yaw,Atan2(-v.z,v.x)*Rad2Deg,Time.deltaTime*Min(780,15*Abs(DeltaAngle(yaw,Atan2(-v.z,v.x)*Rad2Deg))));
            if(home){pos.z=Clamp(pos.z,-.94f,.94f);}
            if(Press(KeyCode.E)&&home){if(pos.x>2.8f&&Abs(pos.z)<.5f)Travel();else QueueTask(Nearby);}
            else if(Press(KeyCode.E)){if(Abs(pos.x)<1)StartMatch(true);else Action(pos.x<0?0:2);}
            else if(Press(KeyCode.T))StartMatch(true);
            else if(Press(KeyCode.F))StartMatch(false);
        }else if(mode==Mode.Lab||mode==Mode.Bout){
            bool lab=mode==Mode.Lab;
            if(Press(KeyCode.Escape)){City();Display();return;}
            if(lab){
                if(Press(KeyCode.M))list=!list; if(Press(KeyCode.P))freeze=!freeze;
                if(Press(KeyCode.R))NewRound();if(Press(KeyCode.V)){rightStart=!rightStart;NewRound();}
                if(Press(KeyCode.B))BufferMode();
                if(Press(KeyCode.G))OpeningDrill();
                if(Press(KeyCode.Tab))dummy=(dummy+1)%9;
            }
            pulseGuard |= Press(KeyCode.Space);
            if(Press(KeyCode.E))pending|=32;
            if(Press(KeyCode.Q))pending|=64;
            if(Press(KeyCode.W)||Press(KeyCode.S))pulseY=Press(KeyCode.W)?1:-1;
            if(Press(KeyCode.D)||Press(KeyCode.A))pulseX=Press(KeyCode.D)?1:-1;
            for(int i=0;i<keys.Length;i++)if(i!=4&&Press(keys[i]))InputMove(i==5&&r.style==1?6:i);
            Capture();
            if(freeze){if(Press(KeyCode.N))Tick();}
            else{
                due+=Time.unscaledDeltaTime*60.0*(lab&&slow?.25:1);
                while(due>=1 && mode!=Mode.Result){due--;Tick();}
            }
        }
        Display();
    }
    void InputMove(int i){
        if(i>=5 && r.style==2)return;
        selected=i;pending|=1<<Min(i,4);
    }
    void Tick(){
        if(breakTicks>0){
            if(--breakTicks==0){
                if(us>=2||them>=2){Action(us>=2?4:5);mode=Mode.Result;}
                else NewRound();
            }
            return;
        }
        bool lab=mode==Mode.Lab;
        bool fixedTarget=lab&&dummy!=8; int t=d.tick,dist=d.Gap,cycle=t%108;
        // Close from neutral, commit to an exchange, then give the player room to pursue.
        bool retreat=cycle>=82&&cycle<101;
        bool guard=fixedTarget?(dummy==1||dummy==2):dist<99&&cycle>=8&&cycle<20;
        int dir=fixedTarget?0:retreat&&dist<155?1:dist>87?-1:dist<70?1:0;
        if(t>=0&&fixedTarget&&dummy>=3&&t%90==0)d.b.Queue(new[]{35,2,16,11,23}[dummy-3]);
        if(!fixedTarget&&cycle>=23&&cycle<82&&(cycle-23)%33==0&&dist<112)
            {
                int choice=new[]{0,1,2,3,5,0,6,16,11,26,30,28,34}[(t/33+round)%13];
                if(d.b.id<0&&d.b.stun==0){
                    if(d.b.Spend(31))choice=31;
                    else if(d.b.Spend(32))choice=32;
                }
                d.b.Queue(choice);
            }
        int dx=pulseX!=0?pulseX:Axis(KeyCode.D,KeyCode.A);
        int dy=pulseY!=0?pulseY:Axis(KeyCode.W,KeyCode.S);
        bool instant=QuickHold();
        if(samples.Count>0){
            var sample=samples.Dequeue();
            instant=sample.instant;dx=sample.x;dy=sample.y;pending=sample.buttons;pulseGuard=sample.guard;
        }else pulseGuard|=H(KeyCode.Space);
        pulseX=pulseY=0;
        d.special=r.style==2?-1:5+r.style;
        d.PlayerInput(dx*d.a.face,dy,pending);
        pending=0;
        int evade=!fixedTarget&&cycle==1&&dist<135?(t/108%2==0?1:-1):0;
        d.Step(dx,pulseGuard,dy<0,dir*d.a.face,guard&&evade==0,fixedTarget?dummy==2:guard&&t/108%3==1,dy,evade,instant);
        pulseGuard=false;
        if(t<0)return;
        stride+=(d.a.side!=0?d.a.side:d.a.forward)*d.a.face*.01f;
        otherStride+=(d.b.side!=0?d.b.side:d.b.forward)*d.b.face*.01f;
        viewAngle=MoveTowardsAngle(viewAngle,-Atan2((float)d.uz,(float)d.ux)*Rad2Deg,3.5f);
        if(d.a.id>=0)selected=d.a.id;
        if(lab){if(d.a.hp==0)d.a.hp=100;if(d.b.hp==0)d.b.hp=100;return;}
        timer--;
        if(timer==0||d.a.hp==0||d.b.hp==0){
            int diff=d.a.hp-d.b.hp;
            if(diff>0)us++;if(diff<0)them++;
            roundText=diff==0?"DRAW":diff>0?"ROUND WON":"ROUND LOST";
            breakTicks=75;
        }
    }
    void Place(FighterRig rig,Duel.Body body){
        float angle=body.id<0?-Atan2((float)d.uz*body.face,(float)d.ux*body.face):
            -Atan2((float)body.aimZ,(float)body.aimX);
        rig.root.SetPositionAndRotation(new Vector3(body.x*.01f,30,body.z*.01f),Quaternion.Euler(0,angle*Rad2Deg,0));
    }
    void Display(){
        bool fight=mode!=Mode.City&&mode!=Mode.Create;
        leon.root.gameObject.SetActive(fight);
        float time=fight?d.tick/60f:Time.time;
        float aspect=Max(.7f,cam.aspect);
        float cx=0,dist=4.3f,cy=1.02f;
        ring.root.gameObject.SetActive(fight);
        SetLook(fight);
        if(fight){
            Place(me,d.a); Place(leon,d.b);
            dist=Max(6.35f,(d.Gap*.005f+.80f)*3/aspect);
            cy=.74f;
        }else{
            bool make=mode==Mode.Create;
            me.root.SetPositionAndRotation(make?Vector3.zero:pos,Quaternion.Euler(0,yaw,0));
            if(make){dist=3.2f;cx=.41f*aspect;cy=.97f;}
            else{dist=5.7f;cx=pos.x*.69f;}
        }
        if(fight){
            float gap=d.Gap*.01f;
            me.gap=leon.gap=gap; leon.Pose(d.b,time,otherStride,true);
        }
        me.Pose(d.a,time,stride,fight);
        if(mode==Mode.City)AnimateResident();
        cam.fieldOfView=40;
        if(home&&!fight){HomeView();return;}
        if(fight){
            var actor=d.a.id==31||d.a.id==32?d.a:d.b;
            if(actor.id==31||actor.id==32){
                float beat=Sin(PI*Clamp01(actor.f/(float)(actor.M.start*2)));
                cam.fieldOfView-=Min(5f,20f/Max(1f,d.Gap*.01f))*beat*beat;
            }
        }
        if(fight){
            Vector3 target=(me.root.position+leon.root.position)*.5f+Vector3.up*cy;
            cam.transform.position=target+Quaternion.Euler(0,viewAngle,0)*new Vector3(0,1.06f,-dist);
            cam.transform.LookAt(target);return;
        }
        cam.transform.position=new Vector3(cx,cy+.3f,-dist);
        cam.transform.LookAt(new Vector3(cx,cy,0));
    }
}


