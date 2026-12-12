using UnityEngine;

// Авторские силуэтные дополнения и боевые эффекты пяти сюжетных боссов.
// Геометрия создаётся из отдельных мешей, а не из одного увеличенного обычного монстра.
public class EventBossVisual : MonoBehaviour
{
    static readonly Color[] Colors = {
        new Color(1f,.12f,.18f), new Color(.25f,.82f,1f),
        new Color(.48f,.20f,.88f), new Color(1f,.34f,.08f), new Color(.18f,.95f,.82f)
    };
    Transform rig;
    Transform wingLeft, wingRight;
    float wingPhase;
    public static Color ChapterColor(int chapter) => Colors[Mathf.Clamp(chapter,0,4)];

    public void Build(int chapter)
    {
        chapter = Mathf.Clamp(chapter,0,4);
        rig = new GameObject("Уникальный_силуэт_сюжетного_босса").transform;
        rig.SetParent(transform,false);
        Color glow = ChapterColor(chapter);
        Color armor = Color.Lerp(new Color(.035f,.045f,.075f), glow, .34f);
        Material dark = BossMaterial(chapter, armor, false);
        Material bright = BossMaterial(chapter, glow, true);
        Material metal = Mat(new Color(.42f,.48f,.58f), .72f, .12f);
        // Нагрудная броня, наплечники, наручи и пояс образуют отдельный читаемый силуэт.
        Part(PrimitiveType.Cube,"Нагрудная_пластина",new Vector3(0,1.35f,.34f),new Vector3(.92f,.72f,.24f),dark);
        Part(PrimitiveType.Sphere,"Ядро_босса",new Vector3(0,1.48f,.49f),Vector3.one*.25f,bright);
        Part(PrimitiveType.Sphere,"Наплечник_L",new Vector3(-.62f,1.68f,0),new Vector3(.48f,.38f,.48f),metal);
        Part(PrimitiveType.Sphere,"Наплечник_R",new Vector3(.62f,1.68f,0),new Vector3(.48f,.38f,.48f),metal);
        Part(PrimitiveType.Cube,"Пояс",new Vector3(0,.92f,.04f),new Vector3(.8f,.2f,.55f),dark);
        for(int i=-1;i<=1;i++) Part(PrimitiveType.Cube,"Подвес_брони",new Vector3(i*.25f,.63f,.12f),new Vector3(.18f,.48f,.12f),metal);
        switch(chapter)
        {
            case 0: // Палач: корона-шипы и огромный клинок
                Horn(-.35f,2.55f,-.1f,glow,.48f); Horn(.35f,2.55f,-.1f,glow,.48f);
                WeaponBlade(new Vector3(.92f,1.18f,.22f),new Vector3(.18f,1.65f,.16f),glow);
                Part(PrimitiveType.Cube,"Плечевой_шип_L",new Vector3(-.78f,1.92f,0),new Vector3(.18f,.58f,.18f),bright);
                Part(PrimitiveType.Cube,"Плечевой_шип_R",new Vector3(.78f,1.92f,0),new Vector3(.18f,.58f,.18f),bright);
                break;
            case 1: // Королева: ледяная диадема, пластины и парные копья-кристаллы
                for(int i=0;i<5;i++) Horn((i-2)*.19f,2.45f,-.08f,bright,.42f+(i%2)*.12f);
                Part(PrimitiveType.Cube,"Ледяной_плащ",new Vector3(0,.95f,-.38f),new Vector3(1.05f,1.45f,.12f),dark);
                WeaponBlade(new Vector3(-.88f,1.05f,.12f),new Vector3(.12f,1.2f,.12f),bright);
                WeaponBlade(new Vector3(.88f,1.05f,.12f),new Vector3(.12f,1.2f,.12f),bright);
                break;
            case 2: // Архонт: три парящих печати и рогатая корона
                Horn(-.42f,2.5f,-.05f,bright,.65f); Horn(.42f,2.5f,-.05f,bright,.65f);
                for(int i=0;i<3;i++) Part(PrimitiveType.Cube,"Парящая_печать_"+i,new Vector3(Mathf.Sin(i*2.094f)*1.05f,1.45f+Mathf.Cos(i*2.094f)*.55f,-.2f),new Vector3(.22f,.62f,.12f),bright).transform.localRotation=Quaternion.Euler(0,0,i*120f);
                Part(PrimitiveType.Sphere,"Тёмная_корона",new Vector3(0,2.12f,0),new Vector3(.95f,.25f,.65f),metal);
                break;
            case 3: // Дракон: шипастый гребень, крылья и хвост
                for(int i=0;i<6;i++) Horn((i-2.5f)*.17f,2.15f-.12f*Mathf.Abs(i-2.5f),-.38f,bright,.52f);
                wingLeft=Wing(-1,glow).transform; wingRight=Wing(1,glow).transform;
                Part(PrimitiveType.Capsule,"Хвост",new Vector3(0,.35f,-.82f),new Vector3(.28f,.95f,.28f),dark).transform.localRotation=Quaternion.Euler(55,0,0);
                WeaponBlade(new Vector3(.95f,1.05f,.12f),new Vector3(.22f,1.2f,.2f),bright);
                break;
            default: // Страж: кольцевая корона, массивные щиты и центральный затвор
                for(int i=0;i<8;i++)
                {
                    float a=i*Mathf.PI/4f;
                    Part(PrimitiveType.Cube,"Сегмент_короны_"+i,new Vector3(Mathf.Sin(a)*.62f,2.38f,Mathf.Cos(a)*.18f),new Vector3(.16f,.48f,.16f),bright).transform.localRotation=Quaternion.Euler(0,0,-Mathf.Sin(a)*28f);
                }
                Part(PrimitiveType.Cube,"Щит_L",new Vector3(-.92f,1.15f,.08f),new Vector3(.35f,.95f,.25f),metal);
                Part(PrimitiveType.Cube,"Щит_R",new Vector3(.92f,1.15f,.08f),new Vector3(.35f,.95f,.25f),metal);
                Part(PrimitiveType.Cylinder,"Печать_затвора",new Vector3(0,1.45f,.66f),new Vector3(.46f,.08f,.46f),bright);
                break;
        }
        // Три энергетических кольца вокруг основания подчёркивают масштаб босса.
        for(int i=0;i<3;i++)
        {
            var ring=Part(PrimitiveType.Cylinder,"Энергетическое_кольцо_"+i,new Vector3(0,.08f+i*.08f,0),new Vector3(1.65f+i*.42f,.025f,1.65f+i*.42f),bright);
            ring.transform.localRotation=Quaternion.Euler(0,i*24f,0);
        }
    }

    void Update()
    {
        if (wingLeft == null || wingRight == null) return;
        wingPhase += Time.deltaTime * 3.2f;
        float flap = Mathf.Sin(wingPhase) * 24f;
        wingLeft.localRotation = Quaternion.Euler(0, 0, -24f - flap);
        wingRight.localRotation = Quaternion.Euler(0, 0, 24f + flap);
    }

    GameObject Part(PrimitiveType type,string name,Vector3 pos,Vector3 scale,Material mat)
    {
        GameObject g=GameObject.CreatePrimitive(type); g.name=name; g.transform.SetParent(rig,false); g.transform.localPosition=pos; g.transform.localScale=scale;
        Collider c=g.GetComponent<Collider>(); if(c) Destroy(c); g.GetComponent<Renderer>().sharedMaterial=mat; return g;
    }
    void Horn(float x,float y,float z,Material mat,float length)
    {
        var h=Part(PrimitiveType.Capsule,"Рог",new Vector3(x,y,z),new Vector3(.13f,length,.13f),mat);
        h.transform.localRotation=Quaternion.Euler(0,0,x<0? -24f:24f);
    }
    void WeaponBlade(Vector3 pos,Vector3 scale,Color color)
    {
        var m=Mat(Color.Lerp(new Color(.18f,.22f,.3f),color,.48f),.82f,.55f);
        var blade=Part(PrimitiveType.Cube,"Уникальное_оружие_босса",pos,scale,m); blade.transform.localRotation=Quaternion.Euler(0,0,-18f);
        Part(PrimitiveType.Cube,"Гарда",pos+new Vector3(0,-scale.y*.38f,0),new Vector3(scale.x*2.3f,.09f,.12f),Mat(color,.5f,1.2f));
    }
    GameObject Wing(int side,Color c)
    {
        var wing=Part(PrimitiveType.Cube,"Крыло_дракона_"+side,new Vector3(side*.82f,1.75f,-.25f),new Vector3(.95f,.12f,.72f),Mat(Color.Lerp(c,Color.black,.35f),.25f,.5f));
        wing.transform.localRotation=Quaternion.Euler(0,0,side*24f);
        for(int i=0;i<4;i++)
        {
            var rib=Part(PrimitiveType.Capsule,"Перепонка_крыла",new Vector3(side*(.72f+i*.2f),1.72f,-.28f-i*.12f),new Vector3(.07f,.65f,.07f),Mat(c,.3f,1.1f));
            rib.transform.localRotation=Quaternion.Euler(0,0,side*(25f+i*8f));
        }
        return wing;
    }
    static Material BossMaterial(int chapter, Color tint, bool glowing)
    {
        Material m = Mat(tint, glowing ? .25f : .62f, glowing ? 1.5f : .12f);
        Texture2D albedo = Resources.Load<Texture2D>("Bosses/EventBoss_"+chapter+"_Albedo");
        Texture2D emission = Resources.Load<Texture2D>("Bosses/EventBoss_"+chapter+"_Emission");
        if (albedo != null) { m.mainTexture = albedo; m.color = Color.Lerp(tint, Color.white, .12f); }
        if (glowing && emission != null && m.HasProperty("_EmissionMap"))
        {
            m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", emission);
            m.SetColor("_EmissionColor", Color.white * 1.8f);
        }
        return m;
    }

    static Material Mat(Color c,float metallic,float emission)
    {
        Shader sh=Shader.Find("Standard"); Material m=new Material(sh); m.color=c;
        if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metallic);
        if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.72f);
        if(emission>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*emission);}
        return m;
    }

    public static void GroundRift(Vector3 start,Vector3 dir,Color c,float length)
    {
        var fx=Effect("Разлом_земли",start+dir*length*.5f,c,length,.65f); fx.transform.rotation=Quaternion.LookRotation(dir);
    }
    public static void Projectile(Vector3 start,Vector3 dir,Color c,float length)
    {
        var fx=Effect("Ледяное_копьё",start+dir*length*.5f,c,length,.28f); fx.transform.rotation=Quaternion.LookRotation(dir);
    }
    public static void VoidSigil(Vector3 center,Color c,int rings)
    {
        for(int i=0;i<rings;i++)
        {
            var fx=Effect("Печать_Бездны",center+Vector3.up*(.05f+i*.025f),c,3.8f+i*2.2f,.035f);
            fx.transform.localScale=new Vector3(3.8f+i*2.2f,.035f,3.8f+i*2.2f);
        }
        Burst(center+Vector3.up*.6f,c,32);
    }
    public static void FlameCone(Vector3 origin,Vector3 dir,Color c,float range)
    {
        for(int i=-2;i<=2;i++)
        {
            Vector3 d=Quaternion.Euler(0,i*11f,0)*dir;
            var fx=Effect("Поток_пепельного_пламени",origin+d*range*.48f,c,range,.48f); fx.transform.rotation=Quaternion.LookRotation(d);
        }
        Burst(origin+dir*range*.6f,c,42);
    }
    static GameObject Effect(string name,Vector3 pos,Color c,float length,float width)
    {
        GameObject g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=name; g.transform.position=pos; g.transform.localScale=new Vector3(width,width,length);
        Collider col=g.GetComponent<Collider>(); if(col)Object.Destroy(col);
        var m=Mat(c,.15f,2f); g.GetComponent<Renderer>().material=m;
        var life=g.AddComponent<EventBossEffectLifetime>(); life.duration=.75f; return g;
    }
    static void Burst(Vector3 p,Color c,int count)
    {
        GameObject g=new GameObject("Всплеск_энергии_босса"); g.transform.position=p;
        var ps=g.AddComponent<ParticleSystem>(); var main=ps.main; main.duration=.45f; main.startLifetime=.35f; main.startSpeed=5f; main.startSize=.16f; main.startColor=c; main.maxParticles=count; main.loop=false;
        var emission=ps.emission; emission.rateOverTime=0; emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
        Object.Destroy(g,.9f);
    }
}

public class EventBossEffectLifetime : MonoBehaviour
{
    public float duration=.7f; float age;
    Vector3 initial;
    void Start(){initial=transform.localScale;}
    void Update(){age+=Time.deltaTime; float t=Mathf.Clamp01(age/Mathf.Max(.01f,duration)); transform.localScale=initial*(1f-t*.82f); if(age>=duration)Destroy(gameObject);}
}
