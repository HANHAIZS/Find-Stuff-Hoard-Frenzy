using System;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public sealed class FreezeGrowthTests
{
    private GameObject root;
    private Texture2D texture;
    private Sprite sprite;
    private object presentation;
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private RectTransform Rect(string name,Transform parent)
    {var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.sizeDelta=new Vector2(720,1560);return r;}
    [SetUp] public void Setup()
    {
        root=new GameObject("Freeze fixture",typeof(RectTransform),typeof(Canvas));
        texture=new Texture2D(1,1);texture.SetPixel(0,0,Color.white);texture.Apply();sprite=Sprite.Create(texture,new Rect(0,0,1,1),Vector2.one*.5f);
        var viewport=Rect("Viewport",root.transform);var host=Rect("Effects",root.transform);var hud=Rect("HUD",root.transform);
        var source=Rect("Source",root.transform).gameObject.AddComponent<Image>();source.sprite=sprite;
        var type=typeof(LevelModel).Assembly.GetType("ClutterHunt.FreezeTimePresentation");
        presentation=Activator.CreateInstance(type,new object[]{host,hud,viewport,source,sprite,sprite,sprite,sprite,sprite,null,null});
        type.GetMethod("Begin").Invoke(presentation,new object[]{60f});
    }
    [TearDown] public void Cleanup()
    {UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(sprite);UnityEngine.Object.DestroyImmediate(texture);}
    private Image Image(string name)=>root.GetComponentsInChildren<Image>(true).Single(i=>i.name==name);
    private void Sample(float remaining)=>presentation.GetType().GetMethod("Sample").Invoke(presentation,new object[]{remaining,0f,false});
    [Test] public void AirbornePauseShakesBeforeFlightAndSettlesAtArrival()
    {
        var flyer=Image("Flying Frozen Watch");Sample(60f+1.4f-.44f);var angle=flyer.rectTransform.localRotation;
        Sample(60f+1.4f-.49f);Assert.That(Quaternion.Angle(angle,flyer.rectTransform.localRotation),Is.GreaterThan(1),"Airborne hold needs visible shake.");
        Sample(60f);Assert.That(flyer.gameObject.activeSelf,Is.False);Assert.That(Image("Iced Pocket Watch").gameObject.activeSelf,Is.True);
    }
    [Test] public void AirborneShakeHasOnlyAFewSlowSwings()
    {
        var flyer=Image("Flying Frozen Watch");var changes=0;var previous=0f;
        for(var i=0;i<10;i++)
        {
            Sample(60f+1.4f-(.34f+i*.04f));var angle=Mathf.DeltaAngle(0,flyer.rectTransform.localEulerAngles.z);
            if(Mathf.Abs(angle)<.1f)continue;var sign=Mathf.Sign(angle);if(previous!=0&&sign!=previous)changes++;previous=sign;
        }
        Assert.That(changes,Is.LessThanOrEqualTo(3),"Central hold should rock slowly rather than vibrate rapidly.");
    }
    private UIVertex[] Vertices(float age)
    {
        Sample(60-age);var frost=Image("Screen Frost");
        using(var helper=new VertexHelper())
        {
            frost.GetType().GetMethod("OnPopulateMesh",Private,null,new[]{typeof(VertexHelper)},null).Invoke(frost,new object[]{helper});
            var vertices=new UIVertex[helper.currentVertCount];for(var i=0;i<vertices.Length;i++)helper.PopulateUIVertex(ref vertices[i],i);return vertices;
        }
    }
    private static UIVertex At(UIVertex[] v,float x)=>v.OrderBy(p=>Vector2.Distance(p.position,new Vector2(x,0))).First();
    [Test] public void FrostGrowsInwardWithFeatheredGradientAndTransparentCenter()
    {
        var early=Vertices(.2f);var late=Vertices(.7f);
        Assert.That(At(early,-355).color.a,Is.GreaterThan(0),"Outer edge appears first.");
        Assert.That(At(early,-285).color.a,Is.LessThan(At(late,-285).color.a),"Inner ice must reveal later than the rim.");
        Assert.That(At(late,0).color.a,Is.Zero,"Center stays transparent.");
        var rim=At(late,-355).color;var inner=At(late,-310).color;
        Assert.That(inner.b,Is.GreaterThan(inner.r),"Inside transitions toward ice blue.");
        Assert.That(rim.r,Is.GreaterThan(inner.r),"Outer rim remains whiter.");
        Assert.That(late.Length,Is.GreaterThan(4),"Spatial reveal requires geometry across the border.");
    }
}
