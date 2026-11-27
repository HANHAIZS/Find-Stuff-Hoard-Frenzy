#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class CourtyardTableLayoutPlayModeTests
{
    private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    private IPhone11UiAdaptationPlayModeTests fixture;
    [UnityTest] public IEnumerator ProductionTablePropsClearHudAndScreenOnIPhone11Through14()
    {
        fixture=new IPhone11UiAdaptationPlayModeTests();fixture.Setup();
        foreach(var device in new[]{"Apple iPhone 11","Apple iPhone 12","Apple iPhone 13","Apple iPhone 14 Pro"})
        {
            typeof(IPhone11UiAdaptationPlayModeTests).GetMethod("Device",Flags).Invoke(fixture,new object[]{device});yield return null;
            yield return GameplayTestSupport.LoadLevel(1);yield return new WaitForSecondsRealtime(2.2f);Canvas.ForceUpdateCanvases();
            var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var model=ClutterHuntApp.Interface.GetModel<LevelModel>();
            var definition=model.Definition;Assert.That(model.RemainingCount,Is.EqualTo(24));
            var board=(RectTransform)typeof(FirstLevelView).GetField("board",Flags).GetValue(view);
            var hud=view.transform.Find("Safe Area/Layers/HUD");float top=float.PositiveInfinity;
            for(int i=1;i<=3;i++){var r=(RectTransform)hud.Find("Order "+i+"/Count Badge");top=Mathf.Min(top,r.TransformPoint(new Vector3(0,r.rect.yMin)).y);}
            var tray=(RectTransform)hud.Find("Stash Tray");float bottom=tray.TransformPoint(new Vector3(0,tray.rect.yMax)).y;
            for(int i=0;i<definition.placements.Length;i++)
            {
                var p=definition.placements[i];var points=definition.shapes[p.shape].rings.SelectMany(r=>r.points)
                    .Select(q=>p.position+(Vector2)(Quaternion.Euler(0,0,p.angle)*Vector2.Scale(q,p.scale))).Select(q=>board.TransformPoint(q)).ToArray();
                Assert.That(points.Max(q=>q.y),Is.LessThan(top-4),device+" order HUD item "+i);
                Assert.That(points.Min(q=>q.y),Is.GreaterThan(bottom+4),device+" tray item "+i);
                Assert.That(points.Min(q=>q.x),Is.GreaterThan(0),device+" left screen item "+i);
                Assert.That(points.Max(q=>q.x),Is.LessThan(UnityEngine.Device.Screen.width),device+" right screen item "+i);
            }
            yield return (IEnumerator)typeof(IPhone11UiAdaptationPlayModeTests).GetMethod("Capture",Flags).Invoke(fixture,new object[]{device,"ProductionTable24"});
            if(device=="Apple iPhone 13")
            {
                yield return GameplayTestSupport.LoadLevel(1,true);yield return new WaitForSecondsRealtime(.7f);
                var guide=UnityEngine.Object.FindObjectOfType<FirstLevelView>().transform.Find("Safe Area/Layers/Guides/First Level Tutorial");
                Assert.That(guide.gameObject.activeInHierarchy,Is.True);
                yield return (IEnumerator)typeof(IPhone11UiAdaptationPlayModeTests).GetMethod("Capture",Flags).Invoke(fixture,new object[]{device,"ProductionTableTutorial"});
            }
        }
    }
    [UnityTearDown] public IEnumerator Cleanup(){if(fixture!=null)yield return fixture.Cleanup();}
}
#endif
