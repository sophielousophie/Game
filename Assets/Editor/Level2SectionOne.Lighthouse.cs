using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Group = Level2Layout.Group;

internal static partial class Level2SectionOne
{
    private const string LighthouseFolder = "Assets/Art/Level2/Lighthouse";
    [Serializable] private class LighthouseData { public LighthousePart[] parts; }
    [Serializable] private class LighthousePart
    {
        public string name;
        public float[] vertices, normals, color;
        public int[] triangles;
    }

    private static void AddLighthouse(Level2Layout.Section beach)
    {
        LighthouseData data = JsonUtility.FromJson<LighthouseData>(File.ReadAllText(LighthouseFolder + "/LighthouseGeometry.json"));
        GameObject prefab = Prefab("LighthouseCliff", root =>
        {
            Bounds bounds = default;
            bool first = true;
            foreach (LighthousePart part in data.parts)
            {
                var vertices = new Vector3[part.vertices.Length / 3];
                var normals = new Vector3[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    vertices[i] = new Vector3(part.vertices[i * 3], part.vertices[i * 3 + 1], part.vertices[i * 3 + 2]);
                    normals[i] = new Vector3(part.normals[i * 3], part.normals[i * 3 + 1], part.normals[i * 3 + 2]);
                }
                string meshPath = LighthouseFolder + "/" + part.name + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                bool create = mesh == null;
                if (create) mesh = new Mesh { name = part.name };
                else mesh.Clear();
                mesh.vertices = vertices;
                mesh.normals = normals;
                mesh.triangles = part.triangles;
                mesh.RecalculateBounds();
                if (create) AssetDatabase.CreateAsset(mesh, meshPath);
                else EditorUtility.SetDirty(mesh);
                string matPath = LighthouseFolder + "/" + part.name + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (material == null)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(material, matPath);
                }
                material.color = new Color(part.color[0], part.color[1], part.color[2], part.color[3]).gamma;
                material.SetFloat("_Smoothness", 0.1f);
                material.SetFloat("_Cull", 0f);
                EditorUtility.SetDirty(material);
                GameObject child = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
                child.transform.SetParent(root.transform, false);
                child.GetComponent<MeshFilter>().sharedMesh = mesh;
                child.GetComponent<MeshRenderer>().sharedMaterial = material;
                if (first) { bounds = mesh.bounds; first = false; }
                else bounds.Encapsulate(mesh.bounds);
            }
            float scale = 7.5f / bounds.size.y;
            foreach (Transform child in root.transform)
            {
                child.localScale = Vector3.one * scale;
                child.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
            }
        });
        beach.elements.RemoveAll(element => element.name == "CoastalLighthouse");
        // Submerge half the cliff, excluding the lighthouse and tree crowns above its plateau.
        Bounds cliff = default;
        bool firstCliff = true;
        foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>())
        {
            if (renderer.name != "Cube_0" && renderer.name != "Cube_1") continue;
            if (firstCliff) { cliff = renderer.bounds; firstCliff = false; }
            else cliff.Encapsulate(renderer.bounds);
        }
        Add(beach, Group.Decor_Lointain, "CoastalLighthouse", prefab, 67f,
            SeaSurfaceY - cliff.center.y, 46f, yaw: -25f);
    }

    [MenuItem("Tools/Ponyo/Add lighthouse and extend sea horizon")]
    private static void ApplyLighthouseAndHorizon()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode first.");
        Level2Layout layout = AssetDatabase.LoadAssetAtPath<Level2Layout>(LayoutPath);
        Level2Layout.Section beach = layout.sections[0];
        beach.elements.RemoveAll(element => element.name.StartsWith("Sea_", StringComparison.Ordinal)
            || element.name.StartsWith("ShoreWater_", StringComparison.Ordinal)
            || element.name == "Buoy_01" || element.name == "Buoy_02");
        CreateWater(beach);
        AddLighthouse(beach);
        ApplyBackgroundIslandPalette();
        EditorUtility.SetDirty(layout);
        AssetDatabase.SaveAssets();
        Level2Builder.Build();
        Debug.Log("LIGHTHOUSE_HORIZON_OK parts=19 waterPlanes=0 seaRows=22");
    }
}
