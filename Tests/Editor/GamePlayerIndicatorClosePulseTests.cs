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
    }
}
