using System.Collections.Generic;

namespace ValheimNavigation
{
    // Explicit category buttons and successful new-pin saves change the selection.
    // Native map opening/selection may change the live array independently.
    internal sealed class MapFilterState
    {
        private readonly Dictionary<int,bool> desired=new Dictionary<int,bool>();
        internal void Reset()=>desired.Clear();
        internal void Capture(bool[] native,IEnumerable<int> managed)
        {
            if(native==null)return;
            foreach(int i in managed)
                if(i>=0&&i<native.Length&&!desired.ContainsKey(i))desired.Add(i,native[i]);
        }
        internal bool Toggle(int type)
        {
            if(!desired.TryGetValue(type,out bool value))return false;
            desired[type]=!value;return true;
        }
        internal bool EnableAfterCreate(int type,bool created)
        {
            if(!created||!desired.TryGetValue(type,out bool value)||value)return false;
            desired[type]=true;return true;
        }
        internal bool Visible(int type,bool fallback)=>desired.TryGetValue(type,out bool value)?value:fallback;
        internal bool Apply(bool[] native)
        {
            if(native==null)return false;
            bool changed=false;
            foreach(var pair in desired)
            {
                if(pair.Key<0||pair.Key>=native.Length||native[pair.Key]==pair.Value)continue;
                native[pair.Key]=pair.Value;changed=true;
            }
            return changed;
        }
    }
}
