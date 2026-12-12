using System;
using System.Collections.Generic;
using UnityEngine;

// Stage 15: procedural cave architecture with continuous organic meshes and biome PBR materials.
// Collision floor remains the single stable collider created by Game.StartFloor.
public static class CaveDecor
{
    static readonly string[] BiomeNames = { "Limestone", "Basalt", "Glacier", "Abyss", "Crystal" };
    static readonly Color[] BiomeTints = {
        new Color(.78f,.82f,.72f), new Color(.76f,.48f,.34f), new Color(.60f,.82f,1f),
        new Color(.66f,.55f,.88f), new Color(.72f,1f,.96f)
    };
    static readonly Dictionary<int, Material> Materials = new Dictionary<int, Material>();

    public static void BuildRoom(Transform root, float centerZ, float radius, Color stone, int seed, int biome = 0)
    {
        var old = UnityEngine.Random.state;
        UnityEngine.Random.InitState(seed);
        biome = Mathf.Abs(biome) % BiomeNames.Length;
        Material rockMat = GetMaterial(biome);
        Material floorMat = new Material(rockMat) { name = "Cave_Floor_" + BiomeNames[biome] };
        floorMat.color = Color.Lerp(Color.white, BiomeTints[biome], .10f);

        BuildFloorVisual(root, centerZ, radius, floorMat, seed);
        BuildOrganicWallRing(root, centerZ, radius, rockMat, seed);
        BuildDome(root, centerZ, radius, rockMat, seed + 17);
        BuildRockForms(root, centerZ, radius, rockMat, seed + 31);
        BuildMineralClusters(root, centerZ, radius, biome, seed + 53);
        BuildBiomeDetails(root, centerZ, radius, biome, seed + 79);
        UnityEngine.Random.state = old;
    }

    static Material GetMaterial(int biome)
    {
        if (Materials.TryGetValue(biome, out var cached) && cached) return cached;
        string name = BiomeNames[biome];
        Texture2D albedo = Resources.Load<Texture2D>("Caves/Textures/" + name + "_Albedo");
        Texture2D normal = Resources.Load<Texture2D>("Caves/Textures/" + name + "_Normal");
        Texture2D rough = Resources.Load<Texture2D>("Caves/Textures/" + name + "_Roughness");
        var mat = new Material(Shader.Find("Standard"));
        mat.name = "Cave_PBR_" + name + "_2K";
        mat.color = BiomeTints[biome];
        mat.SetFloat("_Metallic", biome == 4 ? .28f : biome == 1 ? .18f : .04f);
        mat.SetFloat("_Glossiness", biome == 2 ? .42f : .22f);
        mat.SetTexture("_MainTex", albedo);
        mat.SetTextureScale("_MainTex", new Vector2(2.4f, 2.4f));
        if (normal) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", .9f); }
        if (rough)
        {
            // Standard shader expects smoothness in alpha; invert authored roughness at runtime once.
            var gloss = new Texture2D(rough.width, rough.height, TextureFormat.RGBA32, true, true);
            var src = rough.GetPixels(); var dst = new Color[src.Length];
            for (int i = 0; i < src.Length; i++) dst[i] = new Color(0, 0, 0, 1f - src[i].grayscale);
            gloss.SetPixels(dst); gloss.Apply(true, true); gloss.name = name + "_Smoothness_Runtime";
            mat.SetTexture("_MetallicGlossMap", gloss); mat.EnableKeyword("_METALLICGLOSSMAP"); mat.SetFloat("_GlossMapScale", 1f);
        }
        mat.enableInstancing = true;
        Materials[biome] = mat;
        return mat;
    }

    static void BuildFloorVisual(Transform root, float zc, float r, Material mat, int seed)
    {
        const int n = 30; var v = new Vector3[(n + 1) * (n + 1)]; var uv = new Vector2[v.Length]; var t = new int[n * n * 6];
        for (int z = 0; z <= n; z++) for (int x = 0; x <= n; x++)
        {
            float px = -r + 2f * r * x / n, pz = -r + 2f * r * z / n;
            float edge = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Max(Mathf.Abs(px), Mathf.Abs(pz)) / r, 3f));
            float noise = Mathf.PerlinNoise((px + seed) * .31f, (pz - seed) * .31f);
            v[z * (n + 1) + x] = new Vector3(px, .012f + (noise - .5f) * .12f * edge, zc + pz);
            uv[z * (n + 1) + x] = new Vector2(px * .42f, pz * .42f);
        }
        int k = 0; for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { int a=z*(n+1)+x,b=a+1,c=a+n+1,d=c+1; t[k++]=a;t[k++]=c;t[k++]=b;t[k++]=b;t[k++]=c;t[k++]=d; }
        var mesh = new Mesh { name = "Organic_Cave_Floor" }; mesh.vertices=v;mesh.uv=uv;mesh.triangles=t;mesh.RecalculateNormals();
        var go = new GameObject("Organic_Floor_Surface"); go.transform.SetParent(root,false); go.AddComponent<MeshFilter>().sharedMesh=mesh; go.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }

    static void BuildOrganicWallRing(Transform root, float zc, float r, Material mat, int seed)
    {
        const int around = 128, levels = 9; var verts = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
        int lastStart = -1; int lastIndex = -2;
        for (int i=0;i<=around;i++)
        {
            float a = i * Mathf.PI * 2f / around; float ca=Mathf.Cos(a), sa=Mathf.Sin(a);
            // Two broad natural openings on the Z axis connect adjoining chambers.
            if (Mathf.Abs(ca) > .965f) { lastStart = -1; lastIndex = i; continue; }
            float n = Mathf.PerlinNoise(seed * .013f + i*.071f, .37f);
            float radial = r * (.91f + n*.17f + Mathf.Sin(a*7f+seed)*.035f);
            int start=verts.Count;
            for(int y=0;y<=levels;y++)
            {
                float h=y/(float)levels; float wav=Mathf.PerlinNoise(i*.09f+seed*.1f,y*.24f)-.5f;
                float height=4.7f + Mathf.Sin(a*5f+seed)*.38f + wav*.5f;
                float rr=radial + Mathf.Sin(y*1.7f+i*.41f)*.10f;
                verts.Add(new Vector3(sa*rr, h*height, zc+ca*rr)); uv.Add(new Vector2(i*.16f,h*2.2f));
            }
            // connect to previous valid angular column unless opening interrupted it
            if (lastStart >= 0 && lastIndex == i - 1)
            {
                int prev=lastStart;
                for(int y=0;y<levels;y++){int a0=prev+y,b0=start+y;tris.Add(a0);tris.Add(b0);tris.Add(a0+1);tris.Add(a0+1);tris.Add(b0);tris.Add(b0+1);}
            }
            lastStart = start; lastIndex = i;
        }
        var mesh=new Mesh{name="Sculpted_Continuous_Cave_Wall"};mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        var go=new GameObject("Sculpted_Rock_Wall_Ring");go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        // MeshCollider is deliberately omitted: the stable floor and room bounds handle navigation.
    }

    static void BuildDome(Transform root,float zc,float r,Material mat,int seed)
    {
        const int rings=12, seg=96;var v=new Vector3[(rings+1)*(seg+1)];var uv=new Vector2[v.Length];var tr=new int[rings*seg*6];
        for(int y=0;y<=rings;y++){float q=y/(float)rings;float rr=r*(1f-q)*1.03f;for(int x=0;x<=seg;x++){float a=x*Mathf.PI*2f/seg;float noise=Mathf.PerlinNoise(seed*.02f+x*.037f,y*.09f);float h=3.55f+q*1.65f+(noise-.5f)*.24f;int id=y*(seg+1)+x;v[id]=new Vector3(Mathf.Sin(a)*rr,h,zc+Mathf.Cos(a)*rr);uv[id]=new Vector2(x/(float)seg*3f,q*2f);}}
        int k=0;for(int y=0;y<rings;y++)for(int x=0;x<seg;x++){int a=y*(seg+1)+x,b=a+1,c=a+seg+1,d=c+1;tr[k++]=a;tr[k++]=b;tr[k++]=c;tr[k++]=b;tr[k++]=d;tr[k++]=c;}
        var mesh=new Mesh{name="Natural_Domed_Ceiling"};mesh.vertices=v;mesh.uv=uv;mesh.triangles=tr;mesh.RecalculateNormals();var go=new GameObject("Natural_Domed_Ceiling");go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }

    static void BuildRockForms(Transform root,float zc,float r,Material mat,int seed)
    {
        var rng=new System.Random(seed);for(int i=0;i<34;i++){float a=(float)rng.NextDouble()*Mathf.PI*2f;float d=(float)rng.NextDouble()*2f+5.4f;float sx=.35f+(float)rng.NextDouble()*1.25f,sy=.3f+(float)rng.NextDouble()*1.15f,sz=.35f+(float)rng.NextDouble()*1.1f;var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="Faceted_Rock_Boulder";go.transform.SetParent(root,false);go.transform.localPosition=new Vector3(Mathf.Sin(a)*d,sy*.45f,zc+Mathf.Cos(a)*d);go.transform.localScale=new Vector3(sx,sy,sz);go.transform.localRotation=Quaternion.Euler((float)rng.NextDouble()*28f,(float)rng.NextDouble()*360f,(float)rng.NextDouble()*28f);var c=go.GetComponent<Collider>();if(c)UnityEngine.Object.Destroy(c);go.GetComponent<Renderer>().sharedMaterial=mat;}
        // Broken rock fragments create a readable transition between floor and wall.
        for(int i=0;i<55;i++){float a=(float)rng.NextDouble()*Mathf.PI*2f;float d=5.5f+(float)rng.NextDouble()*2.2f;var shard=GameObject.CreatePrimitive(PrimitiveType.Cube);shard.name="Loose_Rock_Fragment";shard.transform.SetParent(root,false);shard.transform.localPosition=new Vector3(Mathf.Sin(a)*d,.12f,zc+Mathf.Cos(a)*d);shard.transform.localScale=new Vector3(.18f+(float)rng.NextDouble()*.55f,.12f+(float)rng.NextDouble()*.35f,.2f+(float)rng.NextDouble()*.5f);shard.transform.localRotation=Quaternion.Euler((float)rng.NextDouble()*25f,(float)rng.NextDouble()*360f,(float)rng.NextDouble()*25f);var c=shard.GetComponent<Collider>();if(c)UnityEngine.Object.Destroy(c);shard.GetComponent<Renderer>().sharedMaterial=mat;}
    }

    static void BuildMineralClusters(Transform root,float zc,float r,int biome,int seed)
    {
        Color glow=biome==1?new Color(1f,.19f,.035f):biome==2?new Color(.25f,.72f,1f):biome==3?new Color(.62f,.22f,1f):biome==4?new Color(.2f,1f,.86f):new Color(.35f,.78f,.55f);
        var rng=new System.Random(seed);for(int i=0;i<7;i++){float a=(float)rng.NextDouble()*Mathf.PI*2f;Vector3 p=new Vector3(Mathf.Sin(a)*(5.6f+(float)rng.NextDouble()*1.5f),.1f,zc+Mathf.Cos(a)*(5.6f+(float)rng.NextDouble()*1.5f));for(int j=0;j<4;j++){var crystal=GameObject.CreatePrimitive(PrimitiveType.Cube);crystal.name="Embedded_Mineral_Formation";crystal.transform.SetParent(root,false);crystal.transform.localPosition=p+new Vector3((j-1.5f)*.17f,.35f+j*.14f,(j%2)*.12f);crystal.transform.localScale=new Vector3(.16f,.75f+j*.19f,.18f);crystal.transform.localRotation=Quaternion.Euler(0,(float)rng.NextDouble()*360f,(float)rng.NextDouble()*18f);var col=crystal.GetComponent<Collider>();if(col)UnityEngine.Object.Destroy(col);var m=new Material(Shader.Find("Standard"));m.color=glow;m.SetFloat("_Metallic",.45f);m.SetFloat("_Glossiness",.82f);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",glow*1.65f);crystal.GetComponent<Renderer>().sharedMaterial=m;}}
    }

    static void BuildBiomeDetails(Transform root,float zc,float r,int biome,int seed)
    {
        // biome-specific formations: roots, basalt columns, ice needles, abyssal ribs or crystal growth.
        var rng=new System.Random(seed);for(int i=0;i<16;i++){float a=(float)rng.NextDouble()*Mathf.PI*2f;float d=5.8f+(float)rng.NextDouble()*1.4f;float h=.8f+(float)rng.NextDouble()*2.3f;PrimitiveType type=biome==2?PrimitiveType.Capsule:PrimitiveType.Sphere;var form=GameObject.CreatePrimitive(type);form.name=BiomeNames[biome]+"_Cave_Formation";form.transform.SetParent(root,false);form.transform.localPosition=new Vector3(Mathf.Sin(a)*d,h*.45f,zc+Mathf.Cos(a)*d);form.transform.localScale=biome==0?new Vector3(.35f,h,.35f):new Vector3(.45f,h,.48f);form.transform.localRotation=Quaternion.Euler((float)rng.NextDouble()*24f,(float)rng.NextDouble()*360f,(float)rng.NextDouble()*24f);var col=form.GetComponent<Collider>();if(col)UnityEngine.Object.Destroy(col);form.GetComponent<Renderer>().sharedMaterial=GetMaterial(biome);}
    }
}
