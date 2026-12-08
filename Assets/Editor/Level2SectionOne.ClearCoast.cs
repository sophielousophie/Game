using System;
using UnityEditor;
using UnityEngine;

internal static partial class Level2SectionOne
{
    [MenuItem("Tools/Ponyo/Remove Level 2 enemies and obstacles")]
    internal static void ClearCoastalGameplay()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        var layout=LoadOrCreate();
        foreach(var section in layout.sections)
            section.elements.RemoveAll(e=>e.group==Level2Layout.Group.Hazards || e.group==Level2Layout.Group.Platforms
                || e.name.StartsWith("CoastalHazard_",StringComparison.Ordinal) || e.name=="CoastalGround_AfterCrumble");
        var beach=layout.sections[0];
        var ground=beach.elements.Find(e=>e.name=="CoastalGround");
        ground.position.x=(8.8f+CoastalSectionLength)*.5f;
        ground.scale.x=CoastalSectionLength-8.8f;
        beach.elements.RemoveAll(e=>e.name.StartsWith("NaturalCoast_FrontCliff_",StringComparison.Ordinal));
        AddCliffShore(beach);
        ImportNaturePack("Pond");ImportNaturePack("Pines");AddPondStart(beach);
        using(var contents=new PrefabUtility.EditPrefabContentsScope(Prefabs+"/CoastalWalkableSurface.prefab"))
        {
            var after=contents.prefabContentsRoot.transform.Find("AfterCrumble");
            if(after!=null) UnityEngine.Object.DestroyImmediate(after.gameObject);
        }
        EditorUtility.SetDirty(layout);AssetDatabase.SaveAssets();
        Level2Builder.Build();
        foreach(string name in new[]{"CoastalCrab","SnappingShell","CrumblingGround"})
            AssetDatabase.DeleteAsset(Prefabs+"/"+name+".prefab");
        AssetDatabase.SaveAssets();
    }
}
