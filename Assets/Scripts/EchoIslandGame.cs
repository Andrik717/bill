using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EchoIslandGame : MonoBehaviour
{
    public static EchoIslandGame Instance;
    public Transform player;
    public Camera viewCamera;
    [Header("Imported CC0 nature assets")]
    public GameObject oakTreePrefab, palmTreePrefab, pineTreePrefab, bushPrefab, rockPrefab, grassPrefab, flowerPrefab;
    [Header("Imported CC0 ruin assets")]
    public GameObject ruinWallPrefab, ruinCornerPrefab, ruinHalfWallPrefab, ruinPillarPrefab, ruinTowerBasePrefab, ruinTowerMidPrefab, ruinTowerTopPrefab, ruinStairsPrefab, ruinRocksPrefab, ruinBridgePrefab;
    public int shrinesLit;
    public int memoriesFound;
    public bool started;
    public bool completed;
    public bool paused;
    public float pulseCooldown;
    public float pulseTime;
    public string notice = "Найди три древних источника света.";
    float noticeUntil;
    GUIStyle titleStyle, hudStyle, smallStyle, buttonStyle;
    readonly List<EchoBridge> bridges = new List<EchoBridge>();
    readonly List<MemoryShard> shards = new List<MemoryShard>();
    readonly List<EchoShrine> shrines = new List<EchoShrine>();
    Transform portal;
    Material stone, darkStone, grass, gold, cyan, water, waterfallMat, wood, leaf, crystal, glow;
    Light keyLight;
    float fpsSmoothed=60f;
    bool showPerformance=false;

    void Awake()
    {
        Instance = this;
        memoriesFound = PlayerPrefs.GetInt("EchoIsland_Memories", 0);
        BuildWorld();
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    Material MakeMat(string name, Color color, float metallic=0f, float smooth=.35f, bool emission=false)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material m = new Material(shader);
        m.name = name;
        m.color = color;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (emission && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 2.2f);
        }
        return m;
    }

    Texture2D MakeNoiseTexture(Color dark,Color light,int resolution,float scale)
    {
        Texture2D tex=new Texture2D(resolution,resolution,TextureFormat.RGB24,true);
        tex.name="Procedural natural surface";
        tex.wrapMode=TextureWrapMode.Repeat;
        tex.filterMode=FilterMode.Bilinear;
        for(int y=0;y<resolution;y++)
        for(int x=0;x<resolution;x++)
        {
            float u=(float)x/resolution,v=(float)y/resolution;
            float n=Mathf.PerlinNoise(u*scale,v*scale)*.58f+
                    Mathf.PerlinNoise(u*scale*3.7f+17f,v*scale*3.7f+9f)*.27f+
                    Mathf.PerlinNoise(u*scale*13f+3f,v*scale*13f+29f)*.15f;
            tex.SetPixel(x,y,Color.Lerp(dark,light,n));
        }
        tex.Apply(true,true);
        return tex;
    }

    GameObject Primitive(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Transform parent=null)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.position = pos;
        g.transform.localScale = scale;
        if (parent) g.transform.SetParent(parent, true);
        Renderer r = g.GetComponent<Renderer>();
        if (r && mat) r.sharedMaterial = mat;
        return g;
    }

    void BuildWorld()
    {
        stone = MakeMat("Weathered blue stone", new Color(.22f,.29f,.34f), .22f);
        darkStone = MakeMat("Deep basalt", new Color(.075f,.105f,.14f), .35f);
        grass = MakeMat("Island moss", new Color(.19f,.34f,.23f));
        gold = MakeMat("Old brass", new Color(.62f,.39f,.16f), .72f, .65f);
        cyan = MakeMat("Luminous turquoise", new Color(.12f,.85f,.95f), .25f, .8f, true);
        water = MakeMat("Abyss water", new Color(.025f,.17f,.24f), .35f, .8f);
        wood = MakeMat("Driftwood", new Color(.25f,.16f,.12f));
        leaf = MakeMat("Jade foliage", new Color(.10f,.39f,.27f));
        crystal = MakeMat("Memory crystal", new Color(.55f,.83f,1f), .25f, .9f, true);
        glow = MakeMat("Warm beacon light", new Color(1f,.62f,.22f), .1f, .8f, true);
        grass.mainTexture = MakeNoiseTexture(new Color(.12f,.25f,.13f),new Color(.38f,.48f,.22f),512,7f);
        stone.mainTexture = MakeNoiseTexture(new Color(.13f,.19f,.23f),new Color(.38f,.43f,.44f),512,11f);
        darkStone.mainTexture = MakeNoiseTexture(new Color(.035f,.055f,.075f),new Color(.19f,.23f,.25f),512,9f);
        water.mainTexture = MakeNoiseTexture(new Color(.015f,.12f,.17f),new Color(.06f,.34f,.39f),512,4f);
        waterfallMat = MakeWaterfallMaterial();
        waterfallMat.mainTexture = water.mainTexture;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.28f,.38f,.52f);
        RenderSettings.ambientEquatorColor = new Color(.19f,.25f,.28f);
        RenderSettings.ambientGroundColor = new Color(.07f,.09f,.12f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.10f,.19f,.25f);
        RenderSettings.fogDensity = .0065f;
        RenderSettings.ambientIntensity = 1.15f;
        RenderSettings.reflectionIntensity = .8f;
        QualitySettings.antiAliasing = 4;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.shadowDistance = 85f;
        Material sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetColor("_SkyTint",new Color(.45f,.62f,.72f));
        sky.SetColor("_GroundColor",new Color(.17f,.22f,.24f));
        sky.SetFloat("_AtmosphereThickness",1.25f);
        sky.SetFloat("_Exposure",1.15f);
        RenderSettings.skybox=sky;
        Camera.main?.gameObject.SetActive(false);

        // A floating island surrounded by a deep, reflective-looking ocean.
        Primitive("Endless sea", PrimitiveType.Plane, new Vector3(0,-12,4), new Vector3(120,1,120), water);
        BuildWaterfalls();
        Primitive("Floating island foundation", PrimitiveType.Sphere, new Vector3(0,-2.2f,5), new Vector3(39,7,43), darkStone);
        Primitive("Island upper shelf", PrimitiveType.Cylinder, new Vector3(0,-.05f,5), new Vector3(35f,.8f,37f), grass);
        Primitive("Mossy clearing", PrimitiveType.Cylinder, new Vector3(0,.27f,5), new Vector3(33.4f,.12f,35.4f), grass);

        // Broken rock teeth around the island rim.
        Random.InitState(4127);
        for (int i=0;i<34;i++)
        {
            float a=i*Mathf.PI*2/34f;
            float radius=Random.Range(15f,19f);
            Vector3 p=new Vector3(Mathf.Cos(a)*radius,Random.Range(-2.2f,-.2f),5+Mathf.Sin(a)*radius);
            GameObject rock=Primitive("Basalt island shard",PrimitiveType.Sphere,p,new Vector3(Random.Range(1.1f,2.7f),Random.Range(2f,5f),Random.Range(1.2f,2.8f)),darkStone);
            rock.transform.rotation=Quaternion.Euler(Random.Range(-20,20),Random.Range(0,360),Random.Range(-20,20));
        }

        // Ancient circular path and broken stepping stones.
        for(int i=0;i<18;i++)
        {
            float a=i*Mathf.PI*2/18f;
            Vector3 p=new Vector3(Mathf.Cos(a)*10.2f,.43f,5+Mathf.Sin(a)*10.2f);
            GameObject slab=Primitive("Ancient path slab",PrimitiveType.Cube,p,new Vector3(2.2f,.38f,1.45f),stone);
            slab.transform.rotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
        }

        // Ruined pillars, arches and vegetation.
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI*2/12f;
            Vector3 p=new Vector3(Mathf.Cos(a)*13.2f,.8f,5+Mathf.Sin(a)*13.2f);
            if(i%2==0)
            {
                Primitive("Ruined column",PrimitiveType.Cylinder,p+Vector3.up*1.1f,new Vector3(.65f,1.5f,.65f),stone);
                Primitive("Column capital",PrimitiveType.Cube,p+Vector3.up*2.7f,new Vector3(1.25f,.35f,1.25f),gold);
            }
            else
            {
                Primitive("Old standing stone",PrimitiveType.Cube,p+Vector3.up*.9f,new Vector3(.55f,1.8f,.42f),darkStone).transform.rotation=Quaternion.Euler(0,Random.Range(0,360),Random.Range(-8,8));
            }
        }
        BuildRuins();
        BuildVisualUpgrade();

        // Layered tree line, shrubs and ground cover using imported CC0 models.
        for(int i=0;i<13;i++)
        {
            float a=i*Mathf.PI*2f/13f;
            Vector3 p=new Vector3(Mathf.Cos(a)*11.7f,.55f,5f+Mathf.Sin(a)*11.7f);
            GameObject tree=(i%3==0)?palmTreePrefab:(i%3==1?oakTreePrefab:pineTreePrefab);
            SpawnArt(tree,p,Vector3.one*Random.Range(2.4f,3.2f),Random.Range(0,360),true);
        }
        for(int i=0;i<48;i++)
        {
            Vector3 p=new Vector3(Random.Range(-14f,14f),.48f,Random.Range(-10f,20f));
            if(new Vector2(p.x,p.z-5).magnitude>14.2f) continue;
            MakePlant(p);
        }
        for(int i=0;i<18;i++)
        {
            float a=i*Mathf.PI*2f/18f;
            Vector3 p=new Vector3(Mathf.Cos(a)*15.2f,.15f,5f+Mathf.Sin(a)*15.2f);
            SpawnArt(rockPrefab,p,Vector3.one*Random.Range(1.0f,1.8f),Random.Range(0,360),false);
        }

        // Three shrines, each with a distinct silhouette.
        AddShrine("Источник Рассвета",new Vector3(-8,.55f,8),new Color(1f,.55f,.2f));
        AddShrine("Источник Прилива",new Vector3(8,.55f,8),new Color(.12f,.75f,1f));
        AddShrine("Источник Тишины",new Vector3(0,.55f,16),new Color(.72f,.42f,1f));

        // Memory fragments tell the story and reward exploration.
        Vector3[] memoryPositions={
            new Vector3(-5,1.5f,1),new Vector3(5,1.4f,1),new Vector3(-12,1.3f,7),
            new Vector3(12,1.3f,7),new Vector3(0,2.2f,12),new Vector3(-3,1.7f,17),
            new Vector3(4,1.8f,19)
        };
        for(int i=0;i<memoryPositions.Length;i++)
        {
            GameObject s=Primitive("Echo memory "+(i+1),PrimitiveType.Sphere,memoryPositions[i],Vector3.one*.58f,crystal);
            s.AddComponent<MemoryShard>().index=i+1;
            AddPointLight(s.transform,new Color(.2f,.8f,1f),2.1f,5f);
            shards.Add(s.GetComponent<MemoryShard>());
        }

        // Hidden bridge links the outer ruins. A sonar pulse reveals and solidifies it.
        for(int i=0;i<7;i++)
        {
            Vector3 p=new Vector3(Mathf.Sin(i*.48f)*.85f,.45f,19.5f+i*1.1f);
            GameObject b=Primitive("Veiled bridge stone",PrimitiveType.Cube,p,new Vector3(1.35f,.35f,1.2f),cyan);
            EchoBridge bridge=b.AddComponent<EchoBridge>();
            bridge.rendererRef=b.GetComponent<Renderer>();
            bridge.colliderRef=b.GetComponent<Collider>();
            bridges.Add(bridge);
        }

        // The exit gate waits beyond the three restored sources.
        portal=new GameObject("The remembered gate").transform;
        portal.position=new Vector3(0,1.1f,24f);
        Primitive("Gate left monolith",PrimitiveType.Cube,new Vector3(-1.5f,2.2f,24),new Vector3(.5f,4.4f,.7f),stone,portal);
        Primitive("Gate right monolith",PrimitiveType.Cube,new Vector3(1.5f,2.2f,24),new Vector3(.5f,4.4f,.7f),stone,portal);
        Primitive("Gate crown",PrimitiveType.Cube,new Vector3(0,4.3f,24),new Vector3(3.5f,.5f,.7f),gold,portal);
        GameObject gateCore=Primitive("Gate core",PrimitiveType.Sphere,new Vector3(0,2.3f,24),new Vector3(1.3f,1.8f,.35f),cyan,portal);
        AddPointLight(gateCore.transform,new Color(.1f,.8f,1f),2.5f,7);
        portal.gameObject.AddComponent<GateTrigger>();

        // Distant floating rocks and soft atmosphere.
        for(int i=0;i<15;i++)
        {
            float a=i*2.4f;
            Vector3 p=new Vector3(Mathf.Cos(a)*Random.Range(24f,42f),Random.Range(-5f,8f),Mathf.Sin(a)*35f+4);
            Primitive("Distant floating stone",PrimitiveType.Sphere,p,new Vector3(Random.Range(1f,3f),Random.Range(1f,2.5f),Random.Range(1f,3f)),darkStone);
        }

        GameObject sun=new GameObject("Soft island sun");
        keyLight=sun.AddComponent<Light>();
        keyLight.type=LightType.Directional;keyLight.intensity=1.35f;keyLight.color=new Color(1f,.82f,.68f);
        keyLight.shadows=LightShadows.Soft;keyLight.shadowStrength=.82f;
        sun.transform.rotation=Quaternion.Euler(38,-28,0);
        RenderSettings.sun=keyLight;

        // First-person explorer.
        GameObject pObj=new GameObject("Explorer");
        pObj.transform.position=new Vector3(0,1.2f,-7f);
        CharacterController cc=pObj.AddComponent<CharacterController>();
        cc.height=1.8f;cc.radius=.34f;cc.center=new Vector3(0,0,0);
        player=pObj.transform;
        GameObject camObj=new GameObject("First Person Camera");
        camObj.tag="MainCamera";
        viewCamera=camObj.AddComponent<Camera>();
        viewCamera.fieldOfView=76;
        camObj.transform.SetParent(player);
        camObj.transform.localPosition=new Vector3(0,.58f,0);
        pObj.AddComponent<EchoPlayerController>();
        Light lamp=new GameObject("Hand lantern").AddComponent<Light>();
        lamp.type=LightType.Point;lamp.color=new Color(.35f,.8f,1f);lamp.intensity=1.1f;lamp.range=7;
        lamp.transform.SetParent(camObj.transform);lamp.transform.localPosition=new Vector3(.25f,-.25f,.35f);
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=120;
    }



    // Additional scenic dressing: layered tropical vegetation, temple details,
    // waterfall basins and warm/cool lighting accents. Uses built-in primitives only.
    void BuildVisualUpgrade()
    {
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.31f,.48f,.52f);
        RenderSettings.fogDensity = .0032f;
        RenderSettings.ambientIntensity = 1.25f;
        RenderSettings.reflectionIntensity = 1.05f;
        water.color = new Color(.025f,.23f,.29f);
        water.SetFloat("_Glossiness",.94f);
        water.SetFloat("_Metallic",.28f);

        // A richer tropical tree line behind the central ruins.
        for(int i=0;i<11;i++)
        {
            float a=(i+.35f)*Mathf.PI*2f/11f;
            Vector3 p=new Vector3(Mathf.Cos(a)*13.8f,.55f,5f+Mathf.Sin(a)*13.8f);
            float s=Random.Range(2.8f,3.8f);
            SpawnArt(palmTreePrefab,p,Vector3.one*s,Random.Range(0,360),true);
        }

        // Dense low foliage in irregular natural groups, leaving the central path open.
        for(int i=0;i<72;i++)
        {
            float a=Random.Range(0f,Mathf.PI*2f);
            float radius=Random.Range(7.5f,15.2f);
            Vector3 p=new Vector3(Mathf.Cos(a)*radius,.48f,5f+Mathf.Sin(a)*radius);
            if(Mathf.Abs(p.x)<4.2f && p.z<14f) continue;
            MakePlant(p);
        }

        // Weathered temple arch fragments around the three shrines.
        for(int shrine=0;shrine<3;shrine++)
        {
            Vector3 center=shrine==0?new Vector3(-8,.55f,8):
                           shrine==1?new Vector3(8,.55f,8):new Vector3(0,.55f,16);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 p=center+new Vector3(side*1.65f,1.35f,0);
                Primitive("Temple arch support",PrimitiveType.Cube,p,new Vector3(.32f,2.1f,.42f),stone);
                Primitive("Carved arch capital",PrimitiveType.Cube,p+Vector3.up*1.05f,new Vector3(.58f,.22f,.62f),gold);
            }
            Primitive("Broken temple lintel",PrimitiveType.Cube,center+Vector3.up*2.48f,
                new Vector3(3.55f,.28f,.48f),stone);
        }

        // Mossy boulder clusters soften the hard edge of the floating island.
        for(int i=0;i<22;i++)
        {
            float a=i*Mathf.PI*2f/22f+Random.Range(-.08f,.08f);
            Vector3 p=new Vector3(Mathf.Cos(a)*16.4f,Random.Range(-.1f,.5f),5f+Mathf.Sin(a)*16.4f);
            GameObject b=Primitive("Moss-covered rim boulder",PrimitiveType.Sphere,p,
                new Vector3(Random.Range(1.0f,2.1f),Random.Range(.55f,1.2f),Random.Range(1.0f,2.0f)),stone);
            b.transform.rotation=Quaternion.Euler(Random.Range(-12,12),Random.Range(0,360),Random.Range(-12,12));
        }

        // Quiet pools at the foot of the falls catch the light from the island.
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI*.5f+.25f;
            Vector3 p=new Vector3(Mathf.Cos(a)*17.2f,-11.72f,5f+Mathf.Sin(a)*17.2f);
            Primitive("Waterfall plunge pool",PrimitiveType.Cylinder,p,
                new Vector3(4.4f,.08f,3.1f),water);
            AddPointLight(new GameObject("Pool turquoise bounce").transform,new Color(.12f,.62f,.8f),.35f,5f);
        }

        // Small emissive wayfinding stones add scale and a subtle magical atmosphere.
        for(int i=0;i<14;i++)
        {
            float a=i*Mathf.PI*2f/14f;
            Vector3 p=new Vector3(Mathf.Cos(a)*9.1f,.62f,5f+Mathf.Sin(a)*9.1f);
            GameObject rune=Primitive("Ancient path rune",PrimitiveType.Sphere,p,
                new Vector3(.12f,.045f,.12f),cyan);
            AddPointLight(rune.transform,new Color(.08f,.62f,.9f),.22f,2.4f);
        }

        // Softer camera response and longer view distance for the open island vista.
        if(viewCamera)
        {
            viewCamera.farClipPlane=260f;
            viewCamera.nearClipPlane=.08f;
            viewCamera.allowHDR=true;
        }
    }

    Material MakeWaterfallMaterial()
    {
        Material m=MakeMat("Translucent cascading water",new Color(.24f,.78f,.9f,.62f),.05f,.88f,true);
        m.SetFloat("_Mode",3f);
        m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite",0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetInt("_Cull",0);
        m.renderQueue=3000;
        return m;
    }

    void BuildWaterfalls()
    {
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI*.5f+.25f;
            Vector3 outward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            Vector3 tangent=new Vector3(-outward.z,0,outward.x);
            Vector3 center=new Vector3(outward.x*16.8f,-.2f,5f+outward.z*16.8f);
            GameObject fall=new GameObject("Island waterfall "+(i+1));
            Mesh mesh=new Mesh();
            mesh.name="Waterfall ribbon";
            mesh.vertices=new Vector3[]{center-tangent*1.35f,center+tangent*1.35f,center-tangent*1.35f+Vector3.down*11.7f+outward*.8f,center+tangent*1.35f+Vector3.down*11.7f+outward*.8f};
            mesh.uv=new Vector2[]{new Vector2(0,1),new Vector2(1,1),new Vector2(0,0),new Vector2(1,0)};
            mesh.triangles=new int[]{0,2,1,2,3,1};
            mesh.RecalculateNormals();
            MeshFilter filter=fall.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
            MeshRenderer renderer=fall.AddComponent<MeshRenderer>();renderer.sharedMaterial=waterfallMat;
            // Waterfall mist is omitted here to avoid requiring Unity Particle System module.
        }
    }

    void BuildRuins()
    {
        SpawnArt(ruinStairsPrefab,new Vector3(0,.35f,12.4f),Vector3.one*1.15f,0,false);
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*6.2f;
            SpawnArt(ruinWallPrefab,new Vector3(x,.55f,11.2f),Vector3.one*1.05f,side<0?90:270,false);
            SpawnArt(ruinHalfWallPrefab,new Vector3(x,.6f,7.7f),Vector3.one*1.05f,side<0?90:270,false);
            SpawnArt(ruinPillarPrefab,new Vector3(x,.55f,14.4f),Vector3.one*1.15f,0,false);
            SpawnArt(ruinCornerPrefab,new Vector3(x,.55f,4.2f),Vector3.one,side<0?0:180,false);
        }
        Vector3[] towerSites={new Vector3(-13,.4f,1.5f),new Vector3(13,.4f,1.5f)};
        for(int i=0;i<towerSites.Length;i++)
        {
            Vector3 p=towerSites[i];
            SpawnArt(ruinTowerBasePrefab,p,Vector3.one*.9f,0,false);
            SpawnArt(ruinTowerMidPrefab,p+Vector3.up*2.15f,Vector3.one*.9f,0,false);
            if(i==0)SpawnArt(ruinTowerTopPrefab,p+Vector3.up*4.2f,Vector3.one*.9f,0,false);
            else SpawnArt(ruinRocksPrefab,p+Vector3.up*3.3f,Vector3.one*.95f,24,false);
        }
        for(int i=0;i<9;i++)
        {
            Vector3 p=new Vector3(-5.5f+i*1.35f,.48f,17.4f+Mathf.Sin(i*.8f)*.7f);
            SpawnArt(i%2==0?ruinRocksPrefab:ruinHalfWallPrefab,p,Vector3.one*Random.Range(.65f,1.05f),Random.Range(0,360),false);
        }
        SpawnArt(ruinBridgePrefab,new Vector3(0,.05f,20.2f),new Vector3(1.05f,.9f,1f),0,false);
    }

    void SpawnArt(GameObject prefab,Vector3 position,Vector3 scale,float yaw,bool solid)
    {
        if(!prefab)return;
        GameObject instance=Instantiate(prefab,position,Quaternion.Euler(0,yaw,0));
        instance.name=prefab.name+" (Island)";
        instance.transform.localScale=scale;
        if(solid)
        {
            CapsuleCollider capsule=instance.GetComponent<CapsuleCollider>();
            if(!capsule)capsule=instance.AddComponent<CapsuleCollider>();
            capsule.center=new Vector3(0,.65f,0);
            capsule.radius=.28f;
            capsule.height=1.5f;
        }
    }

    void MakePlant(Vector3 p)
    {
        float choice=Random.value;
        if(choice<.23f)SpawnArt(bushPrefab,p,Vector3.one*Random.Range(1.0f,1.7f),Random.Range(0,360),false);
        else if(choice<.40f)SpawnArt(flowerPrefab,p,Vector3.one*Random.Range(.7f,1.15f),Random.Range(0,360),false);
        else if(choice<.68f)SpawnArt(grassPrefab,p,Vector3.one*Random.Range(.75f,1.25f),Random.Range(0,360),false);
        else SpawnArt(rockPrefab,p,Vector3.one*Random.Range(.35f,.8f),Random.Range(0,360),false);
    }

    void AddShrine(string label,Vector3 p,Color color)
    {
        GameObject root=new GameObject(label);
        root.transform.position=p;
        Primitive("Shrine plinth",PrimitiveType.Cylinder,p+Vector3.up*.35f,new Vector3(2.1f,.7f,2.1f),darkStone,root.transform);
        Primitive("Brass ring",PrimitiveType.Cylinder,p+Vector3.up*.76f,new Vector3(1.65f,.16f,1.65f),gold,root.transform);
        Primitive("Rune obelisk",PrimitiveType.Cube,p+Vector3.up*1.75f,new Vector3(.55f,1.9f,.55f),stone,root.transform).transform.rotation=Quaternion.Euler(0,45,0);
        GameObject orb=Primitive("Dormant heart",PrimitiveType.Sphere,p+Vector3.up*2.2f,new Vector3(.55f,.75f,.55f),darkStone,root.transform);
        EchoShrine shrine=root.AddComponent<EchoShrine>();
        shrine.displayName=label;shrine.index=shrines.Count;shrine.orb=orb.GetComponent<Renderer>();shrine.litMaterial=MakeMat(label+" light",color,.2f,.8f,true);
        shrine.pointLight=AddPointLight(orb.transform,color,.1f,7);
        if(PlayerPrefs.GetInt("EchoIsland_Shrine_"+shrine.index,0)==1)
        {
            shrine.activated=true;shrine.orb.material=shrine.litMaterial;shrine.pointLight.intensity=4.5f;shrine.pointLight.range=13f;shrinesLit++;
        }
        shrines.Add(shrine);
    }

    Light AddPointLight(Transform parent,Color color,float intensity,float range)
    {
        GameObject g=new GameObject("Glow");
        g.transform.SetParent(parent);g.transform.localPosition=Vector3.zero;
        Light l=g.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.intensity=intensity;l.range=range;
        return l;
    }

    public void Begin()
    {
        started=true;paused=false;Time.timeScale=1;
        Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
        SetNotice("Остров помнит. Найди три источника и верни им свет.",5);
    }

    public void TogglePause()
    {
        if(!started||completed)return;
        paused=!paused;Time.timeScale=paused?0:1;
        Cursor.lockState=paused?CursorLockMode.None:CursorLockMode.Locked;
        Cursor.visible=paused;
    }

    public void Pulse()
    {
        if(!started||paused||pulseCooldown>0)return;
        pulseTime=7f;pulseCooldown=4.5f;
        foreach(EchoBridge b in bridges)b.Reveal(7f);
        foreach(MemoryShard s in shards)if(s&&!s.found)s.ShowPulse(7f);
        SetNotice("ЭХО: скрытые формы проявились.",2.2f);
    }

    public void Interact()
    {
        if(!started||paused||completed)return;
        Ray ray=viewCamera.ViewportPointToRay(new Vector3(.5f,.5f,0));
        if(Physics.Raycast(ray,out RaycastHit hit,4.2f))
        {
            MemoryShard shard=hit.collider.GetComponent<MemoryShard>();
            if(shard&&!shard.found){shard.Collect();return;}
            EchoShrine shrine=hit.collider.GetComponentInParent<EchoShrine>();
            if(shrine&&!shrine.activated){shrine.Activate();return;}
        }
        SetNotice("Подойди ближе и посмотри на объект.",1.8f);
    }

    public void ShrineActivated(EchoShrine shrine)
    {
        shrinesLit++;
        SetNotice(shrine.displayName+" пробуждён. Источники: "+shrinesLit+"/3",3.5f);
        if(shrinesLit>=3)SetNotice("Все источники горят. Иди к древним воротам на севере.",6);
    }

    public void MemoryCollected(MemoryShard shard)
    {
        memoriesFound++;
        string[] lines={
            "Воспоминание: здесь когда-то рос сад, который светился ночью.",
            "Воспоминание: хранители слушали остров, а не приказывали ему.",
            "Воспоминание: три источника удерживали остров над морем.",
            "Воспоминание: однажды голоса исчезли, и свет погас.",
            "Воспоминание: остров не мёртв — он просто ждёт ответа.",
            "Воспоминание: каждый найденный голос возвращает часть памяти.",
            "Воспоминание: последний хранитель оставил ворота открытыми."
        };
        SetNotice(lines[Mathf.Clamp(shard.index-1,0,lines.Length-1)],4.5f);
    }

    public void SetNotice(string text,float duration=2.5f){notice=text;noticeUntil=Time.time+duration;}

    public void Finish()
    {
        if(shrinesLit<3){SetNotice("Ворота закрыты. Сначала пробуди все три источника.",3);return;}
        completed=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        SetNotice("Ты вернул острову память.",999);
    }

    void Update()
    {
        if(Time.unscaledDeltaTime>0)fpsSmoothed=Mathf.Lerp(fpsSmoothed,1f/Time.unscaledDeltaTime,Time.unscaledDeltaTime*3f);
        if(Input.GetKeyDown(KeyCode.F3))showPerformance=!showPerformance;
        if(water)water.mainTextureOffset=new Vector2(Time.time*.012f,Time.time*.026f);
        if(waterfallMat)waterfallMat.mainTextureOffset=new Vector2(0,Time.time*.18f);
        if(pulseCooldown>0)pulseCooldown-=Time.deltaTime;
        if(pulseTime>0)pulseTime-=Time.deltaTime;
        if(Input.GetKeyDown(KeyCode.Escape)&&started&&!completed)TogglePause();
        if(Input.GetKeyDown(KeyCode.Q))Pulse();
        if(Input.GetKeyDown(KeyCode.E))Interact();
        if(portal&&player&&shrinesLit>=3&&Vector3.Distance(player.position,portal.position)<2.7f)Finish();
    }

    void OnGUI()
    {
        if(titleStyle==null)
        {
            titleStyle=new GUIStyle(GUI.skin.label){fontSize=44,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,normal={textColor=Color.white}};
            hudStyle=new GUIStyle(GUI.skin.label){fontSize=19,fontStyle=FontStyle.Bold,normal={textColor=Color.white}};
            smallStyle=new GUIStyle(GUI.skin.label){fontSize=14,normal={textColor=new Color(.78f,.88f,.92f)}};
            buttonStyle=new GUIStyle(GUI.skin.button){fontSize=18,fontStyle=FontStyle.Bold};
        }
        GUI.color=new Color(.025f,.055f,.075f,.82f);
        GUI.Box(new Rect(18,18,330,104),"");
        GUI.color=Color.white;
        GUI.Label(new Rect(36,28,300,32),"ЭХО ОСТРОВА",hudStyle);
        GUI.Label(new Rect(36,64,300,26),"Источники света: "+shrinesLit+"/3",smallStyle);
        GUI.Label(new Rect(Screen.width-260,24,240,26),"ПАМЯТЬ: "+memoriesFound+"/7",smallStyle);
        GUI.Label(new Rect(Screen.width-260,52,240,26),"ЭХО: "+(pulseCooldown<=0?"ГОТОВО":pulseCooldown.ToString("0.0")+" сек"),smallStyle);
        if(showPerformance)GUI.Label(new Rect(24,132,260,26),"FPS: "+Mathf.RoundToInt(fpsSmoothed)+"  |  F3 — скрыть",smallStyle);
        if(started&&!paused&&!completed)
        {
            GUIStyle cross=new GUIStyle(smallStyle){fontSize=24,alignment=TextAnchor.MiddleCenter};
            GUI.Label(new Rect(Screen.width/2-12,Screen.height/2-16,24,30),"+",cross);
            GUI.Label(new Rect(24,Screen.height-58,700,28),"WASD — движение   SHIFT — бег   SPACE — прыжок   Q — ЭХО   E — взаимодействие",smallStyle);
            if(Time.time<noticeUntil)DrawNotice(notice);
        }
        if(!started)
        {
            DrawOverlay();
            GUI.Label(new Rect(Screen.width/2-420,Screen.height/2-180,840,80),"ЭХО ОСТРОВА",titleStyle);
            GUI.Label(new Rect(Screen.width/2-390,Screen.height/2-85,780,60),"Остров потерял свои голоса. Верни свет трём древним источникам.",smallStyle);
            if(GUI.Button(new Rect(Screen.width/2-125,Screen.height/2+15,250,58),"НАЧАТЬ ПУТЕШЕСТВИЕ",buttonStyle))Begin();
            GUI.Label(new Rect(Screen.width/2-260,Screen.height/2+95,520,30),"Исследуй руины. Слушай эхо. Найди путь.",smallStyle);
        }
        if(paused)
        {
            DrawOverlay();
            GUI.Label(new Rect(Screen.width/2-180,Screen.height/2-100,360,60),"ПАУЗА",titleStyle);
            if(GUI.Button(new Rect(Screen.width/2-110,Screen.height/2,220,48),"ПРОДОЛЖИТЬ",buttonStyle))TogglePause();
            if(GUI.Button(new Rect(Screen.width/2-110,Screen.height/2+60,220,44),"В ГЛАВНОЕ МЕНЮ",buttonStyle)){SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);}
        }
        if(completed)
        {
            DrawOverlay();
            GUI.Label(new Rect(Screen.width/2-320,Screen.height/2-125,640,70),"ОСТРОВ ВСПОМНИЛ",titleStyle);
            GUI.Label(new Rect(Screen.width/2-300,Screen.height/2-35,600,50),"Ты вернул свет и услышал последний голос.",smallStyle);
            GUI.Label(new Rect(Screen.width/2-300,Screen.height/2+10,600,35),"Найдено воспоминаний: "+memoriesFound+"/7",hudStyle);
            if(GUI.Button(new Rect(Screen.width/2-110,Screen.height/2+70,220,48),"ИГРАТЬ СНОВА",buttonStyle))SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    void DrawOverlay()
    {
        GUI.color=new Color(.015f,.035f,.055f,.88f);
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    void DrawNotice(string msg)
    {
        GUI.color=new Color(.015f,.04f,.06f,.86f);
        GUI.Box(new Rect(Screen.width/2-310,70,620,58),"");
        GUI.color=Color.white;
        GUI.Label(new Rect(Screen.width/2-290,84,580,34),msg,smallStyle);
    }
}

public class EchoPlayerController : MonoBehaviour
{
    CharacterController controller; Transform cam; float pitch; float vertical; float walk=5.1f; float gravity=-22f;
    void Start(){controller=GetComponent<CharacterController>();cam=GetComponentInChildren<Camera>().transform;}
    void Update()
    {
        if(EchoIslandGame.Instance==null||!EchoIslandGame.Instance.started||EchoIslandGame.Instance.paused||EchoIslandGame.Instance.completed)return;
        float mx=Input.GetAxis("Mouse X")*2.1f;
        float my=Input.GetAxis("Mouse Y")*2.1f;
        transform.Rotate(Vector3.up*mx);
        pitch=Mathf.Clamp(pitch-my,-82,82);cam.localRotation=Quaternion.Euler(pitch,0,0);
        Vector3 move=transform.right*Input.GetAxisRaw("Horizontal")+transform.forward*Input.GetAxisRaw("Vertical");
        if(move.sqrMagnitude>1)move.Normalize();
        float speed=Input.GetKey(KeyCode.LeftShift)?8f:walk;
        if(controller.isGrounded&&vertical<0)vertical=-2f;
        if(controller.isGrounded&&Input.GetKeyDown(KeyCode.Space))vertical=8f;
        vertical+=gravity*Time.deltaTime;
        controller.Move((move*speed+Vector3.up*vertical)*Time.deltaTime);
    }
}

public class EchoShrine : MonoBehaviour
{
    public string displayName;
    public int index;
    public Renderer orb;
    public Material litMaterial;
    public Light pointLight;
    public bool activated;
    public void Activate()
    {
        if(activated)return;
        if(EchoIslandGame.Instance.pulseTime<=0f)
        {
            EchoIslandGame.Instance.SetNotice("Источник не слышит тебя. Сначала нажми Q — ЭХО.",2.8f);
            return;
        }
        activated=true;
        if(orb)orb.material=litMaterial;
        if(pointLight){pointLight.intensity=4.5f;pointLight.range=13f;}
        PlayerPrefs.SetInt("EchoIsland_Shrine_"+index,1);PlayerPrefs.Save();
        EchoIslandGame.Instance.ShrineActivated(this);
    }
}

public class MemoryShard : MonoBehaviour
{
    public int index;
    public bool found;
    Renderer rend; Collider col; float baseY; float phase; float pulseUntil;
    void Start(){rend=GetComponent<Renderer>();col=GetComponent<Collider>();baseY=transform.position.y;phase=index*.8f;if(PlayerPrefs.GetInt("EchoIsland_Memory_"+index,0)==1){found=true;Destroy(gameObject);}}
    void Update()
    {
        if(found)return;
        transform.Rotate(0,48*Time.deltaTime,0);
        Vector3 p=transform.position;p.y=baseY+Mathf.Sin(Time.time*1.6f+phase)*.18f;transform.position=p;
        if(Time.time<pulseUntil&&rend)rend.material.color=Color.white;
    }
    public void ShowPulse(float duration){pulseUntil=Time.time+duration;}
    public void Collect()
    {
        if(found)return;found=true;
        PlayerPrefs.SetInt("EchoIsland_Memory_"+index,1);PlayerPrefs.SetInt("EchoIsland_Memories",EchoIslandGame.Instance.memoriesFound+1);PlayerPrefs.Save();
        EchoIslandGame.Instance.MemoryCollected(this);
        Destroy(gameObject);
    }
}

public class EchoBridge : MonoBehaviour
{
    public Renderer rendererRef;
    public Collider colliderRef;
    float visibleUntil;
    void Start(){SetVisible(false);}
    public void Reveal(float duration){visibleUntil=Time.time+duration;SetVisible(true);}
    void Update(){if(visibleUntil>0&&Time.time>visibleUntil){visibleUntil=0;SetVisible(false);}}
    void SetVisible(bool value)
    {
        if(rendererRef)rendererRef.enabled=value;
        if(colliderRef)colliderRef.enabled=value;
    }
}

public class GateTrigger : MonoBehaviour
{
    // Gate completion is checked by the main game controller.
}
