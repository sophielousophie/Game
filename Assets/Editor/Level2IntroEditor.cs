using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal static class Level2IntroEditor
{
    private const string Art = "Assets/Art/Level2/Intro";
    private const string Prefabs = "Assets/Prefabs/Level2/Intro";

    internal static void Build(Transform gameplay, Transform player, Level2Layout layout)
    {
        EditorUtility.SetDirty(layout);
        Directory.CreateDirectory(Art); Directory.CreateDirectory(Prefabs);
        AssetDatabase.Refresh();
        Transform introRoot = Child(gameplay, "Level2_Introduction");
        Vector3 elevation = Vector3.up * layout.coastalElevationOffset;
        Transform Point(string name, Vector3 position)
        { Transform p = Child(introRoot, name); p.localPosition = position + elevation; return p; }
        Transform spawn = Point("WaterSpawnPoint", layout.intro.waterSpawnPosition);
        Transform surface = Point("WaterSurfacePoint", layout.intro.waterSurfacePosition);
        Transform landing = Point("LandingPoint", layout.intro.landingPosition);
        Transform cameraTarget = Child(introRoot, "IntroCameraTarget");
        cameraTarget.position = player.position;
        Animator animator = player.Find("PlayerCapsuleVisual").gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = AnimationController();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var intro = player.gameObject.AddComponent<Level2IntroController>();
        var serialized = new SerializedObject(intro);
        serialized.FindProperty("settings").boxedValue = layout.intro;
        void Reference(string field, Object value) => serialized.FindProperty(field).objectReferenceValue = value;
        Reference("waterSpawnPoint", spawn); Reference("waterSurfacePoint", surface);
        Reference("landingPoint", landing); Reference("cameraTarget", cameraTarget);
        Reference("animator", animator);
        CameraFollow2D[] cameras = gameplay.GetComponentsInChildren<CameraFollow2D>();
        SerializedProperty array = serialized.FindProperty("cameras");
        array.arraySize = cameras.Length;
        for (int i = 0; i < cameras.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = cameras[i];
        MonoBehaviour[] hazards = gameplay.parent.GetComponentsInChildren<MonoBehaviour>()
            .Where(component => component is ILevel2Resettable).ToArray();
        array = serialized.FindProperty("resetOnGameplayStart");
        array.arraySize = hazards.Length;
        for (int i = 0; i < hazards.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = hazards[i];
        foreach (string effect in new[] { "bubbles", "splash", "droplets", "foamRing", "residualDroplets" })
        {
            GameObject prefab = EffectPrefab(effect);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, introRoot);
            instance.transform.position = surface.position;
            Reference(effect, instance.GetComponent<ParticleSystem>());
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    private static Transform Child(Transform parent, string name)
    { var go = new GameObject(name); go.transform.SetParent(parent, false); return go.transform; }

    private static AnimatorController AnimationController()
    {
        string path = Art + "/Level2CapsuleIntro.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller != null) return controller;
        controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        foreach (string stateName in new[] { "Underwater", "WaterExit", "Landing", "Run" })
        {
            float duration = stateName == "Underwater" ? .3f : stateName == "WaterExit" ? .8f : stateName == "Landing" ? .2f : .6f;
            float midX = stateName == "Underwater" ? .80f : stateName == "WaterExit" ? .66f : stateName == "Landing" ? .88f : .75f;
            float midY = stateName == "Underwater" ? .54f : stateName == "WaterExit" ? .68f : stateName == "Landing" ? .45f : .59f;
            var clip = new AnimationClip { name = stateName, frameRate = 60 };
            clip.SetCurve("", typeof(Transform), "m_LocalScale.y", Curve(duration, .575f, midY, .575f));
            clip.SetCurve("", typeof(Transform), "m_LocalScale.z", Curve(duration, .75f, midX, .75f));
            // Return to the exact capsule scale at the end of every pose.
            clip.SetCurve("", typeof(Transform), "m_LocalScale.x", Curve(duration, .75f, midX, .75f));
            clip.SetCurve("", typeof(Transform), "m_LocalPosition.y", Curve(duration, 0, stateName == "Landing" ? -.10f : stateName == "Run" ? .025f : 0, 0));
            var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
            clipSettings.loopTime = stateName == "Run" || stateName == "Underwater";
            AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
            AssetDatabase.CreateAsset(clip, Art + "/" + stateName + ".anim");
            AnimatorState state = controller.layers[0].stateMachine.AddState(stateName);
            state.motion = clip; state.writeDefaultValues = false;
            if (stateName == "Run") controller.layers[0].stateMachine.defaultState = state;
        }
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static AnimationCurve Curve(float duration, float a, float b, float c) =>
        new(new Keyframe(0,a), new Keyframe(duration*.5f,b), new Keyframe(duration,c));

    private static Material ParticleMaterial(bool bubble)
    {
        string path = Art + (bubble ? "/Bubble.mat" : "/WaterParticles.mat");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 0);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0); material.SetFloat("_Cull", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "Transparent"); material.renderQueue = 3000;
        if (bubble)
        {
            string texturePath = Art + "/BubbleShape.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                texture = new Texture2D(64,64,TextureFormat.RGBA32,false) { name = "BubbleShape", wrapMode = TextureWrapMode.Clamp };
                for(int y=0;y<64;y++) for(int x=0;x<64;x++)
                {
                    float radius = new Vector2((x-31.5f)/31.5f,(y-31.5f)/31.5f).magnitude;
                    float alpha = Mathf.Clamp01(1 - Mathf.Abs(radius - .72f) / .12f);
                    texture.SetPixel(x,y,new Color(1,1,1,alpha));
                }
                texture.Apply(); AssetDatabase.CreateAsset(texture,texturePath);
            }
            material.SetTexture("_BaseMap", texture);
        }
        AssetDatabase.CreateAsset(material,path); return material;
    }

    private static Mesh ParticleMesh(bool ring)
    {
        string path = Art + (ring ? "/FoamRing.asset" : "/Droplet.asset");
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh != null) return mesh;
        mesh = new Mesh { name = ring ? "FoamRing" : "Droplet" };
        if (ring)
        {
            var vertices = new Vector3[48]; var triangles = new int[144];
            for (int i=0;i<24;i++)
            {
                float a=i*Mathf.PI*2/24;
                vertices[i*2]=new Vector3(Mathf.Cos(a)*.5f,0,Mathf.Sin(a)*.5f);
                vertices[i*2+1]=new Vector3(Mathf.Cos(a)*.42f,0,Mathf.Sin(a)*.42f);
                int n=(i+1)%24;
                int[] face={i*2,n*2,n*2+1,i*2,n*2+1,i*2+1}; Array.Copy(face,0,triangles,i*6,6);
            }
            mesh.vertices=vertices; mesh.triangles=triangles;
        }
        else
        {
            mesh.vertices=new[] { new Vector3(0,.8f,0),new Vector3(.35f,0,0),new Vector3(0,0,.35f),new Vector3(-.35f,0,0),new Vector3(0,0,-.35f),new Vector3(0,-.45f,0) };
            mesh.triangles=new[] {0,2,1,0,3,2,0,4,3,0,1,4,5,1,2,5,2,3,5,3,4,5,4,1};
        }
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh,path); return mesh;
    }

    private static GameObject EffectPrefab(string name)
    {
        string path = Prefabs + "/" + name + ".prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        bool bubble=name=="bubbles", ring=name=="foamRing", residual=name=="residualDroplets";
        var main=ps.main;
        main.playOnAwake=false; main.loop=false;
        main.duration=bubble ? .3f : residual ? .8f : .1f;
        main.startLifetime=ring ? new ParticleSystem.MinMaxCurve(.65f) : new ParticleSystem.MinMaxCurve(.35f,.7f);
        main.startSpeed=ring ? new ParticleSystem.MinMaxCurve(0) : new ParticleSystem.MinMaxCurve(bubble ? .6f : residual ? .2f : 2f, bubble ? 1.1f : residual ? .6f : 4.5f);
        main.startSize=new ParticleSystem.MinMaxCurve(bubble ? .06f : .10f, bubble ? .16f : .28f);
        main.startColor=new ParticleSystem.MinMaxGradient(new Color(.35f,.78f,.96f,.85f),new Color(.94f,.99f,1f,1f));
        main.gravityModifier=bubble || ring ? 0f : .65f;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.maxParticles=128;
        var emission=ps.emission;
        emission.rateOverTime=bubble ? 45f : residual ? 24f : 0;
        if(!bubble && !residual) emission.SetBursts(new[]{new ParticleSystem.Burst(0, (short)(ring ? 1 : name=="splash" ? 55 : 38))});
        var shape=ps.shape; shape.enabled=!ring;
        shape.shapeType=ParticleSystemShapeType.Cone; shape.angle=bubble ? 8f : 48f;
        shape.radius=bubble ? .28f : residual ? .18f : .32f; shape.rotation=new Vector3(-90,0,0);
        var color=ps.colorOverLifetime; color.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.08f),new GradientAlphaKey(.8f,.55f),new GradientAlphaKey(0,1)});
        color.color=gradient;
        var size=ps.sizeOverLifetime; size.enabled=true;
        size.size=ring ? new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,4,1,18))
            : new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,.25f));
        var renderer=go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=ParticleMaterial(bubble);
        if(!bubble) {renderer.renderMode=ParticleSystemRenderMode.Mesh; renderer.mesh=ParticleMesh(ring); renderer.alignment=ParticleSystemRenderSpace.World;}
        renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
        var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);
        Object.DestroyImmediate(go); return prefab;
    }
}
