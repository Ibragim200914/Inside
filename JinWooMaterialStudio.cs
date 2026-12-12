using UnityEngine;
using UnityEditor;
using System.IO;

// Stage 3: creates a cohesive PBR-style material library and assigns it by OBJ material name.
public static class JinWooMaterialStudio
{
    const string Root = "Assets/DungeonBlade/Characters/JinWoo";
    const string ShaderName = "DungeonBlade/JinWoo/Triplanar Detail";
    [MenuItem("DungeonBlade/Jin-Woo/Build Material Studio (Stage 3)")]
    public static void Build()
    {
        var shader = Shader.Find(ShaderName);
        if (!shader) { EditorUtility.DisplayDialog("Jin-Woo", "Шейдер не найден. Проверь папку Shaders и дождись компиляции.", "OK"); return; }
        string dir = Root + "/Materials"; Directory.CreateDirectory(dir);
        Make(dir,"hair",new Color(.018f,.025f,.055f),.28f,.78f,Color.black,0,75);
        Make(dir,"skin",new Color(.66f,.39f,.30f),0,.42f,Color.black,0,34);
        Make(dir,"cloth_dark",new Color(.025f,.035f,.065f),.04f,.62f,Color.black,0,62);
        Make(dir,"cloth",new Color(.10f,.13f,.20f),.03f,.52f,Color.black,0,58);
        Make(dir,"armor",new Color(.075f,.105f,.17f),.72f,.82f,Color.black,0,95);
        Make(dir,"leather",new Color(.095f,.045f,.035f),.08f,.36f,Color.black,0,42);
        Make(dir,"trim",new Color(.22f,.30f,.43f),.78f,.88f,Color.black,0,105);
        Make(dir,"gold",new Color(.62f,.39f,.12f),.82f,.86f,Color.black,0,90);
        Make(dir,"white",new Color(.72f,.78f,.88f),.12f,.72f,Color.black,0,55);
        Make(dir,"black",new Color(.008f,.012f,.022f),.15f,.7f,Color.black,0,80);
        Make(dir,"darkred",new Color(.20f,.018f,.035f),.22f,.58f,Color.black,0,65);
        Make(dir,"blueglow",new Color(.025f,.12f,.36f),.38f,.9f,new Color(.04f,.25f,1f),2.1f,90);
        AssetDatabase.SaveAssets();
        var root=Selection.activeGameObject;
        if(root)
        {
            var renderers=root.GetComponentsInChildren<Renderer>(true);
            foreach(var r in renderers)
            {
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    string key=mats[i]?mats[i].name.ToLowerInvariant():"";
                    var replacement=AssetDatabase.LoadAssetAtPath<Material>(dir+"/JinWoo_"+key+".mat");
                    if(replacement) mats[i]=replacement;
                }
                r.sharedMaterials=mats;
            }
        }
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Jin-Woo", "Материалы созданы. Если модель выделена в сцене, они назначены её Renderer.", "OK");
    }
    static void Make(string dir,string key,Color color,float metal,float smooth,Color emission,float emissionStrength,float scale)
    {
        string path=dir+"/JinWoo_"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path); bool isNew=!m; if(!m) m=new Material(Shader.Find(ShaderName));
        m.shader=Shader.Find(ShaderName); m.name="JinWoo_"+key;
        m.SetColor("_Color",color); m.SetFloat("_Metallic",metal); m.SetFloat("_Smoothness",smooth);
        m.SetFloat("_DetailScale",scale); m.SetFloat("_DetailStrength",.055f);
        m.SetColor("_EmissionColor",emission); m.SetFloat("_EmissionStrength",emissionStrength);
        if(isNew) AssetDatabase.CreateAsset(m,path); EditorUtility.SetDirty(m);
    }
}
