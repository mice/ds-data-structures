#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;

namespace DS.Collections
{
    /// <summary>
    /// 基于 PooledLinkedList + Dictionary 的键值集合，保持插入顺序，方便 ILRuntime 遍历。
    /// Add / Remove / Find 均为 O(1)。
    /// </summary>
    /// <typeparam name="KEY"></typeparam>
    /// <typeparam name="VALUE"></typeparam>
    public class LListDict<KEY, VALUE>
        where KEY : IEquatable<KEY>
    {
        private readonly PooledLinkedList<KeyValuePair<KEY, VALUE>> _list;
        private readonly Dictionary<KEY, PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node> _dict;
        private PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node? _cachedNode;
        private int _cachedNodeIndex = -1;
        private PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node? _circularNextNode;
        private int _version;
        private KeyList? _keyList;
        private ValueList? _valueList;

        public LListDict(int cap)
        {
            _list = new PooledLinkedList<KeyValuePair<KEY, VALUE>>(cap);
            _dict = new Dictionary<KEY, PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node>(cap);
        }

        public LListDict(List<KEY> keys, List<VALUE> values)
        {
            int cap = (keys != null && values != null && keys.Count == values.Count) ? keys.Count : 0;
            _list = new PooledLinkedList<KeyValuePair<KEY, VALUE>>(cap);
            _dict = new Dictionary<KEY, PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node>(cap);

            if (cap > 0)
            {
                for (int i = 0; i < keys!.Count; i++)
                    Add(keys[i], values![i]);
            }
        }

        public int Count => _dict.Count;

        public bool ContainsKey(KEY key) => _dict.ContainsKey(key);

        /// <summary>O(1) 添加或更新。</summary>
        public void Add(KEY key, VALUE value)
        {
            if (_dict.TryGetValue(key, out var node))
            {
                node.Item = new KeyValuePair<KEY, VALUE>(key, value);
            }
            else
            {
                var newNode = _list.AddLast(new KeyValuePair<KEY, VALUE>(key, value));
                _dict.Add(key, newNode);
            }

            _version++;
        }

        /// <summary>O(1) 按 key 移除。</summary>
        public void Remove(KEY key)
        {
            if (_dict.TryGetValue(key, out var node))
            {
                if (_circularNextNode == node)
                {
                    var nextNode = node.NextNode;
                    _circularNextNode = nextNode ?? (node == _list.First ? null : _list.First);
                }

                _list.Remove(node);
                _dict.Remove(key);
                InvalidateNodeIndexCache();
                _version++;
            }
        }

        /// <summary>O(1) 查找。</summary>
        public bool TryGetValue(KEY key, out VALUE value)
        {
            if (_dict.TryGetValue(key, out var node))
            {
                value = node.Item.Value;
                return true;
            }
            value = default!;
            return false;
        }

        public void Clear()
        {
            _list.Clear();
            _dict.Clear();
            InvalidateNodeIndexCache();
            _circularNextNode = null;
            _version++;
        }

        /// <summary>按插入顺序的键集合，与 SortedList.Keys 类似，返回 IReadOnlyList 包装器，支持索引与遍历。</summary>
        public IReadOnlyList<KEY> Keys => GetKeyListHelper();

        /// <summary>按插入顺序的值集合，与 SortedList.Values 类似，返回 IReadOnlyList 包装器，支持索引与遍历。</summary>
        public IReadOnlyList<VALUE> Values => GetValueListHelper();

        /// <summary>强类型键视图，foreach 可走 struct 枚举器路径以减少 GC。</summary>
        public KeyList KeysView => GetKeyListHelper();

        /// <summary>强类型值视图，foreach 可走 struct 枚举器路径以减少 GC。</summary>
        public ValueList ValuesView => GetValueListHelper();

        /// <summary>
        /// 返回从内部循环游标开始的一轮只读枚举器。
        /// 每次成功调用 <see cref="CircularEnumerator.MoveNext"/> 后，游标会立即前进到当前项的后继节点；
        /// 因此遍历在当前项后停止时，下一次调用会从后继节点继续，不会重复返回当前项。
        /// 成功返回的项视为已消费。
        /// </summary>
        /// <remarks>
        /// 一轮最多返回创建枚举器时的 <see cref="Count"/> 个项。枚举器存活期间不允许修改此集合；
        /// 若检测到修改，后续 <see cref="CircularEnumerator.MoveNext"/> 会抛出
        /// <see cref="InvalidOperationException"/>。两次遍历之间的 <see cref="Remove"/> 与
        /// <see cref="Clear"/> 会修正或重置内部游标。
        /// </remarks>
        public CircularEnumerator GetCircularEnumerator() => new CircularEnumerator(this, Count, _version);

        private KeyList GetKeyListHelper() => _keyList ??= new KeyList(this);
        private ValueList GetValueListHelper() => _valueList ??= new ValueList(this);

        internal KEY GetKeyAtIndex(int index)
        {
            var n = GetNodeAtIndex(index);
            return n.Item.Key;
        }

        internal VALUE GetValueAtIndex(int index)
        {
            var n = GetNodeAtIndex(index);
            return n.Item.Value;
        }

        private void InvalidateNodeIndexCache()
        {
            _cachedNode = null;
            _cachedNodeIndex = -1;
        }

        private bool TryMoveCircularNext(out KeyValuePair<KEY, VALUE> item)
        {
            var node = _circularNextNode ?? _list.First;
            if (node == null)
            {
                item = default;
                return false;
            }

            _circularNextNode = node.NextNode ?? _list.First;
            item = node.Item;
            return true;
        }

        private PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node GetNodeAtIndex(int index)
        {
            var count = Count;
            if ((uint)index >= (uint)count)
                throw new ArgumentOutOfRangeException(nameof(index));

            if (_cachedNode != null)
            {
                if (index == _cachedNodeIndex)
                    return _cachedNode;

                if (index == _cachedNodeIndex + 1)
                {
                    var next = _cachedNode.NextNode;
                    if (next != null)
                    {
                        _cachedNode = next;
                        _cachedNodeIndex = index;
                        return next;
                    }
                }

                if (index == _cachedNodeIndex - 1)
                {
                    var prev = _cachedNode.PreviousNode;
                    if (prev != null)
                    {
                        _cachedNode = prev;
                        _cachedNodeIndex = index;
                        return prev;
                    }
                }
            }

            PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node? n;
            int currentIndex;
            int distanceFromHead = index;
            int distanceFromTail = (count - 1) - index;

            if (_cachedNode != null)
            {
                int distanceFromCache = index > _cachedNodeIndex
                    ? index - _cachedNodeIndex
                    : _cachedNodeIndex - index;

                if (distanceFromCache < distanceFromHead && distanceFromCache < distanceFromTail)
                {
                    n = _cachedNode;
                    currentIndex = _cachedNodeIndex;
                }
                else if (distanceFromHead <= distanceFromTail)
                {
                    n = _list.First;
                    currentIndex = 0;
                }
                else
                {
                    n = _list.Last;
                    currentIndex = count - 1;
                }
            }
            else if (distanceFromHead <= distanceFromTail)
            {
                n = _list.First;
                currentIndex = 0;
            }
            else
            {
                n = _list.Last;
                currentIndex = count - 1;
            }

            while (currentIndex < index)
            {
                n = n!.NextNode;
                currentIndex++;
            }

            while (currentIndex > index)
            {
                    n = n!.PreviousNode;
                currentIndex--;
            }

            _cachedNode = n;
            _cachedNodeIndex = index;
            return n!;
        }

        /// <summary>从 <see cref="GetCircularEnumerator"/> 返回的一轮循环只读枚举器。</summary>
        public struct CircularEnumerator : IEnumerator<KeyValuePair<KEY, VALUE>>
        {
            private readonly LListDict<KEY, VALUE> _owner;
            private readonly int _version;
            private int _remaining;
            private KeyValuePair<KEY, VALUE> _current;
            private bool _hasCurrent;

            internal CircularEnumerator(LListDict<KEY, VALUE> owner, int count, int version)
            {
                _owner = owner;
                _version = version;
                _remaining = count;
                _current = default;
                _hasCurrent = false;
            }

            public KeyValuePair<KEY, VALUE> Current
            {
                get
                {
                    if (!_hasCurrent)
                        throw new InvalidOperationException("Enumeration has not started or has already finished.");
                    return _current;
                }
            }

            object IEnumerator.Current => Current;

            /// <summary>
            /// 返回下一项，并在返回前将内部循环游标推进到其后继项。
            /// 成功返回后即使调用方停止枚举，下一次循环遍历也会从后继项继续。
            /// </summary>
            public bool MoveNext()
            {
                if (_version != _owner._version)
                    throw new InvalidOperationException("The LListDict was modified during circular enumeration.");

                if (_remaining == 0)
                {
                    _hasCurrent = false;
                    return false;
                }

                if (!_owner.TryMoveCircularNext(out _current))
                {
                    _remaining = 0;
                    _hasCurrent = false;
                    return false;
                }

                _remaining--;
                _hasCurrent = true;
                return true;
            }

            public void Reset() => throw new NotSupportedException();

            public void Dispose()
            {
            }
        }

        /// <summary>只读键列表视图，参考 SortedList.KeyList。</summary>
        public sealed class KeyList : IReadOnlyList<KEY>
        {
            private readonly LListDict<KEY, VALUE> _owner;

            internal KeyList(LListDict<KEY, VALUE> owner) => _owner = owner;

            public int Count => _owner.Count;

            public KEY this[int index] => _owner.GetKeyAtIndex(index);

            public Enumerator GetEnumerator() => new Enumerator(_owner._list.First);

            IEnumerator<KEY> IEnumerable<KEY>.GetEnumerator() => GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public struct Enumerator : IEnumerator<KEY>
            {
                private PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node? _current;
                private PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node? _next;

                internal Enumerator(PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node? first)
                {
                    _current = null;
                    _next = first;
                }

                public KEY Current => _current!.Item.Key;

                object IEnumerator.Current => Current!;

                public bool MoveNext()
                {
                    if (_next == null)
                    {
                        _current = null;
                        return false;
                    }

                    _current = _next;
                    _next = _next.NextNode;
                    return true;
                }

                public void Reset() => throw new NotSupportedException();

                public void Dispose()
                {
                }
            }
        }

        /// <summary>只读值列表视图，参考 SortedList.ValueList。</summary>
        public sealed class ValueList : IReadOnlyList<VALUE>
        {
            private readonly LListDict<KEY, VALUE> _owner;

            internal ValueList(LListDict<KEY, VALUE> owner) => _owner = owner;

            public int Count => _owner.Count;

            public VALUE this[int index] => _owner.GetValueAtIndex(index);

            public Enumerator GetEnumerator() => new Enumerator(_owner._list.First);

            IEnumerator<VALUE> IEnumerable<VALUE>.GetEnumerator() => GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public struct Enumerator : IEnumerator<VALUE>
            {
                private PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node? _current;
                private PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node? _next;

                internal Enumerator(PooledLinkedList<KeyValuePair<KEY, VALUE>>.Node? first)
                {
                    _current = null;
                    _next = first;
                }

                public VALUE Current => _current!.Item.Value;

                object IEnumerator.Current => Current!;

                public bool MoveNext()
                {
                    if (_next == null)
                    {
                        _current = null;
                        return false;
                    }

                    _current = _next;
                    _next = _next.NextNode;
                    return true;
                }

                public void Reset() => throw new NotSupportedException();

                public void Dispose()
                {
                }
            }
        }
    }
}
