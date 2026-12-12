using UnityEngine;

// Небольшой самостоятельный VFX-контроллер для магических навыков игрока.
public class MagicSkillVFX : MonoBehaviour
{
    Transform ringA, ringB, core;
    Light glow;
    float life = 1.15f, age;
    Color tint;

    public static void Play(Vector3 position, Color color, int skill, float radius)
    {
        var go = new GameObject("VFX_MagicSkill_" + skill);
        go.transform.position = position;
        var fx = go.AddComponent<MagicSkillVFX>();
        fx.BuildVisuals(color, skill, radius);
    }

    void BuildVisuals(Color color, int skill, float radius)
    {
        tint = color;
        ringA = Build.Part(PrimitiveType.Cylinder, transform, new Vector3(0,.045f,0), new Vector3(.35f,.018f,.35f), color).transform;
        ringB = Build.Part(PrimitiveType.Cylinder, transform, new Vector3(0,.06f,0), new Vector3(.2f,.012f,.2f), Color.Lerp(color,Color.white,.45f)).transform;
        core = Build.Part(PrimitiveType.Sphere, transform, Vector3.up*(skill==3?1.8f:1.05f), Vector3.one*(skill==3?.7f:.34f), color).transform;
        glow = gameObject.AddComponent<Light>();
        glow.type = LightType.Point; glow.color = color; glow.range = radius*1.7f; glow.intensity = skill==3?5f:3.2f;
        for (int i=0;i<Mathf.Clamp(10+skill*5,10,26);i++)
        {
            float a = i*Mathf.PI*2f/Mathf.Clamp(10+skill*5,10,26);
            Vector3 p = new Vector3(Mathf.Cos(a), .15f+Random.value*.45f, Mathf.Sin(a))*Random.Range(.25f,.7f);
            var shard = Build.Part(PrimitiveType.Sphere, transform, p, Vector3.one*Random.Range(.035f,.09f), Color.Lerp(color,Color.white,Random.value*.5f));
            shard.transform.localScale = new Vector3(.045f,.12f,.045f);
        }
        Spark.Burst(transform.position+Vector3.up*.6f, color, 38+skill*12);
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age/life);
        float smooth = 1f-Mathf.Pow(1f-t,2f);
        if (ringA) { ringA.localScale = new Vector3(.35f+smooth*7f,.018f,.35f+smooth*7f); ringA.Rotate(0,95f*Time.deltaTime,0); }
        if (ringB) { ringB.localScale = new Vector3(.2f+smooth*5.4f,.012f,.2f+smooth*5.4f); ringB.Rotate(0,-145f*Time.deltaTime,0); }
        if (core) { core.localScale = Vector3.one*(.34f+Mathf.Sin(t*Mathf.PI)*.9f); core.Rotate(0,180f*Time.deltaTime,0); }
        if (glow) glow.intensity = Mathf.Lerp(3.2f,0,t);
        if (age>=life) Destroy(gameObject);
    }
}
