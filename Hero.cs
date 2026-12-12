using UnityEngine;

// Тело героя для вида от третьего лица, анимации написаны кодом
public class Hero : MonoBehaviour
{
    Transform armL, armR, legL, legR, torso;
    float walk;

    public void Init(int skin, Color blade)
    {
        Color cloth = Data.Outfit[skin], hair = Data.Hair[skin], face = new Color(1f, .86f, .78f);
        bool tank = skin >= 6;
        transform.localScale = tank ? Vector3.one * 1.16f : Vector3.one;
        torso = new GameObject("Torso").transform;
        torso.SetParent(transform, false);

        Build.Part(PrimitiveType.Capsule, torso, new Vector3(0, 1.05f, 0), new Vector3(.45f, .35f, .32f), cloth);
        // Многослойная броня, наплечники, пояс и светящееся ядро — силуэт каждого героя выглядит богаче.
        Color armor = Color.Lerp(cloth, Color.black, .28f);
        Color accent = blade;
        Build.Part(PrimitiveType.Sphere, torso, new Vector3(0, 1.13f, .19f), new Vector3(.39f,.32f,.16f), armor);
        Build.Part(PrimitiveType.Cube, torso, new Vector3(0,.82f,.17f), new Vector3(.48f,.12f,.34f), new Color(.22f,.17f,.13f));
        Build.Part(PrimitiveType.Sphere, torso, new Vector3(0,1.12f,.285f), new Vector3(.11f,.11f,.055f), accent);
        Build.Part(PrimitiveType.Sphere, torso, new Vector3(-.34f,1.34f,0), new Vector3(.28f,.22f,.30f), armor);
        Build.Part(PrimitiveType.Sphere, torso, new Vector3(.34f,1.34f,0), new Vector3(.28f,.22f,.30f), armor);
        Build.Part(PrimitiveType.Cube, torso, new Vector3(0,.63f,-.19f), new Vector3(.42f,.75f,.08f), cloth * .72f);
        Build.Part(PrimitiveType.Sphere, torso, new Vector3(0,.84f,.25f), new Vector3(.15f,.12f,.06f), accent);
        Build.Part(PrimitiveType.Sphere, torso, new Vector3(0, 1.62f, 0), Vector3.one * .52f, face);
        Build.Part(PrimitiveType.Sphere, torso, new Vector3(0, 1.72f, -.05f), new Vector3(.6f, .48f, .58f), hair);
        // У каждого выбранного скина есть собственный силуэтный элемент, а не только смена цвета.
        if (skin == 1) // Алая Луна: рога и красная диадема
        {
            for(int side=-1;side<=1;side+=2) { var horn=Build.Part(PrimitiveType.Capsule,torso,new Vector3(side*.27f,2.00f,-.02f),new Vector3(.12f,.34f,.12f),new Color(.72f,.06f,.12f)); horn.transform.localRotation=Quaternion.Euler(0,0,-side*38f); }
            Build.Part(PrimitiveType.Cube,torso,new Vector3(0,1.98f,.12f),new Vector3(.32f,.06f,.12f),new Color(.95f,.16f,.22f));
        }
        else if (skin == 2) // Сакура: розовые заколки и лепестковые наплечники
        {
            for(int side=-1;side<=1;side+=2) { Build.Part(PrimitiveType.Sphere,torso,new Vector3(side*.31f,1.82f,.02f),new Vector3(.17f,.09f,.12f),new Color(1f,.45f,.72f)); Build.Part(PrimitiveType.Sphere,torso,new Vector3(side*.43f,1.34f,.12f),new Vector3(.20f,.11f,.22f),new Color(1f,.55f,.78f)); }
        }
        else if (skin == 3) // Ледяной наследник: кристальные короны
        {
            for(int side=-1;side<=1;side+=2) { var shard=Build.Part(PrimitiveType.Cube,torso,new Vector3(side*.23f,2.00f,-.03f),new Vector3(.13f,.34f,.13f),new Color(.55f,.88f,1f)); shard.transform.localRotation=Quaternion.Euler(0,0,side*18f); }
        }
        else if (skin == 4) // Теневой ниндзя: маска и тёмные рога
        {
            Build.Part(PrimitiveType.Cube,torso,new Vector3(0,1.48f,.25f),new Vector3(.40f,.17f,.10f),new Color(.055f,.045f,.09f));
            for(int side=-1;side<=1;side+=2) { var spike=Build.Part(PrimitiveType.Capsule,torso,new Vector3(side*.28f,1.98f,-.02f),new Vector3(.10f,.32f,.10f),new Color(.12f,.08f,.20f)); spike.transform.localRotation=Quaternion.Euler(0,0,-side*32f); }
        }
        else if (skin == 5) // Лесной страж: листья на плечах и зелёная диадема
        {
            for(int side=-1;side<=1;side+=2) { var leaf=Build.Part(PrimitiveType.Capsule,torso,new Vector3(side*.42f,1.42f,.04f),new Vector3(.12f,.34f,.08f),new Color(.18f,.72f,.28f)); leaf.transform.localRotation=Quaternion.Euler(0,0,-side*48f); }
            Build.Part(PrimitiveType.Cube,torso,new Vector3(0,1.98f,.02f),new Vector3(.34f,.06f,.10f),new Color(.25f,.75f,.30f));
        }
        else if (skin >= 6) // Тяжёлые танковые комплекты: массивные пластины, щит и шлем
        {
            Color tankMetal = Color.Lerp(cloth, new Color(.72f,.78f,.86f), .38f);
            Build.Part(PrimitiveType.Cube, torso, new Vector3(0,1.22f,.31f), new Vector3(.58f,.48f,.20f), tankMetal);
            Build.Part(PrimitiveType.Cube, torso, new Vector3(0,.92f,.34f), new Vector3(.52f,.18f,.22f), armor);
            for (int side=-1; side<=1; side+=2)
            {
                var pauldron=Build.Part(PrimitiveType.Sphere,torso,new Vector3(side*.43f,1.42f,.02f),new Vector3(.42f,.34f,.42f),tankMetal);
                var rim=Build.Part(PrimitiveType.Cube,torso,new Vector3(side*.43f,1.27f,.20f),new Vector3(.34f,.09f,.25f),accent);
                var knee=Build.Part(PrimitiveType.Cube,torso,new Vector3(side*.17f,.42f,.15f),new Vector3(.23f,.25f,.22f),tankMetal);
            }
            Build.Part(PrimitiveType.Cube,torso,new Vector3(0,1.72f,.02f),new Vector3(.48f,.24f,.46f),tankMetal);
            Build.Part(PrimitiveType.Sphere,torso,new Vector3(0,1.16f,.44f),new Vector3(.17f,.17f,.08f),accent);
            var shield=Build.Part(PrimitiveType.Cube,torso,new Vector3(-.57f,.91f,.02f),new Vector3(.22f,.72f,.54f),armor);
            shield.transform.localRotation=Quaternion.Euler(0,0,-8f);
            Build.Part(PrimitiveType.Cube,torso,new Vector3(-.57f,.91f,.30f),new Vector3(.12f,.48f,.04f),accent);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Build.Part(PrimitiveType.Sphere, torso, new Vector3(.1f * s, 1.6f, .235f), new Vector3(.09f, .13f, .05f), new Color(.1f, .15f, .4f));
            Build.Part(PrimitiveType.Capsule, torso, new Vector3(.22f * s, 1.48f, -.12f), new Vector3(.14f, .25f, .14f), hair);
            var hairSpike = Build.Part(PrimitiveType.Capsule, torso, new Vector3(.22f*s,1.93f,-.02f), new Vector3(.12f,.34f,.12f), hair);
            hairSpike.transform.localRotation = Quaternion.Euler(0,0,-s*28f);
        }

        armL = Limb(new Vector3(-.31f, 1.3f, 0), cloth, face);
        armR = Limb(new Vector3(.31f, 1.3f, 0), cloth, face);
        legL = Limb(new Vector3(-.13f, .72f, 0), cloth * .6f, Color.black);
        legR = Limb(new Vector3(.13f, .72f, 0), cloth * .6f, Color.black);

        // Детализированный клинок персонажа: рукоять, гарда, лезвие и светящаяся кромка.
        Build.Part(PrimitiveType.Cylinder, armR, new Vector3(0, -.59f, .39f), new Vector3(.055f,.16f,.055f), new Color(.22f,.16f,.12f));
        Build.Part(PrimitiveType.Cube, armR, new Vector3(0, -.55f, .48f), new Vector3(.25f,.055f,.09f), Color.Lerp(blade, Color.white, .35f));
        var bladeMesh = Build.Part(PrimitiveType.Cube, armR, new Vector3(0, -.50f, .88f), new Vector3(.11f,.045f,.78f), blade);
        bladeMesh.transform.localRotation = Quaternion.Euler(0, 0, -4f);
        Build.Part(PrimitiveType.Cube, armR, new Vector3(.055f, -.50f, .88f), new Vector3(.018f,.052f,.72f), Color.Lerp(blade, Color.white, .65f));

        // Плащ и наплечные эмблемы — оттенки зависят от выбранного скина.
        var cape = Build.Part(PrimitiveType.Cube, torso, new Vector3(0,.82f,-.27f), new Vector3(.58f,.92f,.10f), Color.Lerp(cloth, Color.black,.38f));
        cape.transform.localRotation = Quaternion.Euler(8,0,0);
        Build.Part(PrimitiveType.Sphere, torso, new Vector3(-.34f,1.34f,.16f), new Vector3(.20f,.13f,.20f), accent);
        Build.Part(PrimitiveType.Sphere, torso, new Vector3(.34f,1.34f,.16f), new Vector3(.20f,.13f,.20f), accent);
        Build.Part(PrimitiveType.Cube, torso, new Vector3(0,1.03f,.30f), new Vector3(.20f,.25f,.055f), Color.Lerp(accent, Color.white,.28f));
        // Поясные пластины и сапоги добавляют читаемый силуэт в бою.
        for (int side=-1; side<=1; side+=2)
        {
            var hip = Build.Part(PrimitiveType.Cube, torso, new Vector3(side*.18f,.48f,.05f), new Vector3(.18f,.32f,.22f), armor);
            hip.transform.localRotation = Quaternion.Euler(0,0,side*10f);
        }
    }

    Transform Limb(Vector3 pos, Color c, Color end)
    {
        var pivot = new GameObject("Limb").transform;
        pivot.SetParent(transform, false);
        pivot.localPosition = pos;
        c.a = 1;
        Build.Part(PrimitiveType.Capsule, pivot, new Vector3(0, -.3f, 0), new Vector3(.16f, .32f, .16f), c);
        Build.Part(PrimitiveType.Sphere, pivot, new Vector3(0, -.62f, 0), Vector3.one * .15f, end);
        return pivot;
    }

    public void Animate(float speed, float swing, string weaponName)
    {
        walk += Time.deltaTime * (speed > .1f ? speed * 2f : 0);
        float step = speed > .1f ? Mathf.Sin(walk) * 40f : 0;
        legL.localRotation = Quaternion.Euler(step, 0, 0);
        legR.localRotation = Quaternion.Euler(-step, 0, 0);
        armL.localRotation = Quaternion.Euler(-step, 0, -6);
        float attack = Mathf.Sin(swing * Mathf.PI);
        float power = weaponName.Contains("топор") ? 125f : weaponName.Contains("Молот") ? 85f : 165f;
        float twist = weaponName.Contains("топор") ? 55f : weaponName.Contains("Молот") ? 20f : 38f;
        armR.localRotation = swing < 1 ? Quaternion.Euler(-power + swing * power, -attack * twist, weaponName.Contains("топор") ? -22f : 0f) : Quaternion.Euler(step * .5f, 0, 6);
        torso.localPosition = new Vector3(0, Mathf.Sin(Time.time * 2.5f) * .015f, 0);
        torso.localRotation = Quaternion.Euler(0, swing < 1 ? -attack * 20 : 0, Mathf.Sin(walk) * (speed > .1f ? 3f : 0f));
    }

    public void Show(bool visible)
    {
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
    }
}
