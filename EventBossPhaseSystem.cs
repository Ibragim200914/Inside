using UnityEngine;

// Три читаемые фазы сюжетного босса: базовая, ярость и финальная.
// Система подключается только к пяти сюжетным боссам и не меняет обычных врагов.
public class EventBossPhaseSystem : MonoBehaviour
{
    Enemy owner;
    int chapter, phase;
    float pulse;
    Renderer auraRenderer;
    Transform aura;
    TextMesh phaseLabel;
    Color accent;

    public float SpecialCooldown => phase >= 2 ? 2.45f : phase == 1 ? 3.7f : 5.4f;

    public void Initialize(Enemy enemy, int eventChapter)
    {
        owner = enemy;
        chapter = Mathf.Clamp(eventChapter, 0, 4);
        accent = EventBossVisual.ChapterColor(chapter);
        BuildPhaseIndicator();
    }

    void BuildPhaseIndicator()
    {
        aura = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
        aura.name = "Аура_сюжетного_босса";
        aura.SetParent(transform, false);
        aura.localPosition = new Vector3(0, .06f, 0);
        aura.localScale = new Vector3(3.1f, .025f, 3.1f);
        var col = aura.GetComponent<Collider>(); if (col) Destroy(col);
        var mat = new Material(Shader.Find("Standard"));
        mat.color = accent; mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", accent * .65f);
        auraRenderer = aura.GetComponent<Renderer>(); auraRenderer.material = mat;

        var label = new GameObject("Индикатор_фазы_босса");
        label.transform.SetParent(transform, false); label.transform.localPosition = Vector3.up * 4.65f;
        phaseLabel = label.AddComponent<TextMesh>();
        phaseLabel.text = "ФАЗА I · НАБЛЮДЕНИЕ"; phaseLabel.fontSize = 34; phaseLabel.characterSize = .075f;
        phaseLabel.anchor = TextAnchor.MiddleCenter; phaseLabel.alignment = TextAlignment.Center; phaseLabel.color = accent;
    }

    public void OnDamaged(int hp, int maxHp)
    {
        if (maxHp <= 0) return;
        float ratio = (float)hp / maxHp;
        int next = ratio <= .22f ? 2 : ratio <= .60f ? 1 : 0;
        if (next <= phase) return;
        phase = next;
        if (phase == 1)
        {
            owner.damage = Mathf.RoundToInt(owner.damage * 1.22f);
            owner.speed *= 1.12f;
            phaseLabel.text = "ФАЗА II · ПРОБУЖДЕНИЕ";
            Game.I?.Toast("Босс пробуждает скрытую силу!");
        }
        else
        {
            owner.damage = Mathf.RoundToInt(owner.damage * 1.30f);
            owner.speed *= 1.16f;
            phaseLabel.text = "ФАЗА III · ПОСЛЕДНИЙ РУБЕЖ";
            Game.I?.Toast("Босс вошёл в последнюю фазу! Берегись усиленных атак.");
        }
        if (auraRenderer)
        {
            Color c = Color.Lerp(accent, Color.white, phase * .18f);
            auraRenderer.material.color = c;
            auraRenderer.material.SetColor("_EmissionColor", c * (1.2f + phase * .8f));
        }
        pulse = 1.1f;
        if (owner) Spark.Burst(owner.transform.position + Vector3.up * 1.5f, accent, 34 + phase * 18);
    }

    void Update()
    {
        if (!owner) return;
        if (aura) { pulse = Mathf.MoveTowards(pulse, 0, Time.deltaTime); float s = 3.1f + Mathf.Sin(Time.time * 2.2f) * .12f + pulse * .55f; aura.localScale = new Vector3(s, .025f, s); }
        if (phaseLabel) phaseLabel.transform.rotation = Quaternion.LookRotation(phaseLabel.transform.position - (Camera.main ? Camera.main.transform.position : transform.position - Vector3.forward));
    }
}
