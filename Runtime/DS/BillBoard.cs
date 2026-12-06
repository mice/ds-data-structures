using System;
using System.Collections.Generic;
using System.Text;

namespace DS
{
	public class BillBoard
	{
        public static readonly BillBoard Null = new BillBoard() { _frozen = true };
        private bool _frozen;
		private Dictionary<string, VarNode> _dict = new Dictionary<string, VarNode>();
		private Storage _st = new Storage();

        /// <summary>Number of entries in the billboard.</summary>
        public int Count => _dict.Count;

        /// <summary>Check if a key exists.</summary>
        public bool ContainsKey(string key) => _dict.ContainsKey(key);

        /// <summary>All keys currently stored.</summary>
        public IEnumerable<string> Keys => _dict.Keys;

        /// <summary>Remove all entries and reset storage.</summary>
        public void Clear()
        {
            if (_frozen) return;
            _dict.Clear();
            _st.Clear();
        }

        public bool TryGetValue<T>(string key, out T result)
            where T:unmanaged
        {
            if (_dict.TryGetValue(key, out var val))
            {
                return _st.TryGetValue<T>(val, out result);
            }
            result = default(T);
            return false;
        }

        public bool TryGetValue(string key, out object result)
        {
            if (_dict.TryGetValue(key, out var val))
            {
                switch (val.type)
                {
                    case var_type.STRING:
                        if (_st.TryGetValue(val, out string stringResult))
                        {
                            result = stringResult;
                            return true;
                        }
                        break;
                    case var_type.OBJECT:
                        return _st.TryGetValue(val, out result);
                    case var_type.INT32:
                        result = val.d;
                        return true;
                    case var_type.INT64:
                        result = val.value;
                        return true;
                    case var_type.REAL:
                        result = (float)val.num;
                        return true;
                    case var_type.DOUBLE:
                        result = val.num;
                        return true;
                    case var_type.VAL_SMALL:
                    case var_type.VAL_BIG:
                        return _st.TryGetValue(val, out result);
                }
            }
            result = null!;
            return false;
        }

        public bool TryGetRawValue(string key, out long raw)
        {
            if (_dict.TryGetValue(key, out var val))
            {
                switch (val.type)
                {
                    case var_type.INT32:
                        raw = val.d;
                        return true;
                    case var_type.INT64:
                        raw = val.value;
                        return true;
                    case var_type.REAL:
                        raw = BitConverter.ToInt32(BitConverter.GetBytes((float)val.num), 0);
                        return true;
                    case var_type.DOUBLE:
                        raw = BitConverter.DoubleToInt64Bits(val.num);
                        return true;
                    case var_type.VAL_SMALL:
                        raw = val.value;
                        return true;
                }
            }

            raw = default;
            return false;
        }

        public bool TryGetObject(string key, out object result)
        {
            return TryGetValue(key, out result);
        }

        public void Remove(string key)
        {
            if (_dict.TryGetValue(key, out var node))
            {
                _st.Free(node);
                _dict.Remove(key);
            }
        }

        /// <summary>
        /// returns: -1=frozen/fail, 0=inserted, 1=replaced
        /// </summary>
        public int SetValue<T>(string key, T data) where T : unmanaged
        {
            if (_frozen) return -1;
            if (_dict.TryGetValue(key, out var oldNode))
            {
                _st.Free(oldNode);
                _dict[key] = ValueNode.GetData<T>(data, _st);
                return 1;
            }
            _dict[key] = ValueNode.GetData<T>(data, _st);
            return 0;
        }

        /// <summary>
        /// returns: -1=frozen/fail, 0=inserted, 1=replaced
        /// </summary>
        public int SetValue(string key, System.String data)
        {
            if (_frozen) return -1;
            if (_dict.TryGetValue(key, out var oldNode))
            {
                _st.Free(oldNode);
                _dict[key] = ValueNode.GetData(data, _st);
                return 1;
            }
            _dict[key] = ValueNode.GetData(data, _st);
            return 0;
        }

        /// <summary>
        /// returns: -1=frozen/fail, 0=inserted, 1=replaced
        /// </summary>
        public int SetValue(string key, System.Object data)
        {
            if (_frozen) return -1;
            if (_dict.TryGetValue(key, out var oldNode))
            {
                _st.Free(oldNode);
                _dict[key] = ValueNode.GetData(data, _st);
                return 1;
            }
            _dict[key] = ValueNode.GetData(data, _st);
            return 0;
        }

        public int SetObject(string key, System.Object data)
        {
            if (_frozen) return -1;
            return SetValue(key,data);
        }


        public bool IsNull() => this == Null;
	}


}
