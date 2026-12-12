using UnityEngine;
using System.Collections.Generic;

public class Player : MonoBehaviour
{
    public int hp = 100, maxHp = 100;
    public float hurtFlash, dashWait, ultWait;
    public int potions = 3;
    Hero hero;
    Camera view;
    float dashTime, shake;
    int mode;
    CharacterController body;
    Transform cam, hand;
    float pitch, vertical, cooldown, swing = 1f, attackAnim;
    Vector3 handHomePos;
    Quaternion handHomeRot;
    float auraTimer;
    Transform auraRoot;
    float auraPulse;
    readonly List<int> shadowRoster = new List<int>();
    readonly List<ShadowAlly> activeShadows = new List<ShadowAlly>();
    const int MaxShadowRoster = 50;
    const int MaxActiveShadows = 50;

    public void Init(Camera camera)
    {
        LoadShadowRoster();
        maxHp = 100 + Data.Skins[Save.Skin].bonusHp;
        hp = maxHp;
        body = gameObject.AddComponent<CharacterController>();
        body.height = 1.8f; body.radius = .38f; body.center = new Vector3(0, .9f, 0);
        body.skinWidth = .04f; body.stepOffset = .32f; body.slopeLimit = 48f;
        body.minMoveDistance = 0f;
        body.detectCollisions = true;
        body.enableOverlapRecovery = true;
        view = camera;
        cam = camera.transform;
        // Старые сохранения могли оставлять изометрию: начинаем с безопасного
        // ракурса внутри пещеры, переключение V по-прежнему меняет все три камеры.
        mode = 0;
        Save.Set("camera", mode);
        cam.SetParent(transform, false);
        cam.localPosition = new Vector3(0, 1.65f, 0);
        cam.localRotation = Quaternion.identity;
        camera.nearClipPlane = .05f;
        view.fieldOfView = Save.Get("fov", 70);
        Equip();
        var h = new GameObject("Hero");
        h.transform.SetParent(transform, false);
        hero = h.AddComponent<Hero>();
        hero.Init(Save.Skin, Save.Skin == 0 ? Data.Weapons[Save.Weapon].color : Data.Skins[Save.Skin].blade);
        ApplyMode();
    }

    // V переключает: третье лицо -> изометрия -> первое лицо.
    void ApplyMode()
    {
        if (hero != null) hero.Show(mode != 2);
        if (hand) hand.gameObject.SetActive(mode == 2);
    }

    void LateUpdate()
    {
        Vector3 head = transform.position + Vector3.up * 1.62f;
        if (mode == 0) // третье лицо: персонаж целиком виден
        {
            Quaternion rot = transform.rotation * Quaternion.Euler(Mathf.Clamp(pitch, -35, 55), 0, 0);
            Vector3 offset = rot * new Vector3(.65f, .55f, -4.4f);
            float dist = offset.magnitude;
            foreach (var hit in Physics.SphereCastAll(head, .22f, offset.normalized, dist))
                if (hit.distance > 0 && !(hit.collider is CharacterController)) dist = Mathf.Min(dist, hit.distance);
            cam.position = head + offset.normalized * dist;
            cam.rotation = rot;
        }
        else if (mode == 1) // изометрическая камера
        {
            Vector3 focus = transform.position + Vector3.up * .8f;
            // Изометрия остаётся под потолком пещеры, а не снаружи купола.
            Vector3 offset = -transform.forward * 6.2f + Vector3.up * 1.8f;
            cam.position = focus + offset;
            cam.rotation = Quaternion.LookRotation(focus - cam.position, Vector3.up);
        }
        else // первое лицо: вид от глаз, оружие остаётся в кадре
        {
            cam.position = head;
            cam.rotation = transform.rotation * Quaternion.Euler(Mathf.Clamp(pitch, -80, 80), 0, 0);
        }

        if (hand && mode == 2)
        {
            float t = attackAnim > 0 ? 1f - attackAnim / .28f : 1f;
            float wave = attackAnim > 0 ? Mathf.Sin(t * Mathf.PI) : 0f;
            hand.localPosition = handHomePos + new Vector3(0, -.12f * wave, .12f * wave);
            // Разный характер замаха для меча, топора и молота.
            string weaponName = Data.Weapons[Save.Weapon].name;
            float arc = weaponName.Contains("топор") ? 105f : weaponName.Contains("Молот") ? 75f : 125f;
            hand.localRotation = handHomeRot * Quaternion.Euler(-arc * wave, 0, (weaponName.Contains("топор") ? 35f : 0f) * wave);
        }
        attackAnim = Mathf.Max(0, attackAnim - Time.deltaTime);
        if (shake > 0 && Game.I.Playing && Save.Get("shake", 1) > .5f) cam.position += Random.insideUnitSphere * shake * .12f;
        shake = Mathf.Max(0, shake - Time.deltaTime);
    }

    public void Equip()
    {
        if (hand) Destroy(hand.gameObject);
        var w = Data.Weapons[Save.Weapon];
        var s = Data.Skins[Save.Skin];
        Color blade = Save.Skin == 0 ? w.color : s.blade;

        hand = new GameObject("Hand").transform;
        hand.SetParent(cam, false);
        hand.localPosition = new Vector3(.38f, -.35f, .65f);
        handHomePos = hand.localPosition;
        handHomeRot = hand.localRotation;

        Build.Part(PrimitiveType.Sphere, hand, Vector3.zero, Vector3.one * .13f, s.hand);
        Build.Part(PrimitiveType.Cylinder, hand, new Vector3(0, .02f, 0), new Vector3(.05f, .1f, .05f), new Color(.3f, .18f, .1f));
        float len = Mathf.Clamp(w.range * .22f, .4f, 1f);
        Color metal = new Color(.72f,.80f,.92f);
        Build.Part(PrimitiveType.Cylinder, hand, new Vector3(0,.22f,0), new Vector3(.045f,.28f,.045f), new Color(.25f,.16f,.10f));
        if (w.name.Contains("топор") || w.name.Contains("Молот") || w.name.Contains("щитолом"))
        {
            Build.Part(PrimitiveType.Cylinder, hand, new Vector3(0,.55f,0), new Vector3(.055f,.30f,.055f), new Color(.35f,.22f,.12f));
            Build.Part(PrimitiveType.Cube, hand, new Vector3(0,.78f,0), new Vector3(.18f,.24f,.46f), blade);
            Build.Part(PrimitiveType.Cube, hand, new Vector3(0,.78f,.24f), new Vector3(.12f,.18f,.06f), metal);
            Build.Part(PrimitiveType.Sphere, hand, new Vector3(0,.78f,-.25f), Vector3.one*.12f, blade);
        }
        else if (w.name.Contains("копьё") || w.name.Contains("нагината"))
        {
            Build.Part(PrimitiveType.Cylinder, hand, new Vector3(0,.66f,0), new Vector3(.035f,.55f,.035f), new Color(.30f,.18f,.10f));
            var tip=Build.Part(PrimitiveType.Cube, hand, new Vector3(0,1.18f,0), new Vector3(.12f,.48f,.045f), blade); tip.transform.localRotation=Quaternion.Euler(0,0,8f);
            Build.Part(PrimitiveType.Cube, hand, new Vector3(0,.93f,.04f), new Vector3(.23f,.08f,.06f), metal);
        }
        else if (w.name.Contains("кинжалы") || w.name.Contains("Парные"))
        {
            for(int side=-1;side<=1;side+=2)
            {
                Build.Part(PrimitiveType.Cylinder,hand,new Vector3(side*.10f,.18f,0),new Vector3(.035f,.18f,.035f),new Color(.25f,.16f,.10f));
                var dagger=Build.Part(PrimitiveType.Cube,hand,new Vector3(side*.10f,.43f,0),new Vector3(.055f,.52f,.025f),blade);
                dagger.transform.localRotation=Quaternion.Euler(0,0,side*7f);
            }
        }
        else if (w.name.Contains("Коса"))
        {
            Build.Part(PrimitiveType.Cylinder,hand,new Vector3(0,.64f,0),new Vector3(.035f,.62f,.035f),new Color(.28f,.18f,.12f));
            for(int j=0;j<4;j++) { var segment=Build.Part(PrimitiveType.Cube,hand,new Vector3(.10f+j*.07f,1.02f-j*.07f,0),new Vector3(.22f,.055f,.035f),blade); segment.transform.localRotation=Quaternion.Euler(0,0,-28f); }
        }
        else
        {
            Build.Part(PrimitiveType.Cube, hand, new Vector3(0, .38f, 0), new Vector3(.28f,.055f,.07f), metal);
            var edge=Build.Part(PrimitiveType.Cube, hand, new Vector3(0, .48f + len / 2, 0), new Vector3(.075f, len, .028f), blade);
            edge.transform.localRotation=Quaternion.Euler(0,0,-2f);
            Build.Part(PrimitiveType.Cube, hand, new Vector3(0,.48f+len,0), new Vector3(.09f,.06f,.04f), metal);
        }
        Build.Part(PrimitiveType.Sphere,hand,new Vector3(0,.28f,.045f),Vector3.one*.075f,Color.Lerp(blade,Color.white,.35f));
    }

    void Update()
    {
        if (!Game.I.Playing) return;
        UpdateSkillTimers();

        // Аварийное восстановление: если физика или сторонний коллайдер всё же
        // вытолкнет героя за пределы уровня, возвращаем его на безопасный пол.
        if (transform.position.y < -2f)
        {
            Vector3 safe = new Vector3(0f, .12f, 0f);
            if (Physics.Raycast(new Vector3(0f, 3f, 0f), Vector3.down, out RaycastHit hit, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                safe.y = hit.point.y + .10f;
            body.enabled = false;
            transform.position = safe;
            vertical = -2f;
            body.enabled = true;
            Game.I.Toast("Положение персонажа восстановлено");
        }

        Vector2 look = Controls.Look * Save.Get("sens", 2f);
        if (Save.Get("invert", 0) > .5f) look.y = -look.y;
        if (Controls.Inventory) Game.I.OpenInventory();
        if (Controls.Voice) Game.I.ToggleVoiceFromPlayer();
        if (Input.GetKeyDown(KeyCode.T)) SummonShadows();
        if (Input.GetKeyDown(KeyCode.Y)) ExtractLastShadow();
        if (Controls.Camera) { mode = (mode + 1) % 3; Save.Set("camera", mode); ApplyMode(); Game.I.Toast(mode == 0 ? "Камера: от третьего лица" : mode == 1 ? "Камера: изометрическая" : "Камера: от первого лица"); }
        dashWait -= Time.deltaTime;
        ultWait -= Time.deltaTime;
        if (Controls.Dash && dashWait <= 0) { dashWait = 2f; dashTime = .18f; Sfx.Play(Sfx.Swing); }
        if (Controls.Ultimate && ultWait <= 0) Ultimate();
        if (Controls.Skill1) CastSkill(0);
        if (Controls.Skill2) CastSkill(1);
        if (Controls.Skill3) CastSkill(2);
        if (Controls.Skill4) CastSkill(3);
        if (Controls.Potion && potions > 0 && hp < maxHp)
        {
            potions--;
            hp = Mathf.Min(maxHp, hp + 40);
            Sfx.Play(Sfx.Magic);
        }
        transform.Rotate(0, look.x, 0);
        pitch = Mathf.Clamp(pitch - look.y, -80, 80);

        Vector2 m = Controls.Move.normalized;
        Vector3 move = (transform.right * m.x + transform.forward * m.y) * (Controls.Run ? 8f : 5f);
        if (body.isGrounded) vertical = Controls.Jump ? 6f : -2f;
        else vertical = Mathf.Max(vertical - 18f * Time.deltaTime, -24f);
        if (dashTime > 0) { dashTime -= Time.deltaTime; move = (move.sqrMagnitude > .1f ? move.normalized : transform.forward) * 22f; }
        float speed = new Vector2(move.x, move.z).magnitude;
        move.y = vertical;
        body.Move(move * Time.deltaTime);

        hurtFlash -= Time.deltaTime;
        cooldown -= Time.deltaTime;
        if (auraTimer > 0f)
        {
            auraTimer = Mathf.Max(0f, auraTimer - Time.deltaTime);
            UpdateAuraVisual();
            if (auraTimer <= 0f && auraRoot) { Destroy(auraRoot.gameObject); auraRoot = null; Game.I.Toast("Усиление закончилось"); }
        }
        var w = Data.Weapons[Save.Weapon];

        if (Controls.NextWeapon) NextWeapon();
        if (Controls.Attack && cooldown <= 0) Attack(Data.Weapons[Save.Weapon]);

        swing = Mathf.Min(1f, swing + Time.deltaTime / Mathf.Max(.15f, w.cooldown * .8f));
        hero.Animate(speed, swing, Data.Weapons[Save.Weapon].name);
    }

    void NextWeapon()
    {
        for (int step = 1; step < Data.Weapons.Count; step++)
        {
            int i = (Save.Weapon + step) % Data.Weapons.Count;
            if (!Save.Owns("w", i)) continue;
            Save.Weapon = i;
            Equip();
            ApplyMode();
            return;
        }
    }


    void LoadShadowRoster()
    {
        shadowRoster.Clear();
        string raw = PlayerPrefs.GetString("shadow_roster", "");
        if (string.IsNullOrEmpty(raw)) return;
        foreach (string part in raw.Split(','))
            if (int.TryParse(part, out int type) && type >= 0 && type <= 6 && type != 3 && shadowRoster.Count < MaxShadowRoster) shadowRoster.Add(type);
    }

    void SaveShadowRoster()
    {
        PlayerPrefs.SetString("shadow_roster", string.Join(",", shadowRoster));
        PlayerPrefs.Save();
    }

    public int ShadowCount => shadowRoster.Count;
    public int ActiveShadowCount => activeShadows.Count;
    public int ShadowArmyPower => 300 + (Progress.Level - 1) * 5;

    public bool TryStoreShadow(int faction, bool boss, out string reason)
    {
        if (faction == 3) { reason = "Демонов нельзя извлекать"; return false; }
        if (faction < 0 || faction > 6) { reason = "Этот противник не подходит для извлечения"; return false; }
        if (shadowRoster.Count >= MaxShadowRoster) { reason = "Армия теней заполнена (50/50)"; return false; }
        // Боссы гарантированно становятся тенями; обычные враги — с шансом 55%.
        if (!boss && Random.value > .55f) { reason = "Душа врага рассеялась — извлечение не удалось"; return false; }
        shadowRoster.Add(faction); SaveShadowRoster();
        reason = boss ? "Тень босса подчинена!" : "Тень извлечена и добавлена в армию";
        return true;
    }

    public void ExtractLastShadow()
    {
        if (!Game.I) return;
        bool ok = Game.I.TryExtractLastShadow(out int faction, out bool boss, out string reason);
        Game.I.Toast(ok ? "✦ " + reason : reason);
        if (ok) { Spark.Burst(transform.position + Vector3.up, new Color(.35f,.2f,.85f), 38); Sfx.Play(Sfx.Magic); }
    }

    public void SummonShadows()
    {
        if (!Game.I || !Game.I.Playing) return;
        if (shadowRoster.Count == 0) { Game.I.Toast("Армия пуста. Сначала скажи: «Извлеки тень» после победы над врагом"); return; }
        activeShadows.RemoveAll(x => x == null);
        int room = MaxActiveShadows - activeShadows.Count;
        if (room <= 0) { Game.I.Toast("Все 50 мест для активных теней заняты"); return; }
        int summoned = 0;
        for (int i=0; i<shadowRoster.Count && summoned<room; i++)
        {
            int type = shadowRoster[i];
            if (type == 3) continue; // жёсткий запрет на демонов в армии
            // Широкое построение до 50 бойцов: десять колонн, без наложения моделей.
            int column = summoned % 10;
            int row = summoned / 10;
            float side = (column - 4.5f) * 1.25f;
            float depth = 2.2f + row * 1.45f;
            Vector3 offset = transform.right * side - transform.forward * depth;
            var go = new GameObject("Тень-союзник");
            go.transform.position = transform.position + offset;
            if (Game.I.level) go.transform.SetParent(Game.I.level, true);
            var ally = go.AddComponent<ShadowAlly>();
            ally.Initialize(type, this, summoned);
            activeShadows.Add(ally); summoned++;
        }
        Game.I.Toast("Восстань! В бою: " + (activeShadows.Count) + "/50. Сила армии: " + ShadowArmyPower + ". Демоны запрещены.");
        Sfx.Play(Sfx.Magic);
    }

    public void NotifyShadowExpired(ShadowAlly ally) { activeShadows.Remove(ally); }

    public void CastVoiceAttack() { if (cooldown <= 0) Attack(Data.Weapons[Save.Weapon]); }
    public void CastVoiceUltimate() { if (ultWait <= 0) Ultimate(); }

    void Attack(Weapon w)
    {
        cooldown = w.cooldown;
        swing = 0;
        attackAnim = .28f;
        Sfx.Play(Sfx.Swing);
        Color slashColor = Save.Skin == 0 ? w.color : Data.Skins[Save.Skin].blade;
        if (slashColor == Color.clear) slashColor = new Color(.35f,.72f,1f);
        CombatSlashVFX.Spawn(transform, slashColor, Mathf.Clamp(w.range*.72f,1.2f,3.8f), w.damage > 65);
        int damage = w.damage;
        if (auraTimer > 30f) damage = Mathf.RoundToInt(damage * 1.5f); // первые 10 секунд: обычное усиление
        else if (auraTimer > 0f) damage *= 2; // следующие 30 секунд: усиленная фаза x2
        foreach (var e in FindEnemies())
        {
            Vector3 to = e.transform.position - transform.position;
            to.y = 0;
            float reach = w.range + (e.boss ? 1f : 0);
            if (to.magnitude <= reach && Vector3.Angle(transform.forward, to) < 55f) e.Hit(damage);
        }
    }


    // Четыре активных магических навыка с отдельными радиусами, цветами и временем восстановления.
    readonly float[] skillCooldowns = new float[4];
    public float SkillCooldown(int index) => skillCooldowns[Mathf.Clamp(index,0,3)];
    public void CastSkill(int index)
    {
        index = Mathf.Clamp(index,0,3);
        if (!Game.I || !Game.I.Playing || skillCooldowns[index] > 0f) return;
        float[] waits = { 7f, 11f, 16f, 22f };
        float[] radii = { 4.2f, 6.5f, 5.2f, 8.5f };
        int[] multipliers = { 2, 3, 4, 5 };
        Color[] colors = { new Color(.25f,.75f,1f), new Color(.65f,.25f,1f), new Color(.15f,.95f,.72f), new Color(1f,.55f,.12f) };
        skillCooldowns[index] = waits[index];
        Color c = colors[index];
        Vector3 origin = transform.position + Vector3.up * .15f;
        MagicSkillVFX.Play(origin, c, index, radii[index]);
        foreach (var enemy in FindEnemies())
        {
            Vector3 delta = enemy.transform.position - transform.position;
            float distance = delta.magnitude;
            bool hit = index == 1 || index == 3 || (distance <= radii[index] && (index != 0 || Vector3.Angle(transform.forward, new Vector3(delta.x,0,delta.z)) < 75f));
            if (hit && distance <= radii[index] + (enemy.boss ? 1.5f : 0f)) enemy.Hit(Data.Weapons[Save.Weapon].damage * multipliers[index]);
        }
        Game.I.Toast(new string[]{"Молния клинка", "Взрыв теневой сферы", "Цепь духов", "Метеор Бездны"}[index] + " применён");
        Sfx.Play(Sfx.Magic);
    }

    void UpdateSkillTimers()
    {
        for (int i=0;i<skillCooldowns.Length;i++) skillCooldowns[i]=Mathf.Max(0,skillCooldowns[i]-Time.deltaTime);
    }

    void Ultimate()
    {
        ultWait = 35f;
        auraTimer = 40f; // 10 секунд обычной ауры, затем 30 секунд усиленной x2
        shake = .65f;
        Sfx.Play(Sfx.Magic);
        Color aura = Data.Skins[Save.Skin].blade;
        if (aura == Color.clear) aura = Data.Weapons[Save.Weapon].color;
        if (auraRoot) Destroy(auraRoot.gameObject);
        auraRoot = new GameObject("Ultimate_Aura").transform;
        auraRoot.SetParent(transform, false);
        var auraShell = Build.Part(PrimitiveType.Sphere, auraRoot, new Vector3(0,1f,0), new Vector3(1.35f,2.1f,1.35f), new Color(aura.r,aura.g,aura.b,.14f));
        SetTransparentAura(auraShell.GetComponent<Renderer>(), aura);
        var auraRing = Build.Part(PrimitiveType.Cylinder, auraRoot, new Vector3(0,.08f,0), new Vector3(1.25f,.035f,1.25f), aura);
        SetTransparentAura(auraRing.GetComponent<Renderer>(), aura);
        Spark.Burst(transform.position + Vector3.up, aura, 85);
        foreach (var e in FindEnemies())
            if (Vector3.Distance(e.transform.position, transform.position) < 7f) e.Hit(Data.Weapons[Save.Weapon].damage * 3);
        Game.I.Toast("Супер: аура 10 с, затем усиление x2 на 30 с!");
        Progress.Add("ults");
    }

    static void SetTransparentAura(Renderer renderer, Color tint)
    {
        if (!renderer) return;
        var mat = renderer.material;
        // Поддержка стандартного Built-in Standard shader: полупрозрачная аура, а не непрозрачный шар.
        if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f);
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON"); mat.EnableKeyword("_ALPHABLEND_ON"); mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3000;
        mat.color = new Color(tint.r,tint.g,tint.b,.14f);
    }

    void UpdateAuraVisual()
    {
        if (!auraRoot) return;
        auraPulse = 1f + Mathf.Sin(Time.time * 5f) * .08f;
        bool empowered = auraTimer <= 30f;
        auraRoot.localScale = Vector3.one * (empowered ? 1.55f : 1f) * auraPulse;
        var renderers = auraRoot.GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
        {
            if (!r) continue;
            var mat = r.material;
            Color c = Data.Skins[Save.Skin].blade;
            if (c == Color.clear) c = Data.Weapons[Save.Weapon].color;
            mat.color = new Color(c.r,c.g,c.b, empowered ? .30f : .16f);
            if (mat.HasProperty("_EmissionColor")) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", c * (empowered ? 2.8f : 1.2f)); }
        }
    }

    public float AuraRemaining => auraTimer;

    static Enemy[] FindEnemies() => Game.I.level.GetComponentsInChildren<Enemy>();

    public void Hurt(int dmg)
    {
        if (hp <= 0 || dashTime > 0) return;
        int adjustedDamage = Mathf.Max(1, Mathf.RoundToInt(dmg * Data.Skins[Save.Skin].damageTakenMultiplier));
        hp = Mathf.Max(0, hp - adjustedDamage);
        shake = .2f;
        Sfx.Play(Sfx.Hurt);
        hurtFlash = .25f;
        if (hp == 0) Game.I.Lose();
    }
}
