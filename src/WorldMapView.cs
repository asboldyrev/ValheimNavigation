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
        private RectTransform coordinates,filters,controls,list,editor,scrim;
        private TextMeshProUGUI playerText,cursorText;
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
            var r=U.Panel(canvas.Root,name,Surface.Window,ModCore.PanelAlpha,true);
            Ui.Place(r,Vector2.zero,Vector2.zero,x,y,w,h);
            U.Vertical(r,6,4);blockers.Add(r);return r;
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
        private void Border()
        {
            var frame=Ui.Node(canvas.Root,"Map frame");Ui.Place(frame,Vector2.zero,Vector2.zero,area.x,area.y,area.width,area.height);
            for(int i=0;i<4;i++)
            {
                var edge=Ui.Node(frame,"Edge");
                if(i==0)Ui.Place(edge,Vector2.zero,Vector2.zero,0,0,area.width,2);
                if(i==1)Ui.Place(edge,new Vector2(0,1),new Vector2(0,1),0,0,area.width,2);
                if(i==2)Ui.Place(edge,Vector2.zero,Vector2.zero,0,0,2,area.height);
                if(i==3)Ui.Place(edge,new Vector2(1,0),new Vector2(1,0),0,0,2,area.height);
                var im=edge.gameObject.AddComponent<Image>();im.color=U.C(Tone.Border);im.raycastTarget=false;
            }
        }
        private void BuildFrame()
        {
            Ui.Clear(canvas.Root);blockers.Clear();coordinates=filters=controls=list=editor=scrim=null;nameInput=null;
            Border();
            float w=Mathf.Min(282,area.width-24);
            coordinates=Panel("Coordinates",area.x+10,area.yMax-140,w,130);
            Text(coordinates,L("WORLD MAP","КАРТА МИРА","WELTKARTE"),TextRole.Title,Tone.Accent,24);
            playerText=Text(coordinates,"",TextRole.Data,Tone.Ink,22);
            cursorText=Text(coordinates,"",TextRole.Data,Tone.Ink,22);
            var copy=U.Row(coordinates,"Copy coordinates",4);
            Button(copy,L("Copy player","Коп. игрока","Spieler kopieren"),()=>{if(Player.m_localPlayer!=null)GUIUtility.systemCopyBuffer=CopyPair(Player.m_localPlayer.transform.position);});
            // Coordinates are sampled while cursor is over the actual map, so
            // clicking the copy button does not replace the remembered point.
            Button(copy,L("Copy cursor","Коп. курсора","Zeiger kopieren"),()=>{if(lastCursor.HasValue)GUIUtility.systemCopyBuffer=CopyPair(lastCursor.Value);});
            bool compact=area.width<1040;
            float cw=compact?Mathf.Min(300,area.width-368):300;
            controls=Panel("Map controls",compact?area.xMax-cw-10:area.center.x-cw/2,area.y+(compact?64:10),cw,44);
            var row=U.Row(controls,"Controls",4);
            var minus=Button(row,"−",()=>MapBridge.ChangeZoom(1.25f));Ui.Size((RectTransform)minus.transform,w:42,flexW:0);minus.interactable=MapBridge.CanZoom;
            var plus=Button(row,"+",()=>MapBridge.ChangeZoom(.8f));Ui.Size((RectTransform)plus.transform,w:42,flexW:0);plus.interactable=MapBridge.CanZoom;
            var center=Button(row,L("To player","К игроку","Zum Spieler"),()=>{if(Player.m_localPlayer!=null)MapBridge.Center(Player.m_localPlayer.transform.position);});center.interactable=MapBridge.CanCenter;
            filterKey=listKey="";dirty=true;
            if(editing)BuildEditor();
        }
        private Vector3? lastCursor;
        private void BuildFilters(List<Minimap.PinData> all)
        {
            Remove(ref filters);
            float left=area.x+10+Mathf.Min(282,area.width-24)+8;
            float width=area.xMax-left-12;
            // At small resolutions a second line below the coordinates remains
            // within the map instead of covering the vanilla icon selector.
            bool narrow=width<490;
            if(narrow){left=area.x+10;width=area.width-20;}
            float h=78;
            filters=Panel("Pin categories",left,narrow?area.yMax-226:area.yMax-h-10,width,h);
            for(int offset=0;offset<Categories.Length;offset+=4)
            {
                var row=U.Row(filters,"Categories",4);
                foreach(var cat in Categories.Skip(offset).Take(4))
                {
                    int count=all.Count(p=>p.m_type==cat);
                    var b=Button(row,Cat(cat)+" "+count,()=>{MapBridge.Toggle(cat);dirty=true;},MapBridge.Visible(cat));
                    b.interactable=MapBridge.CanFilter;
                }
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
            int pages=Math.Max(1,(filtered.Count+PageSize-1)/PageSize);page=Mathf.Clamp(page,0,pages-1);
            var items=filtered.Skip(page*PageSize).Take(PageSize).ToArray();
            float h=expanded?122+Math.Max(1,items.Length)*34:44;
            list=Panel("Map targets",area.x+10,area.y+10,w,h);
            Button(list,(expanded?"− ":"+ ")+L("Map pins","Метки карты","Kartenmarkierungen")+" · "+available.Count,()=>{expanded=!expanded;dirty=true;});
            if(!expanded)return;
            var catLabel=category==-1?L("All","Все","Alle"):category==-2?L("Farms","Фермы","Farmen"):Cat((Minimap.PinType)category);
            Button(list,L("Category: ","Категория: ","Kategorie: ")+catLabel,()=>{category=cats[(cats.IndexOf(category)+1)%cats.Count];page=0;dirty=true;});
            if(items.Length==0)Text(list,L("No pins in category","Нет меток в категории","Keine Markierungen"),TextRole.Caption,Tone.Muted,30);
            foreach(var pin in items)
            {
                var row=U.Row(list,"Pin",4);string key=GamePins.Key(pin);bool selected=store.Contains(key);
                var track=Button(row,selected?"✓":"○",()=>{store.Toggle(key);dirty=true;},selected);Ui.Size((RectTransform)track.transform,w:32,flexW:0);track.interactable=store.Ready;
                var label=Button(row,GamePins.Name(pin),()=>{MapBridge.Center(pin.m_pos);});label.interactable=MapBridge.CanCenter;
                var edit=Button(row,MapBridge.OwnEditable(pin)?L("Edit","Изм.","Edit"):L("Info","Инфо","Info"),()=>OpenEditor(pin,pin.m_pos));
                Ui.Size((RectTransform)edit.transform,w:54,flexW:0);
            }
            var navigation=U.Row(list,"Pages",4);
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
            float w=Mathf.Min(350,area.width-20),h=editable?300:172;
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
                var icons=U.Row(editor,"Standard types",4);
                foreach(var cat in MapBridge.Standard)
                {
                    var b=Button(icons,"",()=>{type=cat;BuildEditor();},type==cat);
                    var sprite=MapBridge.Icon(cat);
                    if(sprite!=null){var node=Ui.Node(b.transform,"Vanilla icon");Ui.Place(node,new Vector2(.5f,.5f),new Vector2(.5f,.5f),0,0,22,22);var img=node.gameObject.AddComponent<Image>();img.sprite=sprite;img.preserveAspect=true;img.raycastTarget=false;}
                    else Ui.Set(b.GetComponentInChildren<TextMeshProUGUI>(),Cat(cat));
                }
                Text(editor,Cat(type),TextRole.Caption,Tone.Muted,20);
                Button(editor,(done?"✓ ":"○ ")+L("Crossed out","Зачёркнута","Abgehakt"),()=>{done=!done;BuildEditor();},done);
            }
            else Text(editor,GamePins.Name(target),TextRole.Body,Tone.Ink,28);
            var track=Button(editor,(tracked?"✓ ":"○ ")+L("Show on compass","Показывать на компасе","Auf Kompass anzeigen"),()=>{tracked=!tracked;BuildEditor();},tracked);track.interactable=store.Ready;
            var row=U.Row(editor,"Actions",5);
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
                if(area.width<560||area.height<440){Hide();return false;}
                canvas.Visible(true);available=pins;
                string frame=ModCore.Revision+"|"+area+"|"+config.MapScale.Value;
                if(frameKey!=frame||coordinates==null){BuildFrame();frameKey=frame;}
                if(!BlockPointer()&&MapBridge.TryCursor(out var point))lastCursor=point;
                Ui.Set(playerText,L("Player: ","Игрок: ","Spieler: ")+Pair(player));
                Ui.Set(cursorText,L("Cursor: ","Курсор: ","Zeiger: ")+(lastCursor.HasValue?Pair(lastCursor.Value):"—"));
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
            lastCursor=null;canvas?.Visible(false);
        }
        public void Dispose(){Hide();hooks.Dispose();canvas?.Dispose();}
    }
}
