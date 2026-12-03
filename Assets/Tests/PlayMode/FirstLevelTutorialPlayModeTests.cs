#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
public sealed class FirstLevelTutorialPlayModeTests
{
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo App=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp] public void Setup(){previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator Cleanup(){yield return SceneManager.LoadSceneAsync("MainMenu");FirstLevelView.EditorPreviewLevel=1;App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    [UnityTest] public IEnumerator FourBallGuideStaysRetiredOnNewFirstAndShiftedCourtyardIncludingReplay()
    {
        foreach(var level in new[]{1,4})
        {
            yield return GameplayTestSupport.LoadLevel(level,true);yield return null;
            var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
            Assert.That(view.transform.Find("Safe Area/Layers/Guides/First Level Tutorial"),Is.Null);
            typeof(FirstLevelView).GetMethod("Restart",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);yield return null;
            Assert.That(view.transform.Find("Safe Area/Layers/Guides/First Level Tutorial"),Is.Null);
            Assert.That((bool)typeof(FirstLevelView).GetField("tutorialRunning",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view),Is.False);
        }
    }
}
#endif
