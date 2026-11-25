#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using ClutterHunt;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class GameplayTestSupport
{
    // Fixture preparation only. Tests of menu/Continue must send the real action and call WaitForLevelReady.
    public static IEnumerator WaitForMenuReady()
    {
        var deadline=Time.realtimeSinceStartup+25;
        while(Time.realtimeSinceStartup<deadline)
        {
            if(SceneManager.GetActiveScene().name=="MainMenu"&&!ClutterHuntApp.Interface.GetModel<MenuModel>().Loading.Value&&Object.FindObjectOfType<MainMenuView>()!=null)yield break;
            yield return null;
        }
        Assert.Fail("MainMenu did not finish scene/resource cleanup.");
    }
    public static IEnumerator LoadSceneOrLevel(string scene)
    {
        var level=LevelCatalog.Number(scene);
        if(level>0)yield return LoadLevel(level);else yield return SceneManager.LoadSceneAsync(scene);
    }
    public static IEnumerator LoadLevel(int level,bool withTutorial=false)
    {
        var previous=ClutterHuntApp.Interface.GetModel<LevelModel>().ReadyGeneration;
        var preview=typeof(FirstLevelView).GetProperty("EditorPreviewLevel",BindingFlags.Public|BindingFlags.Static);
        Assert.That(preview,Is.Not.Null);preview.SetValue(null,level,null);
        yield return SceneManager.LoadSceneAsync(LevelCatalog.GameplayScene);
        yield return WaitForLevelReady(level,previous);
        // Existing feature fixtures exercise gameplay independently of the tutorial gate.
        if(!withTutorial)
        {
            var view=Object.FindObjectOfType<FirstLevelView>();
            typeof(FirstLevelView).GetMethod("EndFirstLevelTutorial",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(view,null);
            typeof(FirstLevelView).GetMethod("EndSecondLevelTutorial",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(view,null);
        }
    }
    public static IEnumerator WaitForLevelReady(int level,long afterGeneration=0)
    {
        var deadline=Time.realtimeSinceStartup+25;
        while(Time.realtimeSinceStartup<deadline)
        {
            var app=ClutterHuntApp.Interface;var model=app.GetModel<LevelModel>();var view=Object.FindObjectOfType<FirstLevelView>();
            var ready=view==null?null:typeof(FirstLevelView).GetProperty("IsReady");
            if(SceneManager.GetActiveScene().name==LevelCatalog.GameplayScene&&model.CurrentLevel==level&&model.ReadyGeneration>afterGeneration&&
                !app.GetModel<MenuModel>().Loading.Value&&ready!=null&&(bool)ready.GetValue(view,null))yield break;
            yield return null;
        }
        Assert.Fail("Gameplay level "+level+" did not become ready after generation "+afterGeneration+"; scene="+SceneManager.GetActiveScene().name);
    }
}
#endif
