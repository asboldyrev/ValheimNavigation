using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore;
using ValheimModCore.UI;

namespace ValheimNavigation
{
    // Enhanced controls over the existing map. No map textures, fog, pin
    // serialization or network behavior are replaced.
    internal sealed class WorldMapView:IDisposable
    {
        private readonly NavigationPlugin config;
        private readonly TrackingStore store;
        private readonly Action<string> warn;
        private readonly MapHooks hooks;
        private UiCanvas canvas;
        private RectTransform coordinates,filters,controls,list,editor,scrim,selector,hints,scaleBar;
        private RectTransform scaleLine;
        private TextMeshProUGUI playerText,cursorText,clockText,biomeText,scaleText;
        private readonly VanillaMapChrome chrome=new VanillaMapChrome();
        private readonly MapLayer mapLayer=new MapLayer();
        private readonly MapPinScale pinScale;
        private readonly MapPinColors pinColors;
        private readonly MapMeasureView measure=new MapMeasureView();
        private readonly MapGoalView goalView=new MapGoalView();
        private readonly MapLayersView layersView=new MapLayersView();
        private RectTransform layersPanel,layerCard,layerScrim;
        private readonly FarmSectorView farmSectorView=new FarmSectorView();
        private TextMeshProUGUI farmSectorStatus,fishZoneStatus;
        private bool farmSectorWarned;
        private bool ShowFishControl=>!expandedLayerGroup.HasValue;
        private bool ShowFishDetail=>ShowFishControl&&config.LayerFishZones.Value;
        private bool ShowFarmSectorControl=>!expandedLayerGroup.HasValue&&config.FarmSectors.Installed;
        private TextMeshProUGUI layerDistance,layerCardStatus,layerAvailability,layerChecked,layerCoordinates;
        private readonly Dictionary<int,TextMeshProUGUI> layerMemberLabels=new Dictionary<int,TextMeshProUGUI>();
        private Button layerDepletionButton;
        private ObservedPoint[] layerSelection,layerPress;
        private Minimap.PinData pinPress;
        private readonly MapSelectionPress selectionPress=new MapSelectionPress();
        private int layerSelected,layerCardPage;
        private string layerCardScope;
        private bool layerCardWarned;
        private const int LayerCardPageSize=4;
        private bool LayerCardOpen=>layerSelection!=null&&layerSelection.Length>0;
        private bool ShiftPickKey=>Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        private bool AltPickKey=>Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt);
        private bool LayerPickKey=>ShiftPickKey||AltPickKey;
        private bool CanPickMap=>Active&&!editing&&toolMode==0&&!LayerCardOpen&&!measure.Active&&!goalView.BlocksClicks&&!OverControls();
        private bool CanPickLayer=>CanPickMap&&config.LayersEnabled.Value&&config.Layers.Ready;
        private ObservedPoint ResolveLayerPoint(ObservedPoint p)
        {
            if(p==null||!config.LayersEnabled.Value||!LayerCatalog.Enabled(config.LayerMask,p.Kind))return null;
            if(LayerCatalog.IsFish(p.Kind))p=config.LiveFish.Snapshot.Resolve(p);
            else if(LayerCatalog.IsMonster(p.Kind))p=config.LiveMonsters.Snapshot.Resolve(p);
            else if(!config.Layers.Contains(p))return null;
            return p!=null&&(config.LayerAllObserved.Value||Exploration.Contains(LayerPoint(p)))?p:null;
        }
        private ObservedPoint ResolveVisibleLayerPoint(ObservedPoint p)
        {
            p=ResolveLayerPoint(p);return p!=null&&ResourceAvailability.Visible(p,config.LayerShowDepleted.Value)?p:null;
        }
        private static Vector3 LayerPoint(ObservedPoint p)=>new Vector3(p.X,0,p.Z);
        private Button layersButton,layersMaster;
        private TextMeshProUGUI layersStatus;
        private bool layersOpen,observedLayerWarned;
        private string layersKey="";
        private int? expandedLayerGroup;
        private int layerPage;
        private int LayerPageRows=>Mathf.Clamp(Mathf.FloorToInt((area.height-InfoHeight-3*Inset-hintsHeight-2*PanelPad-4*30-6*PanelGap-(ShowFarmSectorControl?30+24+2*PanelGap:0)-(ShowFishControl?30+PanelGap:0)-(ShowFishDetail?30+24+2*PanelGap:0))/(30+PanelGap)),1,8);
        private void LayerPageReset(){layerPage=0;layersKey="";}
        private int[] LayerGroups()=>config.LayerGroupByBiome.Value?LayerCatalog.Biomes.Select(b=>(int)b).ToArray():LayerCatalog.Categories.Select(c=>(int)c).ToArray();
        private LayerKind[] LayerGroupKinds(int id)=>(config.LayerGroupByBiome.Value?
            LayerCatalog.InBiome((LayerBiome)id,config.LiveFish.Home):LayerCatalog.InCategory((LayerCategory)id)).ToArray();
        private string LayerGroupName(int id)=>config.LayerGroupByBiome.Value?
            MapLayersView.BiomeName((LayerBiome)id):MapLayersView.CategoryName((LayerCategory)id);
        private void ToggleLayerGroup(int id)
        {
            var kinds=LayerGroupKinds(id);
            bool value=kinds.Any(k=>!config.LayerKinds[(int)k].Value);
            foreach(var k in kinds)config.LayerKinds[(int)k].Value=value;
            layersKey="";
        }
        private void LayerIcon(Transform parent,LayerKind kind)
        {
            var node=Ui.Node(parent,"Layer icon");
            Ui.Place(node,new Vector2(0,.5f),new Vector2(0,.5f),7,0,20,20);
            var image=node.gameObject.AddComponent<Image>();image.raycastTarget=false;image.preserveAspect=true;
            image.sprite=MapLayersView.Icon(kind,out bool item);image.enabled=image.sprite!=null;
            image.color=item?Color.white:MapLayersView.Tint(kind);
        }
        private Button goalButton,goalCenter,goalClear;
        private bool goalWarned;
        private string goalUiKey="";
        private Button measureButton;
        private TextMeshProUGUI measureStatus;
        private bool measureWarned;
        private int draftColor;
        private Slider iconSlider,nameSlider;
        private TextMeshProUGUI iconPercentText,namePercentText;
        private bool layerWarned;
        private readonly MapFilterState categoryState=new MapFilterState();
        private Minimap filterMap;
        private string filterScope;
        private readonly MapWorldHud worldHud=new MapWorldHud();
        private bool hudWarned;
        internal void ReapplyFilters()
        {
            if(Active&&filterMap==Minimap.instance)MapBridge.ApplyFilters(categoryState);
        }
        internal void SuppressHud(Hud hud)
        {
            if(!Active)return;
            try{worldHud.Apply(hud);}
            catch(Exception e){if(!hudWarned){hudWarned=true;warn("World HUD suppression: "+e.Message);}}
        }
        internal void ResetFilters(){categoryState.Reset();filterMap=null;filterScope=null;}
        private void PrepareFilters()
        {
            string scope=GamePins.Scope();
            if(filterMap!=Minimap.instance||filterScope!=scope)
            {ResetFilters();filterMap=Minimap.instance;filterScope=scope;}
            categoryState.Capture(MapBridge.NativeFilters,Categories.Select(t=>(int)t));
            MapBridge.ApplyFilters(categoryState);
        }
        private bool CategoryVisible(Minimap.PinType type)=>categoryState.Visible((int)type,MapBridge.Visible(type));
        private void ToggleCategory(Minimap.PinType type)
        {
            if(!Active||!MapBridge.CanFilter||!categoryState.Toggle((int)type))return;
            // Keep the native filter event (including its button tint) when
            // available; the explicit selection wins over any auto-enable.
            MapBridge.Toggle(type);MapBridge.ApplyFilters(categoryState);dirty=true;
        }
        private string selectorKey="";
        private float copiedUntil;
        private Vector3? copiedPoint;
        private UiComponents.SwitchControl publicSwitch,sharedSwitch;
        private readonly List<RectTransform> filterButtons=new List<RectTransform>();
        private TMP_InputField nameInput,toolInput;
        private RectTransform toolDialog,toolResults;
        private TextMeshProUGUI toolStatus;
        private int toolMode,searchPage;
        private string toolDraft="",searchRevision="";
        private bool searchDirty,resumeSearchAfterEdit;
        private const int SearchPageSize=6;
        private readonly List<RectTransform> blockers=new List<RectTransform>();
        private List<Minimap.PinData> available=new List<Minimap.PinData>();
        private bool expanded,editing,newPin,editorEditable,tracked,done,dirty=true,broken;
        private int page,category=-1;
        private string frameKey="",filterKey="",listKey="",draft="",originalKey="",editorError="";
        private Minimap.PinData target;
        private Minimap.PinType type;
        private Vector3 position;
        private Rect area;
        private float factor;
        private const int PageSize=6;
        private const int PanelPad=UiLayout.PanelPadding, PanelGap=UiLayout.PanelGap;
        private const float InfoWidth=332, InfoHeight=258, ControlsWidth=310, ScaleWidth=178, Inset=12;
        private float hintsHeight,scaleX;
        private static float ControlsHeight=>UiLayout.StackHeight(new float[]{34,34,34,30,30,30});
        private float StackHeight(int count,float rowHeight)=>UiLayout.StackHeight(count,rowHeight);
        private static readonly Minimap.PinType[] Categories={
            Minimap.PinType.Icon0,Minimap.PinType.Icon1,Minimap.PinType.Icon2,Minimap.PinType.Icon3,Minimap.PinType.Icon4,Minimap.PinType.Boss,Minimap.PinType.Death};
        private static string L(string en,string ru,string de)=>NavigationPlugin.L(en,ru,de);
        private Ui U=>ModCore.UI;
        internal WorldMapView(NavigationPlugin config,TrackingStore store,Action<string> warn)
        {this.config=config;this.store=store;this.warn=warn;pinScale=new MapPinScale(warn);pinColors=new MapPinColors(warn);hooks=new MapHooks(this,warn);}
        internal bool TextFocused=>Active&&((editing&&nameInput!=null&&nameInput.isFocused)||(toolMode!=0&&toolInput!=null&&toolInput.isFocused));
        internal void Invalidate(){dirty=true;}
        private bool Active=>!broken&&canvas!=null&&canvas.Root.gameObject.activeInHierarchy&&GamePins.Large&&config.EnhancedMap.Value&&!ModCore.SettingsOpen;
        internal bool BlockPointer()
        {
            return Active&&(measure.Active||goalView.BlocksClicks||OverControls()||layerPress!=null||(LayerPickKey&&CanPickLayer&&layersView.HasHit(Input.mousePosition)));
        }
        internal bool BlockLeftPointer()
        {
            if(BlockPointer())return true;
            if(!Active)return false;
            if(selectionPress.Blocks(Time.frameCount))return true;
            // Native events can arrive before LateUpdate captures the mouse press.
            if(!CanPickMap||!ShiftPickKey||AltPickKey)return false;
            try{return NativePinAtCursor()!=null;}
            catch(Exception e){if(!layerCardWarned){layerCardWarned=true;warn("Map pin hit test: "+e.Message);}return false;}
        }
        private Minimap.PinData NativePinAtCursor()=>GamePins.VisibleUnderCursor(
            GamePins.ReadSaved().Where(p=>CategoryVisible(p.m_type)),mapLayer.Root);
        private bool OverControls()
        {
            if(editing||toolMode!=0||LayerCardOpen)return true;
            foreach(var r in blockers)if(r!=null&&r.gameObject.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint(r,Input.mousePosition))return true;
            return false;
        }
        internal bool BeginAtCursor()
        {
            try
            {
                if(!Active||editing||toolMode!=0||LayerCardOpen||measure.Active||goalView.BlocksClicks||!MapBridge.CanEdit||!MapBridge.IsStandard(MapBridge.SelectedType))return false;
                if(!MapBridge.TryCursor(out var point))return false;
                // Do not change the vanilla click / check behavior of existing pins.
                if(GamePins.UnderCursor(GamePins.ReadAll().Where(p=>p.m_save&&CategoryVisible(p.m_type)))!=null)return false;
                return BeginAtPosition(point);
            }
            catch(Exception e)
            {
                warn("Map double click fell back to vanilla: "+e.Message);
                CloseEditor();return false;
            }
        }
        internal bool BeginAtPosition(Vector3 point)
        {
            if(!Active||editing||toolMode!=0||LayerCardOpen||measure.Active||goalView.BlocksClicks||!MapBridge.CanEdit||!MapBridge.IsStandard(MapBridge.SelectedType))return false;
            try{OpenEditor(null,point);return true;}
            catch(Exception e){warn("Enhanced pin entry fell back to vanilla: "+e);CloseEditor();return false;}
        }
        private string Cat(Minimap.PinType t)
        {
            if(t==Minimap.PinType.Icon0)return L("Fires","Костры","Feuer");
            if(t==Minimap.PinType.Icon1)return L("Houses","Дома","Häuser");
            if(t==Minimap.PinType.Icon2)return L("Hammers","Молоты","Hämmer");
            if(t==Minimap.PinType.Icon3)return L("Dots","Точки","Punkte");
            if(t==Minimap.PinType.Icon4)return L("Portals","Порталы","Portale");
            if(t==Minimap.PinType.Boss)return L("Bosses","Боссы","Bosse");
            if(t==Minimap.PinType.Death)return L("Deaths","Смерти","Tode");
            return t.ToString();
        }
        private RectTransform Panel(string name,float x,float y,float w,float h)
        {
            var r=U.PanelStack(canvas.Root,name,1,true);
            Ui.Place(r,Vector2.zero,Vector2.zero,x,y,w,h);
            blockers.Add(r);return r;
        }
        private void Remove(ref RectTransform r)
        {
            if(r==null)return;blockers.Remove(r);r.gameObject.SetActive(false);UnityEngine.Object.Destroy(r.gameObject);r=null;
        }
        private TextMeshProUGUI Text(Transform parent,string value,TextRole role=TextRole.Body,Tone tone=Tone.Ink,float h=24)
        {
            var t=U.Text(parent,value,role,tone,TextAlignmentOptions.MidlineLeft,false);
            Ui.Size(t.rectTransform,h:h,flexH:0);t.overflowMode=TextOverflowModes.Overflow;return t;
        }
        private Button Button(Transform parent,string label,Action action,bool selected=false)
        {
            return U.StyledButton(parent,label,action,selected?ButtonAppearance.Selected:ButtonAppearance.Normal);
        }
        private static string Pair(Vector3 v)=>"X "+v.x.ToString("0")+"   Z "+v.z.ToString("0");
        private static string CopyPair(Vector3 v)=>v.x.ToString("0",System.Globalization.CultureInfo.InvariantCulture)+", "+v.z.ToString("0",System.Globalization.CultureInfo.InvariantCulture);
        private void Border()=>U.Frame(canvas.Root,"Map frame",area);
        private void BuildFrame()
        {
            CaptureEditorName();
            Ui.Clear(canvas.Root);measure.ForgetView();goalView.ForgetView();layersView.ForgetView();farmSectorView.ForgetView();farmSectorStatus=fishZoneStatus=null;layersPanel=layerCard=layerScrim=null;layerDistance=layerCardStatus=layerAvailability=layerChecked=layerCoordinates=null;layerDepletionButton=null;layerMemberLabels.Clear();layerPress=null;layersKey="";goalUiKey="";blockers.Clear();filterButtons.Clear();
            coordinates=filters=controls=list=editor=scrim=selector=hints=scaleBar=toolDialog=toolResults=null;nameInput=toolInput=null;selectorKey="";
            Border();
            float w=InfoWidth;
            float top=area.yMax-Inset;
            coordinates=Panel("Map information",area.x+Inset,top-InfoHeight,w,InfoHeight);
            var title=InfoRow("World clock",w);
            clockText=Text(title,"",TextRole.Body,Tone.Accent,26);FitInfo(clockText);
            var biome=InfoRow("Biome",w);biomeText=Text(biome,"",TextRole.Body,Tone.Ink,26);FitInfo(biomeText);
            var player=InfoRow("Player coordinates",w);
            playerText=Text(player,"",TextRole.Data,Tone.Ink,26);FitInfo(playerText);
            U.CopyButton(player,()=>{if(Player.m_localPlayer!=null){GUIUtility.systemCopyBuffer=CopyPair(Player.m_localPlayer.transform.position);}});
            var cursor=InfoRow("Cursor coordinates",w);
            cursorText=Text(cursor,"",TextRole.Data,Tone.Ink,26);FitInfo(cursorText);
            U.CopyButton(cursor,()=>{if(lastCursor.HasValue)CopyCursor(lastCursor.Value);});
            var goals=U.Row(coordinates,"Temporary goal controls",4);Ui.Size(goals,h:30,flexH:0);
            goalButton=Button(goals,L("Goal","Цель","Ziel"),()=>{if(Active&&!editing&&toolMode==0&&config.Goal.Ready){StopMeasure();goalView.TogglePick();UpdateGoalButtons();}});
            goalCenter=Button(goals,L("To goal","К цели","Zum Ziel"),()=>{if(config.Goal.Active){goalView.CancelPick();MapBridge.Center(config.Goal.Point);}});
            Ui.Size((RectTransform)goalCenter.transform,w:85,flexW:0);
            goalClear=Button(goals,"×",()=>{config.Goal.Clear();CancelGoalPick();});
            Ui.Size((RectTransform)goalClear.transform,w:32,flexW:0);UpdateGoalButtons();
            var layerRow=U.Row(coordinates,"Map layers",4);Ui.Size(layerRow,h:30,flexH:0);
            layersButton=Button(layerRow,L("Layers","Слои карты","Ebenen"),()=>{layersOpen=!layersOpen;if(layersOpen)expanded=false;dirty=true;layersKey="";});
            layersMaster=Button(layerRow,L("Off","Выкл.","Aus"),()=>{config.LayersEnabled.Value=!config.LayersEnabled.Value;if(config.LayersEnabled.Value){layersOpen=true;expanded=false;}dirty=true;layersKey="";});
            Ui.Size((RectTransform)layersMaster.transform,w:90,flexW:0);
            float cw=ControlsWidth;
            controls=Panel("Map controls",area.xMax-cw-Inset,area.y+Inset,cw,ControlsHeight);
            publicSwitch=U.Switch(controls,L("Visible to other players","Виден другим игрокам","Für andere sichtbar"),()=>ToggleGame(chrome.Public));
            sharedSwitch=U.Switch(controls,L("Cartography table","Стол картографа","Kartentisch"),()=>ToggleGame(chrome.Shared));
            var row=U.Row(controls,"Controls",PanelGap);Ui.Size(row,h:34,flexH:0);
            var minus=Button(row,"−",()=>MapBridge.ChangeZoom(1.25f));Ui.Size((RectTransform)minus.transform,w:42,flexW:0);minus.interactable=MapBridge.CanZoom;
            var plus=Button(row,"+",()=>MapBridge.ChangeZoom(.8f));Ui.Size((RectTransform)plus.transform,w:42,flexW:0);plus.interactable=MapBridge.CanZoom;
            var center=Button(row,L("To player","К игроку","Zum Spieler"),()=>{if(Player.m_localPlayer!=null)MapBridge.Center(Player.m_localPlayer.transform.position);});center.interactable=MapBridge.CanCenter;
            iconSlider=BuildPinScaleSlider(controls,L("Pins","Иконки","Symbole"),config.MapIconScale,out iconPercentText);
            nameSlider=BuildPinScaleSlider(controls,L("Names","Названия","Namen"),config.MapNameScale,out namePercentText);
            var measureRow=U.Row(controls,"Measure distance",4);Ui.Size(measureRow,h:30,flexH:0);
            measureButton=Button(measureRow,L("Ruler","Линейка","Lineal"),()=>{if(Active&&!editing&&toolMode==0){CancelGoalPick();measure.Toggle();UpdateMeasureButton();}});
            Ui.Size((RectTransform)measureButton.transform,w:100,flexW:0);
            measureStatus=Text(measureRow,"",TextRole.Caption,Tone.Ink,30);U.FitLabel(measureStatus);
            UpdateMeasureButton();
            BuildHints();
            scaleBar=U.Panel(canvas.Root,"Map scale",Surface.Window,1);
            Ui.Place(scaleBar,Vector2.zero,Vector2.zero,scaleX,area.y+Inset,ScaleWidth,32);
            blockers.Add(scaleBar);
            scaleLine=Ui.Node(scaleBar,"Scale line");Ui.Place(scaleLine,Vector2.zero,Vector2.zero,10,13,100,5);
            var line=scaleLine.gameObject.AddComponent<Image>();line.color=U.C(Tone.Accent);line.raycastTarget=false;
            scaleText=U.Text(scaleBar,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.MidlineRight,false);
            Ui.Stretch(scaleText.rectTransform,108,0,7,0);scaleText.overflowMode=TextOverflowModes.Overflow;
            filterKey=listKey="";dirty=true;
            if(editing)BuildEditor();else if(toolMode!=0)BuildTool();else if(LayerCardOpen)BuildLayerCard();
        }
        private void UpdateLayers()
        {
            try
            {
                bool enabled=config.LayersEnabled.Value;
                string key=layersOpen+"|"+enabled+"|" +config.LayerAllObserved.Value+"|"+config.LayerShowDepleted.Value+"|"+config.LayerMask+"|"+config.LayerApiAvailable+"|"+config.Layers.Ready+"|"+config.LayerGroupByBiome.Value+"|"+expandedLayerGroup+"|"+layerPage+"|"+LayerPageRows+"|"+ShowFarmSectorControl+"|"+config.LayerFarmSectors.Value+"|"+config.LayerFishZones.Value+"|"+config.LayerFishSpecies.Value+"|"+config.FishZones.CatalogRevision+"|"+config.LiveFish.CatalogRevision;
                if(layersKey!=key)
                {
                    layersKey=key;Remove(ref layersPanel);layersStatus=farmSectorStatus=fishZoneStatus=null;
                    U.ApplyAppearance(layersButton,layersOpen?ButtonAppearance.Selected:ButtonAppearance.Normal);
                    Ui.Set(layersButton.GetComponentInChildren<TextMeshProUGUI>(),(layersOpen?"− ":"+ ")+L("Map layers","Слои карты","Kartenebenen"));
                    U.ApplyAppearance(layersMaster,enabled?ButtonAppearance.Selected:ButtonAppearance.Normal);
                    Ui.Set(layersMaster.GetComponentInChildren<TextMeshProUGUI>(),enabled?L("On","Вкл.","An"):L("Off","Выкл.","Aus"));
                    layersMaster.interactable=config.LayerApiAvailable&&config.Layers.Ready;
                    if(layersOpen)
                    {
                        var groups=LayerGroups();
                        var kinds=expandedLayerGroup.HasValue?LayerGroupKinds(expandedLayerGroup.Value):null;
                        int count=kinds==null?groups.Length:kinds.Length;
                        int pageSize=LayerPageRows,pages=Math.Max(1,(count+pageSize-1)/pageSize);
                        layerPage=Mathf.Clamp(layerPage,0,pages-1);
                        int rows=Math.Min(pageSize,count-layerPage*pageSize);
                        int extra=1; // group header or grouping-mode switch
                        float h=UiLayout.StackHeight(Enumerable.Repeat(30f,rows+extra+3+(ShowFarmSectorControl?1:0)+(ShowFishControl?1:0)+(ShowFishDetail?1:0))
                            .Concat(Enumerable.Repeat(24f,1+(ShowFarmSectorControl?1:0)+(ShowFishDetail?1:0))).ToArray());
                        layersPanel=Panel("Observed layers controls",area.x+Inset,area.yMax-Inset-InfoHeight-PanelGap-h,InfoWidth,h);
                        if(expandedLayerGroup.HasValue)
                        {
                            var cat=expandedLayerGroup.Value;
                            var groupRow=U.Row(layersPanel,"Layer group",4);Ui.Size(groupRow,h:30,flexH:0);
                            var toggle=Button(groupRow,kinds.All(k=>config.LayerKinds[(int)k].Value)?"✓":kinds.Any(k=>config.LayerKinds[(int)k].Value)?"−":"○",()=>ToggleLayerGroup(cat));Ui.Size((RectTransform)toggle.transform,w:32,flexW:0);toggle.interactable=enabled;
                            Button(groupRow,"‹ "+LayerGroupName(cat),()=>{expandedLayerGroup=null;LayerPageReset();},true);
                            foreach(var kind in kinds.Skip(layerPage*pageSize).Take(pageSize))
                            {
                                var setting=config.LayerKinds[(int)kind];
                                var button=Button(layersPanel,(setting.Value?"✓ ":"○ ")+MapLayersView.Name(kind),()=>setting.Value=!setting.Value,setting.Value);
                                button.interactable=enabled;LayerIcon(button.transform,kind);
                            }
                        }
                        else
                        {
                            Button(layersPanel,config.LayerGroupByBiome.Value?L("Group by: Biome","Группировка: биомы","Gruppierung: Biome"):L("Group by: Type","Группировка: типы","Gruppierung: Typen"),
                                ()=>{config.LayerGroupByBiome.Value=!config.LayerGroupByBiome.Value;expandedLayerGroup=null;LayerPageReset();});
                            foreach(var cat in groups.Skip(layerPage*pageSize).Take(pageSize))
                            {
                            var categoryKinds=LayerGroupKinds(cat);
                            int active=categoryKinds.Count(k=>config.LayerKinds[(int)k].Value);
                            var row=U.Row(layersPanel,"Layer category",4);Ui.Size(row,h:30,flexH:0);
                            var toggle=Button(row,active==categoryKinds.Length?"✓":active==0?"○":"−",()=>ToggleLayerGroup(cat),active>0);
                            Ui.Size((RectTransform)toggle.transform,w:32,flexW:0);toggle.interactable=enabled;
                            Button(row,"+ "+LayerGroupName(cat)+" "+active+"/"+categoryKinds.Length,()=>{expandedLayerGroup=cat;LayerPageReset();});
                            }
                        }
                        if(ShowFishControl)
                        {
                            Button(layersPanel,(config.LayerFishZones.Value?"✓ ":"○ ")+L("Fishing zones","Зоны рыбалки","Angelgebiete"),
                                ()=>{config.LayerFishZones.Value=!config.LayerFishZones.Value;layersKey="";},config.LayerFishZones.Value).interactable=enabled;
                            if(ShowFishDetail)
                            {
                                var fishRow=U.Row(layersPanel,"Fishing species",4);Ui.Size(fishRow,h:30,flexH:0);
                                var prev=Button(fishRow,"‹",()=>{config.LayerFishSpecies.Value=config.FishZones.Next(config.LayerFishSpecies.Value,-1);layersKey="";});
                                Ui.Size((RectTransform)prev.transform,w:30,flexW:0);prev.interactable=enabled&&config.FishZones.Ready;
                                var name=U.Text(fishRow,config.FishZones.Name(config.LayerFishSpecies.Value),TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,false);
                                Ui.Size(name.rectTransform,h:30);U.FitLabel(name);
                                var next=Button(fishRow,"›",()=>{config.LayerFishSpecies.Value=config.FishZones.Next(config.LayerFishSpecies.Value,1);layersKey="";});
                                Ui.Size((RectTransform)next.transform,w:30,flexW:0);next.interactable=enabled&&config.FishZones.Ready;
                                fishZoneStatus=Text(layersPanel,"",TextRole.Caption,Tone.Muted,24);U.FitLabel(fishZoneStatus);
                            }
                        }
                        if(ShowFarmSectorControl)
                        {
                            Button(layersPanel,(config.LayerFarmSectors.Value?"✓ ":"○ ")+L("FarmChunk sectors","Сектора FarmChunk","FarmChunk-Sektoren"),
                                ()=>{config.LayerFarmSectors.Value=!config.LayerFarmSectors.Value;config.FarmSectors.Refresh(config.LayerFarmSectors.Value&&config.LayersEnabled.Value);layersKey="";},
                                config.LayerFarmSectors.Value).interactable=enabled;
                            farmSectorStatus=Text(layersPanel,"",TextRole.Caption,Tone.Muted,24);U.FitLabel(farmSectorStatus);
                        }
                        var nav=U.Row(layersPanel,"Layer pages",4);Ui.Size(nav,h:30,flexH:0);
                        Button(nav,"‹",()=>{layerPage=Math.Max(0,layerPage-1);layersKey="";}).interactable=layerPage>0;
                        var pageLabel=U.Text(nav,(layerPage+1)+" / "+pages,TextRole.Caption,Tone.Muted,TextAlignmentOptions.Center,false);Ui.Size(pageLabel.rectTransform,w:60,h:30);
                        Button(nav,"›",()=>{layerPage=Math.Min(pages-1,layerPage+1);layersKey="";}).interactable=layerPage+1<pages;
                        Button(layersPanel,config.LayerAllObserved.Value?L("All observed","Всё обнаруженное","Alles Beobachtete"):L("Explored only","Только исследованное","Nur Erkundetes"),
                            ()=>config.LayerAllObserved.Value=!config.LayerAllObserved.Value,config.LayerAllObserved.Value).interactable=enabled;
                        Button(layersPanel,(config.LayerShowDepleted.Value?"✓ ":"○ ")+L("Show depleted","Показывать исчерпанные","Erschöpfte anzeigen"),
                            ()=>config.LayerShowDepleted.Value=!config.LayerShowDepleted.Value,config.LayerShowDepleted.Value).interactable=enabled;
                        layersStatus=Text(layersPanel,"",TextRole.Caption,Tone.Muted,24);U.FitLabel(layersStatus);
                    }
                }
                if(fishZoneStatus!=null)
                    Ui.Set(fishZoneStatus,!config.FishZones.Ready?L("Waiting for data","Ожидание данных","Warte auf Daten"):
                        config.FishZones.Store.Count==0?L("Explore nearby water","Исследуйте водоём","Gewässer erkunden"):
                        L("Potential habitats (teal)","Зоны обитания (бирюзовые)","Mögliche Habitate (türkis)"));
                if(enabled)layersView.Render(U,canvas.Root,area,factor,config.Layers,config.LiveFish.Snapshot,config.LiveMonsters.Snapshot,config.LayerMask,config.LayerAllObserved.Value,config.LayerMarkerScale.Value,config.LayerGroupRadius.Value,config.LayerShowDepleted.Value);
                else layersView.Hide();
                if(layersStatus!=null)
                {
                    string status=!config.LayerApiAvailable||!config.Layers.Ready?L("Source unavailable","Источник недоступен","Quelle nicht verfügbar"):
                        !enabled?L("Collection disabled","Сбор отключён","Erfassung aus"):
                        !config.LayerAllObserved.Value&&!Exploration.Available?L("Exploration API unavailable","Нет данных исследования","Erkundungsdaten fehlen"):
                        L("In view: ","В области карты: ","Im Ausschnitt: ")+layersView.VisibleObjects+
                        (layersView.TotalGroups>layersView.VisibleGroups?" ("+layersView.VisibleGroups+"/"+layersView.TotalGroups+")":"");
                    Ui.Set(layersStatus,status);
                }
            }
            catch(Exception e)
            {
                layersView.Hide();
                if(!observedLayerWarned){observedLayerWarned=true;warn("Observed map layers: "+e);}
            }
        }
        private void UpdateFarmSectors()
        {
            try
            {
                bool enabled=config.LayersEnabled.Value&&config.LayerFarmSectors.Value;
                var source=config.FarmSectors;
                if(enabled)farmSectorView.Render(canvas.Root,area,factor,source,config.LayerAllObserved.Value);
                else farmSectorView.Hide();
                if(farmSectorStatus==null)return;
                string status;
                if(!enabled)status=L("Sector layer off","Слой секторов выключен","Sektorebene aus");
                else switch(source.Status)
                {
                    case FarmSectorStatus.Ready:
                        int loaded=source.Sectors.Count(s=>s.Loaded);
                        status=L("Loaded: ","Загружено: ","Geladen: ")+loaded+" · "+L("Pending: ","Ожидают: ","Warten: ")+(source.Sectors.Count-loaded);
                        break;
                    case FarmSectorStatus.Stale:status=L("Statistics stale","Статистика устарела","Statistik veraltet");break;
                    case FarmSectorStatus.Disabled:status=L("Statistics disabled / denied","Статистика недоступна","Statistik deaktiviert");break;
                    case FarmSectorStatus.Waiting:status=L("Waiting for statistics","Ожидание статистики","Warte auf Statistik");break;
                    default:status=L("FarmChunk unavailable","FarmChunk недоступен","FarmChunk nicht verfügbar");break;
                }
                Ui.Set(farmSectorStatus,status);
            }
            catch(Exception e)
            {
                farmSectorView.Hide();
                if(!farmSectorWarned){farmSectorWarned=true;warn("FarmChunk map sector overlay: "+e.Message);}
            }
        }
        private void CloseLayerCard()
        {
            layerSelection=null;layerPress=null;pinPress=null;layerCardScope=null;selectionPress.Reset();
            layerDistance=layerCardStatus=layerAvailability=layerChecked=layerCoordinates=null;layerDepletionButton=null;layerMemberLabels.Clear();Remove(ref layerCard);Remove(ref layerScrim);
        }
        private void PollLayerCard(Vector3 player)
        {
            if(LayerCardOpen)
            {
                if(layerCardScope!=GamePins.Scope()||Input.GetKeyDown(KeyCode.Escape))
                {CloseLayerCard();return;}
                bool removed=LayerSelection.Refresh(ref layerSelection,ref layerSelected,ResolveLayerPoint);
                if(!LayerCardOpen){CloseLayerCard();return;}
                if(removed){layerCardPage=layerSelected/LayerCardPageSize;BuildLayerCard();}
                UpdateLayerCardDistance(player);return;
            }
            if(Input.GetMouseButtonDown(0))
            {
                layerPress=null;pinPress=null;selectionPress.Reset();
                if(LayerPickKey&&CanPickMap)
                {
                    // Shift prioritizes visible saved pins. Alt explicitly selects
                    // the observed resource, including when both overlap.
                    if(ShiftPickKey&&!AltPickKey)pinPress=NativePinAtCursor();
                    if(pinPress==null&&CanPickLayer)
                    {
                        var hit=layersView.Hit(Input.mousePosition,player).Select(ResolveVisibleLayerPoint).Where(p=>p!=null).ToArray();
                        if(hit.Length>0)layerPress=hit;
                    }
                    if(pinPress!=null||layerPress!=null)
                        selectionPress.Begin(Input.mousePosition.x,Input.mousePosition.y,GamePins.Scope());
                }
            }
            if(!selectionPress.Captured)return;
            selectionPress.Update(Input.mousePosition.x,Input.mousePosition.y,GamePins.Scope(),
                pinPress!=null?CanPickMap:CanPickLayer);
            if(Input.GetMouseButtonUp(0))
            {
                bool accepted=selectionPress.Release(Time.frameCount);
                var pin=pinPress;var hit=layerPress;pinPress=null;layerPress=null;
                if(!accepted)return;
                if(pin!=null)
                {
                    if(CategoryVisible(pin.m_type)&&GamePins.VisibleMapPin(pin,mapLayer.Root)&&GamePins.ReadSaved().Contains(pin))
                        OpenEditor(pin,pin.m_pos);
                    return;
                }
                if(hit==null)return;
                hit=hit.Select(ResolveVisibleLayerPoint).Where(p=>p!=null).ToArray();
                if(hit.Length==0)return;
                layerSelection=hit;layerSelected=layerCardPage=0;layerCardScope=GamePins.Scope();
                BuildLayerCard();UpdateLayerCardDistance(player);
            }
            else if(!Input.GetMouseButton(0)){selectionPress.Reset();pinPress=null;layerPress=null;}
        }
        private static string AvailabilityText(ObservedPoint point)
        {
            if(point.ManualDepleted)return L("Marked depleted manually","Исчерпан (вручную)","Manuell als erschöpft markiert");
            switch(point.State)
            {
                case ResourceState.Available:return L("Last check: available","Последняя проверка: доступен","Zuletzt verfügbar");
                case ResourceState.Picked:return L("Last check: collected","Последняя проверка: собран","Zuletzt gesammelt");
                case ResourceState.Depleted:return L("Destruction confirmed","Уничтожение подтверждено","Zerstörung bestätigt");
                default:return L("Availability not verified","Наличие ресурса не проверено","Verfügbarkeit ungeprüft");
            }
        }
        private void UpdateLayerCardDistance(Vector3 player)
        {
            if(!LayerCardOpen||layerDistance==null)return;
            var p=layerSelection[layerSelected];
            if(layerCoordinates!=null)Ui.Set(layerCoordinates,Pair(LayerPoint(p)));
            foreach(var pair in layerMemberLabels)
                Ui.Set(pair.Value,LayerMemberText(layerSelection[pair.Key],pair.Key==layerSelected));
            Ui.Set(layerDistance,L("Distance: ","Расстояние: ","Entfernung: ")+MapMeasureMath.Distance(
                NavigationMath.Distance(p.X-player.x,p.Z-player.z),L("m","м","m"),L("km","км","km")));
            if(layerAvailability!=null)
            {
                Ui.Set(layerAvailability,LayerCatalog.IsMonster(p.Kind)?MonsterHealthText(p):AvailabilityText(p));
                layerAvailability.color=U.C(LayerCatalog.IsMonster(p.Kind)||p.State==ResourceState.Available?Tone.Accent:p.State==ResourceState.Unknown?Tone.Muted:Tone.Ink);
            }
            if(layerDepletionButton!=null)
            {
                Ui.Set(layerDepletionButton.GetComponentInChildren<TextMeshProUGUI>(),p.State==ResourceState.Depleted?
                    L("Restore observation","Восстановить объект","Objekt wiederherstellen"):L("Mark depleted","Пометить исчерпанным","Als erschöpft markieren"));
                U.ApplyAppearance(layerDepletionButton,p.State==ResourceState.Depleted?ButtonAppearance.Selected:ButtonAppearance.Normal);
            }
            if(layerChecked!=null)Ui.Set(layerChecked,p.CheckedUtcTicks>0?
                L("Checked: ","Проверено: ","Geprüft: ")+new DateTime(p.CheckedUtcTicks,DateTimeKind.Utc).ToLocalTime().ToString("g"):
                L("No automatic check yet","Автопроверки ещё не было","Noch nicht automatisch geprüft"));
        }
        private void LayerAction(Action<ObservedPoint> action)
        {
            if(!Active||!LayerCardOpen||layerCardScope!=GamePins.Scope())return;
            var p=ResolveLayerPoint(layerSelection[layerSelected]);
            if(p==null){CloseLayerCard();return;}
            try{action(p);}
            catch(Exception e)
            {
                warn("Layer card action: "+e.Message);
                if(layerCardStatus!=null)Ui.Set(layerCardStatus,L("Action unavailable","Действие недоступно","Aktion nicht verfügbar"));
            }
        }
        private static Minimap.PinType LayerPinType(LayerKind kind)
        {
            switch(LayerCatalog.Get(kind).Category)
            {
                case LayerCategory.Ore:return Minimap.PinType.Icon2;
                case LayerCategory.Dungeon:return Minimap.PinType.Icon4;
                case LayerCategory.Settlement:return Minimap.PinType.Icon1;
                default:return Minimap.PinType.Icon3;
            }
        }
        private static string MonsterHealthText(ObservedPoint p)
        {
            string prefix=L("Health: ","Здоровье: ","Gesundheit: ");
            if(float.IsNaN(p.Health)||float.IsInfinity(p.Health)||p.Health<0)return prefix+"—";
            string hp=p.Health.ToString("0.#");
            return prefix+hp+(float.IsNaN(p.MaxHealth)||float.IsInfinity(p.MaxHealth)||p.MaxHealth<=0?"":" / "+p.MaxHealth.ToString("0.#"));
        }
        private static string LayerMemberText(ObservedPoint member,bool selected)
            =>(selected?"✓ ":"")+(member.State==ResourceState.Depleted?"× ":member.State==ResourceState.Picked?"○ ":"")+MapLayersView.Name(member.Kind)+" · "+Pair(LayerPoint(member));
        private static string BaitName(ItemDrop bait)
        {
            string name=bait.m_itemData?.m_shared?.m_name;
            if(string.IsNullOrEmpty(name))return bait.gameObject.name;
            return Localization.instance==null?name:Localization.instance.Localize(name);
        }
        private void BuildBaitRow(ObservedPoint p)
        {
            var baits=config.LiveFish.Baits(p);
            var row=U.Row(layerCard,"Fish bait",4);Ui.Size(row,h:30,flexH:0);
            if(baits.Length==1)
            {
                var icon=Ui.Node(row,"Bait icon");Ui.Size(icon,w:26,h:26,flexW:0,flexH:0);
                var img=icon.gameObject.AddComponent<Image>();img.raycastTarget=false;img.preserveAspect=true;
                img.sprite=baits[0].m_itemData?.GetIcon();img.enabled=img.sprite!=null;
            }
            var label=Text(row,L("Bait: ","Наживка: ","Köder: ")+(baits.Length>0?string.Join(", ",baits.Select(BaitName)):
                L("Not specified","Не указана","Nicht angegeben")),TextRole.Body,Tone.Accent,30);U.FitLabel(label);
        }
        private void BuildLayerCard()
        {
            if(!LayerCardOpen)return;
            Remove(ref layerCard);Remove(ref layerScrim);
            layerDistance=layerCardStatus=layerAvailability=layerChecked=layerCoordinates=null;layerDepletionButton=null;layerMemberLabels.Clear();
            var p=layerSelection[layerSelected];bool isFish=LayerCatalog.IsFish(p.Kind),isMonster=LayerCatalog.IsMonster(p.Kind),isLive=LayerCatalog.IsLive(p.Kind);
            layerScrim=Ui.Node(canvas.Root,"Layer card input blocker");Ui.Stretch(layerScrim);
            var overlay=layerScrim.gameObject.AddComponent<Image>();overlay.color=new Color(0,0,0,.14f);overlay.raycastTarget=true;
            bool multiple=layerSelection.Length>1;
            int pages=(layerSelection.Length+LayerCardPageSize-1)/LayerCardPageSize;
            layerCardPage=Mathf.Clamp(layerCardPage,0,pages-1);
            int start=layerCardPage*LayerCardPageSize,rows=Math.Min(LayerCardPageSize,layerSelection.Length-start);
            var heights=isLive?new List<float>{28,24,28,24,30,24,24}:new List<float>{28,24,28,24,24,24,24};
            if(multiple){for(int i=0;i<rows;i++)heights.Add(30);heights.Add(30);}
            heights.AddRange(isLive?new[]{30f,30f,30f}:new[]{30f,30f,30f,30f});
            float h=UiLayout.StackHeight(heights.ToArray()),w=Mathf.Min(440,area.width-24);
            layerCard=Panel("Observed object card",area.center.x-w/2,area.center.y-h/2,w,h);
            var header=U.Row(layerCard,"Layer object",6);Ui.Size(header,h:28,flexH:0);
            var icon=Ui.Node(header,"Resource icon");Ui.Size(icon,w:28,h:28,flexW:0,flexH:0);
            var image=icon.gameObject.AddComponent<Image>();image.raycastTarget=false;image.preserveAspect=true;
            image.sprite=MapLayersView.Icon(p.Kind,out bool item);image.enabled=image.sprite!=null;image.color=item?Color.white:MapLayersView.Tint(p.Kind);
            var title=Text(header,MapLayersView.Name(p.Kind),TextRole.Title,Tone.Accent,28);U.FitLabel(title);
            Text(layerCard,isFish?L("Current fish position","Текущая позиция рыбы","Aktuelle Fischposition"):
                isMonster?L("Current monster position","Текущая позиция монстра","Aktuelle Monsterposition"):
                L("Last known location","Последнее известное место","Zuletzt bekannter Ort"),TextRole.Caption,Tone.Muted,24);
            var coords=U.Row(layerCard,"Object coordinates",4);Ui.Size(coords,h:28,flexH:0);
            layerCoordinates=Text(coords,Pair(LayerPoint(p)),TextRole.Data,Tone.Ink,28);U.FitLabel(layerCoordinates);
            U.CopyButton(coords,()=>LayerAction(point=>{GUIUtility.systemCopyBuffer=CopyPair(LayerPoint(point));Ui.Set(layerCardStatus,L("Coordinates copied","Координаты скопированы","Koordinaten kopiert"));}));
            layerDistance=Text(layerCard,"",TextRole.Data,Tone.Ink,24);
            if(isLive)
            {
                if(isFish)BuildBaitRow(p);
                else layerAvailability=Text(layerCard,MonsterHealthText(p),TextRole.Body,Tone.Accent,30);
                var note=Text(layerCard,L("Goal and pin use a fixed position","Цель и метка фиксируют позицию","Ziel und Markierung sind ortsfest"),TextRole.Caption,Tone.Muted,24);U.FitLabel(note);
            }
            else
            {
                layerAvailability=Text(layerCard,AvailabilityText(p),TextRole.Caption,Tone.Ink,24);
                layerChecked=Text(layerCard,"",TextRole.Caption,Tone.Muted,24);
            }
            layerCardStatus=Text(layerCard,multiple?L("Objects: ","Объектов: ","Objekte: ")+layerSelection.Length:
                isFish?L("Live fish","Активная рыба","Lebender Fisch"):
                isMonster?L("Live monster","Активный монстр","Lebendes Monster"):
                L("Last known state, not live guarantee","Состояние на момент проверки","Zuletzt bekannter Zustand"),TextRole.Caption,Tone.Muted,24);
            if(multiple)
            {
                for(int i=start;i<start+rows;i++)
                {
                    int index=i;var member=layerSelection[i];
                    var row=U.Row(layerCard,"Group member",4);Ui.Size(row,h:30,flexH:0);
                    var button=Button(row,LayerMemberText(member,i==layerSelected),()=>{layerSelected=index;BuildLayerCard();},i==layerSelected);
                    layerMemberLabels[i]=button.GetComponentInChildren<TextMeshProUGUI>();
                }
                var nav=U.Row(layerCard,"Group pages",4);Ui.Size(nav,h:30,flexH:0);
                Button(nav,"‹",()=>{layerCardPage--;BuildLayerCard();}).interactable=layerCardPage>0;
                var number=U.Text(nav,(layerCardPage+1)+" / "+pages,TextRole.Caption,Tone.Muted,TextAlignmentOptions.Center,false);Ui.Size(number.rectTransform,w:60,h:30);
                Button(nav,"›",()=>{layerCardPage++;BuildLayerCard();}).interactable=layerCardPage+1<pages;
            }
            Button(layerCard,L("Set temporary goal","Назначить временную цель","Temporäres Ziel setzen"),()=>LayerAction(point=>{
                if(config.Goal.Set(LayerPoint(point))){CloseLayerCard();UpdateGoalButtons();}
            })).interactable=config.Goal.Ready;
            var actions=U.Row(layerCard,"Object actions",4);Ui.Size(actions,h:30,flexH:0);
            Button(actions,L("Center map","К объекту","Zur Position"),()=>LayerAction(point=>{MapBridge.Center(LayerPoint(point));CloseLayerCard();})).interactable=MapBridge.CanCenter;
            Button(actions,L("Create pin","Создать метку","Markierung erstellen"),()=>LayerAction(point=>{
                var pos=LayerPoint(point);string name=MapLayersView.Name(point.Kind);var pinType=LayerPinType(point.Kind);
                CloseLayerCard();OpenEditor(null,pos,name,pinType);
            })).interactable=MapBridge.CanEdit;
            if(!isLive)layerDepletionButton=Button(layerCard,p.State==ResourceState.Depleted?L("Restore observation","Восстановить объект","Objekt wiederherstellen"):
                L("Mark depleted","Пометить исчерпанным","Als erschöpft markieren"),()=>LayerAction(point=>{
                    if(point.State==ResourceState.Depleted)config.Layers.RestoreAvailability(point);
                    else config.Layers.SetManual(point,true);
                    if(!ResourceAvailability.Visible(point,config.LayerShowDepleted.Value))CloseLayerCard();
                    else BuildLayerCard();
                }),p.State==ResourceState.Depleted);
            Button(layerCard,L("Close","Закрыть","Schließen"),CloseLayerCard);
            if(Player.m_localPlayer!=null)UpdateLayerCardDistance(Player.m_localPlayer.transform.position);
        }
        private void TickLayerCard(Vector3 player)
        {
            try{PollLayerCard(player);}
            catch(Exception e){CloseLayerCard();if(editing)CloseEditor();if(!layerCardWarned){layerCardWarned=true;warn("Map selection: "+e);}}
        }
        internal void CancelGoalPick()
        {
            goalView.CancelPick();UpdateGoalButtons();
        }
        private void UpdateGoalButtons()
        {
            if(goalButton==null)return;
            string key=goalView.Picking+"|"+config.Goal.Active+"|"+config.Goal.Ready;
            if(key==goalUiKey)return;goalUiKey=key;
            U.ApplyAppearance(goalButton,goalView.Picking?ButtonAppearance.Selected:ButtonAppearance.Normal);
            Ui.Set(goalButton.GetComponentInChildren<TextMeshProUGUI>(),goalView.Picking?L("Cancel","Отмена","Abbrechen"):
                config.Goal.Active?L("New goal","Новая цель","Neues Ziel"):L("Goal","Цель","Ziel"));
            goalButton.interactable=config.Goal.Ready;
            goalCenter.interactable=config.Goal.Active&&MapBridge.CanCenter;goalClear.interactable=config.Goal.Active;
        }
        private void TickGoal(bool overControls,Vector3 player)
        {
            try
            {
                goalView.Poll(overControls,config.Goal);
                goalView.Render(U,canvas.Root,area,factor,config.Goal,player);
                UpdateGoalButtons();
            }
            catch(Exception e)
            {
                goalView.Hide();UpdateGoalButtons();
                if(!goalWarned){goalWarned=true;warn("Temporary goal overlay: "+e);}
            }
        }
        private void UpdateMeasureButton()
        {
            if(measureButton==null)return;
            U.ApplyAppearance(measureButton,measure.Active?ButtonAppearance.Selected:ButtonAppearance.Normal);
            Ui.Set(measureButton.GetComponentInChildren<TextMeshProUGUI>(),measure.Active?L("Exit ruler","Выйти","Beenden"):L("Ruler","Линейка","Lineal"));
        }
        private void StopMeasure()
        {
            if(!measure.Active)return;
            measure.Stop();UpdateMeasureButton();
        }
        private void TickMeasure(bool overControls)
        {
            try
            {
                measure.Poll(overControls);
                Ui.Set(measureStatus,measure.Render(U,canvas.Root,area,factor,overControls));
            }
            catch(Exception e)
            {
                StopMeasure();
                if(!measureWarned){measureWarned=true;warn("Map distance measurement: "+e);}
                Ui.Set(measureStatus,L("Unavailable","Недоступно","Nicht verfügbar"));
            }
        }
        private Slider BuildPinScaleSlider(Transform parent,string label,BepInEx.Configuration.ConfigEntry<int> setting,out TextMeshProUGUI value)
        {
            var row=U.Row(parent,"Pin scale "+label,4);Ui.Size(row,h:30,flexH:0);
            var title=Text(row,label,TextRole.Caption,Tone.Ink,30);
            Ui.Size(title.rectTransform,w:94,flexW:0);title.overflowMode=TextOverflowModes.Ellipsis;
            var slider=U.Slider(row,PinScaleMath.Min,PinScaleMath.Max,true,setting.Value,v=>setting.Value=Mathf.RoundToInt(v));
            value=U.Text(row,setting.Value+"%",TextRole.Caption,Tone.Ink,TextAlignmentOptions.MidlineRight,false);
            Ui.Size(value.rectTransform,w:50,h:30,flexW:0,flexH:0);
            return slider;
        }
        private void UpdatePinScaleControls()
        {
            if(iconSlider.interactable!=pinScale.CanIcons)iconSlider.interactable=pinScale.CanIcons;
            if(nameSlider.interactable!=pinScale.CanNames)nameSlider.interactable=pinScale.CanNames;
            if(iconSlider.value!=config.MapIconScale.Value)iconSlider.SetValueWithoutNotify(config.MapIconScale.Value);
            if(nameSlider.value!=config.MapNameScale.Value)nameSlider.SetValueWithoutNotify(config.MapNameScale.Value);
            Ui.Set(iconPercentText,config.MapIconScale.Value+"%");Ui.Set(namePercentText,config.MapNameScale.Value+"%");
        }
        private Vector3? lastCursor;
        private RectTransform InfoRow(string name,float w)=>U.FlatRow(coordinates,name);
        private void FitInfo(TextMeshProUGUI t)=>U.FitLabel(t);
        private static void UpdateSwitch(Toggle t,UiComponents.SwitchControl control)
            =>control.SetState(t!=null&&t.isOn,t!=null&&t.gameObject.activeInHierarchy&&t.interactable);
        private void CopyCursor(Vector3 point)
        {GUIUtility.systemCopyBuffer=CopyPair(point);copiedPoint=point;copiedUntil=Time.unscaledTime+1.5f;}
        private static void ToggleGame(Toggle toggle){if(toggle!=null&&toggle.gameObject.activeInHierarchy&&toggle.interactable)toggle.isOn=!toggle.isOn;}
        private void BuildHints()
        {
            string[] labels={L("Pin  2×LMB","Метка  2×ЛКМ","Markierung  2×LMB"),L("Cross off  LMB","Зачеркнуть  ЛКМ","Abhaken  LMB"),L("Remove  RMB","Удалить  ПКМ","Entfernen  RMB"),L("Ping  MMB","Пинг  СКМ","Ping  MMB"),L("Copy  Ctrl+C","Копировать  Ctrl+C","Kopieren  Ctrl+C"),L("Edit / object  Shift+LMB","Изм. / объект  Shift+ЛКМ","Bearbeiten / Objekt  Shift+LMB"),L("Resource  Alt+LMB","Ресурс  Alt+ЛКМ","Ressource  Alt+LMB"),L("Close  ","Закрыть  ","Schließen  ")+MapBridge.MapKey()};
            float maxWidth=Mathf.Max(150,area.width-ControlsWidth-ScaleWidth-4*Inset-12);
            hints=U.FittedLabel(canvas.Root,"Key hints",string.Join("   ·   ",labels),maxWidth,out var size);
            float w=size.x;hintsHeight=size.y;
            Ui.Place(hints,Vector2.zero,Vector2.zero,area.x+Inset,area.y+Inset,w,hintsHeight);
            blockers.Add(hints);
            float maxScaleX=area.xMax-ControlsWidth-ScaleWidth-2*Inset;
            scaleX=Mathf.Min(maxScaleX,Mathf.Max(area.center.x-ScaleWidth/2,area.x+Inset+w+12));
        }
        private void UpdateScale()
        {
            var a=new Vector3((area.center.x-50)*factor,area.center.y*factor,0);
            var b=new Vector3((area.center.x+50)*factor,area.center.y*factor,0);
            if(!MapBridge.Project(a,out var x)||!MapBridge.Project(b,out var y))return;
            double distance=NavigationMath.Distance(x.x-y.x,x.z-y.z);
            if(distance<=0||double.IsNaN(distance)||double.IsInfinity(distance))return;
            double power=Math.Pow(10,Math.Floor(Math.Log10(distance)));
            double n=distance/power;double nice=(n>=5?5:n>=2?2:1)*power;
            scaleLine.sizeDelta=new Vector2((float)(100*nice/distance),5);
            Ui.Set(scaleText,nice>=1000?(nice/1000).ToString("0.#")+" "+L("km","км","km"):nice.ToString("0.#")+" "+L("m","м","m"));
        }
        private Button TypeButton(Transform parent,Minimap.PinType cat,bool selected,Action action,float size,float iconSize)
            =>U.IconButton(parent,MapBridge.Icon(cat),action,selected?ButtonAppearance.Selected:ButtonAppearance.Normal,size,iconSize,Cat(cat));
        private void BuildSelector()
        {
            Remove(ref selector);
            const float w=76;
            // Keep the selector clear of the taller bottom-right controls
            // and leave room for wrapped category chips at smaller UI sizes.
            float lower=area.y+Inset+ControlsHeight+8;
            float upper=area.yMax-120;
            float button=Mathf.Clamp(Mathf.Floor((upper-lower-2*PanelPad-24-5*PanelGap)/5),32,48);
            float h=UiLayout.StackHeight(new float[]{24,button,button,button,button,button});
            selector=Panel("Pin types",area.xMax-w-Inset,Mathf.Max(lower,area.center.y-h/2),w,h);
            var label=Text(selector,L("PIN","МЕТКА","PIN"),TextRole.Caption,Tone.Accent,24);
            label.alignment=TextAlignmentOptions.Center;
            foreach(var cat in MapBridge.Standard)
                TypeButton(selector,cat,MapBridge.SelectedType==cat,()=>{MapBridge.SelectType(cat);selectorKey="";},button,Mathf.Min(32,button-12));
        }
        private void BuildFilters(List<Minimap.PinData> all)
        {
            foreach(var r in filterButtons)blockers.Remove(r);
            filterButtons.Clear();Remove(ref filters);
            float left=area.x+InfoWidth+2*Inset,right=area.xMax-Inset,top=area.yMax-Inset;
            filters=Ui.Node(canvas.Root,"Pin categories");
            Ui.Place(filters,Vector2.zero,Vector2.zero,0,0,0,0);
            float x=left,y=top-31;
            foreach(var cat in Categories)
            {
                string label=Cat(cat)+" "+all.Count(p=>p.m_type==cat);
                bool on=CategoryVisible(cat);
                var b=U.Chip(filters,label,on,()=>ToggleCategory(cat));
                float w=((RectTransform)b.transform).GetComponent<LayoutElement>().preferredWidth;
                if(x+w>right&&x>left){x=left;y-=35;}
                var r=(RectTransform)b.transform;Ui.Place(r,Vector2.zero,Vector2.zero,x,y,w,31);
                b.interactable=MapBridge.CanFilter;blockers.Add(r);filterButtons.Add(r);x+=w+5;
            }
        }
        private void BuildList()
        {
            Remove(ref list);
            if(!config.MapPicker.Value)return;
            if(layersOpen)return;
            float w=Mathf.Min(340,area.width-24);
            var cats=new List<int>{-1};cats.AddRange(available.Where(p=>p.m_save).Select(p=>(int)p.m_type).Distinct().OrderBy(i=>i));if(available.Any(p=>!p.m_save))cats.Add(-2);
            if(!cats.Contains(category)){category=-1;page=0;}
            var filtered=available.Where(p=>category==-1||(category==-2?!p.m_save:(p.m_save&&(int)p.m_type==category)))
                .OrderBy(p=>GamePins.Name(p),StringComparer.CurrentCultureIgnoreCase).ThenBy(GamePins.Key,StringComparer.Ordinal).ToList();
            int rowsPerPage=Mathf.Clamp(Mathf.FloorToInt((area.height-InfoHeight-3*Inset-hintsHeight-2*PanelPad-3*30-3*PanelGap-10)/(30+PanelGap)),1,PageSize);
            int pages=Math.Max(1,(filtered.Count+rowsPerPage-1)/rowsPerPage);page=Mathf.Clamp(page,0,pages-1);
            var items=filtered.Skip(page*rowsPerPage).Take(rowsPerPage).ToArray();
            float h=StackHeight(expanded?3+Math.Max(1,items.Length):1,30);
            list=Panel("Map targets",area.x+Inset,area.y+Inset+hintsHeight+PanelGap+4,w,h);
            var header=U.Row(list,"Pin tools",4);Ui.Size(header,h:30,flexH:0);
            Button(header,(expanded?"− ":"+ ")+L("Map pins","Метки карты","Kartenmarkierungen")+" · "+available.Count,()=>{expanded=!expanded;if(expanded){layersOpen=false;layersKey="";}dirty=true;});
            var search=Button(header,L("Search","Поиск","Suche"),()=>OpenTool(1));Ui.Size((RectTransform)search.transform,w:76,flexW:0);search.interactable=MapBridge.CanCenter;
            var coords=Button(header,"X/Z",()=>OpenTool(2));Ui.Size((RectTransform)coords.transform,w:44,flexW:0);coords.interactable=MapBridge.CanCenter;
            if(!expanded)return;
            var catLabel=category==-1?L("All","Все","Alle"):category==-2?L("Farms","Фермы","Farmen"):Cat((Minimap.PinType)category);
            Button(list,L("Category: ","Категория: ","Kategorie: ")+catLabel,()=>{category=cats[(cats.IndexOf(category)+1)%cats.Count];page=0;dirty=true;});
            if(items.Length==0)Text(list,L("No pins in category","Нет меток в категории","Keine Markierungen"),TextRole.Caption,Tone.Muted,30);
            foreach(var pin in items)BuildPinRow(list,pin,false);
            var navigation=U.Row(list,"Pages",4);Ui.Size(navigation,h:30,flexH:0);
            var prev=Button(navigation,"‹",()=>{page=Math.Max(0,page-1);dirty=true;});prev.interactable=page>0;
            var number=U.Text(navigation,(page+1)+" / "+pages,TextRole.Caption,Tone.Muted,TextAlignmentOptions.Center,false);Ui.Size(number.rectTransform,w:60,h:30);
            var next=Button(navigation,"›",()=>{page=Math.Min(pages-1,page+1);dirty=true;});next.interactable=page+1<pages;
        }
        private void BuildPinRow(Transform parent,Minimap.PinData pin,bool inSearch)
        {
            var row=U.Row(parent,"Pin",4);Ui.Size(row,h:30,flexH:0);
            string key=GamePins.Key(pin);bool selected=store.Contains(key);
            var track=Button(row,selected?"✓":"○",()=>{store.Toggle(key);dirty=true;searchDirty=true;},selected);
            Ui.Size((RectTransform)track.transform,w:32,flexW:0);track.interactable=store.Ready;
            string name=GamePins.Name(pin);
            if(inSearch)name+=" · "+(pin.m_save?Cat(pin.m_type):L("Farm","Ферма","Farm"));
            var label=Button(row,name,()=>{if(inSearch)ShowResult(pin);else MapBridge.Center(pin.m_pos);});
            label.interactable=MapBridge.CanCenter;
            if(inSearch)
            {
                var t=label.GetComponentInChildren<TextMeshProUGUI>();t.enableAutoSizing=true;t.fontSizeMin=10;t.fontSizeMax=U.M.Body;t.overflowMode=TextOverflowModes.Ellipsis;
            }
            var edit=Button(row,MapBridge.OwnEditable(pin)?L("Edit","Изм.","Edit"):L("Info","Инфо","Info"),()=>{
                if(inSearch)
                {
                    if(!Active||toolMode!=1||editing||LayerCardOpen)return;
                    CloseTool();resumeSearchAfterEdit=true;
                }
                OpenEditor(pin,pin.m_pos);
            });
            Ui.Size((RectTransform)edit.transform,w:54,flexW:0);
        }
        private void OpenTool(int mode)
        {
            if(!Active||editing||toolMode!=0||LayerCardOpen||!MapBridge.CanCenter)return;
            StopMeasure();CancelGoalPick();toolMode=mode;toolDraft="";searchPage=0;BuildTool();
            if(toolInput!=null)toolInput.ActivateInputField();
        }
        private void CloseTool()
        {
            toolMode=0;toolInput=null;toolResults=null;toolStatus=null;
            Remove(ref toolDialog);Remove(ref scrim);
        }
        private void BuildTool()
        {
            Remove(ref toolDialog);Remove(ref scrim);
            scrim=Ui.Node(canvas.Root,"Map tool input blocker");Ui.Stretch(scrim);
            var overlay=scrim.gameObject.AddComponent<Image>();overlay.color=new Color(0,0,0,.14f);overlay.raycastTarget=true;
            bool search=toolMode==1;
            float w=Mathf.Min(440,area.width-24);
            float h=search?UiLayout.StackHeight(new float[]{28,36,24,UiLayout.StackHeight(SearchPageSize,30,0,PanelGap)+36,30}):
                UiLayout.StackHeight(new float[]{28,24,36,30,30});
            toolDialog=Panel("Map tool",area.center.x-w/2,area.center.y-h/2,w,h);
            Text(toolDialog,search?L("Find a pin","Поиск меток","Markierungen suchen"):L("Go to coordinates","Переход к координатам","Zu Koordinaten"),TextRole.Title,Tone.Accent,28);
            if(!search)Text(toolDialog,L("X, Z — move map only","X, Z — только перемещение карты","X, Z — nur Karte verschieben"),TextRole.Caption,Tone.Muted,24);
            toolInput=U.TextInput(toolDialog,toolDraft,v=>{
                toolDraft=v;
                if(search){searchPage=0;searchDirty=true;}
                else if(toolStatus!=null)Ui.Set(toolStatus,"");
            },search?L("Enter pin name…","Введите название метки…","Markierungsname eingeben…"):"-1234, 5678");
            if(search)
            {
                toolStatus=Text(toolDialog,"",TextRole.Caption,Tone.Muted,24);
                toolResults=U.Stack(toolDialog,"Search results",0,PanelGap);
                Ui.Size(toolResults,h:UiLayout.StackHeight(SearchPageSize,30,0,PanelGap)+36,flexW:1,flexH:0);
                searchDirty=true;searchRevision="";
                Button(toolDialog,L("Close","Закрыть","Schließen"),CloseTool);
            }
            else
            {
                toolStatus=Text(toolDialog,"",TextRole.Caption,Tone.Warning,30);
                var actions=U.Row(toolDialog,"Actions",PanelGap);Ui.Size(actions,h:30,flexH:0);
                Button(actions,L("Go","Перейти","Los"),JumpCoordinates);
                var setGoal=Button(actions,L("Set goal","Назначить цель","Ziel setzen"),()=>JumpCoordinates(true));
                setGoal.interactable=config.Goal.Ready;
                Button(actions,L("Cancel","Отмена","Abbrechen"),CloseTool);
                toolInput.onSubmit.AddListener(_=>JumpCoordinates());
            }
        }
        private void JumpCoordinates()=>JumpCoordinates(false);
        private void JumpCoordinates(bool setGoal)
        {
            if(!Active||toolMode!=2)return;
            if(!MapSearchMath.TryCoordinates(toolDraft,out float x,out float z))
            {Ui.Set(toolStatus,L("Enter X and Z, e.g. -1234, 5678","Введите X и Z, например -1234, 5678","X und Z eingeben, z. B. -1234, 5678"));return;}
            try
            {
                var point=new Vector3(x,0,z);
                if(setGoal&&!config.Goal.Set(point))return;
                MapBridge.Center(point);CloseTool();
            }
            catch(Exception e){warn("Coordinate navigation: "+e);Ui.Set(toolStatus,L("Cannot center map","Не удалось переместить карту","Karte kann nicht zentriert werden"));}
        }
        private void ShowResult(Minimap.PinData pin)
        {
            if(!Active||toolMode!=1||pin==null)return;
            try
            {
                // A result click explicitly shows its category. Typing and
                // cancellation never alter category visibility.
                if(!CategoryVisible(pin.m_type))ToggleCategory(pin.m_type);
                MapBridge.Center(pin.m_pos);CloseTool();
            }
            catch(Exception e){warn("Pin search navigation: "+e);}
        }
        private void RefreshSearch(string revision)
        {
            if(toolMode!=1||toolResults==null||(!searchDirty&&searchRevision==revision))return;
            searchDirty=false;searchRevision=revision;
            var matches=available.Where(p=>p!=null&&MapSearchMath.Matches(GamePins.Name(p),toolDraft))
                .OrderBy(p=>GamePins.Name(p),StringComparer.CurrentCultureIgnoreCase).ThenBy(GamePins.Key,StringComparer.Ordinal).ToList();
            int pages=Math.Max(1,(matches.Count+SearchPageSize-1)/SearchPageSize);
            searchPage=Mathf.Clamp(searchPage,0,pages-1);
            Ui.Set(toolStatus,L("Results: ","Найдено: ","Ergebnisse: ")+matches.Count+" · "+L("click to show","нажми, чтобы показать","zum Anzeigen klicken"));
            Ui.Clear(toolResults);
            foreach(var pin in matches.Skip(searchPage*SearchPageSize).Take(SearchPageSize))
                BuildPinRow(toolResults,pin,true);
            if(matches.Count==0)Text(toolResults,L("No matching pins","Ничего не найдено","Keine passenden Markierungen"),TextRole.Caption,Tone.Muted,30);
            var nav=U.Row(toolResults,"Search pages",4);Ui.Size(nav,h:30,flexH:0);
            var prev=Button(nav,"‹",()=>{searchPage--;searchDirty=true;});prev.interactable=searchPage>0;
            var n=U.Text(nav,(searchPage+1)+" / "+pages,TextRole.Caption,Tone.Muted,TextAlignmentOptions.Center,false);Ui.Size(n.rectTransform,w:60,h:30);
            var next=Button(nav,"›",()=>{searchPage++;searchDirty=true;});next.interactable=searchPage+1<pages;
        }
        private void OpenEditor(Minimap.PinData pin,Vector3 point,string initialName=null,Minimap.PinType? initialType=null)
        {
            if(editing||toolMode!=0||LayerCardOpen)return;
            StopMeasure();CancelGoalPick();target=pin;newPin=pin==null;editing=true;position=point;
            editorEditable=newPin||MapBridge.OwnEditable(pin)&&MapBridge.CanEdit;editorError="";nameInput=null;
            type=pin==null?(initialType??MapBridge.SelectedType):pin.m_type;
            draft=pin?.m_name??initialName??"";originalKey=pin==null?"":GamePins.Key(pin);
            tracked=pin!=null&&store.Contains(originalKey);done=pin!=null&&pin.m_checked;
            draftColor=pin!=null&&MapBridge.OwnEditable(pin)?config.Colors.Get(originalKey):0;
            BuildEditor();
        }
        private void CloseEditor()
        {
            editing=false;nameInput=null;target=null;editorEditable=false;editorError="";Remove(ref editor);Remove(ref scrim);dirty=true;searchDirty=true;
            bool resume=resumeSearchAfterEdit;resumeSearchAfterEdit=false;
            if(resume&&Active){toolMode=1;BuildTool();}
        }
        private static string ColorName(int id)
        {
            switch(id)
            {
                case 1:return L("Red","Красный","Rot");
                case 2:return L("Orange","Оранжевый","Orange");
                case 3:return L("Yellow","Жёлтый","Gelb");
                case 4:return L("Green","Зелёный","Grün");
                case 5:return L("Blue","Голубой","Blau");
                case 6:return L("Purple","Фиолетовый","Violett");
                case 7:return L("Turquoise","Бирюзовый","Türkis");
                default:return L("Default","Стандартный","Standard");
            }
        }
        private void BuildColorPicker(Transform parent)
        {
            Text(parent,L("Color: ","Цвет: ","Farbe: ")+ColorName(draftColor),TextRole.Caption,Tone.Muted,24);
            var row=U.Row(parent,"Pin colors",4);Ui.Size(row,h:30,flexH:0);
            for(int i=0;i<PinPalette.Count;i++)
            {
                int id=i;
                var button=Button(row,id==0?"—":"",()=>{draftColor=id;BuildEditor();},draftColor==id);
                Ui.Size((RectTransform)button.transform,w:36,h:30,flexW:0,flexH:0);
                button.interactable=config.Colors.Ready;
                if(id!=0)
                {
                    var swatch=Ui.Node(button.transform,"Color");
                    Ui.Place(swatch,new Vector2(.5f,.5f),new Vector2(.5f,.5f),0,0,20,16);
                    var image=swatch.gameObject.AddComponent<Image>();image.color=PinColors.Tint(id);image.raycastTarget=false;
                }
            }
        }
        // Snapshot the actual input before any UI rebuild (color/type switches,
        // resolution/theme changes). Ignore events from a destroyed field.
        private void CaptureEditorName()
        {
            if(editing&&nameInput!=null)draft=PinEditName.Latest(draft,nameInput.text);
            nameInput=null;
        }
        private void BuildEditor()
        {
            CaptureEditorName();
            Remove(ref editor);Remove(ref scrim);
            scrim=Ui.Node(canvas.Root,"Editor input blocker");Ui.Stretch(scrim);
            var overlay=scrim.gameObject.AddComponent<Image>();overlay.color=new Color(0,0,0,.14f);overlay.raycastTarget=true;
            bool editable=editorEditable;
            float w=Mathf.Min(380,area.width-24),h=editable?UiLayout.StackHeight(new float[]{28,24,36,42,20,24,30,30,30,30}):2*PanelPad+28+24+28+30+30+4*PanelGap;
            if(!string.IsNullOrEmpty(editorError))h+=28+PanelGap;
            editor=Panel("Pin editor",area.center.x-w/2,area.center.y-h/2,w,h);
            editor.SetAsLastSibling();
            Text(editor,newPin?L("New pin","Новая метка","Neue Markierung"):editable?L("Edit pin","Редактирование метки","Markierung bearbeiten"):L("Pin information","Информация о метке","Markierungsinfo"),TextRole.Title,Tone.Accent,28);
            Text(editor,Pair(position),TextRole.Data,Tone.Muted,24);
            if(editable)
            {
                TMP_InputField field=null;
                field=U.TextInput(editor,draft,v=>{if(editing&&nameInput==field)draft=v;},
                    L("Enter pin name…","Введите название метки…","Markierungsname eingeben…"));
                nameInput=field;
                var icons=U.Row(editor,"Standard types",4);Ui.Size(icons,h:42,flexH:0);
                foreach(var cat in MapBridge.Standard)
                    TypeButton(icons,cat,type==cat,()=>{type=cat;BuildEditor();},42,28);
                Text(editor,Cat(type),TextRole.Caption,Tone.Muted,20);
                BuildColorPicker(editor);
                Button(editor,(done?"✓ ":"○ ")+L("Crossed out","Зачёркнута","Abgehakt"),()=>{done=!done;BuildEditor();},done);
            }
            else Text(editor,GamePins.Name(target),TextRole.Body,Tone.Ink,28);
            var track=Button(editor,(tracked?"✓ ":"○ ")+L("Show on compass","Показывать на компасе","Auf Kompass anzeigen"),()=>{tracked=!tracked;BuildEditor();},tracked);track.interactable=store.Ready;
            if(!string.IsNullOrEmpty(editorError))Text(editor,editorError,TextRole.Caption,Tone.Accent,28);
            var row=U.Row(editor,"Actions",5);Ui.Size(row,h:30,flexH:0);
            Button(row,L("Save","Сохранить","Speichern"),SaveEditor);
            Button(row,L("Cancel","Отмена","Abbrechen"),CloseEditor);
        }
        private void EditorFailed(string reason)
        {
            warn("Pin editor: "+reason);
            editorError=L("Pin could not be saved","Не удалось сохранить метку","Markierung konnte nicht gespeichert werden");
            BuildEditor();
        }
        private void SaveEditor()
        {
            if(!Active||!editing)return;
            try
            {
                Minimap.PinData pin=target;
                draft=PinEditName.Latest(draft,nameInput!=null?nameInput.text:null);
                string name=PinEditName.Clean(draft);
                if(newPin)
                {
                    pin=MapBridge.Create(position,type,name,done);
                    // Commit visibility only after native creation succeeds,
                    // using the final saved type, not the initial selection.
                    if(pin!=null)
                    {
                        categoryState.EnableAfterCreate((int)pin.m_type,true);
                        MapBridge.ApplyFilters(categoryState);
                        filterKey="";dirty=true;
                    }
                }
                else if(editorEditable&&!MapBridge.Edit(pin,type,name,done,warn))
                {EditorFailed("The saved native pin is no longer editable or the requested icon is unavailable.");return;}
                if(pin==null){EditorFailed("Native pin unavailable.");return;}
                string key=GamePins.Key(pin);
                if(newPin)store.Set(key,tracked);else store.Replace(originalKey,key,tracked);
                if(MapBridge.OwnEditable(pin))
                    config.Colors.Commit(newPin?null:originalKey,key,draftColor);
                CloseEditor();
            }
            catch(Exception e){EditorFailed(e.Message);}
        }
        internal bool Render(List<Minimap.PinData> pins,Vector3 player)
        {
            if(broken)return false;
            try
            {
                if(!MapBridge.TryRect(out var screen)){Hide();return false;}
                if(canvas==null)canvas=new UiCanvas("Navigation world map",MapLayer.ControlsOrder,true);
                factor=canvas.Scale(ModCore.InterfaceScale*config.MapScale.Value/100f);
                area=new Rect(screen.x/factor,screen.y/factor,screen.width/factor,screen.height/factor);
                // Keep the layout usable on a small screen or large Core scale.
                if(area.width<720||area.height<630){Hide();return false;}
                if(!chrome.Apply(Minimap.instance)){Hide();return false;}
                if(!mapLayer.Apply(Minimap.instance))
                {
                    if(!layerWarned){warn("Native large map cannot be safely promoted; restoring vanilla map.");layerWarned=true;}
                    Hide();return false;
                }
                canvas.Visible(true);
                // Keep lower Core windows visible but prevent them from
                // receiving clicks while the map is the active surface.
                canvas.SetModal(true);available=pins;
                PrepareFilters();SuppressHud(Hud.instance);
                string frame=ModCore.Revision+"|"+area+"|"+config.MapScale.Value;
                if(frameKey!=frame||coordinates==null){BuildFrame();frameKey=frame;}
                bool overControls=OverControls();
                if(!overControls&&MapBridge.TryCursor(out var point))
                {
                    lastCursor=point;
                    if(!TextFocused&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl))&&Input.GetKeyDown(KeyCode.C))CopyCursor(point);
                }
                Ui.Set(clockText,L("WORLD MAP","КАРТА МИРА","WELTKARTE")+"  |  "+MapBridge.Clock());
                Ui.Set(biomeText,L("Biome: ","Местность: ","Biom: ")+MapBridge.Biome());
                Ui.Set(playerText,L("Player: ","Игрок: ","Spieler: ")+Pair(player));
                Ui.Set(cursorText,Time.unscaledTime<copiedUntil&&copiedPoint.HasValue?"✓ "+Pair(copiedPoint.Value):L("Cursor: ","Курсор: ","Zeiger: ")+(lastCursor.HasValue?Pair(lastCursor.Value):"—"));
                UpdateSwitch(chrome.Public,publicSwitch);
                UpdateSwitch(chrome.Shared,sharedSwitch);
                string sk=MapBridge.SelectedType.ToString();
                if(selector==null||selectorKey!=sk){BuildSelector();selectorKey=sk;}
                UpdateScale();
                var all=GamePins.ReadAll();
                pinScale.Apply(mapLayer.Root,all,config.MapIconScale.Value,config.MapNameScale.Value);
                pinColors.Apply(mapLayer.Root,all,config.Colors);
                UpdatePinScaleControls();
                string fk=string.Join("|",Categories.Select(t=>all.Count(p=>p.m_type==t)+":"+CategoryVisible(t)));
                if(filters==null||filterKey!=fk){BuildFilters(all);filterKey=fk;}
                string lk=config.MapPicker.Value+"|"+store.Ready+"|"+expanded+"|"+page+"|"+category+"|"+
                    string.Join(";",available.Select(p=>GamePins.Key(p)+":"+store.Contains(GamePins.Key(p))));
                if(dirty||listKey!=lk){BuildList();listKey=lk;dirty=false;}
                RefreshSearch(lk+"|"+ModCore.Revision);
                TickMeasure(OverControls());
                TickGoal(OverControls(),player);
                UpdateLayers();
                UpdateFarmSectors();
                TickLayerCard(player);
                if(layerScrim!=null)layerScrim.SetAsLastSibling();
                if(layerCard!=null)layerCard.SetAsLastSibling();
                if(scrim!=null)scrim.SetAsLastSibling();
                if(editor!=null)editor.SetAsLastSibling();
                if(toolDialog!=null)toolDialog.SetAsLastSibling();
                return true;
            }
            catch(Exception e){warn("Enhanced map disabled for this session: "+e);broken=true;Hide();return false;}
        }
        internal void Hide()
        {
            CloseLayerCard();
            resumeSearchAfterEdit=false;
            if(editing)CloseEditor();
            if(toolMode!=0)CloseTool();
            StopMeasure();goalView.Hide();layersView.Hide();farmSectorView.Hide();UpdateGoalButtons();
            lastCursor=null;copiedPoint=null;copiedUntil=0;canvas?.Visible(false);pinScale.Restore();pinColors.Restore();worldHud.Restore();mapLayer.Restore();chrome.Restore();
            if(!config.EnhancedMap.Value||Player.m_localPlayer==null||Minimap.instance==null||broken)ResetFilters();
        }
        public void Dispose(){Hide();ResetFilters();pinScale.Dispose();pinColors.Dispose();worldHud.Dispose();mapLayer.Dispose();chrome.Dispose();hooks.Dispose();canvas?.Dispose();}
    }
}

