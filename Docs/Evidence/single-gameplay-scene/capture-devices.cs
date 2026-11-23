var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var originalBackground=UnityEngine.Application.runInBackground;UnityEngine.Application.runInBackground=true;
var window=UnityEngine.Resources.FindObjectsOfTypeAll<UnityEditor.EditorWindow>().First(w=>w.GetType().Name=="SimulatorWindow");
var main=window.GetType().GetField("m_Main",flags).GetValue(window);
var deviceIndex=main.GetType().GetProperty("deviceIndex",flags);
var originalDevice=(int)deviceIndex.GetValue(main,null);
var playView=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.PlayModeView");
var focus=playView.GetMethod("SetFocus",flags);
var devices=((System.Array)main.GetType().GetProperty("devices",flags).GetValue(main,null)).Cast<UnityEngine.Object>().ToArray();
var names=new[]{"Apple iPhone 12","Apple iPhone 12 mini","Apple iPhone 12 Pro","Apple iPhone 12 Pro Max","Apple iPhone 13","Apple iPhone 13 mini","Apple iPhone 13 Pro","Apple iPhone 13 Pro Max","Apple iPhone 14","Apple iPhone 14 Plus","Apple iPhone 14 Pro","Apple iPhone 14 Pro Max"};
var files=names.Select(name=>name.Replace("Apple ","").Replace(" ","")).ToArray();
var appField=typeof(QFramework.Architecture<ClutterHunt.ClutterHuntApp>).GetField("mArchitecture",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
var originalApp=appField.GetValue(null);var originalPatch=ClutterHunt.ClutterHuntApp.OnRegisterPatch;
appField.SetValue(null,null);ClutterHunt.ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<GameFoundation.Save.ISaveStore>(new GameFoundation.Save.MemorySaveStore());
ClutterHunt.FirstLevelView.EditorPreviewLevel=1;
var load=UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Gameplay");
var currentLevel=1;
var test=System.AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LevelCategoryFeedbackPlayModeTests")).First(t=>t!=null);
var deadline=UnityEngine.Time.realtimeSinceStartup+1f;var step=0;var n=0;var report=new System.Text.StringBuilder();
System.IO.Directory.CreateDirectory("/private/tmp/shared-gameplay/captures");
System.IO.File.WriteAllText("/private/tmp/shared-gameplay/device-error.txt","");

UnityEditor.EditorApplication.CallbackFunction tick=null;
System.Action finish=()=>{
UnityEditor.EditorApplication.update-=tick;deviceIndex.SetValue(main,originalDevice,null);window.Repaint();
var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var cleanup=UnityEngine.SceneManagement.SceneManager.CreateScene("SharedGameplayQaCleanup");UnityEngine.SceneManagement.SceneManager.SetActiveScene(cleanup);
var unload=UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(active);
unload.completed+=_=>{ClutterHunt.ClutterHuntApp.OnRegisterPatch=originalPatch;appField.SetValue(null,originalApp);ClutterHunt.FirstLevelView.EditorPreviewLevel=1;UnityEngine.Application.runInBackground=originalBackground;System.IO.File.WriteAllText("/private/tmp/shared-gameplay/qa-cleanup-complete.txt","done");};
};
tick=()=>{
try{
if(!load.isDone||UnityEngine.Time.realtimeSinceStartup<deadline)return;
var activeView=UnityEngine.Object.FindObjectOfType<ClutterHunt.FirstLevelView>();
if(activeView==null||!activeView.IsReady||ClutterHunt.ClutterHuntApp.Interface.GetModel<ClutterHunt.MenuModel>().Loading.Value)return;
if(step==0){deviceIndex.SetValue(main,System.Array.FindIndex(devices,d=>d.name==names[n]),null);window.Focus();focus.Invoke(window,new object[]{true});window.Repaint();deadline=UnityEngine.Time.realtimeSinceStartup+.9f;step=1;return;}
var view=UnityEngine.Object.FindObjectOfType<ClutterHunt.FirstLevelView>();var root=(UnityEngine.RectTransform)view.transform;
var canvas=view.GetComponent<UnityEngine.Canvas>();var safe=(UnityEngine.RectTransform)root.Find("Safe Area");var hud=(UnityEngine.RectTransform)safe.Find("Layers/HUD");var bar=(UnityEngine.RectTransform)hud.Find("Tool Navigation");
if(step==1){
var target=(UnityEngine.Vector2)main.GetType().GetProperty("targetSize",flags).GetValue(main,null);
if(UnityEngine.Vector2.Distance(canvas.pixelRect.size,target)>1f)throw new System.Exception("Simulator must be the main render view: canvas="+canvas.pixelRect+",target="+target);
var c=new UnityEngine.Vector3[4];bar.GetWorldCorners(c);var gap=root.InverseTransformPoint(c[0]).y-root.rect.yMin;
if(System.Math.Abs(gap)>.2f)throw new System.Exception(names[n]+" bottom gap="+gap);
var model=ClutterHunt.ClutterHuntApp.Interface.GetModel<ClutterHunt.LevelModel>();
if(model.CurrentLevel!=currentLevel)throw new System.Exception("Wrong level identity");
var board=(UnityEngine.RectTransform)typeof(ClutterHunt.FirstLevelView).GetField("board",flags).GetValue(view);
var geometry=typeof(ClutterHunt.LevelSystem).GetField("board",flags).GetValue(ClutterHunt.ClutterHuntApp.Interface.GetSystem<ClutterHunt.LevelSystem>());
var itemBounds=(UnityEngine.Rect[])geometry.GetType().GetField("bounds",flags).GetValue(geometry);
var layout=typeof(ClutterHunt.FirstLevelView).GetField("portraitScale",flags).GetValue(view);
var pan=layout.GetType().GetMethod("PanTo",flags);var hit=geometry.GetType().GetMethod("Hit",flags);var canUse=typeof(ClutterHunt.FirstLevelView).GetMethod("CanUseBoard",flags);
for(var i=0;i<itemBounds.Length;i++)
{
    pan.Invoke(layout,new object[]{-itemBounds[i].center.x});var reachable=false;var only=new bool[itemBounds.Length];only[i]=true;
    for(var y=1;y<16&&!reachable;y++)for(var x=1;x<16&&!reachable;x++)
    {
        var point=itemBounds[i].min+UnityEngine.Vector2.Scale(itemBounds[i].size,new UnityEngine.Vector2(x/16f,y/16f));
        var screen=UnityEngine.RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(point));
        if(!canvas.pixelRect.Contains(screen)||(int)hit.Invoke(geometry,new object[]{point,only})!=i)continue;
        reachable=(bool)canUse.Invoke(view,new object[]{screen,null});
    }
    if(!reachable)throw new System.Exception(names[n]+" Level"+currentLevel+" unreachable item="+i+" bounds="+itemBounds[i]);
}
pan.Invoke(layout,new object[]{0f});
report.AppendLine(names[n]+" | level="+currentLevel+" | identity/generation="+model.CurrentLevel+"/"+model.ReadyGeneration+" | all "+itemBounds.Length+" item alpha outlines reachable after occlusion removal and allowed pan");
var localBottom=hud.InverseTransformPoint(root.TransformPoint(root.rect.min)).y;var localSafe=hud.InverseTransformPoint(safe.TransformPoint(safe.rect.min)).y;var expectedHeight=localSafe-localBottom+38f;if(System.Math.Abs(bar.rect.height-expectedHeight)>.2f)throw new System.Exception("Toolbar too tall: "+bar.rect.height+" expected "+expectedHeight);if(System.Math.Abs(((UnityEngine.RectTransform)bar.Find("Tool 1")).rect.width-120f)>.1f||System.Math.Abs(((UnityEngine.RectTransform)hud.Find("Level Settings")).rect.width-108f)>.1f)throw new System.Exception("Button size mismatch");
var edge=(UnityEngine.RectTransform)bar.Find("Top Edge");var edgeY=hud.InverseTransformPoint(edge.TransformPoint(edge.rect.center)).y;for(var i=0;i<5;i++){var rect=(UnityEngine.RectTransform)(i==4?hud.Find("Level Settings"):bar.Find("Tool "+(i+1)));var centerY=hud.InverseTransformPoint(rect.TransformPoint(rect.rect.center)).y;if(System.Math.Abs(centerY-edgeY)>.1f)throw new System.Exception("White rim misses button center: "+i+" delta="+(centerY-edgeY));}report.AppendLine(names[n]+" | all five button centers share the white rim Y="+edgeY);
var safeBottom=safe.TransformPoint(safe.rect.min).y;var minMargin=float.MaxValue;var centerMargin=float.MaxValue;var floorMargin=float.MaxValue;var visibleFraction=1f;var maxTop=float.MinValue;
for(var i=0;i<5;i++){var control=(UnityEngine.RectTransform)(i==4?hud.Find("Level Settings"):bar.Find("Tool "+(i+1)));control.GetWorldCorners(c);minMargin=UnityEngine.Mathf.Min(minMargin,c[0].y-safeBottom);centerMargin=UnityEngine.Mathf.Min(centerMargin,control.position.y-safeBottom);floorMargin=UnityEngine.Mathf.Min(floorMargin,root.InverseTransformPoint(c[0]).y-root.rect.yMin);visibleFraction=UnityEngine.Mathf.Min(visibleFraction,(c[1].y-UnityEngine.Mathf.Max(c[0].y,safeBottom))/(c[1].y-c[0].y));maxTop=UnityEngine.Mathf.Max(maxTop,c[1].y);}
var tray=(UnityEngine.RectTransform)hud.Find("Stash Tray");tray.GetWorldCorners(c);var trayGap=c[0].y-maxTop;
if(centerMargin<=0||floorMargin<-.1f||visibleFraction<=.5f||trayGap<=0)throw new System.Exception(names[n]+" unsafe control or tray overlap");
var liftTest=System.AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LevelBoardLiftPlayModeTests")).First(t=>t!=null);liftTest.GetMethod("CheckBackground",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{view});
report.AppendLine(names[n]+" | barHeight="+bar.rect.height+" | tools=120 settings=108 | pixels="+canvas.pixelRect+" | safe="+UnityEngine.Device.Screen.safeArea+" | bottomGapUnits="+gap+" | minButtonSafeMarginPixels="+minMargin+" | safeCenterMarginPixels="+centerMargin+" | minPhysicalMarginUnits="+floorMargin+" | safeHitFraction="+visibleFraction+" | trayGapPixels="+trayGap);
var notice=(UnityEngine.UI.Text)typeof(ClutterHunt.FirstLevelView).GetField("notice",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(view);notice.transform.parent.gameObject.SetActive(false);

if(currentLevel==1){deadline=UnityEngine.Time.realtimeSinceStartup+.3f;step=2;return;}
step=3;return;
}
if(step==2){
var render=(UnityEngine.RenderTexture)playView.GetField("m_TargetTexture",flags).GetValue(window);
if(render==null||render.width!=(int)canvas.pixelRect.width||render.height!=(int)canvas.pixelRect.height)throw new System.Exception("Simulator render texture size mismatch");
var old=UnityEngine.RenderTexture.active;var png=new UnityEngine.Texture2D(render.width,render.height,UnityEngine.TextureFormat.RGBA32,false);
try{UnityEngine.RenderTexture.active=render;png.ReadPixels(new UnityEngine.Rect(0,0,render.width,render.height),0,0);png.Apply();
// Simulator's Metal render target uses a top-origin texture. Normalize screenshot orientation on readback.
if(UnityEngine.SystemInfo.graphicsUVStartsAtTop){var colors=png.GetPixels32();for(var y=0;y<png.height/2;y++)for(var x=0;x<png.width;x++){var a=y*png.width+x;var b=(png.height-1-y)*png.width+x;var c=colors[a];colors[a]=colors[b];colors[b]=c;}png.SetPixels32(colors);png.Apply();}
foreach(var x in new[]{png.width/10,png.width/2,png.width*9/10}){var color=png.GetPixel(x,1);if(!(color.b>.75f&&color.r<.15f&&color.g<.5f))throw new System.Exception(names[n]+" bottom pixel="+color);}
System.IO.File.WriteAllBytes("/private/tmp/shared-gameplay/captures/"+files[n]+".png",png.EncodeToPNG());}
finally{UnityEngine.RenderTexture.active=old;UnityEngine.Object.Destroy(png);}
deadline=UnityEngine.Time.realtimeSinceStartup+.2f;step=3;return;}
if(currentLevel<7)
{
    currentLevel++;ClutterHunt.FirstLevelView.EditorPreviewLevel=currentLevel;
    load=UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Gameplay");step=1;deadline=UnityEngine.Time.realtimeSinceStartup+.25f;return;
}
n++;if(n<names.Length){currentLevel=1;ClutterHunt.FirstLevelView.EditorPreviewLevel=1;load=UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Gameplay");step=0;deadline=UnityEngine.Time.realtimeSinceStartup+.25f;return;}
System.IO.File.WriteAllText("/private/tmp/shared-gameplay/device-verification.txt",report.ToString());System.IO.File.WriteAllText("/private/tmp/shared-gameplay/qa-success.txt","84 shared Gameplay loads across seven levels and twelve iPhone12/13/14 Device Simulator profiles: rendered dimensions, safe button centers and majority hit regions, no physical cropping or gaps and shared white rim/button center alignment and all24courtyard item bounds passed.");finish();UnityEngine.Debug.Log("Bottom adaptive layout: twelve Device Simulator profiles passed.");
}catch(System.Exception error){System.IO.File.WriteAllText("/private/tmp/shared-gameplay/device-error.txt",error.ToString());finish();UnityEngine.Debug.LogException(error);}
};
UnityEditor.EditorApplication.update+=tick;
return "Queued actual Device Simulator QA with exact button/white-rim center alignment on twelve devices; device and save wiring restored afterward.";
