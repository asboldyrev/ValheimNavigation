using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
namespace ValheimNavigation
{
    internal static class GamePins
    {
        private static readonly FieldInfo Pins=AccessTools.Field(typeof(Minimap),"m_pins");
        private static readonly MethodInfo ScreenPoint=AccessTools.Method(typeof(Minimap),"ScreenToWorldPoint",new[]{typeof(Vector3)});
        private static readonly MethodInfo WorldUid=AccessTools.Method(typeof(ZNet),"GetWorldUID",Type.EmptyTypes);
        private static readonly FieldInfo ProfileFile=AccessTools.Field(typeof(PlayerProfile),"m_filename");
        private static readonly MethodInfo ProfileId=AccessTools.Method(typeof(PlayerProfile),"GetPlayerID",Type.EmptyTypes);
        private static readonly PropertyInfo Radius=AccessTools.Property(typeof(Minimap),"PinInteractRadius");
        internal static bool Available=>Pins!=null;
        internal static bool Large=>Minimap.instance!=null&&Minimap.instance.m_mode==Minimap.MapMode.Large;
        internal static List<Minimap.PinData> ReadAll()
        {
            var list=Minimap.instance!=null?Pins?.GetValue(Minimap.instance) as List<Minimap.PinData>:null;
            return list==null?new List<Minimap.PinData>():list.Where(p=>p!=null).ToList();
        }
        internal static List<Minimap.PinData> ReadSaved()=>ReadAll().Where(p=>p.m_save).ToList();
        internal static string Key(Minimap.PinData p)=>NavigationMath.PinKey(p.m_pos.x,p.m_pos.z,(int)p.m_type,p.m_name);
        internal static string Name(Minimap.PinData p)
        {
            if(string.IsNullOrWhiteSpace(p.m_name))return NavigationPlugin.L("Unnamed pin","Без названия","Unbenannte Markierung");
            return Localization.instance!=null?Localization.instance.Localize(p.m_name):p.m_name;
        }
        internal static string Scope()
        {
            if(Player.m_localPlayer==null||ZNet.instance==null||Game.instance==null)return null;
            var profile=Game.instance.GetPlayerProfile();if(profile==null)return null;
            var uid=WorldUid?.Invoke(ZNet.instance,null);
            // Do not share tracking state across worlds with the same display name.
            if(uid==null||uid.ToString()=="0")return null;
            var file=ProfileFile?.GetValue(profile) as string;
            var id=ProfileId?.Invoke(profile,null);
            if(string.IsNullOrEmpty(file)&&id==null)return null;
            return uid+"\n"+file+"\n"+id;
        }
        // Hit-test actual rendered large-map pin geometry (including icon scaling).
        // A hidden, uninstantiated, temporary or off-map pin never wins a click.
        internal static bool VisibleMapPin(Minimap.PinData pin,Transform root)
        {
            if(pin==null||!pin.m_save||root==null)return false;
            var rect=MapPinScale.IconRect(pin);
            return rect!=null&&rect.gameObject.activeInHierarchy&&rect.IsChildOf(root)&&rect.rect.width>0&&rect.rect.height>0;
        }
        internal static Minimap.PinData VisibleUnderCursor(IEnumerable<Minimap.PinData> pins,Transform root)
        {
            if(!Large||root==null||!MapBridge.TryRect(out var mapRect)||!mapRect.Contains(Input.mousePosition))return null;
            Vector2 mouse=Input.mousePosition;
            Minimap.PinData best=null;float nearest=float.PositiveInfinity;
            foreach(var pin in pins)
            {
                if(!VisibleMapPin(pin,root))continue;
                var rect=MapPinScale.IconRect(pin);
                if(!RectTransformUtility.RectangleContainsScreenPoint(rect,mouse))continue;
                var center=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
                float distance=(center-mouse).sqrMagnitude;
                if(distance<nearest){nearest=distance;best=pin;}
            }
            return best;
        }
        internal static Minimap.PinData UnderCursor(IEnumerable<Minimap.PinData> pins)
        {
            if(!Large||ScreenPoint==null||Radius==null)return null;
            var map=Minimap.instance;
            var point=(Vector3)ScreenPoint.Invoke(map,new object[]{(Vector3)Input.mousePosition});
            float limit=Convert.ToSingle(Radius.GetValue(map,null));
            Minimap.PinData best=null;double closest=limit;
            foreach(var p in pins)
            {
                double d=NavigationMath.Distance(p.m_pos.x-point.x,p.m_pos.z-point.z);
                if(d<closest){closest=d;best=p;}
            }
            return best;
        }
    }
}
