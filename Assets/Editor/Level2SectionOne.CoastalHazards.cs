using System;
using UnityEditor;
using UnityEngine;
using Group = Level2Layout.Group;

internal static partial class Level2SectionOne
{
    internal const float CrumbleLeft = 45.4f;
    internal const float CrumbleRight = 47.6f;

    private static void AddCoastalHazards(Level2Layout layout)
    {
        Level2Layout.Section beach = layout.sections[0];
        beach.elements.RemoveAll(e => e.name.StartsWith("CoastalHazard_", StringComparison.Ordinal)
            || e.name == "Rock_01_FirstJump" || e.name == "Shell_01_PLACEHOLDER" || e.name == "CoastalGround_AfterCrumble");
        GameObject shell = CreateSnappingShell();
        using (var contents = new PrefabUtility.EditPrefabContentsScope(AssetDatabase.GetAssetPath(shell)))
        {
            BoxCollider2D mouth = contents.prefabContentsRoot.GetComponent<BoxCollider2D>();
            mouth.size = new Vector2(0.42f, 0.16f);
            mouth.offset = new Vector2(0, 0.10f);
        }
        Add(beach, Group.Hazards, "CoastalHazard_Shell_First", shell, 18.5f, 1.5f);
        Add(beach, Group.Hazards, "CoastalHazard_Crab_First", CreateCoastalCrab(), 26f, 1.5f);
        Add(beach, Group.Hazards, "CoastalHazard_Shell_Combo", shell, 38.5f, 1.5f);
        GameObject bubble = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/Bubble_3D_PLACEHOLDER.prefab");
        Add(beach, Group.Hazards, "CoastalHazard_Bubble_Combo", bubble, 38.5f, 3.85f);
        Add(beach, Group.Gameplay, "CoastalHazard_CrumblingGround", CreateCrumblingGround(), 46.5f, 1.5f);
        using (var contents = new PrefabUtility.EditPrefabContentsScope($"{Prefabs}/CrumblingGround.prefab"))
            contents.prefabContentsRoot.transform.Find("FallDanger").localPosition = new Vector3(0, -1.6f, 0);
        Level2Layout.Element firstBubble = beach.elements.Find(e => e.name == "Bubble_01_PLACEHOLDER");
        if (firstBubble != null) firstBubble.position.x = 33f;
        Level2Layout.Element puddle = beach.elements.Find(e => e.name == "Puddle_01_PLACEHOLDER");
        if (puddle != null) puddle.position.x = 52f;
        Level2Layout.Element wave = beach.elements.Find(e => e.name == "FishWave_01_PLACEHOLDER");
        if (wave != null) wave.position.x = 56.5f;
        foreach (Level2Layout.Element element in beach.elements)
        {
            bool nearHazard = Mathf.Abs(element.position.x - 18.5f) < 1.2f || Mathf.Abs(element.position.x - 26f) < 1.6f
                || Mathf.Abs(element.position.x - 38.5f) < 1.2f || Mathf.Abs(element.position.x - 46.5f) < 1.8f;
            if (nearHazard && element.group == Group.Decor_Proche
                && (element.name.Contains("Grass") || element.name.Contains("Meadow") || element.name.Contains("plant")
                    || element.name.Contains("Bush") || element.name.Contains("Shrub"))) element.position.z = 2f;
        }
        Level2Layout.Element ground = beach.elements.Find(e => e.name == "CoastalGround");
        ground.position.x = (8.8f + CrumbleLeft) * 0.5f;
        ground.scale.x = CrumbleLeft - 8.8f;
        Add(beach, Group.Gameplay, "CoastalGround_AfterCrumble", ground.prefab,
            (CrumbleRight + CoastalSectionLength) * 0.5f, 1.5f,
            scale: new Vector3(CoastalSectionLength - CrumbleRight, 1f, 1f));
        using (var contents = new PrefabUtility.EditPrefabContentsScope($"{Prefabs}/CoastalWalkableSurface.prefab"))
        {
            GameObject root = contents.prefabContentsRoot;
            root.GetComponent<EdgeCollider2D>().points = PondEntryPoints();
            Transform right = root.transform.Find("AfterCrumble");
            if (right == null)
            {
                right = new GameObject("AfterCrumble", typeof(EdgeCollider2D)).transform;
                right.SetParent(root.transform, false);
            }
            right.GetComponent<EdgeCollider2D>().points = new[]
            {
                new Vector2(CrumbleRight, 1.5f), new Vector2(CoastalSectionLength, 1.5f)
            };
        }
        // Keep the animated sea's shoreline continuous across the new opening.
        EditorUtility.SetDirty(layout);
    }

    private static GameObject CreateSnappingShell() => Prefab("SnappingShell", root =>
    {
        root.layer = 2; // Excluded from the player's ground probe, but still collides with the player.
        var box = root.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.42f, 0.16f);
        box.offset = new Vector2(0, 0.10f);
        root.AddComponent<LethalContact2D>().Dangerous = false;
        Color coral = new Color(0.88f, 0.36f, 0.38f);
        Primitive(root.transform, "LowerShell", PrimitiveType.Sphere, new Vector3(0, 0.11f, 0),
            new Vector3(1.02f, 0.22f, 0.78f), coral);
        Primitive(root.transform, "Mouth", PrimitiveType.Sphere, new Vector3(0, 0.19f, -0.025f),
            new Vector3(0.86f, 0.05f, 0.67f), new Color(0.25f, 0.08f, 0.13f));
        Transform jaw = ChildVisual(root.transform, "UpperJaw", new Vector3(-0.44f, 0.22f, 0));
        Primitive(jaw, "UpperShell", PrimitiveType.Sphere, new Vector3(0.44f, 0.05f, 0),
            new Vector3(1.02f, 0.20f, 0.78f), new Color(1f, 0.60f, 0.56f));
        for (int i = 0; i < 5; i++)
        {
            float x = 0.14f + i * 0.15f;
            Primitive(jaw, $"UpperTooth_{i}", PrimitiveType.Cube, new Vector3(x, -0.055f, -0.27f),
                new Vector3(0.07f, 0.10f, 0.09f), new Color(1f, 0.95f, 0.78f));
            Primitive(root.transform, $"LowerTooth_{i}", PrimitiveType.Cube,
                new Vector3(x - 0.44f, 0.23f, -0.29f), new Vector3(0.07f, 0.08f, 0.09f), new Color(1f, 0.95f, 0.78f));
            Primitive(jaw, $"Ridge_{i}", PrimitiveType.Sphere, new Vector3(x, 0.14f, 0),
                new Vector3(0.04f, 0.05f, 0.67f), coral);
        }
        var settings = new SerializedObject(root.AddComponent<SnappingShell>());
        settings.FindProperty("upperJaw").objectReferenceValue = jaw;
        settings.ApplyModifiedPropertiesWithoutUndo();
        jaw.localRotation = Quaternion.Euler(0, 0, 32);
    });

    private static GameObject CreateCoastalCrab() => Prefab("CoastalCrab", root =>
    {
        root.layer = 2;
        Rigidbody2D body = root.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var hit = root.AddComponent<BoxCollider2D>();
        hit.isTrigger = true;
        hit.size = new Vector2(0.78f, 0.42f);
        hit.offset = new Vector2(0, 0.25f);
        root.AddComponent<LethalContact2D>();
        Color red = new Color(0.90f, 0.27f, 0.12f);
        Primitive(root.transform, "Carapace", PrimitiveType.Sphere, new Vector3(0, 0.26f, 0), new Vector3(0.78f, 0.36f, 0.55f), red);
        Primitive(root.transform, "Belly", PrimitiveType.Sphere, new Vector3(0, 0.19f, -0.11f),
            new Vector3(0.62f, 0.17f, 0.45f), new Color(1f, 0.67f, 0.3f));
        var settings = new SerializedObject(root.AddComponent<CoastalCrab>());
        SerializedProperty legs = settings.FindProperty("legs"), claws = settings.FindProperty("claws");
        legs.arraySize = 6;
        claws.arraySize = 2;
        for (int side = 0; side < 2; side++)
        {
            float sign = side == 0 ? -1 : 1;
            for (int i = 0; i < 3; i++)
            {
                Transform leg = ChildVisual(root.transform, $"Leg_{side}_{i}", new Vector3(sign * 0.25f, 0.19f, -0.20f + i * 0.17f));
                Primitive(leg, "Segment", PrimitiveType.Capsule, new Vector3(sign * 0.13f, -0.07f, 0),
                    new Vector3(0.065f, 0.16f, 0.065f), red);
                leg.GetChild(0).localRotation = Quaternion.Euler(0, 0, sign * -55);
                legs.GetArrayElementAtIndex(side * 3 + i).objectReferenceValue = leg;
            }
            Transform claw = ChildVisual(root.transform, $"Claw_{side}", new Vector3(sign * 0.46f, 0.32f, -0.1f));
            Primitive(claw, "Palm", PrimitiveType.Sphere, new Vector3(sign * 0.04f, 0.07f, 0), new Vector3(0.25f, 0.23f, 0.20f), red);
            for (int finger = 0; finger < 2; finger++)
                Primitive(claw, $"Pincer_{finger}", PrimitiveType.Capsule,
                    new Vector3(sign * (0.015f + finger * 0.10f), 0.22f, 0), new Vector3(0.07f, 0.10f, 0.08f), red);
            claws.GetArrayElementAtIndex(side).objectReferenceValue = claw;
            Primitive(root.transform, $"EyeStalk_{side}", PrimitiveType.Cylinder,
                new Vector3(sign * 0.18f, 0.49f, -0.13f), new Vector3(0.045f, 0.1f, 0.045f), red);
            Primitive(root.transform, $"Eye_{side}", PrimitiveType.Sphere,
                new Vector3(sign * 0.18f, 0.59f, -0.16f), Vector3.one * 0.11f, Color.white);
            Primitive(root.transform, $"Pupil_{side}", PrimitiveType.Sphere,
                new Vector3(sign * 0.18f + 0.018f, 0.59f, -0.21f), Vector3.one * 0.055f, new Color(0.08f, 0.07f, 0.07f));
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
    });

    private static GameObject CreateCrumblingGround() => Prefab("CrumblingGround", root =>
    {
        BoxCollider2D surface = root.AddComponent<BoxCollider2D>();
        surface.size = new Vector2(CrumbleRight - CrumbleLeft, 0.22f);
        surface.offset = new Vector2(0, -0.11f);
        Transform slab = ChildVisual(root.transform, "Slab", Vector3.zero);
        Primitive(slab, "Earth", PrimitiveType.Cube, new Vector3(0, -0.20f, 0.65f),
            new Vector3(2.2f, 0.4f, 4.1f), new Color(0.50f, 0.33f, 0.22f));
        Primitive(slab, "Grass", PrimitiveType.Cube, new Vector3(0, -0.04f, 0.65f),
            new Vector3(2.2f, 0.08f, 4.13f), new Color(0.36f, 0.64f, 0.25f));
        Transform cracks = ChildVisual(root.transform, "Cracks", Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            Transform crack = ChildVisual(cracks, $"Fissure_{i}", new Vector3(-0.86f + i * 0.24f, 0.005f, -0.4f + i % 3 * 0.7f));
            crack.localRotation = Quaternion.Euler(0, i % 2 == 0 ? 25 : -25, 0);
            Primitive(crack, "DarkSeam", PrimitiveType.Cube, Vector3.zero,
                new Vector3(0.035f, 0.014f, 1.2f), new Color(0.19f, 0.13f, 0.08f));
        }
        Transform danger = ChildVisual(root.transform, "FallDanger", new Vector3(0, -1.6f, 0));
        danger.gameObject.layer = 2;
        var fall = danger.gameObject.AddComponent<BoxCollider2D>();
        fall.isTrigger = true;
        fall.size = new Vector2(2.18f, 0.55f);
        danger.gameObject.AddComponent<LethalContact2D>();
        var settings = new SerializedObject(root.AddComponent<CrumblingGround>());
        settings.FindProperty("slab").objectReferenceValue = slab;
        settings.FindProperty("cracks").objectReferenceValue = cracks;
        settings.ApplyModifiedPropertiesWithoutUndo();
    });

    private static Transform ChildVisual(Transform parent, string name, Vector3 position)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = position;
        return child;
    }

    [MenuItem("Tools/Ponyo/Build coastal hazards")]
    private static void ApplyCoastalHazards()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        Level2Layout layout = LoadOrCreate();
        AddCoastalHazards(layout);
        AssetDatabase.SaveAssets();
        Level2Builder.Build();
        Debug.Log("COASTAL_HAZARDS_OK shells=2 crabs=1 crumbleGap=2.2 comboX=38.5");
    }
}
