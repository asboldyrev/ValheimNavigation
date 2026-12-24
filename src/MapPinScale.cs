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
        private static readonly Func<Vector2,float,Vector2> MultiplySize=(v,s)=>v*s;
        private static readonly Func<Vector3,float,Vector3> MultiplyText=(v,s)=>new Vector3(v.x*s,v.y*s,v.z);
        private readonly Dictionary<RectTransform,ScaleBaseline<Vector2>> icons=new Dictionary<RectTransform,ScaleBaseline<Vector2>>();
        private readonly Dictionary<RectTransform,ScaleBaseline<Vector3>> names=new Dictionary<RectTransform,ScaleBaseline<Vector3>>();
        private readonly HashSet<RectTransform> seenIcons=new HashSet<RectTransform>(),seenNames=new HashSet<RectTransform>();
        private readonly List<RectTransform> stale=new List<RectTransform>();
        private readonly Action<string> warn;
        private bool failed;
        internal MapPinScale(Action<string> warn){this.warn=warn;}
        internal bool CanIcons=>!failed&&IconRoot!=null;
        internal bool CanNames=>!failed&&NameData!=null;
        private static RectTransform NameRect(Minimap.PinData pin)
        {
            var data=NameData?.GetValue(pin);if(data==null)return null;
            var type=data.GetType();
            if(!NameMembers.TryGetValue(type,out var member))
            {
                member=(MemberInfo)AccessTools.Property(type,"PinNameText")??AccessTools.Field(type,"PinNameText");
                NameMembers[type]=member;
            }
            var value=member is PropertyInfo property?property.GetValue(data,null):
                member is FieldInfo field?field.GetValue(data):null;
            return (value as TMP_Text)?.rectTransform;
        }
        private static bool OnMap(RectTransform rect,Transform root)
            =>rect!=null&&root!=null&&rect.gameObject.activeInHierarchy&&rect.IsChildOf(root);
        internal void Apply(Transform root,List<Minimap.PinData> pins,int iconPercent,int namePercent)
        {
            if(failed||root==null||!GamePins.Large){Restore();return;}
            float iconFactor=PinScaleMath.Factor(iconPercent),nameFactor=PinScaleMath.Factor(namePercent);
            if(iconFactor==1f&&nameFactor==1f){if(icons.Count+names.Count>0)Restore();return;}
            try
            {
                seenIcons.Clear();seenNames.Clear();
                foreach(var pin in pins)
                {
                    if(pin==null)continue;
                    if(CanIcons&&iconFactor!=1f)
                    {
                        var rect=IconRoot.GetValue(pin) as RectTransform;
                        if(OnMap(rect,root)&&seenIcons.Add(rect))
                        {
                            if(!icons.TryGetValue(rect,out var state))
                                icons.Add(rect,state=new ScaleBaseline<Vector2>());
                            var size=state.Apply(rect.sizeDelta,iconFactor,MultiplySize);
                            if(!rect.sizeDelta.Equals(size))rect.sizeDelta=size;
                        }
                    }
                    if(CanNames&&nameFactor!=1f)
                    {
                        var rect=NameRect(pin);
                        if(OnMap(rect,root)&&seenNames.Add(rect))
                        {
                            if(!names.TryGetValue(rect,out var state))
                                names.Add(rect,state=new ScaleBaseline<Vector3>());
                            var scale=state.Apply(rect.localScale,nameFactor,MultiplyText);
                            if(!rect.localScale.Equals(scale))rect.localScale=scale;
                        }
                    }
                }
                // Restore disappearing/reparented/hidden pins and forget destroyed
                // objects. This also handles one slider returning to 100%.
                stale.Clear();
                foreach(var pair in icons)if(pair.Key==null||!seenIcons.Contains(pair.Key))
                {
                    if(pair.Key!=null){var value=pair.Value.Restore(pair.Key.sizeDelta);if(!pair.Key.sizeDelta.Equals(value))pair.Key.sizeDelta=value;}
                    stale.Add(pair.Key);
                }
                foreach(var key in stale)icons.Remove(key);
                stale.Clear();
                foreach(var pair in names)if(pair.Key==null||!seenNames.Contains(pair.Key))
                {
                    if(pair.Key!=null){var value=pair.Value.Restore(pair.Key.localScale);if(!pair.Key.localScale.Equals(value))pair.Key.localScale=value;}
                    stale.Add(pair.Key);
                }
                foreach(var key in stale)names.Remove(key);
            }
            catch(Exception e)
            {
                Restore();failed=true;warn("Map pin scaling disabled for this session: "+e.Message);
            }
        }
        internal void Restore()
        {
            foreach(var pair in icons)if(pair.Key!=null)
            {var value=pair.Value.Restore(pair.Key.sizeDelta);if(!pair.Key.sizeDelta.Equals(value))pair.Key.sizeDelta=value;}
            foreach(var pair in names)if(pair.Key!=null)
            {var value=pair.Value.Restore(pair.Key.localScale);if(!pair.Key.localScale.Equals(value))pair.Key.localScale=value;}
            icons.Clear();names.Clear();seenIcons.Clear();seenNames.Clear();stale.Clear();
        }
        public void Dispose()=>Restore();
    }
}
