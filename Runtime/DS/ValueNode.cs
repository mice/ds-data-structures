using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
namespace DS
{
    public enum var_type
    {
        NIL = 0,
        INT32 = 1,
        INT64 = 2,
        REAL = 3,
        DOUBLE = 4,
        STRING = 5,
        VAL_SMALL = 6,
        VAL_BIG = 7,
        OBJECT = 8
    };

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    public struct VarNode
    {
        [FieldOffset(0)] public var_type type;
        [FieldOffset(4)] public int d;
        [FieldOffset(4)] public double num;
        [FieldOffset(4)] public Int64 value;
        [FieldOffset(8)] public int subIndex;
        [FieldOffset(12)] public ushort typeId;
        [FieldOffset(14)] public ushort size;
    };

    internal delegate bool ValueBoxer(Storage storage, VarNode node, out object value);

    internal static class ValueTypeIdRegistry
    {
        private static readonly object Lock = new object();
        private static readonly Dictionary<Type, ushort> TypeIds = new Dictionary<Type, ushort>();
        private static readonly Dictionary<ushort, ValueTypeRecord> ValueTypes = new Dictionary<ushort, ValueTypeRecord>();
        private static int _nextId = 1;

        public static ushort GetOrCreate(Type type, ushort size, ValueBoxer boxer)
        {
            lock (Lock)
            {
                if (TypeIds.TryGetValue(type, out var id))
                {
                    return id;
                }

                if (_nextId > ushort.MaxValue)
                {
                    throw new InvalidOperationException("BillBoard value type id limit exceeded.");
                }

                id = (ushort)_nextId++;
                TypeIds.Add(type, id);
                ValueTypes.Add(id, new ValueTypeRecord(size, boxer));
                return id;
            }
        }

        public static bool TryBoxValue(ushort typeId, Storage storage, VarNode node, out object value)
        {
            lock (Lock)
            {
                if (ValueTypes.TryGetValue(typeId, out var record)
                    && record.Size == node.size)
                {
                    return record.Boxer(storage, node, out value);
                }
            }

            value = null!;
            return false;
        }

        private readonly struct ValueTypeRecord
        {
            public readonly ushort Size;
            public readonly ValueBoxer Boxer;

            public ValueTypeRecord(ushort size, ValueBoxer boxer)
            {
                Size = size;
                Boxer = boxer;
            }
        }
    }

    internal static unsafe class ValueTypeInfo<T>
        where T : unmanaged
    {
        public static readonly ushort Size = GetSize();
        public static readonly ushort TypeId = ValueTypeIdRegistry.GetOrCreate(typeof(T), Size, BoxValue);

        private static bool BoxValue(Storage storage, VarNode node, out object value)
        {
            if (storage.TryGetValue<T>(node, out var typedValue))
            {
                value = typedValue;
                return true;
            }

            value = null!;
            return false;
        }

        private static ushort GetSize()
        {
            var size = sizeof(T);
            if (size > ushort.MaxValue)
            {
                throw new InvalidOperationException("BillBoard value size limit exceeded.");
            }

            return (ushort)size;
        }
    }

    public class Storage
    {
        private List<string> _storage_str = new List<string>();
        private List<object> _storage_obj = new List<object>();
        private byte[] _storage_data = Array.Empty<byte>();
        private int _storage_size = 0;
        private Stack<int> _freeStr = new Stack<int>();
        private Stack<int> _freeObj = new Stack<int>();

        //(var arrIndex, var subIndex) 
        public (int, int) Store(string s)
        {
            if (_freeStr.Count > 0)
            {
                var idx = _freeStr.Pop();
                _storage_str[idx] = s;
                return (0, idx);
            }
            var tIndex = _storage_str.Count;
            _storage_str.Add(s);
            return (0, tIndex);
        }

        //(var arrIndex, var subIndex) 
        public (int, int) Store(System.Object obj)
        {
            if (_freeObj.Count > 0)
            {
                var idx = _freeObj.Pop();
                _storage_obj[idx] = obj;
                return (1, idx);
            }
            var tIndex = _storage_obj.Count;
            _storage_obj.Add(obj);
            return (1, tIndex);
        }

        //(var arrIndex, var subIndex) 
        public unsafe (int, int) Store<T>(T data) where T : unmanaged
        {
            var size = sizeof(T);
            var oldSize = _storage_size;

            EnsureDataCapacity(_storage_size + size);
            fixed (byte* destination = &_storage_data[oldSize])
            {
                Buffer.MemoryCopy(&data, destination, size, size);
            }

            _storage_size += size;
            return (2, oldSize);
        }

        private void EnsureDataCapacity(int requiredSize)
        {
            if (_storage_data.Length >= requiredSize)
            {
                return;
            }

            var newSize = _storage_data.Length == 0
                ? Math.Max(requiredSize, 16)
                : _storage_data.Length;

            while (newSize < requiredSize)
            {
                var nextSize = newSize * 2;
                if (nextSize <= newSize)
                {
                    newSize = requiredSize;
                    break;
                }

                newSize = Math.Max(nextSize, requiredSize);
            }

            Array.Resize(ref _storage_data, newSize);
        }

        public String GetString(int arrIndex, int subIndex)
        {
            return _storage_str[subIndex];
        }

        public Object GetObject(int arrIndex, int subIndex)
        {
            return _storage_obj[subIndex];
        }

        public unsafe void GetValue<T>(int arrIndex, int subIndex, out T value)
            where T : unmanaged
        {
            var size = sizeof(T);
            var tmp = default(T);
            fixed (byte* source = &_storage_data[subIndex])
            {
                Buffer.MemoryCopy(source, &tmp, size, size);
            }
            value = tmp;
        }

        public bool TryGetValue(VarNode Value, out string v)
        {
            if (Value.type == var_type.STRING)
            {
                v = this.GetString(Value.d, Value.subIndex);
                return true;
            }
            v = string.Empty;
            return false;

        }

        public bool TryGetValue(VarNode Value, out int v)
        {
            if (Value.type == var_type.INT32)
            {
                v = Value.d;
                return true;
            }
            v = 0;
            return false;
        }

        public bool TryGetValue(VarNode Value, out long v)
        {
            if (Value.type == var_type.INT64)
            {
                v = Value.value;
                return true;
            }
            v = 0;
            return false;
        }

        public bool TryGetValue(VarNode Value, out float v)
        {
            if (Value.type == var_type.REAL)
            {
                v = (float)Value.num;
                return true;
            }
            v = 0;
            return false;
        }

        public bool TryGetValue(VarNode Value, out double v)
        {
            if (Value.type == var_type.DOUBLE)
            {
                v = Value.num;
                return true;
            }
            v = 0;
            return false;
        }

        public bool TryGetValue(VarNode Value, out object val)
        {
            if (Value.type == var_type.OBJECT)
            {
                val = GetObject(Value.d, Value.subIndex);
                return true;
            }
            if (Value.type == var_type.VAL_SMALL || Value.type == var_type.VAL_BIG)
            {
                return ValueTypeIdRegistry.TryBoxValue(Value.typeId, this, Value, out val);
            }
            val = null!;
            return false;
        }

        public bool TryGetValue<T>(VarNode Value, out T val)
            where T : unmanaged
        {
            if (Value.type == var_type.VAL_SMALL)
            {
                if (!IsTargetValueType<T>(Value))
                {
                    val = default;
                    return false;
                }

                unsafe
                {
                    void* ptr = &Value.d;
                    {
                        T* addr = (T*)ptr;
                        val = *addr;
                    }
                }
                return true;
            }
            else if (Value.type == var_type.VAL_BIG)
            {
                if (!IsTargetValueType<T>(Value))
                {
                    val = default;
                    return false;
                }

                this.GetValue(Value.d, Value.subIndex, out val);
                return true;
            }
            val = default;
            return false;
        }

        private static bool IsTargetValueType<T>(VarNode value)
            where T : unmanaged
        {
            return value.typeId == ValueTypeInfo<T>.TypeId
                && value.size == ValueTypeInfo<T>.Size;
        }

        /// <summary>
        /// Release the storage slot referenced by the given node.
        /// Sets the slot to null/default so the GC can collect the object.
        /// </summary>
        public void Free(VarNode node)
        {
            switch (node.type)
            {
                case var_type.STRING:
                    if (node.subIndex >= 0 && node.subIndex < _storage_str.Count)
                    {
                        _storage_str[node.subIndex] = null;
                        _freeStr.Push(node.subIndex);
                    }
                    break;
                case var_type.OBJECT:
                    if (node.subIndex >= 0 && node.subIndex < _storage_obj.Count)
                    {
                        _storage_obj[node.subIndex] = null;
                        _freeObj.Push(node.subIndex);
                    }
                    break;
                // VAL_BIG: byte[] 中的数据无引用，暂不回收碎片
                // INT32, INT64, REAL, DOUBLE, VAL_SMALL: 值内联在 VarNode 中，无需释放
            }
        }

        public void Clear()
        {
            _storage_str.Clear();
            _storage_obj.Clear();
            _storage_data = Array.Empty<byte>();
            _storage_size = 0;
            _freeStr.Clear();
            _freeObj.Clear();
        }
    }


    public static class ValueNode
    {
        public static VarNode GetData(System.Object data, Storage st)
        {
            (var arrIndex, var subIndex) = st.Store(data);
            return
                new VarNode()
                {
                    type = var_type.OBJECT,
                    d = arrIndex,
                    subIndex = subIndex
                };
        }

        public unsafe static VarNode GetData<T>(T data, Storage st) where T : unmanaged
        {
            var tmpSize = sizeof(T);
            if (tmpSize > ushort.MaxValue)
            {
                throw new InvalidOperationException("BillBoard value size limit exceeded.");
            }

            if (tmpSize <= 8)
            {
                var tmpVal = new VarNode()
                {
                    type = var_type.VAL_SMALL,
                    typeId = ValueTypeInfo<T>.TypeId,
                    size = (ushort)tmpSize
                };
                T* addr = (T*)&tmpVal.d;
                *addr = data;
                return tmpVal;
            }

            (var arrIndex, var subIndex) = st.Store(data);
            return new VarNode()
            {
                type = var_type.VAL_BIG,
                d = arrIndex,
                subIndex = subIndex,
                typeId = ValueTypeInfo<T>.TypeId,
                size = (ushort)tmpSize
            };
        }

        internal static VarNode GetData(string data, Storage st)
        {
            (var arrIndex, var subIndex) = st.Store(data);
            return new VarNode()
            {
                type = var_type.STRING,
                d = arrIndex,
                subIndex = subIndex
            };
        }

        internal static VarNode GetData(int data, Storage st)
        {
            return new VarNode()
            {
                type = var_type.INT32,
                d = data
            };
        }

        internal static VarNode GetData(float data, Storage st)
        {
            return new VarNode()
            {
                type = var_type.REAL,
                num = data
            };
        }



        public static bool IsTargetType(VarNode node, Type type)
        {
            if (type.IsArray)
            {
                return node.type == var_type.OBJECT;
            }
            else if (type.IsValueType)
            {
                return node.type == var_type.INT32 || node.type == var_type.INT64 || node.type == var_type.REAL
                    || node.type == var_type.VAL_SMALL || node.type == var_type.VAL_BIG;
            }
            else if (type == typeof(string))
            {
                return node.type == var_type.STRING;
            }
            else
            {
                return node.type == var_type.OBJECT;
            }
        }
    }
}
