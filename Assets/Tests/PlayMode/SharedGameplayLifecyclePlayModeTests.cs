#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Core;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
public sealed class SharedGameplayLifecyclePlayModeTests
{
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void Setup()
    {
        previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);
        ClutterHuntApp.OnRegisterPatch=a=>
        {
            var store=new MemorySaveStore();a.RegisterUtility<ISaveStore>(store);
            var repository=new ProgressRepository(store,new JsonUtilitySaveSerializer(),a.GetUtility<IFoundationClock>());
            repository.Load();Assert.That(repository.Save(7),Is.True);
        };
    }
    [UnityTearDown]public IEnumerator Cleanup()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");
        FirstLevelView.EditorPreviewLevel=1;AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;
    }
    [Serializable]private sealed class Sample
    {
        public string stage;public int level,leases,loadedPresentations;public long nativeBytes,textureBytes,managedBytes,transitionPeakNativeBytes;public float seconds;
    }
    [Serializable]private sealed class Report{public string environment="Unity Editor 2022.3 macOS; diagnostics only, not device memory savings";public List<Sample> samples=new List<Sample>();}
    private readonly Report report=new Report();
    private void Snapshot(string stage,float seconds=0,long peak=0)
    {
        var app=ClutterHuntApp.Interface;var provider=(ResourcesLevelPresentationProvider)app.GetUtility<ILevelPresentationProvider>();
        var level=app.GetModel<LevelModel>().CurrentLevel;
        Assert.That(provider.LeasedPresentationCount,Is.EqualTo(level==0?0:1));
        report.samples.Add(new Sample{stage=stage,level=level,leases=provider.LeasedPresentationCount,seconds=seconds,
            loadedPresentations=Resources.FindObjectsOfTypeAll<LevelPresentation>().Length,nativeBytes=Profiler.GetTotalAllocatedMemoryLong(),
            textureBytes=Resources.FindObjectsOfTypeAll<Texture>().Sum(t=>Profiler.GetRuntimeMemorySizeLong(t)),
            managedBytes=GC.GetTotalMemory(false),transitionPeakNativeBytes=peak});
    }
    private IEnumerator Go(int target,string stage)
    {
        var app=ClutterHuntApp.Interface;var before=app.GetModel<LevelModel>().ReadyGeneration;
        var old=Resources.FindObjectsOfTypeAll<LevelPresentation>().FirstOrDefault(p=>p.levelId==app.GetModel<LevelModel>().CurrentLevel);
        var start=Time.realtimeSinceStartup;Assert.That(app.SendCommand<bool>(new OpenGameSceneCommand(target)),Is.True);
        var wait=target==0?GameplayTestSupport.WaitForMenuReady():GameplayTestSupport.WaitForLevelReady(target,before);
        long peak=Profiler.GetTotalAllocatedMemoryLong();
        while(wait.MoveNext()){peak=Math.Max(peak,Profiler.GetTotalAllocatedMemoryLong());yield return wait.Current;}
        Snapshot(stage,Time.realtimeSinceStartup-start,peak);
        Assert.That(old==null,Is.True,"Retired per-level configuration must be unloaded after the old view is gone.");
    }
    [UnityTest]public IEnumerator RepeatedRealTransitionsReleaseRetiredContentAndKeepSharedArtUsable()
    {
        var start=Time.realtimeSinceStartup;yield return SceneManager.LoadSceneAsync("MainMenu");yield return GameplayTestSupport.WaitForMenuReady();Snapshot("startup-menu",Time.realtimeSinceStartup-start);
        for(var cycle=1;cycle<=2;cycle++)
        {
            yield return GameplayTestSupport.LoadLevel(1);Snapshot("cycle"+cycle+"-level1");
            yield return Go(2,"cycle"+cycle+"-1-to-2");yield return Go(7,"cycle"+cycle+"-2-to-7");yield return Go(0,"cycle"+cycle+"-7-to-menu");
        }
        Assert.That(ClutterHuntApp.Interface.GetModel<WalletModel>().Energy.Value,Is.EqualTo(1));
        Directory.CreateDirectory("/private/tmp/shared-gameplay");File.WriteAllText("/private/tmp/shared-gameplay/resource-lifecycle-editor.json",JsonUtility.ToJson(report,true));
    }
}
#endif
