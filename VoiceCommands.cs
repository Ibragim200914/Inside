using UnityEngine;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using UnityEngine.Windows.Speech;
#endif

// Голосовое управление. На Windows использует системное распознавание речи;
// на остальных платформах показывает понятное сообщение о поддержке платформы.
public partial class Game
{
    bool voiceListening;
    string voiceStatus = "Микрофон выключен";
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    DictationRecognizer dictation;
#endif

    void ToggleVoice()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        if (voiceListening) { StopVoice(); return; }
        try
        {
            dictation = new DictationRecognizer();
            dictation.DictationResult += (text, confidence) =>
            {
                string command = text.ToLowerInvariant().Trim();
                UnityMainThread(command);
            };
            dictation.DictationError += (error, hresult) =>
            {
                voiceStatus = "Ошибка микрофона: " + error;
                voiceListening = false;
            };
            dictation.Start();
            voiceListening = true;
            voiceStatus = "Слушаю команды…";
            Toast("Голосовое управление включено");
        }
        catch (System.Exception ex)
        {
            voiceStatus = "Не удалось включить микрофон: " + ex.Message;
            voiceListening = false;
        }
#else
        voiceStatus = "Распознавание речи доступно в Windows-сборке игры";
        Toast(voiceStatus);
#endif
    }

    void StopVoice()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        if (dictation != null)
        {
            dictation.Stop();
            dictation.Dispose();
            dictation = null;
        }
#endif
        voiceListening = false;
        voiceStatus = "Микрофон выключен";
    }

    void UnityMainThread(string command)
    {
        // DictationRecognizer вызывает событие в Unity-потоке на Windows.
        voiceStatus = "Команда: " + command;
        if (command.Contains("инвентар") || command.Contains("снаряжен") || command.Contains("экипиров") || command.Contains("оружие"))
        { back = State.Playing; pending = () => SetState(State.Inventory); Toast("Открываю инвентарь"); }
        else if (command.Contains("профил")) { back = State.Playing; pending = () => SetState(State.Profile); Toast("Открываю профиль"); }
        else if (command.Contains("событи") || command.Contains("разлом")) { back = State.Playing; pending = () => SetState(State.Events); Toast("Открываю события"); }
        else if (command.Contains("квест")) { back = State.Playing; pending = () => SetState(State.Quests); Toast("Открываю задания"); }
        else if (command.Contains("магазин")) { back = State.Playing; pending = () => SetState(State.Shop); Toast("Открываю магазин"); }
        else if (command.Contains("достижен")) { back = State.Playing; pending = () => SetState(State.Achievements); Toast("Открываю достижения"); }
        else if (command.Contains("настройк")) { back = State.Playing; pending = () => SetState(State.Settings); Toast("Открываю настройки"); }
        else if (command.Contains("назад") || command.Contains("закрой меню") || command.Contains("закрыть меню")) { pending = () => SetState(State.Playing); Toast("Возвращаюсь в игру"); }
        else if (command.Contains("пауза")) { back = State.Menu; pending = () => SetState(State.Paused); }
        else if (command.Contains("продолжить")) { pending = () => SetState(State.Playing); }
        else if (command.Contains("извлеки тень") || command.Contains("извлечь тень") || command.Contains("подчини тень") || command.Contains("извлеки")) { if (player) player.ExtractLastShadow(); }
        else if (command.Contains("восстань") || command.Contains("поднимитесь") || command.Contains("армия теней") || command.Contains("призови тени") || command.Contains("подними теней")) { if (player) player.SummonShadows(); }
        else if (command.Contains("атака") || command.Contains("атакуй")) { if (player) player.CastVoiceAttack(); }
        else if (command.Contains("молни") || command.Contains("первый навык") || command.Contains("навык один")) { if (player) player.CastSkill(0); }
        else if (command.Contains("тенев") || command.Contains("сфер") || command.Contains("второй навык") || command.Contains("навык два")) { if (player) player.CastSkill(1); }
        else if (command.Contains("дух") || command.Contains("третий навык") || command.Contains("навык три")) { if (player) player.CastSkill(2); }
        else if (command.Contains("метеор") || command.Contains("бездна") || command.Contains("четвёртый навык") || command.Contains("четвертый навык") || command.Contains("навык четыре")) { if (player) player.CastSkill(3); }
        else if (command.Contains("супер") || command.Contains("ультимейт")) { if (player) player.CastVoiceUltimate(); }
        else if (command.Contains("карта")) { if (player) Toast("Координаты: " + player.transform.position.ToString("F0")); }
        else if (command.Contains("микрофон выключи")) StopVoice();
        else Toast("Команда не распознана: " + command);
    }

    void DrawVoiceHUD()
    {
        float x = width - 210;
        Rect mic = new Rect(x, 12, 190, 48);
        GUI.color = voiceListening ? new Color(.15f,.65f,.35f,.96f) : new Color(.12f,.25f,.48f,.96f);
        GUI.DrawTexture(mic, Texture2D.whiteTexture);
        GUI.color = Color.white;
        if (GUI.Button(mic, voiceListening ? "🎙 СЛУШАЮ… [M]" : "🎙 МИКРОФОН [M]")) ToggleVoice();
        GUI.Label(new Rect(x-160, 62, 350, 28), voiceStatus, label);
        string[] names = { "1 МОЛНИЯ", "2 ТЕНЬ", "3 ДУХИ", "4 МЕТЕОР" };
        for (int i=0;i<4;i++)
        {
            Rect r = new Rect(18 + i*142, 510, 132, 42);
            GUI.color = new Color(.18f,.12f,.38f,.94f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (GUI.Button(r, names[i] + (player && player.SkillCooldown(i)>0 ? "  " + Mathf.CeilToInt(player.SkillCooldown(i)) + "s" : ""))) { if (player) player.CastSkill(i); }
        }
        Rect inv = new Rect(width-210, 70, 190, 40);
        if (GUI.Button(inv, "ИНВЕНТАРЬ [E]")) OpenInventory();
        Rect extract = new Rect(18, 558, 180, 38);
        Rect summon = new Rect(206, 558, 180, 38);
        if (GUI.Button(extract, "ИЗВЛЕЧЬ ТЕНЬ [Y]")) { if (player) player.ExtractLastShadow(); }
        if (GUI.Button(summon, "ВОССТАНЬ [T]  " + (player ? player.ActiveShadowCount + "/50" : "0/50"))) { if (player) player.SummonShadows(); }
        GUI.Label(new Rect(18, 600, 360, 24), "Армия: " + (player ? player.ShadowCount : 0) + "/50  | В бою: " + (player ? player.ActiveShadowCount : 0) + "/50  | Сила: " + (player ? player.ShadowArmyPower : Progress.ShadowArmyPower) + "  | Ранг: " + Progress.HunterRank + " | Демоны недоступны", label);
    }

    void OnDestroy()
    {
        StopVoice();
    }
}
