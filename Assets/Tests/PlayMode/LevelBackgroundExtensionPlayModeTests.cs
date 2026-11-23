#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class BackgroundExtensionRenderingTests
{
    [Test] public void NegativeUvsRenderContinuationWhileOriginalAreaStaysUntouched()
    {
        var template=Resources.Load<Material>("Materials/Levels/Level02BottomExtension");
        Assert.That(template,Is.Not.Null,"Generated bottom extension material has not been integrated.");
        var material=UnityEngine.Object.Instantiate(template);var source=new Texture2D(2,2);source.SetPixels(Enumerable.Repeat(Color.red,4).ToArray());source.Apply();
        var bottom=new Texture2D(2,8);var colors=new Color[16];for(var y=0;y<8;y++)for(var x=0;x<2;x++)colors[y*2+x]=Color.Lerp(Color.green,Color.blue,y/7f);bottom.SetPixels(colors);bottom.Apply();
        var target=RenderTexture.GetTemporary(64,64,0,RenderTextureFormat.ARGB32);var old=RenderTexture.active;Texture2D read=null;
        try
        {
            material.SetTexture("_BottomTex",bottom);material.SetFloat("_SourceHeight",100);material.SetFloat("_ExtensionPixels",100);material.SetFloat("_SeamPixels",1);
            RenderTexture.active=target;GL.Clear(true,true,Color.black);GL.PushMatrix();
            try{GL.LoadPixelMatrix(0,64,64,0);Graphics.DrawTexture(new Rect(0,0,64,64),source,new Rect(0,-.5f,1,1),0,0,0,0,Color.white,material);}finally{GL.PopMatrix();}
            read=new Texture2D(64,64);read.ReadPixels(new Rect(0,0,64,64),0,0);read.Apply();var pixels=read.GetPixels32();
            var red=pixels.Count(c=>c.r>200&&c.g<20&&c.b<20);var continuation=pixels.Count(c=>c.r<20&&c.g+c.b>180);
            Assert.That(red,Is.GreaterThan(1700),"The original valid-UV region must retain its original pixels.");
            Assert.That(continuation,Is.GreaterThan(1700),"Negative UVs must use the generated image instead of a clamped original row.");
            Assert.That(pixels.Where(c=>c.r<20&&c.g+c.b>180).Select(c=>c.g/10).Distinct().Count(),Is.GreaterThan(4),"The continuation must vary vertically rather than smear one row.");
        }
        finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(material);UnityEngine.Object.DestroyImmediate(source);UnityEngine.Object.DestroyImmediate(bottom);if(read!=null)UnityEngine.Object.DestroyImmediate(read);}
    }
    [Test] public void OutpaintSourceContextIsExcludedFromTheVisibleContinuation()
    {
        var material=UnityEngine.Object.Instantiate(Resources.Load<Material>("Materials/Levels/Level02BottomExtension"));
        var source=new Texture2D(2,2);source.SetPixels(Enumerable.Repeat(Color.red,4).ToArray());source.Apply();
        var bottom=new Texture2D(2,8);var colors=new Color[16];for(var y=0;y<8;y++)for(var x=0;x<2;x++)colors[y*2+x]=y>=4?Color.magenta:Color.Lerp(Color.green,Color.blue,y/3f);bottom.SetPixels(colors);bottom.Apply();
        var target=RenderTexture.GetTemporary(64,64,0,RenderTextureFormat.ARGB32);var old=RenderTexture.active;Texture2D read=null;
        try
        {
            material.SetTexture("_BottomTex",bottom);material.SetFloat("_SourceHeight",100);material.SetFloat("_ExtensionPixels",100);material.SetFloat("_SeamPixels",1);material.SetFloat("_BottomUvMaxY",.5f);
            RenderTexture.active=target;GL.Clear(true,true,Color.black);GL.PushMatrix();
            try{GL.LoadPixelMatrix(0,64,64,0);Graphics.DrawTexture(new Rect(0,0,64,64),source,new Rect(0,-.5f,1,1),0,0,0,0,Color.white,material);}finally{GL.PopMatrix();}
            read=new Texture2D(64,64);read.ReadPixels(new Rect(0,0,64,64),0,0);read.Apply();var pixels=read.GetPixels32();
            Assert.That(pixels.Count(c=>c.r>200&&c.b>200&&c.g<20),Is.LessThan(100),"The preserved source context must not repeat inside the new bottom area.");
            Assert.That(pixels.Count(c=>c.r<20&&c.g+c.b>180),Is.GreaterThan(1700),"Only the new lower crop should be visible.");
        }
        finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(material);UnityEngine.Object.DestroyImmediate(source);UnityEngine.Object.DestroyImmediate(bottom);if(read!=null)UnityEngine.Object.DestroyImmediate(read);}
    }

}

public sealed class LevelBackgroundExtensionPlayModeTests
{
    private object previous;private Action<ClutterHuntApp> patch;
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static FieldInfo App=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp] public void Setup(){previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown] public IEnumerator Cleanup(){var active=SceneManager.GetActiveScene();var clean=SceneManager.CreateScene("BackgroundExtensionCleanup");SceneManager.SetActiveScene(clean);if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    [UnityTest] public IEnumerator SixExtensionsAreLocalAndOnlyBoundToTheirOwnLevel()
    {
        for(var level=1;level<=7;level++)
        {
            yield return SceneManager.LoadSceneAsync("Level"+level.ToString("00"));yield return new WaitForSecondsRealtime(.75f);
            var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var background=view.transform.Find("Study Background").GetComponent<RawImage>();
            var source=(Sprite)typeof(FirstLevelView).GetField("study",Private).GetValue(view);Assert.That(background.texture,Is.SameAs(source.texture));
            if(level==1){Assert.That(background.material.shader.name,Is.EqualTo("UI/Default"));continue;}
            Assert.That(background.material.shader.name,Is.EqualTo("ClutterHunt/ExtendedLevelBackground"),"Level "+level+" needs its painted continuation.");
            Assert.That(background.material,Is.SameAs(Resources.Load<Material>("Materials/Levels/Level"+level.ToString("00")+"BottomExtension")));
            var extension=background.material.GetTexture("_BottomTex");Assert.That(extension,Is.Not.Null);Assert.That(extension.name,Is.EqualTo("Level"+level.ToString("00")+"BottomExtension"));
            Assert.That(background.material.GetFloat("_SourceHeight"),Is.EqualTo(background.texture.height));
            Assert.That(background.material.GetFloat("_ExtensionPixels"),Is.GreaterThan(400));
            System.IO.Directory.CreateDirectory("/private/tmp/level-background-extensions/captures");var file="/private/tmp/level-background-extensions/captures/Level"+level.ToString("00")+"-"+Guid.NewGuid().ToString("N")+".png";
            ScreenCapture.CaptureScreenshot(file);for(var i=0;i<120&&!System.IO.File.Exists(file);i++)yield return null;Assert.That(System.IO.File.Exists(file),Is.True);
        }
    }
    [UnityTest] public IEnumerator MissingOrInvalidExtensionKeepsTheOriginalBackgroundAndCanRecover()
    {
        yield return SceneManager.LoadSceneAsync("Level02");yield return null;var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        var background=view.transform.Find("Study Background").GetComponent<RawImage>();var source=background.texture;
        var root=typeof(FirstLevelView).GetField("backgroundExtensionsResourceRoot",Private);var bind=typeof(FirstLevelView).GetMethod("ApplyBackgroundExtension",Private);
        Assert.That(root,Is.Not.Null,"Missing configurable background continuation resource path.");Assert.That(bind,Is.Not.Null);
        var original=(string)root.GetValue(view);root.SetValue(view,"MissingBackgroundExtensions");background.material=null;
        LogAssert.Expect(LogType.Warning,"Missing or invalid background extension: MissingBackgroundExtensions/Level02BottomExtension");bind.Invoke(view,new object[]{background});
        Assert.That(background.texture,Is.SameAs(source));Assert.That(background.material.shader.name,Is.EqualTo("UI/Default"));
        root.SetValue(view,original);bind.Invoke(view,new object[]{background});Assert.That(background.material.shader.name,Is.EqualTo("ClutterHunt/ExtendedLevelBackground"));
        Assert.That(ClutterHuntApp.Interface.GetModel<LevelModel>().Status,Is.EqualTo(LevelStatus.Playing));
    }
}
#endif
