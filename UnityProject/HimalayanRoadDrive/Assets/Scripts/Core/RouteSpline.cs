using System;
using System.Collections.Generic;
using UnityEngine;

namespace HimalayanRoadDrive
{
    public struct RouteSample
    {
        public Vector3 position;
        public Vector3 tangent;
        public Vector3 right;
        public float cliffSide; // -1 = cliff on left, +1 = cliff on right
        public float distance;
        public float pitchDeg;
    }

    [Serializable]
    public struct TownInfo
    {
        public string name;
        public float t;
        public int elevationMeters;
        public int kmFromShimla;

        public TownInfo(string name, float t, int elevationMeters, int kmFromShimla)
        {
            this.name = name;
            this.t = t;
            this.elevationMeters = elevationMeters;
            this.kmFromShimla = kmFromShimla;
        }
    }

    /// <summary>
    /// Smooth Catmull-Rom spline modeling the NH-5 Himalayan route:
    /// Shimla -> Dhalli Tunnel -> Kufri -> Fagu -> Theog -> Matiana -> Narkanda.
    /// </summary>
    public class RouteSpline
    {
        public const float RoadWidth = 12.0f;
        public const float RoadHalfWidth = RoadWidth * 0.5f;
        public const float LaneOffset = 2.8f; // India left-hand drive

        public readonly TownInfo[] Towns =
        {
            new TownInfo("SHIMLA",        0.02f, 2205, 0),
            new TownInfo("DHALLI TUNNEL", 0.22f, 2290, 9),
            new TownInfo("KUFRI",         0.40f, 2530, 16),
            new TownInfo("FAGU",          0.56f, 2480, 22),
            new TownInfo("THEOG",         0.72f, 2300, 32),
            new TownInfo("MATIANA",       0.86f, 2410, 46),
            new TownInfo("NARKANDA",      0.97f, 2708, 62),
        };

        public readonly float TunnelStartT = 0.19f;
        public readonly float TunnelEndT = 0.26f;

        private readonly Vector3[] _controlPoints =
        {
            new Vector3(   0f,   0f,    0f),
            new Vector3(   0f,   2f,  120f),
            new Vector3(  38f,   8f,  250f),
            new Vector3( 120f,  16f,  365f),
            new Vector3( 230f,  22f,  465f),
            new Vector3( 330f,  26f,  575f),
            new Vector3( 385f,  36f,  720f),
            new Vector3( 330f,  50f,  865f),
            new Vector3( 215f,  64f,  985f),
            new Vector3( 140f,  78f, 1130f),
            new Vector3( 185f,  88f, 1290f),
            new Vector3( 310f,  94f, 1425f),
            new Vector3( 455f,  92f, 1545f),
            new Vector3( 545f,  84f, 1690f),
            new Vector3( 520f,  72f, 1845f),
            new Vector3( 415f,  62f, 1985f),
            new Vector3( 355f,  58f, 2145f),
            new Vector3( 425f,  68f, 2295f),
            new Vector3( 565f,  84f, 2410f),
            new Vector3( 660f, 102f, 2550f),
            new Vector3( 620f, 118f, 2710f),
        };

        private readonly float[] _cliffSides =
        {
            -1f, -1f, -1f, -1f, -1f, -1f,
             1f,  1f,  1f, -1f, -1f, -1f,
            -1f,  1f,  1f,  1f, -1f, -1f,
             1f, -1f, -1f
        };

        private readonly List<RouteSample> _samples = new List<RouteSample>();
        public float TotalLength { get; private set; }
        public int SampleCount => _samples.Count;

        public RouteSpline(int resolution = 420)
        {
            BuildTable(resolution);
        }

        private void BuildTable(int resolution)
        {
            _samples.Clear();
            float dist = 0f;
            Vector3 prev = EvalPos(0f);

            for (int i = 0; i <= resolution; i++)
            {
                float t = (float)i / resolution;
                Vector3 pos = EvalPos(t);
                Vector3 nextPos = EvalPos(Mathf.Min(1f, t + 0.002f));
                Vector3 tan = (nextPos - pos);
                if (tan.sqrMagnitude < 1e-6f) tan = Vector3.forward;
                tan.Normalize();

                Vector3 flatTan = new Vector3(tan.x, 0f, tan.z);
                if (flatTan.sqrMagnitude < 1e-6f) flatTan = Vector3.forward;
                flatTan.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, flatTan).normalized;

                if (i > 0) dist += Vector3.Distance(prev, pos);
                prev = pos;

                float cliffIdx = t * (_cliffSides.Length - 1);
                int c0 = Mathf.Clamp(Mathf.FloorToInt(cliffIdx), 0, _cliffSides.Length - 1);
                float pitchDeg = -Mathf.Asin(Mathf.Clamp(tan.y, -1f, 1f)) * Mathf.Rad2Deg;

                _samples.Add(new RouteSample
                {
                    position = pos,
                    tangent = tan,
                    right = right,
                    cliffSide = _cliffSides[c0],
                    distance = dist,
                    pitchDeg = pitchDeg
                });
            }
            TotalLength = dist;
        }

        private Vector3 EvalPos(float t)
        {
            int count = _controlPoints.Length;
            float f = Mathf.Clamp01(t) * (count - 1);
            int p1 = Mathf.Clamp(Mathf.FloorToInt(f), 0, count - 2);
            float u = f - p1;

            Vector3 v0 = _controlPoints[Mathf.Max(0, p1 - 1)];
            Vector3 v1 = _controlPoints[p1];
            Vector3 v2 = _controlPoints[Mathf.Min(count - 1, p1 + 1)];
            Vector3 v3 = _controlPoints[Mathf.Min(count - 1, p1 + 2)];

            float u2 = u * u;
            float u3 = u2 * u;
            return 0.5f * (
                (2f * v1) +
                (-v0 + v2) * u +
                (2f * v0 - 5f * v1 + 4f * v2 - v3) * u2 +
                (-v0 + 3f * v1 - 3f * v2 + v3) * u3
            );
        }

        public RouteSample SampleAtDistance(float distance)
        {
            float d = Mathf.Clamp(distance, 0f, TotalLength);
            int lo = 0, hi = _samples.Count - 1;
            while (lo < hi - 1)
            {
                int mid = (lo + hi) >> 1;
                if (_samples[mid].distance <= d) lo = mid;
                else hi = mid;
            }
            RouteSample a = _samples[lo];
            RouteSample b = _samples[hi];
            float span = Mathf.Max(0.0001f, b.distance - a.distance);
            float f = Mathf.Clamp01((d - a.distance) / span);

            Vector3 tan = Vector3.Slerp(a.tangent, b.tangent, f).normalized;
            Vector3 right = Vector3.Slerp(a.right, b.right, f).normalized;
            return new RouteSample
            {
                position = Vector3.Lerp(a.position, b.position, f),
                tangent = tan,
                right = right,
                cliffSide = f < 0.5f ? a.cliffSide : b.cliffSide,
                distance = d,
                pitchDeg = Mathf.Lerp(a.pitchDeg, b.pitchDeg, f)
            };
        }

        public RouteSample SampleAtT(float t)
        {
            return SampleAtDistance(Mathf.Clamp01(t) * TotalLength);
        }

        public bool IsInTunnel(float distance)
        {
            float t = TotalLength > 0.01f ? distance / TotalLength : 0f;
            return t >= TunnelStartT && t <= TunnelEndT;
        }

        public RouteSample FindClosestSample(Vector3 worldPos, float hintDist = -1f)
        {
            int best = 0;
            float bestSq = float.MaxValue;
            for (int i = 0; i < _samples.Count; i++)
            {
                if (hintDist >= 0f && Mathf.Abs(_samples[i].distance - hintDist) > 450f) continue;
                float sq = (_samples[i].position - worldPos).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = i;
                }
            }
            return _samples[best];
        }

        public TownInfo GetNearestTown(float distance, out float kmLeft)
        {
            float t = TotalLength > 0.01f ? Mathf.Clamp01(distance / TotalLength) : 0f;
            TownInfo current = Towns[0];
            for (int i = 0; i < Towns.Length; i++)
            {
                if (t >= Towns[i].t - 0.03f) current = Towns[i];
            }
            kmLeft = Mathf.Max(0f, (1f - t) * 62f);
            return current;
        }
    }
}
