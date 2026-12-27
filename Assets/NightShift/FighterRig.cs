using UnityEngine;
using static UnityEngine.Mathf;

/// <summary>Local +X faces the opponent. All lengths are metres.
/// Strike poses sample simulation frames directly, including on paused steps.</summary>
public partial class FighterRig
{
    public Transform root;
    public float gap=1.2f;
    readonly Transform hips, spine, head, crop, knot, neck, jersey, band;
    readonly Material flesh, cloth, hair, pants, tape, shoe, lip;
    float build=1;
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    class Side {
        public Vector3 startFoot, startHand;
        public Transform thigh, shin, foot, arm, forearm, fist;
    }
    readonly Side[] sides={new Side(),new Side()};
    readonly TrailRenderer trail;
    static TrailRenderer MakeTrail(Transform t){
        var tr=Pivot("Homing edge",t).gameObject.AddComponent<TrailRenderer>();
        tr.emitting=false;
        tr.time=.12f;
        tr.minVertexDistance=.012f;
        tr.startWidth=.067f;tr.endWidth=.002f;
        tr.numCapVertices=3;tr.numCornerVertices=3;
        tr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.receiveShadows=false;
        tr.startColor=new Color(.88f,.98f,1,.93f);
        tr.endColor=new Color(.04f,.43f,1,.02f);
        var shader=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline
            ? Shader.Find("Universal Render Pipeline/Particles/Unlit"):null;
        if(shader){
            var m=new Material(shader){renderQueue=3000};
            m.SetFloat("_Surface",1);
            m.SetFloat("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend",(int)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite",0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            tr.sharedMaterial=m;
        }else{
            shader=Shader.Find("Sprites/Default");
            if(shader)tr.sharedMaterial=new Material(shader);
            else tr.sharedMaterial=Mat(new Color(.5f,.85f,1));
        }
        return tr;
    }
    static Material Mat(Color color,float gloss=.18f){
        var m=new Material(Shader.Find(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline ? "Universal Render Pipeline/Lit" : "Standard")){color=color};
        m.SetFloat(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline ? "_Smoothness":"_Glossiness",gloss);
        return m;
    }
    static Transform Pivot(string name,Transform parent){
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        return t;
    }
    static Mesh smallOval;
    static Mesh DetailMesh(){
        if(smallOval)return smallOval;
        const int cols=12,rows=8;
        var v=new Vector3[cols*(rows+1)];var idx=new int[cols*rows*6];int k=0;
        for(int j=0;j<=rows;j++)for(int i=0;i<cols;i++){
            float a=i*PI*2/cols,b=(j/(float)rows-.5f)*PI;
            int q=j*cols+i,r=j*cols+(i+1)%cols;
            v[q]=.5f*new Vector3(Cos(a)*Cos(b),Sin(b),Sin(a)*Cos(b));
            if(j==0)continue;
            idx[k++]=q-cols;idx[k++]=q;idx[k++]=r;
            idx[k++]=q-cols;idx[k++]=r;idx[k++]=r-cols;
        }
        smallOval=new Mesh{name="Small oval",vertices=v,triangles=idx};
        smallOval.normals=System.Array.ConvertAll(v,p=>p.normalized);
        return smallOval;
    }
    static Transform Oval(Transform parent,Material mat,Vector3 pos,float x,float y,float z){
        var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(go.GetComponent<Collider>());
        if(Max(x,Max(y,z))<.14f)go.GetComponent<MeshFilter>().sharedMesh=DetailMesh();
        var t=go.transform;
        t.SetParent(parent,false);
        t.localPosition=pos;
        t.localScale=new Vector3(x,y,z);
        go.GetComponent<Renderer>().sharedMaterial=mat;
        return t;
    }
    // Each elliptical cross section gives height, front/back and lateral radii, forward shift.
    static Transform Shape(Transform parent,string name,Material mat,params float[] rings){
        var t=Pivot(name,parent);
        int n=name=="Nose"?10:20;
        int rows=rings.Length/4;
        var v=new Vector3[(rows+2)*n];
        var faces=new int[(rows-1)*n*6+(n-2)*6];
        int k=0;
        for(int j=0;j<rows;j++){
            int r=j*4;
            for(int i=0;i<n;i++){
                float a=i*2*PI/n;
                int q=j*n+i,b=j*n+(i+1)%n;
                v[q]=new Vector3(rings[r+3]+Cos(a)*rings[r+1],rings[r],Sin(a)*rings[r+2]);
                if(j==0)continue;
                faces[k++]=q-n;faces[k++]=q;faces[k++]=b;
                faces[k++]=q-n;faces[k++]=b;faces[k++]=b-n;
            }
        }
        // Hard cap edges keep the fan triangulation out of the side normals.
        int bottom=rows*n,end=bottom+n;
        System.Array.Copy(v,0,v,bottom,n);
        System.Array.Copy(v,bottom-n,v,end,n);
        for(int i=1;i<n-1;i++){
            faces[k++]=bottom;faces[k++]=bottom+i;faces[k++]=bottom+i+1;
            faces[k++]=end;faces[k++]=end+i+1;faces[k++]=end+i;
        }
        var mesh=new Mesh{name=name,vertices=v,triangles=faces};
        mesh.RecalculateNormals();
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        return t;
    }
    public FighterRig(){
        root=Pivot("Fighter",null);
        trail=MakeTrail(root);
        flesh=Mat(new Color(.63f,.4f,.28f),.34f);
        lip=Mat(flesh.color*.56f);
        cloth=Mat(Color.gray,.14f);
        hair=Mat(new Color(.06f,.047f,.045f));
        pants=Mat(new Color(.12f,.145f,.17f));
        tape=Mat(new Color(.8f,.76f,.66f));
        shoe=Mat(new Color(.065f,.075f,.085f),.39f);
        hips=Pivot("Pelvis",root);
        Oval(hips,pants,new Vector3(-.02f,.01f,0),.26f,.25f,.335f);
        Shape(hips,"Waistband",shoe,.06f,.119f,.16f,0,.11f,.114f,.15f,0);
        spine=Pivot("Spine",root);
        jersey=Shape(spine,"Training jersey",cloth,
            .084f,.115f,.16f,0,.115f,.128f,.17f,0,.18f,.107f,.146f,0,
            .29f,.123f,.167f,0,.405f,.143f,.2f,.012f,.49f,.118f,.215f,0,
            .535f,.098f,.18f,0,.57f,.08f,.086f,.009f);
        Shape(spine,"Collar",shoe,.553f,.087f,.11f,.008f,.578f,.078f,.085f,.01f);
        neck=Oval(root,flesh,Vector3.zero,.144f,.21f,.139f);
        head=Pivot("Head",root);
        Shape(head,"Face",flesh,-.115f,.03f,.028f,.064f,-.1f,.066f,.055f,.034f,
            -.055f,.09f,.073f,.011f,-.009f,.103f,.082f,.003f,.048f,.108f,.084f,0,
            .091f,.087f,.076f,-.01f,.123f,.05f,.052f,-.013f,.133f,.011f,.013f,-.012f);
        Shape(head,"Nose",flesh,-.041f,.011f,.014f,.105f,-.031f,.019f,.019f,.109f,
            .021f,.008f,.009f,.102f);
        Oval(head,lip,new Vector3(.101f,-.063f,0),.009f,.009f,.051f);
        crop=Shape(head,"Fade",hair,.055f,.112f,.087f,-.005f,.096f,.105f,.09f,-.009f,
            .132f,.076f,.068f,-.01f,.149f,.037f,.037f,-.016f);
        knot=Oval(head,hair,new Vector3(-.087f,.128f,0),.115f,.093f,.106f);
        band=Oval(head,shoe,new Vector3(-.063f,.125f,0),.042f,.095f,.11f);
        for(int i=0;i<2;i++){
            int s=i*2-1;
            Oval(head,flesh,new Vector3(-.012f,-.021f,.081f*s),.035f,.065f,.024f);
            Oval(head,hair,new Vector3(.101f,.015f,.034f*s),.012f,.011f,.045f).localRotation=Quaternion.Euler(10*s,17*s,0);
            Oval(head,lip,new Vector3(.096f,0,.034f*s),.016f,.013f,.032f);
            Oval(head,hair,new Vector3(.103f,0,.032f*s),.008f,.009f,.011f);
            var l=sides[i];
            l.thigh=Shape(root,"Thigh",pants,-.12f,.06f,.06f,0,0,.081f,.081f,0,
                .5f,.102f,.093f,0,.85f,.111f,.097f,0,1.1f,.092f,.087f,0);
            l.shin=Shape(root,"Calf",pants,-.055f,.048f,.046f,0,.12f,.052f,.05f,0,
                .16f,.067f,.062f,0,.58f,.077f,.073f,0,.87f,.073f,.07f,0,1.12f,.061f,.061f,0);
            l.foot=Pivot("Boot",root);
            Shape(l.foot,"Upper",shoe,-.066f,.141f,.058f,.054f,-.026f,.139f,.059f,.054f,
                .006f,.084f,.054f,.01f,.073f,.059f,.054f,-.009f);
            Shape(l.foot,"Sole",pants,-.09f,.143f,.061f,.054f,-.063f,.145f,.062f,.054f);
            l.arm=Shape(root,"Upper arm",flesh,-.12f,.036f,.036f,0,0,.05f,.05f,0,
                .47f,.067f,.067f,0,.86f,.069f,.069f,0,1.11f,.055f,.055f,0);
            Shape(l.arm,"Sleeve",cloth,.5f,.076f,.076f,0,.94f,.085f,.085f,0,
                1.12f,.072f,.072f,0,1.23f,.035f,.035f,0);
            l.forearm=Shape(root,"Forearm",flesh,.02f,.038f,.038f,0,.39f,.045f,.045f,0,
                .77f,.058f,.058f,0,1.08f,.043f,.043f,0);
            Shape(l.forearm,"Wraps",tape,.015f,.044f,.044f,0,.31f,.047f,.047f,0);
            Shape(l.forearm,"Binding",shoe,.21f,.048f,.048f,0,.27f,.048f,.048f,0);
            l.fist=Oval(root,tape,Vector3.zero,.132f,.118f,.102f);
            Oval(l.fist,flesh,new Vector3(.27f,.04f,0),.58f,.84f,.87f);
        }
        // Keep selectable hair separate. Rigid features share one draw per finish.
        foreach(var finish in new[]{flesh,hair,lip}){
            var group=new System.Collections.Generic.List<CombineInstance>();
            foreach(Transform part in head){
                if(part==crop||part==knot||part==band)continue;
                var mr=part.GetComponent<MeshRenderer>();
                if(!mr||mr.sharedMaterial!=finish)continue;
                group.Add(new CombineInstance{mesh=part.GetComponent<MeshFilter>().sharedMesh,
                    transform=Matrix4x4.TRS(part.localPosition,part.localRotation,part.localScale)});
                mr.enabled=false;
            }
            var layer=Pivot("Features",head);
            var combined=new Mesh{name="Facial detail"};combined.CombineMeshes(group.ToArray());
            layer.gameObject.AddComponent<MeshFilter>().sharedMesh=combined;
            layer.gameObject.AddComponent<MeshRenderer>().sharedMaterial=finish;
        }
    }
    public void Style(Color skin,Color shirt,int hairstyle,float bulk){
        flesh.color=skin;lip.color=skin*.58f;cloth.color=shirt;
        crop.gameObject.SetActive(hairstyle!=0);
        band.gameObject.SetActive(hairstyle==2);
        knot.gameObject.SetActive(hairstyle==2);
        build=Clamp(bulk,.85f,1.15f);
        spine.localScale=hips.localScale=new Vector3(build,1,build);
    }
    void Bone(Transform t,Vector3 from,Vector3 to){
        Vector3 d=to-from;
        t.localPosition=from;
        t.localRotation=Quaternion.FromToRotation(Y,d);
        t.localScale=new Vector3(build,d.magnitude,build);
    }
    // Two equal links. Keep the bend in a stable plane even at full extension.
    static Vector3 Joint(Vector3 a,Vector3 b,Vector3 pole,float length){
        Vector3 half=(b-a)*.5f;
        return a+half+Vector3.ProjectOnPlane(pole,half).normalized* Sqrt(Max(0,length*length-half.sqrMagnitude));
    }
    static float Ease(float x)=>SmoothStep(0,1,Clamp01(x));
    // Ease into recoil after the contact pose. A frozen lab clock holds the exact pose.
    Duel.Body lastBody;
    int lastId=-1;
    float sampled, transition, chain;
    bool wasWalking, wasFighting;
    float travelStart;
    string travel="";
    public void Pose(Duel.Body body,float time,float stride,bool fighting){
        int id=body.id;
        bool reset=body!=lastBody||time<sampled||wasFighting!=fighting;
        if(!reset&&fighting&&time==sampled&&id==lastId)return;
        sampled=time;wasFighting=fighting;
        var m=body.M;
        float wind=0,impact=0,drive=0,arc=0,follow=0;
        bool kick=id==3||id==24||id==2||id==4||id==6||id==8||id==10||id==14||id==16||id==21||id==27||id==28||id==33||id==34;
        bool grab=id==11||id==17||id==29, hook=id==31||id==5||id==13||id==23;
        bool upper=id==32||id==25||id==35||id==15;
        bool hop=id==24;
        bool jumping=fighting&&(body.jump>0||hop);
        bool lateral=fighting&&body.side!=0&&!body.wallLeap;
        bool moving=body.walk!=0&&!lateral&&!jumping;
        bool running=moving&&body.motion=="RUN";
        bool dash=moving&&(body.motion=="DASH"||body.motion=="BACKDASH");
        bool walking=moving&&!running&&!dash;
        if(reset){transition=chain=-100;lastId=-1;}
        if(!reset&&walking!=wasWalking){
            transition=time;
            foreach(var limb in sides)limb.startFoot=limb.foot.localPosition;
        }
        wasWalking=walking;
        if(id!=lastId){
            chain=-100;
            if(lastId>=0&&(id==12||id==13||id==18||id==19||id==21)){
                chain=time;
                foreach(var limb in sides)limb.startHand=limb.fist.localPosition;
            }
        }
        lastId=id;
        if(reset||travel!=body.motion){
            travelStart=time;travel=body.motion;
        }
        float ticks=(time-travelStart)*60f+1;
        float sideDir=lateral?Sign(body.side*body.face):0;
        float sideCycle=body.StepFrame>0?body.StepFrame/14f:ticks/17f;
        float sidestep=sideDir*Sin(PI*Repeat(sideCycle,1));
        float burst=dash?Sin(PI*Clamp01(ticks/9f))*Sign(body.walk*body.face):0;
        float spring=hop?Clamp01((body.f-5f)/17f):jumping?1-body.jump/(float)body.jumpTotal:0;
        float flight=4*spring*(1-spring)*(hop?.68f:body.jumpTotal==18?.43f:1f);
        float tuck=flight*flight;
        float homingStart=m!=null?m.start*.46f:0;
        bool tracing=m!=null&&Duel.Track(id)=="Homing"&&body.f>=homingStart&&body.f<m.start+m.active+3;
        if(!tracing)trail.emitting=false;
        if(reset)trail.Clear();
        if(m!=null){
            float u=(float)body.f/m.start;
            float r=Clamp01((body.f-m.start-m.active+1f)/m.recovery);
            wind=Sin(PI*Clamp01(u/(hook||upper?.72f:.61f)))*(id==0||id==18?.46f:1);
            impact=Ease((u-(kick?.55f:.38f))/(kick?.45f:.62f))*(1-Ease(r/.78f));
            arc=Sin(PI*Ease((u-.28f)/.72f));
            follow=Sin(PI*Ease(r));
            drive=Ease(u/.88f)*(1-Ease(r));
        }
        float breath=Sin(time*(fighting?4:2.3f));
        float duck=body.duck?1:0;
        if(id==4||id==25)duck=1-Ease(body.f/(float)m.start);
        if(id==7)duck=Max(.73f*drive,body.SlipsHigh?.69f:0);
        lastBody=body;
        float age=Max(0,body.reactionTicks-body.stun);
        string levelHit=body.reactionMove<0?"":Duel.moves[body.reactionMove].height;
        float shock=Ease(body.stun/10f)*(body.blocked?.32f:1)*Ease(age/2.5f);
        float snap=shock*(1-Ease((age-3)/7));
        float lowHit=levelHit=="Low"?shock:0;
        float headHit=levelHit=="High"?snap:0;
        float lift=Sin(PI*Clamp01(body.air/(float)body.airTotal));
        float phase=running?ticks*PI/10.5f:stride*PI/(fighting?.34f:.63f);
        float bob=moving?(running?.069f:.022f)*Cos(phase)*Cos(phase):0;
        bob+=flight*.405f-.087f*Abs(burst)-.062f*Abs(sidestep);
        float dip=wind*(id==25?.04f:upper?.23f:.065f)+(id==6||id==27?.35f:id==30?.115f:0)*drive;
        float fall=body.downTicks>0?1-body.downTicks/(float)body.downTotal:body.thrown>0?(35-body.thrown)/35f:0;
        float down=Ease(fall/.48f)*(1-Ease((fall-.68f)/.32f));
        float toss=body.thrown==0?0:Sin(PI*Clamp01(fall/.47f));
        float step=moving&&!fighting?Sin(phase):0;
        float push=id==30?.245f:id==31||id==32?.218f:grab?.194f:id==5||id==13||id==19?.158f:id==9||id==22?.182f:id==20?.235f:.103f;
        // Facing local +X, anatomical right is -Z on either spawn side.
        int striker=(id==0||id==2||id==5||id==7||id==8||id==11||id==13||id==14||id==18||id==21||id==23||id==26||id==31||id==33||id==34)?1:-1;
        if(kick&&body.strikingFoot!=0)striker=body.strikingFoot;
        Vector3 hip=new Vector3(
            -.07f*duck-.052f*shock-.055f*wind+(kick?.18f:push)*drive-.09f*toss,
            Lerp((fighting?.872f:.896f)-.072f*lowHit-duck*.316f-dip+.005f*breath+bob+lift*.59f,.16f,down)+.46f*toss,
            kick?-.096f*drive*striker:.018f*step);
        hip+=X*(.093f*burst)+Z*(.074f*sidestep);
        float turn=fighting?22f+drive*(-22f+striker*(id==33?86:id==30?68:id==16?64:hook?44:29))-striker*wind*12:step*-8;
        turn+=sidestep*14+flight*(body.wallLeap?54:12)+(body.twist?lift*58:0);
        if(body.StepFrame>0){
            float settle=Sin(PI*body.StepFrame/42f);
            hip-=Y*(.028f*settle);
            turn+=(body.motion=="STEP L"?1:-1)*6f*settle;
        }
        if(running)turn=-8-23*Sin(phase);
        if(grab)turn+=striker*follow*48;
        hips.SetLocalPositionAndRotation(hip,Quaternion.Euler(0,fighting?turn*.72f:step*8,0));
        float lean=(fighting?-8:0)+shock*14+lift*38-duck*12+wind*(-10)+(kick?17:-5)*drive;
        lean+=drive*(id==9?-13:id==10?15:id==14?19:id==16?14:0)-follow*(grab?17:0);
        lean+=drive*(id==30?-20:id==28?12:id==33?17:0);
        lean-=lowHit*19+(levelHit=="Mid"?snap*22:0);
        lean=Lerp(lean,88,down);
        lean-=13*burst+7*tuck+(running?12:0);
        var rot=Quaternion.Euler(8*sidestep,0,lean)*Quaternion.Euler(0,turn,0);
        spine.SetLocalPositionAndRotation(hip,rot);
        Vector3 skull=hip+rot*(Y*.728f)+X*.048f;
        neck.localPosition=hip+rot*(Y*.605f)+X*.024f;
        neck.localRotation=Quaternion.Euler(0,0,lean-18);
        head.SetLocalPositionAndRotation(skull,Quaternion.Euler(0,turn*.18f,Lerp((fighting?-8:0)+shock*13+headHit*16+lift*34,66,down)));
        // Sample delayed fabric and hair motion from the same clock as the pose.
        float lag=.42f*Sin(time*4-1)+.75f*wind-.65f*follow+snap+.4f*sidestep;
        jersey.localScale=new Vector3(1+.014f*breath,1,1+.021f*lag);
        if(knot.gameObject.activeSelf){
            knot.localPosition=new Vector3(-.087f-.009f*lag,.128f+.008f*lag,.009f*sidestep);
            band.localRotation=Quaternion.Euler(0,0,lag*9);
        }
        for(int i=0;i<2;i++){
            int s=i*2-1;
            var l=sides[i];
            float swing=moving?s*Sin(phase):0;
            float rise=moving?Max(0,s*Cos(phase)*Sign(body.walk*body.face)):0;
            Vector3 socket=hip+hips.localRotation*(Z*s*.089f*build);
            Vector3 ankle=new Vector3((fighting?s*.234f:0)+(fighting?.107f:.21f)*swing,
                .09f+rise*.108f+lift*(.68f+.09f*s),s*(fighting?.145f:.1f));
            float roll=0;
            if(moving&&!running&&!dash){
                // Cancel root travel during stance. Ease the free boot through its return.
                float travel=Asin(Clamp(swing,-1f,1f))*2f/PI;
                float halfStep=fighting?.17f:.315f;
                ankle.x=(fighting?s*.234f:0)+halfStep*(rise>0?Sin(travel*PI*.5f):travel);
                ankle.y+=rise*((fighting?.073f:.086f)*rise-.108f);
                roll=-10f*rise*rise;
            }
            if(lateral){
                // First foot opens the stance, second recovers under the hips.
                float footPhase=2*PI*sideCycle;
                ankle.z+=s*.178f*Abs(sidestep);
                ankle.y+=.102f*Max(0,s*sideDir*Sin(footPhase));
                ankle.x+=s*.077f*Abs(sidestep);
            }
            if(dash){
                float flightFoot=Max(0,-s*Sign(burst)*Sin(2*PI*Clamp01(ticks/9f)));
                ankle.x=s*(.234f+.123f*Abs(burst));
                ankle.y=.09f+.12f*flightFoot;
                roll=-21*flightFoot;
            }
            if(running){
                ankle.x=.34f*swing-.079f;
                ankle.y=.09f+rise*.26f;
                ankle.z=s*.105f;
                roll=-50*rise;
            }
            if(jumping){
                ankle+=Y*(flight*.405f+tuck*(s<0?.298f:.186f))+X*tuck*(s<0?.058f:-.096f);
                roll=-36*flight;
            }
            if(push>.14f&&s>0){
                ankle+=X*.13f*drive+Y*.06f*Sin(PI*drive);
            }
            if(!kick&&striker<0&&s<0){ankle+=drive*(X*.068f+Y*.046f);roll=-16*drive;}
            if(kick&&s==striker){
                float height=id==3?1.22f:id==27?.17f:id==34?.24f:id==28?1.04f:id==33?1.44f:hop?1.22f:id==4||id==21?1.09f:id==6?.192f:id==10?1.345f:id==14?1.29f:id==16?1.51f:.38f;
                ankle=Vector3.Lerp(ankle,new Vector3(.23f,.49f,s*.144f),drive);
                ankle=Vector3.Lerp(ankle,new Vector3(Min(gap,m.reach*.01f)-.162f,height,.008f),impact);
                if(id==8)ankle=Vector3.Lerp(ankle,new Vector3(.298f,.674f,.035f*s),impact);
                if(id==14)ankle=Vector3.Lerp(ankle,new Vector3(.44f,1.685f,.19f*s),arc);
                if(id==16||id==6||id==21||id==27||id==33)ankle+=s*Z*(id==16?.38f:.32f)*arc;
                if(id==3)ankle+=Y*.19f*arc;
                if(hop)ankle+=Y*.34f*arc;
                if(id==10)ankle+=Y*.21f*arc;
                ankle=socket+Vector3.ClampMagnitude(ankle-socket,.872f);
                roll=(id==10||id==14?52:id==8?-67:-22)*impact;
            }
            ankle=Vector3.Lerp(ankle,new Vector3(.68f,.098f,.18f*s),down)+Y*toss*(.89f+.12f*s);
            if(time-transition<.13f && id<0 && body.stun==0 && !jumping && !lateral && !running && !dash){
                float blend=Ease((time-transition+.01667f)/(walking?.083f:.133f));
                ankle=Vector3.Lerp(l.startFoot,ankle,blend);
                ankle.y+=.024f*Sin(PI*blend);
                roll*=blend;
            }
            // Both venues have flat decks at root height. Account for toe and heel pitch.
            float pitch=(roll+down*72)*Deg2Rad;
            ankle.y=Max(ankle.y,.09f*Cos(pitch)+(pitch<0?.197f:.089f)*Abs(Sin(pitch)));
            Vector3 knee=Joint(socket,ankle,X+Z*s*(.34f+.5f*duck)+Y*(down*3+(kick&&s==striker?drive*1.3f:0)),.438f);
            Bone(l.thigh,knee,socket);Bone(l.shin,ankle,knee);
            l.foot.SetLocalPositionAndRotation(ankle,Quaternion.Euler(0,-s*((fighting?19:6)+(kick&&s!=striker?drive*34:0)),roll+down*72));
            Vector3 shoulder=hip+rot*(Y*.473f+Z*s*.203f*build);
            Vector3 hand=shoulder+new Vector3(.05f-.275f*swing,-.595f+.072f*Abs(swing),s*.032f);
            if(fighting){
                hand=skull+new Vector3(body.guard?.168f:s>0?.264f:.144f,
                    body.guard?-.028f:s>0?-.135f:-.094f,s*.116f);
                hand+=Y*(.009f*breath-.24f*shock);
                hand+=Y*(.085f*flight-.065f*Abs(burst))+Z*(.092f*tuck*s-.049f*sidestep);
                if(running)hand=shoulder+new Vector3(.076f-.32f*swing,-.185f-.129f*swing,.043f*s);
                if(!kick&&m!=null&&(s==striker||grab)){
                    float level=m.height=="High"?1.59f:upper?1.48f:id==7?1.123f:1.29f;
                    hand+=wind*new Vector3(-.105f,upper?-.32f:-.084f,s*.056f);
                    hand=Vector3.Lerp(hand,new Vector3(Min(gap,m.reach*.01f)-.125f,level,0),impact);
                    if(grab)hand+=new Vector3(-.03f,s==striker?.127f:-.14f,s*.18f)*impact+new Vector3(-.14f,-.44f,-striker*.29f)*follow;
                    if(id==9)hand+=new Vector3(-.028f,.342f,.155f)*arc;
                    float path=body.f<=m.start?Sin(PI*impact):.27f*follow;
                    if(hook)hand+=Z*s*.24f*path;
                    if(upper)hand-=Y*.25f*path;
                }
                if(id==30)hand=Vector3.Lerp(hand,shoulder+new Vector3(.13f,.06f,-s*.22f),drive);
                if(id==29)hand+=new Vector3(-.07f,-.22f,-s*.045f)*impact;
                if(id==31&&s==striker)hand+=Z*s*.16f*arc;
                if(id==32&&s==striker)hand-=Y*.22f*arc;
                if(kick&&s==striker)hand+=drive*new Vector3(-.55f,-.32f,s*.23f);
            }
            hand=Vector3.Lerp(hand,new Vector3(-.22f,.16f,s*.55f),down);
            if(time-chain<.08f)hand=Vector3.Lerp(l.startHand,hand,Ease(body.f/4f));
            hand=shoulder+Vector3.ClampMagnitude(hand-shoulder,.656f);
            Vector3 elbow=Joint(shoulder,hand,new Vector3(-.6f,-1,s*(hook?.18f+impact*2:.32f)),.33f);
            elbow.y=Max(.07f,elbow.y);
            Bone(l.arm,elbow,shoulder);Bone(l.forearm,hand,elbow);
            l.fist.SetLocalPositionAndRotation(hand,Quaternion.FromToRotation(X,hand-elbow));
            if(tracing&&s==striker){
                trail.transform.localPosition=kick?ankle+l.foot.localRotation*X*.12f:hand;
                if(!trail.emitting){trail.Clear();trail.emitting=true;}
            }
        }
    }
}

