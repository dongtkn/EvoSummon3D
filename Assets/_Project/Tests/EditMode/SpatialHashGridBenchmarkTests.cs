using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using EvoSummon.Core.Simulation;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
#endif

namespace EvoSummon.Tests.EditMode
{
    [TestFixture]
    public sealed class SpatialHashGridBenchmarkTests
    {
        private const float CellSize = 2.5f;
        private const float MaxRadius = 6.0f;
        private const float HalfWidth = 24.0f;
        private const float HalfDepth = 14.0f;
        private const float TickDeltaTime = 0.05f;

        private SpatialHashGrid _grid500;
        private SimVector2[] _positions500;
        private SimVector2[] _velocities500;
        private List<int> _queryBuffer500;
        private TestDelegate _cachedTickDelegate;
        private int _sinkChecksum;

        [Test]
        public void TryFindNearest_MatchesBruteForceReference_At200And500Units()
        {
            VerifyParityForCount(200);
            VerifyParityForCount(500);
        }

        [Test]
        public void SteadyStateTick_500Units_AllocatesZeroBytes()
        {
            _grid500 = new SpatialHashGrid(CellSize, 512);
            CreateUnitDataset(500, out _positions500, out _velocities500);
            _queryBuffer500 = new List<int>(512);
            _cachedTickDelegate = ExecuteGridTick500;

            for (int tick = 0; tick < 5; tick++) { ExecuteGridTick500(); }

#if UNITY_EDITOR
            Assert.That(_cachedTickDelegate, Is.Not.AllocatingGCMemory());
#else
            long before = GC.GetAllocatedBytesForCurrentThread();
            ExecuteGridTick500();
            long delta = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, delta);
#endif
            Assert.AreNotEqual(int.MinValue, _sinkChecksum);
        }

        [Test]
        public void Benchmark_SpatialHashGridVsBruteForce_200And500Units()
        {
            RunBenchmarkForCount(200);
            RunBenchmarkForCount(500);
        }

        private static void VerifyParityForCount(int unitCount)
        {
            CreateUnitDataset(unitCount, out SimVector2[] positions, out SimVector2[] velocities);
            SpatialHashGrid grid = new SpatialHashGrid(CellSize, unitCount <= 256 ? 256 : 512);
            float maxRadiusSqr = MaxRadius * MaxRadius;

            for (int tick = 0; tick < 5; tick++)
            {
                grid.Clear();
                for (int i = 0; i < unitCount; i++) { grid.Insert(i, positions[i]); }
                for (int i = 0; i < unitCount; i++)
                {
                    bool gridFound = grid.TryFindNearest(i, positions[i], MaxRadius, out int gridNearest);
                    bool bruteFound = TryFindNearestBruteForce(i, positions, maxRadiusSqr, out int bruteNearest);
                    Assert.AreEqual(bruteFound, gridFound);
                    Assert.AreEqual(bruteNearest, gridNearest);
                }

                StepPositions(positions, velocities);
            }
        }

        private static void RunBenchmarkForCount(int unitCount)
        {
            CreateUnitDataset(unitCount, out SimVector2[] naivePositions, out SimVector2[] naiveVelocities);
            CreateUnitDataset(unitCount, out SimVector2[] gridPositions, out SimVector2[] gridVelocities);
            SpatialHashGrid grid = new SpatialHashGrid(CellSize, unitCount <= 256 ? 256 : 512);
            float maxRadiusSqr = MaxRadius * MaxRadius;

            int naiveChecksum = 0;
            for (int t = 0; t < 10; t++) { naiveChecksum += RunBruteForceTick(naivePositions, naiveVelocities, maxRadiusSqr); }
            Stopwatch naiveWatch = Stopwatch.StartNew();
            for (int t = 0; t < 100; t++) { naiveChecksum += RunBruteForceTick(naivePositions, naiveVelocities, maxRadiusSqr); }
            naiveWatch.Stop();

            int gridChecksum = 0;
            for (int t = 0; t < 10; t++) { gridChecksum += RunGridTick(grid, gridPositions, gridVelocities); }
            Stopwatch gridWatch = Stopwatch.StartNew();
            for (int t = 0; t < 100; t++) { gridChecksum += RunGridTick(grid, gridPositions, gridVelocities); }
            gridWatch.Stop();

            double naiveMs = naiveWatch.Elapsed.TotalMilliseconds / 100.0;
            double gridMs = gridWatch.Elapsed.TotalMilliseconds / 100.0;
            double speedup = naiveMs / Math.Max(gridMs, 1e-9);
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "[BENCHMARK] N={0} | NaiveMsPerTick={1:F4} | GridMsPerTick={2:F4} | Speedup={3:F2}x", unitCount, naiveMs, gridMs, speedup));

            Assert.AreEqual(naiveChecksum, gridChecksum);
            Assert.Less(gridMs, naiveMs);
        }

        private void ExecuteGridTick500()
        {
            int sum = RunGridTick(_grid500, _positions500, _velocities500);
            sum += _grid500.QueryRadius(_positions500[0], MaxRadius, _queryBuffer500);
            _sinkChecksum = sum;
        }

        private static int RunBruteForceTick(SimVector2[] positions, SimVector2[] velocities, float maxRadiusSqr)
        {
            StepPositions(positions, velocities);
            int sum = 0;
            for (int i = 0; i < positions.Length; i++) { TryFindNearestBruteForce(i, positions, maxRadiusSqr, out int id); sum += id; }
            return sum;
        }

        private static int RunGridTick(SpatialHashGrid grid, SimVector2[] positions, SimVector2[] velocities)
        {
            StepPositions(positions, velocities);
            grid.Clear();
            for (int i = 0; i < positions.Length; i++) { grid.Insert(i, positions[i]); }
            int sum = 0;
            for (int i = 0; i < positions.Length; i++) { grid.TryFindNearest(i, positions[i], MaxRadius, out int id); sum += id; }
            return sum;
        }

        private static bool TryFindNearestBruteForce(int selfIndex, SimVector2[] positions, float maxRadiusSqr, out int nearestId)
        {
            SimVector2 selfPos = positions[selfIndex];
            float bestDistSqr = maxRadiusSqr;
            bool found = false;
            nearestId = -1;

            for (int j = 0; j < positions.Length; j++)
            {
                if (j == selfIndex) { continue; }
                float distSqr = positions[j].SqrDistanceTo(selfPos);
                if (distSqr <= bestDistSqr && (!found || distSqr < bestDistSqr || j < nearestId))
                {
                    bestDistSqr = distSqr;
                    nearestId = j;
                    found = true;
                }
            }
            return found;
        }

        private static void CreateUnitDataset(int count, out SimVector2[] positions, out SimVector2[] velocities)
        {
            Random rng = new Random(42);
            positions = new SimVector2[count];
            velocities = new SimVector2[count];
            for (int i = 0; i < count; i++)
            {
                positions[i] = new SimVector2(
                    -HalfWidth + (float)rng.NextDouble() * (HalfWidth * 2f),
                    -HalfDepth + (float)rng.NextDouble() * (HalfDepth * 2f));
                velocities[i] = new SimVector2(
                    ((float)rng.NextDouble() * 2f - 1f) * 3.0f,
                    ((float)rng.NextDouble() * 2f - 1f) * 3.0f);
            }
        }

        private static void StepPositions(SimVector2[] positions, SimVector2[] velocities)
        {
            for (int i = 0; i < positions.Length; i++)
            {
                float nx = positions[i].X + velocities[i].X * TickDeltaTime;
                float nz = positions[i].Z + velocities[i].Z * TickDeltaTime;
                float vx = velocities[i].X;
                float vz = velocities[i].Z;
                if (nx < -HalfWidth) { nx = -HalfWidth; vx = -vx; } else if (nx > HalfWidth) { nx = HalfWidth; vx = -vx; }
                if (nz < -HalfDepth) { nz = -HalfDepth; vz = -vz; } else if (nz > HalfDepth) { nz = HalfDepth; vz = -vz; }
                positions[i] = new SimVector2(nx, nz);
                velocities[i] = new SimVector2(vx, vz);
            }
        }
    }
}
