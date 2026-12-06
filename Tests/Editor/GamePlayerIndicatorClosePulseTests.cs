using NUnit.Framework;

namespace Game.Actor.Tests {

    // Close pulse on an edge indicator (BaseGamePlayerIndicator.ClosePulseStep): one pop when the
    // target first comes inside the range, none while it stays there or hovers at the edge, and a
    // new pop only after it has gone back out past range * rearm.
    public class GamePlayerIndicatorClosePulseTests {

        [Test]
        public void OffWhenDistanceZero() {
            bool armed = true;
            Assert.IsFalse(BaseGamePlayerIndicator.ClosePulseStep(5f, 0f, 1.3f, ref armed));
            Assert.IsTrue(armed);
        }

        [Test]
        public void UnmeasuredDistanceNeverPops() {
            bool armed = true;
            Assert.IsFalse(BaseGamePlayerIndicator.ClosePulseStep(0f, 20f, 1.3f, ref armed));
            Assert.IsTrue(armed);
        }

        [Test]
        public void PopsOnceOnEnteringRange() {
            bool armed = true;
            Assert.IsFalse(BaseGamePlayerIndicator.ClosePulseStep(40f, 20f, 1.3f, ref armed));
            Assert.IsTrue(BaseGamePlayerIndicator.ClosePulseStep(19f, 20f, 1.3f, ref armed));
            Assert.IsFalse(BaseGamePlayerIndicator.ClosePulseStep(15f, 20f, 1.3f, ref armed));
            Assert.IsFalse(armed);
        }

        [Test]
        public void HoveringAtTheEdgeDoesNotStrobe() {
            bool armed = true;
            Assert.IsTrue(BaseGamePlayerIndicator.ClosePulseStep(20f, 20f, 1.3f, ref armed));
            Assert.IsFalse(BaseGamePlayerIndicator.ClosePulseStep(22f, 20f, 1.3f, ref armed));
            Assert.IsFalse(BaseGamePlayerIndicator.ClosePulseStep(19f, 20f, 1.3f, ref armed));
            Assert.IsFalse(BaseGamePlayerIndicator.ClosePulseStep(25.9f, 20f, 1.3f, ref armed));
            Assert.IsFalse(BaseGamePlayerIndicator.ClosePulseStep(18f, 20f, 1.3f, ref armed));
        }

        [Test]
        public void RearmsPastRangeTimesRearm() {
            bool armed = true;
            Assert.IsTrue(BaseGamePlayerIndicator.ClosePulseStep(10f, 20f, 1.3f, ref armed));
            Assert.IsFalse(BaseGamePlayerIndicator.ClosePulseStep(26.5f, 20f, 1.3f, ref armed));
            Assert.IsTrue(armed);
            Assert.IsTrue(BaseGamePlayerIndicator.ClosePulseStep(19f, 20f, 1.3f, ref armed));
        }

        [Test]
        public void RearmBelowOneIsTreatedAsOne() {
            bool armed = true;
            Assert.IsTrue(BaseGamePlayerIndicator.ClosePulseStep(10f, 20f, .5f, ref armed));
            Assert.IsFalse(BaseGamePlayerIndicator.ClosePulseStep(20f, 20f, .5f, ref armed));
            Assert.IsFalse(armed);
            Assert.IsFalse(BaseGamePlayerIndicator.ClosePulseStep(20.5f, 20f, .5f, ref armed));
            Assert.IsTrue(armed);
        }

        // ViewportGap: how far a projected target rect lies off screen (iter 62 closePulseScreenGap).

        [Test]
        public void GapZeroWhenOnOrTouchingScreen() {
            Assert.AreEqual(0f, BaseGamePlayerIndicator.ViewportGap(new UnityEngine.Vector2(.2f, .2f), new UnityEngine.Vector2(.4f, .4f)));
            Assert.AreEqual(0f, BaseGamePlayerIndicator.ViewportGap(new UnityEngine.Vector2(.9f, .3f), new UnityEngine.Vector2(1.5f, .6f)));
            Assert.AreEqual(0f, BaseGamePlayerIndicator.ViewportGap(new UnityEngine.Vector2(1f, .3f), new UnityEngine.Vector2(1.2f, .6f)));
        }

        [Test]
        public void GapMeasuresTheNearestSide() {
            Assert.AreEqual(.25f, BaseGamePlayerIndicator.ViewportGap(new UnityEngine.Vector2(1.25f, .4f), new UnityEngine.Vector2(1.5f, .6f)), 1e-5f);
            Assert.AreEqual(.1f, BaseGamePlayerIndicator.ViewportGap(new UnityEngine.Vector2(-.5f, .4f), new UnityEngine.Vector2(-.1f, .6f)), 1e-5f);
            Assert.AreEqual(.3f, BaseGamePlayerIndicator.ViewportGap(new UnityEngine.Vector2(.4f, 1.3f), new UnityEngine.Vector2(.6f, 1.9f)), 1e-5f);
            Assert.AreEqual(.2f, BaseGamePlayerIndicator.ViewportGap(new UnityEngine.Vector2(.4f, -.9f), new UnityEngine.Vector2(.6f, -.2f)), 1e-5f);
        }

        [Test]
        public void GapOffACornerIsTheLargerAxis() {
            // Off the top-right corner: the rect is only on screen once BOTH axes overlap.
            Assert.AreEqual(.4f, BaseGamePlayerIndicator.ViewportGap(new UnityEngine.Vector2(1.1f, 1.4f), new UnityEngine.Vector2(1.3f, 1.6f)), 1e-5f);
        }
    }
}
