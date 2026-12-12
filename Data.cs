using System.Collections.Generic;
using UnityEngine;

public class Weapon
{
    public string name; public int damage; public float range, cooldown; public Color color; public int price;
    public Weapon(string n, int d, float r, float c, Color col, int p)
    { name = n; damage = d; range = r; cooldown = c; color = col; price = p; }
}

public class Skin
{
    public string name; public Color blade, hand; public int price; public int bonusHp; public float damageTakenMultiplier;
    public Skin(string n, Color b, Color h, int p, int hpBonus = 0, float damageTaken = 1f)
    { name = n; blade = b; hand = h; price = p; bonusHp = hpBonus; damageTakenMultiplier = damageTaken; }
}

public static class Data
{
    public static readonly Color[] Hair =
    {
        new Color(.47f,.29f,.18f), new Color(.75f,.1f,.18f), new Color(1f,.55f,.76f), new Color(.78f,.92f,1f),
        new Color(.14f,.14f,.2f), new Color(.31f,.75f,.35f), new Color(1f,.78f,.18f), new Color(.59f,.27f,.86f), new Color(.68f,.82f,.95f), new Color(.22f,.12f,.10f)
    };
    public static readonly Color[] Outfit =
    {
        new Color(.27f,.35f,.51f), new Color(.24f,.04f,.1f), new Color(1f,.75f,.84f), new Color(.51f,.75f,.92f),
        new Color(.1f,.1f,.14f), new Color(.18f,.43f,.23f), new Color(.75f,.55f,.12f), new Color(.29f,.14f,.47f), new Color(.20f,.28f,.42f), new Color(.36f,.12f,.08f), new Color(.55f,.62f,.72f), new Color(.65f,.20f,.12f)
    };

    static readonly Color Peach = new Color(1f, .8f, .65f);

    public static readonly List<Weapon> Weapons = new List<Weapon>
    {
        new Weapon("Ржавый меч",          20, 2.6f, .50f, new Color(.55f,.45f,.4f), 0),
        new Weapon("Стальной меч",        30, 2.8f, .50f, new Color(.8f,.82f,.85f), 150),
        new Weapon("Кинжалы тени",        18, 2.2f, .22f, new Color(.4f,.2f,.6f), 250),
        new Weapon("Боевой топор",        60, 2.6f, .90f, new Color(.5f,.5f,.55f), 350),
        new Weapon("Копьё дракона",       40, 4.2f, .60f, new Color(.9f,.3f,.2f), 450),
        new Weapon("Катана сакуры",       45, 3.0f, .38f, new Color(1f,.6f,.75f), 600),
        new Weapon("Молот титана",       110, 3.0f, 1.25f,new Color(.95f,.75f,.2f), 800),
        new Weapon("Клинок бездны",       75, 3.4f, .42f, new Color(.2f,.9f,1f), 1200),
        new Weapon("Лунная нагината",     58, 4.5f, .48f, new Color(.55f,.78f,1f), 1450),
        new Weapon("Парные клинки феникса",52, 2.5f, .24f, new Color(1f,.28f,.08f), 1600),
        new Weapon("Громовой палаш",      92, 3.2f, .62f, new Color(.25f,.75f,1f), 1900),
        new Weapon("Коса пустоты",        84, 3.8f, .72f, new Color(.62f,.22f,1f), 2300),
        new Weapon("Священный экзекутор",135, 3.1f, 1.05f,new Color(1f,.82f,.28f), 3000),
        new Weapon("Щитолом титана", 105, 2.4f, 1.00f, new Color(.35f,.72f,1f), 3400),
        new Weapon("Молот раскалённого ядра", 155, 2.8f, 1.35f, new Color(1f,.28f,.08f), 3900),
        new Weapon("Копьё древнего леса", 98, 4.8f, .55f, new Color(.28f,.85f,.36f), 4300),
        new Weapon("Ледяной бастион", 145, 3.0f, .95f, new Color(.55f,.88f,1f), 4900),
    };

    // Оставлены шесть основных скинов. Два старых последних варианта удалены.
    public static readonly List<Skin> Skins = new List<Skin>
    {
        new Skin("Обычный",           Color.clear,              Peach, 0),
        new Skin("Алая Луна",         new Color(1f,.1f,.2f),    new Color(.3f,.05f,.1f), 200),
        new Skin("Сакура",            new Color(1f,.5f,.8f),    new Color(1f,.75f,.85f), 350),
        new Skin("Ледяной наследник", new Color(.6f,.9f,1f),   new Color(.85f,.95f,1f), 500),
        new Skin("Теневой ниндзя",    new Color(.15f,.15f,.2f),new Color(.1f,.1f,.12f), 650),
        new Skin("Лесной страж",      new Color(.3f,1f,.4f),   new Color(.2f,.45f,.2f), 800),
        new Skin("Танк: Кристальный бастион", new Color(.35f,.78f,1f), new Color(.72f,.82f,.95f), 1250, 60, .82f),
        new Skin("Танк: Пепельный колосс", new Color(1f,.25f,.08f), new Color(.28f,.12f,.10f), 1550, 90, .75f),
        new Skin("Танк: Древний хранитель", new Color(.35f,1f,.42f), new Color(.28f,.52f,.25f), 1850, 75, .78f),
        new Skin("Танк: Ледяной бастион", new Color(.55f,.88f,1f), new Color(.82f,.94f,1f), 2200, 110, .70f),
    };
}

public static class Save
{
    public static int Coins { get => PlayerPrefs.GetInt("coins", 100); set => PlayerPrefs.SetInt("coins", value); }
    public static int Weapon { get => Mathf.Clamp(PlayerPrefs.GetInt("weapon", 0), 0, Data.Weapons.Count - 1); set => PlayerPrefs.SetInt("weapon", Mathf.Clamp(value, 0, Data.Weapons.Count - 1)); }
    public static int Skin { get => Mathf.Clamp(PlayerPrefs.GetInt("skin", 0), 0, Data.Skins.Count - 1); set => PlayerPrefs.SetInt("skin", Mathf.Clamp(value, 0, Data.Skins.Count - 1)); }
    public static int Best { get => PlayerPrefs.GetInt("best", 1); set => PlayerPrefs.SetInt("best", value); }
    public static string Name { get => PlayerPrefs.GetString("name", "Герой"); set => PlayerPrefs.SetString("name", value); }
    public static bool Owns(string kind, int i) => i == 0 || PlayerPrefs.GetInt(kind + i, 0) == 1;
    public static void Unlock(string kind, int i) { PlayerPrefs.SetInt(kind + i, 1); PlayerPrefs.Save(); }

    // настройки
    public static float Get(string key, float def) => PlayerPrefs.GetFloat("set_" + key, def);
    public static void Set(string key, float v) => PlayerPrefs.SetFloat("set_" + key, v);
}
