using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using ValheimModCore;
namespace ValheimNavigation
{
    [BepInPlugin(Guid,"ValheimNavigation","1.2.4")]
    [BepInDependency(ModCore.Guid,ModCore.Version)]
    public sealed class NavigationPlugin:BaseUnityPlugin
    {
        internal const string Guid="asboldyrev.valheim.navigation";
        internal enum PinMode { Selected, All, None }
        internal ConfigEntry<bool> Show, Names, Distances, Degrees, Checked, Fade, CameraHeading, MapPicker;
        internal ConfigEntry<int> Scale, Width, Offset, Fov, Range, MarkerScale;
        internal ConfigEntry<bool> FarmPins;
        private FarmPinSource farmSource;
        internal FarmSectorSource FarmSectors { get; private set; }
        internal ConfigEntry<bool> LayerFarmSectors,LayerFishZones;
        internal ConfigEntry<int> LayerFishSpecies;
        internal FishZoneSource FishZones { get; private set; }
        internal LiveFishSource LiveFish { get; private set; }
        internal LiveMonsterSource LiveMonsters { get; private set; }
        internal ConfigEntry<int> MonsterSearchRadius;
        private FishZoneView fishZoneView;
        internal ConfigEntry<PinMode> Mode;
        private ModRegistration registration;
        private TrackingStore store;
        internal PinColorStore Colors { get; private set; }
        internal ObservedLayers Layers { get; private set; }
        internal ConfigEntry<bool> LayersEnabled,LayerAllObserved,LayerShowDepleted,LayerGroupByBiome,LayerShowOnMiniMap,LayerShowMiniMapLegend;
        internal ConfigEntry<bool>[] LayerKinds;
        internal ConfigEntry<int> LayerMarkerScale,LayerGroupRadius;
        private LayerObserver layerObserver;
        private MiniMapLayersView miniMapLayers;
        private string layerScope;
        internal LayerFilterMask LayerMask
        {
            get
            {
                LayerFilterMask mask=default;
                if(LayerKinds!=null)for(int i=0;i<LayerKinds.Length;i++)if(LayerKinds[i].Value)mask|=LayerCatalog.Bit((LayerKind)i);
                return mask;
            }
        }
        internal bool LayerApiAvailable=>layerObserver!=null&&layerObserver.Available;
        internal bool LayerScopeCurrent=>!string.IsNullOrEmpty(layerScope)&&layerScope==GamePins.Scope();
        internal readonly TemporaryGoal<Vector3> Goal=new TemporaryGoal<Vector3>();
        private CompassView compass;
        private PinPicker picker;
        private WorldMapView worldMap;
        internal ConfigEntry<bool> EnhancedMap;
        internal ConfigEntry<int> MapScale,MapIconScale,MapNameScale;
        private List<Minimap.PinData> pins=new List<Minimap.PinData>();
        private float nextScan;
        private bool warned;
        internal static string L(string en,string ru,string de)=>ModCore.Translate(en,ru,de);
        private ConfigEntry<int> Int(string name,int value,int min,int max)=>Config.Bind("Compass",name,value,new ConfigDescription(name,new AcceptableValueRange<int>(min,max)));
        private void Awake()
        {
            if(Application.isBatchMode||!ModCore.Ready){enabled=false;return;}
            Show=Config.Bind("Compass","Visible",true);
            Names=Config.Bind("Compass","Show names",true);
            Distances=Config.Bind("Compass","Show distances",true);
            Degrees=Config.Bind("Compass","Show azimuth",false);
            Checked=Config.Bind("Compass","Show checked pins",false);
            Fade=Config.Bind("Compass","Fade distant pins",true);
            CameraHeading=Config.Bind("Compass","Camera heading",true);
            MapPicker=Config.Bind("Map","Show tracking panel",true);
            EnhancedMap=Config.Bind("Map","Enhanced interface",true,"Show Core map tools; turn off to restore the complete vanilla map.");
            MapScale=Config.Bind("Map","Relative scale",100,new ConfigDescription("Map controls scale relative to Core",new AcceptableValueRange<int>(65,150)));
            MapIconScale=Config.Bind("Map","Pin icon scale",PinScaleMath.Default,new ConfigDescription("Large map icon size as percent of native size",new AcceptableValueRange<int>(PinScaleMath.Min,PinScaleMath.Max)));
            MapNameScale=Config.Bind("Map","Pin name scale",PinScaleMath.Default,new ConfigDescription("Large map pin name size as percent of native size",new AcceptableValueRange<int>(PinScaleMath.Min,PinScaleMath.Max)));
            FarmPins=Config.Bind("Map","Include FarmChunk pins",true,"Include last observed temporary farm pins from optional FarmChunkClient.");
            MarkerScale=Int("Marker scale",100,75,150);
            farmSource=new FarmPinSource(m=>Logger.LogWarning(m));
            FarmSectors=new FarmSectorSource(m=>Logger.LogWarning(m));
            LayerFarmSectors=Config.Bind("Layers","FarmChunk sectors",false,"Show server-reported FarmChunk sector outlines when fresh statistics are available.");
            LayerFishZones=Config.Bind("Layers","Fishing zones",false,"Show potential fish habitats on surveyed, explored water; no live fish tracking.");
            LayerFishSpecies=Config.Bind("Layers","Fishing species",0,new ConfigDescription("0: all surface fish; otherwise the native Fish prefab number.",new AcceptableValueRange<int>(0,64)));
            FishZones=new FishZoneSource(System.IO.Path.Combine(Paths.ConfigPath,"ValheimNavigation","fishzones"),m=>Logger.LogWarning(m));
            fishZoneView=new FishZoneView(m=>Logger.LogWarning(m));
            LiveFish=new LiveFishSource(m=>Logger.LogWarning(m));
            LiveMonsters=new LiveMonsterSource(m=>Logger.LogWarning(m));
            MonsterSearchRadius=Config.Bind("Layers","Monster search radius",LiveSearchRange.MonsterDefault,new ConfigDescription("Maximum range for already loaded monsters only; does not increase simulation distance or change fish range.",new AcceptableValueRange<int>(LiveSearchRange.MonsterMin,LiveSearchRange.MonsterMax)));
            Scale=Int("Relative scale",100,60,150);Width=Int("Width",620,360,900);
            Offset=Int("Top offset",16,0,350);Fov=Int("Angular span",120,60,180);Range=Int("Range metres",2000,100,10000);
            Mode=Config.Bind("Compass","Pin mode",PinMode.Selected);
            var toggle=Config.Bind("Keys","Toggle compass",new KeyboardShortcut(KeyCode.None));
            var track=Config.Bind("Keys","Track pin under cursor",new KeyboardShortcut(KeyCode.None));
            var clearGoal=Config.Bind("Keys","Clear temporary goal",new KeyboardShortcut(KeyCode.None));
            store=new TrackingStore(System.IO.Path.Combine(Paths.ConfigPath,"ValheimNavigation","tracking"),m=>Logger.LogWarning(m));
            Colors=new PinColorStore(System.IO.Path.Combine(Paths.ConfigPath,"ValheimNavigation","colors"),m=>Logger.LogWarning(m));
            LayersEnabled=Config.Bind("Layers","Enabled",false,"Collect and show locally observed resources.");
            LayerAllObserved=Config.Bind("Layers","Include unexplored",false,"Explicit opt-in: include observed objects behind map fog.");
            LayerShowDepleted=Config.Bind("Layers","Show depleted",false,"Show depleted or manually marked observed resources.");
            LayerShowOnMiniMap=Config.Bind("Layers","Show on minimap",false,"Show selected observed resource types on the small map as compact category-colored clusters.");
            LayerShowMiniMapLegend=Config.Bind("Layers","Show minimap legend",true,"Show the resource color key directly below the minimap while the resource overlay is enabled.");
            LayerGroupByBiome=Config.Bind("Layers","Group by biome",true,"Group resource switches by their usual biome instead of resource category.");
            LayerKinds=LayerCatalog.Definitions.Select(d=>Config.Bind("Layers",d.ConfigKey,LayerCatalog.DefaultVisible(d.Kind))).ToArray();
            LayerMarkerScale=Config.Bind("Layers","Marker scale",100,new ConfigDescription("Observed layer marker size",new AcceptableValueRange<int>(75,150)));
            LayerGroupRadius=Config.Bind("Layers","Grouping radius",48,new ConfigDescription("Same-kind group radius in map UI units",new AcceptableValueRange<int>(32,120)));
            Layers=new ObservedLayers(System.IO.Path.Combine(Paths.ConfigPath,"ValheimNavigation","layers"),m=>Logger.LogWarning(m));
            layerObserver=new LayerObserver(this,m=>Logger.LogWarning(m));
            miniMapLayers=new MiniMapLayersView(m=>Logger.LogWarning(m));
            compass=new CompassView(this);picker=new PinPicker(this,store);
            worldMap=new WorldMapView(this,store,m=>Logger.LogWarning(m));
            registration=ModCore.RegisterMod(Guid,"ValheimNavigation");
            var s=registration.AddSection(()=>L("Compass","Компас","Kompass"));
            s.AddToggle(Show,()=>L("Show compass","Показывать компас","Kompass anzeigen"));
            s.AddToggle(CameraHeading,()=>L("Follow camera direction","Следовать направлению камеры","Kamerarichtung folgen"));
            s.AddToggle(Degrees,()=>L("Show azimuth","Показывать азимут","Azimut anzeigen"));
            s.AddSlider(Scale,()=>L("Compass scale","Масштаб компаса","Kompassgröße"),60,150,v=>v+"%");
            s.AddSlider(Width,()=>L("Width","Ширина","Breite"),360,900,v=>v+" px");
            s.AddSlider(Offset,()=>L("Top offset","Отступ сверху","Oberer Abstand"),0,350,v=>v+" px");
            s.AddSlider(Fov,()=>L("Angular span","Угловой охват","Winkelbereich"),60,180,v=>v+"°");
            s.AddSlider(MarkerScale,()=>L("Compass marker scale","Размер меток компаса","Größe der Kompassmarkierungen"),75,150,v=>v+"%");
            s=registration.AddSection(()=>L("Compass targets","Цели компаса","Kompassziele"));
            s.AddChoice(Mode,()=>L("Compass target mode","Режим целей компаса","Kompasszielmodus"),new[]{PinMode.Selected,PinMode.All,PinMode.None},v=>v==PinMode.Selected?L("Selected","Выбранные","Ausgewählte"):v==PinMode.All?L("All available pins","Все доступные","Alle verfügbaren"):L("None","Без меток","Keine"));
            s.AddToggle(Names,()=>L("Show target names","Названия целей","Zielnamen anzeigen"));
            s.AddToggle(Distances,()=>L("Show target distances","Расстояния до целей","Zielentfernungen anzeigen"));
            s.AddToggle(Checked,()=>L("Show crossed-out pins","Показывать зачёркнутые метки","Abgehakte Markierungen"));
            s.AddToggle(Fade,()=>L("Fade distant pins","Затухание дальних меток","Entfernte Markierungen verblassen"));
            s.AddSlider(Range,()=>L("Maximum target distance","Максимальная дальность целей","Maximale Zielentfernung"),100,10000,v=>v+" m");
            s=registration.AddSection(()=>L("World map","Карта мира","Weltkarte"));
            s.AddToggle(EnhancedMap,()=>L("Enhanced map interface","Новый интерфейс карты","Erweiterte Kartenoberfläche"));
            s.AddSlider(MapScale,()=>L("Map controls scale","Масштаб интерфейса карты","Größe der Kartenbedienelemente"),65,150,v=>v+"%");
            s.AddSlider(MapIconScale,()=>L("Map pin icon size","Размер иконок карты","Größe der Kartensymbole"),PinScaleMath.Min,PinScaleMath.Max,v=>v+"%");
            s.AddSlider(MapNameScale,()=>L("Map pin name size","Размер названий меток карты","Größe der Kartenbeschriftungen"),PinScaleMath.Min,PinScaleMath.Max,v=>v+"%");
            s.AddToggle(MapPicker,()=>L("Map pin list","Список меток на карте","Markierungsliste auf Karte"));
            s.AddToggle(FarmPins,()=>L("Include farm pins in list and compass","Метки ферм в списке и компасе","Farmmarkierungen in Liste und Kompass"));
            s=registration.AddSection(()=>L("Observed map layers","Слои карты","Beobachtete Kartenebenen"));
            s.AddToggle(LayersEnabled,()=>L("Collect and show resources","Собирать и показывать ресурсы","Ressourcen erfassen und anzeigen"));
            s.AddToggle(LayerFishZones,()=>L("Fishing zones","Зоны рыбалки","Angelgebiete"));
            s.AddToggle(LayerShowOnMiniMap,()=>L("Show selected resources on minimap","Показывать ресурсы на миникарте","Ausgewählte Ressourcen auf Minikarte anzeigen"));
            s.AddToggle(LayerShowMiniMapLegend,()=>L("Show minimap marker legend","Показывать легенду миникарты","Legende der Minikarte anzeigen"));
            s.AddToggle(LayerAllObserved,()=>L("Include loaded objects behind fog","Объекты за туманом войны","Geladene Objekte hinter Nebel"));
            s.AddSlider(LayerMarkerScale,()=>L("Layer marker size","Размер обозначений слоёв","Größe der Ebenensymbole"),75,150,v=>v+"%");
            s.AddSlider(MonsterSearchRadius,()=>L("Monster detection radius","Радиус обнаружения монстров","Monstererkennungsradius"),LiveSearchRange.MonsterMin,LiveSearchRange.MonsterMax,v=>v+" m");
            s.AddSlider(LayerGroupRadius,()=>L("Layer grouping radius","Радиус объединения слоёв","Gruppierungsradius"),32,120,v=>v+"");
            s=registration.AddSection(()=>L("Hotkeys","Горячие клавиши","Tastenkürzel"));
            s.AddHotkey("compass",toggle,()=>L("Toggle compass","Переключить компас","Kompass umschalten"),()=>Show.Value=!Show.Value);
            s.AddHotkey("track",track,()=>L("Track pin under map cursor","Отслеживать метку под курсором карты","Markierung unter Kartenzeiger verfolgen"),TrackCursor);
            s.AddHotkey("clearGoal",clearGoal,()=>L("Clear temporary goal","Убрать временную цель","Temporäres Ziel löschen"),()=>{Goal.Clear();worldMap?.CancelGoalPick();});
            Logger.LogInfo("ValheimNavigation 1.2.4 initialized. Saved pin reader: "+GamePins.Available);
        }
        private void TrackCursor()
        {
            if(!GamePins.Large||!store.Ready)return;
            try
            {
                var pin=GamePins.UnderCursor(ReadPins());
                if(pin!=null){store.Toggle(GamePins.Key(pin));picker.Invalidate();worldMap?.Invalidate();}
            }
            catch(Exception e){Logger.LogWarning("Cursor tracking unavailable: "+e.Message);}
        }
        private List<Minimap.PinData> ReadPins()
        {
            var result=GamePins.ReadSaved();
            farmSource.Refresh(FarmPins.Value);
            result.AddRange(farmSource.Pins);
            return result;
        }
        private void LateUpdate()
        {
            if(compass==null)return;
            try
            {
                var player=Player.m_localPlayer;
                if(player==null||Minimap.instance==null)
                {
                    compass.Hide();picker.Hide();worldMap.Hide();miniMapLayers.Reset();fishZoneView.Reset();FishZones.Switch(null);LiveFish.Switch(null);LiveMonsters.Switch(null);worldMap.ResetFilters();store.Switch(null);Colors.Switch(null);Goal.Switch(null);Layers.Switch(null);layerScope=null;layerObserver.Reset();farmSource.Clear();FarmSectors.Clear();pins.Clear();nextScan=0;return;
                }
                if(Time.unscaledTime>=nextScan)
                {
                    nextScan=Time.unscaledTime+.4f;
                    var scope=GamePins.Scope();store.Switch(scope);Colors.Switch(scope);Goal.Switch(scope);if(layerScope!=scope){miniMapLayers.Reset();fishZoneView.Reset();FishZones.Switch(scope);LiveFish.Switch(scope);LiveMonsters.Switch(scope);layerScope=scope;Layers.Switch(scope);layerObserver.Reset();FarmSectors.Clear();}pins=ReadPins();
                    FarmSectors.Refresh(LayersEnabled.Value&&LayerFarmSectors.Value&&EnhancedMap.Value&&GamePins.Large);
                }
                if(!FarmPins.Value&&farmSource.Pins.Count>0){farmSource.Clear();pins=GamePins.ReadSaved();}
                layerObserver.Tick(Layers,player.transform.position,LayersEnabled.Value,LayerAllObserved.Value);
                bool scopedLayers=LayersEnabled.Value&&LayerScopeCurrent;
                var enabledMask=LayerMask;
                bool map=GamePins.Large;
                bool small=LayerShowOnMiniMap.Value&&Minimap.instance.m_mode==Minimap.MapMode.Small;
                LiveFish.Tick(player.transform.position,enabledMask,scopedLayers,(map&&EnhancedMap.Value&&!ModCore.SettingsOpen)||small,LayerAllObserved.Value);
                LiveMonsters.Tick(player.transform.position,enabledMask,scopedLayers,(map&&EnhancedMap.Value&&!ModCore.SettingsOpen)||small,LayerAllObserved.Value,MonsterSearchRadius.Value);
                bool fishEnabled=scopedLayers&&LayerFishZones.Value;
                FishZones.Tick(player.transform.position,fishEnabled);
                if(fishEnabled&&FishZones.Ready&&FishZones.Selection(LayerFishSpecies.Value)==0)LayerFishSpecies.Value=0;
                string fishLegend=fishEnabled&&FishZones.Ready?L("Fishing zones","Зоны рыбалки","Angelgebiete"):null;
                // The small map uses exactly the large-map resource filter mask,
                // fog and depleted rules. The compass and native pins are independent.
                if(LayerShowOnMiniMap.Value&&LayersEnabled.Value&&Minimap.instance.m_mode==Minimap.MapMode.Small&&LayerScopeCurrent)
                    miniMapLayers.Render(Layers,LiveFish.Snapshot,LiveMonsters.Snapshot,true,enabledMask,LayerAllObserved.Value,LayerShowDepleted.Value,LayerShowMiniMapLegend.Value,fishLegend);
                else miniMapLayers.Hide();
                bool largeRendered=false;
                if(map&&EnhancedMap.Value&&!ModCore.SettingsOpen)
                {
                    picker.Hide();
                    largeRendered=worldMap.Render(pins,player.transform.position);
                }
                else
                {
                    worldMap.Hide();
                    picker.Hide();
                }
                fishZoneView.Render(FishZones,LayerFishSpecies.Value,fishEnabled&&
                    (map?largeRendered:LayerShowOnMiniMap.Value&&Minimap.instance.m_mode==Minimap.MapMode.Small));
                if(!Show.Value||map){compass.Hide();return;}
                var forward=player.transform.forward;
                if(CameraHeading.Value&&GameCamera.instance!=null)forward=GameCamera.instance.transform.forward;
                var heading=NavigationMath.Bearing(forward.x,forward.z);
                compass.Render(player.transform.position,heading,pins.Where(p=>
                    Mode.Value!=PinMode.None&&(Mode.Value==PinMode.All||store.Contains(GamePins.Key(p)))&&(Checked.Value||!p.m_checked)));
            }
            catch(Exception e)
            {
                compass.Hide();picker.Hide();worldMap?.Hide();miniMapLayers?.Hide();fishZoneView?.Hide();
                if(!warned){warned=true;Logger.LogWarning("Navigation UI suspended for this frame: "+e);}
            }
        }
        private void OnDestroy(){store?.Flush();Colors?.Flush();layerObserver?.Dispose();miniMapLayers?.Dispose();fishZoneView?.Dispose();FishZones?.Dispose();LiveFish?.Dispose();Layers?.Flush();worldMap?.Dispose();picker?.Dispose();compass?.Dispose();registration?.Dispose();}
    }
}

