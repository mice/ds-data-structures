#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;

namespace DS.Collections
{
    /// <summary>
    /// 基于对象池的双向链表，API 对齐 <see cref="LinkedList{T}"/>，节点复用以降低 GC。
    /// </summary>
    public sealed class PooledLinkedList<T> : ICollection<T>, IEnumerable<T>, IReadOnlyCollection<T>
    {
        /// <summary>
        /// 链表节点，从对象池获取，移除时归还池以降低 GC。
        /// </summary>
        public sealed class Node
        {
            internal PooledLinkedList<T>? List;
            internal Node? Next;
            internal Node? Previous;
            internal T Value = default!;

            internal Node() { }

            internal Node(T value)
            {
                Value = value;
            }

            /// <summary>所属链表，若不在任何链表中则为 null。</summary>
            public PooledLinkedList<T>? OwnerList => List;

            /// <summary>下一个节点。</summary>
            public Node? NextNode => Next;

            /// <summary>上一个节点。</summary>
            public Node? PreviousNode => Previous;

            /// <summary>节点值。</summary>
            public T Item
            {
                get => Value;
                set => Value = value;
            }

            internal void Invalidate()
            {
                List = null;
                Next = null;
                Previous = null;
                Value = default!;
            }
        }

        private Node? _head;
        private Node? _tail;
        private int _count;
        private readonly Stack<Node> _pool;
        private readonly IEqualityComparer<T> _comparer;

        public PooledLinkedList()
            : this(0, null)
        {
        }

        public PooledLinkedList(IEqualityComparer<T>? comparer)
            : this(0, comparer)
        {
        }

        public PooledLinkedList(int initialPoolCapacity)
            : this(initialPoolCapacity, null)
        {
        }

        public PooledLinkedList(int initialPoolCapacity, IEqualityComparer<T>? comparer)
        {
            _comparer = comparer ?? EqualityComparer<T>.Default;
            _pool = initialPoolCapacity > 0
                ? new Stack<Node>(initialPoolCapacity)
                : new Stack<Node>();
        }

        public PooledLinkedList(IEnumerable<T> collection)
            : this(collection, null)
        {
        }

        public PooledLinkedList(IEnumerable<T> collection, IEqualityComparer<T>? comparer)
            : this(comparer)
        {
            if (collection == null)
                throw new ArgumentNullException(nameof(collection));
            foreach (var item in collection)
                AddLast(item);
        }

        public int Count => _count;
        public Node? First => _head;
        public Node? Last => _tail;

        bool ICollection<T>.IsReadOnly => false;

        private Node GetOrCreateNode(T value)
        {
            Node node;
            if (_pool.Count > 0)
            {
                node = _pool.Pop();
                node.Value = value;
            }
            else
            {
                node = new Node(value);
            }
            node.List = this;
            return node;
        }

        private void ReturnNode(Node node)
        {
            node.Invalidate();
            _pool.Push(node);
        }

        private void ValidateNode(Node node)
        {
            if (node == null)
                throw new ArgumentNullException(nameof(node));
            if (node.List != this)
                throw new InvalidOperationException("The node does not belong to the current list.");
        }

        public Node AddFirst(T value)
        {
            var node = GetOrCreateNode(value);
            InsertNodeBefore(_head, node);
            _head = node;
            if (_tail == null)
                _tail = node;
            _count++;
            return node;
        }

        public void AddFirst(Node node)
        {
            if (node == null)
                throw new ArgumentNullException(nameof(node));
            if (node.List != null)
                throw new InvalidOperationException("The node already belongs to a list.");
            node.List = this;
            InsertNodeBefore(_head, node);
            _head = node;
            if (_tail == null)
                _tail = node;
            _count++;
        }

        public Node AddLast(T value)
        {
            var node = GetOrCreateNode(value);
            InsertNodeAfter(_tail, node);
            _tail = node;
            if (_head == null)
                _head = node;
            _count++;
            return node;
        }

        public void AddLast(Node node)
        {
            if (node == null)
                throw new ArgumentNullException(nameof(node));
            if (node.List != null)
                throw new InvalidOperationException("The node already belongs to a list.");
            node.List = this;
            InsertNodeAfter(_tail, node);
            _tail = node;
            if (_head == null)
                _head = node;
            _count++;
        }

        public Node AddBefore(Node node, T value)
        {
            ValidateNode(node);
            var newNode = GetOrCreateNode(value);
            InsertNodeBefore(node, newNode);
            if (node == _head)
                _head = newNode;
            _count++;
            return newNode;
        }

        public void AddBefore(Node node, Node newNode)
        {
            ValidateNode(node);
            if (newNode == null)
                throw new ArgumentNullException(nameof(newNode));
            if (newNode.List != null)
                throw new InvalidOperationException("The node already belongs to a list.");
            newNode.List = this;
            InsertNodeBefore(node, newNode);
            if (node == _head)
                _head = newNode;
            _count++;
        }

        public Node AddAfter(Node node, T value)
        {
            ValidateNode(node);
            var newNode = GetOrCreateNode(value);
            InsertNodeAfter(node, newNode);
            if (node == _tail)
                _tail = newNode;
            _count++;
            return newNode;
        }

        public void AddAfter(Node node, Node newNode)
        {
            ValidateNode(node);
            if (newNode == null)
                throw new ArgumentNullException(nameof(newNode));
            if (newNode.List != null)
                throw new InvalidOperationException("The node already belongs to a list.");
            newNode.List = this;
            InsertNodeAfter(node, newNode);
            if (node == _tail)
                _tail = newNode;
            _count++;
        }

        private static void InsertNodeBefore(Node? target, Node node)
        {
            if (target == null)
                return;
            node.Next = target;
            node.Previous = target.Previous;
            if (target.Previous != null)
                target.Previous.Next = node;
            target.Previous = node;
        }

        private static void InsertNodeAfter(Node? target, Node node)
        {
            if (target == null)
                return;
            node.Previous = target;
            node.Next = target.Next;
            if (target.Next != null)
                target.Next.Previous = node;
            target.Next = node;
        }

        public void Remove(Node node)
        {
            ValidateNode(node);
            UnlinkNode(node);
            ReturnNode(node);
            _count--;
        }

        public bool Remove(T value)
        {
            var node = Find(value);
            if (node == null)
                return false;
            Remove(node);
            return true;
        }

        public void RemoveFirst()
        {
            if (_head == null)
                throw new InvalidOperationException("The list is empty.");
            var node = _head;
            var newHead = node.Next;
            UnlinkNode(node);
            ReturnNode(node);
            _head = newHead;
            if (_head == null)
                _tail = null;
            _count--;
        }

        public void RemoveLast()
        {
            if (_tail == null)
                throw new InvalidOperationException("The list is empty.");
            var node = _tail;
            var newTail = node.Previous;
            UnlinkNode(node);
            ReturnNode(node);
            _tail = newTail;
            if (_tail == null)
                _head = null;
            _count--;
        }

        private void UnlinkNode(Node node)
        {
            if (node.Previous != null)
                node.Previous.Next = node.Next;
            else
                _head = node.Next;
            if (node.Next != null)
                node.Next.Previous = node.Previous;
            else
                _tail = node.Previous;
            node.Next = null;
            node.Previous = null;
            node.List = null;
        }

        public Node? Find(T value)
        {
            for (var n = _head; n != null; n = n.Next)
            {
                if (_comparer.Equals(n.Value, value))
                    return n;
            }
            return null;
        }

        public Node? FindLast(T value)
        {
            for (var n = _tail; n != null; n = n.Previous)
            {
                if (_comparer.Equals(n.Value, value))
                    return n;
            }
            return null;
        }

        public bool Contains(T value) => Find(value) != null;

        public void Clear()
        {
            var n = _head;
            while (n != null)
            {
                var next = n.Next;
                ReturnNode(n);
                n = next;
            }
            _head = null;
            _tail = null;
            _count = 0;
        }

        public void CopyTo(T[] array, int index)
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));
            if (index < 0 || index > array.Length)
                throw new ArgumentOutOfRangeException(nameof(index));
            if (array.Length - index < _count)
                throw new ArgumentException("Insufficient space in target array.");
            for (var n = _head; n != null; n = n.Next)
                array[index++] = n.Value;
        }

        void ICollection<T>.Add(T item) => AddLast(item);

        public Enumerator GetEnumerator() => new Enumerator(this);
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>当前池中可复用的节点数量（用于诊断）。</summary>
        public int PooledNodeCount => _pool.Count;

        public struct Enumerator : IEnumerator<T>
        {
            private readonly PooledLinkedList<T> _list;
            private Node? _node;
            private T _current;

            internal Enumerator(PooledLinkedList<T> list)
            {
                _list = list;
                _node = list._head;
                _current = default!;
            }

            public T Current => _current;
            object? IEnumerator.Current => _current;

            public bool MoveNext()
            {
                if (_node == null)
                {
                    _current = default!;
                    return false;
                }
                _current = _node.Value;
                _node = _node.Next;
                return true;
            }

            public void Reset()
            {
                _node = _list._head;
                _current = default!;
            }

            public void Dispose() { }
        }
    }
}
