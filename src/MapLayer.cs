using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore.UI;

namespace ValheimNavigation
{
    // One scoped layer for the native large map, including its original pins.
    // Do not move the map transform or change the global HUD canvas.
    internal sealed class MapLayer:IDisposable
    {
        internal const int NativeOrder=UiLayers.Window+1;
        internal const int ControlsOrder=UiLayers.Window+2;
        private static readonly System.Reflection.FieldInfo LargeRoot=AccessTools.Field(typeof(Minimap),"m_largeRoot");
        private static readonly System.Reflection.FieldInfo MapImage=AccessTools.Field(typeof(Minimap),"m_mapImageLarge");
        private sealed class State
        {
            internal Canvas Canvas;
            internal bool Override;
            internal int Layer,Order;
        }
        private readonly List<State> states=new List<State>();
        private Transform root;
        internal Transform Root=>root;
        private Canvas native;
        private GraphicRaycaster raycaster;
        private bool raycasterWasEnabled,raycasterCaptured,createdCanvas;
        private static Transform TransformOf(object value)=>value is GameObject go?go.transform:value is Component c?c.transform:null;
        private static int TopLayer()
        {
            var layers=SortingLayer.layers;
            if(layers.Length==0)return 0;
            var top=layers[0];
            foreach(var l in layers)if(l.value>top.value)top=l;
            return top.id;
        }
        private void Capture(Canvas c)
        {
            states.Add(new State{Canvas=c,Override=c.overrideSorting,Layer=c.sortingLayerID,Order=c.sortingOrder});
        }
        internal bool Apply(Minimap map)
        {
            var candidate=map==null?null:TransformOf(LargeRoot?.GetValue(map));
            if(root!=candidate)Restore();
            if(candidate==null||!candidate.gameObject.activeInHierarchy)return false;
            if(native!=null)
            {
                if(states.Exists(s=>s.Canvas==null)){Restore();return false;}
                Enforce();return true;
            }
            var image=MapImage?.GetValue(map) as RawImage;
            var parent=candidate.GetComponentInParent<Canvas>();
            if(image==null||!image.transform.IsChildOf(candidate)||parent==null||
                parent.rootCanvas.renderMode!=RenderMode.ScreenSpaceOverlay)return false;
            root=candidate;
            native=root.GetComponent<Canvas>();
            createdCanvas=native==null;
            if(native==null)
            {
                // Leave a neutral inheriting nested canvas on restore; never
                // Destroy/re-add it during a rapid close/open in the same frame.
                native=root.gameObject.AddComponent<Canvas>();
                native.overrideSorting=false;
            }
            Capture(native);
            // Existing independently sorted descendants must travel with the
            // map as well. Inheriting descendants already follow native.
            foreach(var c in root.GetComponentsInChildren<Canvas>(true))
                if(c!=native&&c.overrideSorting)Capture(c);
            raycaster=root.GetComponent<GraphicRaycaster>();
            if(raycaster==null)
            {
                raycaster=root.gameObject.AddComponent<GraphicRaycaster>();
                raycaster.enabled=false;
                var source=root.parent==null?null:root.parent.GetComponentInParent<GraphicRaycaster>();
                if(source!=null){raycaster.ignoreReversedGraphics=source.ignoreReversedGraphics;raycaster.blockingObjects=source.blockingObjects;raycaster.blockingMask=source.blockingMask;}
            }
            raycasterWasEnabled=raycaster.enabled;raycasterCaptured=true;
            Enforce();return true;
        }
        private void Enforce()
        {
            int layer=TopLayer();
            foreach(var s in states)
            {
                if(s.Canvas==null)continue;
                s.Canvas.overrideSorting=true;s.Canvas.sortingLayerID=layer;s.Canvas.sortingOrder=NativeOrder;
            }
            if(raycaster!=null)raycaster.enabled=true;
        }
        internal void Restore()
        {
            for(int i=states.Count-1;i>=0;i--)
            {
                var s=states[i];if(s.Canvas==null)continue;
                s.Canvas.sortingLayerID=s.Layer;s.Canvas.sortingOrder=s.Order;s.Canvas.overrideSorting=s.Override;
            }
            if(raycasterCaptured&&raycaster!=null)raycaster.enabled=raycasterWasEnabled;
            // Keep the new raycaster enabled for a newly added inheriting
            // canvas: graphics registered to it still need vanilla clicks.
            if(raycasterCaptured&&raycaster!=null&&createdCanvas)
                raycaster.enabled=true;
            states.Clear();root=null;native=null;raycaster=null;raycasterCaptured=false;createdCanvas=false;
        }
        public void Dispose()=>Restore();
    }
}
