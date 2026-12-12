using UnityEngine;

// Союзная тень, поднятая из побеждённого противника. Демоны намеренно запрещены.
public class ShadowAlly : MonoBehaviour
{
    Player owner;
    int faction;
    float attackTimer = 1.1f;
    float lifeTimer = 120f;
    float orbit;
    Transform visual;
    static readonly Color ShadowTint = new Color(.16f, .12f, .32f);

    public void Initialize(int factionType, Player player, int slot)
    {
        faction = Mathf.Clamp(factionType, 0, 6);
        if (faction == 3) faction = 4; // дополнительная страховка: демон никогда не появится
        owner = player;
        orbit = slot * 2.4f;
        visual = new GameObject("Визуальная_тень").transform;
        visual.SetParent(transform, false);
        Color factionColor = Color.Lerp(ShadowTint, FactionColor(faction), .38f);
        Build.Monster(visual, factionColor, false, faction);
        visual.localScale = Vector3.one * .78f;
        foreach (Renderer r in visual.GetComponentsInChildren<Renderer>())
        {
            Material m = r.material;
            m.color = new Color(factionColor.r, factionColor.g, factionColor.b, .88f);
            if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", factionColor * .65f); }
        }
        var aura = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        aura.name = "Круг_призыва_тени";
        aura.transform.SetParent(transform, false);
        aura.transform.localPosition = new Vector3(0, .04f, 0);
        aura.transform.localScale = new Vector3(.9f, .025f, .9f);
        Collider c = aura.GetComponent<Collider>(); if (c) Object.Destroy(c);
        aura.GetComponent<Renderer>().material.color = new Color(.25f,.18f,.65f,.7f);
    }

    void Update()
    {
        if (!owner || !Game.I || !Game.I.Playing) return;
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0) { Expire(); return; }
        Vector3 desired = owner.transform.position - owner.transform.forward * (1.5f + .35f * Mathf.Sin(Time.time * 1.8f + orbit))
            + owner.transform.right * Mathf.Sin(Time.time * .7f + orbit) * 1.7f;
        desired.y = owner.transform.position.y;
        Vector3 delta = desired - transform.position;
        if (delta.magnitude > .12f) transform.position += delta.normalized * Mathf.Min(delta.magnitude, 4.8f * Time.deltaTime);

        Enemy target = FindTarget();
        if (target)
        {
            Vector3 to = target.transform.position - transform.position; to.y = 0;
            if (to.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(to);
            if (to.magnitude < 2.6f)
            {
                attackTimer -= Time.deltaTime;
                if (attackTimer <= 0)
                {
                    attackTimer = 1.35f;
                    int baseDamage = Mathf.Max(8, Data.Weapons[Save.Weapon].damage / 2);
                    float armyMultiplier = owner ? owner.ShadowArmyPower / 300f : 1f;
                    target.Hit(Mathf.RoundToInt(baseDamage * armyMultiplier));
                    Spark.Impact(target.transform.position + Vector3.up, FactionColor(faction), 10);
                    Sfx.Play(Sfx.BladeWhoosh);
                }
            }
        }
        else attackTimer = Mathf.Max(0, attackTimer - Time.deltaTime);
    }

    Enemy FindTarget()
    {
        if (!Game.I.level) return null;
        Enemy best = null; float bestDistance = 13f;
        foreach (Enemy e in Game.I.level.GetComponentsInChildren<Enemy>())
        {
            float d = Vector3.Distance(transform.position, e.transform.position);
            if (d < bestDistance) { bestDistance = d; best = e; }
        }
        return best;
    }

    void Expire()
    {
        if (owner) owner.NotifyShadowExpired(this);
        Spark.Burst(transform.position + Vector3.up, new Color(.28f,.18f,.65f), 18);
        Destroy(gameObject);
    }

    void OnDestroy() { if (owner) owner.NotifyShadowExpired(this); }

    static Color FactionColor(int type)
    {
        Color[] colors = { new Color(.3f,1f,.45f), new Color(.25f,.65f,1f), new Color(.55f,.9f,1f), Color.red, new Color(.72f,.42f,1f), new Color(1f,.58f,.18f), new Color(.95f,.25f,.08f) };
        return colors[Mathf.Clamp(type, 0, 6)];
    }
}
