using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimNavigation
{
    // Suppress only world aiming graphics, not the HUD root, mouse cursor,
    // map pins, or mod panels. Do not change native activeSelf or text.
    internal sealed class MapWorldHud:IDisposable
    {
        private static readonly FieldInfo[] Fields={
            AccessTools.Field(typeof(Hud),"m_crosshair"),
            AccessTools.Field(typeof(Hud),"m_crosshairBow"),
            AccessTools.Field(typeof(Hud),"m_hoverName"),
            AccessTools.Field(typeof(Hud),"m_pieceHealthRoot")
        };
        private sealed class State
        {
            internal CanvasGroup Group;
            internal float Alpha;
        }
        private readonly Dictionary<GameObject,State> hidden=new Dictionary<GameObject,State>();
        private Hud hud;
        private static GameObject ObjectOf(object value)=>value is GameObject go?go:value is Component c?c.gameObject:null;
        internal void Apply(Hud current)
        {
            if(hud!=current)Restore();
            if(current==null)return;
            hud=current;
            foreach(var field in Fields)
            {
                var go=ObjectOf(field?.GetValue(current));
                if(go==null)continue;
                if(!hidden.TryGetValue(go,out var state)||state.Group==null)
                {
                    var g=go.GetComponent<CanvasGroup>()??go.AddComponent<CanvasGroup>();
                    state=new State{Group=g,Alpha=g.alpha};hidden[go]=state;
                }
                state.Group.alpha=0;
            }
        }
        internal void Restore()
        {
            foreach(var state in hidden.Values)
                if(state.Group!=null)state.Group.alpha=state.Alpha;
            hidden.Clear();hud=null;
        }
        public void Dispose()=>Restore();
    }
}
