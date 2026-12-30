using System;

using Agnostic.Input;

// Controls the player changed themselves. Off unless the game says so: set `enabled` before the first
// scene is loaded (a RuntimeInitializeOnLoadMethod with BeforeSceneLoad), then a controls page calls
// Rebind, Clear and Reset. What differs from the shipped map is kept; an action the player never
// touched follows the map of the next version.
//
// The rules (which control is one, clashes, locked actions) are ActionBindings of game-lib-bitty-base,
// shared with the other games. It needs a game-lib-bitty-base of 2026-12-29 or later. No engine calls
// here: GameInputActions hands in where the text is kept.
public static class GameInputBindings {

    public const string storeKey = "game-input-bindings";

    public static bool enabled = false;

    // Where the text is kept. GameInputActions fills in PlayerPrefs for what is null.
    public static Func<string, string> read;
    public static Action<string, string> write;

    // The map as it is now, after every change: whoever polls devices has to watch the new controls.
    public static Action<ActionMapDef> changed;

    private static ActionBindings bindings;
    private static ActionMapDef def;

    public static bool active {
        get {
            return enabled && bindings != null;
        }
    }

    // Puts what the player changed into the map, before anything is built from it. Returns how many
    // saved changes could not be used (an action that is gone, say). When off the shipped map stays as it is.
    public static int Use(ActionMapDef map) {

        bindings = null;
        def = null;

        if (!enabled || map == null) {
            return 0;
        }

        bindings = new ActionBindings(map);
        def = map;

        string saved = read != null ? read(storeKey) : null;

        return string.IsNullOrEmpty(saved) ? 0 : bindings.Load(saved);
    }

    // part: "" for a button, or "up", "down", "left", "right" of keys that make a stick.
    public static RebindResult Rebind(string action, int slot, string part, string control) {

        if (!active) {
            return RebindResult.noAction;
        }

        return Keep(bindings.Rebind(action, slot, part, control));
    }

    public static RebindResult Clear(string action, int slot, string part) {

        if (!active) {
            return RebindResult.noAction;
        }

        return Keep(bindings.Clear(action, slot, part));
    }

    public static bool Reset(string action) {

        if (!active || !bindings.Reset(action)) {
            return false;
        }

        Keep(RebindResult.ok);
        return true;
    }

    public static void ResetAll() {

        if (!active) {
            return;
        }

        bindings.ResetAll();
        Keep(RebindResult.ok);
    }

    // "" when there is none.
    public static string ControlAt(string action, int slot, string part) {
        return active ? bindings.ControlAt(action, slot, part) ?? "" : "";
    }

    // How many other actions of the same set already use the control. A clash is told, not forbidden.
    public static int ClashCount(string action, int slot, string part, string control) {
        return active ? bindings.Clashes(action, slot, part, control).Count : 0;
    }

    private static RebindResult Keep(RebindResult result) {

        if (result != RebindResult.ok) {
            return result;
        }

        if (write != null) {
            write(storeKey, bindings.Save());
        }

        if (changed != null) {
            changed(def);
        }

        return result;
    }
}
