using System;
using System.Collections.Generic;

namespace DS
{
    public class Graph<KEY, DATA, EDGE>
        where KEY : notnull
    {
        private readonly Dictionary<KEY, DATA> _vertices;
        private readonly Dictionary<KEY, Dictionary<KEY, EDGE>> _adjacency;
        private readonly IEqualityComparer<KEY> _comparer;
        private int _edgeCount;

        public Graph(bool directed = false, IEqualityComparer<KEY>? comparer = null)
        {
            Directed = directed;
            _comparer = comparer ?? EqualityComparer<KEY>.Default;
            _vertices = new Dictionary<KEY, DATA>(_comparer);
            _adjacency = new Dictionary<KEY, Dictionary<KEY, EDGE>>(_comparer);
        }

        public Graph(List<KEY> keys, List<DATA> data, List<(KEY, KEY)> edges, bool directed = false, IEqualityComparer<KEY>? comparer = null)
            : this(directed, comparer)
        {
            if (keys == null)
            {
                throw new ArgumentNullException(nameof(keys));
            }

            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (edges == null)
            {
                throw new ArgumentNullException(nameof(edges));
            }

            if (keys.Count != data.Count)
            {
                throw new ArgumentException("Keys and data must have the same count.", nameof(data));
            }

            for (var i = 0; i < keys.Count; i++)
            {
                AddVertex(keys[i], data[i]);
            }

            foreach (var edge in edges)
            {
                AddEdge(edge.Item1, edge.Item2, default!);
            }
        }

        public bool Directed { get; }
        public int VertexCount => _vertices.Count;
        public int EdgeCount => _edgeCount;
        public IEnumerable<KEY> Vertices => _vertices.Keys;

        public bool AddVertex(KEY key, DATA value)
        {
            if (_vertices.ContainsKey(key))
            {
                return false;
            }

            _vertices.Add(key, value);
            _adjacency.Add(key, new Dictionary<KEY, EDGE>(_comparer));
            return true;
        }

        public bool RemoveVertex(KEY key)
        {
            if (!_vertices.ContainsKey(key))
            {
                return false;
            }

            var outgoingCount = _adjacency[key].Count;
            _vertices.Remove(key);
            _adjacency.Remove(key);

            if (Directed)
            {
                _edgeCount -= outgoingCount;
                foreach (var edges in _adjacency.Values)
                {
                    if (edges.Remove(key))
                    {
                        _edgeCount--;
                    }
                }
            }
            else
            {
                _edgeCount -= outgoingCount;
                foreach (var edges in _adjacency.Values)
                {
                    edges.Remove(key);
                }
            }

            return true;
        }

        public bool AddEdge(KEY from, KEY to, EDGE edge)
        {
            EnsureVertex(from);
            EnsureVertex(to);

            var added = AddDirectedEdge(from, to, edge);
            if (Directed)
            {
                if (added)
                {
                    _edgeCount++;
                }

                return added;
            }

            if (!_comparer.Equals(from, to))
            {
                AddDirectedEdge(to, from, edge);
            }

            if (added)
            {
                _edgeCount++;
            }

            return added;
        }

        public bool RemoveEdge(KEY from, KEY to)
        {
            if (!_adjacency.TryGetValue(from, out var edges))
            {
                return false;
            }

            var removed = edges.Remove(to);
            if (!removed)
            {
                return false;
            }

            if (!Directed && !_comparer.Equals(from, to) && _adjacency.TryGetValue(to, out var reverseEdges))
            {
                reverseEdges.Remove(from);
            }

            _edgeCount--;
            return true;
        }

        public bool ContainsVertex(KEY key)
        {
            return _vertices.ContainsKey(key);
        }

        public bool ContainsEdge(KEY from, KEY to)
        {
            return _adjacency.TryGetValue(from, out var edges) && edges.ContainsKey(to);
        }

        public bool IsConnected(KEY from, KEY to)
        {
            return ContainsEdge(from, to);
        }

        public bool TryGetVertex(KEY key, out DATA value)
        {
            return _vertices.TryGetValue(key, out value!);
        }

        public bool TryGetEdge(KEY from, KEY to, out EDGE edge)
        {
            if (_adjacency.TryGetValue(from, out var edges))
            {
                return edges.TryGetValue(to, out edge!);
            }

            edge = default!;
            return false;
        }

        public IEnumerable<KEY> GetNeighbors(KEY key)
        {
            if (!_adjacency.TryGetValue(key, out var edges))
            {
                throw new KeyNotFoundException("Vertex not found.");
            }

            return edges.Keys;
        }

        public IEnumerable<(KEY To, EDGE Edge)> GetEdges(KEY from)
        {
            if (!_adjacency.TryGetValue(from, out var edges))
            {
                throw new KeyNotFoundException("Vertex not found.");
            }

            foreach (var edge in edges)
            {
                yield return (edge.Key, edge.Value);
            }
        }

        public void Clear()
        {
            _vertices.Clear();
            _adjacency.Clear();
            _edgeCount = 0;
        }

        public void Build(List<KEY> builds, List<List<KEY>> groups)
        {
            if (builds == null)
            {
                throw new ArgumentNullException(nameof(builds));
            }

            if (groups == null)
            {
                throw new ArgumentNullException(nameof(groups));
            }

            foreach (var key in builds)
            {
                if (!ContainsVertex(key))
                {
                    AddVertex(key, default!);
                }
            }

            foreach (var group in groups)
            {
                if (group == null)
                {
                    continue;
                }

                for (var i = 0; i < group.Count; i++)
                {
                    if (!ContainsVertex(group[i]))
                    {
                        AddVertex(group[i], default!);
                    }

                    for (var j = i + 1; j < group.Count; j++)
                    {
                        if (!ContainsVertex(group[j]))
                        {
                            AddVertex(group[j], default!);
                        }

                        AddEdge(group[i], group[j], default!);
                    }
                }
            }
        }

        private void EnsureVertex(KEY key)
        {
            if (!ContainsVertex(key))
            {
                AddVertex(key, default!);
            }
        }

        private bool AddDirectedEdge(KEY from, KEY to, EDGE edge)
        {
            var edges = _adjacency[from];
            if (edges.ContainsKey(to))
            {
                edges[to] = edge;
                return false;
            }

            edges.Add(to, edge);
            return true;
        }
    }
}
