using UnityEngine;

public enum GateFaction { Goblin, Orc, IceElf, Demon, Undead, Beast, Dragon }
public enum DungeonVariant { Normal, DoubleDungeon, RedDungeon }

// Врата открытого мира: фракция и ранг закреплены seed-ом региона.
public class WorldGate : MonoBehaviour
{
    GateFaction faction;
    int rank, seed;
    DungeonVariant variant = DungeonVariant.Normal;
    Transform portal;
    Light gateLight;
    float pulse;
    bool used;

    public void Initialize(GateFaction type, int gateRank, int gateSeed)
    { Initialize(type,gateRank,gateSeed,DungeonVariant.Normal); }

    public void Initialize(GateFaction type, int gateRank, int gateSeed, DungeonVariant kind)
    {
        faction = type; rank = Mathf.Clamp(gateRank, 1, 6); seed = gateSeed; variant = kind;
        Color c = kind == DungeonVariant.RedDungeon ? new Color(1f,.055f,.075f) : kind == DungeonVariant.DoubleDungeon ? new Color(.72f,.28f,1f) : GateColor(type);
        var ring = new GameObject("Кольцо_Врат").transform;
        ring.SetParent(transform, false);
        for (int i = 0; i < 20; i++)
        {
            float a = i * Mathf.PI * 2f / 20f;
            var part = Build.Part(PrimitiveType.Sphere, ring,
                new Vector3(Mathf.Sin(a) * 2.25f, 4f + Mathf.Cos(a) * 3.25f, 0),
                new Vector3(.38f,.55f,.32f), Color.Lerp(new Color(.07f,.09f,.15f), c, .24f));
            part.transform.localRotation = Quaternion.Euler(0,0,-a * Mathf.Rad2Deg);
        }
        var plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
        plane.name = "Энергетическая_поверхность";
        plane.transform.SetParent(transform, false);
        plane.transform.localPosition = new Vector3(0,4f,.12f);
        plane.transform.localScale = new Vector3(3.9f,5.9f,1f);
        Destroy(plane.GetComponent<Collider>());
        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = new Color(c.r,c.g,c.b,.72f);
        plane.GetComponent<Renderer>().material = mat;
        portal = plane.transform;
        var lightGo = new GameObject("Свечение_Врат");
        lightGo.transform.SetParent(transform,false); lightGo.transform.localPosition = new Vector3(0,4f,-1.2f);
        gateLight = lightGo.AddComponent<Light>(); gateLight.type = LightType.Point; gateLight.color = c; gateLight.range = 20f; gateLight.intensity = 3.2f;
        var label = new GameObject("Ранг_и_фракция"); label.transform.SetParent(transform,false); label.transform.localPosition = new Vector3(0,8.2f,-.2f);
        var tm = label.AddComponent<TextMesh>(); tm.text = (variant == DungeonVariant.RedDungeon ? "КРАСНЫЕ ВРАТА · " : variant == DungeonVariant.DoubleDungeon ? "ДВОЙНОЕ ПОДЗЕМЕЛЬЕ · " : "ПОДЗЕМЕЛЬЕ · ") + RankName(rank) + " · " + FactionName(faction); tm.fontSize = 42; tm.characterSize = .12f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c;
        var box = gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(9f,9f,3f); box.center = new Vector3(0,4.2f,0);
        var rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
    }

    static string RankName(int r) => r <= 1 ? "E" : r == 2 ? "D" : r == 3 ? "C" : r == 4 ? "B" : r == 5 ? "A" : "S";
    static string FactionName(GateFaction f) => f == GateFaction.Goblin ? "ГОБЛИНЫ" : f == GateFaction.Orc ? "ОРКИ" : f == GateFaction.IceElf ? "ЛЕДЯНЫЕ ЭЛЬФЫ" : f == GateFaction.Demon ? "ДЕМОНЫ" : f == GateFaction.Undead ? "НЕЖИТЬ" : f == GateFaction.Beast ? "ЗВЕРИ" : "ДРАКОНЫ";
    static Color GateColor(GateFaction f) => f == GateFaction.Orc ? new Color(.25f,1f,.42f) : f == GateFaction.IceElf ? new Color(.25f,.8f,1f) : f == GateFaction.Demon ? new Color(1f,.2f,.18f) : f == GateFaction.Undead ? new Color(.7f,.4f,1f) : f == GateFaction.Beast ? new Color(1f,.62f,.2f) : f == GateFaction.Dragon ? new Color(1f,.3f,.08f) : new Color(.45f,.9f,.55f);

    void Update()
    {
        pulse += Time.deltaTime;
        if (portal) portal.localScale = new Vector3(1f + Mathf.Sin(pulse*2f)*.025f,1f + Mathf.Sin(pulse*2f)*.025f,1f);
        if (gateLight) gateLight.intensity = 2.8f + Mathf.Sin(pulse*2.4f)*.45f;
        if (used || !Game.I || !Game.I.Playing || !Game.I.player) return;
        Vector3 d = Game.I.player.transform.position - transform.position; d.y = 0;
        if (d.magnitude < 5f && Input.GetKeyDown(KeyCode.G)) { used = true; Game.I.EnterGate(faction,rank,seed,variant); }
    }
}
