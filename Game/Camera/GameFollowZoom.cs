using UnityEngine;

// Follow camera density zoom (Action Bikes owner note on build 7: "a little closer when less riders around you").
// The follow size is data.camera.followSize times a factor: closeMul with nobody near, easing to 1 as riders gather.
//
// - Density is a sum of soft weights, one per rival: 1 inside `inner` metres, a smoothstep down to 0 at `outer`. A
//   rider crossing a radius moves the density a little, never a step, so the size cannot pump.
// - full is the density that earns the whole size (2 = two riders on top of you, or several further out).
// - The factor eases with inTau while it falls (pulling in, slow) and outTau while it rises (pack arriving, quicker,
//   so riders coming in from the edge are seen).
// - enabled 0 (no data.camera.followZoom block) keeps the factor at 1: the size is followSize as before.
//
// Pure and static so tests drive it without a scene; GameCameraIsoRig owns the camera and is the one writer of the
// follow size. A later factor (speed, jumps) multiplies the same target rather than writing the size itself.
public struct GameFollowZoomTuning {

    public int enabled;
    public float inner;      // metres: a rival this close counts 1
    public float outer;      // metres: a rival this far or further counts 0
    public float full;       // density that gives factor 1
    public float closeMul;   // factor with no rival near
    public float inTau;      // seconds, while the factor falls (pull in)
    public float outTau;     // seconds, while the factor rises (pull out)

    public static GameFollowZoomTuning Defaults() {
        GameFollowZoomTuning t = new GameFollowZoomTuning();
        t.enabled = 0;
        t.inner = 8f;
        t.outer = 20f;
        t.full = 2f;
        t.closeMul = 0.88f;
        t.inTau = 1.5f;
        t.outTau = 0.5f;
        return t;
    }
}

public static class GameFollowZoom {

    // One rival's weight at ground distance d.
    public static float Weight(float d, float inner, float outer) {

        if (d <= inner) {
            return 1f;
        }

        if (d >= outer || outer <= inner) {
            return 0f;
        }

        float x = 1f - (d - inner) / (outer - inner);
        return x * x * (3f - 2f * x);
    }

    // The factor the density asks for.
    public static float Target(float density, in GameFollowZoomTuning t) {

        if (t.enabled == 0) {
            return 1f;
        }

        float k = t.full > 1e-4f ? Mathf.Clamp01(density / t.full) : 1f;
        return Mathf.Lerp(t.closeMul, 1f, k);
    }

    // Moves factor toward target by dt; frame-rate independent.
    public static float Step(float factor, float target, in GameFollowZoomTuning t, float dt) {

        float tau = target < factor ? t.inTau : t.outTau;

        if (tau <= 1e-6f || dt <= 0f) {
            return dt <= 0f ? factor : target;
        }

        return factor + (target - factor) * (1f - Mathf.Exp(-dt / tau));
    }
}
