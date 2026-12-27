using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Static scenery behind the playable strip. All distances in metres.</summary>
public sealed class Venue
{
    readonly Transform hall = new GameObject("Pier 09  /  Union Hall").transform;
    public Transform Root=>hall;
    // Shared metric projection keeps grain scale consistent across combined primitives.
    public static void Project(Mesh mesh,float metres){
        var v=mesh.vertices;var n=mesh.normals;var uv=new Vector2[v.Length];
        for(int i=0;i<v.Length;i++){
            var p=v[i];var a=n[i];
            float x=Mathf.Abs(a.x),y=Mathf.Abs(a.y),z=Mathf.Abs(a.z);
            uv[i]=(y>=x&&y>=z?new Vector2(p.x,p.z):x>=z?new Vector2(p.z,p.y):new Vector2(p.x,p.y))/metres;
        }
        mesh.uv=uv;mesh.RecalculateTangents();
    }

    public static void Surface(Material m,bool seams=false){
        const int n=256;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true){
            name=m.name+" relief",filterMode=FilterMode.Trilinear,anisoLevel=4};
        var normals=new Color32[n*n];
        var colors=seams?new Color32[n*n]:null;
        var rng=new System.Random(914);
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=(float)rng.NextDouble()-.5f,v=(float)rng.NextDouble()-.5f;
            float k=seams?.105f:.16f;
            var normal=new Vector3(k*u,k*v,1).normalized;
            normals[y*n+x]=new Color(.5f+.5f*normal.x,.5f+.5f*normal.y,.5f+.5f*normal.z,1);
            if(seams){
                float edge=Mathf.Min(Mathf.Abs(x-128),Mathf.Abs(y-128));
                float grain=Mathf.PerlinNoise(x*.029f,y*.029f);
                float shade=(.86f+.10f*grain+.065f*u)*Mathf.Lerp(.65f,1,Mathf.Clamp01(edge));
                colors[y*n+x]=new Color(shade,shade,shade,1);
            }
        }
        tex.SetPixels32(normals);tex.Apply(true,true);
        m.SetTexture("_BumpMap",tex);m.SetFloat("_BumpScale",1);m.EnableKeyword("_NORMALMAP");
        if(seams){
            var weave=new Texture2D(n,n,TextureFormat.RGB24,true){name="Canvas weave",filterMode=FilterMode.Trilinear,anisoLevel=8};
            weave.SetPixels32(colors);weave.Apply(true,true);m.mainTexture=weave;
        }
    }

    readonly Dictionary<Material, List<CombineInstance>> batches = new Dictionary<Material, List<CombineInstance>>();
    readonly Shader standard = Shader.Find(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline ? "Universal Render Pipeline/Lit" : "Standard");
    readonly Mesh cube, cylinder;
    readonly Texture2D patina;
    readonly Material iron, rubber, concrete, enamel, wood, tape, steel, oxblood, bone, amber, light, blue, black;

    public Venue()
    {
        cube = Source(PrimitiveType.Cube);
        cylinder = Source(PrimitiveType.Cylinder);
        patina = Wear();
        iron = Finish("Mill scale", 0x26343a, .35f);
        black = Finish("Recess", 0x10191e);
        steel = Finish("Brushed steel", 0x737c7d, .54f);
        steel.SetFloat("_Metallic",.92f);
        iron.SetFloat("_Metallic",.48f);
        concrete = Finish("Cast concrete", 0x788384);
        enamel = Finish("Marine enamel", 0x315053, .22f);
        rubber = Finish("Rubber", 0x39434b, .19f);
        wood = Finish("Oiled oak", 0x956144, .26f);
        tape = Finish("Ochre", 0xd38b3e);
        bone = Finish("Canvas", 0xd1c7af, .17f);
        oxblood = Finish("Leather", 0x853e32, .25f);
        light = Finish("Tube", 0xcde9ef, 0, 1.25f);
        amber = Finish("Filament", 0xffb563, 0, 1.2f);
        blue = Finish("Dusk", 0x417193, 0, .7f);
        Surface(concrete);Surface(rubber);
        Architecture();
        Canteen();
        Lockers();
        foreach (var pair in batches)
        {
            var go = new GameObject(pair.Key.name);
            go.transform.SetParent(hall, false);
            var mesh = new Mesh { name = pair.Key.name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(pair.Value.ToArray());
            if(!pair.Key.IsKeywordEnabled("_EMISSION"))Project(mesh,1.6f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=pair.Key;
            if(pair.Key==black||pair.Key.IsKeywordEnabled("_EMISSION"))renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        batches.Clear();
        Lighting();
    }

    static Mesh Source(PrimitiveType shape)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.SetActive(false);
        var mesh = go.GetComponent<MeshFilter>().sharedMesh;
        if (Application.isPlaying) Object.Destroy(go);
        else Object.DestroyImmediate(go);
        return mesh;
    }

    static Color Tint(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

    // Tileable mottling, with a few small chips in the paint.
    static Texture2D Wear()
    {
        const int n = 256;
        var wear = new Texture2D(n,n,TextureFormat.RGB24,true) { name = "Salt wear",filterMode=FilterMode.Trilinear,anisoLevel=4 };
        var pixels = new Color32[n*n];
        var rng = new System.Random(92);
        for (int y=0;y<n;y++) for (int x=0;x<n;x++)
        {
            float a = Mathf.PerlinNoise(x*.033f,y*.033f);
            float b = Mathf.PerlinNoise(x*.115f,y*.115f);
            float fade = Mathf.Min(Mathf.Min(x,n-x),Mathf.Min(y,n-y));
            float v = Mathf.Lerp(205,147+82*a+35*b,Mathf.Min(1,fade/18));
            byte k = (byte)Mathf.Clamp(v+rng.Next(-21,22)-(rng.Next(150)==0?84:0),0,255);
            pixels[y*n+x] = new Color32(k,k,k,255);
        }
        wear.SetPixels32(pixels);
        wear.Apply(true,true);
        return wear;
    }

    Material Finish(string name,int hex,float sheen=.1f,float glow=0)
    {
        var mat = new Material(standard) { name = name, color = Tint(hex) };
        mat.SetFloat(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline ? "_Smoothness":"_Glossiness",sheen);
        if (glow>0)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",Tint(hex)*glow);
        }
        else mat.mainTexture = patina;
        batches.Add(mat,new List<CombineInstance>());
        return mat;
    }

    void Box(Material m,float x,float y,float z,float w,float h,float d,float angle=0)
        => Add(m,cube,new Vector3(x,y,z),new Vector3(w,h,d),angle);
    void Pipe(Material m,float x,float y,float z,float r,float h,float angle=0)
        => Add(m,cylinder,new Vector3(x,y,z),new Vector3(2*r,h*.5f,2*r),angle);
    void Add(Material m, Mesh shape, Vector3 position,Vector3 size,float angle)
    {
        batches[m].Add(new CombineInstance {
            mesh = shape,
            transform = Matrix4x4.TRS(position,Quaternion.Euler(0,0,angle),size)
        });
    }

    void Architecture()
    {
        Box(black,0,-.096f,0,18,.15f,12);
        for(int i=-6;i<=6;i++) for(int j=-3;j<=2;j++)
            Box(rubber,i*1.2f,-.04f,(j+.5f)*1.2f,1.2f,.08f,1.2f);
        foreach(int s in new[]{-1,1})
        {
            Box(tape,0,.001f,1.32f*s,5.06f,.002f,.026f);
            Box(tape,2.52f*s,.001f,0,.026f,.002f,2.64f);
            Box(bone,.46f*s,.001f,0,.038f,.002f,.38f);
            for(int j=-3;j<=3;j++)
                Box(bone,2.58f*s,.001f,j*.36f,.072f,.002f,.024f);
        }
        Box(black,0,1.13f,2.91f,16,2.26f,.2f);
        Box(enamel,0,.48f,2.795f,16,.96f,.04f);
        Box(tape,0,.97f,2.77f,16,.023f,.02f);
        Box(iron,0,.07f,2.74f,16,.14f,.08f);
        for(int i=-6;i<=6;i++)
            Box(concrete,i*1.22f,1.625f,2.82f,1.214f,1.28f,.075f);
        Box(blue,0,3.25f,3.19f,16,2.1f,.06f);
        // Shipyard skyline seen through the transom.
        for(int i=-15;i<=15;i++)
        {
            float h = .25f+.105f*((i*i+3)%7);
            Box(iron,i*.48f,2.2f+h*.5f,3.1f,.49f,h,.05f);
            if(i%3!=0) Box(amber,i*.48f,2.09f+h,3.05f,.09f,.034f,.02f);
            Box(iron,i*.48f,3.2f,2.72f,.033f,2,.09f);
        }
        Box(iron,0,3.08f,2.72f,16,.04f,.09f);
        Box(iron,0,2.28f,2.69f,16,.13f,.23f);
        Box(black,0,4.1f,0,18,.2f,14);
        for(int i=-3;i<3;i++)
        {
            float x = (i+.5f)*2.88f;
            Box(iron,x,2,2.52f,.15f,4,.26f);
            Box(iron,x,2,2.38f,.24f,4,.04f);
            Box(black,x,.23f,2.36f,.28f,.46f,.14f);
            for(float y=.5f;y<4;y+=.5f)
                for(int s=-1;s<=1;s+=2) Box(steel,x+.08f*s,y,2.35f,.021f,.021f,.02f);
            Box(iron,x,3.86f,0,.14f,.27f,9);
        }
        for(int i=0;i<2;i++) Pipe(iron,0,3.52f+i*.135f,2.3f,.046f,16,90);
        Box(iron,0,1.65f,2.7f,2.45f,.78f,.065f);
        Box(tape,-1.15f,1.65f,2.66f,.032f,.65f,.015f);
        Box(tape,1.15f,1.65f,2.66f,.032f,.65f,.015f);
        Letters("PIER 09",0,1.65f,2.65f,.27f,bone);
        for(int i=-1;i<=1;i++)
        {
            float x=i*2.88f;
            for(int s=-1;s<=1;s+=2) Pipe(iron,x+s*.57f,3.5f,1.64f,.009f,.95f);
            Box(iron,x,3,1.64f,1.64f,.09f,.21f);
            Box(i==-1?amber:light,x,2.933f,1.64f,1.55f,.05f,.14f);
        }
    }

    void Canteen()
    {
        const float x=-2.9f;
        Box(black,x,1.43f,2.56f,2.53f,1.65f,.25f);
        Box(wood,x,.46f,2.06f,2.53f,.92f,.64f);
        for(int i=-11;i<=11;i++) Box(iron,x+i*.108f,.43f,1.735f,.008f,.8f,.012f);
        Box(steel,x,.955f,2.04f,2.6f,.079f,.83f);
        Box(iron,x,.072f,1.734f,2.55f,.14f,.048f);
        Box(wood,x,1.53f,2.29f,2.49f,.047f,.31f);
        Box(amber,x,1.49f,2.29f,2.29f,.015f,.045f);
        for(int i=0;i<11;i++)
        {
            float px=x+.99f-i*.197f;
            Pipe(i%3==0?oxblood:steel,px,1.65f,2.28f,.054f,.19f);
            Pipe(iron,px,1.76f,2.28f,.025f,.05f);
        }
        for(int i=0;i<6;i++) Pipe(bone,x+.65f,1.01f+i*.021f,1.96f,.127f,.018f);
        Box(steel,x-.76f,1.2f,2.18f,.47f,.4f,.32f);
        Box(black,x-.76f,1.17f,1.997f,.4f,.24f,.06f);
        Pipe(bone,x-.76f,1.1f,1.93f,.054f,.1f);
        Letters("CANTEEN",x,2.02f,2.39f,.15f,amber);
        Pipe(steel,x,.31f,1.53f,.04f,.6f);
        Pipe(iron,x,.035f,1.53f,.18f,.066f);
        Pipe(oxblood,x,.66f,1.53f,.185f,.12f);
    }

    void Lockers()
    {
        for(int i=0;i<5;i++)
        {
            float x=2.36f+i*.375f;
            Box(iron,x,.98f,2.5f,.374f,1.94f,.46f);
            Box(enamel,x,1,2.25f,.355f,1.83f,.052f);
            Box(steel,x-.1f,1.03f,2.2f,.035f,.13f,.04f);
            Box(bone,x,1.8f,2.219f,.1f,.041f,.01f);
            for(int n=0;n<4;n++) Box(black,x,1.59f+n*.035f,2.218f,.22f,.016f,.013f);
        }
        for(int i=0;i<3;i++) Box(wood,3,.472f,1.63f+i*.131f,1.91f,.063f,.124f);
        for(int i=-1;i<=1;i+=2)
        {
            Box(iron,3+i*.74f,.225f,1.77f,.063f,.45f,.3f);
            Box(iron,3+i*.74f,.035f,1.77f,.13f,.067f,.41f);
        }
        Box(bone,3.61f,.55f,1.74f,.39f,.095f,.33f);
        Box(rubber,3.6f,.63f,1.72f,.37f,.066f,.33f);
        Pipe(steel,2.34f,.634f,1.77f,.053f,.26f);
        Pipe(iron,2.34f,.78f,1.77f,.042f,.033f);
        Pipe(oxblood,1.78f,1.23f,1.97f,.183f,1.33f);
        foreach(float y in new[]{.58f,1.76f,1.87f}) Pipe(black,1.78f,y,1.97f,.186f,.054f);
        Pipe(iron,1.78f,2.9f,1.97f,.015f,2.07f);
    }

    // Painted block lettering built from strokes, independent of installed fonts.
    void Letters(string word,float cx,float cy,float z,float h,Material ink)
    {
        float pitch = h*1.02f;
        for(int n=0;n<word.Length;n++)
        {
            float x=cx+pitch*(n-(word.Length-1)*.5f);
            string strokes = word[n] switch {
                'P'=>"abcef", 'I'=>"adg", 'E'=>"adefc", 'R'=>"abcefh", '0'=>"abdefi",
                '9'=>"abcdfi", 'C'=>"adef", 'A'=>"abcefi", 'N'=>"befij", 'T'=>"ag", _=>""
            };
            foreach(char c in strokes)
            {
                float r=h*.295f, t=h*.13f;
                if(c=='a'||c=='c'||c=='d') Box(ink,x,cy+(c=='a'?.5f:c=='d'?-.5f:0)*h,z,2*r+t,t,.009f);
                else if(c=='g') Box(ink,x,cy,z,t,h,.009f);
                else if(c=='h'||c=='j') Box(ink,x,cy-(c=='h'?.25f:0)*h,z,t,h*(c=='h'?.76f:1.14f),.009f,c=='h'?47:30);
                else Box(ink,x+(c=='f'||c=='e'?-r:r),cy+(c=='f'||c=='b'?.25f:-.25f)*h,z,t,h*.56f,.009f);
            }
        }
    }

    void Lighting()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Tint(0x8097ac);
        RenderSettings.ambientEquatorColor = Tint(0x545861);
        RenderSettings.ambientGroundColor = Tint(0x323233);
        Light key = Lamp("Overhead",LightType.Directional,0xffe1c7,1.38f,0,3,-2);
        key.transform.rotation = Quaternion.Euler(44,-32,0);
        key.shadows = LightShadows.Soft;
        key.shadowStrength=.72f;
        key.shadowBias=.42f;key.shadowNormalBias=.28f;
        Lamp("Transom",LightType.Directional,0x96cdff,.82f,0,3,2).transform.rotation = Quaternion.Euler(24,156,0);
        Lamp("Counter",LightType.Point,0xffaa62,3.1f,-2.94f,1.81f,1.54f).range=3.25f;
        Lamp("Mat",LightType.Point,0xb6dcff,2.6f,.52f,2.58f,1.6f).range=4.5f;
    }
    Light Lamp(string name,LightType type,int tint,float power,float x,float y,float z)
    {
        var lamp = new GameObject(name).AddComponent<Light>();
        lamp.transform.SetParent(hall,false);
        lamp.transform.position = new Vector3(x,y,z);
        lamp.type = type;
        lamp.color = Tint(tint);
        lamp.intensity = power;
        return lamp;
    }
}

