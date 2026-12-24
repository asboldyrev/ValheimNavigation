using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimNavigation
{
    // Hide only the game's map controls, never its map image, input surface,
    // pins, fog or roots. CanvasGroup preserves live vanilla UI state/events.
    internal sealed class VanillaMapChrome:IDisposable
    {
        private sealed class State
        {
            internal CanvasGroup Group;
            internal bool Added,Blocks,Interactable;
            internal float Alpha;
        }
        private readonly Dictionary<GameObject,State> hidden=new Dictionary<GameObject,State>();
        private Minimap map;
        private bool prepared;
        internal Toggle Public { get; private set; }
        internal Toggle Shared { get; private set; }
        private static object Read(Minimap m,string name)=>AccessTools.Field(typeof(Minimap),name)?.GetValue(m);
        private static GameObject Go(object value)=>value is GameObject go?go:value is Component c?c.gameObject:null;
        private static Transform Root(Minimap m)=>Go(Read(m,"m_largeRoot"))?.transform;
        private static Transform Named(Minimap m,string name)
        {
            var root=Root(m);
            return root==null?null:root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
        }
        private static Toggle PublicToggle(Minimap m)=>Read(m,"m_publicPosition") as Toggle??Named(m,"PublicPanel")?.GetComponentInChildren<Toggle>(true);
        private static Toggle SharedToggle(Minimap m)=>Read(m,"m_sharedMapToggle") as Toggle??Named(m,"SharedPanel")?.GetComponentInChildren<Toggle>(true);
        internal bool Apply(Minimap m)
        {
            if(map!=m){Restore();map=m;}
            if(prepared)
            {
                if(Public==null||Shared==null||hidden.Values.Any(s=>s.Group==null)){Restore();return false;}
                foreach(var state in hidden.Values)
                {state.Group.alpha=0;state.Group.blocksRaycasts=false;state.Group.interactable=false;}
                return true;
            }
            if(m==null||Root(m)==null)return false;
            Public=PublicToggle(m);Shared=SharedToggle(m);
            if(Public==null||Shared==null)return false;
            var image=Go(Read(m,"m_mapImageLarge"));
            if(image==null)return false;
            var candidates=new List<GameObject>();
            foreach(string name in new[]{"IconPanel","IconPanel2","KeyHints","SharedPanel","PublicPanel"})
            {
                var t=Named(m,name);if(t!=null)candidates.Add(t.gameObject);
            }
            // Require known replacement targets rather than obscure an
            // unfamiliar map hierarchy and leave the player without controls.
            if(Named(m,"IconPanel")==null||Named(m,"PublicPanel")==null||Named(m,"SharedPanel")==null)return false;
            if(Read(m,"m_hints") is IEnumerable hints)foreach(var hint in hints){var go=Go(hint);if(go!=null)candidates.Add(go);}
            var biome=Go(Read(m,"m_biomeNameLarge"));if(biome!=null)candidates.Add(biome);
            foreach(var go in candidates.Distinct())
            {
                if(go==null||go==image||image.transform.IsChildOf(go.transform)||!go.transform.IsChildOf(Root(m)))continue;
                if(!hidden.TryGetValue(go,out var state))
                {
                    var g=go.GetComponent<CanvasGroup>();bool added=g==null;
                    if(added)g=go.AddComponent<CanvasGroup>();
                    state=new State{Group=g,Added=added,Alpha=g.alpha,Blocks=g.blocksRaycasts,Interactable=g.interactable};hidden.Add(go,state);
                }
                if(state.Group!=null){state.Group.alpha=0;state.Group.blocksRaycasts=false;state.Group.interactable=false;}
            }
            prepared=hidden.Count>0;
            return prepared;
        }
        internal void Restore()
        {
            foreach(var state in hidden.Values)
            {
                if(state.Group==null)continue;
                state.Group.alpha=state.Alpha;state.Group.blocksRaycasts=state.Blocks;state.Group.interactable=state.Interactable;
                // Keep added groups neutral to avoid deferred-destroy races on
                // immediate re-open. They are destroyed with the game UI.
            }
            hidden.Clear();map=null;prepared=false;Public=null;Shared=null;
        }
        public void Dispose()=>Restore();
    }
}
