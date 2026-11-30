using UnityEngine;

// Area above ground where selling, refuelling, repairing and upgrading are allowed.
public static class SurfaceStation
{
    public static bool Contains(Vector2 p) =>
        Mathf.Abs(p.x) < 2.5f && p.y > 0.5f && p.y < 6f;
}
