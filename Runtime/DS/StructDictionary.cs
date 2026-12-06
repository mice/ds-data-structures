using System;
using System.Buffers;
using System.Collections.Generic;

namespace DS
{
    public class StructDictionary<KEY, VALUE> : IDisposable
        where KEY : IEquatable<KEY>
        where VALUE : struct
    {
        public readonly struct Entry
        {
            public readonly KEY Key;
            public readonly VALUE Value;

            public Entry(KEY key, VALUE value)
            {
                Key = key;
                Value = value;
            }
        }

        public struct Enumerator
        {
            private readonly StructDictionary<KEY, VALUE> owner;
            private int index;

            internal Enumerator(StructDictionary<KEY, VALUE> owner)
            {
                this.owner = owner;
                index = -1;
            }

            public Entry Current => new Entry(owner._keys[index], owner._values[index]);

            public bool MoveNext()
            {
                var nextIndex = index + 1;
                if (nextIndex >= owner.next)
                {
                    return false;
                }

                index = nextIndex;
                return true;
            }
        }

        public readonly struct RefEntryEnumerable
        {
            private readonly StructDictionary<KEY, VALUE> owner;

            internal RefEntryEnumerable(StructDictionary<KEY, VALUE> owner)
            {
                this.owner = owner;
            }

            public RefEntryEnumerator GetEnumerator() => new RefEntryEnumerator(owner);
        }

        public struct RefEntryEnumerator
        {
            private readonly StructDictionary<KEY, VALUE> owner;
            private int index;

            internal RefEntryEnumerator(StructDictionary<KEY, VALUE> owner)
            {
                this.owner = owner;
                index = -1;
            }

            public RefEntry Current => new RefEntry(owner, index);

            public bool MoveNext()
            {
                var nextIndex = index + 1;
                if (nextIndex >= owner.next)
                {
                    return false;
                }

                index = nextIndex;
                return true;
            }
        }

        public ref struct RefEntry
        {
            private readonly StructDictionary<KEY, VALUE> owner;
            private readonly int index;

            internal RefEntry(StructDictionary<KEY, VALUE> owner, int index)
            {
                this.owner = owner;
                this.index = index;
            }

            public KEY Key => owner._keys[index];

            public ref VALUE Value => ref owner._values[index];
        }

        public readonly struct ValueRefEnumerable
        {
            private readonly StructDictionary<KEY, VALUE> owner;

            internal ValueRefEnumerable(StructDictionary<KEY, VALUE> owner)
            {
                this.owner = owner;
            }

            public ValueRefEnumerator GetEnumerator() => new ValueRefEnumerator(owner);
        }

        public struct ValueRefEnumerator
        {
            private readonly StructDictionary<KEY, VALUE> owner;
            private int index;

            internal ValueRefEnumerator(StructDictionary<KEY, VALUE> owner)
            {
                this.owner = owner;
                index = -1;
            }

            public ref VALUE Current => ref owner._values[index];

            public bool MoveNext()
            {
                var nextIndex = index + 1;
                if (nextIndex >= owner.next)
                {
                    return false;
                }

                index = nextIndex;
                return true;
            }
        }

        public int Capacity { get; private set; }

        private readonly Dictionary<KEY, int> _indexes;
        private KEY[] _keys;
        private VALUE[] _values;
        private VALUE _missingValue;
        private int next;
        private bool disposed;

        public StructDictionary(int capacity)
        {
            if (capacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            var initialCapacity = Math.Max(4, capacity);
            Capacity = initialCapacity;
            _indexes = new Dictionary<KEY, int>(initialCapacity);
            _keys = ArrayPool<KEY>.Shared.Rent(initialCapacity);
            _values = ArrayPool<VALUE>.Shared.Rent(initialCapacity);
        }

        public ref VALUE this[KEY key]
        {
            get
            {
                if (!_indexes.TryGetValue(key, out var index))
                {
                    throw new KeyNotFoundException();
                }

                return ref _values[index];
            }
        }

        public RefEntryEnumerable RefEntries => new RefEntryEnumerable(this);

        public ValueRefEnumerable ValueRefs => new ValueRefEnumerable(this);

        public int Count() => next;

        public bool ContainsKey(KEY key) => _indexes.ContainsKey(key);

        public void Add(KEY key, VALUE value)
        {
            if (_indexes.TryGetValue(key, out var index))
            {
                _values[index] = value;
                return;
            }

            EnsureCapacity(next + 1);

            _keys[next] = key;
            _values[next] = value;
            _indexes[key] = next;
            next++;
        }


        public ref VALUE TryGetValueRef(KEY key, out bool exists)
        {
            if (!_indexes.TryGetValue(key, out var index))
            {
                exists = false;
                _missingValue = default;
                return ref _missingValue;
            }

            exists = true;
            return ref _values[index];
        }

        public bool TryGetValue(KEY key, out VALUE value)
        {
            if (_indexes.TryGetValue(key, out var index))
            {
                value = _values[index];
                return true;
            }

            value = default;
            return false;
        }

        public void Remove(KEY key)
        {
            if (!_indexes.TryGetValue(key, out var index))
            {
                return;
            }

            var lastIndex = next - 1;
            if (index != lastIndex)
            {
                var lastKey = _keys[lastIndex];
                _keys[index] = lastKey;
                _values[index] = _values[lastIndex];
                _indexes[lastKey] = index;
            }

            _keys[lastIndex] = default!;
            _values[lastIndex] = default;
            _indexes.Remove(key);
            next--;
        }

        public void Clear()
        {
            if (next > 0)
            {
                Array.Clear(_keys, 0, next);
                Array.Clear(_values, 0, next);
            }

            _indexes.Clear();
            next = 0;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        public void EnsureCapacity(int capacity)
        {
            if (capacity <= Capacity)
            {
                return;
            }

            var newCapacity = Capacity;
            while (newCapacity < capacity)
            {
                newCapacity *= 2;
            }

            Resize(newCapacity);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            ArrayPool<KEY>.Shared.Return(_keys, clearArray: true);
            ArrayPool<VALUE>.Shared.Return(_values, clearArray: true);
            _keys = Array.Empty<KEY>();
            _values = Array.Empty<VALUE>();
            _indexes.Clear();
            Capacity = 0;
            next = 0;
            disposed = true;
        }

        private void Resize(int capacity)
        {
            var newKeys = ArrayPool<KEY>.Shared.Rent(capacity);
            var newValues = ArrayPool<VALUE>.Shared.Rent(capacity);

            if (next > 0)
            {
                Array.Copy(_keys, 0, newKeys, 0, next);
                Array.Copy(_values, 0, newValues, 0, next);
            }

            ArrayPool<KEY>.Shared.Return(_keys, clearArray: true);
            ArrayPool<VALUE>.Shared.Return(_values, clearArray: true);

            _keys = newKeys;
            _values = newValues;
            Capacity = newValues.Length;
        }
    }
}
