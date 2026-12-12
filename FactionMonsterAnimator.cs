using UnityEngine;

// Stage 13: procedural articulated rig, faction motion sets, dragon wings and boss phases.
// The rig is built from independently transformable mesh segments so it works with OBJ assets.
public sealed class FactionMonsterAnimator : MonoBehaviour
{
    Transform root, torso, head, leftArm, rightArm, leftForearm, rightForearm, leftLeg, rightLeg, tail;
    Transform leftWing, rightWing, leftWingTip, rightWingTip;
    Vector3 torsoBaseScale;
    int faction;
    bool boss, moving;
    float moveAmount, attackPulse, hitPulse, specialPulse, phase;
    Material rigMaterial;
    float wingSoundTimer;

    public void Initialize(int factionType, bool isBoss)
    {
        faction = Mathf.Clamp(factionType, 0, 6);
        boss = isBoss;
        BuildRig();
    }

    Material MakeMaterial(Color c)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var m = new Material(shader);
        m.color = c;
        return m;
    }

    Transform Segment(string name, Transform parent, PrimitiveType shape, Vector3 pos, Vector3 scale, Color color)
    {
        var go = Build.Part(shape, parent, pos, scale, color);
        go.name = name;
        return go.transform;
    }

    void BuildRig()
    {
        Color[] colors = { new Color(.22f,.72f,.28f), new Color(.12f,.42f,.78f), new Color(.48f,.82f,1f), new Color(.55f,.08f,.10f), new Color(.42f,.38f,.52f), new Color(.62f,.31f,.14f), new Color(.16f,.18f,.22f) };
        Color c = colors[faction];
        if (boss) c = Color.Lerp(c, new Color(.22f,.025f,.09f), .38f);
        rigMaterial = MakeMaterial(c);
        torso = Segment("Rig_Torso", transform, PrimitiveType.Capsule, new Vector3(0,1.05f,0), new Vector3(.42f,.62f,.30f), c);
        torsoBaseScale = torso.localScale;
        head = Segment("Rig_Head", torso, PrimitiveType.Sphere, new Vector3(0,.72f,0), Vector3.one*.34f, Color.Lerp(c,Color.white,.22f));
        leftArm = Segment("Bone_LeftUpperArm", torso, PrimitiveType.Capsule, new Vector3(-.39f,.22f,0), new Vector3(.17f,.43f,.17f), c);
        rightArm = Segment("Bone_RightUpperArm", torso, PrimitiveType.Capsule, new Vector3(.39f,.22f,0), new Vector3(.17f,.43f,.17f), c);
        leftForearm = Segment("Bone_LeftForearm", leftArm, PrimitiveType.Capsule, new Vector3(0,-.52f,0), new Vector3(.13f,.34f,.13f), Color.Lerp(c,Color.black,.12f));
        rightForearm = Segment("Bone_RightForearm", rightArm, PrimitiveType.Capsule, new Vector3(0,-.52f,0), new Vector3(.13f,.34f,.13f), Color.Lerp(c,Color.black,.12f));
        leftLeg = Segment("Bone_LeftLeg", transform, PrimitiveType.Capsule, new Vector3(-.19f,.43f,0), new Vector3(.18f,.48f,.19f), c);
        rightLeg = Segment("Bone_RightLeg", transform, PrimitiveType.Capsule, new Vector3(.19f,.43f,0), new Vector3(.18f,.48f,.19f), c);
        if (faction == 5 || faction == 6)
            tail = Segment("Bone_Tail", transform, PrimitiveType.Capsule, new Vector3(0,.8f,-.48f), new Vector3(.13f,.62f,.13f), Color.Lerp(c,Color.black,.2f));
        if (faction == 6)
        {
            leftWing = Segment("Bone_LeftWing", torso, PrimitiveType.Cube, new Vector3(-.42f,.34f,-.05f), new Vector3(.72f,.08f,.42f), Color.Lerp(c,new Color(.42f,.06f,.04f),.5f));
            rightWing = Segment("Bone_RightWing", torso, PrimitiveType.Cube, new Vector3(.42f,.34f,-.05f), new Vector3(.72f,.08f,.42f), Color.Lerp(c,new Color(.42f,.06f,.04f),.5f));
            leftWingTip = Segment("Wing_Left_Tip", leftWing, PrimitiveType.Cube, new Vector3(-.45f,0,-.1f), new Vector3(.55f,.055f,.16f), c);
            rightWingTip = Segment("Wing_Right_Tip", rightWing, PrimitiveType.Cube, new Vector3(.45f,0,-.1f), new Vector3(.55f,.055f,.16f), c);
            Texture2D wingAlbedo = Resources.Load<Texture2D>("Monsters/Textures/Dragon_Wing_Albedo");
            Texture2D wingNormal = Resources.Load<Texture2D>("Monsters/Textures/Dragon_Wing_Normal");
            foreach (Transform wing in new Transform[] { leftWing, rightWing, leftWingTip, rightWingTip })
            {
                var renderer = wing.GetComponent<Renderer>();
                if (wingAlbedo) renderer.material.mainTexture = wingAlbedo;
                if (wingNormal && renderer.material.HasProperty("_BumpMap")) { renderer.material.SetTexture("_BumpMap", wingNormal); renderer.material.EnableKeyword("_NORMALMAP"); }
            }
        }
        if (boss)
        {
            Segment("Boss_Crest", head, PrimitiveType.Cube, new Vector3(0,.52f,0), new Vector3(.24f,.28f,.22f), new Color(.95f,.62f,.16f));
            Segment("Boss_Shoulder_Left", torso, PrimitiveType.Sphere, new Vector3(-.43f,.42f,0), Vector3.one*.28f, Color.Lerp(c,Color.white,.12f));
            Segment("Boss_Shoulder_Right", torso, PrimitiveType.Sphere, new Vector3(.43f,.42f,0), Vector3.one*.28f, Color.Lerp(c,Color.white,.12f));
        }
    }

    public void SetMoving(bool value) { moving = value; moveAmount = Mathf.MoveTowards(moveAmount, value ? 1f : 0f, Time.deltaTime*5f); }
    public void PlayAttack() { attackPulse = 1f; }
    public void PlayHit() { hitPulse = 1f; }
    public void PlaySpecial()
    {
        specialPulse = 1f;
        if (boss) Sfx.Play(Sfx.BossRoar);
        else if (faction == 6) Sfx.Play(Sfx.WingFlap);
    }

    void Update()
    {
        float dt = Time.deltaTime, t = Time.time;
        moveAmount = Mathf.MoveTowards(moveAmount, moving ? 1f : 0f, dt*5f);
        attackPulse = Mathf.MoveTowards(attackPulse,0,dt*2.6f);
        hitPulse = Mathf.MoveTowards(hitPulse,0,dt*4.5f);
        specialPulse = Mathf.MoveTowards(specialPulse,0,dt*1.7f);
        float gait = Mathf.Sin(t*(boss?6.2f:9.5f))*moveAmount;
        float breathe = Mathf.Sin(t*(boss?1.35f:2.1f))*(boss?.035f:.022f);
        torso.localScale = torsoBaseScale*(1f+breathe+hitPulse*.055f+specialPulse*.035f);
        torso.localRotation = Quaternion.Euler(Mathf.Sin(t*2f)*2f - attackPulse*18f,0,0);
        head.localRotation = Quaternion.Euler(Mathf.Sin(t*1.4f)*2f + hitPulse*8f,0,Mathf.Sin(t*.9f)*2f);
        leftArm.localRotation = Quaternion.Euler(gait*38f-attackPulse*70f,0,-12f);
        rightArm.localRotation = Quaternion.Euler(-gait*38f-attackPulse*22f,0,12f);
        leftForearm.localRotation = Quaternion.Euler(-attackPulse*32f,0,0);
        rightForearm.localRotation = Quaternion.Euler(-attackPulse*52f,0,0);
        leftLeg.localRotation = Quaternion.Euler(gait*34f,0,0);
        rightLeg.localRotation = Quaternion.Euler(-gait*34f,0,0);
        if (tail) tail.localRotation = Quaternion.Euler(Mathf.Sin(t*3f)*12f + specialPulse*22f,0,Mathf.Sin(t*2.2f)*15f);
        if (faction == 6 && leftWing && rightWing)
        {
            wingSoundTimer -= dt;
            if ((moveAmount > .35f || boss) && wingSoundTimer <= 0f) { Sfx.Play(Sfx.WingFlap); wingSoundTimer = boss ? 1.65f : 2.3f; }
            float flap = Mathf.Sin(t*(boss?5.8f:7.5f))* (boss?32f:23f);
            float spread = specialPulse*30f;
            leftWing.localRotation = Quaternion.Euler(0,flap*.18f,-(28f+flap+spread));
            rightWing.localRotation = Quaternion.Euler(0,-flap*.18f,28f+flap+spread);
            leftWingTip.localRotation = Quaternion.Euler(0,0,-flap*.35f);
            rightWingTip.localRotation = Quaternion.Euler(0,0,flap*.35f);
        }
        if (boss)
        {
            // Distinct boss movement profiles: heavy, deliberate motion with a faction-specific signature.
            float signature = faction==6 ? 1.8f : faction==2 ? 1.1f : faction==3 ? 2.4f : 1.5f;
            torso.localPosition = new Vector3(0,1.05f+Mathf.Sin(t*signature)*.035f,0);
            if (faction==3) head.localRotation *= Quaternion.Euler(0,Mathf.Sin(t*2.8f)*8f,0);
        }
    }
}
