#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using ClutterHunt;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
public sealed class LevelPresentationLeasePlayModeTests
{
    private static IEnumerator Wait(ILevelResourceOperation operation)
    {
        var deadline=Time.realtimeSinceStartup+10;
        while(!operation.IsDone&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That(operation.IsDone,Is.True);
    }
    [UnityTest]public IEnumerator SameLevelReloadRetainsSharedContentUntilBothLeasesAreReleased()
    {
        var provider=new ResourcesLevelPresentationProvider();var first=provider.Prepare(2);yield return Wait(first);
        var second=provider.Prepare(2);yield return Wait(second);
        Assert.That(first.Error,Is.Null);Assert.That(second.Error,Is.Null);Assert.That(provider.LeasedPresentationCount,Is.EqualTo(1));
        Assert.That(first.Content.Presentation,Is.SameAs(second.Content.Presentation));var sprite=second.Content.Presentation.itemSprites[0];
        first.Dispose();first.Dispose();Assert.That(provider.LeasedPresentationCount,Is.EqualTo(1));
        Assert.That(second.Content.Presentation.Validate(2),Is.Not.Null);Assert.That(sprite,Is.Not.Null);
        second.Dispose();Assert.That(provider.LeasedPresentationCount,Is.Zero);Assert.That(sprite,Is.Not.Null,"Shared art is not force-unloaded individually.");
        yield return Wait(provider.CollectUnused());
    }
    [UnityTest]public IEnumerator AbandonedPreparationCannotPublishOrRetainLateContent()
    {
        var provider=new ResourcesLevelPresentationProvider();var operation=provider.Prepare(3);var notified=false;operation.Completed+=()=>notified=true;
        operation.Dispose();yield return Wait(operation);
        Assert.That(operation.Content,Is.Null);Assert.That(provider.LeasedPresentationCount,Is.Zero);Assert.That(notified,Is.False);
        yield return Wait(provider.CollectUnused());
    }
    [UnityTest]public IEnumerator MissingPresentationCompletesWithAnErrorAndNoLease()
    {
        var catalog=Object.Instantiate(Resources.Load<LevelPresentationCatalog>(LevelPresentationCatalog.ResourceKey));
        catalog.entries[0].resourceKey="Levels/Presentations/MissingLevel";
        var provider=new ResourcesLevelPresentationProvider();typeof(ResourcesLevelPresentationProvider).GetField("catalog",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(provider,catalog);
        try
        {
            var operation=provider.Prepare(1);yield return Wait(operation);
            Assert.That(operation.Error,Is.Not.Empty);Assert.That(operation.Content,Is.Null);Assert.That(provider.LeasedPresentationCount,Is.Zero);operation.Dispose();
        }
        finally{Object.Destroy(catalog);}
    }
}
#endif
