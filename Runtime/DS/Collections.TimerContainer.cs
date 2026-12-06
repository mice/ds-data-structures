using System.Collections.Generic;
using System;
using DS;

namespace DS.Collections 
{
    ///<summary> 同类型的计时器处理 </summary>
    public class TimerContainer 
    {
        ///<summary> 合并的Key到id. </summary>
        private SortedList<ulong,uint> CombKeyIdDict = new SortedList<ulong, uint>();
        ///<summary> id到合并的Key. </summary>
        private Dictionary<uint,ulong> IdCombKeyDict = new Dictionary<uint,ulong>();
        ///<summary>时间到移除的回调. </summary>
        private System.Action<uint> Notifier = null;
        ///<summary>当前还存在的数量</summary>
        public int Count=>CombKeyIdDict.Count;

        ///<summary>传入当前的时间戳. </summay>
        public System.Action<uint> UpdateCommand {get;}

        public TimerContainer()
        {
            UpdateCommand = _Update;
        }

        public bool ContainsKey(uint key)=>IdCombKeyDict.ContainsKey(key);

        public void AddNotifier(System.Action<uint> notifier){
            this.Notifier = notifier;
        }

        public void Add(uint id,uint endTimer){
            AddToSortedDict(CombKeyIdDict,IdCombKeyDict,endTimer,id);
        }

        public void Remove(uint id){
            RemoveFromSortedDict(CombKeyIdDict,IdCombKeyDict,id);
        }

        protected void OnComplete(uint id,ulong comKey){
            IdCombKeyDict.Remove(id);
            CombKeyIdDict.Remove(comKey);

            try{
                Notifier?.Invoke(id);
            }catch(System.Exception exce){
                Console.WriteLine(exce);
            }
        }
        
        void AddToSortedDict(SortedList<ulong,uint> dict,Dictionary<uint,ulong> keyDict,uint endStamp,uint id){
            ulong newCombValue =  BitUtils.Combine(endStamp,id);
            if(keyDict.TryGetValue(id,out var combValue)){
                if(combValue == newCombValue){
                    return;
                }
                dict.Remove(combValue);
            }

            keyDict[id] = newCombValue;
            dict.Add(newCombValue,id);
        }

        void RemoveFromSortedDict(SortedList<ulong,uint> dict,Dictionary<uint,ulong> keyDict,uint id)
        {
            if(keyDict.TryGetValue(id,out var combValue)){
                dict.Remove(combValue);
                keyDict.Remove(id);
            }
        }

        private void _Update(uint nowTS)
        {
            while(CombKeyIdDict.Count>0){
                var firstItem = CombKeyIdDict.Keys[0];
                BitUtils.DeCombine(firstItem,out var hi,out var id);
                if(hi < nowTS){
                    OnComplete(id,firstItem);
                }else{
                    break;
                }
            }
        }
    }
}