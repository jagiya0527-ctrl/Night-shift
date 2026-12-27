using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Block C studio. All geometry and light positions are local to the room.</summary>
public sealed class Apartment
{
    public static void Build(Transform parent)
    {
        var studio = new Apartment();
        studio.Shell();
        studio.Sleep();
        studio.Galley();
        studio.Bath();
        studio.Lounge();
        studio.Finish(parent);
        studio.Furnish(parent);
        LightRoom(parent);
    }

    public static void Upgrades(Transform parent, Resident r)
    {
        parent.Find("Breakfast").gameObject.SetActive(r.kitchenette);
        parent.Find("Butcher block").gameObject.SetActive(r.prepTable);
        parent.Find("Exercise mat").gameObject.SetActive(r.mat);
    }

    readonly Dictionary<Material,List<CombineInstance>> batches = new Dictionary<Material,List<CombineInstance>>();
    readonly Shader shader = Shader.Find(GraphicsSettings.currentRenderPipeline ? "Universal Render Pipeline/Lit" : "Standard");
    readonly Mesh cube = Shape(PrimitiveType.Cube), round = Shape(PrimitiveType.Cylinder), soft = Shape(PrimitiveType.Sphere);
    readonly Material ink, slate, oak, pine, paper, sage, tile, rust, brass, steel, ocean, sky, warm, ice;

    Apartment()
    {
        ink = Paint("Iron",0x171d20);
        slate = Paint("Wool",0x3d515b);
        oak = Paint("Walnut",0x76523b);
        pine = Paint("Ash",0xa77a54);
        paper = Paint("Linen",0xd9cbb1);
        sage = Paint("Patina",0x466c68);
        tile = Paint("Porcelain",0xb7c7bf);
        rust = Paint("Brick",0x994638);
        brass = Paint("Brass",0xd49953);
        steel = Paint("Nickel",0x899698);
        steel.SetFloat("_Metallic",.64f);
        ocean = Paint("Twilight",0x365c79,.48f);
        sky = Paint("Horizon",0x7198ac,.75f);
        warm = Paint("Tungsten",0xffb260,1.5f);
        ice = Paint("Cathode",0x8dc7dc,1.2f);
        Venue.Surface(slate);
        Venue.Surface(oak);
    }

    static Mesh Shape(PrimitiveType type)
    {
        var go = GameObject.CreatePrimitive(type);
        go.SetActive(false);
        var mesh = go.GetComponent<MeshFilter>().sharedMesh;
        if (Application.isPlaying) Object.Destroy(go);
        else Object.DestroyImmediate(go);
        return mesh;
    }

    static Color ColorOf(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);

    Material Paint(string name,int hex,float light=0)
    {
        var m = new Material(shader){name=name,color=ColorOf(hex)};
        m.SetFloat(GraphicsSettings.currentRenderPipeline ? "_Smoothness" : "_Glossiness",.23f);
        if(light>0){
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",ColorOf(hex)*light);
        }
        batches.Add(m,new List<CombineInstance>());
        return m;
    }

    void Box(Material m,float x,float y,float z,float w,float h,float d,float yaw=0,Mesh shape=null)
    {
        batches[m].Add(new CombineInstance{
            mesh=shape ? shape : cube,
            transform=Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0),new Vector3(w,h,d))
        });
    }

    void Can(Material m,float x,float y,float z,float diameter,float height)
        => Box(m,x,y,z,diameter,height/2,diameter,0,round);

    void Finish(Transform root)
    {
        foreach(var pair in batches){
            if(pair.Value.Count==0) continue;
            var mesh = new Mesh{name="Studio / "+pair.Key.name,indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(pair.Value.ToArray());
            if(pair.Key.IsKeywordEnabled("_NORMALMAP")) Venue.Project(mesh,1.4f);
            var go = new GameObject(mesh.name);
            go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=pair.Key;
            if(pair.Key.IsKeywordEnabled("_EMISSION")) renderer.shadowCastingMode=ShadowCastingMode.Off;
            pair.Value.Clear();
        }
    }

    void Shell()
    {
        Box(ink,0,-.1f,0,8,.16f,6);
        for(int i=0;i<30;i++){
            float z=-2.9f+i*.2f;
            float seam=(i*13%17-8)*.31f;
            Box(oak,(seam-4)/2,-.011f,z,seam+3.994f,.022f,.196f);
            Box(i%5==2?pine:oak,(seam+4)/2,-.011f,z,3.994f-seam,.022f,.196f);
        }
        Box(slate,0,1.65f,3.01f,8,3.3f,.12f);
        Box(sage,0,.52f,2.93f,8,1.04f,.05f);
        Box(pine,0,1.05f,2.9f,8,.035f,.09f);
        for(int s=-1;s<=1;s+=2){
            Box(slate,s*4,1.5f,.12f,.12f,3,5.8f);
            Box(ink,s*3.91f,.07f,.12f,.06f,.14f,5.8f);
            Box(oak,s*3.9f,2.92f,.12f,.13f,.14f,5.8f);
        }
        Box(ink,0,2.94f,2.82f,8,.18f,.23f);

        // Window facing the docks, with staggered warehouses and lit offices.
        Box(ink,-2.52f,1.91f,2.86f,2.64f,1.65f,.1f);
        Box(ocean,-2.52f,1.91f,2.79f,2.52f,1.53f,.05f);
        Box(sky,-2.52f,1.62f,2.75f,2.5f,.92f,.04f);
        for(int i=0;i<10;i++){
            float x=-3.64f+i*.25f,h=.32f+.1f*(i*7%5);
            Box(slate,x,1.16f+h/2,2.71f,.251f,h,.052f);
            for(int j=0;j<3;j++) if((i+j)%3!=0)
                Box((i+j)%2==0?warm:ice,x-.067f+j*.067f,1.07f+h,2.67f,.032f,.046f,.03f);
        }
        for(int j=0;j<5;j++) Box(ink,-3.78f+j*.63f,1.91f,2.62f,.045f,1.6f,.07f);
        Box(ink,-2.52f,2.18f,2.62f,2.58f,.042f,.08f);
        Box(pine,-2.52f,1.1f,2.67f,2.7f,.07f,.43f);
        for(int i=0;i<5;i++) Box(sage,-3.75f+i*.064f,1.92f,2.55f-i%2*.04f,.067f,1.65f,.13f);

        // Front door on right wall.
        Box(ink,3.88f,1.12f,0,.12f,2.24f,1.25f);
        Box(oak,3.79f,1.08f,0,.06f,2.16f,1.095f);
        Box(brass,3.73f,1.03f,-.39f,.08f,.25f,.066f);
        Box(brass,3.68f,.99f,-.31f,.055f,.039f,.2f);
        Box(brass,3.75f,1.62f,0,.05f,.055f,.055f);
        Box(slate,3.49f,.012f,0,.66f,.024f,1.13f);
        for(int i=0;i<9;i++) Box(oak,3.49f,.025f,-.45f+i*.112f,.59f,.005f,.042f);
    }

    void Sleep()
    {
        Box(ink,-2.45f,.18f,1.95f,2.2f,.35f,1.34f);
        Box(oak,-2.45f,.32f,1.95f,2.28f,.19f,1.42f);
        Box(paper,-2.45f,.5f,1.95f,2.18f,.22f,1.34f);
        Box(oak,-3.57f,.55f,1.95f,.1f,1.1f,1.42f);
        for(int j=0;j<2;j++) Box(paper,-3.14f,.64f,1.61f+.66f*j,.54f,.23f,.69f,j==0?7:-4,soft);
        Box(slate,-2.13f,.57f,1.95f,1.65f,.19f,1.39f);
        Box(slate,-2.13f,.48f,1.258f,1.65f,.32f,.04f);
        Box(tile,-2.86f,.665f,1.95f,.17f,.046f,1.4f);
        Box(rust,-1.64f,.68f,1.95f,.48f,.055f,1.43f);
        Box(rust,-1.64f,.48f,1.23f,.48f,.45f,.035f);
        for(int i=0;i<2;i++) Box(brass,-1.64f,.31f+i*.044f,1.208f,.48f,.014f,.012f);
        Can(ink,-1.11f,.3f,2.15f,.29f,.6f);
        Can(pine,-1.11f,.613f,2.15f,.41f,.05f);
        Can(brass,-1.11f,.83f,2.15f,.039f,.39f);
        Can(warm,-1.11f,1.07f,2.15f,.31f,.29f);
        Box(rust,-2.07f,.009f,.46f,2.81f,.018f,1.45f);
        for(int s=-1;s<=1;s+=2){
            Box(pine,-2.07f,.02f,.46f+s*.62f,2.66f,.005f,.036f);
            Box(pine,-2.07f+s*1.3f,.02f,.46f,.037f,.005f,1.27f);
        }
    }

    void Galley()
    {
        Box(ink,.36f,.46f,2.42f,1.93f,.92f,.8f);
        for(int i=0;i<3;i++){
            float x=-.28f+i*.64f;
            Box(sage,x,.46f,1.99f,.62f,.76f,.065f);
            Box(brass,x,.74f,1.94f,.22f,.026f,.032f);
            Box(oak,x,2.15f,2.56f,.63f,.76f,.65f);
            Box(pine,x,2.15f,2.22f,.602f,.72f,.047f);
            Box(ink,x,1.9f,2.18f,.18f,.022f,.038f);
        }
        Box(warm,.36f,1.75f,2.29f,1.78f,.028f,.055f);
        Box(paper,.36f,.935f,2.4f,2,.073f,1);
        Box(steel,-.19f,.98f,2.41f,.62f,.023f,.55f);
        Box(ink,-.19f,.996f,2.41f,.54f,.013f,.46f);
        Can(steel,-.19f,1.13f,2.71f,.04f,.31f);
        Box(steel,-.19f,1.27f,2.59f,.04f,.039f,.26f);
        for(int i=0;i<4;i++) Can(paper,.24f,1+i*.022f,2.23f,.22f,.021f);
        // The base studio includes a hot plate. The breakfast upgrade adds appliances.
        Box(ink,.88f,1,2.35f,.61f,.062f,.55f);
        Can(steel,.87f,1.09f,2.35f,.27f,.12f);
        Box(ink,.67f,1.13f,2.35f,.26f,.033f,.041f);
        Box(ink,.3f,1.34f,2.87f,1.99f,.77f,.05f);
        for(int i=0;i<8;i++) for(int j=0;j<4;j++)
            Box(tile,-.566f+i*.248f,1.077f+j*.188f,2.83f,.243f,.182f,.04f);
    }

    void Bath()
    {
        Box(ink,2.67f,1.28f,2.81f,2.38f,2.56f,.12f);
        for(int i=0;i<8;i++) for(int j=0;j<9;j++)
            Box(j==5?sage:tile,1.62f+i*.30f,.15f+j*.28f,2.72f,.293f,.273f,.08f);
        Box(sage,1.45f,1.28f,2.08f,.1f,2.56f,1.69f);
        Box(tile,2.65f,.074f,2.06f,2.27f,.148f,1.4f);
        Box(steel,2.65f,.15f,2.06f,2.11f,.015f,1.28f);
        Can(ink,2.51f,.16f,1.96f,.14f,.015f);
        Can(steel,2.35f,1.58f,2.59f,.052f,1.18f);
        Box(steel,2.35f,2.17f,2.34f,.051f,.049f,.55f);
        Can(steel,2.35f,2.11f,2.08f,.25f,.1f);
        Can(ink,2.35f,2.05f,2.08f,.24f,.028f);
        Box(steel,2.35f,1.02f,2.58f,.4f,.074f,.12f);
        Box(steel,2.66f,2.34f,1.38f,2.38f,.048f,.048f);
        for(int i=0;i<10;i++){
            float x=3.81f-i*.093f,z=1.38f+i%2*.063f;
            Box(i%2==0?sage:slate,x,1.28f,z,.095f,2,.106f);
            Box(paper,x,.53f,z-.055f,.095f,.085f,.01f);
            Box(steel,x,2.31f,1.38f,.018f,.11f,.019f);
        }
        Box(ice,2.65f,2.48f,2.6f,.84f,.06f,.08f);
        Box(sage,2.52f,.013f,.99f,1.19f,.026f,.49f);
        Box(pine,1.79f,.91f,2.44f,.5f,.04f,.3f);
        Can(rust,1.7f,1.04f,2.44f,.082f,.23f);
        Can(paper,1.87f,1,2.44f,.092f,.15f);
    }

    void Lounge()
    {
        // TV faces diagonally into the room from the open edge of the cutaway.
        Box(oak,-3.41f,.235f,-1.58f,.64f,.47f,1.55f);
        Box(ink,-3.31f,.51f,-1.58f,.36f,.08f,.57f);
        Box(ink,-3.31f,.89f,-1.58f,1.19f,.71f,.097f,-67);
        Box(ocean,-3.258f,.89f,-1.602f,1.12f,.635f,.022f,-67);
        Box(ice,-3.242f,.64f,-1.608f,1.12f,.027f,.012f,-67);
        Box(ink,-3.15f,.53f,-2.13f,.07f,.035f,.19f,10);
        for(int i=0;i<4;i++) Box(i%2==0?paper:rust,-3.07f,.15f+i*.052f,-1.6f,.16f,.047f,.33f);
        Box(slate,-1.35f,.2f,-1.93f,.83f,.4f,.88f);
        Box(sage,-1.35f,.43f,-1.93f,.86f,.13f,.86f);
        Box(slate,-.98f,.59f,-1.93f,.16f,.6f,.9f);
        for(int s=-1;s<=1;s+=2) Box(slate,-1.35f,.43f,-1.93f+s*.43f,.85f,.35f,.12f);
    }

    static Transform Group(Transform root,string name)
    {
        var part=new GameObject(name);
        part.transform.SetParent(root,false);
        part.SetActive(false);
        return part.transform;
    }

    void Furnish(Transform parent)
    {
        Box(steel,-.29f,1.52f,2.51f,.58f,.4f,.58f);
        Box(ink,-.33f,1.52f,2.208f,.414f,.29f,.05f);
        Box(ice,-.068f,1.59f,2.194f,.068f,.041f,.035f);
        Box(steel,-.29f,1.74f,2.51f,.61f,.047f,.61f);
        Finish(Group(parent,"Breakfast"));

        for(int s=-1;s<=1;s+=2) for(int t=-1;t<=1;t+=2)
            Box(ink,2.14f+s*.59f,.42f,-1.92f+t*.28f,.055f,.84f,.055f);
        Box(pine,2.14f,.86f,-1.92f,1.41f,.096f,.76f);
        Box(oak,2.32f,.93f,-1.91f,.62f,.044f,.41f);
        Can(paper,1.76f,1,-1.9f,.29f,.18f);
        Finish(Group(parent,"Butcher block"));

        Box(sage,.52f,.015f,-1.99f,1.87f,.03f,.77f);
        for(int s=-1;s<=1;s+=2) Box(paper,.52f+.84f*s,.031f,-1.99f,.029f,.003f,.77f);
        Finish(Group(parent,"Exercise mat"));
    }

    static void LightRoom(Transform parent)
    {
        void Lamp(string name,int color,Vector3 position,float intensity,float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent,false);
            light.transform.localPosition=position;
            light.color=ColorOf(color);
            light.type=LightType.Point;
            light.intensity=intensity;
            light.range=range;
        }
        var sun=new GameObject("Late light").AddComponent<Light>();
        sun.transform.SetParent(parent,false);
        sun.type=LightType.Directional;
        sun.transform.localRotation=Quaternion.Euler(49,-27,0);
        sun.color=ColorOf(0xffe2c2);
        sun.intensity=1.16f;
        sun.shadows=LightShadows.Soft;
        sun.shadowStrength=.72f;
        Lamp("Reading light",0xffad5e,new Vector3(-1.13f,1.33f,1.66f),2.14f,3.1f);
        Lamp("Galley light",0xffc981,new Vector3(.48f,1.52f,2.01f),.84f,2.2f);
        Lamp("Frosted tube",0x95d3e7,new Vector3(2.52f,2.21f,1.86f),1.46f,3.25f);
        Lamp("TV spill",0x7fc5ff,new Vector3(-2.92f,.96f,-1.63f),1.24f,2.65f);
    }
}

