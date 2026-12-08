using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Group = Level2Layout.Group;

internal static partial class Level2SectionOne
{
    private const string CliffArt = "Assets/Art/Level2/SteppeCliffs";
    [Serializable] private class CliffData { public CliffPart[] parts; }
    [Serializable] private class CliffPart
    {
        public string name;
        public float[] vertices, normals, uv;
        public int[] triangles;
    }

    private static void AddSteppeCliffs(Level2Layout.Section beach)
    {
        CliffData data = JsonUtility.FromJson<CliffData>(File.ReadAllText(CliffArt + "/CliffGeometry.json"));
        Material material = AssetDatabase.LoadAssetAtPath<Material>(CliffArt + "/SteppeCliff.mat");
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, CliffArt + "/SteppeCliff.mat");
        }
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(CliffArt + "/OriginalPalette.png");
        material.color = Color.white;
        material.SetFloat("_Smoothness", 0f);
        material.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(material);
        var meshes = new List<Mesh>();
        foreach (CliffPart part in data.parts)
        {
            string path = $"{CliffArt}/{part.name}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create = mesh == null;
            if (create) mesh = new Mesh { name = part.name };
            else mesh.Clear();
            var vertices = new Vector3[part.vertices.Length / 3];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3(part.vertices[i * 3], part.vertices[i * 3 + 1], part.vertices[i * 3 + 2]);
                normals[i] = new Vector3(part.normals[i * 3], part.normals[i * 3 + 1], part.normals[i * 3 + 2]);
                uv[i] = new Vector2(part.uv[i * 2], part.uv[i * 2 + 1]);
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.triangles = part.triangles;
            mesh.RecalculateBounds();
            if (create) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            meshes.Add(mesh);
        }
        beach.elements.RemoveAll(e => e.name.StartsWith("SteppeBackdrop_", StringComparison.Ordinal)
            || e.name.StartsWith("SteppeSeaRock_", StringComparison.Ordinal));
        var random = new System.Random(18112026);
        int[] wallVariants = { 6, 2, 11, 4, 17, 0, 15 };
        for (int i = 0; i < 16; i++)
        {
            Mesh mesh = meshes[wallVariants[random.Next(wallVariants.Length)]];
            GameObject prefab = SteppeCliffPrefab(mesh, material, true);
            float height = 14f + (float)random.NextDouble() * 4f;
            float width = 38f + (float)random.NextDouble() * 9f;
            Add(beach, Group.Decor_Lointain, $"SteppeBackdrop_{i:00}", prefab,
                -145f + i * 26f, SeaSurfaceY - 3f - (height - 3f) * 0.5f, 106f + (float)random.NextDouble() * 8f,
                new Vector3(width / mesh.bounds.size.x, height / 10f, 1.3f), random.Next(-10, 11));
        }
        int[] rocks = { 18, 13, 9, 7, 16 };
        for (int i = 0; i < rocks.Length; i++)
        {
            Mesh mesh = meshes[rocks[i]];
            GameObject prefab = SteppeCliffPrefab(mesh, material, false);
            Add(beach, Group.Decor_Lointain, $"SteppeSeaRock_{i:00}", prefab,
                -18f + i * 28f + random.Next(-3, 4), SeaSurfaceY - 0.75f,
                57f + random.Next(0, 13), Vector3.one * (0.40f + (float)random.NextDouble() * 0.18f), random.Next(-35, 36));
        }
        Debug.Log("STEPPE_CLIFFS_OK backgroundSegments=16 seaRocks=5 seed=18112026");
    }

    private static GameObject SteppeCliffPrefab(Mesh mesh, Material material, bool forested)
    {
        return Prefab($"Steppe_{mesh.name}_{(forested ? "Wooded" : "SeaRock")}", root =>
        {
            GameObject rock = new GameObject("OriginalCliff", typeof(MeshFilter), typeof(MeshRenderer));
            rock.transform.SetParent(root.transform, false);
            rock.GetComponent<MeshFilter>().sharedMesh = mesh;
            rock.GetComponent<MeshRenderer>().sharedMaterial = material;
            var faces = new List<Vector3[]>();
            Vector3[] vertices = mesh.vertices;
            int[] indices = mesh.triangles;
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
                if (Mathf.Min(a.y, b.y, c.y) > 7f && Vector3.Cross(b - a, c - a).normalized.y > 0.65f)
                    faces.Add(new[] { a, b, c });
            }
            var random = new System.Random(301 + mesh.vertexCount);
            var placed = new List<Vector3>();
            var grass = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/CoastalMeadow.prefab");
            var flower = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/Flower_PLACEHOLDER.prefab");
            int count = forested ? 48 : 24;
            for (int attempt = 0; attempt < count * 60 && placed.Count < count && faces.Count > 0; attempt++)
            {
                Vector3[] face = faces[random.Next(faces.Count)];
                float u = (float)random.NextDouble(), v = (float)random.NextDouble();
                if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                Vector3 position = face[0] + u * (face[1] - face[0]) + v * (face[2] - face[0]);
                if (placed.Exists(p => (p - position).sqrMagnitude < 0.5f)) continue;
                int kind = placed.Count % 8;
                float yaw = random.Next(360);
                if (forested && kind < 2)
                    Model(root.transform, kind == 0 ? Forest : Survival, kind == 0 ? "tree" : "tree-tall",
                        new Vector3(1.1f, 1.6f + (float)random.NextDouble(), 1f), position - Vector3.up * 0.02f, yaw);
                else if (forested && kind == 2)
                    Model(root.transform, Forest, "plant", new Vector3(0.8f, 0.6f, 0.7f), position, yaw);
                else
                {
                    GameObject source = kind == 3 ? flower : grass;
                    Transform instance = ((GameObject)PrefabUtility.InstantiatePrefab(source, root.transform)).transform;
                    instance.localPosition = position - Vector3.up * 0.01f;
                    instance.localRotation = Quaternion.Euler(0, yaw, 0);
                    instance.localScale = Vector3.one * (0.7f + (float)random.NextDouble() * 0.5f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                }
                placed.Add(position);
            }
        });
    }

    [MenuItem("Tools/Ponyo/Add steppe cliff background")]
    private static void ApplySteppeCliffs()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        Level2Layout layout = AssetDatabase.LoadAssetAtPath<Level2Layout>(LayoutPath);
        AddSteppeCliffs(layout.sections[0]);
        EditorUtility.SetDirty(layout);
        AssetDatabase.SaveAssets();
        Level2Builder.Build();
    }
}
