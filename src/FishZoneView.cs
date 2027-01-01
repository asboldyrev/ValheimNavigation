using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimNavigation
{
    internal sealed class FishZoneView:IDisposable
    {
        private readonly Action<string> warn;
        private RawImage image;
        private FishZoneGraphic graphic;
        private Vector2 origin,east,north;
        private bool hasBasis,hasFrame,warned;
        private MiniMapProjection previous,queried;
        private Rect previousRect;
        private int revision=-1;
        private ulong previousMask;
        private float refreshAt,fogAt;
        private List<FishZoneSpan> spans=new List<FishZoneSpan>();
        internal FishZoneView(Action<string> warn){this.warn=warn;}
        internal void Hide()
        {
            if(graphic!=null&&graphic.gameObject.activeSelf)graphic.gameObject.SetActive(false);
            hasFrame=false;revision=-1;
        }
        internal void Reset()
        {
            Hide();if(graphic!=null)UnityEngine.Object.Destroy(graphic.gameObject);
            image=null;graphic=null;hasBasis=false;spans.Clear();
        }
        private void Attach(RawImage target)
        {
            Reset();image=target;
            var go=new GameObject("ValheimNavigation fishing zones",typeof(RectTransform),typeof(CanvasRenderer),typeof(FishZoneGraphic));
            var r=(RectTransform)go.transform;r.SetParent(image.rectTransform,false);r.SetAsFirstSibling();
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.pivot=image.rectTransform.pivot;
            r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
            graphic=go.GetComponent<FishZoneGraphic>();graphic.raycastTarget=false;graphic.maskable=true;
        }
        private bool Frame(out MiniMapProjection frame)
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
        private static int Cell(double world)=>FishZoneMath.Cell((float)Math.Max(-100000,Math.Min(99999,world)));
        private void Rebuild(FishZoneStore store,MiniMapProjection frame,Rect rect,ulong mask)
        {
            // Cache a viewport plus margin; keep the same spans while panning
            // and reproject them every frame rather than scanning again.
            const float margin=32;
            double x0=double.PositiveInfinity,z0=double.PositiveInfinity,x1=double.NegativeInfinity,z1=double.NegativeInfinity;
            foreach(double x in new[]{(double)rect.xMin-margin,rect.xMax+margin})
                foreach(double y in new[]{(double)rect.yMin-margin,rect.yMax+margin})
                {
                    frame.World(x,y,out var wx,out var wz);
                    x0=Math.Min(x0,wx);x1=Math.Max(x1,wx);z0=Math.Min(z0,wz);z1=Math.Max(z1,wz);
                }
            // Recheck the native fog on display as well as collection, so
            // previously cached cells cannot bypass an exploration reset.
            var cells=store.Query(Cell(x0)-1,Cell(z0)-1,Cell(x1)+1,Cell(z1)+1)
                .Where(p=>(p.Mask&mask)!=0&&Exploration.Contains(new Vector3(FishZoneMath.Center(p.X),0,FishZoneMath.Center(p.Z))));
            spans=FishZoneSpan.Merge(cells);
            revision=store.Revision;previousMask=mask;queried=frame;refreshAt=Time.unscaledTime+.75f;fogAt=Time.unscaledTime+5f;
        }
        internal void Render(FishZoneSource source,int species,bool enabled)
        {
            if(!enabled||!source.Ready||source.Selection(species)==0){Hide();return;}
            try
            {
                RawImage target;
                bool found=GamePins.Large?MapBridge.TryLargeMapImage(out target):MapBridge.TrySmallMapImage(out target);
                if(!found){Hide();return;}
                if(image!=target||graphic==null||graphic.transform.parent!=target.transform)Attach(target);
                if(!Frame(out var frame)){Hide();return;}
                // Native world map is north-up; decline unknown projections
                // instead of drawing false, unrotated rectangles.
                if(Math.Abs(frame.XZ)>1e-8||Math.Abs(frame.YX)>1e-8){Hide();return;}
                var rect=image.rectTransform.rect;
                if(graphic.rectTransform.pivot!=image.rectTransform.pivot)
                {
                    graphic.rectTransform.pivot=image.rectTransform.pivot;
                    graphic.rectTransform.offsetMin=Vector2.zero;graphic.rectTransform.offsetMax=Vector2.zero;
                }
                ulong mask=source.Selection(species);
                bool geometry=!hasFrame||!rect.Equals(previousRect)||!frame.SameScale(previous);
                bool rebuild=geometry||previousMask!=mask||
                    Time.unscaledTime>=fogAt||revision!=source.Store.Revision&&Time.unscaledTime>=refreshAt||frame.PanSquared(queried)>24*24;
                if(rebuild)Rebuild(source.Store,frame,rect,mask);
                if(graphic.transform.GetSiblingIndex()!=0)graphic.transform.SetAsFirstSibling();
                if(!graphic.gameObject.activeSelf)graphic.gameObject.SetActive(true);
                if(rebuild||geometry||frame.PanSquared(previous)>0)graphic.SetZones(spans,frame,rect);
                previous=frame;previousRect=rect;hasFrame=true;
            }
            catch(Exception e)
            {
                Hide();if(!warned){warned=true;warn("Fishing-zone overlay unavailable: "+e);}
            }
        }
        public void Dispose()=>Reset();
    }
    // One passive mesh rather than a GameObject or map pin for every cell.
    // Contiguous samples are merged into runs; clip to the actual map image.
    internal sealed class FishZoneGraphic:MaskableGraphic
    {
        internal static readonly Color32 Tint=new Color32(38,225,222,102);
        private const int MaxQuads=15000;
        private List<FishZoneSpan> spans;
        private MiniMapProjection frame;
        private Rect bounds;
        internal void SetZones(List<FishZoneSpan> zones,MiniMapProjection projection,Rect rect)
        {spans=zones;frame=projection;bounds=rect;SetVerticesDirty();}
        private static void Vertex(VertexHelper mesh,float x,float y)
        {var v=UIVertex.simpleVert;v.position=new Vector3(x,y,0);v.color=Tint;mesh.AddVert(v);}
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(spans==null)return;
            int used=0;float step=FishZoneMath.Step;
            foreach(var span in spans)
            {
                frame.Project(span.Start*step,span.Z*step,out var x0,out var y0);
                frame.Project((span.End+1)*step,(span.Z+1)*step,out var x1,out var y1);
                float left=Mathf.Max(bounds.xMin,(float)Math.Min(x0,x1)),right=Mathf.Min(bounds.xMax,(float)Math.Max(x0,x1));
                float bottom=Mathf.Max(bounds.yMin,(float)Math.Min(y0,y1)),top=Mathf.Min(bounds.yMax,(float)Math.Max(y0,y1));
                if(right<=left||top<=bottom)continue;
                int i=mesh.currentVertCount;Vertex(mesh,left,bottom);Vertex(mesh,left,top);Vertex(mesh,right,top);Vertex(mesh,right,bottom);
                mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
                if(++used>=MaxQuads)break; // Unity UI's 65k vertex limit
            }
        }
    }
}
