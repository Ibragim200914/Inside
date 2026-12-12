using UnityEngine;

// ---------- Интерфейс ----------
public partial class Game
{
    GUIStyle label, button, title;
    float width;

    void Styles()
    {
        if (button != null && button.normal.background) return;
        label = new GUIStyle(GUI.skin.label) { fontSize = 21, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        label.normal.textColor = Color.white;
        title = new GUIStyle(label) { fontSize = 38, fontStyle = FontStyle.Bold };
        title.normal.textColor = new Color(1f, .8f, .9f);
        button = new GUIStyle(GUI.skin.button) { fontSize = 21, fontStyle = FontStyle.Bold };
        button.normal.background = Tex(new Color(.28f, .14f, .45f, .95f));
        button.hover.background = Tex(new Color(.75f, .28f, .6f, 1f));
        button.active.background = Tex(new Color(1f, .5f, .7f, 1f));
        button.normal.textColor = button.hover.textColor = button.active.textColor = Color.white;
    }

    static Texture2D Tex(Color c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    void Go(State s) => pending = () => SetState(s);

    bool Btn(string text, float height = 48)
    {
        if (!GUILayout.Button(text, button, GUILayout.Height(height))) return false;
        Sfx.Play(Sfx.Click);
        return true;
    }

    void Text(string t) => GUILayout.Label(t, label);
    void Title(string t) => GUILayout.Label(t, title, GUILayout.Height(60));
    void Back() { GUILayout.Space(12); if (Btn("Назад")) Go(back); }

    void OnGUI()
    {
        Styles();
        float k = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
        width = Screen.width / k;

        if (state == State.Playing) { Hud(); DrawVoiceHUD(); DrawToast(); return; }
        if (state == State.Menu) { DrawFullMenu(); DrawToast(); return; }

        if (!player && menuArt) GUI.DrawTexture(new Rect(0, 0, width, 720), menuArt, ScaleMode.ScaleAndCrop);
        Fill(new Rect(width / 2 - 320, 20, 640, 680), new Color(.05f, .02f, .12f, .82f));
        if (state == State.Menu && width > 1100 && portraits[Save.Skin])
        {
            GUI.DrawTexture(new Rect(width / 2 + 340, 220, 230, 230), portraits[Save.Skin]);
            GUI.Label(new Rect(width / 2 + 340, 460, 230, 60), Save.Name + "\nУровень " + Progress.Level, label);
        }

        GUILayout.BeginArea(new Rect(width / 2 - 290, 35, 580, 650));
        scroll = GUILayout.BeginScrollView(scroll);
        switch (state)
        {
            case State.Menu: Menu(); break;
            case State.Shop: Shop(); break;
            case State.Inventory: Inventory(); break;
            case State.Profile: Profile(); break;
            case State.Quests: Quests(); break;
            case State.Events: Events(); break;
            case State.Achievements: Achievements(); break;
            case State.Settings: Settings(); break;
            case State.Paused:
                Title("ПАУЗА");
                if (Btn("Продолжить")) Go(State.Playing);
                if (Btn("Настройки")) { back = State.Paused; Go(State.Settings); }
                if (Btn("В меню")) pending = ToMenu;
                break;
            case State.Won:
                Title("ЭТАЖ " + floor + " ПРОЙДЕН!");
                Text("Монеты: " + Save.Coins);
                if (Btn("Следующий этаж")) pending = () => { RollShop(); StartFloor(floor + 1); };
                if (Btn("В меню")) pending = () => { RollShop(); ToMenu(); };
                break;
            case State.Lost:
                Title("ТЫ ПАЛ В БОЮ");
                if (Btn("Попробовать снова")) pending = () => StartFloor(floor);
                if (Btn("В меню")) pending = ToMenu;
                break;
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        DrawToast();
    }


    void DrawFullMenu()
    {
        if (menuArt) GUI.DrawTexture(new Rect(0,0,width,720), menuArt, ScaleMode.ScaleAndCrop);
        Fill(new Rect(0,0,width,720), new Color(.015f,.02f,.06f,.48f));
        GUI.Label(new Rect(54,34,Mathf.Min(650,width*.62f),82), "DUNGEONBLADE", title);
        GUI.Label(new Rect(58,112,500,36), "ПОДЗЕМЕЛЬЯ • БОССЫ • СИЛА ТЕНЕЙ", label);
        GUI.Label(new Rect(58,168,360,38), "Монеты: " + Save.Coins, label);
        float left=58, top=210, bw=Mathf.Clamp(width*.22f,220,330), bh=52, gap=9;
        DrawMenuButton(new Rect(left,top,bw,bh), "МАГАЗИН  ◈", new Color(.08f,.42f,.72f), ()=>Go(State.Shop));
        DrawMenuButton(new Rect(left,top+bh+gap,bw,bh), "СКИНЫ И ОРУЖИЕ  ⚔", new Color(.38f,.16f,.62f), ()=>Go(State.Inventory));
        DrawMenuButton(new Rect(left,top+(bh+gap)*2,bw,bh), "КВЕСТЫ  ✦", new Color(.10f,.48f,.36f), ()=>Go(State.Quests));
        DrawMenuButton(new Rect(left,top+(bh+gap)*3,bw,bh), "ДОСТИЖЕНИЯ  ★", new Color(.62f,.35f,.08f), ()=>Go(State.Achievements));
        DrawMenuButton(new Rect(left,top+(bh+gap)*4,bw,bh), "ПРОФИЛЬ  ◉", new Color(.18f,.34f,.58f), ()=>Go(State.Profile));
        DrawMenuButton(new Rect(left,top+(bh+gap)*5,bw,bh), "СОБЫТИЯ  ✦", new Color(.48f,.20f,.58f), ()=>Go(State.Events));
        DrawMenuButton(new Rect(left,top+(bh+gap)*6,bw,bh), "НАСТРОЙКИ  ⚙", new Color(.30f,.30f,.36f), ()=>Go(State.Settings));
        if (width>900 && portraits != null && portraits.Length>Save.Skin && portraits[Save.Skin])
        {
            float pw=Mathf.Min(330,width*.28f);
            Rect pr=new Rect(width*.52f,112,pw,470);
            Fill(new Rect(pr.x-12,pr.y-12,pr.width+24,pr.height+24),new Color(.02f,.03f,.08f,.58f));
            GUI.DrawTexture(pr,portraits[Save.Skin],ScaleMode.ScaleToFit);
            GUI.Label(new Rect(pr.x,pr.y+pr.height+8,pr.width,44),Data.Skins[Save.Skin].name+" • Уровень "+Progress.Level,label);
        }
        float playW=Mathf.Clamp(width*.24f,250,370);
        Rect play=new Rect(width-playW-48,720-104,playW,72);
        DrawMenuButton(play,"▶  ИГРАТЬ",new Color(1f,.68f,.08f),()=>pending=()=>StartFloor(1),true);
        Rect worldPlay = new Rect(play.x, play.y-82, play.width, 58);
        DrawMenuButton(worldPlay,"🌍  ОТКРЫТЫЙ МИР",new Color(.08f,.36f,.42f),()=>pending=()=>StartOpenWorld(),false);
        if (Save.Best>1) GUI.Label(new Rect(play.x,play.y-42,play.width,32),"Лучший этаж: "+Save.Best,label);
        GUI.Label(new Rect(58,682,Mathf.Min(800,width-100),24),"WASD — движение  •  V — камера  •  ЛКМ — атака  •  R — супер  •  Esc — пауза",label);
    }

    void DrawMenuButton(Rect r,string text,Color color,System.Action action,bool large=false)
    {
        Fill(new Rect(r.x+3,r.y+5,r.width,r.height),new Color(0,0,0,.55f));
        Fill(r,color);
        GUI.color=new Color(1,1,1,.16f); GUI.DrawTexture(new Rect(r.x+2,r.y+2,r.width-4,Mathf.Max(3,r.height*.18f)),Texture2D.whiteTexture); GUI.color=Color.white;
        GUIStyle st=new GUIStyle(GUI.skin.button){fontSize=large?30:21,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
        st.normal.textColor=Color.white; st.hover.textColor=Color.yellow;
        if(GUI.Button(r,text,st)){Sfx.Play(Sfx.Click);action?.Invoke();}
    }

    void ToMenu() { Clear(); back = State.Menu; SetState(State.Menu); }

    void Menu()
    {
        back = State.Menu;
        Title("КЛИНОК ПОДЗЕМЕЛЬЯ");
        Text("Монеты: " + Save.Coins);
        if (Btn("ИГРАТЬ", 58)) pending = () => StartFloor(1);
        if (Btn("ОТКРЫТЫЙ МИР", 52)) pending = () => StartOpenWorld();
        if (Save.Best > 1 && Btn("Продолжить: этаж " + Save.Best, 46)) pending = () => StartFloor(Save.Best);
        GUILayout.BeginHorizontal();
        if (Btn("Магазин")) { message = ""; Go(State.Shop); }
        if (Btn("Персонаж / оружие")) Go(State.Inventory);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (Btn("Квесты")) Go(State.Quests);
        if (Btn("События и разломы")) Go(State.Events);
        if (Btn("Достижения")) Go(State.Achievements);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (Btn("Профиль")) Go(State.Profile);
        if (Btn("Настройки")) Go(State.Settings);
        GUILayout.EndHorizontal();
        if (Btn("Выход", 42)) Application.Quit();
    }

    void Portrait(int i)
    {
        Rect r = GUILayoutUtility.GetRect(110, 110, GUILayout.Width(110), GUILayout.Height(110));
        if (portraits[i]) GUI.DrawTexture(r, portraits[i]);
    }

    void Shop()
    {
        Title("МАГАЗИН");
        Text("Монеты: " + Save.Coins);
        if (offers.Count == 0) Text("Всё куплено!");
        foreach (var (kind, i) in offers)
        {
            if (Save.Owns(kind, i)) continue;
            bool isW = kind == "w";
            string name = isW ? Data.Weapons[i].name + " (урон " + Data.Weapons[i].damage + ")" : "Скин «" + Data.Skins[i].name + "»";
            int price = isW ? Data.Weapons[i].price : Data.Skins[i].price;
            GUILayout.BeginHorizontal();
            if (!isW) Portrait(i);
            else if (weaponArt != null && weaponArt[i % weaponArt.Length]) { Rect wr=GUILayoutUtility.GetRect(86,86,GUILayout.Width(86),GUILayout.Height(86)); GUI.DrawTexture(wr,weaponArt[i % weaponArt.Length],ScaleMode.ScaleToFit); }
            if (Save.Owns(kind, i)) Text(name + " — куплено");
            else if (Btn(name + "\n" + price + " монет", isW ? 70 : 110))
            {
                if (Save.Coins < price) message = "Не хватает монет";
                else
                {
                    Save.Coins -= price;
                    Save.Unlock(kind, i);
                    Progress.Add("buys");
                    Sfx.Play(Sfx.Coin);
                    message = "Куплено! Надень в разделе «Оружие и скины»";
                    pending = RollShop; // купленный предмет сразу исчезает из предложений
                }
            }
            GUILayout.EndHorizontal();
        }
        Text(message);
        Text("Новые товары появляются после каждого пройденного этажа");
        Back();
    }

    string inventorySearch = "";
    void Inventory()
    {
        Title("ИНВЕНТАРЬ И СНАРЯЖЕНИЕ");
        GUILayout.BeginHorizontal();
        GUILayout.Label("Поиск:", label, GUILayout.Width(90));
        inventorySearch = GUILayout.TextField(inventorySearch, GUILayout.Height(34));
        if (Btn("Очистить",34)) inventorySearch = "";
        GUILayout.EndHorizontal();
        Title("ОРУЖИЕ");
        for (int i = 0; i < Data.Weapons.Count; i++)
        {
            var x = Data.Weapons[i];
            if (!string.IsNullOrEmpty(inventorySearch) && !x.name.ToLowerInvariant().Contains(inventorySearch.ToLowerInvariant())) continue;
            GUILayout.BeginHorizontal();
            if (weaponArt != null && weaponArt[i % weaponArt.Length]) { Rect wr=GUILayoutUtility.GetRect(92,92,GUILayout.Width(92),GUILayout.Height(92)); GUI.DrawTexture(wr,weaponArt[i % weaponArt.Length],ScaleMode.ScaleToFit); }
            if (!Save.Owns("w", i)) Text("Закрыто: " + x.name);
            else if (Btn((Save.Weapon == i ? "► ЭКИПИРОВАНО: " : "Экипировать: ") + x.name + " (урон " + x.damage + ")")) Save.Weapon = i;
            GUILayout.EndHorizontal();
        }
        Title("СКИНЫ");
        for (int i = 0; i < Data.Skins.Count; i++)
        {
            if (!string.IsNullOrEmpty(inventorySearch) && !Data.Skins[i].name.ToLowerInvariant().Contains(inventorySearch.ToLowerInvariant())) continue;
            GUILayout.BeginHorizontal();
            Portrait(i);
            if (!Save.Owns("s", i)) Text("Закрыто: " + Data.Skins[i].name);
            else if (Btn((Save.Skin == i ? "► " : "") + Data.Skins[i].name + "  |  +" + Data.Skins[i].bonusHp + " HP", 110)) Save.Skin = i;
            GUILayout.EndHorizontal();
        }
        Back();
    }

    void Profile()
    {
        Title("ПРОФИЛЬ");
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        Portrait(Save.Skin);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        Text("Имя:");
        Save.Name = GUILayout.TextField(Save.Name, 16, GUILayout.Height(34));
        Text("Уровень " + Progress.Level + "  | Ранг охотника " + Progress.HunterRank + "  | Опыт " + Progress.XpIntoCurrentLevel + " / " + (Progress.CurrentLevelRequirement == 0 ? "МАКС." : Progress.CurrentLevelRequirement.ToString()) + "  | Сила армии теней " + Progress.ShadowArmyPower);
        Text("Побеждено монстров: " + Progress.Value("t", "kills"));
        Text("Побеждено боссов: " + Progress.Value("t", "bosses"));
        Text("Пройдено этажей: " + Progress.Value("t", "floors"));
        Text("Лучший открытый этаж: " + Save.Best);
        Back();
    }

    void Quests()
    {
        Title("ДНЕВНЫЕ");
        QuestList("d", Progress.Daily);
        Title("НЕДЕЛЬНЫЕ");
        QuestList("w", Progress.Weekly);
        Back();
    }

    void QuestList(string period, Task_[] list)
    {
        for (int i = 0; i < list.Length; i++)
        {
            var q = list[i];
            int v = Mathf.Min(q.goal, Progress.Value(period, q.stat));
            Text(q.title + ": " + v + " / " + q.goal);
            if (Progress.Claimed(period, i)) Text("Награда получена");
            else if (v >= q.goal && Btn("Забрать " + q.reward + " монет")) Progress.Claim(period, i, q.reward);
        }
    }

    void Events()
    {
        Title("ХРОНИКИ РАЗЛОМОВ");
        Text("Сюжетная кампания • ивентные подземелья • ключи • боссы");
        Text("Жетоны событий: " + EventCampaign.TokensOwned);
        GUILayout.Space(8);
        for(int i=0;i<EventCampaign.ChapterCount;i++)
        {
            bool unlocked=EventCampaign.IsUnlocked(i), done=EventCampaign.Completed(i), key=EventCampaign.KeyOwned(i);
            Fill(GUILayoutUtility.GetRect(1,2,GUILayout.ExpandWidth(true)),new Color(.25f,.55f,.8f,.45f));
            Title("ГЛАВА "+(i+1)+" — "+EventCampaign.ChapterName(i));
            Text(EventCampaign.Story(i));
            Text("Босс: "+EventCampaign.BossName(i)+" • ранг "+(EventCampaign.Rank(i)==6?"S":EventCampaign.Rank(i)==5?"A":EventCampaign.Rank(i)==4?"B":EventCampaign.Rank(i)==3?"C":"D"));
            Text("Статус: "+(done?"Пройдена":"Не пройдена")+"  |  Ключ: "+(key?"получен":"не получен"));
            Text("Награда: "+EventCampaign.CoinsReward(i)+" монет, "+EventCampaign.TokenReward(i)+" жетонов и опыт");
            if(unlocked && Btn(done?"ПОВТОРИТЬ СОБЫТИЕ":"ВОЙТИ В ПОДЗЕМЕЛЬЕ",48)) pending=()=>StartEventDungeon(i);
            else if(!unlocked) Text("Закрыто: нужен ключ предыдущей главы.");
            GUILayout.Space(10);
        }
        Back();
    }

    void Achievements()
    {
        Title("ДОСТИЖЕНИЯ");
        for (int i = 0; i < Progress.Achievements.Length; i++)
        {
            var a = Progress.Achievements[i];
            int v = Mathf.Min(a.goal, Progress.Value("t", a.stat));
            Text((Progress.Claimed("a", i) ? "★ " : "☆ ") + a.title + "  " + v + "/" + a.goal + "  (+" + a.reward + ")");
        }
        Back();
    }

    float Slider(string name, string key, float def, float min, float max)
    {
        float v = Save.Get(key, def);
        Text(name + ": " + v.ToString("0.0"));
        float n = GUILayout.HorizontalSlider(v, min, max, GUILayout.Height(24));
        if (n != v) Save.Set(key, n);
        return n;
    }

    bool Toggle(string name, string key, bool def)
    {
        bool v = Save.Get(key, def ? 1 : 0) > .5f;
        if (Btn(name + ": " + (v ? "ВКЛ" : "ВЫКЛ"), 40)) { v = !v; Save.Set(key, v ? 1 : 0); }
        return v;
    }

    void Settings()
    {
        Title("НАСТРОЙКИ");
        Slider("Общая громкость", "volume", .8f, 0, 1);
        Slider("Музыка", "music", .35f, 0, 1);
        Slider("Звуки", "sfx", .7f, 0, 1);
        Sfx.Apply();
        Slider("Чувствительность мыши", "sens", 2, .2f, 6);
        cam.fieldOfView = Slider("Угол обзора", "fov", 70, 55, 100);
        Toggle("Инверсия мыши по вертикали", "invert", false);
        Toggle("Тряска камеры", "shake", true);
        Toggle("Цифры урона", "numbers", true);
        QualitySettings.vSyncCount = Toggle("Вертикальная синхронизация", "vsync", true) ? 1 : 0;
        QualitySettings.shadows = Toggle("Тени", "shadows", true) ? ShadowQuality.All : ShadowQuality.Disable;
        if (Btn("Полный экран / окно", 40)) Screen.fullScreen = !Screen.fullScreen;
        Text("Управление: WASD — ходьба, ЛКМ — атака, Shift — бег, Space — прыжок, E — инвентарь, Left Alt — рывок, 1–4 — магические навыки, R — супер, F — зелье, V — камера, Q — оружие, M — микрофон, Esc — пауза.");
        Back();
    }

    void Hud()
    {
        Bar(new Rect(90, 650, 300, 28), (float)player.hp / player.maxHp, new Color(.85f, .15f, .3f), "HP " + player.hp);
        if (portraits[Save.Skin]) GUI.DrawTexture(new Rect(15, 620, 68, 68), portraits[Save.Skin]);
        GUI.Label(new Rect(width / 2 - 350, 10, 700, 32), "Этаж " + floor + "   Монстров: " + enemiesLeft + "   Монеты: " + Save.Coins, label);
        GUI.Label(new Rect(width - 520, 650, 500, 32), Data.Weapons[Save.Weapon].name + "   Зелья [F]: " + player.potions, label);
        GUI.Label(new Rect(width - 520, 615, 500, 32), "Рывок [Alt]: " + Ready(player.dashWait) + "   Супер [R]: " + Ready(player.ultWait), label);
        GUI.Label(new Rect(90, 610, 500, 28), "Магия: 1 Молния  |  2 Тень  |  3 Духи  |  4 Метеор", label);
        GUI.Label(new Rect(90, 585, 500, 24), "Инвентарь [E]  •  Микрофон [M]", label);
        if (player.AuraRemaining > 0) GUI.Label(new Rect(width/2-220,48,440,30), "АУРА УСИЛЕНИЯ: "+Mathf.CeilToInt(player.AuraRemaining)+" с  •  "+(player.AuraRemaining<=30?"x2 УРОН":"УСИЛЕНИЕ"), label);
        GUI.Label(new Rect(width / 2 - 10, 345, 20, 30), "+", label);
        GUI.Label(new Rect(width / 2 - 280, 565, 560, 34), enemiesLeft > 0 ? "Цель: победи всех врагов, чтобы открыть портал" : "Портал открыт — подойди к нему, чтобы перейти дальше", label);

        foreach (var e in level.GetComponentsInChildren<Enemy>())
            if (e.boss) Bar(new Rect(width / 2 - 250, 50, 500, 24), (float)e.hp / e.maxHp, new Color(.7f, .1f, .5f), e.eventBoss ? e.DisplayName : "БОСС");

        if (player.hurtFlash > 0) Fill(new Rect(0, 0, width, 720), new Color(1, 0, 0, .25f));
    }

    static string Ready(float wait) => wait <= 0 ? "готов" : Mathf.CeilToInt(wait) + " с";

    void DrawToast()
    {
        if (Time.unscaledTime > toastUntil) return;
        Fill(new Rect(width / 2 - 260, 90, 520, 44), new Color(.5f, .3f, 0, .9f));
        GUI.Label(new Rect(width / 2 - 260, 90, 520, 44), toast, label);
    }

    static void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Bar(Rect r, float value, Color c, string text)
    {
        Fill(r, new Color(0, 0, 0, .6f));
        Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), c);
        GUI.Label(r, text, label);
    }
}
