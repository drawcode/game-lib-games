#if USE_AGNOSTIC_VEHICLE
using NUnit.Framework;

using Agnostic.Racing;

namespace Game.Race.Tests {

    // Iter 41 determinism: the AI keys RaceAi.Steer's noise and reaction ring on GameRace.raceStep (steps since GO), not on
    // the arcade's lifetime stepCount, which carries a frame-dependent number of held pre-GO steps.
    public class GameRaceAiDriverStepTests {

        [SetUp]
        public void FreshPlayState() {
            GameRace.ResetStatics();
        }

        [Test]
        public void NoRace_RaceStepIsMinusOne_DriverUsesThePassedStep() {
            Assert.AreEqual(-1, GameRace.raceStep);
            Assert.AreEqual(216, GameRaceAiDriver.RaceStepFor(216));
            Assert.AreEqual(0, GameRaceAiDriver.RaceStepFor(0));
        }

        // Why the absolute step had to go: the noise for one race step differs between two GO offsets.
        [Test]
        public void Noise_DependsOnTheStepItIsKeyedOn() {
            uint seed = unchecked(11u ^ 2u * 0x9E3779B1u);
            Assert.AreNotEqual(RaceAi.Unit(seed, 216 + 8, 0u), RaceAi.Unit(seed, 218 + 8, 0u));
            Assert.AreEqual(RaceAi.Unit(seed, 8, 0u), RaceAi.Unit(seed, 8, 0u));
        }
    }
}
#endif
