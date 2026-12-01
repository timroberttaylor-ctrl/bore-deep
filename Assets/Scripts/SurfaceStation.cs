using UnityEngine;

// Area above ground where selling, refuelling, repairing and upgrading are allowed.
public static class SurfaceStation
{
    // The concrete apron is solid: the pod can stand on it even with the ground removed below.
    public const float ApronTop = 0.94f;
    // Where the pod starts, and where it returns after a tow: resting on top of the apron.
    public const float SpawnY = ApronTop + 0.4f + 0.02f;

    public static bool Contains(Vector2 p) =>
        Mathf.Abs(p.x) < 2.5f && p.y > 0.5f && p.y < 6f;

    public static bool InApron(float x, float y) =>
        Mathf.Abs(x) < 2.5f && y >= 0.5f && y < ApronTop;
}
