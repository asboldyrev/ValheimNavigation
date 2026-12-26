using System;
using HarmonyLib;
using UnityEngine;

namespace ValheimNavigation
{
    internal sealed class MapHooks:IDisposable
    {
        private readonly Harmony harmony=new Harmony("asboldyrev.valheim.navigation.map");
        internal static WorldMapView View;
        private static bool nameHookInstalled;
        internal MapHooks(WorldMapView view,Action<string> warn)
        {
            View=view;nameHookInstalled=false;
            try
            {
                var method=AccessTools.Method(typeof(Minimap),"ShowPinNameInput",new[]{typeof(Vector3)});
                if(method!=null)
                {
                    harmony.Patch(method,prefix:new HarmonyMethod(typeof(MapHooks),nameof(NamePrefix)));
                    nameHookInstalled=true;
                }
                else warn("Native pin name entry hook missing; using double-click fallback.");
            }
            catch(Exception e){warn("Native pin name entry hook: "+e.Message);}
            foreach(string name in new[]{"OnMapLeftClick","OnMapRightClick","OnMapMiddleClick","OnMapDblClick","InTextInput"})
            {
                try
                {
                    var method=AccessTools.Method(typeof(Minimap),name);
                    if(method==null){warn("Optional map hook missing: "+name);continue;}
                    if(name=="InTextInput")harmony.Patch(method,postfix:new HarmonyMethod(typeof(MapHooks),nameof(TextPostfix)));
                    else harmony.Patch(method,prefix:new HarmonyMethod(typeof(MapHooks),name=="OnMapDblClick"?nameof(DoublePrefix):name=="OnMapLeftClick"?nameof(LeftPrefix):nameof(ClickPrefix)));
                }
                catch(Exception e){warn("Optional map hook "+name+": "+e.Message);}
            }
            // Reapply before pin drawing where the current game exposes this
            // hook. LateUpdate also reconciles the native filter array.
            try
            {
                var update=AccessTools.Method(typeof(Minimap),"UpdatePins");
                if(update!=null)harmony.Patch(update,prefix:new HarmonyMethod(typeof(MapHooks),nameof(PinsPrefix)));
            }
            catch(Exception e){warn("Optional pin filter hook: "+e.Message);}
            try
            {
                var update=AccessTools.Method(typeof(Hud),"UpdateCrosshair");
                if(update!=null)
                {
                    var postfix=new HarmonyMethod(typeof(MapHooks),nameof(CrosshairPostfix)){priority=Priority.Last};
                    harmony.Patch(update,postfix:postfix);
                }
                else warn("Optional crosshair hook missing; using LateUpdate suppression.");
            }
            catch(Exception e){warn("Optional crosshair hook: "+e.Message);}
        }
        private static void PinsPrefix()=>View?.ReapplyFilters();
        private static void CrosshairPostfix(Hud __instance)=>View?.SuppressHud(__instance);
        private static bool ClickPrefix()=>View==null||!View.BlockPointer();
        private static bool LeftPrefix()=>View==null||!View.BlockLeftPointer();
        private static bool DoublePrefix()
        {
            if(View==null)return true;
            if(View.BlockLeftPointer())return false;
            // Let the game decide whether the click actually creates a pin;
            // intercept at the native creation entry point before AddPin.
            return nameHookInstalled||!View.BeginAtCursor();
        }
        private static bool NamePrefix(Vector3 __0)
        {
            if(View==null)return true;
            if(View.BlockLeftPointer())return false;
            return !View.BeginAtPosition(__0);
        }
        private static void TextPostfix(ref bool __result){if(View!=null&&View.TextFocused)__result=true;}
        public void Dispose(){View=null;nameHookInstalled=false;harmony.UnpatchSelf();}
    }
}
