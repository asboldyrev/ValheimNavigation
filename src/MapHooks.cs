using System;
using HarmonyLib;

namespace ValheimNavigation
{
    internal sealed class MapHooks:IDisposable
    {
        private readonly Harmony harmony=new Harmony("asboldyrev.valheim.navigation.map");
        internal static WorldMapView View;
        internal MapHooks(WorldMapView view,Action<string> warn)
        {
            View=view;
            foreach(string name in new[]{"OnMapLeftClick","OnMapRightClick","OnMapMiddleClick","OnMapDblClick","InTextInput"})
            {
                try
                {
                    var method=AccessTools.Method(typeof(Minimap),name);
                    if(method==null){warn("Optional map hook missing: "+name);continue;}
                    if(name=="InTextInput")harmony.Patch(method,postfix:new HarmonyMethod(typeof(MapHooks),nameof(TextPostfix)));
                    else harmony.Patch(method,prefix:new HarmonyMethod(typeof(MapHooks),name=="OnMapDblClick"?nameof(DoublePrefix):nameof(ClickPrefix)));
                }
                catch(Exception e){warn("Optional map hook "+name+": "+e.Message);}
            }
        }
        private static bool ClickPrefix()=>View==null||!View.BlockPointer();
        private static bool DoublePrefix()
        {
            if(View==null)return true;
            if(View.BlockPointer())return false;
            return !View.BeginAtCursor();
        }
        private static void TextPostfix(ref bool __result){if(View!=null&&View.TextFocused)__result=true;}
        public void Dispose(){View=null;harmony.UnpatchSelf();}
    }
}
