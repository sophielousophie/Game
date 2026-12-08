using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class Level2FlatCameraEditor
{
    internal const string CameraName = "Camera_Flat_Display2";

    [MenuItem("Tools/Ponyo/Camera/Use Scene framing on Display 2")]
    internal static void CaptureSceneFraming()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before saving the Display 2 camera.");
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null || view.camera == null)
            throw new InvalidOperationException("Open and frame the Scene view first.");
        Scene scene = SceneManager.GetSceneByPath(Level2Builder.ScenePath);
        if (!scene.IsValid() || !scene.isLoaded)
            throw new InvalidOperationException("Open Level2_Ponyo before capturing its Scene view.");
        Transform gameplay = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == "Generated_Level2") gameplay = root.transform.Find("Gameplay");
        if (gameplay == null) throw new InvalidOperationException("Level 2 gameplay root not found.");
        Transform player = gameplay.Find("Ponyo_PLACEHOLDER");
        Camera main = gameplay.Find("Main Camera").GetComponent<Camera>();
        Camera source = view.camera;
        float size = source.orthographic ? source.orthographicSize
            : Vector3.Dot(view.pivot - source.transform.position, source.transform.forward)
                * Mathf.Tan(source.fieldOfView * .5f * Mathf.Deg2Rad);
        if (size < .15f || source.pixelHeight < 10)
            throw new InvalidOperationException("The Scene view must repaint before its framing can be captured.");
        Level2Layout layout = Level2SectionOne.LoadOrCreate();
        Undo.RecordObject(layout, "Save flat Display 2 camera");
        Vector3 position = source.transform.position;
        Vector3 forward = source.transform.forward;
        // Moving along the viewing axis leaves orthographic framing unchanged, but
        // brings the Editor's distant scene camera into a practical game clip range.
        position += forward * (Vector3.Dot(player.position - position, forward) - 40f);
        layout.flatCameraPosition = gameplay.InverseTransformPoint(position);
        layout.flatCameraRotation = source.transform.eulerAngles;
        layout.flatCameraSize = size;
        layout.flatCameraFollowOffset = (Vector2)(position - player.position);
        layout.flatCameraEnabled = true;
        EditorUtility.SetDirty(layout);
        Undo.RecordObject(main, "Keep main camera on Display 1");
        main.targetDisplay = 0;
        // A previous manual attempt may already target Display 2. Keep it in the
        // scene, disabled, so only the new flat camera renders that display.
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Camera other in root.GetComponentsInChildren<Camera>(true))
                if (other.targetDisplay == 1 && other.name != CameraName)
                {
                    Undo.RecordObject(other, "Replace Display 2 preview"); other.enabled = false;
                    AudioListener listener = other.GetComponent<AudioListener>();
                    if (listener != null) { Undo.RecordObject(listener, "Mute replaced preview"); listener.enabled = false; }
                }
        Transform previous = gameplay.Find(CameraName);
        if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
        Camera camera = Build(gameplay, player, layout, main);
        Undo.RegisterCreatedObjectUndo(camera.gameObject, "Create flat Display 2 camera");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"FLAT_DISPLAY2_OK orthographic={camera.orthographic} size={camera.orthographicSize} position={camera.transform.position} rotation={camera.transform.eulerAngles}");
    }

    internal static Camera Build(Transform parent, Transform player, Level2Layout layout, Camera main)
    {
        if (!layout.flatCameraEnabled) return null;
        AddWaterDepth(parent);
        var root = new GameObject(CameraName);
        root.transform.SetParent(parent, false);
        Camera camera = root.AddComponent<Camera>();
        camera.CopyFrom(main);
        root.transform.localPosition = layout.flatCameraPosition;
        root.transform.localRotation = Quaternion.Euler(layout.flatCameraRotation);
        camera.orthographic = true;
        camera.orthographicSize = layout.flatCameraSize;
        camera.targetDisplay = 1;
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 350f;
        camera.enabled = true;
        camera.tag = "Untagged";
        var follow = new SerializedObject(root.AddComponent<CameraFollow2D>());
        follow.FindProperty("target").objectReferenceValue = player;
        follow.FindProperty("offset").vector2Value = layout.flatCameraFollowOffset;
        follow.FindProperty("minimumX").floatValue = root.transform.position.x;
        follow.ApplyModifiedPropertiesWithoutUndo();
        root.AddComponent<KeepSeaInFrame>().ConstrainFrame();
        root.AddComponent<CameraFogOverride>();
        return camera;
    }

    private static void AddWaterDepth(Transform parent)
    {
        // A low orthographic viewpoint can see beneath the ocean's horizontal
        // surface. Close that open edge so submerged terrain doesn't float in sky.
        if (parent.Find("CoastalWaterDepth") != null) return;
        const string path = "Assets/Art/Level2/Terrain/SurfaceTextures/CoastalWaterDepth.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", new Color(.26f, .42f, .51f));
            material.SetFloat("_Cull", 0f);
            AssetDatabase.CreateAsset(material, path);
        }
        GameObject depth = GameObject.CreatePrimitive(PrimitiveType.Quad);
        depth.name = "CoastalWaterDepth";
        depth.transform.SetParent(parent, false);
        depth.transform.localPosition = new Vector3(40, Level2SectionOne.SeaSurfaceY - 10.015f, -9f);
        depth.transform.localScale = new Vector3(700, 20, 1);
        UnityEngine.Object.DestroyImmediate(depth.GetComponent<Collider>());
        depth.GetComponent<Renderer>().sharedMaterial = material;
    }
}
