using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using ValheimModCore.UI;

namespace ValheimNavigation
{
    internal sealed class MapLayersView
    {
        private const int MaxMarkers=400;
        private sealed class Marker{internal RectTransform Root;internal TextMeshProUGUI Label;}
        private sealed class Group{internal LayerKind Kind;internal Vector2 Point;internal int Count;}
        private readonly List<Marker> pool=new List<Marker>();
        private readonly Dictionary<long,Group> groups=new Dictionary<long,Group>();
        private RectTransform root;
        private float next;
        private int revision=-1,mask=-1;
        private bool previousAll;
        private Vector3 previousOrigin,previousX,previousY;
        private Rect previousArea;
        internal int VisibleGroups{get;private set;}
        internal int TotalGroups{get;private set;}
        internal int VisibleObjects{get;private set;}
        internal static string Name(LayerKind k)=>k==LayerKind.Copper?NavigationPlugin.L("Copper","Медь","Kupfer"):
            k==LayerKind.Root?NavigationPlugin.L("Ancient roots","Древние корни","Uralte Wurzeln"):NavigationPlugin.L("Giant skulls","Черепа великанов","Riesenschädel");
        internal static Color Tint(LayerKind k)=>k==LayerKind.Copper?new Color32(222,157,101,255):
            k==LayerKind.Root?new Color32(145,217,123,255):new Color32(208,181,231,255);
        private static string Symbol(LayerKind k)=>k==LayerKind.Copper?"M":k==LayerKind.Root?"R":"S";
        internal void ForgetView(){root=null;pool.Clear();revision=-1;next=0;}
        internal void Hide()
        {
            if(root!=null)root.gameObject.SetActive(false);
            VisibleGroups=TotalGroups=VisibleObjects=0;revision=-1;next=0;
        }
        private Marker Get(Ui u,int i)
        {
            if(i<pool.Count)return pool[i];
            var r=u.Panel(root,"Observed resource",Surface.Window,1,false);
            var text=u.Text(r,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,false,true);
            Ui.Stretch(text.rectTransform,1,0,1,0);text.raycastTarget=false;text.enableAutoSizing=true;text.fontSizeMin=9;text.fontSizeMax=15;
            var marker=new Marker{Root=r,Label=text};pool.Add(marker);return marker;
        }
        internal void Render(Ui u,Transform parent,Rect area,float factor,ObservedLayers store,int enabledMask,bool allObserved)
        {
            if(enabledMask==0||!store.Ready||(!allObserved&&!Exploration.Available)){Hide();return;}
            var origin=area.center;
            float step=Mathf.Min(area.width,area.height)*.2f;
            if(!MapBridge.Project(new Vector3(origin.x*factor,origin.y*factor,0),out var w0)||
                !MapBridge.Project(new Vector3((origin.x+step)*factor,origin.y*factor,0),out var wx)||
                !MapBridge.Project(new Vector3(origin.x*factor,(origin.y+step)*factor,0),out var wy)){Hide();return;}
            bool moved=!w0.Equals(previousOrigin)||!wx.Equals(previousX)||!wy.Equals(previousY)||!area.Equals(previousArea);
            // Recompute after pan/zoom, changed data/filter, or exploration.
            // Limit expensive candidate grouping to 10Hz during movement.
            float now=Time.unscaledTime;
            bool changed=revision!=store.Revision||mask!=enabledMask||previousAll!=allObserved;
            if(!changed&&now<next)return;
            if(!changed&&!moved&&now<next+.9f)return;
            next=now+.1f;revision=store.Revision;mask=enabledMask;previousAll=allObserved;
            previousOrigin=w0;previousX=wx;previousY=wy;previousArea=area;
            if(!MapMeasureMath.Inverse(0,0,wx.x-w0.x,wx.z-w0.z,wy.x-w0.x,wy.z-w0.z,out _,out _)){Hide();return;}
            if(root==null)
            {
                root=Ui.Node(parent,"Observed layers");Ui.Place(root,Vector2.zero,Vector2.zero,0,0,0,0);root.SetAsFirstSibling();
            }
            root.gameObject.SetActive(true);
            var bounds=Rect.MinMaxRect(area.xMin+18,area.yMin+18,area.xMax-18,area.yMax-18);
            float minX=float.PositiveInfinity,maxX=float.NegativeInfinity,minZ=float.PositiveInfinity,maxZ=float.NegativeInfinity;
            foreach(float sx in new[]{bounds.xMin,bounds.xMax})foreach(float sy in new[]{bounds.yMin,bounds.yMax})
            {
                var w=w0+(wx-w0)*((sx-origin.x)/step)+(wy-w0)*((sy-origin.y)/step);
                minX=Mathf.Min(minX,w.x);maxX=Mathf.Max(maxX,w.x);minZ=Mathf.Min(minZ,w.z);maxZ=Mathf.Max(maxZ,w.z);
            }
            groups.Clear();VisibleObjects=0;
            foreach(var p in store.Query(Mathf.Clamp(minX,-100000,100000),Mathf.Clamp(minZ,-100000,100000),Mathf.Clamp(maxX,-100000,100000),Mathf.Clamp(maxZ,-100000,100000)))
            {
                if((enabledMask&(1<<(int)p.Kind))==0||(!allObserved&&!Exploration.Contains(new Vector3(p.X,0,p.Z))))continue;
                if(!MapMeasureMath.Inverse(p.X-w0.x,p.Z-w0.z,wx.x-w0.x,wx.z-w0.z,wy.x-w0.x,wy.z-w0.z,out var x,out var y))continue;
                var pos=origin+new Vector2((float)x*step,(float)y*step);
                if(!bounds.Contains(pos))continue;
                VisibleObjects++;
                int cx=Mathf.FloorToInt((pos.x-bounds.xMin)/30),cy=Mathf.FloorToInt((pos.y-bounds.yMin)/30);
                long key=((long)(int)p.Kind<<48)|((long)cx<<24)|(uint)cy;
                if(!groups.TryGetValue(key,out var g))groups.Add(key,g=new Group{Kind=p.Kind,Point=pos});
                g.Count++;
            }
            TotalGroups=groups.Count;int used=0;
            foreach(var g in groups.Values.OrderBy(g=>(g.Point-origin).sqrMagnitude).ThenBy(g=>g.Kind).Take(MaxMarkers))
            {
                var marker=Get(u,used++);marker.Root.gameObject.SetActive(true);
                Ui.Place(marker.Root,Vector2.zero,new Vector2(.5f,.5f),g.Point.x,g.Point.y,g.Count>1?34:24,23);
                marker.Label.color=Tint(g.Kind);Ui.Set(marker.Label,Symbol(g.Kind)+(g.Count>1?g.Count.ToString():""));
            }
            for(int i=used;i<pool.Count;i++)pool[i].Root.gameObject.SetActive(false);
            VisibleGroups=used;
        }
    }
}
