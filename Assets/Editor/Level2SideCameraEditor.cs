using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class Level2SideCameraEditor
{
    internal const string CameraName="Camera_2D_Display3";

    [MenuItem("Tools/Ponyo/Camera/Use Scene 2D framing on Display 3")]
    internal static void CaptureSceneFraming()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        SceneView view=SceneView.lastActiveSceneView;
        if(view==null || !view.in2DMode || view.camera==null)
            throw new InvalidOperationException("Enable the Scene view's 2D button and choose its framing first.");
        if(view.camera.pixelHeight<10 || !view.camera.orthographic || Vector2.Distance(view.camera.transform.position,view.pivot)>.01f)
        {view.Repaint();throw new InvalidOperationException("Let the Scene 2D view repaint, then capture its framing again.");}
        var layout=Level2SectionOne.LoadOrCreate();
        Scene scene=SceneManager.GetSceneByPath(Level2Builder.ScenePath);
        Transform gameplay=null;
        foreach(var root in scene.GetRootGameObjects()) if(root.name=="Generated_Level2") gameplay=root.transform.Find("Gameplay");
        if(gameplay==null) throw new InvalidOperationException("Open Level2_Ponyo first.");
        Transform player=gameplay.Find("Ponyo_PLACEHOLDER");
        SaveFraming(layout,view.camera,gameplay,player);
        Transform previous=gameplay.Find(CameraName);
        if(previous!=null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        Build(gameplay,player,layout,gameplay.Find("Main Camera").GetComponent<Camera>());
        // Include this camera in the intro's temporary smooth follow target.
        var intro=player.GetComponent<Level2IntroController>();
        if(intro!=null)
        {
            var settings=new SerializedObject(intro);var cameras=settings.FindProperty("cameras");
            var follows=gameplay.GetComponentsInChildren<CameraFollow2D>();cameras.arraySize=follows.Length;
            for(int i=0;i<follows.Length;i++) cameras.GetArrayElementAtIndex(i).objectReferenceValue=follows[i];
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }

    internal static void SaveFraming(Level2Layout layout,Camera source,Transform gameplay,Transform player)
    {
        Vector3 position=source.transform.position; position.z=-40;
        layout.sideCameraEnabled=true;
        layout.sideCameraPosition=gameplay.InverseTransformPoint(position);
        layout.sideCameraSize=Mathf.Max(.1f,source.orthographicSize);
        layout.sideCameraFollowOffset=(Vector2)(position-player.position);
        EditorUtility.SetDirty(layout);
    }

    internal static Camera Build(Transform parent,Transform player,Level2Layout layout,Camera main)
    {
        if(!layout.sideCameraEnabled) return null;
        var go=new GameObject(CameraName);go.transform.SetParent(parent,false);
        Camera camera=go.AddComponent<Camera>();camera.CopyFrom(main);
        go.transform.localPosition=layout.sideCameraPosition;
        // A Game view has no Scene "2D" toggle: this exactly reproduces its projection.
        go.transform.rotation=Quaternion.identity;
        camera.orthographic=true;camera.orthographicSize=layout.sideCameraSize;
        camera.targetDisplay=2;camera.nearClipPlane=.1f;camera.farClipPlane=350;
        camera.tag="Untagged";camera.enabled=true;
        var follow=new SerializedObject(go.AddComponent<CameraFollow2D>());
        follow.FindProperty("target").objectReferenceValue=player;
        follow.FindProperty("offset").vector2Value=layout.sideCameraFollowOffset;
        follow.FindProperty("minimumX").floatValue=go.transform.position.x;
        float ceiling=Level2SectionOne.SeaSurfaceY+camera.orthographicSize*(1-2*layout.sideCameraWaterBand);
        follow.FindProperty("limitVerticalPosition").boolValue=true;
        follow.FindProperty("maximumY").floatValue=ceiling;
        follow.ApplyModifiedPropertiesWithoutUndo();
        Vector3 position=go.transform.position;position.y=Mathf.Min(position.y,ceiling);go.transform.position=position;
        return camera;
    }
}
