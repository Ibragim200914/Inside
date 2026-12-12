using System.Collections.Generic;
using UnityEngine;

public partial class Game : MonoBehaviour
{
    enum State { Menu, Playing, Paused, Shop, Inventory, Profile, Quests, Achievements, Settings, Events, Won, Lost }

    public static Game I;
    public Player player;
    public Transform level;
    public bool Playing => state == State.Playing;

    State state = State.Menu;
    int floor = 1, enemiesLeft;
    Camera cam;
    readonly List<(string kind, int index)> offers = new List<(string, int)>();
    string message = "";
    Vector2 scroll;
    State back = State.Menu;
    System.Action pending;
    string toast = "";
    float toastUntil;
    Texture2D menuArt;
    Texture2D[] portraits;
    Texture2D[] weaponArt;
    Portal exitPortal;
    SLWorldStreamer worldStreamer;
    Vector3 gateReturnPosition;
    bool inGate;
    bool inEventDungeon;
    int activeEventChapter;
    int lastDefeatedFaction = -1;
    bool lastDefeatedWasBoss;
    bool lastDefeatedIsDemon;
    bool lastDefeatedExtracted;
    GateFaction activeGateFaction = GateFaction.Goblin;
    public bool IsInGate => inGate;
    public bool IsInEventDungeon => inEventDungeon;
    const float RoomSize = 15.5f; // залы слегка перекрываются, между ними нет провалов

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => new GameObject("Game").AddComponent<Game>();

    void Awake()
    {
        I = this;
        cam = Camera.main;
        if (!cam) cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.06f, .04f, .12f);
        Sfx.Init(gameObject);
        if (!FindAnyObjectByType<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
        menuArt = Resources.Load<Texture2D>("Art/menu");
        portraits = new Texture2D[Data.Skins.Count];
        for (int i = 0; i < portraits.Length; i++) portraits[i] = Resources.Load<Texture2D>("Art/skin" + i);
        weaponArt = new Texture2D[6];
        for (int i = 0; i < weaponArt.Length; i++) weaponArt[i] = Resources.Load<Texture2D>("Art/weapon" + i);
        QualitySettings.vSyncCount = (int)Save.Get("vsync", 1);
        QualitySettings.shadows = Save.Get("shadows", 1) > .5f ? ShadowQuality.All : ShadowQuality.Disable;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance = 65f;
        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
        QualitySettings.lodBias = 1.5f;
        QualitySettings.maximumLODLevel = 0;
        QualitySettings.masterTextureLimit = 0;
        QualitySettings.streamingMipmapsActive = false;
        RollShop();
    }

    public void Toast(string text) { toast = text; toastUntil = Time.unscaledTime + 3f; }

    // ---------- Подземелье ----------
    void StartFloor(int n, bool preserveVitals = false)
    {
        int carriedHp = player ? player.hp : 100;
        int carriedPotions = player ? player.potions : 3;
        Clear();
        floor = n;
        level = new GameObject("Level_Floor_" + n).transform;
        int rooms = inEventDungeon ? 6 + activeEventChapter : Mathf.Min(3 + n / 2, 8);
        // Биомы меняются по мере продвижения: джунгли, лавовые пещеры, лёд и бездна.
        int biome = inEventDungeon ? (activeEventChapter + 1) % 4 : (n - 1) % 4;
        Color stone = biome == 0 ? new Color(.30f,.39f,.31f) :
                      biome == 1 ? new Color(.48f,.19f,.12f) :
                      biome == 2 ? new Color(.34f,.48f,.62f) : new Color(.27f,.20f,.40f);
        enemiesLeft = 0;
        exitPortal = null;
        RenderSettings.ambientLight = biome == 1 ? new Color(.34f,.12f,.07f) : biome == 2 ? new Color(.25f,.38f,.55f) : new Color(.22f,.24f,.32f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = biome == 1 ? new Color(.20f,.055f,.025f) : biome == 2 ? new Color(.10f,.18f,.28f) : new Color(.045f,.055f,.09f);
        RenderSettings.fogDensity = biome == 1 ? .018f : .012f;

        // Единая страховочная плита пола под всеми залами: исключает щели между коллайдерами.
        // Верх плиты строго на Y=0, как и поверхность игровых площадок.
        float totalLength = (rooms - 1) * RoomSize + 18f;
        var safeFloor = Build.Part(PrimitiveType.Cube, level,
            new Vector3(0, -0.45f, (rooms - 1) * RoomSize * 0.5f),
            new Vector3(16.2f, .90f, totalLength), stone * .62f, true);
        safeFloor.name = "Continuous_Safe_Cave_Floor";
        Physics.SyncTransforms();

        for (int r = 0; r < rooms; r++)
        {
            float z = r * RoomSize;
            CaveDecor.BuildRoom(level, z, 8f, stone, n * 11 + r, biome);

            var lamp = new GameObject("Warm_Cave_Lamp").AddComponent<Light>();
            lamp.transform.SetParent(level, false);
            lamp.transform.localPosition = new Vector3(0, 4.1f, z - 2f);
            lamp.type = LightType.Point; lamp.range = 13; lamp.intensity = 1.45f;
            lamp.color = biome == 1 ? new Color(1f,.18f,.04f) : biome == 2 ? new Color(.25f,.65f,1f) : new Color(1f,.57f,.3f);

            if (r == 0) continue;
            int count = Mathf.Min(1 + n / 2 + Random.Range(0, 2), 6);
            for (int e = 0; e < count; e++)
                Spawn(new Vector3(Random.Range(-4.6f, 4.6f), .05f, z + Random.Range(-4.5f, 4.5f)), false);
        }

        // Босс охраняет последний зал каждого третьего этажа.
        if (inEventDungeon || n % 3 == 0) Spawn(new Vector3(0, .05f, (rooms - 1) * RoomSize + 2.5f), true);

        // Портал создаётся заранее в последнем зале: игрок всегда видит цель этажа.
        // Пока враги живы, портал закрыт; после последнего убийства он активируется.
        CreateExitPortal();

        // Точка появления определяется лучом по реальному коллайдеру пола.
        // Это не даёт персонажу появиться над пещерой или ниже поверхности.
        Physics.SyncTransforms();
        Vector3 spawn = new Vector3(0f, 3.0f, 0f);
        if (Physics.Raycast(spawn, Vector3.down, out RaycastHit ground, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            spawn = new Vector3(0f, ground.point.y + .08f, 0f);
        else
            spawn = new Vector3(0f, .08f, 0f);
        var go = new GameObject("Player");
        go.transform.position = spawn;
        go.transform.rotation = Quaternion.identity;
        player = go.AddComponent<Player>();
        Physics.SyncTransforms();
        player.Init(cam);
        if (preserveVitals) { player.hp = Mathf.Clamp(carriedHp, 1, player.maxHp); player.potions = carriedPotions; }
        Toast(inEventDungeon ? "СЮЖЕТНОЕ СОБЫТИЕ: " + EventCampaign.ChapterName(activeEventChapter) : "Этаж " + n + " — исследуй пещеру и найди портал");
        SetState(State.Playing);
    }

    public void StartOpenWorld(Vector3? returnPosition = null)
    {
        int carriedHp = player ? player.hp : 100;
        int carriedPotions = player ? player.potions : 3;
        Clear();
        inGate = false; inEventDungeon = false;
        enemiesLeft = 0; exitPortal = null;
        level = new GameObject("Открытый_мир").transform;
        worldStreamer = level.gameObject.AddComponent<SLWorldStreamer>();
        int worldSeed = Save.Get("world_seed", 0) == 0 ? Random.Range(100000, 999999) : (int)Save.Get("world_seed", 0);
        Save.Set("world_seed", worldSeed);
        worldStreamer.Initialize(worldSeed);
        Vector3 spawn = returnPosition ?? new Vector3(0, 0, 0);
        spawn.y = worldStreamer.GetHeightAt(spawn.x, spawn.z) + 1.2f;
        var go = new GameObject("Player"); go.transform.position = spawn;
        player = go.AddComponent<Player>(); Physics.SyncTransforms(); player.Init(cam);
        player.hp = Mathf.Clamp(carriedHp, 1, player.maxHp); player.potions = carriedPotions;
        worldStreamer.SetTarget(player.transform);
        Toast("Открытый мир загружен. Исследуй регионы и ищи врата рангов E–S.");
        SetState(State.Playing);
    }

    public void StartEventDungeon(int chapter)
    {
        if (!Playing && state != State.Menu && state != State.Events) return;
        activeEventChapter = Mathf.Clamp(chapter,0,EventCampaign.ChapterCount-1);
        if (!EventCampaign.IsUnlocked(activeEventChapter)) { Toast("Нужен сюжетный ключ предыдущей главы."); return; }
        inEventDungeon = true; inGate = false; activeGateFaction = EventCampaign.Faction(activeEventChapter);
        EventCampaign.Begin(activeEventChapter);
        StartFloor(10 + activeEventChapter * 5);
        Toast(EventCampaign.Story(activeEventChapter));
    }

    public void EnterGate(GateFaction faction, int rank, int seed)
    { EnterGate(faction,rank,seed,DungeonVariant.Normal); }

    public void EnterGate(GateFaction faction, int rank, int seed, DungeonVariant variant)
    {
        if (!Playing || inGate) return;
        gateReturnPosition = player ? player.transform.position : Vector3.zero;
        inGate = true;
        activeGateFaction = faction;
        int startFloor = Mathf.Clamp(rank,1,6);
        if (variant == DungeonVariant.DoubleDungeon) startFloor += 3;
        if (variant == DungeonVariant.RedDungeon) startFloor += 5;
        StartFloor(startFloor);
        string kind = variant == DungeonVariant.RedDungeon ? "КРАСНЫЕ ВРАТА" : variant == DungeonVariant.DoubleDungeon ? "ДВОЙНОЕ ПОДЗЕМЕЛЬЕ" : "ПОДЗЕМЕЛЬЕ";
        Toast(kind + ": " + faction + " · ранг " + (rank <= 1 ? "E" : rank == 2 ? "D" : rank == 3 ? "C" : rank == 4 ? "B" : rank == 5 ? "A" : "S") + ". Победи врагов и найди выход.");
    }

    public void LeaveEventDungeon()
    {
        if (!inEventDungeon) return;
        inEventDungeon = false;
        Clear();
        back = State.Menu;
        SetState(State.Menu);
        Toast("Ты вернулся из сюжетного разлома.");
    }

    public void LeaveGate()
    {
        if (!inGate) return;
        StartOpenWorld(gateReturnPosition);
    }

    public void EnterNextFloor()
    {
        if (!Playing || enemiesLeft > 0) return;
        int next = floor + 1;
        Sfx.Play(Sfx.Magic);
        StartFloor(next, true);
    }

    void CreateExitPortal()
    {
        if (exitPortal || !level) return;
        var go = new GameObject("Floor_Exit_Portal");
        go.transform.SetParent(level, false);
        // Портал стоит внутри последнего зала, с небольшим запасом до задней стены.
        go.transform.position = new Vector3(0, 0, (Mathf.Min(3 + floor / 2, 8) - 1) * RoomSize + 5.2f);
        exitPortal = go.AddComponent<Portal>();
        exitPortal.Init((floor + 1) % 3 == 0);
        Toast(exitPortal.bossGate ? "Красный портал ведёт к этажу с боссом!" : "Синий портал открыт — войди, чтобы продолжить");
    }

    void Box(Vector3 pos, Vector3 scale, Color c)
    {
        c.a = 1;
        Build.Part(PrimitiveType.Cube, level, pos, scale, c, true);
    }

    void Spawn(Vector3 pos, bool boss)
    {
        var go = new GameObject(boss ? "Boss" : "Monster");
        go.transform.SetParent(level, false);
        go.transform.position = pos;
        int archetype = (inGate || inEventDungeon) ? (int)activeGateFaction : Random.Range(0, 5);
        var enemy = go.AddComponent<Enemy>();
        if (boss && inEventDungeon) enemy.InitEventBoss(floor, archetype, EventCampaign.BossName(activeEventChapter), activeEventChapter);
        else enemy.Init(floor, boss, archetype);
        enemiesLeft++;
    }

    void Clear()
    {
        if (player)
        {
            cam.transform.SetParent(null);
            foreach (Transform child in cam.transform) Destroy(child.gameObject);
            // Сразу выключаем старый контроллер, пока Destroy завершится в конце кадра.
            var oldController = player.GetComponent<CharacterController>();
            if (oldController) oldController.enabled = false;
            Destroy(player.gameObject);
            player = null;
        }
        if (level)
        {
            // Отключаем старые коллайдеры, чтобы переход этажа не пересекался
            // с физикой предыдущего этажа в том же кадре.
            foreach (var col in level.GetComponentsInChildren<Collider>()) col.enabled = false;
            Destroy(level.gameObject);
            level = null;
            worldStreamer = null;
        }
    }

    public void Killed(Enemy e)
    {
        lastDefeatedFaction = e.FactionType;
        lastDefeatedWasBoss = e.boss;
        lastDefeatedIsDemon = e.IsDemon;
        lastDefeatedExtracted = false;
        Save.Coins += e.reward;
        Progress.AddXp(e.boss ? 100 : 10);
        Progress.Add("kills");
        if (e.boss) Progress.Add("bosses");
        if (e.boss && inEventDungeon) EventCampaign.BossDefeated(activeEventChapter, e.transform.position);
        Spark.Burst(e.transform.position + Vector3.up, Color.magenta, 28);
        Sfx.Play(Sfx.Coin);
        if (--enemiesLeft > 0) return;
        Save.Coins += 50;
        Progress.Add("floors");
        Save.Best = Mathf.Max(Save.Best, floor + 1);
        if (exitPortal) exitPortal.SetUnlocked(true);
        if (inEventDungeon) { Save.Coins += 250 + activeEventChapter*100; Toast("Событие пройдено! Дополнительная награда выдана. Портал ведёт обратно."); }
        else Toast("Все враги побеждены! Портал открыт — войди в него.");
    }


    public bool TryExtractLastShadow(out int faction, out bool wasBoss, out string reason)
    {
        faction = lastDefeatedFaction; wasBoss = lastDefeatedWasBoss; reason = "";
        if (lastDefeatedFaction < 0) { reason = "Нет поверженного врага для извлечения"; return false; }
        if (lastDefeatedIsDemon || lastDefeatedFaction == 3) { reason = "Демонов нельзя извлекать и поднимать"; return false; }
        if (lastDefeatedExtracted) { reason = "Тень этого врага уже извлечена"; return false; }
        if (player == null) { reason = "Герой недоступен"; return false; }
        if (!player.TryStoreShadow(lastDefeatedFaction, lastDefeatedWasBoss, out reason)) return false;
        lastDefeatedExtracted = true;
        return true;
    }

    public void Lose() => SetState(State.Lost);

    void SetState(State s)
    {
        state = s;
        scroll = Vector2.zero;
        Cursor.lockState = s == State.Playing ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = s != State.Playing;
        PlayerPrefs.Save();
    }

    void Update()
    {
        // смена экранов выполняется здесь, чтобы интерфейс не ломался посреди отрисовки
        if (pending != null) { var action = pending; pending = null; action(); }
        if (!Controls.Pause) return;
        if (state == State.Playing) SetState(State.Paused);
        else if (state == State.Paused) SetState(State.Playing);
    }

    // ---------- Магазин: случайные товары за игровые монеты ----------
    void RollShop()
    {
        offers.Clear();
        var pool = new List<(string, int)>();
        for (int i = 1; i < Data.Weapons.Count; i++) if (!Save.Owns("w", i)) pool.Add(("w", i));
        for (int i = 1; i < Data.Skins.Count; i++) if (!Save.Owns("s", i)) pool.Add(("s", i));
        while (offers.Count < 3 && pool.Count > 0)
        {
            int k = Random.Range(0, pool.Count);
            offers.Add(pool[k]);
            pool.RemoveAt(k);
        }
    }
}
