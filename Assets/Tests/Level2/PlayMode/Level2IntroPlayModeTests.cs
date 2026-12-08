using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class Level2IntroPlayModeTests
{
    private const string ScenePath = "Assets/Scenes/Level2_Ponyo.unity";

    [UnityTest]
    public IEnumerator IntroSurfacesLandsAndHandsBackWithoutBufferedJump()
    {
        var load=EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
        while(!load.isDone) yield return null;
        var intro=Object.FindAnyObjectByType<Level2IntroController>();
        while(!intro.HasStarted) yield return null;
        var player=intro.GetComponent<PonyoMovement2D>();
        var body=intro.GetComponent<Rigidbody2D>();
        var collider=intro.GetComponent<Collider2D>();
        Assert.That(intro.IsPlaying,Is.True);
        Assert.That(body.simulated,Is.False);
        Assert.That(player.enabled,Is.False);
        Physics2D.SyncTransforms();
        Assert.That(collider.bounds.max.y,Is.LessThan(intro.WaterSurfacePoint.position.y));
        Keyboard keyboard=InputSystem.AddDevice<Keyboard>();
        try
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
            Vector3 previous=intro.transform.position;
            float previousTime=Time.time;
            float high=previous.y;
            bool sawLanding=false;
            bool[] captured=new bool[4];
            float[] times={.20f,.43f,.75f,1.20f};
            float timeout=Time.time+4;
            while(intro.IsPlaying && Time.time<timeout)
            {
                yield return null;
                Vector3 position=intro.transform.position;
                float dt=Time.time-previousTime;
                Assert.That(position.x,Is.GreaterThanOrEqualTo(previous.x-.001f));
                Assert.That(Vector3.Distance(position,previous),Is.LessThan(22f*Mathf.Max(dt,.001f)+.03f),"No position jump");
                high=Mathf.Max(high,position.y);
                sawLanding|=intro.Phase==Level2IntroController.IntroPhase.Landing;
                for(int i=0;i<times.Length;i++) if(!captured[i] && intro.Elapsed>=times[i])
                { Capture("Logs/Intro_"+i+".png"); captured[i]=true; }
                previous=position; previousTime=Time.time;
            }
            Assert.That(intro.HasCompleted,Is.True);
            Assert.That(intro.HasSurfaced,Is.True);
            Assert.That(sawLanding,Is.True);
            Assert.That(high,Is.GreaterThan(intro.LandingPoint.position.y+.9f));
            Assert.That(intro.Elapsed,Is.EqualTo(1.5f).Within(.001f));
            Assert.That(body.simulated,Is.True);
            Assert.That(player.enabled,Is.True);
            Assert.That(player.MovementEnabled,Is.True);
            Assert.That(body.linearVelocity.x,Is.EqualTo(player.RunSpeed).Within(.02f));
            Assert.That(intro.transform.position.x,Is.GreaterThan(intro.LandingPoint.position.x));
            for(int i=0;i<8;i++) yield return new WaitForFixedUpdate();
            Assert.That(body.linearVelocity.y,Is.LessThan(2f),"Holding input during the cinematic must not queue a jump");
            var visual=intro.transform.Find("PlayerCapsuleVisual").GetComponent<Animator>();
            Assert.That(visual.GetCurrentAnimatorStateInfo(0).IsName("Run"),Is.True);
            Assert.That(visual.applyRootMotion,Is.False);
            Capture("Logs/Intro_4.png");
            var respawner=intro.GetComponent<CheckpointRespawner>();
            respawner.Respawn();
            float until=Time.time+2;
            while(respawner.IsRespawning && Time.time<until) yield return null;
            Assert.That(intro.IsPlaying,Is.False,"Respawn must not replay the introduction");
            Assert.That(body.simulated && player.MovementEnabled,Is.True);
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    [UnityTest]
    public IEnumerator IntroCanBeDisabledBeforeSceneStarts()
    {
        void DisableIntro(Scene scene,LoadSceneMode mode)
        { foreach(var root in scene.GetRootGameObjects()) foreach(var intro in root.GetComponentsInChildren<Level2IntroController>()) intro.enabled=false; }
        SceneManager.sceneLoaded+=DisableIntro;
        try
        {
            var load=EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
            while(!load.isDone) yield return null;
            var intro=Object.FindAnyObjectByType<Level2IntroController>();
            var body=intro.GetComponent<Rigidbody2D>();
            float x=body.position.x;
            for(int i=0;i<12;i++) yield return new WaitForFixedUpdate();
            Assert.That(intro.IsPlaying,Is.False);
            Assert.That(body.simulated,Is.True);
            Assert.That(body.position.x,Is.GreaterThan(x+.5f));
        }
        finally { SceneManager.sceneLoaded-=DisableIntro; }
    }

    private static void Capture(string path)
    {
        Directory.CreateDirectory("Logs");
        Camera camera=GameObject.Find("Camera_Flat_Display2").GetComponent<Camera>();
        var old=camera.targetTexture; var active=RenderTexture.active;
        var target=RenderTexture.GetTemporary(1280,600,24);
        try
        {
            camera.targetTexture=target; camera.Render(); RenderTexture.active=target;
            var image=new Texture2D(1280,600,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1280,600),0,0); image.Apply();
            File.WriteAllBytes(path,image.EncodeToPNG()); Object.Destroy(image);
        }
        finally {camera.targetTexture=old; RenderTexture.active=active; RenderTexture.ReleaseTemporary(target);}
    }
}
