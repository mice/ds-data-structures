using System.Collections;
using System.Collections.Generic;
using System;

namespace DS.Collections
{
    /// <summary>
    /// Representation of bounded interval
    /// </summary>
    /// <typeparam name="KEY">type of interval bounds</typeparam>
    public struct Interval<KEY, V> : IComparable<Interval<KEY, V>> where KEY : struct, IComparable<KEY>
    {
        public KEY Start
        {
            get;
            set;
        }

        public KEY End
        {
            get;
            set;
        }

        public V Value { get; private set; }

        public Interval(KEY start, KEY end, V value)
            : this()
        {
            Start = start;
            End = end;
            Value = value;

            if (Start.CompareTo(End) > 0)
            {
                throw new ArgumentException("Start cannot be larger than End of interval");
            }
        }

        /// <summary>
        /// Tests if interval contains given interval
        /// </summary>
        public bool Contains(Interval<KEY, V> interval)
        {
            return Start.CompareTo(interval.Start) <= 0 && End.CompareTo(interval.End) >= 0;
        }

        /// <summary>
        /// Tests if interval contains given value
        /// </summary>
        public bool Contains(KEY val)
        {
            return Start.CompareTo(val) <= 0 && End.CompareTo(val) >= 0;
        }

        public bool Overlaps(Interval<KEY, V> interval)
        {
            return Start.CompareTo(interval.End) <= 0 && End.CompareTo(interval.Start) >= 0;
        }

        /// <summary>
        /// Porovná dva intervaly
        /// 
        /// Lineární uspořádání je def. 1) pořadím počátků 2) pořadím konců
        /// </summary>
        /// <param name="i">interval k porovnání</param>
        /// <returns></returns>
        public int CompareTo(Interval<KEY, V> i)
        {
            if (Start.CompareTo(i.Start) < 0)
            {
                return -1;
            }
            else if (Start.CompareTo(i.Start) > 0)
            {
                return 1;
            }
            else if (End.CompareTo(i.End) < 0)
            {
                return 1;
            }
            else if (End.CompareTo(i.End) > 0)
            {
                return -1;
            }

            // Identical interval
            return 0;
        }

        public override string ToString()
        {
            return String.Format("<{0}, {1}>", Start.ToString(), End.ToString());
        }
    }

    /// <summary>
    /// Node of interval Tree
    /// </summary>
    /// <typeparam name="KEY">type of interval bounds</typeparam>
    internal class IntervalNode<KEY, V> : IComparable<IntervalNode<KEY, V>> where KEY : struct, IComparable<KEY>
    {
        private readonly IntervalNode<KEY, V> _sentinel;

        public IntervalNode<KEY, V> Left { get; set; }
        public IntervalNode<KEY, V> Right { get; set; }
        public IntervalNode<KEY, V> Parent { get; set; }

        /// <summary>
        /// Maximum "end" value of interval in node subtree
        /// </summary>
        public KEY MaxEnd { get; set; }

        /// <summary>
        /// The interval this node holds
        /// </summary>
        public Interval<KEY, V> Interval;

        private NodeColor color;
        /// <summary>
        /// Color of the node used for R-B implementation
        /// </summary>
        public NodeColor Color
        {
            get { return color; }
            set
            {
                this.color = value;
            }

        }

        public IntervalNode()
        {
            _sentinel = this;
            Parent = Left = Right = this;
            Color = NodeColor.BLACK;
        }

        public IntervalNode(IntervalNode<KEY, V> sentinel)
        {
            _sentinel = sentinel;
            Parent = Left = Right = sentinel;
            Color = NodeColor.BLACK;
        }

        public IntervalNode(Interval<KEY, V> interval, IntervalNode<KEY, V> sentinel) : this(sentinel)
        {
            MaxEnd = interval.End;
            Interval = interval;
        }

        /// <summary>
        /// Indicates wheter the node has a parent
        /// </summary>
        public bool IsRoot
        {
            get { return Parent == _sentinel; }
        }

        /// <summary>
        /// Indicator whether the node has children
        /// </summary>
        public bool IsLeaf
        {
            get { return Right == _sentinel && Left == _sentinel; }
        }

        /// <summary>
        /// The direction of the parent, from the child point-of-view
        /// </summary>
        public NodeDirection ParentDirection
        {
            get
            {
                if (Parent == _sentinel)
                {
                    return NodeDirection.NONE;
                }

                return Parent.Left == this ? NodeDirection.RIGHT : NodeDirection.LEFT;
            }
        }

        public IntervalNode<KEY, V> GetSuccessor()
        {
            if (Right == _sentinel)
            {
                return _sentinel;
            }

            var node = Right;
            while (node.Left != _sentinel)
            {
                node = node.Left;
            }

            return node;
        }

        public int CompareTo(IntervalNode<KEY, V>? other)
        {
            if (other is null)
            {
                return 1;
            }

            return Interval.CompareTo(other.Interval);
        }

        /// <summary>
        /// Refreshes the MaxEnd value after node manipulation
        /// 
        /// This is a local operation only
        /// </summary>
        public void RecalculateMaxEnd()
        {
            KEY max = Interval.End;

            if (Right != _sentinel)
            {
                if (Right.MaxEnd.CompareTo(max) > 0)
                {
                    max = Right.MaxEnd;
                }
            }

            if (Left != _sentinel)
            {
                if (Left.MaxEnd.CompareTo(max) > 0)
                {
                    max = Left.MaxEnd;
                }
            }

            MaxEnd = max;

            if (Parent != _sentinel)
            {
                Parent.RecalculateMaxEnd();
            }
        }

        /// <summary>
        /// Return grandparent node
        /// </summary>
        /// <returns>grandparent node or IntervalTree<T>.Sentinel if none</returns>
        public IntervalNode<KEY, V> GrandParent
        {
            get
            {
                if (Parent != _sentinel)
                {
                    return Parent.Parent;
                }
                return _sentinel;
            }
        }

        /// <summary>
        /// Returns sibling of parent node
        /// </summary>
        /// <returns>sibling of parent node or IntervalTree<T>.Sentinel if none</returns>
        public IntervalNode<KEY, V> Uncle
        {
            get
            {
                var gparent = GrandParent;
                if (gparent == _sentinel)
                {
                    return _sentinel;
                }

                if (Parent == gparent.Left)
                {
                    return gparent.Right;
                }

                return gparent.Left;
            }
        }

        /// <summary>
        /// Returns sibling node
        /// </summary>
        /// <returns>sibling node or IntervalTree<T>.Sentinel if none</returns>
        public IntervalNode<KEY, V> Sibling
        {
            get
            {
                if (Parent != _sentinel)
                {
                    if (Parent.Right == this)
                    {
                        return Parent.Left;
                    }

                    return Parent.Right;
                }

                return _sentinel;
            }
        }
    }

    internal enum NodeColor
    {
        RED,
        BLACK
    }

    internal enum NodeDirection
    {
        LEFT,
        RIGHT,
        NONE
    }

    /// <summary>
    /// Tree capable of adding arbitrary intervals and performing search queries on them
    /// </summary>
    public partial class IntervalTree<T, V> : IEnumerable<Interval<T, V>> where T : struct, IComparable<T>
    {

        private readonly IntervalNode<T, V> Sentinel;

        IntervalNode<T, V> Root
        {
            get;
            set;
        }

        internal IntervalNode<T, V> RootNode => Root;

        internal IntervalNode<T, V> SentinelNode => Sentinel;

        public IntervalTree()
        {
            Sentinel = new IntervalNode<T, V>();
            Root = Sentinel;
            Root.Left = Sentinel;
            Root.Right = Sentinel;
            Root.Parent = Sentinel;
        }

        #region Tree searching
        /// <summary>
        /// Search interval tree for a given point
        /// </summary>
        /// <param name="val">value to be searched for</param>
        /// <returns>list of intervals which contain the value</returns>
        public void SearchValue(T val, List<Interval<T, V>> result)
        {
            SearchSubtree(Root, val, result);
        }

        /// <summary>
        /// Search interval tree for intervals overlapping with given
        /// </summary>
        /// <param name="i"></param>
        /// <returns></returns>
        public void SearchInterval(Interval<T, V> i, List<Interval<T, V>> result)
        {
            SearchSubtree(Root, i, result);
        }

        /// <summary>
        /// Searches for the first overlapping interval
        /// </summary>
        /// <param name="i"></param>
        /// <returns></returns>
        public Interval<T, V> SearchFirstOverlapping(Interval<T, V> i)
        {
            var node = Root;

            while (node != Sentinel && !node.Interval.Overlaps(i))
            {
                if (node.Left != Sentinel && node.Left.MaxEnd.CompareTo(i.Start) >= 0)
                {
                    node = node.Left;
                }
                else
                {
                    node = node.Right;
                }
            }

            if (node == Sentinel)
            {
                throw new KeyNotFoundException("No overlapping interval found.");
            }

            return node.Interval;
        }

        private void SearchSubtree(IntervalNode<T, V> node, Interval<T, V> i, List<Interval<T, V>> result)
        {
            if (node == Sentinel)
            {
                return;
            }

            if (node.Left != Sentinel)
            {
                SearchSubtree(node.Left, i, result);
            }

            if (i.Overlaps(node.Interval))
            {
                result.Add(node.Interval);
            }

            // Interval start is greater than largest endpoint in this subtree
            if (node.Right != Sentinel && i.Start.CompareTo(node.MaxEnd) <= 0)
            {
                SearchSubtree(node.Right, i, result);
            }
        }

        private IntervalNode<T, V> FindInterval(IntervalNode<T, V> tree, Interval<T, V> i)
        {

            while (tree != Sentinel)
            {

                if (tree.Interval.CompareTo(i) > 0)
                {
                    tree = tree.Left;
                    continue;
                }

                if (tree.Interval.CompareTo(i) < 0)
                {
                    tree = tree.Right;
                    continue;
                }

                if (tree.Interval.CompareTo(i) == 0)
                {
                    return tree;
                }
            }


            return Sentinel;

        }

        /// <summary>
        /// Recursively descends down the tree and adds valids results to the resultset
        /// </summary>
        /// <param name="node">subtree to be searched</param>
        /// <param name="val">value to be searched for</param>
        /// <param name="result">current resultset</param>
        private void SearchSubtree(IntervalNode<T, V> node, T val, List<Interval<T, V>> result)
        {
            if (node == Sentinel)
            {
                return;
            }

            // Value is higher than any interval in this subtree
            if (val.CompareTo(node.MaxEnd) > 0)
            {
                return;
            }

            if (node.Left != Sentinel)
            {
                SearchSubtree(node.Left, val, result);
            }

            if (node.Interval.Contains(val))
            {
                result.Add(node.Interval);
            }

            if (val.CompareTo(node.Interval.Start) < 0)
            {
                return;
            }

            if (node.Right != Sentinel)
            {
                SearchSubtree(node.Right, val, result);
            }
        }

        #endregion search

        /// <summary>
        /// Insert new interval to interval tree
        /// </summary>
        /// <param name="interval">interval to add</param>
        public void Add(Interval<T, V> interval)
        {
            var node = new IntervalNode<T, V>(interval, Sentinel);
            if (Root == Sentinel)
            {
                node.Color = NodeColor.BLACK;
                Root = node;
            }
            else
            {
                InsertInterval(interval, Root);
            }
        }

        #region Tree insertion internals

        /// <summary>
        /// Recursively descends to the correct spot for interval insertion in the tree
        /// When a free spot is found for the node, it is attached and tree state is validated
        /// </summary>
        /// <param name="interval">interval to be added</param>
        /// <param name="currentNode">subtree accessed in recursion</param>
        private void InsertInterval(Interval<T, V> interval, IntervalNode<T, V> currentNode)
        {
            IntervalNode<T, V> addedNode = Sentinel;
            if (interval.CompareTo(currentNode.Interval) < 0)
            {
                if (currentNode.Left == Sentinel)
                {
                    addedNode = new IntervalNode<T, V>(interval, Sentinel);
                    addedNode.Color = NodeColor.RED;
                    currentNode.Left = addedNode;
                    addedNode.Parent = currentNode;
                }
                else
                {
                    InsertInterval(interval, currentNode.Left);
                    return;
                }
            }
            else if (interval.CompareTo(currentNode.Interval) > 0)
            {
                if (currentNode.Right == Sentinel)
                {
                    addedNode = new IntervalNode<T, V>(interval, Sentinel);
                    addedNode.Color = NodeColor.RED;
                    currentNode.Right = addedNode;
                    addedNode.Parent = currentNode;
                }
                else
                {
                    InsertInterval(interval, currentNode.Right);
                    return;
                }
            }
            else
            {
                return;
            }

            addedNode.Parent.RecalculateMaxEnd();

            RenewConstraintsAfterInsert(addedNode);

            Root.Color = NodeColor.BLACK;
        }

        /// <summary>
        /// Validates and applies RB-tree constaints to node 
        /// </summary>
        /// <param name="node">node to be validated and fixed</param>
        private void RenewConstraintsAfterInsert(IntervalNode<T, V> node)
        {
            if (node.Parent == Sentinel)
            {
                return;
            }

            if (node.Parent.Color == NodeColor.BLACK)
            {
                return;
            }

            var uncle = node.Uncle;

            if (uncle != Sentinel && uncle.Color == NodeColor.RED)
            {
                node.Parent.Color = uncle.Color = NodeColor.BLACK;

                var gparent = node.GrandParent;
                if (gparent != Sentinel && !gparent.IsRoot)
                {
                    gparent.Color = NodeColor.RED;
                    RenewConstraintsAfterInsert(gparent);
                }
            }
            else
            {
                if (node.ParentDirection == NodeDirection.LEFT && node.Parent.ParentDirection == NodeDirection.RIGHT)
                {
                    RotateLeft(node.Parent);
                    node = node.Left;
                }
                else if (node.ParentDirection == NodeDirection.RIGHT && node.Parent.ParentDirection == NodeDirection.LEFT)
                {
                    RotateRight(node.Parent);
                    node = node.Right;
                }

                node.Parent.Color = NodeColor.BLACK;

                if (node.GrandParent == Sentinel)
                {
                    return;
                }
                node.GrandParent.Color = NodeColor.RED;

                if (node.ParentDirection == NodeDirection.RIGHT)
                {
                    RotateRight(node.GrandParent);
                }
                else
                {
                    RotateLeft(node.GrandParent);
                }
            }

        }

        #endregion Tree insertion internals

        /// <summary>
        /// Removes interval from tree (if present in tree)
        /// </summary>
        /// <param name="?"></param>
        public void Remove(Interval<T, V> interval)
        {
            RemoveNode(FindInterval(Root, interval));
        }

        private void RemoveNode(IntervalNode<T, V> node)
        {
            if (node == Sentinel)
            {
                return;
            }

            IntervalNode<T, V> temp = node;
            if (node.Right != Sentinel && node.Left != Sentinel)
            {
                // Trick when deleting node with both children, switch it with closest in order node
                // swap values and delete the bottom node converting it to other cases

                temp = node.GetSuccessor();
                node.Interval = temp.Interval;

                node.RecalculateMaxEnd();
                while (node.Parent != Sentinel)
                {
                    node = node.Parent;
                    node.RecalculateMaxEnd();
                }
            }
            node = temp;
            temp = node.Left != Sentinel ? node.Left : node.Right;

            // we will replace node with temp and delete node
            temp.Parent = node.Parent;
            if (node.IsRoot)
            {
                Root = temp; // Set new root
            }
            else
            {

                // Reattach node to parent
                if (node.ParentDirection == NodeDirection.RIGHT)
                {
                    node.Parent.Left = temp;
                }
                else
                {
                    node.Parent.Right = temp;
                }

                IntervalNode<T, V> maxAux = node.Parent;
                maxAux.RecalculateMaxEnd();
                while (maxAux.Parent != Sentinel)
                {
                    maxAux = maxAux.Parent;
                    maxAux.RecalculateMaxEnd();
                }
            }

            if (node.Color == NodeColor.BLACK)
            {
                RenewConstraintsAfterDelete(temp);
            }

        }

        /// <summary>
        /// Ensures constraints still apply after node deletion
        /// 
        ///  - made with the help of algorithm from Cormen et Al. Introduction to Algorithms 2nd ed.
        /// </summary>
        /// <param name="node"></param>
        private void RenewConstraintsAfterDelete(IntervalNode<T, V> node)
        {
            // Need to bubble up and fix
            while (node != Root && node.Color == NodeColor.BLACK)
            {
                if (node.ParentDirection == NodeDirection.RIGHT)
                {
                    IntervalNode<T, V> aux = node.Parent.Right;
                    if (aux.Color == NodeColor.RED)
                    {
                        aux.Color = NodeColor.BLACK;
                        node.Parent.Color = NodeColor.RED;
                        RotateLeft(node.Parent);
                        aux = node.Parent.Right;
                    }

                    if (aux.Left.Color == NodeColor.BLACK && aux.Right.Color == NodeColor.BLACK)
                    {
                        aux.Color = NodeColor.RED;
                        node = node.Parent;
                    }
                    else
                    {
                        if (aux.Right.Color == NodeColor.BLACK)
                        {
                            aux.Left.Color = NodeColor.BLACK;
                            aux.Color = NodeColor.RED;
                            RotateRight(aux);
                            aux = node.Parent.Right;
                        }

                        aux.Color = node.Parent.Color;
                        node.Parent.Color = NodeColor.BLACK;
                        aux.Right.Color = NodeColor.BLACK;
                        RotateLeft(node.Parent);
                        node = Root;
                    }
                }
                else
                {
                    IntervalNode<T, V> aux = node.Parent.Left;
                    if (aux.Color == NodeColor.RED)
                    {
                        aux.Color = NodeColor.BLACK;
                        node.Parent.Color = NodeColor.RED;
                        RotateRight(node.Parent);
                        aux = node.Parent.Left;
                    }

                    if (aux.Left.Color == NodeColor.BLACK && aux.Right.Color == NodeColor.BLACK)
                    {
                        aux.Color = NodeColor.RED;
                        node = node.Parent;
                    }
                    else
                    {
                        if (aux.Left.Color == NodeColor.BLACK)
                        {
                            aux.Right.Color = NodeColor.BLACK;
                            aux.Color = NodeColor.RED;
                            RotateLeft(aux);
                            aux = node.Parent.Left;
                        }

                        aux.Color = node.Parent.Color;
                        node.Parent.Color = NodeColor.BLACK;
                        aux.Left.Color = NodeColor.BLACK;
                        RotateRight(node.Parent);
                        node = Root;
                    }
                }
            }

            node.Color = NodeColor.BLACK;
        }

        /// <summary>
        /// General right rotation
        /// </summary>
        /// <param name="node">Top of rotated subtree</param>
        private void RotateRight(IntervalNode<T, V> node)
        {
            var pivot = node.Left;
            NodeDirection dir = node.ParentDirection;
            var parent = node.Parent;
            var tempTree = pivot.Right;
            pivot.Right = node;
            node.Parent = pivot;
            node.Left = tempTree;
            if (tempTree != Sentinel)
            {
                tempTree.Parent = node;
            }

            if (dir == NodeDirection.LEFT)
            {
                parent.Right = pivot;
            }
            else if (dir == NodeDirection.RIGHT)
            {
                parent.Left = pivot;
            }
            else
            {
                Root = pivot;
            }

            pivot.Parent = parent;

            pivot.RecalculateMaxEnd();
            node.RecalculateMaxEnd();

        }

        /// <summary>
        /// General left rotation
        /// </summary>
        /// <param name="node">top of rotated subtree</param>
        private void RotateLeft(IntervalNode<T, V> node)
        {
            var pivot = node.Right;
            NodeDirection dir = node.ParentDirection;
            var parent = node.Parent;
            var tempTree = pivot.Left;
            pivot.Left = node;
            node.Parent = pivot;
            node.Right = tempTree;
            if (tempTree != Sentinel)
            {
                tempTree.Parent = node;
            }

            if (dir == NodeDirection.LEFT)
            {
                parent.Right = pivot;
            }
            else if (dir == NodeDirection.RIGHT)
            {
                parent.Left = pivot;
            }
            else
            {
                Root = pivot;
            }

            pivot.Parent = parent;

            pivot.RecalculateMaxEnd();
            node.RecalculateMaxEnd();
        }

        #region Enumerators
        private IEnumerable<Interval<T, V>> InOrderWalk(IntervalNode<T, V> node)
        {
            if (node.Left != Sentinel)
            {
                foreach (Interval<T, V> val in InOrderWalk(node.Left))
                {
                    yield return val;
                }
            }

            if (node != Sentinel)
            {
                yield return node.Interval;
            }

            if (node.Right != Sentinel)
            {
                foreach (Interval<T, V> val in InOrderWalk(node.Right))
                {
                    yield return val;
                }
            }
        }

        public IEnumerator<Interval<T, V>> GetEnumerator()
        {
            foreach (Interval<T, V> val in InOrderWalk(Root))
            {
                yield return val;
            }
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        #endregion
    }
}
