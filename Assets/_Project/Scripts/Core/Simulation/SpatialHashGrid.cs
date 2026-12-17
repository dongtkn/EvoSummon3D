using System;
using System.Collections.Generic;

namespace EvoSummon.Core.Simulation
{
    /// <summary>
    /// Flat-array intrusive linked-list spatial hash grid for 2D XZ positions (<see cref="SimVector2"/>).
    /// Allocates 0 B on the managed heap in steady state across arbitrary unit movement.
    /// </summary>
    public sealed class SpatialHashGrid
    {
        private struct Entry
        {
            public int UnitId;
            public int CellX;
            public int CellZ;
            public SimVector2 Position;
            public int Next;
        }

        private readonly float _cellSize;
        private readonly float _invCellSize;
        private readonly int[] _bucketHeads;
        private readonly int _bucketMask;
        private Entry[] _entries;
        private int _count;

        /// <summary>Gets the number of entries currently stored in the grid.</summary>
        public int Count => _count;

        /// <summary>Gets the uniform cell edge length used to quantize XZ world coordinates.</summary>
        public float CellSize => _cellSize;

        /// <summary>Initializes a new <see cref="SpatialHashGrid"/> with pre-allocated entry and bucket arrays.</summary>
        public SpatialHashGrid(float cellSize, int initialCapacity = 128)
        {
            if (cellSize <= 0f || float.IsNaN(cellSize) || float.IsInfinity(cellSize))
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize), "Cell size must be finite and greater than zero.");
            }

            _cellSize = cellSize;
            _invCellSize = 1f / cellSize;

            int capacity = initialCapacity > 0 ? initialCapacity : 32;
            long targetBuckets = (long)capacity * 2L;
            int bucketCount = 64;
            while (bucketCount < targetBuckets && bucketCount < (1 << 30))
            {
                bucketCount <<= 1;
            }

            _bucketMask = bucketCount - 1;
            _bucketHeads = new int[bucketCount];
            for (int i = 0; i < _bucketHeads.Length; i++) { _bucketHeads[i] = -1; }
            _entries = new Entry[capacity];
        }

        /// <summary>Resets all buckets and entry count for the next tick with 0 B heap allocations.</summary>
        public void Clear()
        {
            if (_count == 0) { return; }
            for (int i = 0; i < _bucketHeads.Length; i++) { _bucketHeads[i] = -1; }
            _count = 0;
        }

        /// <summary>Inserts a unit position into the grid without allocating in steady state.</summary>
        public void Insert(int unitId, SimVector2 position)
        {
            if (_count == _entries.Length)
            {
                Entry[] grown = new Entry[_entries.Length * 2];
                Array.Copy(_entries, grown, _count);
                _entries = grown;
            }

            int cellX = (int)MathF.Floor(position.X * _invCellSize);
            int cellZ = (int)MathF.Floor(position.Z * _invCellSize);
            int hash = unchecked((cellX * 73856093) ^ (cellZ * 19349663));
            int bucket = hash & _bucketMask;
            int index = _count;
            _count++;

            _entries[index] = new Entry
            {
                UnitId = unitId,
                CellX = cellX,
                CellZ = cellZ,
                Position = position,
                Next = _bucketHeads[bucket]
            };
            _bucketHeads[bucket] = index;
        }

        /// <summary>Populates <paramref name="resultsOut"/> with unit IDs within <paramref name="radius"/> of <paramref name="center"/>.</summary>
        public int QueryRadius(SimVector2 center, float radius, List<int> resultsOut)
        {
            if (resultsOut == null)
            {
                throw new ArgumentNullException(nameof(resultsOut));
            }

            if (radius < 0f || float.IsNaN(radius) || float.IsInfinity(radius))
            {
                throw new ArgumentOutOfRangeException(nameof(radius), "Radius must be finite and non-negative.");
            }

            resultsOut.Clear();
            if (_count == 0) { return 0; }

            float radiusSqr = radius * radius;
            int minX = (int)MathF.Floor((center.X - radius) * _invCellSize);
            int maxX = (int)MathF.Floor((center.X + radius) * _invCellSize);
            int minZ = (int)MathF.Floor((center.Z - radius) * _invCellSize);
            int maxZ = (int)MathF.Floor((center.Z + radius) * _invCellSize);

            for (int cz = minZ; cz <= maxZ; cz++)
            {
                int zHash = unchecked(cz * 19349663);
                for (int cx = minX; cx <= maxX; cx++)
                {
                    int bucket = unchecked((cx * 73856093) ^ zHash) & _bucketMask;
                    int entryIndex = _bucketHeads[bucket];
                    while (entryIndex != -1)
                    {
                        ref readonly Entry entry = ref _entries[entryIndex];
                        if (entry.CellX == cx && entry.CellZ == cz && entry.Position.SqrDistanceTo(center) <= radiusSqr)
                        {
                            resultsOut.Add(entry.UnitId);
                        }
                        entryIndex = entry.Next;
                    }
                }
            }

            return resultsOut.Count;
        }

        /// <summary>Finds the nearest unit within <paramref name="maxRadius"/> excluding <paramref name="selfId"/>, breaking ties by smaller unit ID.</summary>
        public bool TryFindNearest(int selfId, SimVector2 position, float maxRadius, out int nearestId)
        {
            if (maxRadius < 0f || float.IsNaN(maxRadius) || float.IsInfinity(maxRadius))
            {
                throw new ArgumentOutOfRangeException(nameof(maxRadius), "Max radius must be finite and non-negative.");
            }

            nearestId = -1;
            if (_count == 0) { return false; }

            float bestDistSqr = maxRadius * maxRadius;
            bool found = false;
            int minX = (int)MathF.Floor((position.X - maxRadius) * _invCellSize);
            int maxX = (int)MathF.Floor((position.X + maxRadius) * _invCellSize);
            int minZ = (int)MathF.Floor((position.Z - maxRadius) * _invCellSize);
            int maxZ = (int)MathF.Floor((position.Z + maxRadius) * _invCellSize);

            for (int cz = minZ; cz <= maxZ; cz++)
            {
                int zHash = unchecked(cz * 19349663);
                for (int cx = minX; cx <= maxX; cx++)
                {
                    int bucket = unchecked((cx * 73856093) ^ zHash) & _bucketMask;
                    int entryIndex = _bucketHeads[bucket];
                    while (entryIndex != -1)
                    {
                        ref readonly Entry entry = ref _entries[entryIndex];
                        if (entry.CellX == cx && entry.CellZ == cz && entry.UnitId != selfId)
                        {
                            float distSqr = entry.Position.SqrDistanceTo(position);
                            if (distSqr <= bestDistSqr && (!found || distSqr < bestDistSqr || entry.UnitId < nearestId))
                            {
                                bestDistSqr = distSqr;
                                nearestId = entry.UnitId;
                                found = true;
                            }
                        }
                        entryIndex = entry.Next;
                    }
                }
            }

            return found;
        }
    }
}
