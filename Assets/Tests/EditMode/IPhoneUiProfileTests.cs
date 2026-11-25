using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ClutterHunt.Tests
{
    public sealed class IPhoneUiProfileTests
    {
        [Serializable]private sealed class Profile { public string friendlyName; public Display[] screens; }
        [Serializable]private sealed class Display { public int width,height; public Orientation[] orientations; }
        [Serializable]private sealed class Orientation { public int orientation; public Area safeArea; }
        [Serializable]private sealed class Area { public float x,y,width,height; }
        [TestCase("Apple iPhone 11",828,1792,68f,88f)]
        [TestCase("Apple iPhone 11 Pro",1125,2436,102f,132f)]
        [TestCase("Apple iPhone 11 Pro Max",1242,2688,102f,132f)]
        public void IPhone11FamilyHasAvailablePortraitLayoutProfiles(string name,int width,int height,float bottom,float top)
        {
            var path="Assets/Settings/DeviceSimulator/iPhonePortrait/"+name+".device";
            if(name=="Apple iPhone 11")path=Path.Combine(Directory.GetDirectories("Library/PackageCache","com.unity.device-simulator.devices@*").Single(),"Editor/Devices/"+name+".device");
            Assert.That(File.Exists(path),Is.True,"Missing native Simulator choice: "+name);
            var profile=JsonUtility.FromJson<Profile>(File.ReadAllText(path));var screen=profile.screens[0];var safe=screen.orientations.Single(o=>o.orientation==1).safeArea;
            Assert.That(profile.friendlyName,Is.EqualTo(name));Assert.That(screen.width,Is.EqualTo(width));Assert.That(screen.height,Is.EqualTo(height));
            Assert.That(safe.x,Is.Zero);Assert.That(safe.y,Is.EqualTo(bottom));Assert.That(safe.width,Is.EqualTo(width));Assert.That(height-safe.y-safe.height,Is.EqualTo(top));
        }
    }
}
