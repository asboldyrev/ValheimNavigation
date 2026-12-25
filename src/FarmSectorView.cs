using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore.UI;

namespace ValheimNavigation
{
    // Passive sector outlines: the provider's original center pins remain
    // untouched and are not recreated in this overlay.
    internal sealed class FarmSectorView
    {
        private sealed class Tile
        {
            internal RectTransform Root,Fill;
            internal readonly RectTransform[] Edges=new RectTransform[4];
        }
        private RectTransform root;
        private readonly List<Tile> pool=new List<Tile>();
        internal void ForgetView(){root=null;pool.Clear();}
        internal void Hide(){if(root!=null)root.gameObject.SetActive(false);}
        private static RectTransform Box(Transform parent,string name)
        {
            var r=Ui.Node(parent,name);var image=r.gameObject.AddComponent<Image>();image.raycastTarget=false;return r;
        }
        private Tile Get(int i)
        {
            if(i<pool.Count)return pool[i];
            var tile=new Tile{Root=Ui.Node(root,"Farm sector")};
            Ui.Place(tile.Root,Vector2.zero,Vector2.zero,0,0,0,0);
            tile.Fill=Box(tile.Root,"Sector fill");
            for(int j=0;j<4;j++)tile.Edges[j]=Box(tile.Root,"Sector border");
            pool.Add(tile);return tile;
        }
        private static void Segment(RectTransform r,Vector2 a,Vector2 b,Rect bounds,Color color)
        {
            double x0=a.x,y0=a.y,x1=b.x,y1=b.y;
            bool visible=MapMeasureMath.Clip(bounds.xMin,bounds.yMin,bounds.xMax,bounds.yMax,ref x0,ref y0,ref x1,ref y1);
            r.gameObject.SetActive(visible);
            if(!visible)return;
            var from=new Vector2((float)x0,(float)y0);var to=new Vector2((float)x1,(float)y1);
            var delta=to-from;var mid=(from+to)*.5f;
            Ui.Place(r,Vector2.zero,new Vector2(.5f,.5f),mid.x,mid.y,delta.magnitude,2);
            r.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            r.GetComponent<Image>().color=color;
        }
        private static bool Finite(Vector2 p)=>!float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsInfinity(p.x)&&!float.IsInfinity(p.y);
        internal void Render(Transform parent,Rect area,float factor,FarmSectorSource source,bool allObserved)
        {
            if(source.Status!=FarmSectorStatus.Ready||source.Sectors.Count==0||(!allObserved&&!Exploration.Available)){Hide();return;}
            var origin=area.center;float step=Mathf.Min(area.width,area.height)*.2f;
            if(!MapBridge.Project(new Vector3(origin.x*factor,origin.y*factor,0),out var w0)||
               !MapBridge.Project(new Vector3((origin.x+step)*factor,origin.y*factor,0),out var wx)||
               !MapBridge.Project(new Vector3(origin.x*factor,(origin.y+step)*factor,0),out var wy)){Hide();return;}
            Vector2 Project(float x,float z)
            {
                if(!MapMeasureMath.Inverse(x-w0.x,z-w0.z,wx.x-w0.x,wx.z-w0.z,wy.x-w0.x,wy.z-w0.z,out var u,out var v))
                    return new Vector2(float.NaN,float.NaN);
                return origin+new Vector2((float)u*step,(float)v*step);
            }
            if(root==null)
            {
                root=Ui.Node(parent,"FarmChunk sector overlay");Ui.Place(root,Vector2.zero,Vector2.zero,0,0,0,0);
            }
            // Below other custom overlays and controls; non-interactive.
            if(root.GetSiblingIndex()!=0)root.SetAsFirstSibling();
            root.gameObject.SetActive(true);
            var bounds=Rect.MinMaxRect(area.xMin+1,area.yMin+1,area.xMax-1,area.yMax-1);
            int used=0;float h=FarmSectorMath.HalfSize;
            foreach(var sector in source.Sectors)
            {
                var center=ZoneSystem.GetZonePos(new Vector2s(sector.X,sector.Z));
                if(!allObserved&&!Exploration.Contains(center))continue;
                var a=Project(center.x-h,center.z-h);var b=Project(center.x+h,center.z-h);
                var c=Project(center.x+h,center.z+h);var d=Project(center.x-h,center.z+h);
                if(!Finite(a)||!Finite(b)||!Finite(c)||!Finite(d))continue;
                float minX=Mathf.Min(a.x,b.x,c.x,d.x),maxX=Mathf.Max(a.x,b.x,c.x,d.x);
                float minY=Mathf.Min(a.y,b.y,c.y,d.y),maxY=Mathf.Max(a.y,b.y,c.y,d.y);
                if(maxX<bounds.xMin||minX>bounds.xMax||maxY<bounds.yMin||minY>bounds.yMax)continue;
                var tile=Get(used++);tile.Root.gameObject.SetActive(true);
                Color color=sector.Loaded?new Color(.44f,.85f,.48f,.92f):new Color(1f,.72f,.28f,.92f);
                Segment(tile.Edges[0],a,b,bounds,color);Segment(tile.Edges[1],b,c,bounds,color);
                Segment(tile.Edges[2],c,d,bounds,color);Segment(tile.Edges[3],d,a,bounds,color);
                // Only fill when the native projection is axis aligned;
                // otherwise exact clipped borders remain valid.
                bool aligned=(Mathf.Abs(a.y-b.y)<.05f&&Mathf.Abs(b.x-c.x)<.05f)||
                    (Mathf.Abs(a.x-b.x)<.05f&&Mathf.Abs(b.y-c.y)<.05f);
                float x0=Mathf.Max(minX,bounds.xMin),x1=Mathf.Min(maxX,bounds.xMax);
                float y0=Mathf.Max(minY,bounds.yMin),y1=Mathf.Min(maxY,bounds.yMax);
                tile.Fill.gameObject.SetActive(aligned&&x1>x0&&y1>y0);
                if(aligned&&x1>x0&&y1>y0)
                {
                    Ui.Place(tile.Fill,Vector2.zero,Vector2.zero,x0,y0,x1-x0,y1-y0);
                    color.a=.12f;tile.Fill.GetComponent<Image>().color=color;
                }
            }
            for(int i=used;i<pool.Count;i++)pool[i].Root.gameObject.SetActive(false);
        }
    }
}
