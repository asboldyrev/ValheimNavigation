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
        private const float Margin=144;
        private sealed class Marker{internal RectTransform Root;internal TextMeshProUGUI Label;internal LayerGroup Group;}
        private readonly List<Marker> pool=new List<Marker>();
        private List<LayerGroup> groups=new List<LayerGroup>();
        private RectTransform root;
        private float refreshAt,explorationAt;
        private int revision=-1,mask=-1;
        private bool previousAll;
        private Vector3 previousOrigin,previousU,previousV;
        private Rect previousArea;
        internal int VisibleGroups{get;private set;}
        internal int TotalGroups{get;private set;}
        internal int VisibleObjects{get;private set;}
        internal static string Name(LayerKind k)=>k==LayerKind.Copper?NavigationPlugin.L("Copper","Медь","Kupfer"):
            k==LayerKind.Root?NavigationPlugin.L("Ancient roots","Древние корни","Uralte Wurzeln"):NavigationPlugin.L("Giant skulls","Черепа великанов","Riesenschädel");
        internal static Color Tint(LayerKind k)=>k==LayerKind.Copper?new Color32(222,157,101,255):
            k==LayerKind.Root?new Color32(145,217,123,255):new Color32(208,181,231,255);
        private static string Symbol(LayerKind k)=>k==LayerKind.Copper?"M":k==LayerKind.Root?"R":"S";
        internal void ForgetView(){root=null;pool.Clear();groups.Clear();revision=-1;refreshAt=explorationAt=0;}
        internal void Hide()
        {
            if(root!=null)root.gameObject.SetActive(false);
            VisibleGroups=TotalGroups=VisibleObjects=0;revision=-1;refreshAt=explorationAt=0;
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
            var basisU=wx-w0;var basisV=wy-w0;
            if(!MapMeasureMath.Inverse(0,0,basisU.x,basisU.z,basisV.x,basisV.z,out _,out _)){Hide();return;}
            Vector2 Project(float x,float z)
            {
                if(!MapMeasureMath.Inverse(x-w0.x,z-w0.z,basisU.x,basisU.z,basisV.x,basisV.z,out var sx,out var sy))
                    return new Vector2(float.NaN,float.NaN);
                return origin+new Vector2((float)sx*step,(float)sy*step);
            }
            bool changed=revision!=store.Revision||mask!=enabledMask||previousAll!=allObserved||!area.Equals(previousArea);
            bool zoomChanged=(basisU-previousU).sqrMagnitude>previousU.sqrMagnitude*.0004f||
                (basisV-previousV).sqrMagnitude>previousV.sqrMagnitude*.0004f;
            bool moved=(Project(previousOrigin.x,previousOrigin.z)-origin).sqrMagnitude>Margin*Margin*.25f;
            float now=Time.unscaledTime;
            // Candidate queries/grouping are throttled, while marker positioning
            // below follows the exact current projection on every rendered frame.
            if(changed||(now>=refreshAt&&(moved||zoomChanged||now>=explorationAt)))
            {
                refreshAt=now+.10f;explorationAt=now+1;
                revision=store.Revision;mask=enabledMask;previousAll=allObserved;
                previousOrigin=w0;previousU=basisU;previousV=basisV;previousArea=area;
                float minX=float.PositiveInfinity,maxX=float.NegativeInfinity,minZ=float.PositiveInfinity,maxZ=float.NegativeInfinity;
                foreach(float sx in new[]{area.xMin-Margin,area.xMax+Margin})foreach(float sy in new[]{area.yMin-Margin,area.yMax+Margin})
                {
                    var world=w0+basisU*((sx-origin.x)/step)+basisV*((sy-origin.y)/step);
                    minX=Mathf.Min(minX,world.x);maxX=Mathf.Max(maxX,world.x);minZ=Mathf.Min(minZ,world.z);maxZ=Mathf.Max(maxZ,world.z);
                }
                var candidates=new List<LayerCandidate>();
                foreach(var p in store.Query(Mathf.Clamp(minX,-100000,100000),Mathf.Clamp(minZ,-100000,100000),Mathf.Clamp(maxX,-100000,100000),Mathf.Clamp(maxZ,-100000,100000)))
                {
                    if((enabledMask&(1<<(int)p.Kind))==0||(!allObserved&&!Exploration.Contains(new Vector3(p.X,0,p.Z))))continue;
                    var pos=Project(p.X,p.Z);
                    if(float.IsNaN(pos.x)||float.IsNaN(pos.y)||float.IsInfinity(pos.x)||float.IsInfinity(pos.y))continue;
                    candidates.Add(new LayerCandidate(p,pos.x,pos.y));
                }
                groups=LayerGrouping.Build(candidates);
            }
            if(root==null)
            {
                root=Ui.Node(parent,"Observed layers");Ui.Place(root,Vector2.zero,Vector2.zero,0,0,0,0);root.SetAsFirstSibling();
            }
            root.gameObject.SetActive(true);
            var bounds=Rect.MinMaxRect(area.xMin+18,area.yMin+18,area.xMax-18,area.yMax-18);
            int used=0;TotalGroups=VisibleObjects=0;
            foreach(var g in groups)
            {
                var p=g.Anchor.World;var pos=Project(p.X,p.Z);
                if(!bounds.Contains(pos))continue;
                TotalGroups++;VisibleObjects+=g.Count;
                if(used>=MaxMarkers)continue;
                var marker=Get(u,used++);
                if(!marker.Root.gameObject.activeSelf)marker.Root.gameObject.SetActive(true);
                Ui.Place(marker.Root,Vector2.zero,new Vector2(.5f,.5f),pos.x,pos.y,g.Count>1?34:24,23);
                if(marker.Group!=g)
                {
                    marker.Group=g;marker.Label.color=Tint(p.Kind);
                    Ui.Set(marker.Label,Symbol(p.Kind)+(g.Count>1?g.Count.ToString():""));
                }
            }
            for(int i=used;i<pool.Count;i++)if(pool[i].Root.gameObject.activeSelf)pool[i].Root.gameObject.SetActive(false);
            VisibleGroups=used;
        }
    }
}
