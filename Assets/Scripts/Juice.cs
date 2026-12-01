using UnityEngine;

// Small visual effects: short particle bursts that clean themselves up.
public static class Juice
{
    static Material spriteMat;

    // Puff of debris at a world position. Used when a block breaks.
    public static void Burst(Vector3 pos, Color col, int count = 10, float speed = 2.2f)
    {
        var go = new GameObject("Burst");
        go.transform.position = pos;

        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;   // configure while stopped, then Play() below
        main.loop = false;
        main.duration = 0.4f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
        main.startColor = col;
        main.gravityModifier = 0.8f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.25f;

        var rend = go.GetComponent<ParticleSystemRenderer>();
        if (spriteMat == null) spriteMat = new Material(Shader.Find("Sprites/Default"));
        rend.sharedMaterial = spriteMat;
        rend.sortingOrder = 6;

        ps.Play();
    }
}
