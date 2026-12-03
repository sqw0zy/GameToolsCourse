using System.Linq;
using Unity.Profiling;
using UnityEngine;

public sealed class PerformanceLoad : MonoBehaviour
{
    private static readonly ProfilerMarker SlowMarker =
        new ProfilerMarker("Course.NearestPoint.Slow");
    private static readonly ProfilerMarker FastMarker =
        new ProfilerMarker("Course.NearestPoint.Fast");

    [SerializeField] private Transform target;
    [SerializeField, Min(1000)] private int pointCount = 20000;
    [SerializeField] private bool optimizedPath;

    public float NearestDistance { get; private set; }

    private void Update()
    {
        if (target == null)
            return;

        NearestDistance = optimizedPath
            ? FindNearestFast(target.position)
            : FindNearestSlow(target.position);
    }

    private Vector3 CreatePoint(int index)
    {
        float x = Mathf.Sin(index * 0.13f) * 50f;
        float z = Mathf.Cos(index * 0.17f) * 50f;
        return new Vector3(x, 0f, z);
    }

    private float FindNearestSlow(Vector3 origin)
    {
        using (SlowMarker.Auto())
        {
            return Enumerable.Range(0, pointCount)
                .Select(CreatePoint)
                .Select(point => Vector3.Distance(point, origin))
                .OrderBy(distance => distance)
                .First();
        }
    }

    private float FindNearestFast(Vector3 origin)
    {
        using (FastMarker.Auto())
        {
            float nearestSqr = float.PositiveInfinity;
            for (int i = 0; i < pointCount; i++)
            {
                float sqr = (CreatePoint(i) - origin).sqrMagnitude;
                if (sqr < nearestSqr)
                    nearestSqr = sqr;
            }
            return Mathf.Sqrt(nearestSqr);
        }
    }
}