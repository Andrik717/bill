using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class VaultGame : MonoBehaviour
{
    public static VaultGame I;
    public int carried;
    public double money;
    public int level = 1;
    public int tool = 0; // 0 hands, 1 bucket, 2 vacuum
    public int toolPower = 1;
    public int totalShredded;
    public Transform player;
    public Transform shredder;
    public Camera playerCamera;
    readonly List<GameObject> notes = new List<GameObject>();
    GUIStyle hud, small, button;
    bool showUpgrades;
    float hintUntil;
    string hint = "WASD — move  |  Mouse — look  |  LMB — collect  |  E — shred";

    Material matFloor, matWall, matMetal, matGold, matGreen, matDark, matGlow;

    void Awake()
    {
        I = this;
        money = PlayerPrefs.GetFloat("BILL_money", 0);
        totalShredded = PlayerPrefs.GetInt("BILL_shredded", 0);
        level = Mathf.Max(1, PlayerPrefs.GetInt("BILL_level", 1));
        tool = PlayerPrefs.GetInt("BILL_tool", 0);
        toolPower = Mathf.Max(1, PlayerPrefs.GetInt("BILL_power", 1));
        BuildWorld();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    Material Mat(string name, Color c, float metallic = 0, float smooth = .35f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.name = name; m.color = c; m.SetFloat("_Metallic", metallic); m.SetFloat("_Glossiness", smooth);
        return m;
    }

    GameObject Cube(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name; g.transform.position = pos; g.transform.localScale = scale;
        if (parent) g.transform.SetParent(parent, true);
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    void BuildWorld()
    {
        matFloor = Mat("Vault copper floor", new Color(.30f,.19f,.17f), .55f);
        matWall = Mat("Warm vault panels", new Color(.34f,.29f,.32f), .35f);
        matMetal = Mat("Industrial steel", new Color(.12f,.17f,.22f), .8f);
        matGold = Mat("Polished gold", new Color(1f,.58f,.05f), .72f, .72f);
        matGreen = Mat("Banknote green", new Color(.16f,.66f,.20f), .05f);
        matDark = Mat("Dark machinery", new Color(.035f,.05f,.07f), .7f);
        matGlow = Mat("Neon amber", new Color(1f,.68f,.12f), .2f);
        RenderSettings.ambientLight = new Color(.52f,.49f,.47f);
        RenderSettings.fog = true; RenderSettings.fogColor = new Color(.23f,.19f,.2f); RenderSettings.fogDensity = .008f;

        Cube("Vault floor", new Vector3(0,-.35f,0), new Vector3(34,.6f,34), matFloor);
        Cube("Back wall", new Vector3(0,5,17), new Vector3(34,11,.8f), matWall);
        Cube("Left wall", new Vector3(-17,5,0), new Vector3(.8f,11,34), matWall);
        Cube("Right wall", new Vector3(17,5,0), new Vector3(.8f,11,34), matWall);
        Cube("Ceiling", new Vector3(0,10.5f,0), new Vector3(34,.5f,34), matDark);
        for (int x=-15;x<=15;x+=5)
        {
            Cube("Wall rib", new Vector3(x,5,16.45f), new Vector3(.22f,10,.22f), matMetal);
            Cube("Ceiling beam", new Vector3(x,10.15f,0), new Vector3(.28f,.3f,33), matMetal);
        }
        for (int z=-14;z<=14;z+=5) Cube("Side wall rib", new Vector3(-16.45f,5,z), new Vector3(.22f,10,.22f), matMetal);
        for (int x=-12;x<=12;x+=4) for(int z=-12;z<=12;z+=4)
        {
            var l = new GameObject("Vault ceiling light").AddComponent<Light>();
            l.type=LightType.Point; l.color=new Color(1f,.78f,.52f); l.intensity=2.1f; l.range=8;
            l.transform.position=new Vector3(x,9.7f,z);
        }

        // Shredder machine
        shredder = new GameObject("Industrial shredder").transform;
        shredder.position = new Vector3(10,0,7);
        Cube("Shredder base", new Vector3(10,1,7), new Vector3(5,2,3.2f), matMetal, shredder);
        Cube("Shredder front", new Vector3(10,2.4f,5.35f), new Vector3(4.5f,1.1f,.18f), matDark, shredder);
        Cube("Shredder top", new Vector3(10,3.1f,7), new Vector3(4.8f,.35f,3.1f), matGold, shredder);
        Cube("Feed slot", new Vector3(10,3.32f,6.1f), new Vector3(3.4f,.08f,.75f), matDark, shredder);
        Cube("Control screen", new Vector3(10,2.45f,5.22f), new Vector3(1.7f,.55f,.08f), matGlow, shredder);
        for(int i=0;i<8;i++) Cube("Vent",new Vector3(8.4f+i*.45f,2.35f,5.2f),new Vector3(.12f,.32f,.06f),matGold,shredder);
        var light = new GameObject("Shredder status light").AddComponent<Light>();
        light.color=new Color(1,.55f,.08f); light.intensity=3; light.range=5; light.transform.position=new Vector3(10,3.7f,7);

        // Money mound: individually collectible bills, densely layered toward the back-left.
        Random.InitState(717);
        for(int i=0;i<460;i++)
        {
            float x=Random.Range(-14.5f,5.5f), z=Random.Range(-13f,5.5f);
            float mound=Mathf.Max(0, 3.6f - Mathf.Sqrt((x+4)*(x+4)+(z+4)*(z+4))*.20f);
            float y=Random.Range(.08f,.18f)+mound*Random.Range(.15f,.95f);
            var b=Cube("Collectible banknote",new Vector3(x,y,z),new Vector3(.62f,.055f,.29f),matGreen);
            b.transform.rotation=Quaternion.Euler(Random.Range(-3,3),Random.Range(0,360),Random.Range(-8,8));
            var note=b.AddComponent<MoneyNote>(); note.value=Random.Range(1,4);
            notes.Add(b);
        }

        // Player and camera
        var p = new GameObject("Player");
        p.transform.position = new Vector3(0,1.2f,-11);
        var cc=p.AddComponent<CharacterController>(); cc.height=1.8f; cc.radius=.35f; cc.center=new Vector3(0,0,0);
        player=p.transform;
        var cam=new GameObject("Player Camera").AddComponent<Camera>();
        cam.transform.SetParent(player); cam.transform.localPosition=new Vector3(0,.55f,0); cam.tag="MainCamera";
        cam.fieldOfView=78; playerCamera=cam;
        p.AddComponent<PlayerLookMove>();
        var lamp=new GameObject("Player flashlight").AddComponent<Light>();
        lamp.type=LightType.Spot; lamp.range=13; lamp.spotAngle=65; lamp.intensity=1.2f;
        lamp.transform.SetParent(cam.transform); lamp.transform.localPosition=Vector3.zero; lamp.transform.localRotation=Quaternion.identity;

        var sun=new GameObject("Vault key light").AddComponent<Light>();
        sun.type=LightType.Directional; sun.intensity=1.1f; sun.transform.rotation=Quaternion.Euler(48,-32,0);
        gameObject.AddComponent<AudioSource>();
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            bool locked=Cursor.lockState==CursorLockMode.Locked;
            Cursor.lockState=locked?CursorLockMode.None:CursorLockMode.Locked; Cursor.visible=locked;
        }
        if(Input.GetKeyDown(KeyCode.U)) showUpgrades=!showUpgrades;
        if(Input.GetKeyDown(KeyCode.E)) TryShred();
        if(Input.GetMouseButtonDown(0) && Cursor.lockState==CursorLockMode.Locked) TryCollect();
        if(Input.GetKeyDown(KeyCode.Alpha1)) hint="Hands selected";
        if(Input.GetKeyDown(KeyCode.Alpha2) && tool>=1) hint="Bucket selected";
        if(Input.GetKeyDown(KeyCode.Alpha3) && tool>=2) hint="Vacuum selected";
    }

    void TryCollect()
    {
        Ray ray=playerCamera.ScreenPointToRay(new Vector3(Screen.width*.5f,Screen.height*.5f));
        if(Physics.Raycast(ray,out RaycastHit hit,5f))
        {
            MoneyNote note=hit.collider.GetComponent<MoneyNote>();
            if(note)
            {
                int amount=tool==0?1:tool==1?3:7;
                amount*=toolPower;
                int value=note.value*amount;
                carried+=value;
                Destroy(note.gameObject);
                hint="+"+value+" bills collected"; hintUntil=Time.time+2;
            }
        }
    }

    void TryShred()
    {
        if(Vector3.Distance(player.position,shredder.position)>7f)
        { hint="Подойди к измельчителю"; hintUntil=Time.time+2; return; }
        if(carried<=0) { hint="Сначала собери банкноты"; hintUntil=Time.time+2; return; }
        int amount=carried; carried=0;
        double payout=amount*(1.0+level*.12);
        money+=payout; totalShredded+=amount;
        level=1+totalShredded/100;
        PlayerPrefs.SetFloat("BILL_money",(float)money);
        PlayerPrefs.SetInt("BILL_shredded",totalShredded); PlayerPrefs.SetInt("BILL_level",level);
        PlayerPrefs.Save();
        hint="Измельчено "+amount+" банкнот  •  +$"+payout.ToString("0.00"); hintUntil=Time.time+4;
    }

    int UpgradeCost => 25*toolPower*toolPower;
    void BuyPower()
    {
        if(money>=UpgradeCost){money-=UpgradeCost;toolPower++;Save();hint="Сила сбора улучшена!";}
        else hint="Недостаточно денег";
    }
    void BuyTool()
    {
        int cost=tool==0?150:tool==1?1200:0;
        if(tool<2 && money>=cost){money-=cost;tool++;Save();hint="Новый инструмент разблокирован!";}
        else hint=tool>=2?"Вакуум уже разблокирован":"Нужно $"+cost;
    }
    void Save()
    {
        PlayerPrefs.SetFloat("BILL_money",(float)money);PlayerPrefs.SetInt("BILL_tool",tool);PlayerPrefs.SetInt("BILL_power",toolPower);PlayerPrefs.Save();
    }

    void OnGUI()
    {
        if(hud==null){hud=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,normal={textColor=Color.white}};small=new GUIStyle(hud){fontSize=14};button=new GUIStyle(GUI.skin.button){fontSize=16,fontStyle=FontStyle.Bold};}
        GUI.color=new Color(.025f,.035f,.05f,.88f);GUI.Box(new Rect(18,18,290,104),"");GUI.color=Color.white;
        GUI.Label(new Rect(34,27,260,32),"$"+money.ToString("N2"),hud);
        GUI.Label(new Rect(34,62,260,24),"LVL "+level+"    •    В сумке: "+carried,small);
        GUI.Label(new Rect(Screen.width-270,24,245,30),"BILL  /  VAULT TYCOON",small);
        GUI.Label(new Rect(20,Screen.height-48,600,26),hint,small);
        GUI.Label(new Rect(Screen.width/2-180,Screen.height-42,360,24),"WASD  •  Мышь  •  ЛКМ собрать  •  E измельчить  •  U улучшения",small);
        if(showUpgrades)
        {
            GUI.color=new Color(.025f,.035f,.05f,.96f);GUI.Box(new Rect(Screen.width/2-190,Screen.height/2-145,380,290),"");GUI.color=Color.white;
            GUI.Label(new Rect(Screen.width/2-160,Screen.height/2-125,320,34),"УЛУЧШЕНИЯ",hud);
            GUI.Label(new Rect(Screen.width/2-160,Screen.height/2-80,320,25),"Инструмент: "+(tool==0?"Руки":tool==1?"Ведро":"Вакуум"),small);
            GUI.Label(new Rect(Screen.width/2-160,Screen.height/2-52,320,25),"Мощность сбора: x"+toolPower,small);
            if(GUI.Button(new Rect(Screen.width/2-160,Screen.height/2-12,320,42),"Улучшить сбор — $"+UpgradeCost))BuyPower();
            int cost=tool==0?150:1200;
            if(GUI.Button(new Rect(Screen.width/2-160,Screen.height/2+40,320,42),tool>=2?"Все инструменты открыты":"Разблокировать следующий инструмент — $"+cost))BuyTool();
            if(GUI.Button(new Rect(Screen.width/2-160,Screen.height/2+94,320,36),"Закрыть (U)"))showUpgrades=false;
        }
        if(Cursor.lockState==CursorLockMode.Locked)
        {
            GUIStyle cross=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,normal={textColor=new Color(1f,.88f,.58f)}};
            GUI.Label(new Rect(Screen.width/2-12,Screen.height/2-16,24,30),"+",cross);
        }
        if(Cursor.lockState!=CursorLockMode.Locked)
        {
            GUI.color=new Color(0,0,0,.7f);GUI.Box(new Rect(Screen.width/2-130,Screen.height/2-35,260,70),"");GUI.color=Color.white;
            GUI.Label(new Rect(Screen.width/2-112,Screen.height/2-15,240,30),"Нажми Esc, чтобы продолжить",small);
        }
    }
}

public class MoneyNote : MonoBehaviour { public int value=1; }

public class PlayerLookMove : MonoBehaviour
{
    CharacterController controller; Transform view; float pitch; float speed=5.2f; float gravity=-19f; Vector3 velocity;
    void Start(){controller=GetComponent<CharacterController>();view=GetComponentInChildren<Camera>().transform;}
    void Update()
    {
        if(Cursor.lockState!=CursorLockMode.Locked)return;
        float mx=Input.GetAxis("Mouse X")*2.2f, my=Input.GetAxis("Mouse Y")*2.2f;
        transform.Rotate(Vector3.up*mx);pitch=Mathf.Clamp(pitch-my,-82,82);view.localRotation=Quaternion.Euler(pitch,0,0);
        Vector3 move=transform.right*Input.GetAxisRaw("Horizontal")+transform.forward*Input.GetAxisRaw("Vertical");
        if(move.sqrMagnitude>1)move.Normalize();
        controller.Move(move*speed*Time.deltaTime);
        if(controller.isGrounded&&velocity.y<0)velocity.y=-2;
        velocity.y+=gravity*Time.deltaTime;controller.Move(velocity*Time.deltaTime);
    }
}
