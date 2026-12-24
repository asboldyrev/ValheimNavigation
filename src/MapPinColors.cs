using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimNavigation
{
    internal static class PinColors
    {
        internal static Color Tint(int id)
        {
            if(id==0||!PinPalette.Valid(id))return Color.white;
            int rgb=PinPalette.Rgb(id);
            return new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        }
    }

    // Only the active large-map presentation is touched. Preserve native alpha,
    // check marks and all PinData fields. Restore only RGB still owned by us.
    internal sealed class MapPinColors:IDisposable
    {
        private static readonly System.Reflection.FieldInfo Icon=AccessTools.Field(typeof(Minimap.PinData),"m_iconElement");
        private sealed class State {internal Color Original,Last;}
        private readonly Dictionary<Graphic,State> states=new Dictionary<Graphic,State>();
        private readonly HashSet<Graphic> seen=new HashSet<Graphic>();
        private readonly List<Graphic> stale=new List<Graphic>();
        private readonly Action<string> warn;
        private int reports;
        internal MapPinColors(Action<string> warn){this.warn=warn;}
        private static bool SameRgb(Color a,Color b)=>a.r==b.r&&a.g==b.g&&a.b==b.b;
        private void Report(Exception e){if(reports++<3)warn("Map pin color: "+e);}
        private void Paint(Graphic graphic,Transform root,Color tint)
        {
            if(graphic==null||root==null||!graphic.gameObject.activeInHierarchy||!graphic.transform.IsChildOf(root)||!seen.Add(graphic))return;
            Color current=graphic.color;
            if(!states.TryGetValue(graphic,out var s)){s=new State{Original=current,Last=current};states.Add(graphic,s);}
            else if(!SameRgb(current,s.Last))s.Original=current;
            tint.a=current.a;
            if(!current.Equals(tint))graphic.color=tint;
            s.Last=tint;
        }
        private void RestoreOne(Graphic graphic,State state)
        {
            if(graphic==null)return;
            try
            {
                var current=graphic.color;
                if(!SameRgb(current,state.Last))return;
                var original=state.Original;original.a=current.a;
                if(!current.Equals(original))graphic.color=original;
            }
            catch(Exception e){Report(e);}
        }
        internal void Apply(Transform root,List<Minimap.PinData> pins,PinColorStore store)
        {
            if(root==null||!GamePins.Large||!store.Any){if(states.Count!=0)Restore();return;}
            seen.Clear();
            foreach(var pin in pins)
            {
                if(pin==null||!MapBridge.OwnEditable(pin))continue;
                int id=store.Get(GamePins.Key(pin));if(id==0)continue;
                Color tint=PinColors.Tint(id);
                try{Paint(Icon?.GetValue(pin) as Image,root,tint);}
                catch(Exception e){Report(e);}
                try
                {
                    var r=MapPinScale.NameRect(pin);
                    if(r!=null)Paint(r.GetComponent<TMP_Text>(),root,tint);
                }
                catch(Exception e){Report(e);}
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
            states.Clear();seen.Clear();stale.Clear();
        }
        public void Dispose()=>Restore();
    }
}
