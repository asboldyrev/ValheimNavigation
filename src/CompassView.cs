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
        private float width;
        private sealed class Tick {internal RectTransform Root;internal int Angle;}
        private sealed class Marker {internal RectTransform Root;internal Image Icon;internal TextMeshProUGUI Name,Distance;}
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
            for(int i=0;i<8;i++)
            {
                var r=Ui.Node(root,"Target "+i);
                Ui.Place(r,new Vector2(.5f,1),new Vector2(.5f,1),0,-66,104,57);
                var icon=Ui.Node(r,"Vanilla icon");Ui.Place(icon,new Vector2(.5f,1),new Vector2(.5f,1),0,0,20,20);
                var img=icon.gameObject.AddComponent<Image>();img.raycastTarget=false;img.preserveAspect=true;
                var n=u.Text(r,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,false,true);
                Ui.Place(n.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),0,-20,104,19);
                var d=u.Text(r,"",TextRole.Caption,Tone.Muted,TextAlignmentOptions.Center,false);
                Ui.Place(d.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),0,-38,104,18);
                markers.Add(new Marker{Root=r,Icon=img,Name=n,Distance=d});
            }
            width=w;
        }
        internal void Render(Vector3 pos,double heading,IEnumerable<Minimap.PinData> pins)
        {
            if(canvas==null)canvas=new UiCanvas("Navigation compass",UiLayers.Hud,false);
            float factor=canvas.Scale(ModCore.InterfaceScale*config.Scale.Value/100f);
            float w=Mathf.Max(180,Mathf.Min(config.Width.Value,Screen.width/factor-24));
            string rev=ModCore.Revision;
            if(root==null||revision!=rev||Math.Abs(width-w)>.1f){Build(w);revision=rev;}
            Ui.Place(root,new Vector2(.5f,1),new Vector2(.5f,1),0,-config.Offset.Value,w,180);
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
            foreach(var p in candidates)
            {
                if(used==markers.Count)break;
                float x=(float)(p.Delta/fov*w);
                // Keep labels within the strip and prefer the nearer pin when labels overlap.
                x=Mathf.Clamp(x,-w/2+52,w/2-52);
                float separation=config.Names.Value||config.Distances.Value?104:25;
                if(occupied.Any(a=>Math.Abs(a-x)<separation))continue;
                occupied.Add(x);var m=markers[used++];
                m.Root.gameObject.SetActive(true);m.Root.anchoredPosition=new Vector2(x,config.Degrees.Value?-66:-46);
                m.Icon.sprite=p.Pin.m_icon;m.Icon.enabled=m.Icon.sprite!=null;
                float alpha=config.Fade.Value?Mathf.Lerp(1,.4f,(float)(p.Distance/config.Range.Value)):1;
                var c=Color.white;c.a=alpha;m.Icon.color=c;
                m.Name.gameObject.SetActive(config.Names.Value);m.Distance.gameObject.SetActive(config.Distances.Value);
                Ui.Set(m.Name,GamePins.Name(p.Pin));
                Ui.Set(m.Distance,p.Distance>=1000?(p.Distance/1000).ToString("0.0")+" "+NavigationPlugin.L("km","км","km"):Math.Round(p.Distance)+" "+NavigationPlugin.L("m","м","m"));
                var n=m.Name.color;n.a=alpha;m.Name.color=n;var d=m.Distance.color;d.a=alpha;m.Distance.color=d;
            }
            for(int i=used;i<markers.Count;i++)markers[i].Root.gameObject.SetActive(false);
        }
        public void Dispose()=>canvas?.Dispose();
    }
}
