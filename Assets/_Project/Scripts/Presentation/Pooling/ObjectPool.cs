using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace EvoSummon.Presentation.Pooling
{
    /// <summary>
    /// Allocation-free object pool with O(1) reference-identity double-return protection
    /// compatible with netstandard2.1 and UnityEngine.Object subclasses.
    /// </summary>
    /// <typeparam name="T">Pooled reference type.</typeparam>
    public sealed class ObjectPool<T> where T : class
    {
        private sealed class IdentityComparer : IEqualityComparer<T>
        {
            public bool Equals(T x, T y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(T obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }

        private readonly Func<T> _factory;
        private readonly Action<T> _onRent;
        private readonly Action<T> _onReturn;
        private readonly Stack<T> _inactive;
        private readonly HashSet<T> _inactiveSet;
        private int _totalCreatedCount;

        public int InactiveCount => _inactive.Count;
        public int TotalCreatedCount => _totalCreatedCount;

        public ObjectPool(Func<T> factory, Action<T> onRent = null, Action<T> onReturn = null, int initialCapacity = 16)
        {
            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            int capacity = initialCapacity > 0 ? initialCapacity : 16;
            _factory = factory;
            _onRent = onRent;
            _onReturn = onReturn;
            _inactive = new Stack<T>(capacity);
            _inactiveSet = new HashSet<T>(capacity, new IdentityComparer());
        }

        public void Prewarm(int count)
        {
            while (_inactive.Count < count)
            {
                T item = CreateInstance();
                _inactiveSet.Add(item);
                _inactive.Push(item);
            }
        }

        public T Rent()
        {
            T item = _inactive.Count > 0 ? _inactive.Pop() : CreateInstance();
            _inactiveSet.Remove(item);
            _onRent?.Invoke(item);
            return item;
        }

        public void Return(T item)
        {
            if (ReferenceEquals(item, null))
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (!_inactiveSet.Add(item))
            {
                throw new InvalidOperationException("Cannot return an item that is already in the ObjectPool.");
            }

            try
            {
                _onReturn?.Invoke(item);
            }
            catch
            {
                _inactiveSet.Remove(item);
                throw;
            }

            _inactive.Push(item);
        }

        public void Clear(Action<T> onDestroyItem = null)
        {
            if (onDestroyItem == null)
            {
                _inactive.Clear();
                _inactiveSet.Clear();
                return;
            }

            while (_inactive.Count > 0)
            {
                T item = _inactive.Pop();
                _inactiveSet.Remove(item);
                onDestroyItem.Invoke(item);
            }
        }

        private T CreateInstance()
        {
            T item = _factory.Invoke();
            if (ReferenceEquals(item, null))
            {
                throw new InvalidOperationException("ObjectPool factory returned null.");
            }

            _totalCreatedCount++;
            return item;
        }
    }
}
