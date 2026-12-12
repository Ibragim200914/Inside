using System;
using UnityEngine;

// Загрузка настоящих отдельных OBJ-моделей окружения из Resources/World/Models.
// Для каждого объекта создаётся MeshCollider; модели остаются полноценной геометрией.
public static class WorldModelFactory
{
    static GameObject Load(string key, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale, bool collider)
    {
        GameObject prefab = Resources.Load<GameObject>("World/Models/" + key);
        if (prefab == null) return null;
        GameObject go = UnityEngine.Object.Instantiate(prefab, parent);
        go.name = key;
        go.transform.localPosition = position;
        go.transform.localRotation = rotation;
        go.transform.localScale = scale;
        ApplyPbr(go, key.StartsWith("Tree_") ? (key.Contains("Canopy") ? "Foliage" : "Bark") : key.StartsWith("Rock_") ? "Rock" : "Architecture");
        if (collider)
        {
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh) continue;
                MeshCollider mc = mf.GetComponent<MeshCollider>();
                if (!mc) mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
            }
        }
        return go;
    }

    static void ApplyPbr(GameObject go, string materialKey)
    {
        var shader = Shader.Find("Standard");
        var mat = new Material(shader);
        Texture2D albedo = Resources.Load<Texture2D>("World/Textures/" + materialKey + "_Albedo_4K");
        Texture2D normal = Resources.Load<Texture2D>("World/Textures/" + materialKey + "_Normal_4K");
        if (albedo) mat.mainTexture = albedo;
        if (normal) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
        mat.SetFloat("_Glossiness", materialKey == "Rock" ? .12f : .24f);
        foreach (var renderer in go.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = mat;
    }

    public static bool Tree(Transform parent, Vector3 pos, System.Random random, bool snowy)
    {
        string[] types = snowy ? new[] {"Tree_Pine", "Tree_Birch"} : new[] {"Tree_Oak", "Tree_Birch", "Tree_Shadow", "Tree_Pine"};
        string key = types[random.Next(types.Length)];
        float s = .62f + (float)random.NextDouble() * .48f;
        var root = new GameObject("Детализированное_дерево_" + key);
        root.transform.SetParent(parent, false); root.transform.localPosition = pos;
        root.transform.localRotation = Quaternion.Euler(0, (float)random.NextDouble()*360f, 0); root.transform.localScale = Vector3.one*s;
        var trunk = Load(key + "_Trunk", root.transform, Vector3.zero, Quaternion.identity, Vector3.one, true);
        var canopy = Load(key + "_Canopy", root.transform, Vector3.zero, Quaternion.identity, Vector3.one, false);
        if (canopy) canopy.AddComponent<WorldWindAnimator>();
        if (!trunk || !canopy) { UnityEngine.Object.Destroy(root); return false; }
        return true;
    }

    public static bool Rock(Transform parent, Vector3 pos, System.Random random, Color tint)
    {
        string[] types = {"Rock_Rugged", "Rock_Tall", "Rock_Boulder"};
        string key = types[random.Next(types.Length)];
        float s = .45f + (float)random.NextDouble()*.8f;
        var go = Load(key, parent, pos, Quaternion.Euler((float)random.NextDouble()*18f,(float)random.NextDouble()*360f,(float)random.NextDouble()*18f), Vector3.one*s, true);
        if (go) go.name = "Детализированная_скала_" + key;
        return go != null;
    }

    public static bool Mountain(Transform parent, Vector3 pos, System.Random random)
    {
        string key = "Mountain_Ridge_" + (random.Next(1,5));
        float scale = .8f + (float)random.NextDouble()*.7f;
        return Load(key,parent,pos,Quaternion.Euler(0,(float)random.NextDouble()*360f,0),Vector3.one*scale,true) != null;
    }
    public static bool Bridge(Transform parent, Vector3 pos, bool wide, float yaw=0)
    { return Load(wide ? "Bridge_Stone_2" : "Bridge_Stone_1",parent,pos,Quaternion.Euler(0,yaw,0),Vector3.one,true) != null; }
    public static bool Road(Transform parent, Vector3 pos, string kind, float yaw=0)
    { return Load("Road_"+kind,parent,pos,Quaternion.Euler(0,yaw,0),Vector3.one,true) != null; }
    public static bool Interior(Transform parent, Vector3 pos, string kind, float scale=1)
    { return Load("Interior_"+kind,parent,pos,Quaternion.identity,Vector3.one*scale,true) != null; }

    public static bool Building(Transform parent, Vector3 pos, string type, float scale, float yaw=0)
    {
        string key = type == "house" ? "Building_House" : type == "tower" ? "Building_Watchtower" : "Building_CityBlock";
        var go = Load(key, parent, pos, Quaternion.Euler(0,yaw,0), Vector3.one*scale, true);
        if (go) go.name = "Архитектура_" + key;
        return go != null;
    }
}
