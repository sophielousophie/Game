using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Group = Level2Layout.Group;
using Object = UnityEngine.Object;

internal static partial class Level2SectionOne
{
    private const string NatureArt = "Assets/Art/Level2/CoastalNature";
    private static readonly Dictionary<string, Mesh[]> NatureMeshes = new();
    private static readonly Dictionary<string, Material> NatureMaterials = new();

    [MenuItem("Tools/Ponyo/Refine natural coast and pond")]
    internal static void RefineNaturalCoast()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before rebuilding the coast.");
        Level2Layout layout = LoadOrCreate();
        ApplyNaturalCoast(layout);
        EditorUtility.SetDirty(layout);
        AssetDatabase.SaveAssets();
        Level2Builder.Build();
        Debug.Log("NATURAL_COAST_OK layered=13 pines=12 pondProps=30 islands=8 pondStart=true");
    }

    private static void ApplyNaturalCoast(Level2Layout layout)
    {
        ImportNaturePack("Layered");
        ImportNaturePack("Pines");
        ImportNaturePack("Pond");
        Level2Layout.Section beach = layout.sections[0];
        beach.elements.RemoveAll(e => e.name.StartsWith("NaturalCoast_", StringComparison.Ordinal));
        GameObject seaRocks = NaturalSeaRocks();
        int islandIndex = 0;
        foreach (Level2Layout.Element element in beach.elements)
        {
            if (element.name.StartsWith("Sea_", StringComparison.Ordinal)
                && (element.prefab.name == "SeaWaterRocks" || element.prefab.name == "NaturalSeaRocks"))
            {
                element.prefab = seaRocks;
                element.position.y = SeaTileOriginY(seaRocks);
            }
            if (element.name.StartsWith("CoastIsland_", StringComparison.Ordinal)
                && element.name != "CoastIsland_FarEastShoal")
                element.prefab = NaturalIsland(islandIndex++ % 4);
            else if (element.name.StartsWith("SteppeBackdrop_", StringComparison.Ordinal)
                || element.name.StartsWith("SteppeSeaRock_", StringComparison.Ordinal))
            {
                MeshFilter cliff = element.prefab.GetComponentsInChildren<MeshFilter>(true)
                    .First(f => f.name == "OriginalCliff");
                element.prefab = NaturalSteppe(cliff.sharedMesh, cliff.GetComponent<Renderer>().sharedMaterial,
                    element.name.StartsWith("SteppeBackdrop_", StringComparison.Ordinal));
            }
        }
        EnrichLandmark("Island_HouseShoal", 371, 32);
        EnrichLandmark("LighthouseCliff", 673, 36);
        AddCliffShore(beach);
        AddPondStart(beach);
    }

    // Refresh only the prefabs owned by this recipe, preserving their GUIDs and scene references.
    private static GameObject NaturePrefab(string name, Action<GameObject> configure)
    {
        string path = $"{Prefabs}/{name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return Prefab(name, configure);
        using (var contents = new PrefabUtility.EditPrefabContentsScope(path))
        {
            GameObject root = contents.prefabContentsRoot;
            foreach (Transform child in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            configure(root);
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static GameObject NaturalSeaRocks() => NaturePrefab("NaturalSeaRocks", root =>
    {
        GameObject water = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/SeaWater.prefab");
        GameObject copy = (GameObject)PrefabUtility.InstantiatePrefab(water);
        PrefabUtility.UnpackPrefabInstance(copy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (Transform child in copy.transform.Cast<Transform>().ToArray()) child.SetParent(root.transform, false);
        Object.DestroyImmediate(copy);
        float waterY = root.transform.Find("TexturedWaterSurface").GetComponent<MeshFilter>().sharedMesh.bounds.center.y;
        NatureProp(root.transform, "Pond", 9, new Vector3(-.6f, waterY - .35f, .3f), new Vector3(2.8f, 1.12f, 2.2f), 21);
        NatureProp(root.transform, "Pond", 13, new Vector3(1.0f, waterY - .25f, -.55f), new Vector3(2.1f, .66f, 1.6f), -31);
    });

    private static void ImportNaturePack(string pack)
    {
        CliffData data = JsonUtility.FromJson<CliffData>(File.ReadAllText($"{NatureArt}/{pack}/Geometry.json"));
        var meshes = new List<Mesh>();
        foreach (CliffPart part in data.parts)
        {
            string path = $"{NatureArt}/{pack}/{part.name}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = part.name };
                if (part.vertices.Length / 3 > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = Enumerable.Range(0, part.vertices.Length / 3).Select(i =>
                    new Vector3(part.vertices[i * 3], part.vertices[i * 3 + 1], part.vertices[i * 3 + 2])).ToArray();
                mesh.normals = Enumerable.Range(0, part.normals.Length / 3).Select(i =>
                    new Vector3(part.normals[i * 3], part.normals[i * 3 + 1], part.normals[i * 3 + 2])).ToArray();
                mesh.uv = Enumerable.Range(0, part.uv.Length / 2).Select(i =>
                    new Vector2(part.uv[i * 2], part.uv[i * 2 + 1])).ToArray();
                mesh.triangles = part.triangles;
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
            }
            meshes.Add(mesh);
        }
        string materialPath = $"{NatureArt}/{pack}/OriginalPalette.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{NatureArt}/{pack}/Palette.png");
        material.color = Color.white;
        material.SetFloat("_Smoothness", 0f);
        material.SetFloat("_Cull", 0f);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        NatureMeshes[pack] = meshes.ToArray();
        NatureMaterials[pack] = material;
    }

    private static Material TerrainGrass => AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/CoastalGround.prefab")
        .transform.Find("GrassCap").GetComponent<Renderer>().sharedMaterial;

    private static GameObject NatureProp(Transform parent, string pack, int index, Vector3 position,
        Vector3 size, float yaw = 0f, string name = null)
    {
        Mesh mesh = NatureMeshes[pack][index];
        var prop = new GameObject(name ?? $"{pack}_{index:00}", typeof(MeshFilter), typeof(MeshRenderer));
        prop.transform.SetParent(parent, false);
        prop.transform.localPosition = position;
        prop.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 bounds = mesh.bounds.size;
        prop.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, size.z / bounds.z);
        prop.GetComponent<MeshFilter>().sharedMesh = mesh;
        prop.GetComponent<MeshRenderer>().sharedMaterial = NatureMaterials[pack];
        return prop;
    }

    // All pieces are independent original meshes: overlap foundations, expose staggered terraces.
    private static GameObject NaturalIsland(int variant) => NaturePrefab($"NaturalIsland_{variant:00}", root =>
    {
        int[] layers = { 3, 6, 11, 4 };
        NatureProp(root.transform, "Layered", layers[variant], new Vector3(-1.5f, -1.1f, 0.8f),
            new Vector3(7.5f, 4.0f + variant * 0.22f, 6.0f), 17f + variant * 41);
        NatureProp(root.transform, "Layered", (layers[variant] + 4) % 13, new Vector3(2.4f, -0.75f, -0.25f),
            new Vector3(5.7f, 2.6f + variant * 0.17f, 4.5f), -31f + variant * 17);
        Mesh steppe = AssetDatabase.LoadAssetAtPath<Mesh>($"{CliffArt}/Cliff_{new[] { 6, 2, 15, 17 }[variant]:00}.asset");
        AddOriginalRock(root.transform, steppe,
            AssetDatabase.LoadAssetAtPath<Material>($"{CliffArt}/SteppeCliff.mat"),
            new Vector3(-0.5f, -0.65f, -1.25f), new Vector3(10.3f, 1.8f, 4.7f), variant * -19f);
        AddTerraceGrass(root, $"Island_{variant:00}", .65f);
        ScatterNature(root, 801 + variant, 100, 21, .45f, 1.8f, 2.7f);
    });

    private static GameObject AddOriginalRock(Transform parent, Mesh mesh, Material material,
        Vector3 position, Vector3 size, float yaw)
    {
        var prop = new GameObject("OriginalCliff", typeof(MeshFilter), typeof(MeshRenderer));
        prop.transform.SetParent(parent, false);
        prop.transform.localPosition = position;
        prop.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        prop.transform.localScale = new Vector3(size.x / mesh.bounds.size.x,
            size.y / mesh.bounds.size.y, size.z / mesh.bounds.size.z);
        prop.GetComponent<MeshFilter>().sharedMesh = mesh;
        prop.GetComponent<MeshRenderer>().sharedMaterial = material;
        return prop;
    }

    private static GameObject NaturalSteppe(Mesh mesh, Material material, bool wooded) =>
        NaturePrefab($"Natural_{mesh.name}_{(wooded ? "Wooded" : "SeaRock")}", root =>
        {
            AddOriginalRock(root.transform, mesh, material, Vector3.zero, mesh.bounds.size, 0);
            AddTerraceGrass(root, $"{mesh.name}_{wooded}", 6.6f);
            ScatterNature(root, 1203 + mesh.vertexCount, wooded ? 110 : 55, wooded ? 28 : 3,
                7.1f, wooded ? 1.8f : 1.4f, wooded ? 3f : 2f);
        });

    private readonly struct NatureFace
    {
        public readonly Vector3 a, b, c;
        public readonly float area;
        public NatureFace(Vector3 a, Vector3 b, Vector3 c)
        { this.a = a; this.b = b; this.c = c; area = Vector3.Cross(b - a, c - a).magnitude * .5f; }
    }

    private static List<NatureFace> TerrainFaces(GameObject root, float minimumHeight)
    {
        var faces = new List<NatureFace>();
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null || filter.name == "TerraceGrass" ||
                filter.GetComponentsInParent<Transform>(true).Any(t => t.name == "PackNature")) continue;
            // Ignore vegetation, buildings, and tower meshes when dressing existing landmarks.
            string meshName = filter.sharedMesh.name;
            bool allowed = filter.name == "OriginalCliff" || filter.name.StartsWith("Layered_")
                || meshName.Contains("rocks-low") || meshName.Contains("TerrainGrass")
                || filter.name == "SmallPond_Complete"
                || filter.name == "Cube_0" || filter.name == "Cube.006_0";
            if (!allowed) continue;
            Matrix4x4 matrix = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            Vector3[] v = filter.sharedMesh.vertices;
            int[] triangles = filter.sharedMesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = matrix.MultiplyPoint3x4(v[triangles[i]]);
                Vector3 b = matrix.MultiplyPoint3x4(v[triangles[i + 1]]);
                Vector3 c = matrix.MultiplyPoint3x4(v[triangles[i + 2]]);
                if (Mathf.Min(a.y, b.y, c.y) < minimumHeight || Vector3.Cross(b - a, c - a).normalized.y < .72f) continue;
                faces.Add(new NatureFace(a, b, c));
            }
        }
        return faces;
    }

    private static bool SurfaceAt(List<NatureFace> faces, float x, float z, out float height)
    {
        height = float.NegativeInfinity;
        foreach (NatureFace f in faces)
        {
            Vector3 ab = f.b - f.a, ac = f.c - f.a;
            float det = ab.x * ac.z - ac.x * ab.z;
            if (Mathf.Abs(det) < .00001f) continue;
            float u = ((x - f.a.x) * ac.z - ac.x * (z - f.a.z)) / det;
            float v = (ab.x * (z - f.a.z) - (x - f.a.x) * ab.z) / det;
            if (u >= 0 && v >= 0 && u + v <= 1)
                height = Mathf.Max(height, f.a.y + u * ab.y + v * ac.y);
        }
        return !float.IsNegativeInfinity(height);
    }

    private static void AddTerraceGrass(GameObject root, string id, float minimumHeight)
    {
        List<NatureFace> faces = TerrainFaces(root, minimumHeight);
        var v = new List<Vector3>();
        var indices = new List<int>();
        foreach (NatureFace f in faces)
        {
            int first = v.Count;
            v.AddRange(new[] { f.a + Vector3.up * .012f, f.b + Vector3.up * .012f, f.c + Vector3.up * .012f });
            indices.AddRange(new[] { first, first + 1, first + 2 });
        }
        string path = $"{NatureArt}/{id}_Grass.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool create = mesh == null;
        if (create) mesh = new Mesh { name = id + "_Grass" };
        else mesh.Clear();
        mesh.SetVertices(v); mesh.SetTriangles(indices, 0); mesh.RecalculateNormals();
        if (create) AssetDatabase.CreateAsset(mesh, path);
        else EditorUtility.SetDirty(mesh);
        var cap = new GameObject("TerraceGrass", typeof(MeshFilter), typeof(MeshRenderer));
        cap.transform.SetParent(root.transform, false);
        cap.GetComponent<MeshFilter>().sharedMesh = mesh;
        cap.GetComponent<MeshRenderer>().sharedMaterial = TerrainGrass;
    }

    private static void ScatterNature(GameObject root, int seed, int count, int trees, float minimumHeight,
        float treeMin, float treeMax, bool landmark = false)
    {
        List<NatureFace> faces = TerrainFaces(root, minimumHeight);
        if (faces.Count == 0) throw new InvalidOperationException("No plantable terraces: " + root.name);
        Transform nature = new GameObject("PackNature").transform;
        nature.SetParent(root.transform, false);
        var rng = new System.Random(seed);
        var treePositions = new List<Vector3>();
        var positions = new List<Vector3>();
        float totalArea = faces.Sum(f => f.area);
        for (int attempt = 0; attempt < count * 50 && positions.Count < count; attempt++)
        {
            float selected = (float)rng.NextDouble() * totalArea;
            NatureFace face = faces[faces.Count - 1];
            foreach (NatureFace f in faces) { selected -= f.area; if (selected <= 0) { face = f; break; } }
            float u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
            if (u + v > 1) { u = 1 - u; v = 1 - v; }
            Vector3 p = face.a + u * (face.b - face.a) + v * (face.c - face.a);
            if (root.name.Contains("StartingPond") && p.z < 2.1f) continue;
            // Reject covered terraces so no plants stick through another cliff.
            if (!SurfaceAt(faces, p.x, p.z, out float top) || Mathf.Abs(p.y - top) > .08f) continue;
            if (positions.Any(q => new Vector2(q.x - p.x, q.z - p.z).sqrMagnitude < .10f)) continue;
            if (landmark && (root.name.Contains("House") && p.x > -3.3f && p.x < .1f && p.z < 1.1f && p.z > -1.7f
                || root.name.Contains("Lighthouse") && p.x > -.9f && p.x < 1.8f && p.z > -1.5f && p.z < 1.5f)) continue;
            float yaw = rng.Next(360);
            if (treePositions.Count < trees)
            {
                if (treePositions.Any(q => new Vector2(q.x - p.x, q.z - p.z).sqrMagnitude < 1.2f)) continue;
                // UV swatches in the supplied GLB: 1/5/9 deep green, 2/6/10 light green, 3/7/11 orange.
                int tint = treePositions.Count % 10 == 8 ? 3 : treePositions.Count % 3 == 0 ? 1 : 2;
                int index = (treePositions.Count % 3) * 4 + tint;
                float height = Mathf.Lerp(treeMin, treeMax, (float)rng.NextDouble());
                Vector3 size = NatureMeshes["Pines"][index].bounds.size * height;
                NatureProp(nature, "Pines", index, p - Vector3.up * .025f, size, yaw,
                    tint == 3 ? "Pine_Orange" : tint == 1 ? "Pine_DeepGreen" : "Pine_LightGreen");
                treePositions.Add(p);
            }
            else
            {
                int kind = positions.Count % 8;
                int index = new[] { 19, 28, 29, 18, 17, 12, 13, 19 }[kind];
                float height = kind == 4 ? .14f : kind == 5 || kind == 6 ? .18f + (float)rng.NextDouble() * .25f
                    : .24f + (float)rng.NextDouble() * .22f;
                NatureProp(nature, "Pond", index, p - Vector3.up * .015f,
                    NatureMeshes["Pond"][index].bounds.size * height, yaw);
            }
            positions.Add(p);
        }
    }

    private static void EnrichLandmark(string name, int seed, int count)
    {
        using var contents = new PrefabUtility.EditPrefabContentsScope($"{Prefabs}/{name}.prefab");
        GameObject root = contents.prefabContentsRoot;
        Transform old = root.transform.Find("PackNature");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        ScatterNature(root, seed, count, 5, name.Contains("House") ? .4f : 2.7f, 1.1f, 1.8f, true);
    }

    private static void AddCliffShore(Level2Layout.Section beach)
    {
        // Bury the cliff foundations below the sea. Keep all tops below the existing walkable cap.
        for (int i = 0; i < 18; i++)
        {
            float start = 8.8f + i * 4.1f;
            float end = Mathf.Min(start + 4.4f, CoastalSectionLength);
            if (start >= CoastalSectionLength) break;
            if (start < CrumbleRight && end > CrumbleLeft)
            {
                if (start < CrumbleLeft) AddPiece(start, CrumbleLeft, i);
                if (end > CrumbleRight) AddPiece(CrumbleRight, end, i + 30);
            }
            else AddPiece(start, end, i);
        }
        void AddPiece(float start, float end, int i)
        {
            if (end - start < .15f) return;
            GameObject piece = NaturePrefab($"NaturalShoreCliff_{i:00}", root =>
            {
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{CliffArt}/Cliff_{new[] { 18, 9, 13, 7, 16 }[i % 5]:00}.asset");
                AddOriginalRock(root.transform, mesh,
                    AssetDatabase.LoadAssetAtPath<Material>($"{CliffArt}/SteppeCliff.mat"),
                    new Vector3(0, -2.9f, 0), new Vector3(end - start, 2.72f, 2.1f),
                    Mathf.Approximately(end, CrumbleLeft) || Mathf.Approximately(start, CrumbleRight)
                        ? 0f : new[] { -12, 17, -23, 8, 25 }[i % 5]);
            });
            Add(beach, Group.Decor_Proche, $"NaturalCoast_FrontCliff_{i:00}", piece,
                (start + end) * .5f, 1.5f, -1.44f);
        }
    }

    private static void AddPondStart(Level2Layout.Section beach)
    {
        beach.elements.RemoveAll(e => e.name == "NaturalCoast_StartingPond");
        // The lower basin lies on the playable Z=0 lane. Its waterfall is seen
        // in profile, and a continuous shallow floor leads out over the bank.
        Level2Layout.Element stairs = beach.elements.Find(e => e.name == "CoastalStairs");
        stairs.prefab = NaturePrefab("NaturalPondPath", root =>
        {
            // A closed embankment underneath the stones removes gaps into the open sea.
            var path = new GameObject("PondPathFoundation", typeof(MeshFilter), typeof(MeshRenderer));
            path.transform.SetParent(root.transform, false);
            path.GetComponent<MeshFilter>().sharedMesh = PondPathFoundation();
            path.GetComponent<MeshRenderer>().sharedMaterial = Level2CoastalFronts.LoadMaterial("CoastalMossyStone");
            for (int i = 0; i < 9; i++)
            {
                float worldX = 4.85f + i * .46f;
                float top = PondWalkHeight(worldX);
                // Local root is the old stair origin (4.4,-.9,.0).
                NatureProp(root.transform, "Pond", i % 2 == 0 ? 12 : 13,
                    new Vector3(worldX - 4.4f, top + .9f - .28f, .45f),
                    new Vector3(.78f, .27f, 2.7f), i % 2 * 180);
            }
        });
        GameObject pond = NaturePrefab("NaturalStartingPond", root =>
        {
            // The complete waterfall/basin sits behind the playable lane. Keep
            // its original closed geometry instead of clipping the front bank.
            NatureProp(root.transform, "Pond", 20, new Vector3(-1.4f, -.766f, 3.55f),
                NatureMeshes["Pond"][20].bounds.size * 2.8f, 270, "SmallPond_Complete");
            // A submerged rock bed supports the water surface all the way to
            // the enclosing banks; no exposed floating sheet at the front.
            NatureProp(root.transform, "Pond", 0, new Vector3(0f, -.45f, 0f),
                new Vector3(4.2f, .75f, 6.4f), 0, "PondBasinBed");
            // Low, overlapping stones enclose the shallow playable extension.
            // Tops stay below the character's head; the right bank meets the
            // walkable exit rather than leaving an open edge into the sea.
            for (int i = 0; i < 7; i++)
            {
                float x = -1.72f + i * .55f;
                NatureProp(root.transform, "Pond", i % 2 == 0 ? 11 : 14,
                    new Vector3(x, -.35f, -2.65f + Mathf.Sin(i * 1.8f) * .07f),
                    new Vector3(.98f, 1.16f + i % 2 * .04f, 1.10f), i * 31, "PondFrontBank");
            }
            for (int i = 0; i < 7; i++)
            {
                float z = -2.4f + i * .82f;
                NatureProp(root.transform, "Pond", i % 2 == 0 ? 14 : 11,
                    new Vector3(1.48f, -.15f, z), new Vector3(.98f, .98f, 1.20f),
                    i * 37, "PondRightBank");
                if (i < 5)
                    NatureProp(root.transform, "Pond", i % 2 == 0 ? 11 : 14,
                        new Vector3(-1.72f, -.15f, z), new Vector3(.98f, 1.00f, 1.20f),
                        -i * 43, "PondLeftBank");
            }
            // Curve the exposed front bank back into the original waterfall
            // rock, with overlapping volumes instead of an abrupt free end.
            Vector3[] connection = {
                new(-2.27f, -.35f, -2.50f), new(-2.82f, -.35f, -2.05f),
                new(-3.37f, -.35f, -1.30f), new(-3.75f, -.35f, -.30f)
            };
            for (int i = 0; i < connection.Length; i++)
                NatureProp(root.transform, "Pond", i % 2 == 0 ? 14 : 11,
                    connection[i], new Vector3(1.15f, 1.18f + i * .07f, 1.45f),
                    17 + i * 27, "PondBankConnection");
            // Keep the source rock palette, but match the darker side of the
            // main pond rock without recolouring the source pack or other props.
            string bankMaterialPath = NatureArt + "/PondBankRock.mat";
            Material bankMaterial = AssetDatabase.LoadAssetAtPath<Material>(bankMaterialPath);
            if (bankMaterial == null)
            {
                bankMaterial = new Material(NatureMaterials["Pond"]) { name = "PondBankRock" };
                AssetDatabase.CreateAsset(bankMaterial, bankMaterialPath);
            }
            bankMaterial.color = new Color(.78f, .78f, .78f, 1f);
            EditorUtility.SetDirty(bankMaterial);
            foreach (MeshRenderer rock in root.GetComponentsInChildren<MeshRenderer>())
                if (rock.name == "PondFrontBank" || rock.name == "PondRightBank"
                    || rock.name == "PondLeftBank" || rock.name == "PondBankConnection"
                    || rock.name == "PondBasinBed")
                    rock.sharedMaterial = bankMaterial;
            // Low bank ties the pond's right shore into the raised coastal path.
            NatureProp(root.transform, "Pond", 27, new Vector3(3.9f, 1.12f, 1.0f),
                new Vector3(2.7f, .35f, 3.2f), 12, "PondOutletBank");
            GameObject pool = NatureProp(root.transform, "Pond", 6, new Vector3(0f, .65f, 0f),
                new Vector3(5.8f, .035f, 3.2f), 90, "ShallowPondWater");
            string waterPath = NatureArt + "/PondWater.mat";
            Material water = AssetDatabase.LoadAssetAtPath<Material>(waterPath);
            if (water == null)
            {
                water = new Material(AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/Art/Level2/Terrain/SurfaceTextures/CoastalWater.mat"));
                water.name = "PondWater";
                water.SetFloat("_WaveHeight", .018f);
                water.SetFloat("_WaveTileSize", 5f);
                water.SetVector("_ShoreBounds", new Vector4(-1000, -1000, .01f, .01f));
                AssetDatabase.CreateAsset(water, waterPath);
            }
            pool.GetComponent<MeshRenderer>().sharedMaterial = water;
            for (int i = 0; i < 5; i++)
                NatureProp(root.transform, "Pond", i % 2 == 0 ? 22 : 23,
                      new Vector3(-1.2f + i * .52f, .68f, i % 2 == 0 ? 1.6f : 1.0f),
                      new Vector3(.30f, .035f, .32f), i * 73, "PondWaterLily");
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2 / 12;
                Vector3 p = new Vector3(Mathf.Cos(a) * 1.7f, .54f, Mathf.Sin(a) * 1.6f);
                if (p.z < 1.2f) continue;
                int index = i % 3 == 0 ? 16 : 19;
                NatureProp(root.transform, "Pond", index, p,
                    NatureMeshes["Pond"][index].bounds.size * (.45f + i % 3 * .12f), i * 49);
            }
            ScatterNature(root, 461, 22, 3, -.1f, 1.35f, 1.9f);
        });
        Add(beach, Group.Decor_Proche, "NaturalCoast_StartingPond", pond, 3.65f, 0, 0);
        using var contents = new PrefabUtility.EditPrefabContentsScope($"{Prefabs}/CoastalWalkableSurface.prefab");
        contents.prefabContentsRoot.GetComponent<EdgeCollider2D>().points = PondEntryPoints();
    }

    [MenuItem("Tools/Ponyo/Refine starting pond")]
    internal static void RefineStartingPond()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before rebuilding the pond.");
        ImportNaturePack("Pond");
        ImportNaturePack("Pines");
        Level2Layout layout = LoadOrCreate();
        AddPondStart(layout.sections[0]);
        EditorUtility.SetDirty(layout);
        AssetDatabase.SaveAssets();
        Level2Builder.Build();
    }

    private static Vector2[] PondEntryPoints() => new[]
    {
        new Vector2(0f, .30f), new Vector2(3.8f, .30f), new Vector2(5.1f, .75f),
        new Vector2(6.6f, 1.15f), new Vector2(8.08f, 1.5f),
        new Vector2(CrumbleLeft, 1.5f)
    };

    private static float PondWalkHeight(float x)
    {
        Vector2[] points = PondEntryPoints();
        for (int i = 1; i < points.Length; i++)
            if (x <= points[i].x) return Mathf.Lerp(points[i - 1].y, points[i].y,
                Mathf.InverseLerp(points[i - 1].x, points[i].x, x));
        return 1.5f;
    }

    private static Mesh PondPathFoundation()
    {
        string path = NatureArt + "/PondPathFoundationV3.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool create = mesh == null;
        if (!create) mesh.Clear();
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var uv = new List<Vector2>();
        for (int i = 0; i < 10; i++)
        {
            float x = Mathf.Min(8.8f, 4.7f + i * .46f);
            float top = PondWalkHeight(x) - .12f;
            float front = -.96f + Mathf.Sin(i * 1.7f) * .08f;
            float back = 1.8f + Mathf.Sin(i * 2.3f) * .13f;
            vertices.AddRange(new[] { new Vector3(x - 4.4f, -.9f, front),
                new Vector3(x - 4.4f, top + .9f, front), new Vector3(x - 4.4f, top + .9f, back),
                new Vector3(x - 4.4f, -.9f, back) });
            uv.Add(new Vector2(x / 2.6f, 0));
            uv.Add(new Vector2(x / 2.6f, (top + 1.8f) / 2.6f));
            uv.Add(new Vector2(x / 2.6f, back / 2.6f));
            uv.Add(new Vector2(x / 2.6f, 0));
            if (i == 0) continue;
            for (int side = 0; side < 3; side++)
            {
                int a = (i - 1) * 4 + side, b = i * 4 + side;
                triangles.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
            }
        }
        if (create) mesh = new Mesh { name = "PondPathFoundation" };
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals();
        if (create) AssetDatabase.CreateAsset(mesh, path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }
}
