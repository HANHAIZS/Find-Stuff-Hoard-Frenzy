using NUnit.Framework;
using UnityEngine;
namespace ClutterHunt.Tests
{
    public sealed class LevelPinchGestureTests
    {
        private static ViewportContact C(int id,float x,float y,TouchPhase phase=TouchPhase.Moved)=>new ViewportContact(id,new Vector2(x,y),phase);
        [Test]public void MidpointStaysAtInitialPressAndPairTranslationDoesNotZoom()
        {
            var gesture=new LevelPinchGesture();gesture.Step(new[]{C(4,100,200,TouchPhase.Began)},p=>true);
            var start=gesture.Step(new[]{C(4,100,200),C(8,300,200,TouchPhase.Began)},p=>true);
            Assert.That(start.Began&&start.BlockHud,Is.True);Assert.That(start.Focus,Is.EqualTo(new Vector2(200,200)));Assert.That(start.Ratio,Is.EqualTo(1));
            var translated=gesture.Step(new[]{C(4,140,260),C(8,340,260)},p=>true);
            Assert.That(translated.Focus,Is.EqualTo(start.Focus));Assert.That(translated.Ratio,Is.EqualTo(1).Within(.0001));
            var spread=gesture.Step(new[]{C(4,40,260),C(8,440,260)},p=>true);Assert.That(spread.Ratio,Is.EqualTo(2).Within(.0001));
        }
        [Test]public void EarliestTwoIdsSurviveArrayReorderingAndIgnoreAThirdFinger()
        {
            var gesture=new LevelPinchGesture();gesture.Step(new[]{C(9,100,200,TouchPhase.Began)},p=>true);gesture.Step(new[]{C(9,100,200),C(3,300,200,TouchPhase.Began)},p=>true);
            var next=gesture.Step(new[]{C(77,900,800,TouchPhase.Began),C(3,400,200),C(9,0,200)},p=>true);
            Assert.That(next.Ratio,Is.EqualTo(2).Within(.0001));Assert.That(next.Focus,Is.EqualTo(new Vector2(200,200)));
        }
        [Test]public void LosingPrimaryFingerWaitsForEveryContactToLiftBeforeAnotherPinch()
        {
            var gesture=new LevelPinchGesture();gesture.Step(new[]{C(1,0,0,TouchPhase.Began),C(2,100,0,TouchPhase.Began)},p=>true);
            var lost=gesture.Step(new[]{C(1,0,0,TouchPhase.Ended),C(2,100,0),C(3,200,0,TouchPhase.Began)},p=>true);Assert.That(lost.BlockHud,Is.True);Assert.That(lost.Zoom,Is.False);
            var held=gesture.Step(new[]{C(2,100,0),C(3,300,0)},p=>true);Assert.That(held.BlockHud,Is.True);Assert.That(held.Began||held.Zoom,Is.False);
            Assert.That(gesture.Step(new ViewportContact[0],p=>true).BlockHud,Is.True,"Release frame must still shield UI click callbacks.");
            Assert.That(gesture.Step(new ViewportContact[0],p=>true).BlockHud,Is.False);
            Assert.That(gesture.Step(new[]{C(5,10,0,TouchPhase.Began),C(6,100,0,TouchPhase.Began)},p=>true).Began,Is.True);
        }
        [Test]public void HudOriginCannotJoinBoardZoomOrGenerateALatePinch()
        {
            var gesture=new LevelPinchGesture();gesture.Step(new[]{C(1,0,900,TouchPhase.Began)},p=>p.y<500);
            var mixed=gesture.Step(new[]{C(1,0,900),C(2,100,200,TouchPhase.Began)},p=>p.y<500);Assert.That(mixed.BlockHud,Is.True);Assert.That(mixed.Began||mixed.Zoom,Is.False);
            var moved=gesture.Step(new[]{C(1,0,200),C(2,100,200)},p=>true);Assert.That(moved.Began||moved.Zoom,Is.False);
        }
        [Test]public void CancellationKeepsHandsLatchedUntilAllUpAndResetStartsFresh()
        {
            var gesture=new LevelPinchGesture();gesture.Step(new[]{C(1,0,0,TouchPhase.Began),C(2,100,0,TouchPhase.Began)},p=>true);gesture.Cancel();
            Assert.That(gesture.Step(new[]{C(1,0,0),C(2,200,0)},p=>true).Zoom,Is.False);
            gesture.Reset();var fresh=gesture.Step(new[]{C(3,0,0,TouchPhase.Began),C(4,50,0,TouchPhase.Began)},p=>true);Assert.That(fresh.Began,Is.True);Assert.That(fresh.Ratio,Is.EqualTo(1));
        }
    }
}
