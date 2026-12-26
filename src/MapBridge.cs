using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimNavigation
{
    // All map-version-sensitive access is confined to this adapter.
    internal static class MapBridge
    {
        private static readonly FieldInfo MapImage=AccessTools.Field(typeof(Minimap),"m_mapImageLarge");
        private static readonly FieldInfo SmallMapImage=AccessTools.Field(typeof(Minimap),"m_mapImageSmall");
        private static readonly FieldInfo SmallBiomeName=AccessTools.Field(typeof(Minimap),"m_biomeNameSmall");
        private static readonly MethodInfo WorldToMapPoint=AccessTools.Method(typeof(Minimap),"WorldToMapPoint",new[]{typeof(Vector3),typeof(float).MakeByRefType(),typeof(float).MakeByRefType()});
        private static readonly FieldInfo Filters=AccessTools.Field(typeof(Minimap),"m_visibleIconTypes");
        private static readonly FieldInfo Selected=AccessTools.Field(typeof(Minimap),"m_selectedType");
        private static readonly FieldInfo Offset=AccessTools.Field(typeof(Minimap),"m_mapOffset");
        private static readonly FieldInfo Zoom=AccessTools.Field(typeof(Minimap),"m_largeZoom");
        private static readonly FieldInfo Dirty=AccessTools.Field(typeof(Minimap),"m_pinUpdateRequired");
        private static readonly MethodInfo ScreenPoint=AccessTools.Method(typeof(Minimap),"ScreenToWorldPoint",new[]{typeof(Vector3)});
        private static readonly MethodInfo Filter=AccessTools.Method(typeof(Minimap),"ToggleIconFilter",new[]{typeof(Minimap.PinType)});
        private static readonly MethodInfo SpriteFor=AccessTools.Method(typeof(Minimap),"GetSprite",new[]{typeof(Minimap.PinType)});
        internal static readonly Minimap.PinType[] Standard={Minimap.PinType.Icon0,Minimap.PinType.Icon1,Minimap.PinType.Icon2,Minimap.PinType.Icon3,Minimap.PinType.Icon4};
        internal static bool IsStandard(Minimap.PinType type)=>Array.IndexOf(Standard,type)>=0;
        internal static Minimap.PinType SelectedType=>Selected?.GetValue(Minimap.instance) is Minimap.PinType type?type:Minimap.PinType.Icon3;
        internal static bool CanCenter=>Offset!=null&&Offset.FieldType==typeof(Vector3);
        internal static bool CanZoom=>Zoom!=null&&Zoom.FieldType==typeof(float);
        internal static bool CanFilter=>Filters!=null&&Filters.FieldType==typeof(bool[]);
        internal static bool[] NativeFilters=>Minimap.instance==null?null:Filters?.GetValue(Minimap.instance) as bool[];
        internal static void ApplyFilters(MapFilterState state)
        {
            if(!GamePins.Large||!CanFilter)return;
            if(state.Apply(NativeFilters)&&Dirty!=null&&Dirty.FieldType==typeof(bool))
                Dirty.SetValue(Minimap.instance,true);
        }
        internal static bool CanEdit=>SpriteFor!=null;
        internal static bool SmallMapAvailable=>SmallMapImage!=null&&WorldToMapPoint!=null&&WorldToMapPoint.ReturnType==typeof(void);
        internal static bool TrySmallMapImage(out RawImage image)
        {
            image=null;var map=Minimap.instance;
            if(map==null||map.m_mode!=Minimap.MapMode.Small||!SmallMapAvailable)return false;
            image=SmallMapImage.GetValue(map) as RawImage;
            return image!=null&&image.isActiveAndEnabled&&image.rectTransform.rect.width>2&&image.rectTransform.rect.height>2;
        }
        private static bool ScreenBounds(Graphic graphic,out Rect rect)
        {
            rect=default;
            if(graphic==null||!graphic.isActiveAndEnabled||graphic.canvas==null||!graphic.canvas.isActiveAndEnabled)return false;
            var camera=graphic.canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:graphic.canvas.worldCamera;
            var corners=new Vector3[4];graphic.rectTransform.GetWorldCorners(corners);
            float minX=float.PositiveInfinity,maxX=float.NegativeInfinity,minY=float.PositiveInfinity,maxY=float.NegativeInfinity;
            foreach(var corner in corners)
            {
                var p=RectTransformUtility.WorldToScreenPoint(camera,corner);
                minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);minY=Mathf.Min(minY,p.y);maxY=Mathf.Max(maxY,p.y);
            }
            rect=Rect.MinMaxRect(Mathf.Max(0,minX),Mathf.Max(0,minY),Mathf.Min(Screen.width,maxX),Mathf.Min(Screen.height,maxY));
            return rect.width>2&&rect.height>2;
        }
        internal static bool TrySmallMapLegendBounds(RawImage image,out Rect bounds,out float bottom)
        {
            bottom=0;
            if(!ScreenBounds(image,out bounds))return false;
            bottom=bounds.yMin;
            // Do not cover the native biome name if it is placed directly below the map.
            var biome=SmallBiomeName?.GetValue(Minimap.instance) as TMP_Text;
            if(ScreenBounds(biome,out var label)&&label.xMax>bounds.xMin&&label.xMin<bounds.xMax&&
                label.yMin<bottom&&label.yMax>=bottom-bounds.height*.25f)
                bottom=label.yMin;
            return true;
        }
        internal static bool TryWorldMapUV(Vector3 point,out Vector2 uv)
        {
            uv=default;var map=Minimap.instance;
            if(map==null||!SmallMapAvailable)return false;
            var args=new object[]{point,0f,0f};WorldToMapPoint.Invoke(map,args);
            if(!(args[1] is float x)||!(args[2] is float y)||float.IsNaN(x)||float.IsNaN(y)||float.IsInfinity(x)||float.IsInfinity(y))return false;
            uv=new Vector2(x,y);return true;
        }
        internal static bool TryRect(out Rect rect)
        {
            rect=default;
            if(!GamePins.Large||!(MapImage?.GetValue(Minimap.instance) is RawImage image)||!image.isActiveAndEnabled)return false;
            var canvas=image.canvas;
            var camera=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            var corners=new Vector3[4];image.rectTransform.GetWorldCorners(corners);
            var a=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);
            var b=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
            rect=Rect.MinMaxRect(Mathf.Max(0,a.x),Mathf.Max(0,a.y),Mathf.Min(Screen.width,b.x),Mathf.Min(Screen.height,b.y));
            return rect.width>200&&rect.height>200;
        }
        internal static bool TryCursor(out Vector3 world)=>TryPoint(Input.mousePosition,out world);
        internal static bool TryPoint(Vector3 screen,out Vector3 world)
        {
            world=default;
            if(!TryRect(out var r)||!r.Contains(screen))return false;
            return Project(screen,out world);
        }
        internal static bool Project(Vector3 screen,out Vector3 world)
        {
            world=default;
            if(!GamePins.Large||ScreenPoint==null)return false;
            if(!(ScreenPoint.Invoke(Minimap.instance,new object[]{screen}) is Vector3 v))return false;
            if(float.IsNaN(v.x)||float.IsNaN(v.z)||float.IsInfinity(v.x)||float.IsInfinity(v.z))return false;
            world=v;return true;
        }
        internal static bool Visible(Minimap.PinType type)
        {
            var f=Filters?.GetValue(Minimap.instance) as bool[];int i=(int)type;
            return f==null||i<0||i>=f.Length||f[i];
        }
        internal static void Toggle(Minimap.PinType type)
        {
            if(GamePins.Large&&CanFilter)Filter?.Invoke(Minimap.instance,new object[]{type});
        }
        internal static void Center(Vector3 point)
        {
            if(GamePins.Large&&CanCenter&&Player.m_localPlayer!=null)
                Offset.SetValue(Minimap.instance,point-Player.m_localPlayer.transform.position);
        }
        internal static void ChangeZoom(float multiplier)
        {
            if(!GamePins.Large||!CanZoom)return;
            float current=Convert.ToSingle(Zoom.GetValue(Minimap.instance));
            // Use the game's configured limits if present. No map reveal or texture edits.
            var min=AccessTools.Field(typeof(Minimap),"m_minZoom");
            var max=AccessTools.Field(typeof(Minimap),"m_maxZoom");
            float lo=min==null?.01f:Convert.ToSingle(min.GetValue(Minimap.instance));
            float hi=max==null?1f:Convert.ToSingle(max.GetValue(Minimap.instance));
            if(lo>0&&hi>lo)Zoom.SetValue(Minimap.instance,Mathf.Clamp(current*multiplier,lo,hi));
        }
        internal static void SelectType(Minimap.PinType type)
        {
            if(!GamePins.Large||!IsStandard(type))return;
            var method=AccessTools.Method(typeof(Minimap),"SelectIcon",new[]{typeof(Minimap.PinType)});
            if(method!=null)method.Invoke(Minimap.instance,new object[]{type});else Selected?.SetValue(Minimap.instance,type);
        }
        internal static string Biome()
        {
            var t=AccessTools.Field(typeof(Minimap),"m_biomeNameLarge")?.GetValue(Minimap.instance) as TMP_Text;
            return t==null||string.IsNullOrWhiteSpace(t.text)?"—":t.text;
        }
        internal static string Clock()
        {
            if(EnvMan.instance==null)return "—";
            try
            {
                var env=EnvMan.instance;
                var day=AccessTools.Method(typeof(EnvMan),"GetDay",Type.EmptyTypes)?.Invoke(env,null);
                var fraction=AccessTools.Method(typeof(EnvMan),"GetDayFraction",Type.EmptyTypes)?.Invoke(env,null);
                if(day==null||fraction==null)return "—";
                float value=Convert.ToSingle(fraction);
                int mins=Mathf.FloorToInt(Mathf.Repeat(value,1)*1440);
                return NavigationPlugin.L("Day","День","Tag")+" "+day+" · "+(mins/60).ToString("00")+":"+(mins%60).ToString("00");
            }catch{return "—";}
        }
        internal static string MapKey()
        {
            try
            {
                var m=AccessTools.Method(typeof(ZInput),"GetBoundKeyString",new[]{typeof(string)});
                var value=m?.Invoke(null,new object[]{"Map"}) as string;
                return string.IsNullOrWhiteSpace(value)?"M":value;
            }catch{return "M";}
        }
        internal static Sprite Icon(Minimap.PinType type)=>SpriteFor?.Invoke(Minimap.instance,new object[]{type}) as Sprite;
        internal static bool OwnEditable(Minimap.PinData pin)=>pin!=null&&pin.m_save&&pin.m_ownerID==0&&IsStandard(pin.m_type);
        internal static Minimap.PinData Create(Vector3 pos,Minimap.PinType type,string name,bool done)
        {
            if(!GamePins.Large||!IsStandard(type))return null;
            return Minimap.instance.AddPin(pos,type,name,true,done);
        }
        internal static bool Edit(Minimap.PinData pin,Minimap.PinType type,string name,bool done)
        {
            if(!GamePins.Large||!CanEdit||!OwnEditable(pin)||!IsStandard(type)||!GamePins.ReadSaved().Contains(pin))return false;
            var sprite=Icon(type);if(sprite==null)return false;
            pin.m_name=name;pin.m_type=type;pin.m_icon=sprite;pin.m_checked=done;
            var icon=AccessTools.Field(typeof(Minimap.PinData),"m_iconElement")?.GetValue(pin) as Image;
            if(icon!=null)icon.sprite=sprite;
            var checkedGo=AccessTools.Field(typeof(Minimap.PinData),"m_checkedElement")?.GetValue(pin) as GameObject;
            if(checkedGo!=null)checkedGo.SetActive(done);
            var data=AccessTools.Field(typeof(Minimap.PinData),"m_NamePinData")?.GetValue(pin);
            if(data!=null)
            {
                var text=(AccessTools.Property(data.GetType(),"PinNameText")?.GetValue(data,null)??AccessTools.Field(data.GetType(),"PinNameText")?.GetValue(data)) as TMP_Text;
                if(text!=null)text.text=GamePins.Name(pin);
            }
            Dirty?.SetValue(Minimap.instance,true);
            return true;
        }
    }
}
