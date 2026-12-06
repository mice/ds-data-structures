using System;
using System.Collections.Generic;

namespace DS.Collections
{
    /// <summary>
    /// 方便ILRuntime遍历.
    /// 假设:
    /// 1. Value可以获得Type,并且Type初始就确定,并且不变的.
    /// 2. Value的Type只能有一种.不能多个Type.
    /// </summary>
    /// <typeparam name="KEY"></typeparam>
    /// <typeparam name="VALUE"></typeparam>
    public class TypeListDict<KEY, VALUE>
        where KEY : IEquatable<KEY>
    {
        public Dictionary<KEY, int> Dict = new Dictionary<KEY, int>();
        public List<VALUE> Values = new List<VALUE>();
        public List<KEY> Keys = new List<KEY>();

        private Dictionary<int, List<VALUE>> typeDict = new Dictionary<int, List<VALUE>>();
        private System.Func<VALUE, int> TypeGetter;
        private List<VALUE> emptyList = new List<VALUE>();
        public TypeListDict(System.Func<VALUE, int> TypeGetter)
        {
            this.TypeGetter = TypeGetter;
        }

        private List<VALUE> AddType(int cat)
        {
            if (!typeDict.TryGetValue(cat, out var list))
            {
                list = new List<VALUE>();
                typeDict[cat] = list;
            }
            return list;
        }

        
        public List<VALUE> GetType(int cat)
        {
            if (typeDict.TryGetValue(cat, out var list))
            {
                return list;
            }

            return emptyList;
        }

        public VALUE this[KEY key]
        {
            get
            {
                TryGetValue(key, out var value);
                return value;
            }
        }

        public TypeListDict(List<KEY> keys, List<VALUE> values, System.Func<VALUE, int> TypeGetter)
        {
            this.TypeGetter = TypeGetter;
            _InitAddRange(keys, values);
        }

        public void ClearAndAddRange(List<KEY> keys, List<VALUE> values)
        {
            Clear();
            _InitAddRange(keys, values);
        }

        public int Count => Values.Count;

        public bool ContainsKey(KEY key) => Dict.ContainsKey(key);

        public void Add(KEY key, VALUE value)
        {
            if (Dict.TryGetValue(key, out var old_index))
            {
                var oldValue = Values[old_index];
                var old_type = TypeGetter(oldValue);
                if (typeDict.TryGetValue(old_type, out var old_list))
                {
                    old_list.Remove(oldValue);
                }
                Values[old_index] = value;
            }
            else
            {
                Dict.Add(key, Values.Count);
                Values.Add(value);
                Keys.Add(key);
            }

            var type = TypeGetter(value);
            if (typeDict.TryGetValue(type, out var list))
            {
                list.Add(value);
            }
            else
            {
                list = new List<VALUE>();
                list.Add(value);
                typeDict[type] = list;
            }
        }

        public void Remove(KEY key)
        {
            if (Dict.TryGetValue(key, out var index))
            {
                var lastIndex = Values.Count - 1;
                var value = Values[lastIndex];
                var type = TypeGetter(value);
                if (lastIndex == 0)
                {
                    Keys.Clear();
                    Values.Clear();
                    Dict.Clear();
                }
                else
                {
                    var lastKey = Keys[lastIndex];
                    Values[index] = Values[lastIndex];
                    Values.RemoveAt(lastIndex);

                    Keys[index] = lastKey;
                    Dict[lastKey] = index;
                    Keys.RemoveAt(lastIndex);
                    Dict.Remove(key);
                }

                if (typeDict.TryGetValue(type, out var list))
                {
                    list.Remove(value);
                }
            }
        }

        public bool TryGetValue(KEY key, out VALUE value)
        {
            if (Dict.TryGetValue(key, out var index))
            {
                value = Values[index];
                return true;
            }
            value = default;
            return false;
        }

        public void Clear()
        {
            Keys.Clear();
            Values.Clear();
            Dict.Clear();
        }

        private void _InitAddRange(List<KEY> keys, List<VALUE> values)
        {
            if (keys.Count != values.Count)
            {
                return;
            }

            this.Keys.AddRange(keys);
            this.Values.AddRange(values);
            var types = new int[values.Count];
            for (int i = 0; i < keys.Count; i++)
            {
                Dict[keys[i]] = i;
                types[i] = TypeGetter(values[i]);
            }

            for (int i = 0; i < types.Length; i++)
            {
                GetType(types[i]).Add(values[i]);
            }
        }
    }
}