using System;
using System.Collections.Generic;

namespace DS.Collections 
{
    /// <summary>
    /// 方便ILRuntime遍历.
    /// </summary>
    /// <typeparam name="KEY"></typeparam>
    /// <typeparam name="VALUE"></typeparam>
    public class ListDict<KEY,VALUE>
        where KEY:IEquatable<KEY>
    {
        public Dictionary<KEY,int> Dict = new Dictionary<KEY, int>();
        public List<VALUE> Values = new List<VALUE>();
        public List<KEY> Keys = new List<KEY>();

        public ListDict()
        {

        }

        public ListDict(List<KEY> keys,List<VALUE> values){
            if(keys.Count != values.Count){
                return;
            }
            this.Keys.AddRange(keys);
            this.Values.AddRange(values);
            for (int i =0;i<keys.Count;i++){
                Dict[keys[i]] = i;
            }
        }

        public VALUE this[KEY key]
        {
            get
            {
                TryGetValue(key, out var value);
                return value;
            }
        }

        public void ClearAndAddRange(List<KEY> keys, List<VALUE> values)
        {
            Clear();
            _InitAddRange(keys, values);
        }

        public int Count => Values.Count;

        public bool ContainsKey(KEY key) => Dict.ContainsKey(key);
   
        public void Add(KEY key,VALUE value){
            if(Dict.TryGetValue(key,out var old_index)){
                Values[old_index] = value;
            }else{
                Dict.Add(key,Values.Count);
                Values.Add(value);
                Keys.Add(key);
            }
        }

        public void Remove(KEY key){
            if(Dict.TryGetValue(key,out var index)){
                var lastIndex = Values.Count - 1;
                if(lastIndex == 0 ){
                    Keys.Clear();
                    Values.Clear();
                    Dict.Clear();
                }else{
                    var lastKey = Keys[lastIndex];
                    Values[index] = Values[lastIndex];
                    Values.RemoveAt(lastIndex);
                    Keys[index] = lastKey;
                    Dict[lastKey] = index;
                    Keys.RemoveAt(lastIndex);
                    Dict.Remove(key);
                }
            }
        }
    
        public bool TryGetValue(KEY key,out VALUE value){
            if(Dict.TryGetValue(key,out var index)){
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
            for (int i = 0; i < keys.Count; i++)
            {
                Dict[keys[i]] = i;
            }
        }
    }
}