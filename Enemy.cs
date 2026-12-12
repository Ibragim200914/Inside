using UnityEngine;

public class Enemy : MonoBehaviour
{
    public int hp, maxHp, damage, reward;
    public float speed;
    public bool boss;
    public bool eventBoss;
    string eventBossTitle;
    int eventChapter = -1;
    public string DisplayName => eventBoss ? eventBossTitle : (boss ? "Босс" : "Монстр");
    public int FactionType => archetype;
    public bool IsDemon => archetype == 3;
    float attackTimer, hitFlash;
    int archetype;
    float specialTimer = 4f, telegraphTimer;
    Transform warningRing;
    bool specialReady;
    Vector3 baseScale;
    CharacterController body;
    FactionMonsterAnimator visualAnimator;
    EventBossPhaseSystem eventPhases;

    public void Init(int level, bool isBoss, int type)
    {
        boss = isBoss;
        archetype = Mathf.Clamp(type, 0, 6);
        specialTimer = boss ? 4f : 8f;
        float[] hpMul = { 1f, .72f, 1.35f, .9f, 1.7f, 1.2f, 2.0f };
        float[] spd = { 2.8f, 4.3f, 1.8f, 3.5f, 2.2f, 3.1f, 2.0f };
        Color[] col = {
            new Color(.18f,.72f,.31f), new Color(.12f,.48f,.95f), new Color(.45f,.82f,1f),
            new Color(.72f,.12f,.10f), new Color(.48f,.43f,.62f), new Color(.68f,.36f,.16f),
            new Color(.20f,.22f,.28f)
        };
        type = Mathf.Clamp(type, 0, col.Length - 1);

        maxHp = hp = Mathf.RoundToInt((40 + level * 14) * (boss ? 9 : hpMul[type]));
        damage = Mathf.RoundToInt((6 + level * 2) * (boss ? 3.5f : 1f));
        speed = boss ? 2.4f : spd[type];
        reward = boss ? 100 + level * 20 : 10 + level * 2;

        Build.Monster(transform, boss ? new Color(.48f, .035f, .12f) : col[type], boss, type);
        visualAnimator = gameObject.AddComponent<FactionMonsterAnimator>();
        visualAnimator.Initialize(type, boss);
        transform.localScale = baseScale = Vector3.one * (boss ? 2f : type == 1 || type == 6 ? 1.3f : 1f);

        body = gameObject.AddComponent<CharacterController>();
        body.height = 2f; body.radius = .45f; body.center = new Vector3(0, 1f, 0);
    }

    public void InitEventBoss(int level, int type, string title, int chapter)
    {
        Init(level, true, type);
        eventBoss = true; eventBossTitle = title; eventChapter = Mathf.Clamp(chapter, 0, 4);
        gameObject.AddComponent<EventBossVisual>().Build(eventChapter);
        eventPhases = gameObject.AddComponent<EventBossPhaseSystem>();
        eventPhases.Initialize(this, eventChapter);
        maxHp = hp = Mathf.RoundToInt(maxHp * 1.8f);
        damage = Mathf.RoundToInt(damage * 1.25f);
        reward += 250;
        var tag = new GameObject("Имя_ивентного_босса"); tag.transform.SetParent(transform,false); tag.transform.localPosition=Vector3.up*4.2f;
        var tm=tag.AddComponent<TextMesh>(); tm.text="✦ "+title+" ✦"; tm.fontSize=46; tm.characterSize=.105f; tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center; tm.color=new Color(1f,.72f,.22f);
    }

    void Update()
    {
        var game = Game.I;
        if (!game || !game.Playing || !game.player) return;
        Vector3 to = game.player.transform.position - transform.position;
        to.y = 0;
        float dist = to.magnitude;
        attackTimer -= Time.deltaTime;
        specialTimer -= Time.deltaTime;
        hitFlash = Mathf.Max(0, hitFlash - Time.deltaTime);
        transform.localScale = baseScale * (1f + hitFlash);
        if (dist > 22f) { if (visualAnimator) visualAnimator.SetMoving(false); return; }
        if (dist > .01f) transform.rotation = Quaternion.LookRotation(to);

        if (telegraphTimer > 0)
        {
            telegraphTimer -= Time.deltaTime;
            if (warningRing) warningRing.localScale = Vector3.one * (1f + (1f - telegraphTimer) * .4f);
            if (telegraphTimer <= 0) ResolveSpecial(game.player);
            return;
        }

        float reach = boss ? 2.8f : 1.5f;
        if (dist > reach) { body.SimpleMove(to.normalized * speed); if (visualAnimator) visualAnimator.SetMoving(true); }
        else if (attackTimer <= 0)
        {
            if (visualAnimator) { visualAnimator.SetMoving(false); visualAnimator.PlayAttack(); }
            Sfx.Play(Sfx.BladeWhoosh);
            attackTimer = boss ? .95f : 1.2f;
            game.player.Hurt(damage);
        }
        if (specialTimer <= 0 && dist < (boss ? 13f : 8f))
            BeginSpecial(game.player.transform.position);
    }

    void BeginSpecial(Vector3 target)
    {
        specialTimer = eventBoss && eventPhases ? eventPhases.SpecialCooldown : (boss ? (hp < maxHp / 2 ? 3.2f : 5.8f) : 8.5f);
        specialReady = true;
        if (visualAnimator) visualAnimator.PlaySpecial();
        telegraphTimer = boss ? .9f : .65f;
        if (warningRing) Destroy(warningRing.gameObject);
        warningRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
        warningRing.name = "Предупреждение_особой_атаки";
        warningRing.position = new Vector3(target.x, target.y + .035f, target.z);
        warningRing.localScale = new Vector3(boss ? 3.2f : 2.2f, .025f, boss ? 3.2f : 2.2f);
        var collider = warningRing.GetComponent<Collider>();
        if (collider) Destroy(collider);
        Color c = FactionColor(archetype);
        warningRing.GetComponent<Renderer>().material.color = c;
    }

    void ResolveSpecial(Player player)
    {
        if (warningRing) Destroy(warningRing.gameObject);
        warningRing = null;
        if (!specialReady || !player) return;
        specialReady = false;
        Vector3 delta = player.transform.position - transform.position;
        delta.y = 0;
        float dist = delta.magnitude;
        int extra = Mathf.RoundToInt(damage * (boss ? .95f : .45f));
        if (eventBoss)
        {
            ResolveEventBossAttack(player, dist, extra);
            return;
        }
        if (archetype == 1 || archetype == 5)
        {
            if (dist < (boss ? 7f : 4.2f)) player.Hurt(extra);
            body.SimpleMove(transform.forward * (boss ? 5.5f : 3.5f));
            Spark.Burst(transform.position + Vector3.up, FactionColor(archetype), boss ? 24 : 12);
        }
        else if (archetype == 2 || archetype == 3 || archetype == 6)
        {
            if (dist < (boss ? 11f : 7f)) player.Hurt(extra);
            Spark.Burst(player.transform.position + Vector3.up, FactionColor(archetype), boss ? 24 : 12);
        }
        else
        {
            if (dist < (boss ? 5.4f : 3.1f)) player.Hurt(extra);
            Spark.Burst(transform.position + Vector3.up, FactionColor(archetype), boss ? 28 : 14);
        }
        Sfx.Play(Sfx.MagicBurst ? Sfx.MagicBurst : Sfx.Magic);
    }

    void ResolveEventBossAttack(Player player, float dist, int extra)
    {
        Vector3 target = player.transform.position;
        Color c = EventBossVisual.ChapterColor(eventChapter);
        // Пять разных боевых паттернов: разлом, ледяной залп, тёмные печати,
        // драконий конус и многоступенчатая волна Бездны.
        switch (eventChapter)
        {
            case 0: // Палач разлома: три расходящиеся ударные линии
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 dir = Quaternion.Euler(0, i * 18f, 0) * transform.forward;
                    EventBossVisual.GroundRift(transform.position + dir * 2.2f, dir, c, 7.5f);
                }
                if (dist < 8.5f && Vector3.Dot(transform.forward, (target-transform.position).normalized) > .35f) player.Hurt(extra);
                break;
            case 1: // Королева инея: три ледяных копья по вееру
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 dir = Quaternion.Euler(0, i * 13f, 0) * transform.forward;
                    EventBossVisual.Projectile(target - dir * 8f + Vector3.up * .25f, dir, c, 8f);
                }
                if (dist < 9.5f) player.Hurt(extra);
                break;
            case 2: // Архонт: последовательность трёх теневых печатей
                EventBossVisual.VoidSigil(target, c, 3);
                if (dist < 6.5f) player.Hurt(extra);
                break;
            case 3: // Пепельный дракон: широкий огненный конус
                EventBossVisual.FlameCone(transform.position + Vector3.up * 1.4f, transform.forward, c, 9f);
                if (dist < 9f && Vector3.Dot(transform.forward, (target-transform.position).normalized) > .15f) player.Hurt(extra * 2);
                break;
            default: // Страж затвора: две концентрические волны
                EventBossVisual.VoidSigil(transform.position, c, 2);
                if (dist < 5.5f || (dist > 7f && dist < 10f)) player.Hurt(extra);
                break;
        }
        if (visualAnimator) visualAnimator.PlaySpecial();
        Sfx.Play(Sfx.MagicBurst ? Sfx.MagicBurst : Sfx.Magic);
    }

    static Color FactionColor(int type)
    {
        Color[] colors = {
            new Color(.25f,1f,.42f), new Color(.25f,.72f,1f), new Color(.55f,.9f,1f),
            new Color(1f,.20f,.12f), new Color(.72f,.42f,1f), new Color(1f,.58f,.18f),
            new Color(.95f,.25f,.08f)
        };
        return colors[Mathf.Clamp(type,0,6)];
    }

    public void Hit(int dmg)
    {
        if (hp <= 0) return;
        hp -= dmg;
        if (eventPhases) eventPhases.OnDamaged(hp, maxHp);
        hitFlash = .2f;
        if (visualAnimator) visualAnimator.PlayHit();
        Vector3 top = transform.position + Vector3.up * 1.8f * baseScale.y;
        FloatText.Show(top, dmg.ToString(), Color.yellow);
        Spark.Impact(transform.position + Vector3.up * .9f, FactionColor(archetype), boss ? 22 : 12);
        Sfx.Play(boss && Sfx.HeavyImpact ? Sfx.HeavyImpact : Sfx.Hit);
        if (hp > 0) return;
        if (warningRing) Destroy(warningRing.gameObject);
        Game.I.Killed(this);
        Destroy(gameObject);
    }
    void OnDestroy() { if (warningRing) Destroy(warningRing.gameObject); }
}
