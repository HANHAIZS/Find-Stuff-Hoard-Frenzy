using ClutterHunt;
using NUnit.Framework;
public sealed class UiMotionTests
{
    [Test] public void SettingsBezierMatchesCssCoordinatesAndAllowsLightOvershoot()
    {
        Assert.That(SettingsRailEasing.Evaluate(0),Is.Zero);
        Assert.That(SettingsRailEasing.Evaluate(1),Is.EqualTo(1));
        // At parametric u=.5, x=.35 and y=1.0625 for the supplied cubic curve.
        Assert.That(SettingsRailEasing.Evaluate(.35f),Is.EqualTo(1.0625f).Within(.0001f));
        var maximum=0f;
        for(var i=0;i<=100;i++)maximum=UnityEngine.Mathf.Max(maximum,SettingsRailEasing.Evaluate(i/100f));
        Assert.That(maximum,Is.GreaterThan(1.05f).And.LessThan(1.2f));
    }
    [Test] public void PopupCurveHasRequestedEndpointsAndLightOvershoot()
    {
        Assert.That(UiPopupMotion.OpenScale(0),Is.EqualTo(.85f).Within(.00001f));
        Assert.That(UiPopupMotion.OpenScale(.7f),Is.EqualTo(1.03f).Within(.00001f));
        Assert.That(UiPopupMotion.OpenScale(1),Is.EqualTo(1).Within(.00001f));
        for(var i=0;i<=100;i++)Assert.That(UiPopupMotion.OpenScale(i/100f),Is.InRange(.85f,1.03001f));
        Assert.That(UiPopupMotion.OpenSeconds,Is.EqualTo(.25f));Assert.That(UiPopupMotion.CloseSeconds,Is.EqualTo(.15f));
    }
}
