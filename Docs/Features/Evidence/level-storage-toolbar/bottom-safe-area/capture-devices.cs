var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var window=UnityEngine.Resources.FindObjectsOfTypeAll<UnityEditor.EditorWindow>().First(w=>w.GetType().Name=="SimulatorWindow");
var main=window.GetType().GetField("m_Main",flags).GetValue(window);
var deviceIndex=main.GetType().GetProperty("deviceIndex",flags);
var originalDevice=(int)deviceIndex.GetValue(main,null);
var playView=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.PlayModeView");
var focus=playView.GetMethod("SetFocus",flags);
var devices=((System.Array)main.GetType().GetProperty("devices",flags).GetValue(main,null)).Cast<UnityEngine.Object>().ToArray();
var names=new[]{"Apple iPhone 12 Pro","Apple iPhone 8","Google Pixel 5","Apple iPad Air (4th generation)"};
var files=new[]{"iPhone12Pro","iPhone8","Pixel5","iPadAir4"};
var appField=typeof(QFramework.Architecture<ClutterHunt.ClutterHuntApp>).GetField("mArchitecture",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
var originalApp=appField.GetValue(null);var originalPatch=ClutterHunt.ClutterHuntApp.OnRegisterPatch;
appField.SetValue(null,null);ClutterHunt.ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<GameFoundation.Save.ISaveStore>(new GameFoundation.Save.MemorySaveStore());
var load=UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Level03");
var test=System.AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LevelCategoryFeedbackPlayModeTests")).First(t=>t!=null);
var deadline=UnityEngine.Time.realtimeSinceStartup+1f;var step=0;var n=0;var report=new System.Text.StringBuilder();
System.IO.Directory.CreateDirectory("/private/tmp/bottom-safe-layout/captures");
System.IO.File.WriteAllText("/private/tmp/bottom-safe-layout/device-error.txt","");

UnityEditor.EditorApplication.CallbackFunction tick=null;
System.Action finish=()=>{UnityEditor.EditorApplication.update-=tick;deviceIndex.SetValue(main,originalDevice,null);ClutterHunt.ClutterHuntApp.OnRegisterPatch=originalPatch;appField.SetValue(null,originalApp);window.Repaint();};
tick=()=>{
try{
if(!load.isDone||UnityEngine.Time.realtimeSinceStartup<deadline)return;
if(step==0){deviceIndex.SetValue(main,System.Array.FindIndex(devices,d=>d.name==names[n]),null);window.Focus();focus.Invoke(window,new object[]{true});window.Repaint();deadline=UnityEngine.Time.realtimeSinceStartup+.9f;step=1;return;}
var view=UnityEngine.Object.FindObjectOfType<ClutterHunt.FirstLevelView>();var root=(UnityEngine.RectTransform)view.transform;
var canvas=view.GetComponent<UnityEngine.Canvas>();var safe=(UnityEngine.RectTransform)root.Find("Safe Area");var hud=(UnityEngine.RectTransform)safe.Find("Layers/HUD");var bar=(UnityEngine.RectTransform)hud.Find("Tool Navigation");
if(step==1){
var target=(UnityEngine.Vector2)main.GetType().GetProperty("targetSize",flags).GetValue(main,null);
if(UnityEngine.Vector2.Distance(canvas.pixelRect.size,target)>1f)throw new System.Exception("Simulator must be the main render view: canvas="+canvas.pixelRect+",target="+target);
var c=new UnityEngine.Vector3[4];bar.GetWorldCorners(c);var gap=root.InverseTransformPoint(c[0]).y-root.rect.yMin;
if(System.Math.Abs(gap)>.2f)throw new System.Exception(names[n]+" bottom gap="+gap);
var safeBottom=safe.TransformPoint(safe.rect.min).y;var minMargin=float.MaxValue;var maxTop=float.MinValue;
for(var i=0;i<5;i++){var control=(UnityEngine.RectTransform)(i==4?hud.Find("Level Settings"):bar.Find("Tool "+(i+1)));control.GetWorldCorners(c);minMargin=UnityEngine.Mathf.Min(minMargin,c[0].y-safeBottom);maxTop=UnityEngine.Mathf.Max(maxTop,c[1].y);}
var tray=(UnityEngine.RectTransform)hud.Find("Stash Tray");tray.GetWorldCorners(c);var trayGap=c[0].y-maxTop;
if(minMargin<0||trayGap<=0)throw new System.Exception(names[n]+" unsafe control or tray overlap");
var liftTest=System.AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("LevelBoardLiftPlayModeTests")).First(t=>t!=null);liftTest.GetMethod("CheckBackground",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{view});
report.AppendLine(names[n]+" | pixels="+canvas.pixelRect+" | safe="+UnityEngine.Device.Screen.safeArea+" | bottomGapUnits="+gap+" | minButtonSafeMarginPixels="+minMargin+" | trayGapPixels="+trayGap);
var notice=(UnityEngine.UI.Text)typeof(ClutterHunt.FirstLevelView).GetField("notice",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(view);notice.transform.parent.gameObject.SetActive(false);
test.GetMethod("ClickItem",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{view,true,-1});
deadline=UnityEngine.Time.realtimeSinceStartup+.8f;step=2;return;
}
if(step==2){
var render=(UnityEngine.RenderTexture)playView.GetField("m_TargetTexture",flags).GetValue(window);
if(render==null||render.width!=(int)canvas.pixelRect.width||render.height!=(int)canvas.pixelRect.height)throw new System.Exception("Simulator render texture size mismatch");
var old=UnityEngine.RenderTexture.active;var png=new UnityEngine.Texture2D(render.width,render.height,UnityEngine.TextureFormat.RGBA32,false);
try{UnityEngine.RenderTexture.active=render;png.ReadPixels(new UnityEngine.Rect(0,0,render.width,render.height),0,0);png.Apply();
// Simulator's Metal render target uses a top-origin texture. Normalize screenshot orientation on readback.
if(UnityEngine.SystemInfo.graphicsUVStartsAtTop){var colors=png.GetPixels32();for(var y=0;y<png.height/2;y++)for(var x=0;x<png.width;x++){var a=y*png.width+x;var b=(png.height-1-y)*png.width+x;var c=colors[a];colors[a]=colors[b];colors[b]=c;}png.SetPixels32(colors);png.Apply();}
foreach(var x in new[]{png.width/10,png.width/2,png.width*9/10}){var color=png.GetPixel(x,1);if(!(color.b>.75f&&color.r<.15f&&color.g<.5f))throw new System.Exception(names[n]+" bottom pixel="+color);}
System.IO.File.WriteAllBytes("/private/tmp/bottom-safe-layout/captures/"+files[n]+".png",png.EncodeToPNG());}
finally{UnityEngine.RenderTexture.active=old;UnityEngine.Object.Destroy(png);}
deadline=UnityEngine.Time.realtimeSinceStartup+.2f;step=3;return;}
n++;if(n<names.Length){step=0;deadline=UnityEngine.Time.realtimeSinceStartup+.1f;return;}
System.IO.File.WriteAllText("/private/tmp/bottom-safe-layout/device-verification.txt",report.ToString());System.IO.File.WriteAllText("/private/tmp/bottom-safe-layout/qa-success.txt","Four actual Device Simulator profiles: rendered dimensions, safe controls, no gaps and real stash pointer picks passed.");finish();UnityEngine.Debug.Log("Bottom adaptive layout: four Device Simulator profiles passed.");
}catch(System.Exception error){System.IO.File.WriteAllText("/private/tmp/bottom-safe-layout/device-error.txt",error.ToString());finish();UnityEngine.Debug.LogException(error);}
};
UnityEditor.EditorApplication.update+=tick;
return "Queued actual Device Simulator QA with real stash picks on four devices; device and save wiring restored afterward.";
