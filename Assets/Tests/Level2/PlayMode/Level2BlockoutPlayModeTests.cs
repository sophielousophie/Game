using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class Level2BlockoutPlayModeTests
{
    private static IEnumerator OpenLevel()
    {
        var load=EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Level2_Ponyo.unity",new LoadSceneParameters(LoadSceneMode.Single));
        while(!load.isDone) yield return null;
        var intro=Object.FindAnyObjectByType<Level2IntroController>();
        while(intro!=null && (!intro.HasStarted || intro.IsPlaying)) yield return null;
        yield return new WaitForFixedUpdate();yield return null;
    }
    [UnityTest]
    public IEnumerator CoastIsContinuousAndContainsNoGameplayObstacles()
    {
        yield return OpenLevel();
        Transform root=GameObject.Find("Generated_Level2").transform;
        Assert.That(root.Find("Hazards").childCount,Is.Zero);
        Assert.That(root.Find("Platforms").childCount,Is.Zero);
        Assert.That(GameObject.Find("CoastalGround_AfterCrumble"),Is.Null);
        var surface=GameObject.Find("CoastalWalkableSurface").GetComponent<EdgeCollider2D>();
        Assert.That(surface.points[surface.pointCount-1].x,Is.EqualTo(82.4f).Within(.001f));
        Assert.That(surface.transform.Find("AfterCrumble"),Is.Null);
        var body=Object.FindAnyObjectByType<PonyoMovement2D>().GetComponent<Rigidbody2D>();
        float until=Time.time+25;
        while(body.position.x<81.1f && Time.time<until) yield return new WaitForFixedUpdate();
        Assert.That(body.position.x,Is.InRange(81.1f,81.9f),"The whole coast must be passable without jumping.");
        for(int i=0;i<8;i++) yield return new WaitForFixedUpdate();
        Assert.That(body.linearVelocity,Is.EqualTo(Vector2.zero));
    }
    [UnityTest]
    public IEnumerator Display3IsStrictly2DAndExistingDisplaysRemainAvailable()
    {
        yield return OpenLevel();
        var side=GameObject.Find("Camera_2D_Display3").GetComponent<Camera>();
        var flat=GameObject.Find("Camera_Flat_Display2").GetComponent<Camera>();
        Assert.That(side.targetDisplay,Is.EqualTo(2));Assert.That(side.orthographic,Is.True);
        Assert.That(Quaternion.Angle(side.transform.rotation,Quaternion.identity),Is.LessThan(.001f));
        Assert.That(side.GetComponent<AudioListener>(),Is.Null);
        Assert.That(side.GetComponent<KeepSeaInFrame>(),Is.Null);
        Assert.That(flat.targetDisplay,Is.EqualTo(1));Assert.That(Camera.main.targetDisplay,Is.Zero);
        Vector3 p=side.transform.position;
        Vector3 a=side.WorldToViewportPoint(new Vector3(p.x,p.y,0));
        Vector3 b=side.WorldToViewportPoint(new Vector3(p.x,p.y,80));
        Assert.That(Vector2.Distance(a,b),Is.LessThan(.0001f),"Depth must not change screen position in the 2D view.");
    }
    [UnityTest]
    public IEnumerator Display3KeepsSeaVisibleDuringClimbAndJump()
    {
        yield return OpenLevel();
        var camera=GameObject.Find("Camera_2D_Display3").GetComponent<Camera>();
        var player=Object.FindAnyObjectByType<PonyoMovement2D>();
        bool jumped=false;
        for(int i=0;i<130;i++)
        {
            yield return new WaitForFixedUpdate();
            float sea=camera.WorldToViewportPoint(new Vector3(player.transform.position.x,-.24f,0)).y;
            Assert.That(sea,Is.InRange(.065f,.15f),"A small band of sea must remain visible below the coastline.");
            if(!jumped && player.transform.position.x>10f) {player.Bounce(6f);jumped=true;}
        }
        Assert.That(jumped,Is.True);
    }
    [UnityTest]
    public IEnumerator IslandsStayAnchoredAsCameraFollowsPlayer()
    {
        yield return OpenLevel();
        var island=GameObject.Find("CoastIsland_WestHeadland").transform;Vector3 origin=island.position;
        var camera=GameObject.Find("Camera_2D_Display3").transform;float x=camera.position.x;
        for(int i=0;i<120;i++) yield return new WaitForFixedUpdate();
        Assert.That(island.position,Is.EqualTo(origin));Assert.That(camera.position.x,Is.GreaterThanOrEqualTo(x));
    }
}
