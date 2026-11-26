using System;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using NUnit.Framework;
namespace ClutterHunt.Tests
{
    public sealed class BasketColorAssignmentTests
    {
        [Test] public void ManySeedsKeepThreeCategoriesDistinctAndReplacementUnlikeItsPredecessor()
        {
            var type=typeof(FirstLevelView).Assembly.GetType("ClutterHunt.BasketColorAssignments");
            for(var seed=0;seed<100;seed++)
            {
                var palette=Activator.CreateInstance(type,new object[]{seed});var assign=type.GetMethod("Assign");
                var colors=new int[3];
                for(var i=0;i<3;i++)colors[i]=(int)assign.Invoke(palette,new object[]{i,i});
                Assert.That(colors.Distinct().Count(),Is.EqualTo(3));
                for(var category=3;category<30;category++)
                {
                    var slot=category%3;var old=colors[slot];
                    colors[slot]=(int)assign.Invoke(palette,new object[]{slot,category});
                    Assert.That(colors[slot],Is.Not.EqualTo(old));Assert.That(colors.Distinct().Count(),Is.EqualTo(3));
                    Assert.That((int)assign.Invoke(palette,new object[]{slot,category}),Is.EqualTo(colors[slot]));
                }
                type.GetMethod("Reset").Invoke(palette,null);
                for(var i=0;i<3;i++)colors[i]=(int)assign.Invoke(palette,new object[]{i,i});
                Assert.That(colors.Distinct().Count(),Is.EqualTo(3));
            }
        }
    }
}
