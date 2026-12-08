using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

internal static partial class Level2SectionOne
{
    private static void RefineLighthouseVegetation(Material grass)
    {
        Color foliage = LighthouseFoliageColor();
        Color rockColor = LighthouseRockColor();
        Material cliffRock = MaterialFor("LighthouseRock", rockColor);
        cliffRock.color = rockColor;
        EditorUtility.SetDirty(cliffRock);
        using var contents = new PrefabUtility.EditPrefabContentsScope($"{Prefabs}/LighthouseCliff.prefab");
        Transform root = contents.prefabContentsRoot.transform;
        var surfaces = new List<Vector3[]>();
        Bounds tower = root.Find("Cube_2").GetComponent<Renderer>().bounds;
        foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
        {
            bool ground = renderer.name == "Cube_0" || renderer.name == "Cube.006_0";
            if (ground)
            {
                renderer.sharedMaterial = grass;
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                Matrix4x4 matrix = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Vector3[] vertices = filter.sharedMesh.vertices;
                int[] indices = filter.sharedMesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Vector3 a = matrix.MultiplyPoint3x4(vertices[indices[i]]);
                    Vector3 b = matrix.MultiplyPoint3x4(vertices[indices[i + 1]]);
                    Vector3 c = matrix.MultiplyPoint3x4(vertices[indices[i + 2]]);
                    if (Vector3.Cross(b - a, c - a).normalized.y > 0.6f) surfaces.Add(new[] { a, b, c });
                }
            }
            else if (renderer.name == "Cube_1" || renderer.name == "Cube.006_1")
            {
                renderer.sharedMaterial = cliffRock;
            }
            else if (renderer.name.StartsWith("Cube.") && renderer.name != "Cube.005_0")
            {
                Material material = renderer.sharedMaterial;
                Color color = material.color;
                if (color.g > color.r && color.g > color.b)
                {
                    material.color = foliage;
                    EditorUtility.SetDirty(material);
                }
            }
        }
        Transform old = root.Find("PlateauVegetation");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform plants = new GameObject("PlateauVegetation").transform;
        plants.SetParent(root, false);
        var random = new System.Random(181126);
        var positions = new List<Vector3>();
        var tuft = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/CoastalMeadow.prefab");
        for (int attempt = 0; attempt < 900 && positions.Count < 32 && surfaces.Count > 0; attempt++)
        {
            Vector3[] face = surfaces[random.Next(surfaces.Count)];
            float u = (float)random.NextDouble(), v = (float)random.NextDouble();
            if (u + v > 1f) { u = 1f - u; v = 1f - v; }
            Vector3 position = face[0] + u * (face[1] - face[0]) + v * (face[2] - face[0]);
            if (position.x > tower.min.x - 0.35f && position.x < tower.max.x + 0.35f
                && position.z > tower.min.z - 0.35f && position.z < tower.max.z + 0.35f) continue;
            if (positions.Exists(p => (p - position).sqrMagnitude < 0.30f)) continue;
            position.y -= 0.015f;
            if (positions.Count % 3 == 0)
                Model(plants, Forest, "plant", new Vector3(0.5f, 0.38f, 0.45f), position, random.Next(360));
            else
            {
                Transform instance = ((GameObject)PrefabUtility.InstantiatePrefab(tuft, plants)).transform;
                instance.localPosition = position;
                instance.localScale = Vector3.one * 0.7f;
                instance.localRotation = Quaternion.Euler(0f, random.Next(360), 0f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            }
            positions.Add(position);
        }
        Debug.Log($"LIGHTHOUSE_VEGETATION_OK plants={positions.Count} groundMaterial={grass.name}");
    }

    private static Color LighthouseRockColor()
    {
        GameObject island = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/Island_RockyShoal.prefab");
        foreach (MeshFilter filter in island.GetComponentsInChildren<MeshFilter>())
        {
            if (!System.Array.Exists(filter.GetComponentsInParent<Transform>(true), t => t.name == "rocks-low_Size")) continue;
            Material source = filter.GetComponent<Renderer>().sharedMaterial;
            Texture texture = source.mainTexture;
            RenderTexture temporary = RenderTexture.GetTemporary(texture.width, texture.height, 0);
            RenderTexture previous = RenderTexture.active;
            var atlas = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(texture, temporary);
                RenderTexture.active = temporary;
                atlas.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                atlas.Apply();
                Color sum = Color.clear;
                Vector2[] uv = filter.sharedMesh.uv;
                foreach (Vector2 point in uv) sum += atlas.GetPixelBilinear(point.x, point.y);
                Color color = sum / uv.Length;
                color.a = 1f;
                return color;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temporary);
                Object.DestroyImmediate(atlas);
            }
        }
        throw new System.InvalidOperationException("No reference island rock found.");
    }

    private static Color LighthouseFoliageColor()
    {
        Texture texture = AssetDatabase.LoadAssetAtPath<Material>($"{Art}/Materials/Kenney_{Forest}.mat").mainTexture;
        RenderTexture temporary = RenderTexture.GetTemporary(texture.width, texture.height, 0);
        RenderTexture previous = RenderTexture.active;
        var atlas = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
        try
        {
            Graphics.Blit(texture, temporary);
            RenderTexture.active = temporary;
            atlas.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            atlas.Apply();
            var counts = new Dictionary<Color32, int>();
            Color32 selected = new Color(0.3f, 0.65f, 0.35f);
            int largest = 0;
            foreach (Color32 pixel in atlas.GetPixels32())
            {
                if (pixel.g < pixel.r * 1.15f || pixel.g < pixel.b * 1.1f || pixel.g < 80) continue;
                counts.TryGetValue(pixel, out int count);
                counts[pixel] = ++count;
                if (count > largest) { largest = count; selected = pixel; }
            }
            return selected;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temporary);
            Object.DestroyImmediate(atlas);
        }
    }
}
