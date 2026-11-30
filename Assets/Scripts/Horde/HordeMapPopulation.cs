using UnityEngine;
using UnityEngine.AI;

internal readonly struct HordeMapPopulation
{
    public static readonly HordeMapPopulation Standard = new HordeMapPopulation(1f, int.MaxValue);

    private readonly float _waveMultiplier;
    public readonly int AliveLimit;

    private HordeMapPopulation(float waveMultiplier, int aliveLimit)
    {
        _waveMultiplier = waveMultiplier;
        AliveLimit = aliveLimit;
    }

    public int WaveSize(int configuredCount) => Mathf.CeilToInt(configuredCount * _waveMultiplier);

    public static HordeMapPopulation Measure()
    {
        // Called once after the night scene loads, including when a different layout was rolled.
        var mesh = NavMesh.CalculateTriangulation();
        float area = 0f;
        for (int i = 0; i < mesh.indices.Length; i += 3)
        {
            Vector3 a = mesh.vertices[mesh.indices[i]];
            Vector3 b = mesh.vertices[mesh.indices[i + 1]];
            Vector3 c = mesh.vertices[mesh.indices[i + 2]];
            area += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            if (area > 4500f)
                return Standard;
        }

        if (area <= 0f)
            return Standard;
        return area <= 2500f
            ? new HordeMapPopulation(0.5f, 12)
            : new HordeMapPopulation(0.75f, 20);
    }
}
