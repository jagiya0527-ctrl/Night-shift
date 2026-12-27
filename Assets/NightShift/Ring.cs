using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

/// <summary>360-degree stage for the dockside rooftop. Keep the camera lane clear.</summary>
public sealed class Ring
{
    public Transform root = new GameObject("Pier 09  /  Rooftop").transform;
    readonly Dictionary<Material,List<CombineInstance>> parts = new Dictionary<Material,List<CombineInstance>>();
    readonly bool urp = GraphicsSettings.currentRenderPipeline != null;
    readonly System.Random random = new System.Random(903);
    readonly Shader shader;
    readonly Mesh cube;
    readonly Material mat,roof,steel,paint,rust,amber,ice,red,near,far,window;
    Quaternion yaw = Quaternion.identity;

    public Ring()
    {
        root.position = new Vector3(0,30,0);
        var source = GameObject.CreatePrimitive(PrimitiveType.Cube);
        source.SetActive(false);
        cube = source.GetComponent<MeshFilter>().sharedMesh;
        if(Application.isPlaying) Object.Destroy(source);
        else Object.DestroyImmediate(source);
        shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
        mat = Finish("Graphite canvas",0x394b55);
        roof = Finish("Roof tiles",0x1d2b34);
        steel = Finish("Railings",0x27343a);
        paint = Finish("Ivory paint",0xcbbfa4);
        rust = Finish("Safety paint",0xcd663d);
        amber = Finish("Sodium lamps",0xff9c46,3.4f);
        ice = Finish("Floodlights",0xb6e4ff,4.2f);
        red = Finish("Warning lights",0xf83a25,1.25f);
        near = DistanceLayer("Wharf",0x102031,false);
        far = DistanceLayer("Across the bay",0x203147,true);
        window = Finish("Canvas marks",0x202b31);
        Venue.Surface(mat,true);
        Venue.Surface(roof,true);
        roof.SetFloat("_Smoothness",.29f);
        steel.SetFloat("_Smoothness",.44f);steel.SetFloat("_Metallic",.58f);
        paint.SetFloat("_Smoothness",.32f);rust.SetFloat("_Smoothness",.3f);
        Horizon();
        Skyline();
        Platform();
        foreach(var p in parts)
        {
            if(p.Value.Count==0)continue;
            var mesh=new Mesh { name=p.Key.name,indexFormat=IndexFormat.UInt32 };
            mesh.CombineMeshes(p.Value.ToArray());
            if(p.Key==mat)Venue.Project(mesh,1);
            if(p.Key==roof)Venue.Project(mesh,2.4f);
            if(p.Key==near||p.Key==far)Venue.Project(mesh,14);
            Draw(mesh,p.Key);
        }
        parts.Clear();
        var key=new GameObject("Quay flood").AddComponent<Light>();
        key.transform.SetParent(root,false);key.type=LightType.Directional;
        key.transform.localRotation=Quaternion.Euler(49,-32,0);
        key.color=Tint(0xcfeaff);key.intensity=1.65f;
        key.shadows=LightShadows.Soft;key.shadowStrength=.84f;
        key.shadowBias=.35f;key.shadowNormalBias=.23f;
        Lamp("Cold work light",new Vector3(-1,4,-1.5f),0xd7eeff,4.2f,8);
        Lamp("Amber edge",new Vector3(3,2.6f,2),0xffb273,10.5f,7);
        Lamp("Harbour fill",new Vector3(-3,2,3),0x92ceff,8.4f,7);
    }

    Material DistanceLayer(string name,int tint,bool distant){
        var m=new Material(Shader.Find(urp?"Universal Render Pipeline/Unlit":"Unlit/Texture")){name=name};
        const int w=128,h=256;
        var t=new Texture2D(w,h,TextureFormat.RGB24,true){name=name+" facade",filterMode=FilterMode.Trilinear,anisoLevel=2};
        var pixels=new Color32[w*h];var rng=new System.Random(distant?123:476);
        for(int y=0;y<h;y+=12)for(int x=0;x<w;x+=8){
            float light=(float)rng.NextDouble();
            Color wall=Tint(tint)*(.84f+.16f*(float)rng.NextDouble());
            Color pane=light>.92f?Tint(0xcb9c6d):light>.78f?Tint(0x7394a3):wall*.64f;
            for(int j=0;j<12&&y+j<h;j++)for(int i=0;i<8;i++){
                Color c=(i>=2&&i<6&&j>=3&&j<8)?pane:wall;
                pixels[(y+j)*w+x+i]=Color.Lerp(c,Tint(0x50647e),distant?.38f:.07f);
            }
        }
        t.SetPixels32(pixels);t.Apply(true,true);m.mainTexture=t;
        parts.Add(m,new List<CombineInstance>());return m;
    }
    static Color Tint(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    Material Finish(string name,int c,float glow=0)
    {
        var m=new Material(shader){name=name};
        m.SetColor(urp?"_BaseColor":"_Color",Tint(c));
        m.SetFloat(urp?"_Smoothness":"_Glossiness",.16f);
        if(glow>0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",Tint(c)*glow);
        }
        parts.Add(m,new List<CombineInstance>());
        return m;
    }
    void Draw(Mesh mesh,Material material)
    {
        var g=new GameObject(mesh.name);
        g.transform.SetParent(root,false);
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        var render=g.AddComponent<MeshRenderer>();
        render.sharedMaterial=material;
        render.shadowCastingMode=material==steel?ShadowCastingMode.On:ShadowCastingMode.Off;
        if(material==far||material==near||material.shader.name.Contains("Unlit"))render.receiveShadows=false;
    }
    void Box(Material m,float x,float y,float z,float w,float h,float d,float angle=0)
    {
        parts[m].Add(new CombineInstance { mesh=cube,transform=Matrix4x4.TRS(
            yaw*new Vector3(x,y,z),yaw*Quaternion.Euler(0,0,angle),new Vector3(w,h,d)) });
    }
    void Lamp(string name,Vector3 pos,int tint,float power,float range)
    {
        var l=new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(root,false);
        l.transform.localPosition=pos;
        l.type=LightType.Point;l.range=range;l.intensity=power;l.color=Tint(tint);
    }
    void Horizon()
    {
        // An inward facing panoramic gradient stays behind all four harbour views.
        const int n=48;
        var verts=new Vector3[(n+1)*2];
        var uv=new Vector2[verts.Length];
        var idx=new int[n*6];
        for(int i=0;i<=n;i++)
        {
            float a=i*2*Mathf.PI/n;
            var p=66*new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
            int j=i*2;
            verts[j]=p+Vector3.down*24;verts[j+1]=p+Vector3.up*42;
            uv[j]=new Vector2(i/(float)n,0);uv[j+1]=new Vector2(i/(float)n,1);
            if(i==n)break;
            int k=i*6;
            idx[k]=j;idx[k+1]=j+1;idx[k+2]=j+2;
            idx[k+3]=j+2;idx[k+4]=j+1;idx[k+5]=j+3;
        }
        var sky=new Mesh{name="Dusk",vertices=verts,uv=uv,triangles=idx};
        sky.RecalculateNormals();
        var t=new Texture2D(512,256,TextureFormat.RGB24,false){wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[512*256];
        for(int y=0;y<256;y++)
        for(int x=0;x<512;x++)
        {
            float u=x/511f,v=(y-104)/123f;
            float sun=.5f+.5f*Mathf.Cos((u-.06f)*2*Mathf.PI);
            Color horizon=Color.Lerp(Tint(0x52728a),Tint(0xd58d71),sun*sun);
            Color top=Color.Lerp(Tint(0x425d77),Tint(0x0c192e),v);
            float clouds=Mathf.PerlinNoise(5+4*Mathf.Cos(u*2*Mathf.PI),y*.12f+Mathf.Sin(u*2*Mathf.PI));
            pixels[y*512+x]=Color.Lerp(horizon,top,v*3.3f)*(.85f+.25f*clouds);
        }
        t.SetPixels32(pixels);t.Apply(false,true);
        var skyMat=new Material(Shader.Find(urp?"Universal Render Pipeline/Unlit":"Unlit/Texture")){
            name="Afterglow",mainTexture=t,renderQueue=2499};
        Draw(sky,skyMat);
    }
    void Skyline()
    {
        for(int layer=0;layer<2;layer++)
        {
            int count=layer==0?68:36;
            float radius=layer==0?48:27;
            for(int i=0;i<count;i++)
            {
                yaw=Quaternion.Euler(0,i*360f/count,0);
                float peak=layer==0?random.Next(0,95)*.1f:random.Next(-12,32)*.1f;
                float width=layer==0?4.55f:4.72f;
                Material wall=layer==0?far:near;
                Box(wall,0,peak*.5f-6,radius,width,12+peak,3);
                Box(wall,.6f,peak+.36f,radius,2,.74f,2);
                if(i%4==1)
                {
                    Box(wall,.6f,peak+1.8f,radius,.094f,2.5f,.094f);
                    Box(red,.6f,peak+3.1f,radius,.15f,.15f,.15f);
                }
            }
        }
        var girder=new Material(Shader.Find(urp?"Universal Render Pipeline/Unlit":"Unlit/Color")){name="Crane iron",color=Tint(0x172430)};
        parts.Add(girder,new List<CombineInstance>());
        // Cantilever cranes with wire stays, suspended hook and navigation beacons.
        for(int i=0;i<4;i++)
        {
            yaw=Quaternion.Euler(0,24+i*90,0);
            const float z=19;
            for(int s=-1;s<=1;s+=2)
                Box(girder,s*.84f,.8f,z,.32f,10,.54f,s*5);
            Box(girder,0,5.8f,z,4,1,1);
            Box(girder,.4f,7.3f,z,.24f,3,.4f);
            Box(girder,2,6.23f,z,12,.25f,.72f);
            Box(girder,-1.76f,7.5f,z,.062f,4.96f,.09f,-60);
            Box(girder,4.18f,7.5f,z,.062f,7.98f,.09f,72);
            Box(girder,6.4f,4.3f,z,.038f,4,.04f);
            Box(girder,6.4f,2.28f,z,.32f,.41f,.31f);
            Box(amber,1.1f,5.8f,z-.54f,.96f,.43f,.06f);
            Box(red,.4f,8.85f,z,.15f,.15f,.15f);
            Box(red,8,6.23f,z,.13f,.13f,.13f);
        }
    }
    void Platform()
    {
        yaw=Quaternion.identity;
        Box(roof,0,-.32f,0,24,.4f,24);
        Box(steel,0,-.065f,0,5.12f,.1f,5.12f);
        Box(mat,0,-.01f,0,5,.02f,5);
        for(int i=0;i<48;i++)
        {
            yaw=Quaternion.Euler(0,i*7.5f,0);
            Box(i%12==0?rust:window,0,.001f,.84f,.096f,.002f,.035f);
        }
        for(int i=0;i<4;i++)
        {
            yaw=Quaternion.Euler(0,90*i,0);
            Box(paint,0,.001f,2.15f,4.33f,.002f,.03f);
            Box(rust,0,.001f,2.44f,4.84f,.002f,.06f);
            for(int k=-10;k<=10;k++)
                Box(k%5==0?paint:rust,k*.2f,.001f,2.28f,.05f,.002f,k%5==0?.14f:.048f);
            for(int k=-5;k<=5;k++)
                Box(steel,k*2,.48f,11,.06f,1.2f,.06f);
            for(int k=0;k<3;k++)Box(steel,0,.12f+k*.46f,11,22,.048f,.05f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(steel,s*4,1.53f,10.7f,.09f,3.3f,.09f);
                Box(roof,s*4,3.18f,10.7f,1.08f,.49f,.23f);
                for(int k=-2;k<=2;k++)Box(s==1?ice:amber,s*4+k*.2f,3.18f,10.55f,.154f,.36f,.05f);
                Box(steel,s*2,.2f,10,1.5f,.62f,.75f);
                // Service runs and ventilation live outside the camera orbit.
                Box(roof,s*7.7f,.46f,10,2.4f,1.16f,1.28f);
                Box(steel,s*7.7f,1.08f,10,2.48f,.1f,1.35f);
                for(int j=0;j<7;j++)Box(steel,s*7.7f,.21f+j*.107f,9.33f,2.17f,.046f,.065f);
                Box(red,s*8.55f,1.18f,10,.12f,.12f,.12f);
                Box(steel,s*4.66f,.016f,8.7f,8.86f,.16f,.19f);
                for(int j=1;j<=6;j++)Box(rust,s*j*1.4f,.016f,8.7f,.065f,.19f,.23f);
                for(int k=0;k<5;k++)Box(roof,s*2,.07f+.07f*k,9.61f,1.3f,.044f,.04f);
            }
        }
    }
}
