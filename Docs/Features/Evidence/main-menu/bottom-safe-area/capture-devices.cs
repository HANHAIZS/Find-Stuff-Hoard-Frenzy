var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var window=UnityEngine.Resources.FindObjectsOfTypeAll<UnityEditor.EditorWindow>().First(w=>w.GetType().Name=="SimulatorWindow");
var main=window.GetType().GetField("m_Main",flags).GetValue(window);var deviceIndex=main.GetType().GetProperty("deviceIndex",flags);var originalDevice=(int)deviceIndex.GetValue(main,null);
var playView=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.PlayModeView");var focus=playView.GetMethod("SetFocus",flags);
var devices=((System.Array)main.GetType().GetProperty("devices",flags).GetValue(main,null)).Cast<UnityEngine.Object>().ToArray();
var names=new[]{"Apple iPhone 12 Pro","Apple iPhone 8","Google Pixel 5","Apple iPad Air (4th generation)"};var files=new[]{"iPhone12Pro","iPhone8","Pixel5","iPadAir4"};
var appField=typeof(QFramework.Architecture<ClutterHunt.ClutterHuntApp>).GetField("mArchitecture",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);var originalApp=appField.GetValue(null);var originalPatch=ClutterHunt.ClutterHuntApp.OnRegisterPatch;
appField.SetValue(null,null);ClutterHunt.ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<GameFoundation.Save.ISaveStore>(new GameFoundation.Save.MemorySaveStore());
var load=UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("MainMenu");var test=System.AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("MainMenuPlayModeTests")).First(t=>t!=null);var click=test.GetMethod("Click",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
var deadline=UnityEngine.Time.realtimeSinceStartup+1f;var step=0;var n=0;var clickIndex=0;var tabs=new[]{"Shop","Rank","Home","Team","Levels","Home"};var report=new System.Text.StringBuilder();
System.IO.Directory.CreateDirectory("/private/tmp/menu-safe-layout/captures");System.IO.File.WriteAllText("/private/tmp/menu-safe-layout/device-error.txt","");
UnityEditor.EditorApplication.CallbackFunction tick=null;
System.Action finish=()=>{UnityEditor.EditorApplication.update-=tick;deviceIndex.SetValue(main,originalDevice,null);ClutterHunt.ClutterHuntApp.OnRegisterPatch=originalPatch;appField.SetValue(null,originalApp);window.Repaint();};
tick=()=>{
try{
if(!load.isDone||UnityEngine.Time.realtimeSinceStartup<deadline)return;
if(step==0){deviceIndex.SetValue(main,System.Array.FindIndex(devices,d=>d.name==names[n]),null);window.Focus();focus.Invoke(window,new object[]{true});window.Repaint();deadline=UnityEngine.Time.realtimeSinceStartup+.8f;clickIndex=0;step=1;return;}
var view=UnityEngine.Object.FindObjectOfType<ClutterHunt.MainMenuView>();var root=(UnityEngine.RectTransform)view.transform;var canvas=view.GetComponent<UnityEngine.Canvas>();var pages=root.Find("Content/Layers/Pages");var safe=(UnityEngine.RectTransform)pages.Find("SafeArea");var nav=(UnityEngine.RectTransform)safe.Find("Navigation");var frame=(UnityEngine.RectTransform)nav.Find("SelectionFrame");
if(step==1){var control=(UnityEngine.RectTransform)nav.Find(tabs[clickIndex]+"Tab");control.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();clickIndex++;deadline=UnityEngine.Time.realtimeSinceStartup+(clickIndex==tabs.Length?.8f:.06f);if(clickIndex==tabs.Length)step=2;return;}
if(step==2){
var target=(UnityEngine.Vector2)main.GetType().GetProperty("targetSize",flags).GetValue(main,null);if(UnityEngine.Vector2.Distance(canvas.pixelRect.size,target)>1f)throw new System.Exception("Simulator target mismatch");
var c=new UnityEngine.Vector3[4];frame.GetWorldCorners(c);var gap=root.InverseTransformPoint(c[0]).y-root.rect.yMin;if(System.Math.Abs(gap)>.2f)throw new System.Exception("Selected surface bottom gap="+gap);var capTop=c[2].y;
var bar=(UnityEngine.RectTransform)pages.Find("BottomBar");bar.GetWorldCorners(c);if(System.Math.Abs(root.InverseTransformPoint(c[0]).y-root.rect.yMin)>.2f)throw new System.Exception("Bar bottom gap");
var min=safe.TransformPoint(safe.rect.min);var max=safe.TransformPoint(safe.rect.max);var margin=float.MaxValue;
foreach(var name in tabs.Distinct()){var tab=(UnityEngine.RectTransform)nav.Find(name+"Tab");tab.GetWorldCorners(c);margin=UnityEngine.Mathf.Min(margin,c[0].y-min.y);if(c[0].y<min.y||c[0].x<min.x-.2f||c[2].x>max.x+.2f)throw new System.Exception(name+" unsafe tab");}
if(nav.Find("GlossBackground").gameObject.activeSelf)throw new System.Exception("Redundant gradient enabled");var home=(UnityEngine.RectTransform)nav.Find("HomeTab");if(System.Math.Abs(frame.anchoredPosition.x-home.anchoredPosition.x-home.rect.width*.5f)>.2f)throw new System.Exception("Selection did not settle on Home");
var play=(UnityEngine.RectTransform)((UnityEngine.UI.Button)typeof(ClutterHunt.MainMenuView).GetField("playButton",flags).GetValue(view)).transform;play.GetWorldCorners(c);if(c[0].y<=capTop)throw new System.Exception("Navigation overlaps play control");
report.AppendLine(names[n]+" | canvas="+canvas.pixelRect+" | safe="+UnityEngine.Device.Screen.safeArea+" | selectedBottomGapUnits="+gap+" | minHitSafeMarginPixels="+margin+" | five wired tab callbacks and rapid retarget passed");
var rt=(UnityEngine.RenderTexture)playView.GetField("m_TargetTexture",flags).GetValue(window);if(rt.width!=(int)target.x||rt.height!=(int)target.y)throw new System.Exception("Render texture mismatch");var old=UnityEngine.RenderTexture.active;var png=new UnityEngine.Texture2D(rt.width,rt.height,UnityEngine.TextureFormat.RGBA32,false);
try{UnityEngine.RenderTexture.active=rt;png.ReadPixels(new UnityEngine.Rect(0,0,rt.width,rt.height),0,0);png.Apply();if(UnityEngine.SystemInfo.graphicsUVStartsAtTop){var colors=png.GetPixels32();for(var y=0;y<png.height/2;y++)for(var x=0;x<png.width;x++){var a=y*png.width+x;var b=(png.height-1-y)*png.width+x;var col=colors[a];colors[a]=colors[b];colors[b]=col;}png.SetPixels32(colors);png.Apply();}
foreach(var x in new[]{png.width/10,png.width/2,png.width*9/10}){var col=png.GetPixel(x,1);if(!(col.b>.65f&&col.r<.2f))throw new System.Exception("Bottom paint="+col);}
System.IO.File.WriteAllBytes("/private/tmp/menu-safe-layout/captures/"+files[n]+".png",png.EncodeToPNG());}finally{UnityEngine.RenderTexture.active=old;UnityEngine.Object.Destroy(png);}
n++;if(n<names.Length){step=0;deadline=UnityEngine.Time.realtimeSinceStartup+.2f;return;}System.IO.File.WriteAllText("/private/tmp/menu-safe-layout/device-verification.txt",report.ToString());System.IO.File.WriteAllText("/private/tmp/menu-safe-layout/qa-success.txt","Four actual Simulator profiles passed: continuous footer, safe hits, wired five-tab rapid switching, Home play clearance and bottom pixels.");finish();
}
}catch(System.Exception error){System.IO.File.WriteAllText("/private/tmp/menu-safe-layout/device-error.txt",error.ToString());finish();UnityEngine.Debug.LogException(error);}
};UnityEditor.EditorApplication.update+=tick;return "Queued MainMenu native Simulator QA; restores device and save wiring.";
