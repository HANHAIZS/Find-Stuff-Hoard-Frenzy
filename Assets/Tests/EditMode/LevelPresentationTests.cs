using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace ClutterHunt.Tests
{
    public sealed class LevelPresentationTests
    {
        [Test] public void EveryPresentationExistsAndMatchesItsOriginalSpriteCount()
        {
            var counts=new[]{38,70,61,83,24,65,126,112,103,131,104};
            var catalog=Resources.Load<LevelPresentationCatalog>(LevelPresentationCatalog.ResourceKey);
            Assert.That(catalog,Is.Not.Null,"Shared-scene light catalog is missing.");catalog.Validate();
            Assert.That(AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(catalog),true),Has.None.EndsWith(".png"));
            for(var n=1;n<=LevelCatalog.Count;n++)
            {
                var asset=Resources.Load<LevelPresentation>(catalog.KeyFor(n));Assert.That(asset,Is.Not.Null);
                Assert.That(asset.levelId,Is.EqualTo(n));Assert.That(asset.itemSprites.Length,Is.EqualTo(counts[n-1]));
                Assert.That(asset.Validate(n).placements.Length,Is.GreaterThan(0));
                Assert.That(asset.nextLevel,Is.EqualTo(n==LevelCatalog.Count?0:n+1));
            }
        }
        [Test] public void WrongIdentityMissingAndDuplicateSpritesAndDamagedEnvelopeAreRejected()
        {
            var source=Resources.Load<LevelPresentation>("Levels/Presentations/NewLevel01");
            var copy=UnityEngine.Object.Instantiate(source);TextAsset broken=null;
            try
            {
                Assert.Throws<InvalidDataException>(()=>copy.Validate(2));
                copy.background=null;Assert.Throws<InvalidDataException>(()=>copy.Validate(1));copy.background=source.background;
                copy.itemSprites=new[]{source.itemSprites[0],source.itemSprites[0]};Assert.Throws<InvalidDataException>(()=>copy.Validate(1));
                copy.itemSprites=new[]{source.itemSprites[0]};Assert.Throws<InvalidDataException>(()=>copy.Validate(1));
                copy.itemSprites=source.itemSprites;broken=new TextAsset("damaged");copy.encryptedLevel=broken;
                Assert.Throws<InvalidDataException>(()=>copy.Validate(1));
            }
            finally {UnityEngine.Object.DestroyImmediate(copy);if(broken!=null)UnityEngine.Object.DestroyImmediate(broken);}
        }
        [Test] public void DuplicateAndIncompleteCatalogsAreRejected()
        {
            var copy=UnityEngine.Object.Instantiate(Resources.Load<LevelPresentationCatalog>(LevelPresentationCatalog.ResourceKey));
            try
            {
                copy.entries[1].levelId=1;Assert.Throws<InvalidDataException>(()=>copy.Validate());
                copy.entries=new LevelPresentationCatalog.Entry[0];Assert.Throws<InvalidDataException>(()=>copy.Validate());
            }
            finally {UnityEngine.Object.DestroyImmediate(copy);}
        }
    }
}
