using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimNavigation
{
    // One passive graphic, independent of Minimap.PinData and the large-map UI.
    // Rebuild clusters on zoom/filter/state changes or a throttled viewport refresh,
    // but reproject their world anchors whenever the native minimap moves.
    internal sealed class MiniMapLayersView:IDisposable
    {
        private const int MaxClusters=512;
        private readonly Action<string> warn;
        private readonly MiniMapLegendView legend;
        private RawImage image;
        private MiniMapDots dots;
        private List<MiniMapCluster> groups=new List<MiniMapCluster>();
        private MiniMapProjection previousFrame,groupFrame;
        private Vector2 origin,east,north;
        private Rect previousRect;
        private LayerFilterMask previousMask;
        private int revision=-1,fishRevision=-1,monsterRevision=-1;
        private bool previousAll,previousDepleted,hasFrame,hasBasis,warned;
        private float refreshAt;

        internal MiniMapLayersView(Action<string> warn){this.warn=warn;legend=new MiniMapLegendView(warn);}
        internal void Hide()
        {
            legend.Hide();if(dots!=null&&dots.gameObject.activeSelf)dots.gameObject.SetActive(false);
            revision=fishRevision=monsterRevision=-1;hasFrame=false;refreshAt=0;groups.Clear();
        }
        private void Detach()
        {
            Hide();if(dots!=null)UnityEngine.Object.Destroy(dots.gameObject);
            image=null;dots=null;hasBasis=false;
        }
        private void Attach(RawImage target)
        {
            Detach();image=target;
            var go=new GameObject("ValheimNavigation minimap resources",typeof(RectTransform),typeof(CanvasRenderer),typeof(MiniMapDots));
            var rect=(RectTransform)go.transform;
            rect.SetParent(image.rectTransform,false);rect.SetAsFirstSibling();
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.pivot=image.rectTransform.pivot;
            rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
            dots=go.GetComponent<MiniMapDots>();dots.raycastTarget=false;dots.maskable=true;
        }
        private bool ProjectFrame(out MiniMapProjection frame)
        {
            frame=default;
            if(!hasBasis)
            {
                const float sample=1000;
                if(!MapBridge.TryWorldMapUV(Vector3.zero,out origin)||
                    !MapBridge.TryWorldMapUV(new Vector3(sample,0,0),out east)||
                    !MapBridge.TryWorldMapUV(new Vector3(0,0,sample),out north))return false;
                east=(east-origin)/sample;north=(north-origin)/sample;hasBasis=true;
            }
            var uv=image.uvRect;var r=image.rectTransform.rect;
            return MiniMapProjection.TryCreate(origin.x,origin.y,east.x,east.y,north.x,north.y,
                uv.x,uv.y,uv.width,uv.height,r.xMin,r.yMin,r.width,r.height,out frame);
        }
        private static float Scale(Rect r)=>Mathf.Clamp(Mathf.Min(r.width,r.height)/240f,.75f,1.8f);
        private void Rebuild(ObservedLayers store,LiveLayerSnapshot fish,LiveLayerSnapshot monsters,MiniMapProjection frame,Rect rect,float scale,LayerFilterMask mask,bool allObserved,bool showDepleted)
        {
            // Invert the actual viewport corners for an indexed world-space query.
            double minX=double.PositiveInfinity,maxX=double.NegativeInfinity,minZ=double.PositiveInfinity,maxZ=double.NegativeInfinity;
            foreach(double x in new[]{(double)rect.xMin,rect.xMax})foreach(double y in new[]{(double)rect.yMin,rect.yMax})
            {
                frame.World(x,y,out var wx,out var wz);
                minX=Math.Min(minX,wx);maxX=Math.Max(maxX,wx);minZ=Math.Min(minZ,wz);maxZ=Math.Max(maxZ,wz);
            }
            var candidates=new List<LayerCandidate>();
            float margin=MiniMapDots.MaxRadius*scale;
            float x0=Mathf.Clamp((float)minX,-100000,100000),z0=Mathf.Clamp((float)minZ,-100000,100000),
                x1=Mathf.Clamp((float)maxX,-100000,100000),z1=Mathf.Clamp((float)maxZ,-100000,100000);
            var fixedPoints=(mask&LayerCatalog.StaticMask).IsEmpty?Enumerable.Empty<ObservedPoint>():store.Query(x0,z0,x1,z1);
            var livePoints=(mask&LayerCatalog.FishMask).IsEmpty?Enumerable.Empty<ObservedPoint>():fish.Query(x0,z0,x1,z1);
            var monsterPoints=(mask&LayerCatalog.MonsterMask).IsEmpty?Enumerable.Empty<ObservedPoint>():monsters.Query(x0,z0,x1,z1);
            foreach(var point in fixedPoints.Concat(livePoints).Concat(monsterPoints))
            {
                if(!MiniMapGrouping.Includes(point,mask,showDepleted)||
                    (!allObserved&&!Exploration.Contains(new Vector3(point.X,0,point.Z))))continue;
                frame.Project(point.X,point.Z,out var x,out var y);
                if(x<rect.xMin+margin||x>rect.xMax-margin||y<rect.yMin+margin||y>rect.yMax-margin)continue;
                candidates.Add(new LayerCandidate(point,x,y));
            }
            groups=MiniMapGrouping.Build(candidates,MiniMapGrouping.Radius*scale);
            if(groups.Count>MaxClusters)
            {
                groups=groups.OrderBy(g=>(g.Categories&(1<<(int)MiniMapKind.Monster))==0).ThenBy(g=>Math.Pow(g.Anchor.X-rect.center.x,2)+Math.Pow(g.Anchor.Y-rect.center.y,2)).Take(MaxClusters).ToList();
            }
            groupFrame=frame;revision=store.Revision;fishRevision=fish.Revision;monsterRevision=monsters.Revision;previousMask=mask;previousAll=allObserved;previousDepleted=showDepleted;
            refreshAt=Time.unscaledTime+.25f;
        }
        internal void Render(ObservedLayers store,LiveLayerSnapshot fish,LiveLayerSnapshot monsters,bool enabled,LayerFilterMask mask,bool allObserved,bool showDepleted,bool showLegend,string fishLegend=null)
        {
            if(!enabled||mask.IsEmpty||!store.Ready||(!allObserved&&!Exploration.Available))
            {
                Hide();
                if(enabled&&showLegend&&!string.IsNullOrEmpty(fishLegend)&&MapBridge.TrySmallMapImage(out var target))
                    legend.Render(target,true,false,fishLegend);
                return;
            }
            try
            {
                if(!MapBridge.SmallMapAvailable)
                {
                    Hide();if(!warned){warned=true;warn("Minimap resource overlay: native map image or UV projection API unavailable.");}return;
                }
                if(!MapBridge.TrySmallMapImage(out var target)){Hide();return;}
                if(image!=target||dots==null||dots.transform.parent!=target.transform)Attach(target);
                if(!ProjectFrame(out var frame)){Hide();return;}
                var rect=image.rectTransform.rect;float scale=Scale(rect);
                if(dots.rectTransform.pivot!=image.rectTransform.pivot)
                {
                    dots.rectTransform.pivot=image.rectTransform.pivot;
                    dots.rectTransform.offsetMin=Vector2.zero;dots.rectTransform.offsetMax=Vector2.zero;
                }
                bool geometryChanged=!hasFrame||!rect.Equals(previousRect)||!frame.SameScale(previousFrame);
                bool rebuild=geometryChanged||revision!=store.Revision||fishRevision!=fish.Revision||monsterRevision!=monsters.Revision||previousMask!=mask||previousAll!=allObserved||
                    previousDepleted!=showDepleted||Time.unscaledTime>=refreshAt||frame.PanSquared(groupFrame)>36*scale*scale;
                if(rebuild)Rebuild(store,fish,monsters,frame,rect,scale,mask,allObserved,showDepleted);
                if(!dots.gameObject.activeSelf)dots.gameObject.SetActive(true);
                if(rebuild||!hasFrame||frame.PanSquared(previousFrame)>0)
                    dots.SetPoints(groups,frame,rect,scale);
                previousFrame=frame;previousRect=rect;hasFrame=true;
                legend.Render(image,showLegend,!(mask&LayerCatalog.StaticMask).IsEmpty,fishLegend,!(mask&LayerCatalog.FishMask).IsEmpty,!(mask&LayerCatalog.MonsterMask).IsEmpty);
            }
            catch(Exception e)
            {
                Hide();
                if(!warned){warned=true;warn("Minimap resource overlay unavailable: "+e);}
            }
        }
        internal void Reset()=>Detach();
        public void Dispose(){Detach();legend.Dispose();}
    }

    // Native UI white texture + custom mesh; no additional assets or pin objects.
    // Each cluster is one outlined circle. An equal sector for every represented
    // category preserves rarer objects even when many plants occupy a cluster.
    internal sealed class MiniMapDots:MaskableGraphic
    {
        internal const float MaxRadius=6.2f;
        private static readonly Color32[] Tints={
            new Color32(118,232,112,255), // plants: green
            new Color32(247,220,95,255),  // ore: gold
            new Color32(255,154,70,255),  // storage: orange
            new Color32(94,219,239,255),  // special: cyan
            new Color32(188,151,255,255), // locations: violet
            new Color32(255,99,115,255),  // spawners: red
            new Color32(100,161,255,255), // active fish: blue
            new Color32(231,55,43,255)   // live monsters: red
        };
        internal static Color32 Tint(MiniMapKind kind)=>Tints[(int)kind];
        private List<MiniMapCluster> groups=new List<MiniMapCluster>();
        private MiniMapProjection frame;
        private Rect bounds;
        private float scale=1;
        internal void SetPoints(List<MiniMapCluster> points,MiniMapProjection projection,Rect rect,float markerScale)
        {groups=points;frame=projection;bounds=rect;scale=markerScale;SetVerticesDirty();}
        private static void Vertex(VertexHelper mesh,Vector2 pos,Color32 tint)
        {
            var v=UIVertex.simpleVert;v.position=new Vector3(pos.x,pos.y,0);v.color=tint;v.uv0=Vector2.zero;mesh.AddVert(v);
        }
        internal static void Sector(VertexHelper mesh,Vector2 center,float radius,Color32 tint,float start,float sweep)
        {
            var index=mesh.currentVertCount;int steps=Mathf.Max(2,Mathf.CeilToInt(Mathf.Abs(sweep)/22.5f));
            Vertex(mesh,center,tint);
            for(int i=0;i<=steps;i++)
            {
                float a=(start+sweep*i/steps)*Mathf.Deg2Rad;
                Vertex(mesh,center+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*radius,tint);
                if(i>0)mesh.AddTriangle(index,index+i,index+i+1);
            }
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(groups==null)return;
            foreach(var group in groups)
            {
                var point=group.Anchor.World;frame.Project(point.X,point.Z,out var x,out var y);
                float r=(group.Mixed?MaxRadius:group.Count>1?5.0f:3.6f)*scale;
                if(x<bounds.xMin+r||x>bounds.xMax-r||y<bounds.yMin+r||y>bounds.yMax-r)continue;
                var center=new Vector2((float)x,(float)y);
                bool inactive=group.ActiveCategories==0;
                Sector(mesh,center,r,new Color32(18,19,23,inactive?(byte)120:(byte)235),0,360);
                int count=0;for(int i=0;i<Tints.Length;i++)if((group.Categories&(1<<i))!=0)count++;
                if(count==0)continue;
                float sweep=360f/count,offset=0,gap=count>1?3f:0;
                for(int i=0;i<Tints.Length;i++)
                {
                    int bit=1<<i;if((group.Categories&bit)==0)continue;
                    var tint=Tints[i];if((group.ActiveCategories&bit)==0)tint.a=105;
                    Sector(mesh,center,r-.95f*scale,tint,offset+gap/2,sweep-gap);offset+=sweep;
                }
            }
        }
    }
}

