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
        private TextMeshProUGUI playerText,cursorText,clockText,biomeText,scaleText,publicText,sharedText;
        private readonly VanillaMapChrome chrome=new VanillaMapChrome();
        private string selectorKey="";
        private float copiedUntil;
        private Vector3? copiedPoint;
        private Button publicButton,sharedButton;
        private Image publicSwitch,sharedSwitch;
        private RectTransform publicKnob,sharedKnob;
        private readonly List<RectTransform> filterButtons=new List<RectTransform>();
        private TMP_InputField nameInput;
        private readonly List<RectTransform> blockers=new List<RectTransform>();
        private List<Minimap.PinData> available=new List<Minimap.PinData>();
        private bool expanded,editing,newPin,tracked,done,dirty=true,broken;
        private int page,category=-1;
        private string frameKey="",filterKey="",listKey="",draft="",originalKey="";
        private Minimap.PinData target;
        private Minimap.PinType type;
        private Vector3 position;
        private Rect area;
        private float factor;
        private const int PageSize=6;
        private const int PanelPad=12, PanelGap=6;
        private const float InfoWidth=332, InfoHeight=186, ControlsWidth=310, ScaleWidth=178, Inset=12;
        private float hintsHeight,scaleX;
        private float StackHeight(int count,float rowHeight)=>2*PanelPad+count*rowHeight+Math.Max(0,count-1)*PanelGap;
        private static readonly Minimap.PinType[] Categories={
            Minimap.PinType.Icon0,Minimap.PinType.Icon1,Minimap.PinType.Icon2,Minimap.PinType.Icon3,Minimap.PinType.Icon4,Minimap.PinType.Boss,Minimap.PinType.Death};
        private static string L(string en,string ru,string de)=>NavigationPlugin.L(en,ru,de);
        private Ui U=>ModCore.UI;
        internal WorldMapView(NavigationPlugin config,TrackingStore store,Action<string> warn)
        {this.config=config;this.store=store;this.warn=warn;hooks=new MapHooks(this,warn);}
        internal bool TextFocused=>editing&&nameInput!=null&&nameInput.isFocused&&canvas!=null&&canvas.Root.gameObject.activeInHierarchy;
        internal void Invalidate(){dirty=true;}
        private bool Active=>!broken&&canvas!=null&&canvas.Root.gameObject.activeInHierarchy&&GamePins.Large&&config.EnhancedMap.Value&&!ModCore.SettingsOpen;
        internal bool BlockPointer()
        {
            if(!Active)return false;
            if(editing)return true;
            foreach(var r in blockers)if(r!=null&&r.gameObject.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint(r,Input.mousePosition))return true;
            return false;
        }
        internal bool BeginAtCursor()
        {
            try
            {
                if(!Active||editing||!MapBridge.CanEdit||!MapBridge.IsStandard(MapBridge.SelectedType))return false;
                if(!MapBridge.TryCursor(out var point))return false;
                // Do not change the vanilla click / check behavior of existing pins.
                if(GamePins.UnderCursor(GamePins.ReadAll())!=null)return false;
                OpenEditor(null,point);return true;
            }
            catch(Exception e)
            {
                warn("Map double click fell back to vanilla: "+e.Message);
                CloseEditor();return false;
            }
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
            var r=U.Panel(canvas.Root,name,Surface.Window,1,true);
            Ui.Place(r,Vector2.zero,Vector2.zero,x,y,w,h);
            U.Vertical(r,PanelPad,PanelGap);blockers.Add(r);return r;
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
            var b=U.Button(parent,label,action,selected);
            Ui.Size((RectTransform)b.transform,h:30,flexH:0);
            return b;
        }
        private static string Pair(Vector3 v)=>"X "+v.x.ToString("0")+"   Z "+v.z.ToString("0");
        private static string CopyPair(Vector3 v)=>v.x.ToString("0",System.Globalization.CultureInfo.InvariantCulture)+", "+v.z.ToString("0",System.Globalization.CultureInfo.InvariantCulture);
        private void Rail(Transform parent,float x,float y,float w,float h,Color color)
        {
            var edge=Ui.Node(parent,"Frame rail");
            Ui.Place(edge,Vector2.zero,Vector2.zero,x,y,w,h);
            var im=edge.gameObject.AddComponent<Image>();im.color=color;im.raycastTarget=false;
        }
        private void Ring(Transform root,float x,float y,float w,float h,float thickness,Color color)
        {
            Rail(root,x,y,w,thickness,color);
            Rail(root,x,y+h-thickness,w,thickness,color);
            Rail(root,x,y+thickness,thickness,h-2*thickness,color);
            Rail(root,x+w-thickness,y+thickness,thickness,h-2*thickness,color);
        }
        private void Border()
        {
            var frame=Ui.Node(canvas.Root,"Map frame");
            Ui.Place(frame,Vector2.zero,Vector2.zero,area.x,area.y,area.width,area.height);
            Ring(frame,-10,-10,area.width+20,area.height+20,12,U.C(Tone.Well));
            Ring(frame,-9,-9,area.width+18,area.height+18,2,U.C(Tone.Border));
            Ring(frame,-3,-3,area.width+6,area.height+6,2,U.C(Tone.Accent));
        }
        private void BuildFrame()
        {
            Ui.Clear(canvas.Root);blockers.Clear();filterButtons.Clear();
            coordinates=filters=controls=list=editor=scrim=selector=hints=scaleBar=null;nameInput=null;selectorKey="";
            Border();
            float w=InfoWidth;
            float top=area.yMax-Inset;
            coordinates=Panel("Map information",area.x+Inset,top-InfoHeight,w,InfoHeight);
            var title=InfoRow("World clock",w);
            clockText=Text(title,"",TextRole.Body,Tone.Accent,26);FitInfo(clockText);
            var biome=InfoRow("Biome",w);biomeText=Text(biome,"",TextRole.Body,Tone.Ink,26);FitInfo(biomeText);
            var player=InfoRow("Player coordinates",w);
            playerText=Text(player,"",TextRole.Data,Tone.Ink,26);FitInfo(playerText);
            CopyButton(player,()=>{if(Player.m_localPlayer!=null){GUIUtility.systemCopyBuffer=CopyPair(Player.m_localPlayer.transform.position);}});
            var cursor=InfoRow("Cursor coordinates",w);
            cursorText=Text(cursor,"",TextRole.Data,Tone.Ink,26);FitInfo(cursorText);
            CopyButton(cursor,()=>{if(lastCursor.HasValue)CopyCursor(lastCursor.Value);});
            float cw=ControlsWidth;
            controls=Panel("Map controls",area.xMax-cw-Inset,area.y+Inset,cw,StackHeight(3,34));
            publicButton=Switch(controls,L("Visible to other players","Виден другим игрокам","Für andere sichtbar"),()=>ToggleGame(chrome.Public),out publicText,out publicSwitch,out publicKnob);
            sharedButton=Switch(controls,L("Cartography table","Стол картографа","Kartentisch"),()=>ToggleGame(chrome.Shared),out sharedText,out sharedSwitch,out sharedKnob);
            var row=U.Row(controls,"Controls",PanelGap);Ui.Size(row,h:34,flexH:0);
            var minus=Button(row,"−",()=>MapBridge.ChangeZoom(1.25f));Ui.Size((RectTransform)minus.transform,w:42,flexW:0);minus.interactable=MapBridge.CanZoom;
            var plus=Button(row,"+",()=>MapBridge.ChangeZoom(.8f));Ui.Size((RectTransform)plus.transform,w:42,flexW:0);plus.interactable=MapBridge.CanZoom;
            var center=Button(row,L("To player","К игроку","Zum Spieler"),()=>{if(Player.m_localPlayer!=null)MapBridge.Center(Player.m_localPlayer.transform.position);});center.interactable=MapBridge.CanCenter;
            BuildHints();
            scaleBar=U.Panel(canvas.Root,"Map scale",Surface.Window,1);
            Ui.Place(scaleBar,Vector2.zero,Vector2.zero,scaleX,area.y+Inset,ScaleWidth,32);
            blockers.Add(scaleBar);
            scaleLine=Ui.Node(scaleBar,"Scale line");Ui.Place(scaleLine,Vector2.zero,Vector2.zero,10,13,100,5);
            var line=scaleLine.gameObject.AddComponent<Image>();line.color=U.C(Tone.Accent);line.raycastTarget=false;
            scaleText=U.Text(scaleBar,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.MidlineRight,false);
            Ui.Stretch(scaleText.rectTransform,108,0,7,0);scaleText.overflowMode=TextOverflowModes.Overflow;
            filterKey=listKey="";dirty=true;
            if(editing)BuildEditor();
        }
        private Vector3? lastCursor;
        private RectTransform InfoRow(string name,float w)
        {
            var r=Ui.Node(coordinates,name);
            var bg=r.gameObject.AddComponent<Image>();bg.color=U.C(Tone.Well);bg.raycastTarget=true;
            Ui.Size(r,h:36,flexW:1,flexH:0);U.Horizontal(r,6,5);return r;
        }
        private void FitInfo(TextMeshProUGUI t)
        {
            Ui.Size(t.rectTransform,w:0,flexW:1);
            t.enableAutoSizing=true;t.fontSizeMin=10;t.fontSizeMax=U.M.Body;
            t.overflowMode=TextOverflowModes.Ellipsis;
        }
        private Button Switch(Transform parent,string label,Action action,out TextMeshProUGUI text,out Image track,out RectTransform knob)
        {
            var b=Button(parent,label,action);Ui.Size((RectTransform)b.transform,h:34,flexH:0);
            text=b.GetComponentInChildren<TextMeshProUGUI>();
            Ui.Stretch(text.rectTransform,56,1,7,1);
            text.alignment=TextAlignmentOptions.MidlineLeft;
            var r=Ui.Node(b.transform,"Switch outline");Ui.Place(r,new Vector2(0,.5f),new Vector2(0,.5f),8,0,38,20);
            var outline=r.gameObject.AddComponent<Image>();outline.color=U.C(Tone.Border);outline.raycastTarget=false;
            var inner=Ui.Node(r,"Switch track");Ui.Stretch(inner,1,1,1,1);
            track=inner.gameObject.AddComponent<Image>();track.raycastTarget=false;
            knob=Ui.Node(r,"Switch knob");Ui.Place(knob,new Vector2(0,.5f),new Vector2(0,.5f),3,0,14,14);
            var im=knob.gameObject.AddComponent<Image>();im.color=U.C(Tone.Ink);im.raycastTarget=false;
            return b;
        }
        private void UpdateSwitch(Toggle t,Button b,Image track,RectTransform knob)
        {
            bool on=t!=null&&t.isOn;
            b.interactable=t!=null&&t.gameObject.activeInHierarchy&&t.interactable;
            track.color=on?Color.Lerp(U.C(Tone.Well),U.C(Tone.Success),.36f):U.C(Tone.Well);
            knob.anchoredPosition=new Vector2(on?21:3,0);
            knob.GetComponent<Image>().color=U.C(on?Tone.Ink:Tone.Muted);
        }
        private void CopyButton(Transform parent,Action action)
        {
            var b=Button(parent,"",action);Ui.Size((RectTransform)b.transform,w:30,h:27,flexW:0);
            // Two overlapping sheets, using native Unity images and theme colors.
            for(int i=0;i<2;i++)
            {
                var sheet=Ui.Node(b.transform,"Copy sheet");
                Ui.Place(sheet,new Vector2(.5f,.5f),new Vector2(.5f,.5f),i==0?-2:2,i==0?2:-2,11,14);
                var im=sheet.gameObject.AddComponent<Image>();im.color=U.C(Tone.Muted);im.raycastTarget=false;
                var inside=U.Panel(sheet,"Paper",Surface.Button,1,false);Ui.Stretch(inside,1,1,1,1);
            }
        }
        private void CopyCursor(Vector3 point)
        {GUIUtility.systemCopyBuffer=CopyPair(point);copiedPoint=point;copiedUntil=Time.unscaledTime+1.5f;}
        private static void ToggleGame(Toggle toggle){if(toggle!=null&&toggle.gameObject.activeInHierarchy&&toggle.interactable)toggle.isOn=!toggle.isOn;}
        private void BuildHints()
        {
            string[] labels={L("Pin  2×LMB","Метка  2×ЛКМ","Markierung  2×LMB"),L("Cross off  LMB","Зачеркнуть  ЛКМ","Abhaken  LMB"),L("Remove  RMB","Удалить  ПКМ","Entfernen  RMB"),L("Ping  MMB","Пинг  СКМ","Ping  MMB"),L("Copy  Ctrl+C","Копировать  Ctrl+C","Kopieren  Ctrl+C"),L("Close  ","Закрыть  ","Schließen  ")+MapBridge.MapKey()};
            hints=U.Panel(canvas.Root,"Key hints",Surface.Window,1,false);
            var text=U.Text(hints,string.Join("   ·   ",labels),TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,true);
            float maxWidth=Mathf.Max(150,area.width-ControlsWidth-ScaleWidth-4*Inset-12);
            float w=Mathf.Min(maxWidth,Mathf.Ceil(text.GetPreferredValues(text.text,10000,0).x)+24);
            float contentHeight=text.GetPreferredValues(text.text,Mathf.Max(1,w-24),0).y;
            hintsHeight=Mathf.Max(32,Mathf.Ceil(contentHeight)+18);
            Ui.Place(hints,Vector2.zero,Vector2.zero,area.x+Inset,area.y+Inset,w,hintsHeight);
            Ui.Stretch(text.rectTransform,12,8,12,8);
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
        {
            var b=Button(parent,"",action,selected);
            Ui.Size((RectTransform)b.transform,h:size,flexH:0);
            if(selected)
            {
                var bg=(Image)b.targetGraphic;bg.sprite=null;bg.type=Image.Type.Simple;
                var colors=b.colors;colors.normalColor=U.C(Tone.Accent);
                colors.selectedColor=colors.normalColor;colors.highlightedColor=U.C(Tone.Focus);
                colors.pressedColor=U.C(Tone.Pressed);b.colors=colors;
                bg.color=colors.normalColor;
            }
            var sprite=MapBridge.Icon(cat);
            if(sprite!=null)
            {
                var node=Ui.Node(b.transform,"Icon");
                Ui.Place(node,new Vector2(.5f,.5f),new Vector2(.5f,.5f),0,0,iconSize,iconSize);
                var img=node.gameObject.AddComponent<Image>();img.sprite=sprite;img.preserveAspect=true;img.raycastTarget=false;
                img.color=U.C(selected?Tone.Well:Tone.Ink);
            }
            else
            {
                var t=b.GetComponentInChildren<TextMeshProUGUI>();Ui.Set(t,Cat(cat));t.color=U.C(selected?Tone.Well:Tone.Ink);
            }
            return b;
        }
        private void BuildSelector()
        {
            Remove(ref selector);
            const float w=76,button=48;
            float h=2*PanelPad+24+5*button+5*PanelGap;
            selector=Panel("Pin types",area.xMax-w-Inset,area.center.y-h/2,w,h);
            var label=Text(selector,L("PIN","МЕТКА","PIN"),TextRole.Caption,Tone.Accent,24);
            label.alignment=TextAlignmentOptions.Center;
            foreach(var cat in MapBridge.Standard)
                TypeButton(selector,cat,MapBridge.SelectedType==cat,()=>{MapBridge.SelectType(cat);selectorKey="";},button,32);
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
                bool on=MapBridge.Visible(cat);
                var b=Button(filters,(on?"":"× ")+label,()=>{MapBridge.Toggle(cat);dirty=true;},on);
                var t=b.GetComponentInChildren<TextMeshProUGUI>();
                float w=Mathf.Clamp(t.GetPreferredValues().x+22,64,200);
                if(x+w>right&&x>left){x=left;y-=35;}
                var r=(RectTransform)b.transform;Ui.Place(r,Vector2.zero,Vector2.zero,x,y,w,31);
                if(!on){t.color=U.C(Tone.Muted);var c=b.colors;c.normalColor=new Color(.55f,.55f,.55f,.65f);c.selectedColor=c.normalColor;b.colors=c;}
                b.interactable=MapBridge.CanFilter;blockers.Add(r);filterButtons.Add(r);x+=w+5;
            }
        }
        private void BuildList()
        {
            Remove(ref list);
            if(!config.MapPicker.Value)return;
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
            Button(list,(expanded?"− ":"+ ")+L("Map pins","Метки карты","Kartenmarkierungen")+" · "+available.Count,()=>{expanded=!expanded;dirty=true;});
            if(!expanded)return;
            var catLabel=category==-1?L("All","Все","Alle"):category==-2?L("Farms","Фермы","Farmen"):Cat((Minimap.PinType)category);
            Button(list,L("Category: ","Категория: ","Kategorie: ")+catLabel,()=>{category=cats[(cats.IndexOf(category)+1)%cats.Count];page=0;dirty=true;});
            if(items.Length==0)Text(list,L("No pins in category","Нет меток в категории","Keine Markierungen"),TextRole.Caption,Tone.Muted,30);
            foreach(var pin in items)
            {
                var row=U.Row(list,"Pin",4);Ui.Size(row,h:30,flexH:0);string key=GamePins.Key(pin);bool selected=store.Contains(key);
                var track=Button(row,selected?"✓":"○",()=>{store.Toggle(key);dirty=true;},selected);Ui.Size((RectTransform)track.transform,w:32,flexW:0);track.interactable=store.Ready;
                var label=Button(row,GamePins.Name(pin),()=>{MapBridge.Center(pin.m_pos);});label.interactable=MapBridge.CanCenter;
                var edit=Button(row,MapBridge.OwnEditable(pin)?L("Edit","Изм.","Edit"):L("Info","Инфо","Info"),()=>OpenEditor(pin,pin.m_pos));
                Ui.Size((RectTransform)edit.transform,w:54,flexW:0);
            }
            var navigation=U.Row(list,"Pages",4);Ui.Size(navigation,h:30,flexH:0);
            var prev=Button(navigation,"‹",()=>{page=Math.Max(0,page-1);dirty=true;});prev.interactable=page>0;
            var number=U.Text(navigation,(page+1)+" / "+pages,TextRole.Caption,Tone.Muted,TextAlignmentOptions.Center,false);Ui.Size(number.rectTransform,w:60,h:30);
            var next=Button(navigation,"›",()=>{page=Math.Min(pages-1,page+1);dirty=true;});next.interactable=page+1<pages;
        }
        private void OpenEditor(Minimap.PinData pin,Vector3 point)
        {
            if(editing)return;
            target=pin;newPin=pin==null;editing=true;position=point;
            type=pin==null?MapBridge.SelectedType:pin.m_type;
            draft=pin?.m_name??"";originalKey=pin==null?"":GamePins.Key(pin);
            tracked=pin!=null&&store.Contains(originalKey);done=pin!=null&&pin.m_checked;
            BuildEditor();
        }
        private void CloseEditor()
        {
            editing=false;nameInput=null;target=null;Remove(ref editor);Remove(ref scrim);dirty=true;
        }
        private void BuildEditor()
        {
            Remove(ref editor);Remove(ref scrim);
            scrim=Ui.Node(canvas.Root,"Editor input blocker");Ui.Stretch(scrim);
            var overlay=scrim.gameObject.AddComponent<Image>();overlay.color=new Color(0,0,0,.14f);overlay.raycastTarget=true;
            bool editable=newPin||MapBridge.OwnEditable(target)&&MapBridge.CanEdit;
            float w=Mathf.Min(380,area.width-24),h=editable?2*PanelPad+28+24+36+42+20+30+30+30+7*PanelGap:2*PanelPad+28+24+28+30+30+4*PanelGap;
            editor=Panel("Pin editor",area.center.x-w/2,area.center.y-h/2,w,h);
            editor.SetAsLastSibling();
            Text(editor,newPin?L("New pin","Новая метка","Neue Markierung"):editable?L("Edit pin","Редактирование метки","Markierung bearbeiten"):L("Pin information","Информация о метке","Markierungsinfo"),TextRole.Title,Tone.Accent,28);
            Text(editor,Pair(position),TextRole.Data,Tone.Muted,24);
            if(editable)
            {
                var input=U.Panel(editor,"Name field",Surface.Card,1,true);Ui.Size(input,h:36,flexW:1);
                var clip=Ui.Node(input,"Text viewport");Ui.Stretch(clip,7,3,7,3);clip.gameObject.AddComponent<RectMask2D>();
                var text=U.Text(clip,draft,TextRole.Body,Tone.Ink,TextAlignmentOptions.MidlineLeft,false);Ui.Stretch(text.rectTransform);
                nameInput=input.gameObject.AddComponent<TMP_InputField>();nameInput.targetGraphic=input.GetComponent<Image>();
                nameInput.textViewport=clip;nameInput.textComponent=text;nameInput.characterLimit=80;nameInput.lineType=TMP_InputField.LineType.SingleLine;
                nameInput.SetTextWithoutNotify(draft);nameInput.onValueChanged.AddListener(v=>draft=v);
                var icons=U.Row(editor,"Standard types",4);Ui.Size(icons,h:42,flexH:0);
                foreach(var cat in MapBridge.Standard)
                    TypeButton(icons,cat,type==cat,()=>{type=cat;BuildEditor();},42,28);
                Text(editor,Cat(type),TextRole.Caption,Tone.Muted,20);
                Button(editor,(done?"✓ ":"○ ")+L("Crossed out","Зачёркнута","Abgehakt"),()=>{done=!done;BuildEditor();},done);
            }
            else Text(editor,GamePins.Name(target),TextRole.Body,Tone.Ink,28);
            var track=Button(editor,(tracked?"✓ ":"○ ")+L("Show on compass","Показывать на компасе","Auf Kompass anzeigen"),()=>{tracked=!tracked;BuildEditor();},tracked);track.interactable=store.Ready;
            var row=U.Row(editor,"Actions",5);Ui.Size(row,h:30,flexH:0);
            Button(row,L("Save","Сохранить","Speichern"),SaveEditor);
            Button(row,L("Cancel","Отмена","Abbrechen"),CloseEditor);
        }
        private void SaveEditor()
        {
            if(!Active||!editing)return;
            try
            {
                Minimap.PinData pin=target;
                string name=(draft??"").Replace("<","").Replace(">","").Trim();
                if(newPin)pin=MapBridge.Create(position,type,name,done);
                else if(MapBridge.OwnEditable(pin)&&MapBridge.CanEdit&&!MapBridge.Edit(pin,type,name,done))return;
                if(pin==null)return;
                string key=GamePins.Key(pin);
                if(newPin)store.Set(key,tracked);else store.Replace(originalKey,key,tracked);
                CloseEditor();
            }
            catch(Exception e){warn("Pin editor: "+e.Message);CloseEditor();}
        }
        internal bool Render(List<Minimap.PinData> pins,Vector3 player)
        {
            if(broken)return false;
            try
            {
                if(!MapBridge.TryRect(out var screen)){Hide();return false;}
                if(canvas==null)canvas=new UiCanvas("Navigation world map",UiLayers.Window+1,true);
                factor=canvas.Scale(ModCore.InterfaceScale*config.MapScale.Value/100f);
                area=new Rect(screen.x/factor,screen.y/factor,screen.width/factor,screen.height/factor);
                // Keep the layout usable on a small screen or large Core scale.
                if(area.width<720||area.height<630){Hide();return false;}
                if(!chrome.Apply(Minimap.instance)){Hide();return false;}
                canvas.Visible(true);available=pins;
                string frame=ModCore.Revision+"|"+area+"|"+config.MapScale.Value;
                if(frameKey!=frame||coordinates==null){BuildFrame();frameKey=frame;}
                if(!BlockPointer()&&MapBridge.TryCursor(out var point))
                {
                    lastCursor=point;
                    if(!TextFocused&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl))&&Input.GetKeyDown(KeyCode.C))CopyCursor(point);
                }
                Ui.Set(clockText,L("WORLD MAP","КАРТА МИРА","WELTKARTE")+"  |  "+MapBridge.Clock());
                Ui.Set(biomeText,L("Biome: ","Местность: ","Biom: ")+MapBridge.Biome());
                Ui.Set(playerText,L("Player: ","Игрок: ","Spieler: ")+Pair(player));
                Ui.Set(cursorText,Time.unscaledTime<copiedUntil&&copiedPoint.HasValue?"✓ "+Pair(copiedPoint.Value):L("Cursor: ","Курсор: ","Zeiger: ")+(lastCursor.HasValue?Pair(lastCursor.Value):"—"));
                UpdateSwitch(chrome.Public,publicButton,publicSwitch,publicKnob);
                UpdateSwitch(chrome.Shared,sharedButton,sharedSwitch,sharedKnob);
                string sk=MapBridge.SelectedType.ToString();
                if(selector==null||selectorKey!=sk){BuildSelector();selectorKey=sk;}
                UpdateScale();
                var all=GamePins.ReadAll();
                string fk=string.Join("|",Categories.Select(t=>all.Count(p=>p.m_type==t)+":"+MapBridge.Visible(t)));
                if(filters==null||filterKey!=fk){BuildFilters(all);filterKey=fk;}
                string lk=config.MapPicker.Value+"|"+store.Ready+"|"+expanded+"|"+page+"|"+category+"|"+
                    string.Join(";",available.Select(p=>GamePins.Key(p)+":"+store.Contains(GamePins.Key(p))));
                if(dirty||listKey!=lk){BuildList();listKey=lk;dirty=false;}
                if(scrim!=null)scrim.SetAsLastSibling();
            if(editor!=null)editor.SetAsLastSibling();
                return true;
            }
            catch(Exception e){warn("Enhanced map disabled for this session: "+e);broken=true;Hide();return false;}
        }
        internal void Hide()
        {
            if(editing)CloseEditor();
            lastCursor=null;copiedPoint=null;copiedUntil=0;canvas?.Visible(false);chrome.Restore();
        }
        public void Dispose(){Hide();chrome.Dispose();hooks.Dispose();canvas?.Dispose();}
    }
}
