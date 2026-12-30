using System.Collections.Generic;

using Agnostic.Input;

using NUnit.Framework;

namespace Game.Input.Tests {

    // Controls the player changed: off by default, kept as what differs, put back into the next map.
    public class GameInputBindingsTests {

        private Dictionary<string, string> kept;
        private int told;

        private static ActionMapDef Map(string fire = "key.space") {
            ActionMapDef def = new ActionMapDef();
            ActionSetDef set = new ActionSetDef { id = "gameplay" };
            set.actions.Add(Button("fire", fire));
            set.actions.Add(Button("skill", "key.e"));
            ActionDef pause = Button("pause", "key.escape");
            pause.rebindable = false;
            set.actions.Add(pause);
            def.actionSets.Add(set);
            return def;
        }

        private static ActionDef Button(string id, string control) {
            ActionDef action = new ActionDef { id = id };
            action.bindings.Add(new BindingDef { device = BindingDevice.keyboard, control = control });
            return action;
        }

        private static string FireOf(ActionMapDef def) {
            return def.actionSets[0].actions[0].bindings[0].control;
        }

        [SetUp]
        public void SetUp() {
            kept = new Dictionary<string, string>();
            told = 0;
            GameInputBindings.enabled = true;
            GameInputBindings.read = key => kept.TryGetValue(key, out string text) ? text : "";
            GameInputBindings.write = (key, text) => kept[key] = text;
            GameInputBindings.changed = def => told++;
        }

        [TearDown]
        public void TearDown() {
            GameInputBindings.enabled = false;
            GameInputBindings.Use(null);
            GameInputBindings.read = null;
            GameInputBindings.write = null;
            GameInputBindings.changed = null;
        }

        [Test]
        public void OffChangesNothing() {
            GameInputBindings.Use(Map());
            GameInputBindings.Rebind("fire", 0, "", "key.f");
            GameInputBindings.enabled = false;
            ActionMapDef def = Map();
            Assert.AreEqual(0, GameInputBindings.Use(def));
            Assert.AreEqual("key.space", FireOf(def));
            Assert.AreEqual(RebindResult.noAction, GameInputBindings.Rebind("fire", 0, "", "key.g"));
            Assert.AreEqual("key.space", FireOf(def));
        }

        [Test]
        public void AChangeIsKeptForTheNextStart() {
            ActionMapDef def = Map();
            GameInputBindings.Use(def);
            Assert.AreEqual(RebindResult.ok, GameInputBindings.Rebind("fire", 0, "", "key.f"));
            Assert.AreEqual("key.f", FireOf(def));
            Assert.AreEqual(1, told);

            ActionMapDef next = Map();
            Assert.AreEqual(0, GameInputBindings.Use(next));
            Assert.AreEqual("key.f", FireOf(next));
            Assert.AreEqual("key.f", GameInputBindings.ControlAt("fire", 0, ""));
        }

        [Test]
        public void AnActionNobodyTouchedFollowsTheNewMap() {
            GameInputBindings.Use(Map());
            GameInputBindings.Rebind("skill", 0, "", "key.q");
            ActionMapDef next = Map("key.enter");
            GameInputBindings.Use(next);
            Assert.AreEqual("key.enter", FireOf(next));
            Assert.AreEqual("key.q", GameInputBindings.ControlAt("skill", 0, ""));
        }

        [Test]
        public void AChangeForAnActionThatIsGoneIsCountedAndLeftOut() {
            kept[GameInputBindings.storeKey] = "dance:0=key.d;fire:0=key.f";
            ActionMapDef def = Map();
            Assert.AreEqual(1, GameInputBindings.Use(def));
            Assert.AreEqual("key.f", FireOf(def));
        }

        [Test]
        public void ResetGoesBackToTheShippedMap() {
            GameInputBindings.Use(Map());
            GameInputBindings.Rebind("fire", 0, "", "key.f");
            Assert.IsTrue(GameInputBindings.Reset("fire"));
            ActionMapDef next = Map();
            Assert.AreEqual(0, GameInputBindings.Use(next));
            Assert.AreEqual("key.space", FireOf(next));
        }

        [Test]
        public void ALockedActionAndANameThatIsNoControlAreRefused() {
            GameInputBindings.Use(Map());
            Assert.AreEqual(RebindResult.locked, GameInputBindings.Rebind("pause", 0, "", "key.p"));
            Assert.AreEqual(RebindResult.badControl, GameInputBindings.Rebind("fire", 0, "", "nonsense"));
            Assert.AreEqual(0, told);
            Assert.AreEqual(0, kept.Count);
        }

        [Test]
        public void AClashIsToldAndNotForbidden() {
            GameInputBindings.Use(Map());
            Assert.AreEqual(1, GameInputBindings.ClashCount("fire", 0, "", "key.e"));
            Assert.AreEqual(RebindResult.ok, GameInputBindings.Rebind("fire", 0, "", "key.e"));
        }
    }
}
