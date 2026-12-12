using UnityEngine;

// Световой след оружия: многослойная дуга с затуханием и искрами.
public class CombatSlashVFX : MonoBehaviour
{
    float age, duration=.24f;
    LineRenderer[] lines;
    Color tint;
    public static void Spawn(Transform owner, Color color, float reach, bool heavy)
    {
        var go = new GameObject("VFX_Weapon_Slash");
        go.transform.position = owner.position + Vector3.up*(heavy?1.05f:.95f);
        go.transform.rotation = owner.rotation;
        var fx=go.AddComponent<CombatSlashVFX>();
        fx.Build(color, reach, heavy);
    }
    void Build(Color color,float reach,bool heavy)
    {
        tint=color; int layers=heavy?3:2; lines=new LineRenderer[layers];
        for(int layer=0;layer<layers;layer++)
        {
            var child=new GameObject("Slash_Layer_"+layer); child.transform.SetParent(transform,false);
            var lr=child.AddComponent<LineRenderer>(); lines[layer]=lr;
            lr.useWorldSpace=false; lr.positionCount=25; lr.loop=false;
            lr.material=new Material(Shader.Find("Sprites/Default"));
            Color c=Color.Lerp(color,Color.white,layer*.28f);
            lr.startColor=c; lr.endColor=new Color(c.r,c.g,c.b,0);
            lr.startWidth=(heavy?.19f:.12f)*(1f-layer*.22f); lr.endWidth=.008f;
            float start=-125f+layer*7f, end=125f-layer*7f;
            for(int i=0;i<25;i++)
            {
                float a=Mathf.Lerp(start,end,i/24f)*Mathf.Deg2Rad;
                float r=reach*(1f-layer*.08f);
                lr.SetPosition(i,new Vector3(Mathf.Sin(a)*r,Mathf.Sin(i/24f*Mathf.PI)*.24f,Mathf.Cos(a)*r));
            }
        }
        Spark.Burst(transform.position+transform.forward*reach*.7f,tint,heavy?30:18);
        Destroy(gameObject,duration);
    }
    void Update()
    {
        age+=Time.deltaTime; float alpha=1f-Mathf.Clamp01(age/duration);
        if(lines!=null) foreach(var lr in lines) if(lr) { Color c=lr.startColor; c.a=alpha; lr.startColor=c; }
        transform.position+=Vector3.up*Time.deltaTime*.12f;
    }
}
