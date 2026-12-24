using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using ValheimModCore;
using ValheimModCore.UI;
namespace ValheimNavigation
{
    // Small standalone picker on the vanilla large map. Never edits the game's pins.
    internal sealed class PinPicker:IDisposable
    {
        private readonly NavigationPlugin config;
        private readonly TrackingStore store;
        private UiCanvas canvas;
        private RectTransform window;
        private bool expanded,dirty=true;
        private int page;
        private string revision="";
        private const int PageSize=6;
        internal PinPicker(NavigationPlugin config,TrackingStore store){this.config=config;this.store=store;}
        internal void Invalidate()=>dirty=true;
        internal void Hide(){canvas?.Visible(false);}
        internal void Render(List<Minimap.PinData> pins,Vector3 position)
        {
            if(canvas==null)canvas=new UiCanvas("Navigation map targets",UiLayers.Window,true);
            float factor=canvas.Scale(ModCore.InterfaceScale);
            float w=Mathf.Min(330,Screen.width/factor-32);
            var sorted=pins.OrderBy(p=>GamePins.Name(p),StringComparer.CurrentCultureIgnoreCase).ThenBy(p=>GamePins.Key(p),StringComparer.Ordinal).ToList();
            int pages=Math.Max(1,(sorted.Count+PageSize-1)/PageSize);
            page=Mathf.Clamp(page,0,pages-1);
            string state=ModCore.Revision+"|"+store.Ready+"|"+w+"|"+page+"|"+expanded+"|"+sorted.Count+"|"+
                string.Join(";",sorted.Skip(page*PageSize).Take(PageSize).Select(p=>GamePins.Key(p)+":"+store.Contains(GamePins.Key(p))));
            if(dirty||revision!=state||window==null)
            {
                var u=ModCore.UI;Ui.Clear(canvas.Root);
                window=u.Panel(canvas.Root,"Tracking picker",Surface.Window,ModCore.PanelAlpha,true);
                var rows=sorted.Skip(page*PageSize).Take(PageSize).ToArray();
                float h=expanded?100+Math.Max(1,rows.Length)*36:38;
                Ui.Place(window,new Vector2(0,0),new Vector2(0,0),16,54,w,h);
                u.Vertical(window,5,3);
                u.Button(window,expanded?NavigationPlugin.L("Compass targets −","Цели компаса −","Kompassziele −"):NavigationPlugin.L("Compass targets +","Цели компаса +","Kompassziele +"),()=>{expanded=!expanded;dirty=true;});
                if(expanded)
                {
                    if(!store.Ready||rows.Length==0)
                    {
                        var t=u.Text(window,!store.Ready?NavigationPlugin.L("Tracking storage unavailable","Хранилище целей недоступно","Zielspeicher nicht verfügbar"):NavigationPlugin.L("No available pins","Нет доступных меток","Keine verfügbaren Markierungen"),TextRole.Caption,Tone.Muted);
                        Ui.Size(t.rectTransform,h:32);
                    }
                    else foreach(var p in rows)
                    {
                        string key=GamePins.Key(p);bool tracked=store.Contains(key);
                        var b=u.Button(window,(tracked?"✓  ":"○  ")+GamePins.Name(p)+(p.m_save?"":" · "+NavigationPlugin.L("Farm","Ферма","Farm")),()=>{store.Toggle(key);dirty=true;},tracked);
                        Ui.Size((RectTransform)b.transform,h:32,flexH:0);
                    }
                    var controls=u.Row(window,"Pages",4);
                    var prev=u.Button(controls,"‹",()=>{page=Math.Max(0,page-1);dirty=true;});prev.interactable=page>0;
                    var text=u.Text(controls,(page+1)+" / "+pages,TextRole.Caption,Tone.Muted,TextAlignmentOptions.Center,false);Ui.Size(text.rectTransform,w:60,h:30);
                    var next=u.Button(controls,"›",()=>{page=Math.Min(pages-1,page+1);dirty=true;});next.interactable=page+1<pages;
                }
                dirty=false;revision=state;
            }
            canvas.Visible(true);
        }
        public void Dispose()=>canvas?.Dispose();
    }
}
