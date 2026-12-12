using UnityEngine;

// Большой портал этажа. Он виден сразу, но активируется после победы над всеми врагами.
public class Portal : MonoBehaviour
{
    public bool bossGate;
    public bool IsUnlocked { get; private set; }

    Transform ring, core, artFrame;
    Light portalLight;
    TextMesh labelText;
    Material coreMaterial;
    Color coreTint;
    float pulse, swirl;
    bool used;

    public void Init(bool isBossGate)
    {
        bossGate = isBossGate;
        Color blue = new Color(.015f, .20f, .95f);
        Color glow = bossGate ? new Color(1f, .055f, .09f) : blue;

        // Массивная каменная арка с отдельными светящимися рунами.
        ring = new GameObject("Portal_Ancient_Obsidian_Arch").transform;
        ring.SetParent(transform, false);
        for (int i = 0; i < 24; i++)
        {
            float a = i * Mathf.PI * 2f / 24f;
            Vector3 p = new Vector3(Mathf.Sin(a) * 1.72f, 2.45f + Mathf.Cos(a) * 2.15f, 0.02f);
            Color stone = Color.Lerp(new Color(.055f,.075f,.13f), new Color(.20f,.25f,.36f), (i % 4) * .08f);
            var block = Build.Part(PrimitiveType.Sphere, ring, p,
                new Vector3(.43f,.58f,.34f), stone);
            block.transform.localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg);
            var mr = block.GetComponent<Renderer>();
            if (mr.material.HasProperty("_Metallic")) mr.material.SetFloat("_Metallic", .72f);
            if (mr.material.HasProperty("_Smoothness")) mr.material.SetFloat("_Smoothness", .55f);

            // Световые руны чередуют белый и насыщенный синий оттенок.
            if (i % 2 == 0)
            {
                var rune = Build.Part(PrimitiveType.Cube, ring,
                    p + new Vector3(0, 0, -.19f), new Vector3(.075f,.22f,.035f),
                    i % 4 == 0 ? Color.white : glow);
                rune.transform.localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg);
                Emit(rune.GetComponent<Renderer>(), i % 4 == 0 ? Color.white * 1.6f : glow * 2.8f);
            }
        }

        // Высокодетализированное изображение портала 2160 x 3240.
        var plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
        plane.name = "Portal_2160_HighDetail_Vortex";
        plane.transform.SetParent(transform, false);
        plane.transform.localPosition = new Vector3(0, 2.45f, .12f);
        // Quad обращён лицевой стороной к игроку, который подходит со стороны предыдущего зала.
        // Поворот на 180 градусов разворачивал портал от камеры — оставляем исходную ориентацию.
        plane.transform.localRotation = Quaternion.identity;
        plane.transform.localScale = new Vector3(3.12f, 4.72f, 1f);
        Destroy(plane.GetComponent<Collider>());
        Texture2D texture = Resources.Load<Texture2D>(bossGate ? "Art/portal_red" : "Art/portal_blue");
        if (texture)
        {
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 16;
        }
        Shader shader = Shader.Find("Unlit/Texture");
        if (!shader) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Sprites/Default");
        var mat = new Material(shader);
        mat.mainTexture = texture;
        coreTint = bossGate ? new Color(1f, .34f, .30f, 1f) : new Color(.78f, .91f, 1f, 1f);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", coreTint);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", coreTint);
        plane.GetComponent<Renderer>().material = mat;
        coreMaterial = mat;
        core = plane.transform;

        // Внешний энергетический обод.
        var halo = Build.Part(PrimitiveType.Cylinder, transform,
            new Vector3(0, 2.45f, .28f), new Vector3(3.8f,.10f,.10f), glow);
        halo.name = "Portal_Energy_Base";
        halo.transform.rotation = Quaternion.Euler(90, 0, 0);
        Emit(halo.GetComponent<Renderer>(), glow * 2.4f);

        var trigger = gameObject.AddComponent<CapsuleCollider>();
        trigger.isTrigger = true;
        trigger.direction = 1;
        trigger.radius = 1.65f;
        trigger.height = 4.7f;
        trigger.center = new Vector3(0, 2.35f, 0);
        var rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var lightGo = new GameObject("Portal_Colored_Bounce_Light");
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = new Vector3(0, 2.4f, -.55f);
        portalLight = lightGo.AddComponent<Light>();
        portalLight.type = LightType.Point;
        portalLight.color = glow;
        portalLight.range = 15f;
        portalLight.intensity = bossGate ? 4.8f : 5.8f;

        // Многоуровневые частицы вокруг портала.
        for (int i = 0; i < 72; i++)
        {
            float a = Random.value * Mathf.PI * 2f;
            float radius = Random.Range(1.8f, 2.65f);
            float y = Random.Range(.15f, 4.75f);
            Color moteColor = i % 7 == 0 ? Color.white : (i % 5 == 0 ? new Color(.025f,.045f,.18f) : glow);
            var mote = Build.Part(PrimitiveType.Sphere, transform,
                new Vector3(Mathf.Cos(a)*radius, y, Random.Range(-.28f,.12f)),
                Vector3.one * Random.Range(.025f,.075f), moteColor);
            Emit(mote.GetComponent<Renderer>(), moteColor * (moteColor == Color.white ? 1.8f : 2.4f));
            mote.AddComponent<PortalMote>().Init(a, radius, y, Random.Range(.45f,1.8f));
        }

        var label = new GameObject("Portal_Status_Label");
        label.transform.SetParent(transform, false);
        label.transform.localPosition = new Vector3(0, 5.15f, 0);
        labelText = label.AddComponent<TextMesh>();
        labelText.fontSize = 54;
        labelText.characterSize = .075f;
        labelText.anchor = TextAnchor.MiddleCenter;
        labelText.alignment = TextAlignment.Center;
        labelText.color = Color.white;
        SetUnlocked(false);
    }

    public void SetUnlocked(bool value)
    {
        IsUnlocked = value;
        if (labelText) labelText.text = value
            ? (bossGate ? "КРАСНЫЙ ПОРТАЛ • БОСС" : "СИНИЙ ПОРТАЛ • СЛЕДУЮЩИЙ ЭТАЖ")
            : "ПОБЕДИ ВСЕХ ВРАГОВ";
        if (portalLight) portalLight.intensity = value ? 6.5f : 2.8f;
    }

    static void Emit(Renderer r, Color c)
    {
        if (!r) return;
        var m = r.material;
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c);
        }
    }

    void Update()
    {
        pulse += Time.deltaTime;
        swirl += Time.deltaTime;
        if (ring) ring.localScale = Vector3.one * (1f + Mathf.Sin(pulse * 1.8f) * .012f);
        // Мягкая анимация самой поверхности: оттенок и яркость непрерывно меняются,
        // сохраняя синий/красный основной цвет, а изображение слегка вращается вокруг своей оси.
        if (core) core.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(swirl * .65f) * 1.15f);
        if (coreMaterial)
        {
            float wave = (Mathf.Sin(swirl * 1.15f) + 1f) * .5f;
            Color accent = bossGate ? new Color(1f, .12f, .20f) : new Color(.20f, .72f, 1f);
            Color white = new Color(1f, 1f, 1f, 1f);
            Color tint = Color.Lerp(coreTint, white, wave * .12f);
            tint = Color.Lerp(tint, accent, (1f - wave) * .055f);
            if (coreMaterial.HasProperty("_Color")) coreMaterial.SetColor("_Color", tint);
            if (coreMaterial.HasProperty("_BaseColor")) coreMaterial.SetColor("_BaseColor", tint);
        }
        if (portalLight)
        {
            float wave = (Mathf.Sin(swirl * 1.7f) + 1f) * .5f;
            portalLight.color = bossGate
                ? Color.Lerp(new Color(1f, .035f, .045f), new Color(1f, .32f, .16f), wave)
                : Color.Lerp(new Color(.015f, .20f, .95f), new Color(.18f, .78f, 1f), wave);
            portalLight.intensity = (IsUnlocked ? 5.8f : 2.4f) + Mathf.Sin(pulse * 2.6f) * .55f;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (used || !IsUnlocked || !other.GetComponent<Player>()) return;
        used = true;
        var trigger = GetComponent<Collider>();
        if (trigger) trigger.enabled = false;
        if (Game.I.IsInEventDungeon) Game.I.LeaveEventDungeon();
        else if (Game.I.IsInGate) Game.I.LeaveGate();
        else Game.I.EnterNextFloor();
    }
}

public class PortalMote : MonoBehaviour
{
    float angle, radius, height, speed, time;
    public void Init(float a, float r, float h, float s)
    { angle = a; radius = r; height = h; speed = s; }
    void Update()
    {
        time += Time.deltaTime;
        angle += Time.deltaTime * (speed / Mathf.Max(.5f, radius));
        transform.localPosition = new Vector3(Mathf.Cos(angle)*radius,
            height + Mathf.Sin(time*2.1f)*.16f, Mathf.Sin(angle)*.18f);
    }
}
