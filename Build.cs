using UnityEngine;

public static class Build
{
    public static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color, bool collider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        if (!collider)
        {
            // Сразу выключаем коллайдер, а компонент удаляем безопасно в конце кадра.
            // DestroyImmediate во время игры вызывал Unity errors и мог спамить их сотнями.
            var generatedCollider = go.GetComponent<Collider>();
            if (generatedCollider)
            {
                generatedCollider.enabled = false;
                Object.Destroy(generatedCollider);
            }
        }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }

    // Stage 11: отдельные OBJ-модели фракций из Resources/Monsters.
    public static void Monster(Transform root, Color body, bool boss)
    {
        Monster(root, body, boss, 0);
    }

    public static void Monster(Transform root, Color body, bool boss, int type)
    {
        string[] names = { "Goblin", "Orc", "IceElf", "Demon", "Undead", "Beast", "Dragon" };
        int index = Mathf.Clamp(type, 0, names.Length - 1);
        GameObject model = Resources.Load<GameObject>("Monsters/" + names[index]);
        if (model != null)
        {
            GameObject visual = Object.Instantiate(model, root);
            visual.name = names[index] + (boss ? "_Boss" : "");
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * (boss ? 1.45f : 1f);
            // Stage 12: real faction-specific 2K surface maps with world-space triplanar projection.
            Shader factionShader = Resources.Load<Shader>("Monsters/MonsterTriplanar");
            Texture2D albedo = Resources.Load<Texture2D>("Monsters/Textures/" + names[index] + "_Albedo");
            Texture2D normal = Resources.Load<Texture2D>("Monsters/Textures/" + names[index] + "_Normal");
            Material factionMaterial = null;
            if (factionShader != null && albedo != null)
            {
                factionMaterial = new Material(factionShader);
                factionMaterial.name = names[index] + "_2K_PBR_Surface";
                factionMaterial.SetTexture("_MainTex", albedo);
                if (normal != null) factionMaterial.SetTexture("_BumpMap", normal);
                factionMaterial.SetColor("_Tint", Color.Lerp(body, Color.white, .12f));
                factionMaterial.SetFloat("_Tiling", 1.8f);
            }
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>())
            {
                if (factionMaterial != null) renderer.sharedMaterial = factionMaterial;
                else foreach (Material material in renderer.materials) material.color = Color.Lerp(body, Color.white, .10f);
            }
            return;
        }
        // Fallback оставлен на случай, если Unity ещё не импортировала OBJ-ресурсы.
        Part(PrimitiveType.Capsule, root, new Vector3(0, .8f, 0), new Vector3(.65f, .8f, .55f), body);
        Part(PrimitiveType.Sphere, root, new Vector3(0, 1.85f, 0), Vector3.one * .65f, body);
    }

}
