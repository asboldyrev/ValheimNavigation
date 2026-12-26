using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace ValheimNavigation
{
    // Change only native presentation on the large map. Never change PinData,
    // map coordinates, visibility, sprites, network or minimap settings.
    internal sealed class MapPinScale:IDisposable
    {
        private static readonly FieldInfo IconRoot=AccessTools.Field(typeof(Minimap.PinData),"m_uiElement");
        private static readonly FieldInfo NameData=AccessTools.Field(typeof(Minimap.PinData),"m_NamePinData");
        private static readonly Dictionary<Type,MemberInfo> NameMembers=new Dictionary<Type,MemberInfo>();
        private readonly Channel<Vector2> icons;
        private readonly Channel<Vector3> names;
        internal MapPinScale(Action<string> warn)
        {
            icons=new Channel<Vector2>("icons",warn,IconRect,r=>r.sizeDelta,(r,v)=>r.sizeDelta=v,(v,s)=>v*s);
            names=new Channel<Vector3>("names",warn,NameRect,r=>r.localScale,(r,v)=>r.localScale=v,
                (v,s)=>new Vector3(v.x*s,v.y*s,v.z));
        }
        // Availability describes the API, not the success of one particular pin.
        internal bool CanIcons=>IconRoot!=null;
        internal bool CanNames=>NameData!=null;
        internal static RectTransform IconRect(Minimap.PinData pin)=>IconRoot?.GetValue(pin) as RectTransform;
        internal static RectTransform NameRect(Minimap.PinData pin)
        {
            var data=NameData?.GetValue(pin);
            if(data==null||(data is UnityEngine.Object unityData&&unityData==null))return null;
            var type=data.GetType();
            if(!NameMembers.TryGetValue(type,out var member))
            {
                member=(MemberInfo)AccessTools.Property(type,"PinNameText")??AccessTools.Field(type,"PinNameText");
                NameMembers[type]=member;
            }
            var value=member is PropertyInfo property?property.GetValue(data,null):
                member is FieldInfo field?field.GetValue(data):null;
            // Do not use ?. on Unity objects: a destroyed component can have
            // a non-null CLR reference but throw when accessing rectTransform.
            var text=value as TMP_Text;
            return text==null?null:text.rectTransform;
        }
        private static bool OnMap(RectTransform rect,Transform root)
            =>rect!=null&&root!=null&&rect.gameObject.activeInHierarchy&&rect.IsChildOf(root);

        // Independent channel per presentation property. A missing, destroyed
        // or throwing pin cannot disable either slider or other live pins.
        private sealed class Channel<T>
        {
            private readonly string label;
            private readonly Action<string> warn;
            private readonly Func<Minimap.PinData,RectTransform> resolve;
            private readonly Func<RectTransform,T> read;
            private readonly Action<RectTransform,T> write;
            private readonly Func<T,float,T> multiply;
            private readonly Dictionary<RectTransform,ScaleBaseline<T>> states=new Dictionary<RectTransform,ScaleBaseline<T>>();
            private readonly HashSet<RectTransform> seen=new HashSet<RectTransform>();
            private readonly List<RectTransform> stale=new List<RectTransform>();
            private readonly ScaleFaults<Minimap.PinData> faults=new ScaleFaults<Minimap.PinData>();
            private int reports;
            private float previous=1f;
            internal Channel(string label,Action<string> warn,Func<Minimap.PinData,RectTransform> resolve,
                Func<RectTransform,T> read,Action<RectTransform,T> write,Func<T,float,T> multiply)
            {this.label=label;this.warn=warn;this.resolve=resolve;this.read=read;this.write=write;this.multiply=multiply;}
            private void Report(string operation,Exception e)
            {
                // Limit log noise even if the player drags a slider or reopens
                // the map repeatedly. Include the real exception and stack.
                if(reports++<3)warn("Map pin scaling ("+label+", "+operation+"): "+e);
            }
            private void Set(RectTransform rect,T value)
            {
                if(rect!=null&&!EqualityComparer<T>.Default.Equals(read(rect),value))write(rect,value);
            }
            private void RestoreOne(RectTransform rect,ScaleBaseline<T> state)
            {
                if(rect==null)return;
                try{Set(rect,state.Restore(read(rect)));}
                catch(Exception e){Report("restore",e);}
            }
            internal void Apply(Transform root,List<Minimap.PinData> pins,float factor)
            {
                if(previous!=factor){faults.Reset();previous=factor;}
                if(factor==1f){if(states.Count!=0)Restore();return;}
                seen.Clear();
                foreach(var pin in pins)
                {
                    if(pin==null||faults.IsBlocked(pin))continue;
                    RectTransform rect=null;
                    try
                    {
                        rect=resolve(pin);
                        if(!OnMap(rect,root)||!seen.Add(rect))continue;
                        if(!states.TryGetValue(rect,out var state))
                            states.Add(rect,state=new ScaleBaseline<T>());
                        Set(rect,state.Apply(read(rect),factor,multiply));
                    }
                    catch(Exception e)
                    {
                        faults.Record(pin);
                        // Let the cleanup pass restore just this target if it
                        // had a previous value. All other targets continue.
                        if(rect!=null)seen.Remove(rect);
                        Report("apply",e);
                    }
                }
                stale.Clear();
                foreach(var pair in states)
                {
                    if(pair.Key!=null&&seen.Contains(pair.Key))continue;
                    RestoreOne(pair.Key,pair.Value);stale.Add(pair.Key);
                }
                foreach(var key in stale)states.Remove(key);
            }
            internal void Restore()
            {
                foreach(var pair in states)RestoreOne(pair.Key,pair.Value);
                states.Clear();seen.Clear();stale.Clear();faults.Reset();previous=1f;
            }
        }
        internal void Apply(Transform root,List<Minimap.PinData> pins,int iconPercent,int namePercent)
        {
            if(root==null||!GamePins.Large){Restore();return;}
            if(CanIcons)icons.Apply(root,pins,PinScaleMath.Factor(iconPercent));
            if(CanNames)names.Apply(root,pins,PinScaleMath.Factor(namePercent));
        }
        internal void Restore(){icons.Restore();names.Restore();}
        public void Dispose()=>Restore();
    }
}
