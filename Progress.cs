using System;
using UnityEngine;

public class Task_
{
    public string title, stat; public int goal, reward;
    public Task_(string t, string s, int g, int r) { title = t; stat = s; goal = g; reward = r; }
}

// Квесты (дневные и недельные), достижения и статистика
public static class Progress
{
    public static readonly Task_[] Daily =
    {
        new Task_("Победи 15 монстров", "kills", 15, 80),
        new Task_("Пройди 2 этажа", "floors", 2, 100),
        new Task_("Используй супер-удар 3 раза", "ults", 3, 60),
    };
    public static readonly Task_[] Weekly =
    {
        new Task_("Победи 150 монстров", "kills", 150, 500),
        new Task_("Пройди 15 этажей", "floors", 15, 700),
        new Task_("Победи 3 боссов", "bosses", 3, 600),
    };
    public static readonly Task_[] Achievements =
    {
        new Task_("Первая кровь", "kills", 1, 20),
        new Task_("Охотник: 100 монстров", "kills", 100, 200),
        new Task_("Легенда: 1000 монстров", "kills", 1000, 1500),
        new Task_("Первый босс", "bosses", 1, 150),
        new Task_("Гроза боссов: 10", "bosses", 10, 800),
        new Task_("Исследователь: 10 этажей", "floors", 10, 300),
        new Task_("Покоритель: 50 этажей", "floors", 50, 1200),
        new Task_("Коллекционер: 5 покупок", "buys", 5, 400),
    };

    static int Day => (DateTime.Today - new DateTime(2024, 1, 1)).Days;
    static int Week => Day / 7; // 1 января 2024 — понедельник

    static void Refresh()
    {
        Reset("d", Day, Daily);
        Reset("w", Week, Weekly);
    }

    static void Reset(string p, int period, Task_[] list)
    {
        if (PlayerPrefs.GetInt(p + "_period", -1) == period) return;
        PlayerPrefs.SetInt(p + "_period", period);
        for (int i = 0; i < list.Length; i++)
        {
            PlayerPrefs.DeleteKey(p + "_" + list[i].stat);
            PlayerPrefs.DeleteKey(p + "_claim" + i);
        }
    }

    public static int Value(string period, string stat) { Refresh(); return PlayerPrefs.GetInt(period + "_" + stat, 0); }
    public static bool Claimed(string period, int i) => PlayerPrefs.GetInt(period + "_claim" + i, 0) == 1;

    public static void Claim(string period, int i, int reward)
    {
        if (Claimed(period, i)) return;
        PlayerPrefs.SetInt(period + "_claim" + i, 1);
        Save.Coins += reward;
        Sfx.Play(Sfx.Coin);
    }

    public static void Add(string stat)
    {
        Refresh();
        foreach (var p in new[] { "t", "d", "w" })
            PlayerPrefs.SetInt(p + "_" + stat, PlayerPrefs.GetInt(p + "_" + stat, 0) + 1);

        for (int i = 0; i < Achievements.Length; i++)
        {
            var a = Achievements[i];
            if (a.stat != stat || Claimed("a", i) || Value("t", stat) < a.goal) continue;
            Claim("a", i, a.reward);
            Game.I.Toast("Достижение: " + a.title + "  +" + a.reward);
        }
    }

    // Нелинейная кривая опыта: первые уровни доступны, поздние требуют
    // заметно больше побед. 100-й уровень — долгосрочная цель S-ранга.
    public const int MaxLevel = 100;
    public static int Xp
    {
        get => PlayerPrefs.GetInt("xp", 0);
        set { PlayerPrefs.SetInt("xp", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    // Требование для перехода с указанного уровня на следующий.
    public static int XpForNextLevel(int currentLevel)
        => 100 + Mathf.Max(1, currentLevel) * 25;

    public static int TotalXpForLevel(int targetLevel)
    {
        int total = 0;
        for (int level = 1; level < Mathf.Clamp(targetLevel, 1, MaxLevel); level++)
            total += XpForNextLevel(level);
        return total;
    }

    public static int Level
    {
        get
        {
            int level = 1;
            int remaining = Xp;
            while (level < MaxLevel)
            {
                int need = XpForNextLevel(level);
                if (remaining < need) break;
                remaining -= need;
                level++;
            }
            return level;
        }
    }

    public static void AddXp(int amount)
    {
        if (amount <= 0 || Level >= MaxLevel) return;
        int before = Level;
        Xp += amount;
        int after = Level;
        if (after > before && Game.I)
            Game.I.Toast("УРОВЕНЬ ПОВЫШЕН! " + before + " → " + after + " | Ранг " + HunterRank + " | Сила армии " + ShadowArmyPower);
    }

    public static int XpIntoCurrentLevel => Mathf.Max(0, Xp - TotalXpForLevel(Level));
    public static int CurrentLevelRequirement => Level >= MaxLevel ? 0 : XpForNextLevel(Level);
    public static int ShadowArmyPower => 300 + (Level - 1) * 5;
    public static string HunterRank => Level >= 100 ? "S" : Level >= 75 ? "A" : Level >= 50 ? "B" : Level >= 30 ? "C" : Level >= 15 ? "D" : "E";
}
