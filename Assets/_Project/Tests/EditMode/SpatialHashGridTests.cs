using System;
using System.Collections.Generic;
using EvoSummon.Core.Simulation;
using NUnit.Framework;

namespace EvoSummon.Tests.EditMode
{
    [TestFixture]
    public sealed class SpatialHashGridTests
    {
        private List<int> _results;

        [SetUp]
        public void SetUp()
        {
            _results = new List<int>(32);
        }

        [Test]
        public void Constructor_InvalidCellSize_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialHashGrid(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialHashGrid(-2.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialHashGrid(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialHashGrid(float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialHashGrid(float.NegativeInfinity));
        }

        [Test]
        public void QueryAndNearest_InvalidArguments_ThrowExpectedExceptions()
        {
            SpatialHashGrid grid = new SpatialHashGrid(2.5f, 32);

            Assert.Throws<ArgumentNullException>(() => grid.QueryRadius(new SimVector2(0f, 0f), 5f, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.QueryRadius(new SimVector2(0f, 0f), -0.1f, _results));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.QueryRadius(new SimVector2(0f, 0f), float.NaN, _results));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.TryFindNearest(1, new SimVector2(0f, 0f), -1f, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.TryFindNearest(1, new SimVector2(0f, 0f), float.PositiveInfinity, out _));
        }

        [Test]
        public void InsertAndQueryRadius_FiltersByRadiusAndClearsPreviousResults()
        {
            SpatialHashGrid grid = new SpatialHashGrid(2.5f, 16);
            grid.Insert(1, new SimVector2(0f, 0f));
            grid.Insert(2, new SimVector2(3f, 4f));    // Distance = 5.0 (exact boundary)
            grid.Insert(3, new SimVector2(3.1f, 4f));  // Distance > 5.0
            grid.Insert(4, new SimVector2(-1f, 1f));

            _results.Add(999);
            int count = grid.QueryRadius(new SimVector2(0f, 0f), 5f, _results);

            Assert.AreEqual(3, count);
            Assert.AreEqual(3, _results.Count);
            _results.Sort();
            CollectionAssert.AreEqual(new[] { 1, 2, 4 }, _results);
        }

        [Test]
        public void NegativeCoordinates_AcrossQuadrantBoundaries_AreIndexedAndQueriedAccurately()
        {
            SpatialHashGrid grid = new SpatialHashGrid(2.0f, 32);
            grid.Insert(10, new SimVector2(-0.5f, -0.5f));
            grid.Insert(11, new SimVector2(-3.2f, -3.2f));
            grid.Insert(12, new SimVector2(0.5f, -0.5f));
            grid.Insert(13, new SimVector2(-0.5f, 0.5f));
            grid.Insert(14, new SimVector2(-10.5f, -10.5f));

            int count = grid.QueryRadius(new SimVector2(-1.0f, -1.0f), 3.2f, _results);

            Assert.AreEqual(4, count);
            _results.Sort();
            CollectionAssert.AreEqual(new[] { 10, 11, 12, 13 }, _results);

            bool found = grid.TryFindNearest(-1, new SimVector2(-10.0f, -10.0f), 1.0f, out int nearestId);
            Assert.IsTrue(found);
            Assert.AreEqual(14, nearestId);
        }

        [Test]
        public void Clear_MultiTickReuse_RemovesStaleEntriesAcrossTicks()
        {
            SpatialHashGrid grid = new SpatialHashGrid(2.5f, 32);
            grid.Insert(1, new SimVector2(1f, 1f));
            grid.Insert(2, new SimVector2(2f, 2f));
            Assert.AreEqual(2, grid.Count);

            grid.Clear();
            Assert.AreEqual(0, grid.Count);
            Assert.AreEqual(0, grid.QueryRadius(new SimVector2(1f, 1f), 10f, _results));
            Assert.IsFalse(grid.TryFindNearest(99, new SimVector2(1f, 1f), 10f, out int emptyNearest));
            Assert.AreEqual(-1, emptyNearest);

            grid.Insert(1, new SimVector2(-15f, -12f));
            grid.Insert(2, new SimVector2(18f, 9f));

            Assert.AreEqual(0, grid.QueryRadius(new SimVector2(1f, 1f), 5f, _results));
            Assert.AreEqual(1, grid.QueryRadius(new SimVector2(-14.5f, -12f), 1.5f, _results));
            Assert.AreEqual(1, _results[0]);
        }

        [Test]
        public void HashCollisionAcrossDistinctCells_DoesNotYieldFalsePositivesOrDuplicates()
        {
            // initialCapacity=32 -> bucketCount=64; cells (0, 0), (64, 0), and (1, -13) all map to bucket 0.
            SpatialHashGrid grid = new SpatialHashGrid(1.0f, 32);
            grid.Insert(1, new SimVector2(0.5f, 0.5f));
            grid.Insert(2, new SimVector2(64.5f, 0.5f));
            grid.Insert(3, new SimVector2(1.5f, -12.5f));

            int localCount = grid.QueryRadius(new SimVector2(0.5f, 0.5f), 2.0f, _results);
            Assert.AreEqual(1, localCount);
            CollectionAssert.AreEqual(new[] { 1 }, _results);

            int spanCount = grid.QueryRadius(new SimVector2(32.5f, 0.5f), 33.0f, _results);
            Assert.AreEqual(2, spanCount);
            _results.Sort();
            CollectionAssert.AreEqual(new[] { 1, 2 }, _results);
        }

        [Test]
        public void TryFindNearest_SkipsSelf_EnforcesMaxRadius_AndBreaksTiesBySmallerUnitId()
        {
            SpatialHashGrid grid = new SpatialHashGrid(2.5f, 32);
            SimVector2 origin = new SimVector2(0f, 0f);
            grid.Insert(1, origin);
            grid.Insert(20, new SimVector2(3f, 0f));
            grid.Insert(5, new SimVector2(-3f, 0f));
            grid.Insert(9, new SimVector2(6.5f, 0f));

            Assert.IsTrue(grid.TryFindNearest(selfId: 1, origin, 5f, out int nearestId));
            Assert.AreEqual(5, nearestId);

            Assert.IsFalse(grid.TryFindNearest(selfId: 1, new SimVector2(20f, 20f), 4f, out int noneId));
            Assert.AreEqual(-1, noneId);

            Assert.IsFalse(grid.TryFindNearest(selfId: 9, new SimVector2(6.5f, 0f), 2.5f, out int onlySelf));
            Assert.AreEqual(-1, onlySelf);

            grid.Clear();
            grid.Insert(1, origin);
            grid.Insert(5, new SimVector2(-3f, 0f));
            grid.Insert(20, new SimVector2(3f, 0f));

            Assert.IsTrue(grid.TryFindNearest(selfId: 1, origin, 5f, out int reversedInsertNearest));
            Assert.AreEqual(5, reversedInsertNearest);
        }
    }
}
