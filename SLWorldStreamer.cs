using System;
using System.Collections.Generic;
using UnityEngine;

// Полностью предварительно загружаемый открытый мир фиксированного размера.
// Высота рассчитывается в мировых координатах, поэтому границы чанков совпадают без швов.
public class SLWorldStreamer : MonoBehaviour
{
    const int ChunkSize = 64;
    const int Resolution = 96; // повышенная плотность сетки для более плавного рельефа
    const int MapRadius = 4; // фиксированная карта: 9 x 9 чанков = 576 x 576 м
    const int MapSize = MapRadius * 2 + 1;

    readonly Dictionary<Vector2Int, GameObject> chunks = new Dictionary<Vector2Int, GameObject>();
    Transform target;
    int seed;
    bool initialized;
    Material terrainMaterial;
    Material waterMaterial;
    readonly Dictionary<string, Material> biomeMaterials = new Dictionary<string, Material>();
    Material grassDetailMaterial;
    readonly Dictionary<string, Material> propMaterials = new Dictionary<string, Material>();
    PhysicMaterial worldPhysicsMaterial;
    float nextTimedGateAt;
    int timedGateIndex;

    public void Initialize(int worldSeed)
    {
        seed = worldSeed;
        initialized = true;

        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.20f, .25f, .34f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .0018f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.48f, .51f, .60f);
        RenderSettings.reflectionIntensity = .65f;
        if (Camera.main) Camera.main.backgroundColor = new Color(.20f, .25f, .34f);

        if (!FindAnyObjectByType<Light>())
        {
            var sun = new GameObject("SL_WorldSun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, .91f, .78f);
            sun.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
            sun.shadows = LightShadows.Soft;
        }

        terrainMaterial = new Material(Shader.Find("Standard"));
        terrainMaterial.color = Color.white;
        terrainMaterial.SetFloat("_Glossiness", .16f);
        terrainMaterial.SetFloat("_Metallic", .02f);
        terrainMaterial.mainTexture = CreateGroundTexture();
        terrainMaterial.mainTextureScale = new Vector2(5f, 5f);
        CreateBiomeMaterials();
        CreateWorldPropMaterials();
        worldPhysicsMaterial = new PhysicMaterial("World_Surface_Physics");
        worldPhysicsMaterial.dynamicFriction = .82f;
        worldPhysicsMaterial.staticFriction = .92f;
        worldPhysicsMaterial.bounciness = .02f;
        worldPhysicsMaterial.frictionCombine = PhysicMaterialCombine.Maximum;
        worldPhysicsMaterial.bounceCombine = PhysicMaterialCombine.Minimum;
        grassDetailMaterial = new Material(Shader.Find("Standard"));
        grassDetailMaterial.name = "World_Grass_Detail_Material";
        grassDetailMaterial.color = Color.white;
        grassDetailMaterial.SetFloat("_Glossiness", .05f);
        grassDetailMaterial.enableInstancing = true;
        waterMaterial = new Material(Shader.Find("Standard"));
        waterMaterial.color = new Color(.10f, .28f, .43f, .78f);
        waterMaterial.SetFloat("_Mode", 3f);
        waterMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        waterMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        waterMaterial.SetInt("_ZWrite", 0);
        waterMaterial.DisableKeyword("_ALPHATEST_ON");
        waterMaterial.EnableKeyword("_ALPHABLEND_ON");
        waterMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        waterMaterial.renderQueue = 3000;

        nextTimedGateAt = Time.time + UnityEngine.Random.Range(2700f, 4500f); // случайно: 45–75 минут игрового времени
        // Вся карта создаётся при входе в открытый мир, а не только вокруг игрока.
        // 81 регион остаются загруженными до выхода из мира.
        for (int x = -MapRadius; x <= MapRadius; x++)
            for (int z = -MapRadius; z <= MapRadius; z++)
            {
                var id = new Vector2Int(x, z);
                chunks.Add(id, CreateChunk(id));
            }
        CreateWorldBounds();
    }

    public void SetTarget(Transform player)
    {
        target = player;
        // Карта уже полностью создана в Initialize; цель нужна только для событийных врат.
    }

    void Update()
    {
        if (!initialized || !target) return;
        if (Time.time >= nextTimedGateAt)
        {
            SpawnTimedGate();
            nextTimedGateAt = Time.time + UnityEngine.Random.Range(2700f, 4500f);
        }
    }

    void CreateWorldBounds()
    {
        // Невидимая граница удерживает игрока внутри полностью загруженной карты.
        float min = -MapRadius * ChunkSize;
        float max = (MapRadius + 1) * ChunkSize;
        float center = (min + max) * .5f;
        float width = max - min;
        float wallHeight = 100f;
        MakeBoundary("Граница_Север", new Vector3(center, wallHeight * .5f, max), new Vector3(width, wallHeight, 3f));
        MakeBoundary("Граница_Юг", new Vector3(center, wallHeight * .5f, min), new Vector3(width, wallHeight, 3f));
        MakeBoundary("Граница_Восток", new Vector3(max, wallHeight * .5f, center), new Vector3(3f, wallHeight, width));
        MakeBoundary("Граница_Запад", new Vector3(min, wallHeight * .5f, center), new Vector3(3f, wallHeight, width));
    }

    void MakeBoundary(string name, Vector3 position, Vector3 scale)
    {
        var wall = new GameObject(name);
        wall.transform.SetParent(transform, false);
        wall.transform.position = position;
        wall.transform.localScale = scale;
        wall.AddComponent<BoxCollider>();
    }

    public float GetHeightAt(float x, float z) => HeightAt(x, z);

    Texture2D CreateGroundTexture()
    {
        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.name = "SL_DetailedGround";
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Trilinear;
        tex.anisoLevel = 8;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float broad = Mathf.PerlinNoise(u * 9.5f + seed * .001f, v * 9.5f);
                float fine = Mathf.PerlinNoise(u * 47f, v * 47f);
                float grain = Mathf.PerlinNoise(u * 137f + .3f, v * 137f + .7f);
                float n = (broad - .5f) * .17f + (fine - .5f) * .12f + (grain - .5f) * .08f;
                float fleck = grain > .67f ? .055f : grain < .28f ? -.035f : 0f;
                float value = .78f + n + fleck;
                tex.SetPixel(x, y, new Color(value, value * .99f, value * .96f, 1f));
            }
        tex.Apply(true, true);
        return tex;
    }

    void CreateBiomeMaterials()
    {
        string[] names = { "Desert", "Ashlands", "Forest", "Highlands", "Snow" };
        foreach (string biomeName in names)
        {
            Texture2D albedo = Resources.Load<Texture2D>("World/Textures/" + biomeName + "_Albedo_4K");
            if (albedo == null) albedo = Resources.Load<Texture2D>("World/Textures/" + biomeName + "_Albedo");
            Texture2D normal = Resources.Load<Texture2D>("World/Textures/" + biomeName + "_Normal_4K");
            if (normal == null) normal = Resources.Load<Texture2D>("World/Textures/" + biomeName + "_Normal");
            Texture2D roughness = Resources.Load<Texture2D>("World/Textures/" + biomeName + "_Roughness_4K");
            if (albedo == null) continue;
            Shader worldShader = Shader.Find("DungeonBlade/WorldPBR4K");
            var mat = new Material(worldShader != null ? worldShader : Shader.Find("Standard"));
            mat.name = "World_" + biomeName + "_4K_PBR";
            mat.SetTexture("_MainTex", albedo);
            mat.SetTextureScale("_MainTex", Vector2.one);
            mat.SetFloat("_Glossiness", biomeName == "Snow" ? .32f : .16f);
            mat.SetFloat("_Metallic", biomeName == "Highlands" ? .08f : .01f);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale", .72f);
            }
            if (roughness != null) mat.SetTexture("_RoughnessMap", roughness);
            mat.SetFloat("_Tiling", 7f);
            mat.enableInstancing = true;
            biomeMaterials[biomeName] = mat;
        }
    }

    void CreateWorldPropMaterials()
    {
        string[] names = { "Bark", "Foliage", "Rock", "Architecture", "Metal", "Crystal" };
        foreach (string name in names)
        {
            Texture2D albedo = Resources.Load<Texture2D>("World/Textures/" + name + "_Albedo_4K");
            Texture2D normal = Resources.Load<Texture2D>("World/Textures/" + name + "_Normal_4K");
            Texture2D roughness = Resources.Load<Texture2D>("World/Textures/" + name + "_Roughness_4K");
            if (albedo == null) continue;
            Shader worldShader = Shader.Find("DungeonBlade/WorldPBR4K");
            var mat = new Material(worldShader != null ? worldShader : Shader.Find("Standard"));
            mat.name = "World_" + name + "_4K_PBR";
            mat.SetTexture("_MainTex", albedo);
            mat.SetTextureScale("_MainTex", Vector2.one);
            mat.SetFloat("_Glossiness", name == "Metal" || name == "Crystal" ? .58f : .22f);
            mat.SetFloat("_Metallic", name == "Metal" ? .48f : name == "Crystal" ? .22f : .025f);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale", name == "Foliage" ? .35f : .72f);
            }
            if (roughness != null) mat.SetTexture("_RoughnessMap", roughness);
            mat.SetFloat("_Tiling", name == "Foliage" ? 2.5f : 1.8f);
            mat.enableInstancing = true;
            propMaterials[name] = mat;
        }
    }

    void ApplyPropMaterial(GameObject go, string key, Color tint)
    {
        if (!go) return;
        Renderer renderer = go.GetComponent<Renderer>();
        if (!renderer) return;
        if (propMaterials.TryGetValue(key, out Material mat))
        {
            renderer.sharedMaterial = mat;
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_Color", tint);
            renderer.SetPropertyBlock(block);
        }
        Collider col = go.GetComponent<Collider>();
        if (col && worldPhysicsMaterial) col.material = worldPhysicsMaterial;
    }

    Material GetBiomeMaterial(float b)
    {
        string key = b < .19f ? "Desert" : b < .39f ? "Ashlands" : b < .68f ? "Forest" : b < .84f ? "Highlands" : "Snow";
        return biomeMaterials.TryGetValue(key, out Material mat) ? mat : terrainMaterial;
    }

    void AddGroundCover(Transform parent, Vector2Int id, float biome)
    {
        // Травяной покров объединён в один mesh на регион, чтобы не создавать тысячи отдельных объектов.
        if (biome < .19f || biome >= .84f) return;
        int hash = seed ^ (id.x * 92837111) ^ (id.y * 689287499);
        var r = new System.Random(hash);
        var verts = new List<Vector3>(600);
        var tris = new List<int>(900);
        var colors = new List<Color>(600);
        int clumps = biome < .39f ? 12 : 58;
        for (int i = 0; i < clumps; i++)
        {
            float cx = 2f + (float)r.NextDouble() * 60f;
            float cz = 2f + (float)r.NextDouble() * 60f;
            float gy = HeightAt(id.x * ChunkSize + cx, id.y * ChunkSize + cz) + .035f;
            int blades = biome < .39f ? 2 : 4;
            for (int b = 0; b < blades; b++)
            {
                float angle = (float)r.NextDouble() * Mathf.PI;
                float width = .055f + (float)r.NextDouble() * .075f;
                float height = .18f + (float)r.NextDouble() * (biome < .39f ? .28f : .55f);
                Vector3 side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * width;
                Vector3 lean = new Vector3(Mathf.Sin(angle) * height * .22f, height, Mathf.Cos(angle) * height * .22f);
                int start = verts.Count;
                verts.Add(new Vector3(cx, gy, cz) - side); verts.Add(new Vector3(cx, gy, cz) + side);
                verts.Add(new Vector3(cx, gy, cz) + lean + side * .12f); verts.Add(new Vector3(cx, gy, cz) + lean - side * .12f);
                Color c = biome < .39f ? new Color(.49f,.43f,.25f) : new Color(.22f + (float)r.NextDouble()*.12f,.34f + (float)r.NextDouble()*.16f,.16f);
                colors.Add(c); colors.Add(c); colors.Add(c * 1.22f); colors.Add(c * 1.12f);
                tris.Add(start); tris.Add(start + 2); tris.Add(start + 1);
                tris.Add(start); tris.Add(start + 3); tris.Add(start + 2);
            }
        }
        if (verts.Count == 0) return;
        var mesh = new Mesh { name = "World_GrassCover_" + id.x + "_" + id.y };
        mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.SetColors(colors); mesh.RecalculateNormals();
        var go = new GameObject("Детальная_трава_" + id.x + "_" + id.y);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = grassDetailMaterial;
    }

    GameObject CreateChunk(Vector2Int id)
    {
        var chunk = new GameObject("Регион_" + id.x + "_" + id.y);
        chunk.transform.SetParent(transform, false);
        chunk.transform.position = new Vector3(id.x * ChunkSize, 0, id.y * ChunkSize);

        var mesh = new Mesh { name = "SL_ОткрытыйМир_" + id.x + "_" + id.y };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        int side = Resolution + 1;
        var vertices = new Vector3[side * side];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[Resolution * Resolution * 6];
        for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                float wx = id.x * ChunkSize + x * (ChunkSize / (float)Resolution);
                float wz = id.y * ChunkSize + z * (ChunkSize / (float)Resolution);
                vertices[z * side + x] = new Vector3(x * (ChunkSize / (float)Resolution), HeightAt(wx, wz), z * (ChunkSize / (float)Resolution));
                uv[z * side + x] = new Vector2(wx * .035f, wz * .035f);
            }
        int t = 0;
        for (int z = 0; z < Resolution; z++)
            for (int x = 0; x < Resolution; x++)
            {
                int a = z * side + x, b = a + 1, c = a + side, d = c + 1;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
            }
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = chunk.AddComponent<MeshRenderer>();
        float biome = BiomeAt(id.x * ChunkSize + ChunkSize * .5f, id.y * ChunkSize + ChunkSize * .5f);
        Material selected = GetBiomeMaterial(biome);
        renderer.sharedMaterial = selected != null ? selected : terrainMaterial;
        renderer.material.color = BiomeColor(biome);
        var terrainCollider = chunk.AddComponent<MeshCollider>();
        terrainCollider.sharedMesh = mesh;
        if (worldPhysicsMaterial) terrainCollider.material = worldPhysicsMaterial;
        AddGroundCover(chunk.transform, id, biome);
        AddLandmarks(chunk.transform, id, biome);
        return chunk;
    }

    // Крупные формы рельефа + мелкие детали. Формула едина для соседних чанков.
    float HeightAt(float x, float z)
    {
        float ox = seed * .0137f, oz = seed * .0211f;
        float continent = Mathf.PerlinNoise((x + ox) * .00072f, (z + oz) * .00072f);
        float hills = Mathf.PerlinNoise((x + ox) * .0032f, (z + oz) * .0032f);
        float detail = Mathf.PerlinNoise((x + ox) * .018f, (z + oz) * .018f);
        float mountain = Mathf.PerlinNoise((x + ox + 9000f) * .0017f, (z + oz - 4000f) * .0017f);
        float ridge = 1f - Mathf.Abs(mountain * 2f - 1f);
        float h = (continent - .48f) * 13f + (hills - .5f) * 9f + (detail - .5f) * 1.6f;
        h += Mathf.Pow(Mathf.Clamp01(ridge), 2.2f) * Mathf.Clamp01((continent - .43f) * 2.4f) * 34f;
        return h;
    }

    float BiomeAt(float x, float z)
    {
        return Mathf.PerlinNoise((x + seed * .037f) * .00125f, (z - seed * .019f) * .00125f);
    }

    Color BiomeColor(float b)
    {
        if (b < .19f) return new Color(.58f, .53f, .39f); // сухие земли
        if (b < .39f) return new Color(.31f, .35f, .29f); // выжженная местность
        if (b < .68f) return new Color(.25f, .39f, .29f); // леса и равнины
        if (b < .84f) return new Color(.39f, .43f, .47f); // высокогорье
        return new Color(.68f, .72f, .76f); // холодные земли
    }

    void AddLandmarks(Transform parent, Vector2Int id, float biome)
    {
        int hash = seed ^ (id.x * 73856093) ^ (id.y * 19349663);
        var random = new System.Random(hash);
        bool city = Mathf.Abs((id.x * 13 + id.y * 7 + seed) % 17) == 0;
        bool forest = biome >= .39f && biome < .68f;
        bool dry = biome < .19f;
        bool snow = biome >= .84f;

        // Лесные массивы, каменные поля и редкие руины.
        int count = forest ? 23 : dry ? 5 : 10;
        for (int i = 0; i < count; i++)
        {
            float x = 3f + (float)random.NextDouble() * (ChunkSize - 6f);
            float z = 3f + (float)random.NextDouble() * (ChunkSize - 6f);
            if (id == Vector2Int.zero && x < 13f && z < 13f) continue;
            float y = HeightAt(id.x * ChunkSize + x, id.y * ChunkSize + z);
            if (forest && random.NextDouble() > .17)
                MakeTree(parent, new Vector3(x, y, z), random, snow);
            else if (dry)
                MakeRock(parent, new Vector3(x, y, z), random, new Color(.48f, .42f, .32f));
            else if (random.NextDouble() > .35)
                MakeRock(parent, new Vector3(x, y, z), random, snow ? new Color(.68f,.71f,.74f) : new Color(.34f,.36f,.39f));
        }

        if (city) MakeCity(parent, id, random);
        else if (Mathf.Abs((id.x * 19 + id.y * 23 + seed) % 9) == 0) MakeRuins(parent, id, random);

        // Отдельные скальные гряды в высокогорных регионах.
        if (biome >= .68f && random.NextDouble() > .38)
        {
            float mx = 8f + (float)random.NextDouble()*48f, mz = 8f + (float)random.NextDouble()*48f;
            float my = HeightAt(id.x*ChunkSize+mx,id.y*ChunkSize+mz);
            WorldModelFactory.Mountain(parent,new Vector3(mx,my,mz),random);
        }
        // Каменные мосты и дороги в части регионов; размещение закреплено seed-ом чанка.
        if (Mathf.Abs((id.x*31+id.y*17+seed)%29)==0)
        {
            float bx=32f,bz=32f,by=HeightAt(id.x*ChunkSize+bx,id.y*ChunkSize+bz);
            WorldModelFactory.Bridge(parent,new Vector3(bx,by,bz),random.NextDouble()>.5f,random.Next(0,4)*90f);
        }

        // Бесконечные врата: детерминированная случайная вероятность для каждого чанка.
        // При повторной загрузке региона врата остаются на прежнем месте.
        int gateHash = Mathf.Abs((id.x * 73856093) ^ (id.y * 19349663) ^ seed);
        if (id != Vector2Int.zero && gateHash % 13 == 0) MakeGate(parent, id, gateHash);

        // Сторожевые башни на высоких участках.
        if (Mathf.Abs((id.x * 11 - id.y * 17 + seed) % 23) == 0)
            MakeTower(parent, new Vector3(ChunkSize * .5f, HeightAt(id.x * ChunkSize + ChunkSize * .5f, id.y * ChunkSize + ChunkSize * .5f), ChunkSize * .5f));
    }

    void MakeTree(Transform p, Vector3 pos, System.Random r, bool snowy)
    {
        if (WorldModelFactory.Tree(p, pos, r, snowy)) return;
        float height = 4f + (float)r.NextDouble() * 5f;
        Color trunk = new Color(.22f,.14f,.09f);
        Color leaves = snowy ? new Color(.53f,.62f,.69f) : new Color(.10f,.25f,.16f);
        var trunkPart = Build.Part(PrimitiveType.Cylinder, p, pos + Vector3.up * (height * .34f), new Vector3(.42f, height * .34f, .42f), trunk, true);
        ApplyPropMaterial(trunkPart, "Bark", Color.white);
        for (int branch = 0; branch < 4; branch++)
        {
            float a = branch * 90f + (float)r.NextDouble() * 24f;
            var limb = Build.Part(PrimitiveType.Cylinder, p, pos + Vector3.up * (height * (.42f + branch * .045f)) + Quaternion.Euler(0,a,0) * Vector3.forward * 1.0f, new Vector3(.16f, height * .17f, .16f), trunk * 1.12f);
            ApplyPropMaterial(limb, "Bark", Color.white);
            limb.transform.rotation = Quaternion.Euler(0,a,35f);
        }
        var crown0 = Build.Part(PrimitiveType.Sphere, p, pos + Vector3.up * (height * .68f), new Vector3(2.5f, 2.35f, 2.5f) * (height / 7f), leaves); ApplyPropMaterial(crown0, "Foliage", Color.white);
        var crown1 = Build.Part(PrimitiveType.Sphere, p, pos + Vector3.up * (height * .86f) + Vector3.right * .52f, new Vector3(1.75f, 1.95f, 1.75f) * (height / 7f), leaves * 1.08f); ApplyPropMaterial(crown1, "Foliage", Color.white);
        var crown2 = Build.Part(PrimitiveType.Sphere, p, pos + Vector3.up * (height * .84f) + Vector3.left * .55f, new Vector3(1.7f, 1.85f, 1.7f) * (height / 7f), leaves * .88f); ApplyPropMaterial(crown2, "Foliage", Color.white);
        var crown3 = Build.Part(PrimitiveType.Sphere, p, pos + Vector3.up * (height * .98f), new Vector3(1.25f, 1.55f, 1.25f) * (height / 7f), leaves * 1.12f); ApplyPropMaterial(crown3, "Foliage", Color.white);
    }

    void MakeRock(Transform p, Vector3 pos, System.Random r, Color color)
    {
        if (WorldModelFactory.Rock(p, pos, r, color)) return;
        float s = .8f + (float)r.NextDouble() * 2.8f;
        var rock = Build.Part(PrimitiveType.Sphere, p, pos + Vector3.up * (s * .28f), new Vector3(s * 1.2f, s * .7f, s), color, true);
        ApplyPropMaterial(rock, "Rock", Color.white);
        rock.transform.rotation = Quaternion.Euler((float)r.NextDouble() * 25f, (float)r.NextDouble() * 180f, (float)r.NextDouble() * 20f);
        for (int shard = 0; shard < 3; shard++)
        {
            Vector3 offset = new Vector3(((float)r.NextDouble()-.5f)*s*1.1f, s*(.12f+(float)r.NextDouble()*.35f), ((float)r.NextDouble()-.5f)*s*1.1f);
            var piece = Build.Part(PrimitiveType.Cube, p, pos + offset, new Vector3(s*.28f,s*.24f,s*.3f), color * (1.04f + (float)r.NextDouble()*.12f));
            piece.transform.rotation = Quaternion.Euler((float)r.NextDouble()*50f,(float)r.NextDouble()*180f,(float)r.NextDouble()*50f);
            ApplyPropMaterial(piece, "Rock", Color.white);
        }
    }

    void MakeCity(Transform p, Vector2Int id, System.Random r)
    {
        // Небольшие кварталы с дорогой, разной высотой зданий и холодным городским освещением.
        Color[] buildingColors = { new Color(.22f,.25f,.31f), new Color(.31f,.34f,.39f), new Color(.39f,.39f,.41f), new Color(.18f,.22f,.29f) };
        float roadY = HeightAt(id.x * ChunkSize + 32, id.y * ChunkSize + 32) + .08f;
        if (!WorldModelFactory.Road(p,new Vector3(32f,roadY,32f),"Straight"))
        { var road = Build.Part(PrimitiveType.Cube, p, new Vector3(32f,roadY,32f), new Vector3(ChunkSize,.12f,7f), new Color(.12f,.13f,.16f), true); ApplyPropMaterial(road,"Architecture",Color.white); }
        for (int i = 0; i < 9; i++)
        {
            float x = 6f + (float)r.NextDouble() * 52f;
            float z = 6f + (float)r.NextDouble() * 52f;
            if (Mathf.Abs(z - 32f) < 6f) z += 9f;
            float y = HeightAt(id.x * ChunkSize + x, id.y * ChunkSize + z);
            float w = 5f + (float)r.NextDouble() * 5f;
            float d = 5f + (float)r.NextDouble() * 5f;
            float h = 9f + (float)r.NextDouble() * 27f;
            bool hasModel = WorldModelFactory.Building(p, new Vector3(x, y, z), r.NextDouble() > .72 ? "house" : "city", Mathf.Clamp(h / 18f, .65f, 1.65f), (float)r.NextDouble()*360f);
            if (hasModel)
            {
                if (r.NextDouble() > .58) WorldModelFactory.Interior(p,new Vector3(x,y+.12f,z),r.NextDouble()>.5 ? "LivingRoom" : "Store",.55f);
                continue;
            }
            var building = Build.Part(PrimitiveType.Cube, p, new Vector3(x, y + h * .5f, z), new Vector3(w, h, d), buildingColors[r.Next(buildingColors.Length)], true);
            ApplyPropMaterial(building, "Architecture", Color.white);
            building.name = "ГородскоеЗдание";
            var roof = Build.Part(PrimitiveType.Cube, p, new Vector3(x, y + h + .22f, z), new Vector3(w + .45f, .42f, d + .45f), new Color(.16f,.19f,.24f));
            ApplyPropMaterial(roof, "Metal", Color.white);
            var trim = Build.Part(PrimitiveType.Cube, p, new Vector3(x, y + h * .5f, z - d * .51f), new Vector3(w * .82f, h * .72f, .10f), new Color(.34f,.39f,.48f));
            ApplyPropMaterial(trim, "Architecture", Color.white);
            // Recessed facade rhythm: repeated windows, lintels and a ground-floor entrance.
            int floors = Mathf.Max(2, Mathf.FloorToInt(h / 3.2f));
            int columns = Mathf.Max(2, Mathf.FloorToInt(w / 1.65f));
            for (int floor = 0; floor < floors; floor++)
            {
                float wy = y + 1.55f + floor * (h - 2.8f) / floors;
                for (int col = 0; col < columns; col++)
                {
                    float wx = x - w * .34f + col * (w * .68f / Mathf.Max(1, columns - 1));
                    Color glass = r.NextDouble() > .35 ? new Color(.12f,.34f,.52f) : new Color(.82f,.57f,.27f);
                    var pane = Build.Part(PrimitiveType.Cube, p, new Vector3(wx, wy, z - d * .505f), new Vector3(.48f,.78f,.07f), glass);
                    ApplyPropMaterial(pane, "Crystal", Color.white);
                    var sill = Build.Part(PrimitiveType.Cube, p, new Vector3(wx, wy - .48f, z - d * .515f), new Vector3(.62f,.10f,.16f), new Color(.28f,.31f,.36f));
                    ApplyPropMaterial(sill, "Metal", Color.white);
                }
            }
            var entrance = Build.Part(PrimitiveType.Cube, p, new Vector3(x, y + 1.15f, z - d * .515f), new Vector3(1.05f,2.25f,.12f), new Color(.10f,.13f,.19f));
            ApplyPropMaterial(entrance, "Metal", Color.white);
            // Светящиеся вертикальные окна как стилизованные элементы окружения.
            if (r.NextDouble() > .35)
            {
                Color glow = r.NextDouble() > .5 ? new Color(.25f,.55f,.9f) : new Color(.85f,.55f,.25f);
                Build.Part(PrimitiveType.Cube, p, new Vector3(x, y + h * .58f, z - d * .505f), new Vector3(.35f, h * .38f, .08f), glow);
            }
        }
    }

    void MakeRuins(Transform p, Vector2Int id, System.Random r)
    {
        float x = 16f + (float)r.NextDouble() * 32f;
        float z = 16f + (float)r.NextDouble() * 32f;
        float y = HeightAt(id.x * ChunkSize + x, id.y * ChunkSize + z);
        Color stone = new Color(.24f,.26f,.30f);
        var ruinA = Build.Part(PrimitiveType.Cube, p, new Vector3(x - 3f, y + 2f, z), new Vector3(.8f, 4f, 1f), stone, true); ApplyPropMaterial(ruinA, "Architecture", Color.white);
        var ruinB = Build.Part(PrimitiveType.Cube, p, new Vector3(x + 3f, y + 2.8f, z), new Vector3(.8f, 5.6f, 1f), stone, true); ApplyPropMaterial(ruinB, "Architecture", Color.white);
        var ruinTop = Build.Part(PrimitiveType.Cube, p, new Vector3(x, y + 5.3f, z), new Vector3(7f, .8f, 1f), stone); ApplyPropMaterial(ruinTop, "Rock", Color.white);
        var ruinFloor = Build.Part(PrimitiveType.Cube, p, new Vector3(x, y + .5f, z + 3f), new Vector3(8f, 1f, 7f), new Color(.18f,.19f,.22f), true); ApplyPropMaterial(ruinFloor, "Architecture", Color.white);
    }

    void MakeGate(Transform p, Vector2Int id, int gateSeed)
    {
        Vector3 local = new Vector3(32f, HeightAt(id.x * ChunkSize + 32f, id.y * ChunkSize + 32f), 32f);
        CreateGateObject(p, local, gateSeed, "Врата_Регион_" + id.x + "_" + id.y);
    }

    void SpawnTimedGate()
    {
        if (!target) return;
        Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
        if (direction.sqrMagnitude < .01f) direction = Vector2.right;
        float distance = UnityEngine.Random.Range(95f, 175f);
        Vector3 worldPos = target.position + new Vector3(direction.x * distance, 0, direction.y * distance);
        int cx = Mathf.FloorToInt(worldPos.x / ChunkSize), cz = Mathf.FloorToInt(worldPos.z / ChunkSize);
        worldPos.y = HeightAt(worldPos.x, worldPos.z);
        int gateSeed = seed ^ (++timedGateIndex * 83492791) ^ Mathf.RoundToInt(worldPos.x * 17f + worldPos.z * 31f);
        CreateGateObject(transform, worldPos, gateSeed, "Врата_Событие_" + timedGateIndex);
        Game.I?.Toast("Вдалеке открылись новые врата!");
    }

    void CreateGateObject(Transform parent, Vector3 localPosition, int gateSeed, string objectName)
    {
        var root = new GameObject(objectName);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPosition;
        var random = new System.Random(gateSeed);
        GateFaction faction = (GateFaction)random.Next(0, 7);
        int rank = random.Next(1, 7);
        DungeonVariant variant = (gateSeed % 23 == 0) ? DungeonVariant.RedDungeon : (gateSeed % 11 == 0) ? DungeonVariant.DoubleDungeon : DungeonVariant.Normal;
        root.AddComponent<WorldGate>().Initialize(faction, rank, gateSeed, variant);
        Color stone = new Color(.12f,.15f,.23f);
        if (variant == DungeonVariant.RedDungeon) stone = new Color(.24f,.045f,.065f);
        else if (variant == DungeonVariant.DoubleDungeon) stone = new Color(.19f,.10f,.29f);
        var gateLeft = Build.Part(PrimitiveType.Cube, root.transform, new Vector3(-4.2f, 4f, 0), new Vector3(1.1f, 8f, 1.5f), stone, true); ApplyPropMaterial(gateLeft, "Architecture", Color.white);
        var gateRight = Build.Part(PrimitiveType.Cube, root.transform, new Vector3(4.2f, 4f, 0), new Vector3(1.1f, 8f, 1.5f), stone, true); ApplyPropMaterial(gateRight, "Architecture", Color.white);
        var gateHeader = Build.Part(PrimitiveType.Cube, root.transform, new Vector3(0, 8f, 0), new Vector3(9.5f, 1.2f, 1.5f), stone, true); ApplyPropMaterial(gateHeader, "Metal", Color.white);
        var gateBase = Build.Part(PrimitiveType.Cube, root.transform, new Vector3(0, .5f, 0), new Vector3(10f, 1f, 3f), new Color(.16f,.18f,.24f), true); ApplyPropMaterial(gateBase, "Architecture", Color.white);
    }

    void MakeTower(Transform p, Vector3 pos)
    {
        if (WorldModelFactory.Building(p, pos, "tower", .9f)) return;
        Color stone = new Color(.20f,.22f,.28f);
        var towerBase = Build.Part(PrimitiveType.Cylinder, p, pos + Vector3.up * 8f, new Vector3(3.2f, 8f, 3.2f), stone, true); ApplyPropMaterial(towerBase, "Architecture", Color.white);
        var towerRing = Build.Part(PrimitiveType.Cylinder, p, pos + Vector3.up * 16.5f, new Vector3(4.5f, 1f, 4.5f), new Color(.30f,.32f,.38f)); ApplyPropMaterial(towerRing, "Rock", Color.white);
        var towerTop = Build.Part(PrimitiveType.Cylinder, p, pos + Vector3.up * 20f, new Vector3(4.5f, 7f, 4.5f), new Color(.13f,.16f,.22f), true); ApplyPropMaterial(towerTop, "Architecture", Color.white);
    }
}
