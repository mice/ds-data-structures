#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;

namespace DS.Collections
{
    public class LRUCache<T, DATA> : IEnumerable<DATA>
        where T : notnull
    {
        internal class ListNode<T2, DATA2>
        {
            public ListNode<T2, DATA2> Prev = null!;
            public ListNode<T2, DATA2> Next = null!;
            public DATA2 Value = default!;
            public T2 Key = default!;

            public ListNode(T2 key, DATA2 val)
            {
                Value = val;
                Key = key;
            }

            public void Reset(T2 key, DATA2 val)
            {
                Value = val;
                Key = key;
                Prev = null!;
                Next = null!;
            }

            public void Clear()
            {
                Value = default!;
                Key = default!;
                Prev = null!;
                Next = null!;
            }
        }

        private int _size;//链表长度
        private int _capacity;//缓存容量 
        private readonly Dictionary<T, ListNode<T, DATA>> _dic;//key +缓存数据
        private readonly ListNode<T, DATA> _linkHead;
        private readonly Stack<ListNode<T, DATA>> _nodePool;
        private readonly System.Action<T, DATA>? OnRemoveCall;
        public LRUCache(int capacity, System.Action<T, DATA>? OnRemoveCall = null, int initialPoolCapacity = 0)
        {
            if (capacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be non-negative.");
            }

            if (initialPoolCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialPoolCapacity), "Initial pool capacity must be non-negative.");
            }

#pragma warning disable CS8604
            _linkHead = new ListNode<T, DATA>(default, default);
#pragma warning restore CS8604
            _linkHead.Next = _linkHead.Prev = _linkHead;
            this._size = 0;
            this._capacity = capacity;
            this._dic = new Dictionary<T, ListNode<T, DATA>>(capacity);
            this._nodePool = initialPoolCapacity > 0
                ? new Stack<ListNode<T, DATA>>(initialPoolCapacity)
                : new Stack<ListNode<T, DATA>>();
            this.OnRemoveCall = OnRemoveCall;
        }

        public DATA Get(T key)
        {
            if (_dic.ContainsKey(key))
            {
                ListNode<T, DATA> n = _dic[key];
                MoveToHead(n);
                return n.Value;
            }
#pragma warning disable CS8603
            return default;
#pragma warning restore CS8603
        }

        public DATA Remove(T key)
        {
            if (_dic.ContainsKey(key))
            {
                ListNode<T, DATA> n = _dic[key];
                var value = n.Value;
                RemoveFromList(n);
                _dic.Remove(key);
                _size--;
                ReturnNode(n);
                return value;
            }
#pragma warning disable CS8603
            return default;
#pragma warning restore CS8603

        }

        public void Set(T key, DATA value)
        {
            ListNode<T, DATA> n;
            if (_dic.ContainsKey(key))
            {
                n = _dic[key];
                n.Value = value;
                MoveToHead(n);
            }
            else
            {
                n = RentNode(key, value);
                AttachToHead(n);
                _size++;
                _dic.Add(key, n);
            }
            if (_size > _capacity)
            {
                RemoveLast();// 如果更新节点后超出容量，删除最后一个
                _size--;
            }
        }

        public bool IsFull()
        {
            return _dic.Count == _capacity;
        }

        public int Count => _size;

        public bool TryGet(T key, ref DATA value)
        {
            if (_dic.TryGetValue(key, out var node))
            {
                value = node.Value;
                MoveToHead(node);
                return true;
            }

            value = default!;
            return false;
        }

        public bool TryLast(ref T count, ref DATA value)
        {
            if (_size == 0)
            {
                count = default!;
                value = default!;
                return false;
            }

            var node = _linkHead.Prev;
            count = node.Key;
            value = node.Value;
            return true;
        }

        public T PopLast(ref DATA value)
        {
            if (_size == 0)
            {
                value = default!;
                return default!;
            }

            var node = _linkHead.Prev;
            var key = node.Key;
            value = node.Value;
            RemoveFromList(node);
            _dic.Remove(key);
            _size--;
            ReturnNode(node);
            return key;
        }


        public void Clear()
        {
            if (_size != 0)
            {
                var node = _linkHead.Next;
                while (!ReferenceEquals(node, _linkHead))
                {
                    var next = node.Next;
                    ReturnNode(node);
                    node = next;
                }
            }

            _linkHead.Next = _linkHead.Prev = _linkHead;
            this._size = 0;
            this._dic.Clear();
        }

        public void TrimPool()
        {
            _nodePool.Clear();
        }


        // 移出链表最后一个节点
        private void RemoveLast()
        {
            ListNode<T, DATA> deNode = _linkHead.Prev;
            RemoveFromList(deNode);
            _dic.Remove(deNode.Key);
            OnRemoveCall?.Invoke(deNode.Key, deNode.Value);
            ReturnNode(deNode);
        }

        // 将一个孤立节点放到头部
        private void AttachToHead(ListNode<T, DATA> n)
        {
            n.Prev = _linkHead;
            n.Next = _linkHead.Next;
            _linkHead.Next.Prev = n;
            _linkHead.Next = n;
        }

        // 将一个链表中的节点放到头部
        private void MoveToHead(ListNode<T, DATA> n)
        {
            RemoveFromList(n);
            AttachToHead(n);
        }

        private void RemoveFromList(ListNode<T, DATA> n)
        {
            //将该节点从链表删除
            n.Prev.Next = n.Next;
            n.Next.Prev = n.Prev;
            n.Prev = null!;
            n.Next = null!;
        }

        private ListNode<T, DATA> RentNode(T key, DATA value)
        {
            if (_nodePool.Count > 0)
            {
                var node = _nodePool.Pop();
                node.Reset(key, value);
                return node;
            }

            return new ListNode<T, DATA>(key, value);
        }

        private void ReturnNode(ListNode<T, DATA> node)
        {
            node.Clear();
            _nodePool.Push(node);
        }

        public IEnumerator<DATA> GetEnumerator()
        {
#pragma warning disable HAA0601
            return new CustomEnumerator<T, DATA>(_dic.Values);
#pragma warning restore HAA0601
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
#pragma warning disable HAA0401 // Possible allocation of reference type enumerator
            return GetEnumerator();
#pragma warning restore HAA0401 // Possible allocation of reference type enumerator
        }

        internal struct CustomEnumerator<KEY, DT> : IEnumerator<DT>
        {
            public DT Current => temp.Current.Value;

#pragma warning disable CS8603
            object IEnumerator.Current => temp.Current.Value;
#pragma warning restore CS8603

            private IEnumerator<ListNode<KEY, DT>> temp;
            public CustomEnumerator(Dictionary<KEY, ListNode<KEY, DT>>.ValueCollection temp)
            {
                this.temp = temp.GetEnumerator();
            }

            public void Dispose()
            {
                temp.Dispose();
            }

            public bool MoveNext()
            {
                return temp.MoveNext();
            }

            public void Reset()
            {
                temp.Reset();
            }
        }

        public IEnumerable<T> Keys => _dic.Keys;
    }
}
