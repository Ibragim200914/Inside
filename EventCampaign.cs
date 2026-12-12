using UnityEngine;

// Сюжетная кампания временных разломов: главы, ключи, награды и сохранение прогресса.
public static class EventCampaign
{
    public const int ChapterCount = 5;
    static readonly string[] Names = {
        "Эхо Красного разлома", "Печать Ледяного трона", "Падение Чёрной цитадели",
        "Сердце Пепельного дракона", "Последний затвор Бездны"
    };
    static readonly string[] Bosses = { "Палач разлома", "Королева инея", "Архонт Чёрной цитадели", "Пепельный дракон", "Страж последнего затвора" };
    static readonly string[] Lore = {
        "В городе появился разлом, которого нет ни на одной карте. Изнутри доносится голос: «Первый затвор уже открыт». Найди источник и забери ключ-печать.",
        "Ключ разлома реагирует на холод. За ледяной печатью скрывается трон, вокруг которого остановилось время.",
        "Три печати указывают на Чёрную цитадель. Её владыка собирает энергию побеждённых охотников.",
        "В глубине пепельных земель пробуждается дракон. Его сердце удерживает четвёртую печать.",
        "Все ключи соединились. Последний затвор ведёт к существу, которое создало разломы. Это финальная глава кампании."
    };
    static readonly int[] Rewards = { 450, 700, 1000, 1500, 2500 };
    static readonly int[] Tokens = { 2, 3, 4, 6, 10 };
    static readonly GateFaction[] Factions = { GateFaction.Demon, GateFaction.IceElf, GateFaction.Undead, GateFaction.Dragon, GateFaction.Demon };
    static readonly int[] Ranks = { 2, 3, 4, 5, 6 };

    public static string ChapterName(int i) => Names[Mathf.Clamp(i,0,ChapterCount-1)];
    public static string BossName(int i) => Bosses[Mathf.Clamp(i,0,ChapterCount-1)];
    public static string Story(int i) => Lore[Mathf.Clamp(i,0,ChapterCount-1)];
    public static GateFaction Faction(int i) => Factions[Mathf.Clamp(i,0,ChapterCount-1)];
    public static int Rank(int i) => Ranks[Mathf.Clamp(i,0,ChapterCount-1)];
    public static int CoinsReward(int i) => Rewards[Mathf.Clamp(i,0,ChapterCount-1)];
    public static int TokenReward(int i) => Tokens[Mathf.Clamp(i,0,ChapterCount-1)];
    public static int TokensOwned => PlayerPrefs.GetInt("event_tokens",0);
    public static bool Completed(int i) => PlayerPrefs.GetInt("event_done_"+i,0)==1;
    public static bool KeyOwned(int i) => PlayerPrefs.GetInt("event_key_"+i,0)==1;
    public static bool IsUnlocked(int i) => i==0 || KeyOwned(i-1) || Completed(i);
    public static int HighestUnlocked { get { for(int i=ChapterCount-1;i>0;i--) if(IsUnlocked(i)) return i; return 0; } }
    public static bool RewardClaimed(int i) => PlayerPrefs.GetInt("event_reward_"+i,0)==1;

    public static void Begin(int i)
    {
        i=Mathf.Clamp(i,0,ChapterCount-1);
        PlayerPrefs.SetInt("event_active",i); PlayerPrefs.Save();
    }
    public static int Active => PlayerPrefs.GetInt("event_active",0);

    public static void BossDefeated(int chapter, Vector3 position)
    {
        chapter=Mathf.Clamp(chapter,0,ChapterCount-1);
        bool first=!Completed(chapter);
        if(first)
        {
            PlayerPrefs.SetInt("event_done_"+chapter,1);
            if(!KeyOwned(chapter))
                new GameObject("Сюжетный_ключ").AddComponent<EventKeyPickup>().Initialize(chapter, position);
            if(!RewardClaimed(chapter))
            {
                PlayerPrefs.SetInt("event_reward_"+chapter,1);
                Save.Coins += Rewards[chapter];
                PlayerPrefs.SetInt("event_tokens",TokensOwned+Tokens[chapter]);
                Progress.AddXp(180 + chapter*100);
                Game.I?.Toast("Событие завершено! Награда: "+Rewards[chapter]+" монет и "+Tokens[chapter]+" жетона события. Найди сюжетный ключ!");
            }
        }
        else if(!KeyOwned(chapter) && Random.value < .25f)
            new GameObject("Редкий_ключ_события").AddComponent<EventKeyPickup>().Initialize(chapter, position);
        else
            Save.Coins += 60 + chapter*25;
        PlayerPrefs.Save();
    }

    public static void CollectKey(int chapter)
    {
        chapter=Mathf.Clamp(chapter,0,ChapterCount-1);
        if(KeyOwned(chapter)) { Save.Coins+=100; Game.I?.Toast("Повторный ключ обменян на 100 монет."); return; }
        PlayerPrefs.SetInt("event_key_"+chapter,1); PlayerPrefs.Save();
        Game.I?.Toast("Получен сюжетный ключ: "+ChapterName(chapter)+". Открыта следующая глава!");
    }
}

public class EventKeyPickup : MonoBehaviour
{
    int chapter; Transform visual; float spin;
    public void Initialize(int c) => Initialize(c, transform.position);
    public void Initialize(int c, Vector3 pos)
    {
        chapter=c; transform.position=pos+Vector3.up*.8f;
        var core=GameObject.CreatePrimitive(PrimitiveType.Capsule); core.name="Кристалл_ключа"; core.transform.SetParent(transform,false); core.transform.localScale=new Vector3(.28f,.62f,.18f);
        var r=core.GetComponent<Renderer>(); r.material=new Material(Shader.Find("Standard")); r.material.color=new Color(.18f,.85f,1f); r.material.EnableKeyword("_EMISSION"); r.material.SetColor("_EmissionColor",new Color(.05f,.5f,1f)*2f); Destroy(core.GetComponent<Collider>());
        visual=core.transform;
        var trigger=gameObject.AddComponent<SphereCollider>(); trigger.isTrigger=true; trigger.radius=1.5f;
        var rb=gameObject.AddComponent<Rigidbody>(); rb.isKinematic=true; rb.useGravity=false;
        var text=new GameObject("Подсказка_ключа"); text.transform.SetParent(transform,false); text.transform.localPosition=Vector3.up*1.1f;
        var tm=text.AddComponent<TextMesh>(); tm.text="СЮЖЕТНЫЙ КЛЮЧ"; tm.fontSize=32; tm.characterSize=.075f; tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center; tm.color=new Color(.35f,.85f,1f);
    }
    void Update(){spin+=Time.deltaTime*65f;if(visual)visual.localRotation=Quaternion.Euler(0,spin,0); if(Game.I&&Game.I.player&&Vector3.Distance(transform.position,Game.I.player.transform.position)<2.2f&&Input.GetKeyDown(KeyCode.G)){EventCampaign.CollectKey(chapter);Destroy(gameObject);}}
}
