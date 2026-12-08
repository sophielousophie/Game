using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

internal static partial class Level2SectionOne
{
    private const string PaletteFolder = "Assets/Art/Level2/IslandPalette";
    private static void ApplyBackgroundIslandPalette()
    {
        Directory.CreateDirectory(PaletteFolder);
        AssetDatabase.Refresh();
        Material grass = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/CoastalGround.prefab")
            .transform.Find("GrassCap").GetComponent<Renderer>().sharedMaterial;
        foreach (string name in new[] { "Island_Headland", "Island_WoodedCove", "Island_RockyShoal", "Island_HouseShoal" })
        {
            using var contents = new PrefabUtility.EditPrefabContentsScope($"{Prefabs}/{name}.prefab");
            foreach (MeshRenderer renderer in contents.prefabContentsRoot.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string path = AssetDatabase.GetAssetPath(slots[i]);
                    if (!path.StartsWith(PaletteFolder)) continue;
                    Material original = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(Path.GetFileNameWithoutExtension(path)));
                    if (original != null) slots[i] = original;
                }
                renderer.sharedMaterials = slots;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                string meshPath = AssetDatabase.GetAssetPath(filter.sharedMesh);
                if (meshPath.StartsWith(PaletteFolder) && filter.sharedMesh.name.StartsWith("CoastalMeadow"))
                {
                    filter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(GrassArt + "/CoastalMeadow.asset");
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                }
                bool hill = System.Array.Exists(filter.GetComponentsInParent<Transform>(), t => t.name == "grass-hill_Size");
                bool forest = System.Array.Exists(filter.GetComponentsInParent<Transform>(), t => t.name == "grass-forest_Size");
                if (!hill && !forest) continue;
                if (meshPath.StartsWith(PaletteFolder) && filter.sharedMesh.name.EndsWith("_TerrainGrass")) continue;
                Texture texture = slots[0].mainTexture;
                if (texture == null) continue;
                RenderTexture temporary = RenderTexture.GetTemporary(texture.width, texture.height, 0);
                RenderTexture previous = RenderTexture.active;
                var atlas = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
                try
                {
                    Graphics.Blit(texture, temporary);
                    RenderTexture.active = temporary;
                    atlas.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                    atlas.Apply();
                    Mesh original = filter.sharedMesh;
                    Vector3[] positions = original.vertices;
                    Vector2[] uv = original.uv;
                    int[] indices = original.triangles;
                    if (uv.Length != positions.Length) continue;
                    float terrace = original.bounds.min.y + original.bounds.size.y * 0.51f;
                    var ground = new List<int>();
                    var rest = new List<int>();
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                        Color color = atlas.GetPixelBilinear(uv[a].x, uv[a].y);
                        Color.RGBToHSV(color, out float hue, out float saturation, out float value);
                        bool green = hue >= 0.17f && hue <= 0.53f && saturation > 0.15f && value > 0.15f;
                        bool low = !forest || Mathf.Max(positions[a].y, positions[b].y, positions[c].y) <= terrace;
                        (green && low ? ground : rest).AddRange(new[] { a, b, c });
                    }
                    string output = $"{PaletteFolder}/{AssetDatabase.AssetPathToGUID(meshPath)}_{original.name}_TerrainGrass.asset";
                    Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(output);
                    bool create = mesh == null;
                    if (create) mesh = Object.Instantiate(original);
                    mesh.name = original.name + "_TerrainGrass";
                    mesh.subMeshCount = 2;
                    mesh.SetTriangles(rest, 0);
                    mesh.SetTriangles(ground, 1);
                    if (create) AssetDatabase.CreateAsset(mesh, output);
                    else EditorUtility.SetDirty(mesh);
                    filter.sharedMesh = mesh;
                    renderer.sharedMaterials = new[] { slots[0], grass };
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    Debug.Log($"ISLAND_GRASS_MATCH_OK {name}/{original.name} triangles={ground.Count / 3}");
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(temporary);
                    Object.DestroyImmediate(atlas);
                }
            }
        }
        Material lighthouseGrass = AssetDatabase.LoadAssetAtPath<Material>(LighthouseFolder + "/Cube_0.mat");
        lighthouseGrass.color = grass.color;
        EditorUtility.SetDirty(lighthouseGrass);
        RefineLighthouseVegetation(grass);
        AssetDatabase.SaveAssets();
    }
}
