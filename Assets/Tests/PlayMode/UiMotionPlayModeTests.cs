using System.Collections;
using ClutterHunt;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
public sealed class UiMotionPlayModeTests
{
    private GameObject root;
    [UnityTearDown] public IEnumerator Cleanup(){Time.timeScale=1;if(root!=null)Object.Destroy(root);yield return null;}
    private UiPopupMotion Build(out RectTransform panel,out RectTransform dim)
    {
        root=new GameObject("MotionTest",typeof(RectTransform),typeof(CanvasGroup));
        panel=new GameObject("PopupContent",typeof(RectTransform)).GetComponent<RectTransform>();panel.SetParent(root.transform,false);
        panel.localScale=new Vector3(.7f,.8f,1);
        dim=new GameObject("DimBackground",typeof(RectTransform)).GetComponent<RectTransform>();dim.SetParent(root.transform,false);
        return UiPopupMotion.Bind(root,panel,dim);
    }
    [UnityTest] public IEnumerator PopupUsesUnscaledTimeRestoresScaleAndFinishesCloseOnce()
    {
        RectTransform panel,dim;var motion=Build(out panel,out dim);var baseline=panel.localScale;Time.timeScale=0;
        motion.Show();Assert.That(motion.ScaleFactor,Is.EqualTo(.85f));Assert.That(panel.GetComponent<CanvasGroup>().alpha,Is.Zero);
        yield return new WaitForSecondsRealtime(.1f);Assert.That(motion.Opacity,Is.GreaterThan(0).And.LessThan(1));
        Assert.That(dim.GetComponent<CanvasGroup>().alpha,Is.EqualTo(motion.Opacity).Within(.001f));
        yield return new WaitForSecondsRealtime(.2f);Assert.That(panel.localScale,Is.EqualTo(baseline));Assert.That(motion.IsAnimating,Is.False);
        var callbacks=0;motion.Hide(()=>callbacks++);Assert.That(root.activeSelf,Is.True);Assert.That(root.GetComponent<CanvasGroup>().interactable,Is.False);
        Assert.That(root.GetComponent<CanvasGroup>().blocksRaycasts,Is.True);
        yield return new WaitForSecondsRealtime(.18f);Assert.That(callbacks,Is.EqualTo(1));Assert.That(root.activeSelf,Is.False);Assert.That(panel.localScale,Is.EqualTo(baseline));
        motion.Show();yield return new WaitForSecondsRealtime(.3f);motion.Hide(()=>callbacks++);yield return null;motion.Show();
        yield return new WaitForSecondsRealtime(.3f);Assert.That(callbacks,Is.EqualTo(1));Assert.That(root.activeSelf,Is.True);Assert.That(panel.localScale,Is.EqualTo(baseline));
        motion.Hide(()=>callbacks++);root.SetActive(false);yield return null;Assert.That(callbacks,Is.EqualTo(2));
    }
    [UnityTest] public IEnumerator LayoutCanChangeDuringOpenWithoutScaleDrift()
    {
        RectTransform panel,dim;var motion=Build(out panel,out dim);motion.Show();yield return new WaitForSecondsRealtime(.08f);
        var newLayout=new Vector3(.4f,.5f,.9f);panel.localScale=newLayout;
        yield return new WaitForSecondsRealtime(.25f);Assert.That(panel.localScale,Is.EqualTo(newLayout));
        motion.Hide(()=>{});yield return new WaitForSecondsRealtime(.18f);Assert.That(panel.localScale,Is.EqualTo(newLayout));
        motion.Show();yield return new WaitForSecondsRealtime(.3f);Assert.That(panel.localScale,Is.EqualTo(newLayout));
    }
    [UnityTest] public IEnumerator ReplacingWindowCompletesOldCloseBeforeNewInput()
    {
        RectTransform panel,dim;var first=Build(out panel,out dim);
        var parent=new GameObject("MotionHost",typeof(RectTransform));root.transform.SetParent(parent.transform,false);
        var secondRoot=new GameObject("SecondPopup",typeof(RectTransform));secondRoot.transform.SetParent(parent.transform,false);
        var secondPanel=new GameObject("PopupContent",typeof(RectTransform)).GetComponent<RectTransform>();secondPanel.SetParent(secondRoot.transform,false);
        var second=UiPopupMotion.Bind(secondRoot,secondPanel,null);first.Show();yield return null;
        var retired=0;first.Hide(()=>retired++);second.Show();
        Assert.That(retired,Is.EqualTo(1));Assert.That(first.gameObject.activeSelf,Is.False);Assert.That(secondRoot.activeSelf,Is.True);
        Object.Destroy(parent);yield return null;root=null;
    }
    [UnityTest] public IEnumerator ButtonPressReleaseExitSubmitAndDisablePreserveAuthoredScale()
    {
        root=new GameObject("Button",typeof(RectTransform),typeof(Image),typeof(Button));var button=root.GetComponent<Button>();
        var baseline=new Vector3(.6f,.8f,1);root.transform.localScale=baseline;UiMotion.BindButton(button);UiMotion.BindButton(button);
        Assert.That(root.GetComponents<UiButtonPress>(),Has.Length.EqualTo(1));var effect=root.GetComponent<UiButtonPress>();
        var count=0;button.onClick.AddListener(()=>count++);Time.timeScale=0;
        var data=new PointerEventData(null){pointerId=1,button=PointerEventData.InputButton.Left};
        effect.OnPointerDown(data);yield return new WaitForSecondsRealtime(.08f);Assert.That(root.transform.localScale.x,Is.EqualTo(baseline.x*.93f).Within(.001f));
        effect.OnPointerUp(data);yield return new WaitForSecondsRealtime(.07f);Assert.That(root.transform.localScale.x,Is.GreaterThan(baseline.x));
        yield return new WaitForSecondsRealtime(.13f);Assert.That(root.transform.localScale,Is.EqualTo(baseline));Assert.That(count,Is.Zero);
        effect.OnPointerDown(data);yield return null;effect.OnPointerExit(data);yield return new WaitForSecondsRealtime(.2f);Assert.That(root.transform.localScale,Is.EqualTo(baseline));
        effect.OnSubmit(null);yield return new WaitForSecondsRealtime(.03f);Assert.That(root.transform.localScale.x,Is.LessThan(baseline.x));
        yield return new WaitForSecondsRealtime(.2f);Assert.That(root.transform.localScale,Is.EqualTo(baseline));
        effect.OnPointerDown(data);yield return null;button.interactable=false;yield return null;Assert.That(root.transform.localScale,Is.EqualTo(baseline));
        button.interactable=true;effect.OnPointerDown(data);yield return null;root.SetActive(false);Assert.That(root.transform.localScale,Is.EqualTo(baseline));
    }
    [UnityTest] public IEnumerator SettingsActionsFallFromOwnPositionsWithStaggerAndAnimatedGear()
    {
        root=new GameObject("RailTest",typeof(RectTransform));
        var rail=new GameObject("PopupContent",typeof(RectTransform)).GetComponent<RectTransform>();rail.SetParent(root.transform,false);
        var buttons=new Button[4];
        for(var i=0;i<4;i++)
        {
            var go=new GameObject("Action"+i,typeof(RectTransform),typeof(Button));go.transform.SetParent(rail,false);
            ((RectTransform)go.transform).anchoredPosition=new Vector2(-48,152+i*144);buttons[i]=go.GetComponent<Button>();
        }
        var motion=UiPopupMotion.Bind(root,rail,null);motion.AnimatePanel=false;
        var gear=new GameObject("Gear",typeof(RectTransform),typeof(Button)).GetComponent<RectTransform>();gear.SetParent(rail,false);
        UiMotion.BindButton(gear.GetComponent<Button>());
        var sequence=root.AddComponent<UiSettingsRailMotion>();sequence.Initialize(motion,buttons,gear);
        Time.timeScale=0;motion.Show();sequence.Open();
        Assert.That(((RectTransform)buttons[0].transform).anchoredPosition.y,Is.EqualTo(178f));
        Assert.That(buttons[0].transform.localScale.x,Is.EqualTo(.72f).Within(.001f));
        Assert.That(motion.OpenDuration,Is.EqualTo(.715f).Within(.001f));
        Assert.That(motion.CloseDuration,Is.EqualTo(.475f).Within(.001f));
        yield return new WaitForSecondsRealtime(.06f);
        Assert.That(buttons[0].GetComponent<CanvasGroup>().alpha,Is.GreaterThan(buttons[3].GetComponent<CanvasGroup>().alpha));
        Assert.That(rail.localScale,Is.EqualTo(Vector3.one));Assert.That(rail.GetComponent<CanvasGroup>().alpha,Is.EqualTo(1));
        yield return new WaitForSecondsRealtime(.74f);
        for(var i=0;i<4;i++){Assert.That(buttons[i].IsInteractable(),Is.True);Assert.That(Vector2.Distance(((RectTransform)buttons[i].transform).anchoredPosition,new Vector2(-48,152+i*144)),Is.LessThan(.001f));}
        Assert.That(gear.localScale.x,Is.EqualTo(.9f).Within(.001f));
        Assert.That(Quaternion.Angle(gear.localRotation,Quaternion.Euler(0,0,-90)),Is.LessThan(.01f));
        sequence.Close();var closed=0;motion.Hide(()=>closed++);
        yield return new WaitForSecondsRealtime(.035f);
        Assert.That(buttons[3].GetComponent<CanvasGroup>().alpha,Is.LessThan(buttons[0].GetComponent<CanvasGroup>().alpha));
        yield return new WaitForSecondsRealtime(.5f);Assert.That(closed,Is.EqualTo(1));Assert.That(root.activeSelf,Is.False);
        Assert.That(gear.localScale,Is.EqualTo(Vector3.one));Assert.That(gear.localRotation,Is.EqualTo(Quaternion.identity));
        // A close during stagger preserves the visible pose, then restores cached endpoints for reuse.
        motion.Show();sequence.Open();yield return new WaitForSecondsRealtime(.1f);
        var interrupted=((RectTransform)buttons[0].transform).anchoredPosition;
        sequence.Close();motion.Hide(()=>closed++);
        Assert.That(((RectTransform)buttons[0].transform).anchoredPosition,Is.EqualTo(interrupted));
        yield return new WaitForSecondsRealtime(.52f);Assert.That(closed,Is.EqualTo(2));
        motion.Show();sequence.Open();yield return new WaitForSecondsRealtime(.76f);
        Assert.That(buttons[3].IsInteractable(),Is.True);Assert.That(gear.localScale.x,Is.EqualTo(.9f).Within(.001f));
    }
}
