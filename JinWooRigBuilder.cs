using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;
using System.Linq;

// DungeonBlade Stage 2: creates a Unity bone hierarchy, rigid skinned parts,
// four editable animation clips and an Animator Controller from the Stage 1 OBJ.
public static class JinWooRigBuilder
{
    const string RootPath = "Assets/DungeonBlade/Characters/JinWoo";
    const string AnimPath = RootPath + "/Animations";
    const string ControllerPath = RootPath + "/JinWoo.controller";

    [MenuItem("DungeonBlade/Jin-Woo/Build Rig + Animations (Stage 2)")]
    public static void Build()
    {
        var selected = Selection.activeGameObject;
        if (!selected) { EditorUtility.DisplayDialog("DungeonBlade", "Сначала перетащи JinWoo_Stage1 из Project в Scene и выдели его.", "OK"); return; }
        var root = selected.transform;
        var filters = root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).ToArray();
        if (filters.Length == 0) { EditorUtility.DisplayDialog("DungeonBlade", "В выбранном объекте не найдены MeshFilter. Выдели импортированную модель OBJ.", "OK"); return; }

        Undo.RegisterFullObjectHierarchyUndo(selected, "Build Jin-Woo rig");
        // Axis selection is based on the imported model's local bounds. Unity OBJ importers
        // can differ, so choose the vertical axis from the model's actual bounds.
        var all = filters.SelectMany(f => f.sharedMesh.vertices.Select(v => root.InverseTransformPoint(f.transform.TransformPoint(v)))).ToArray();
        var min = all.Aggregate(Vector3.Min); var max = all.Aggregate(Vector3.Max); var size = max-min;
        int up = size.y >= size.z ? 1 : 2;
        float V(Vector3 p) => up == 1 ? p.y : p.z;
        Vector3 Axis(float x,float y,float z) => up == 1 ? new Vector3(x,y,z) : new Vector3(x,z,y);
        float low=V(min), high=V(max), h=Mathf.Max(.1f,high-low);
        float midX=(min.x+max.x)*.5f;

        var rig = root.Find("DB_Rig");
        if (rig) Object.DestroyImmediate(rig.gameObject);
        var rigGO = new GameObject("DB_Rig"); rigGO.transform.SetParent(root,false); rigGO.transform.localPosition=Vector3.zero; rigGO.transform.localRotation=Quaternion.identity; rigGO.transform.localScale=Vector3.one;
        Transform Make(string n, float x, float y, float z, Transform parent) { var g=new GameObject(n); g.transform.SetParent(parent,false); g.transform.localPosition=Axis(x,y,z); return g.transform; }
        float Y(float f) => low+h*f;
        var hips=Make("Hips",0,Y(.49f),0,rigGO.transform);
        var spine=Make("Spine",0,Y(.57f),0,hips);
        var chest=Make("Chest",0,Y(.68f),0,spine);
        var neck=Make("Neck",0,Y(.80f),0,chest);
        var head=Make("Head",0,Y(.87f),0,neck);
        var lShoulder=Make("LeftShoulder",-.13f,Y(.74f),0,chest);
        var lUpper=Make("LeftUpperArm",-.22f,Y(.70f),0,lShoulder);
        var lLower=Make("LeftLowerArm",-.27f,Y(.58f),0,lUpper);
        var lHand=Make("LeftHand",-.29f,Y(.49f),0,lLower);
        var rShoulder=Make("RightShoulder",.13f,Y(.74f),0,chest);
        var rUpper=Make("RightUpperArm",.22f,Y(.70f),0,rShoulder);
        var rLower=Make("RightLowerArm",.27f,Y(.58f),0,rUpper);
        var rHand=Make("RightHand",.29f,Y(.49f),0,rLower);
        var lUpperLeg=Make("LeftUpperLeg",-.10f,Y(.45f),0,hips);
        var lLowerLeg=Make("LeftLowerLeg",-.10f,Y(.24f),0,lUpperLeg);
        var lFoot=Make("LeftFoot",-.10f,Y(.07f),0,lLowerLeg);
        var rUpperLeg=Make("RightUpperLeg",.10f,Y(.45f),0,hips);
        var rLowerLeg=Make("RightLowerLeg",.10f,Y(.24f),0,rUpperLeg);
        var rFoot=Make("RightFoot",.10f,Y(.07f),0,rLowerLeg);

        var bones=new Dictionary<string,Transform>{{"hips",hips},{"spine",spine},{"chest",chest},{"neck",neck},{"head",head},
          {"leftshoulder",lShoulder},{"leftupperarm",lUpper},{"leftlowerarm",lLower},{"lefthand",lHand},
          {"rightshoulder",rShoulder},{"rightupperarm",rUpper},{"rightlowerarm",rLower},{"righthand",rHand},
          {"leftupperleg",lUpperLeg},{"leftlowerleg",lLowerLeg},{"leftfoot",lFoot},{"rightupperleg",rUpperLeg},{"rightlowerleg",rLowerLeg},{"rightfoot",rFoot}};

        // Cache filters before removing them. Every original OBJ part becomes a skinned part
        // weighted to the appropriate bone; this preserves its authored geometry/material.
        foreach(var f in filters)
        {
            var go=f.gameObject; var oldMesh=f.sharedMesh; var oldMaterials=go.GetComponent<MeshRenderer>()?.sharedMaterials ?? new Material[0];
            string n=go.name.ToLowerInvariant(); float cx=root.InverseTransformPoint(go.GetComponent<Renderer>() ? go.GetComponent<Renderer>().bounds.center : go.transform.position).x;
            bool left=cx<midX;
            Transform bone=hips;
            if(n.Contains("head")||n.Contains("hair")||n.Contains("fringe")||n.Contains("eye")||n.Contains("iris")||n.Contains("pupil")||n.Contains("brow")||n.Contains("nose")||n.Contains("mouth")||n.Contains("jaw")||n.Contains("ear")) bone=head;
            else if(n.Contains("neck")||n.Contains("collar")||n.Contains("lapel")) bone=neck;
            else if(n.Contains("chest")||n.Contains("shirt")||n.Contains("coatback")||n.Contains("harness")||n.Contains("abdomen")) bone=chest;
            else if(n.Contains("shoulder")) bone=left?lShoulder:rShoulder;
            else if(n.Contains("upperarm")||n.Contains("thigh")) bone=n.Contains("thigh")?(left?lUpperLeg:rUpperLeg):(left?lUpper:rUpper);
            else if(n.Contains("forearm")||n.Contains("bracer")||n.Contains("cuff")) bone=left?lLower:rLower;
            else if(n.Contains("glove")||n.Contains("hand")) bone=left?lHand:rHand;
            else if(n.Contains("knee")||n.Contains("shin")) bone=left?lLowerLeg:rLowerLeg;
            else if(n.Contains("boot")||n.Contains("foot")) bone=left?lFoot:rFoot;
            else if(n.Contains("pelvis")||n.Contains("belt")) bone=hips;
            else if(n.Contains("coatpanel")) bone=left?lUpper:rUpper;

            var sourceToRoot=root.worldToLocalMatrix*go.transform.localToWorldMatrix;
            var mesh=Object.Instantiate(oldMesh); mesh.name=oldMesh.name+"_Skinned";
            var verts=mesh.vertices; for(int i=0;i<verts.Length;i++) verts[i]=sourceToRoot.MultiplyPoint3x4(verts[i]); mesh.vertices=verts; mesh.RecalculateBounds(); mesh.RecalculateNormals();
            var bind=new Matrix4x4[1]; bind[0]=bone.worldToLocalMatrix*root.localToWorldMatrix;
            mesh.bindposes=bind;
            var weights=new BoneWeight[mesh.vertexCount]; for(int i=0;i<weights.Length;i++){weights[i].boneIndex0=0;weights[i].weight0=1f;} mesh.boneWeights=weights;
            Object.DestroyImmediate(f);
            var mf=go.GetComponent<MeshRenderer>(); if(mf) Object.DestroyImmediate(mf);
            var smr=go.GetComponent<SkinnedMeshRenderer>() ?? go.AddComponent<SkinnedMeshRenderer>(); smr.sharedMesh=mesh; smr.bones=new[]{bone}; smr.rootBone=hips; smr.sharedMaterials=oldMaterials; smr.updateWhenOffscreen=false;
            go.transform.SetParent(root,false); go.transform.localPosition=Vector3.zero; go.transform.localRotation=Quaternion.identity; go.transform.localScale=Vector3.one;
        }
        // Add Animator and generated clips.
        var animator=root.GetComponent<Animator>() ?? root.gameObject.AddComponent<Animator>(); animator.applyRootMotion=false;
        if(!AssetDatabase.IsValidFolder(AnimPath)) AssetDatabase.CreateFolder(RootPath,"Animations");
        AnimationClip idle=MakeClip("JinWoo_Idle",new[]{(hips,Vector3.zero,0.0f),(chest,Vector3.zero,.018f),(head,Vector3.zero,.006f)},1.8f);
        AnimationClip walk=MakeClip("JinWoo_Walk",new[]{(lUpperLeg,Vector3.right,0.42f),(rUpperLeg,Vector3.left,0.42f),(lUpper,Vector3.left,0.28f),(rUpper,Vector3.right,0.28f),(chest,Vector3.forward,.035f)},.8f);
        AnimationClip run=MakeClip("JinWoo_Run",new[]{(lUpperLeg,Vector3.right,.72f),(rUpperLeg,Vector3.left,.72f),(lUpper,Vector3.left,.48f),(rUpper,Vector3.right,.48f),(chest,Vector3.forward,.07f)},.48f);
        AnimationClip attack=MakeClip("JinWoo_Attack",new[]{(chest,Vector3.up,.22f),(rUpper,Vector3.forward,.95f),(rLower,Vector3.right,.85f),(head,Vector3.up,.08f)},.62f);
        SaveClip(idle); SaveClip(walk); SaveClip(run); SaveClip(attack);
        var controller=AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        var sm=controller.layers[0].stateMachine;
        var idleS=sm.AddState("Idle"); idleS.motion=AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimPath+"/JinWoo_Idle.anim"); sm.defaultState=idleS;
        var walkS=sm.AddState("Walk"); walkS.motion=AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimPath+"/JinWoo_Walk.anim");
        var runS=sm.AddState("Run"); runS.motion=AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimPath+"/JinWoo_Run.anim");
        var attackS=sm.AddState("Attack"); attackS.motion=AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimPath+"/JinWoo_Attack.anim");
        controller.AddParameter("Speed",AnimatorControllerParameterType.Float); controller.AddParameter("Attack",AnimatorControllerParameterType.Trigger);
        var toWalk=idleS.AddTransition(walkS); toWalk.AddCondition(AnimatorConditionMode.Greater,"Speed",.1f); toWalk.hasExitTime=false;
        var toIdle=walkS.AddTransition(idleS); toIdle.AddCondition(AnimatorConditionMode.Less,"Speed",.1f); toIdle.hasExitTime=false;
        var toRun=walkS.AddTransition(runS); toRun.AddCondition(AnimatorConditionMode.Greater,"Speed",3f); toRun.hasExitTime=false;
        var runWalk=runS.AddTransition(walkS); runWalk.AddCondition(AnimatorConditionMode.Less,"Speed",3f); runWalk.hasExitTime=false;
        var atk=idleS.AddTransition(attackS); atk.AddCondition(AnimatorConditionMode.If,"Attack",0); atk.hasExitTime=false;
        var atk2=walkS.AddTransition(attackS); atk2.AddCondition(AnimatorConditionMode.If,"Attack",0); atk2.hasExitTime=false;
        var back=attackS.AddTransition(idleS); back.hasExitTime=true; back.exitTime=.95f;
        animator.runtimeAnimatorController=controller;
        EditorUtility.SetDirty(selected); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("DungeonBlade — Stage 2", "Риг создан. Добавлены 19 костей, 4 редактируемых клипа и Animator Controller.\n\nВажно: это автоматическая rigid-part привязка. Для плавной деформации тела нужны skin weights, сделанные в DCC-пакете.", "OK");
    }

    static AnimationClip MakeClip(string name, (Transform bone,Vector3 axis,float amount)[] moves,float duration)
    {
        var c=new AnimationClip{name=name,frameRate=30}; c.legacy=false;
        foreach(var m in moves){string path=AnimationUtility.CalculateTransformPath(m.bone, m.bone.root); var e=new AnimationCurve(); e.AddKey(0,0); e.AddKey(duration*.25f,m.amount); e.AddKey(duration*.5f,0); e.AddKey(duration*.75f,-m.amount); e.AddKey(duration,0); string prop=m.axis==Vector3.right?"localEulerAnglesRaw.x":m.axis==Vector3.up?"localEulerAnglesRaw.y":m.axis==Vector3.forward?"localEulerAnglesRaw.z":"localPosition.y"; AnimationUtility.SetEditorCurve(c,EditorCurveBinding.FloatCurve(path,typeof(Transform),prop),e);}
        c.wrapMode=WrapMode.Loop; return c;
    }
    static void SaveClip(AnimationClip c){AssetDatabase.CreateAsset(c,AnimPath+"/"+c.name+".anim");}
}
