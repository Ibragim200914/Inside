using UnityEngine;

// Всплывающий урон и искры
public class FloatText : MonoBehaviour
{
    public string text; public Color color; float life = .8f;

    public static void Show(Vector3 pos, string text, Color color)
    {
        if (Save.Get("numbers", 1) < .5f) return;
        var f = new GameObject("Text").AddComponent<FloatText>();
        f.transform.position = pos; f.text = text; f.color = color;
    }

    void Update()
    {
        transform.position += Vector3.up * Time.deltaTime;
        life -= Time.deltaTime;
        if (life <= 0) Destroy(gameObject);
    }

    void OnGUI()
    {
        var cam = Camera.main;
        if (!cam || !Game.I.Playing) return;
        Vector3 p = cam.WorldToScreenPoint(transform.position);
        if (p.z <= 0) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = color;
        GUI.Label(new Rect(p.x - 80, Screen.height - p.y - 25, 160, 50), text, style);
    }
}

public class Spark : MonoBehaviour
{
    Vector3 velocity; float life = .5f;

    // Stage 13: layered hit feedback: particles, expanding ring and short-lived flash.
    public static void Impact(Vector3 pos, Color color, int count)
    {
        Burst(pos, color, count);
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Hit_Impact_Ring";
        ring.transform.position = pos;
        ring.transform.localScale = new Vector3(.18f,.018f,.18f);
        var col = ring.GetComponent<Collider>(); if (col) Destroy(col);
        var renderer = ring.GetComponent<Renderer>();
        renderer.material.color = color;
        ring.AddComponent<ImpactRing>();
        var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "Hit_Impact_Flash";
        flash.transform.position = pos;
        flash.transform.localScale = Vector3.one*.16f;
        var fc = flash.GetComponent<Collider>(); if (fc) Destroy(fc);
        flash.GetComponent<Renderer>().material.color = Color.Lerp(color,Color.white,.65f);
        flash.AddComponent<ImpactFlash>();
    }

    public static void Burst(Vector3 pos, Color color, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var go = Build.Part(PrimitiveType.Cube, null, pos, Vector3.one * .09f, color);
            go.AddComponent<Spark>().velocity = Random.onUnitSphere * Random.Range(2f, 6f);
        }
    }

    void Update()
    {
        velocity += Vector3.down * 9f * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        transform.localScale *= 1f - Time.deltaTime * 3f;
        life -= Time.deltaTime;
        if (life <= 0) Destroy(gameObject);
    }
}


public sealed class ImpactRing : MonoBehaviour
{
    float age;
    void Update()
    {
        age += Time.deltaTime;
        float k = Mathf.Clamp01(age/.28f);
        transform.localScale = new Vector3(.18f+k*1.35f,.018f,.18f+k*1.35f);
        var r=GetComponent<Renderer>(); if(r) { var c=r.material.color; c.a=1f-k; r.material.color=c; }
        if(age>=.28f) Destroy(gameObject);
    }
}

public sealed class ImpactFlash : MonoBehaviour
{
    float age;
    void Update()
    {
        age += Time.deltaTime;
        float scale=.16f+age*1.1f;
        transform.localScale=Vector3.one*scale;
        var r=GetComponent<Renderer>(); if(r) { var c=r.material.color; c.a=1f-age/.16f; r.material.color=c; }
        if(age>=.16f) Destroy(gameObject);
    }
}
