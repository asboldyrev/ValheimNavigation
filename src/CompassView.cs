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
    internal sealed class CompassView:IDisposable
    {
        private readonly NavigationPlugin config;
        private UiCanvas canvas;
        private RectTransform root,strip;
        private TextMeshProUGUI azimuth;
        private readonly List<Tick> ticks=new List<Tick>();
        private readonly List<Marker> markers=new List<Marker>();
        private string revision;
        private float width,markerWidth,iconSize,nameSize,distanceSize,nameHeight,distanceHeight;
        private sealed class Tick {internal RectTransform Root;internal int Angle;}
        private sealed class Marker {internal RectTransform Root;internal Image Icon;internal TextMeshProUGUI Name,Distance,GoalSymbol;}
        internal CompassView(NavigationPlugin config){this.config=config;}
        internal void Hide()=>canvas?.Visible(false);
        private void Build(float w)
        {
            var u=ModCore.UI;
            if(canvas==null)canvas=new UiCanvas("Navigation compass",UiLayers.Hud,false);
            Ui.Clear(canvas.Root);ticks.Clear();markers.Clear();
            root=Ui.Node(canvas.Root,"Compass");
            strip=u.Panel(root,"Bearing strip",Surface.Window,ModCore.PanelAlpha);
            Ui.Place(strip,new Vector2(.5f,1),new Vector2(.5f,1),0,0,w,44);
            var clip=Ui.Node(strip,"Tick viewport");Ui.Stretch(clip,3,2,3,2);clip.gameObject.AddComponent<RectMask2D>();
            string[] labels={NavigationPlugin.L("N","С","N"),NavigationPlugin.L("NE","СВ","NO"),NavigationPlugin.L("E","В","O"),NavigationPlugin.L("SE","ЮВ","SO"),NavigationPlugin.L("S","Ю","S"),NavigationPlugin.L("SW","ЮЗ","SW"),NavigationPlugin.L("W","З","W"),NavigationPlugin.L("NW","СЗ","NW")};
            for(int angle=0;angle<360;angle+=15)
            {
                var r=Ui.Node(clip,"Tick "+angle);
                Ui.Place(r,new Vector2(.5f,.5f),new Vector2(.5f,.5f),0,0,54,38);
                bool major=angle%45==0;
                var line=Ui.Node(r,"Tick line");Ui.Place(line,new Vector2(.5f,0),new Vector2(.5f,0),0,2,major?2:1,major?10:5);
                var im=line.gameObject.AddComponent<Image>();im.color=u.C(major?Tone.Accent:Tone.Muted);im.raycastTarget=false;
                if(major){var t=u.Text(r,labels[angle/45],TextRole.Body,Tone.Ink,TextAlignmentOptions.Center,false,true);Ui.Stretch(t.rectTransform,0,11,0,0);t.overflowMode=TextOverflowModes.Overflow;}
                ticks.Add(new Tick{Root=r,Angle=angle});
            }
            var center=Ui.Node(strip,"Center");Ui.Place(center,new Vector2(.5f,.5f),new Vector2(.5f,.5f),0,0,2,40);
            var image=center.gameObject.AddComponent<Image>();image.color=u.C(Tone.Accent);image.raycastTarget=false;
            azimuth=u.Text(root,"",TextRole.Caption,Tone.Accent,TextAlignmentOptions.Center,false,true);
            Ui.Place(azimuth.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),0,-44,70,20);
            azimuth.overflowMode=TextOverflowModes.Overflow;
            float size=config.MarkerScale.Value/100f;
            markerWidth=124*size;iconSize=28*size;nameSize=17*size;distanceSize=16*size;
            nameHeight=26*size;distanceHeight=25*size;
            for(int i=0;i<8;i++)
            {
                var r=Ui.Node(root,"Target "+i);
                Ui.Place(r,new Vector2(.5f,1),new Vector2(.5f,1),0,-66,markerWidth,iconSize+nameHeight+distanceHeight+4);
                var icon=Ui.Node(r,"Vanilla icon");Ui.Place(icon,new Vector2(.5f,1),new Vector2(.5f,1),0,0,iconSize,iconSize);
                var img=icon.gameObject.AddComponent<Image>();img.raycastTarget=false;img.preserveAspect=true;
                var symbol=u.Text(icon,"◆",TextRole.Title,Tone.Accent,TextAlignmentOptions.Center,false,true);
                Ui.Stretch(symbol.rectTransform);symbol.fontSize=iconSize;symbol.raycastTarget=false;symbol.overflowMode=TextOverflowModes.Overflow;symbol.gameObject.SetActive(false);
                var n=u.Text(r,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,false,true);
                n.fontSize=nameSize;n.margin=Vector4.zero;
                n.enableAutoSizing=true;n.fontSizeMin=nameSize*.75f;n.fontSizeMax=nameSize;
                n.overflowMode=TextOverflowModes.Ellipsis;
                Ui.Place(n.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),0,-iconSize-2,markerWidth,nameHeight);
                var d=u.Text(r,"",TextRole.Data,Tone.Ink,TextAlignmentOptions.Center,false);
                d.fontSize=distanceSize;d.margin=Vector4.zero;
                // The numeric line is never ellipsized or suppressed by TMP's
                // single-line height check. Give it its own full-height region.
                d.overflowMode=TextOverflowModes.Overflow;
                Ui.Place(d.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),0,-iconSize-nameHeight-2,markerWidth,distanceHeight);
                markers.Add(new Marker{Root=r,Icon=img,Name=n,Distance=d,GoalSymbol=symbol});
            }
            width=w;
        }
        internal void Render(Vector3 pos,double heading,IEnumerable<Minimap.PinData> pins)
        {
            if(canvas==null)canvas=new UiCanvas("Navigation compass",UiLayers.Hud,false);
            float factor=canvas.Scale(ModCore.InterfaceScale*config.Scale.Value/100f);
            float w=Mathf.Max(180,Mathf.Min(config.Width.Value,Screen.width/factor-24));
            string rev=ModCore.Revision+"|"+config.MarkerScale.Value;
            if(root==null||revision!=rev||Math.Abs(width-w)>.1f){Build(w);revision=rev;}
            Ui.Place(root,new Vector2(.5f,1),new Vector2(.5f,1),0,-config.Offset.Value,w,70+iconSize+nameHeight+distanceHeight);
            canvas.Visible(true);
            float fov=config.Fov.Value;
            foreach(var t in ticks)
            {
                double delta=NavigationMath.Delta(t.Angle,heading);
                t.Root.gameObject.SetActive(Math.Abs(delta)<=fov/2+8);
                t.Root.anchoredPosition=new Vector2((float)(delta/fov*w),0);
            }
            azimuth.gameObject.SetActive(config.Degrees.Value);
            Ui.Set(azimuth,((int)Math.Round(heading)%360)+"°");
            var candidates=pins.Select(p=>new{Pin=p,Distance=NavigationMath.Distance(p.m_pos.x-pos.x,p.m_pos.z-pos.z),
                Delta=NavigationMath.Delta(NavigationMath.Bearing(p.m_pos.x-pos.x,p.m_pos.z-pos.z),heading)})
                .Where(p=>p.Distance<=config.Range.Value&&NavigationMath.Fits(p.Delta,fov)).OrderBy(p=>p.Distance);
            int used=0;var occupied=new List<float>();
            // An explicit destination is independent of ordinary pin mode,
            // distance cutoff, fading and overlap priority.
            if(config.Goal.Active)
            {
                var goal=config.Goal.Point;
                double distance=NavigationMath.Distance(goal.x-pos.x,goal.z-pos.z);
                double delta=distance<.01?0:NavigationMath.Delta(NavigationMath.Bearing(goal.x-pos.x,goal.z-pos.z),heading);
                float half=Mathf.Min(w/2,markerWidth/2);
                float x=Mathf.Clamp((float)(GoalMath.DisplayDelta(delta,fov)/fov*w),-w/2+half,w/2-half);
                occupied.Add(x);var m=markers[used++];
                m.Root.gameObject.SetActive(true);m.Root.anchoredPosition=new Vector2(x,config.Degrees.Value?-66:-46);
                m.Icon.enabled=false;m.GoalSymbol.gameObject.SetActive(true);
                int edge=GoalMath.Edge(delta,fov);m.GoalSymbol.text=edge<0?"◀":edge>0?"▶":"◆";
                m.GoalSymbol.color=ModCore.UI.C(Tone.Accent);
                m.Name.gameObject.SetActive(true);m.Distance.gameObject.SetActive(true);
                Ui.Set(m.Name,NavigationPlugin.L("Goal","Цель","Ziel"));m.Name.color=ModCore.UI.C(Tone.Accent);
                Ui.Set(m.Distance,MapMeasureMath.Distance(distance,NavigationPlugin.L("m","м","m"),NavigationPlugin.L("km","км","km")));
                m.Distance.color=ModCore.UI.C(Tone.Ink);
                m.Distance.rectTransform.anchoredPosition=new Vector2(0,-iconSize-2-nameHeight);
            }
            foreach(var p in candidates)
            {
                if(used==markers.Count)break;
                float x=(float)(p.Delta/fov*w);
                // Keep labels within the strip and prefer the nearer pin when labels overlap.
                float half=Mathf.Min(w/2,markerWidth/2);
                x=Mathf.Clamp(x,-w/2+half,w/2-half);
                float separation=config.Names.Value||config.Distances.Value?markerWidth:iconSize+5;
                if(config.Goal.Active&&Math.Abs(occupied[0]-x)<markerWidth)continue;
                if(occupied.Any(a=>Math.Abs(a-x)<separation))continue;
                occupied.Add(x);var m=markers[used++];
                m.Root.gameObject.SetActive(true);m.Root.anchoredPosition=new Vector2(x,config.Degrees.Value?-66:-46);
                m.GoalSymbol.gameObject.SetActive(false);
                m.Icon.sprite=p.Pin.m_icon;m.Icon.enabled=m.Icon.sprite!=null;
                float alpha=config.Fade.Value?Mathf.Lerp(1,.4f,(float)(p.Distance/config.Range.Value)):1;
                int id=MapBridge.OwnEditable(p.Pin)?config.Colors.Get(GamePins.Key(p.Pin)):0;
                var c=PinColors.Tint(id);c.a=alpha;m.Icon.color=c;
                m.Name.gameObject.SetActive(config.Names.Value);m.Distance.gameObject.SetActive(config.Distances.Value);
                Ui.Set(m.Name,GamePins.Name(p.Pin));
                m.Distance.rectTransform.anchoredPosition=new Vector2(0,-iconSize-2-(config.Names.Value?nameHeight:0));
                Ui.Set(m.Distance,NavigationMath.FormatDistance(p.Distance,NavigationPlugin.L("m","м","m"),NavigationPlugin.L("km","км","km")));
                var n=id==0?ModCore.UI.C(Tone.Ink):PinColors.Tint(id);n.a=alpha;m.Name.color=n;
                var d=m.Distance.color;d.a=alpha;m.Distance.color=d;
            }
            for(int i=used;i<markers.Count;i++)markers[i].Root.gameObject.SetActive(false);
        }
        public void Dispose()=>canvas?.Dispose();
    }
}
