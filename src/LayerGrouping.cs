using System;
using System.Collections.Generic;
using System.Linq;

namespace ValheimNavigation
{
    internal sealed class LayerCandidate
    {
        internal readonly ObservedPoint World;
        internal readonly double X,Y;
        internal LayerCandidate(ObservedPoint world,double x,double y){World=world;X=x;Y=y;}
    }
    internal sealed class LayerGroup
    {
        internal readonly LayerCandidate Anchor;
        internal readonly List<ObservedPoint> Members=new List<ObservedPoint>();
        internal int Count=>Members.Count;
        internal LayerGroup(LayerCandidate anchor){Anchor=anchor;Members.Add(anchor.World);}
    }
    internal static class LayerSelection
    {
        internal static ObservedPoint[] Snapshot(IEnumerable<LayerGroup> groups,float playerX,float playerZ)
            =>groups.SelectMany(g=>g.Members).Distinct().OrderBy(p=>DistanceSquared(p,playerX,playerZ))
                .ThenBy(p=>p.Kind).ThenBy(p=>p.X).ThenBy(p=>p.Z).ToArray();
        // Refresh moving members in their original order, drop missing ones and
        // preserve the selected member by its original slot when possible.
        internal static bool Refresh(ref ObservedPoint[] selection,ref int selected,Func<ObservedPoint,ObservedPoint> resolve)
        {
            int n=0,chosen=-1;
            for(int i=0;i<selection.Length;i++)
            {
                var p=resolve(selection[i]);if(p==null)continue;
                if(i==selected)chosen=n;
                selection[n++]=p;
            }
            selected=chosen>=0?chosen:Math.Max(0,Math.Min(selected,n-1));
            if(n==selection.Length)return false;
            Array.Resize(ref selection,n);return true;
        }
        private static double DistanceSquared(ObservedPoint p,float x,float z)
        {double dx=(double)p.X-x,dz=(double)p.Z-z;return dx*dx+dz*dz;}
    }
    // Geometry is based on the real preferred text width in scaled UI units.
    // The icon and label have distinct, padded regions; the anchor stays centered.
    internal readonly struct LayerMarkerLayout
    {
        internal readonly float Width,Height,IconWidth,IconX,LabelWidth,LabelX,LabelHeight;
        private LayerMarkerLayout(float width,float height,float iconWidth,float iconX,float labelWidth,float labelX,float labelHeight)
        {Width=width;Height=height;IconWidth=iconWidth;IconX=iconX;LabelWidth=labelWidth;LabelX=labelX;LabelHeight=labelHeight;}
        internal static LayerMarkerLayout Create(int count,float scale,float preferredTextWidth)
        {
            float icon=20*scale,height=24*scale,labelHeight=22*scale;
            if(count<=1)return new LayerMarkerLayout(height,height,icon,0,labelHeight,0,labelHeight);
            // A conservative minimum for missing/uninitialized font metrics.
            float minimum=count.ToString(System.Globalization.CultureInfo.InvariantCulture).Length*9*scale;
            if(float.IsNaN(preferredTextWidth)||float.IsInfinity(preferredTextWidth))preferredTextWidth=0;
            float label=(float)Math.Ceiling(Math.Max(minimum,preferredTextWidth)+4*scale);
            float pad=2*scale,gap=2*scale,width=pad+icon+gap+label+pad;
            return new LayerMarkerLayout(width,height,icon,-width/2+pad+icon/2,label,width/2-pad-label/2,labelHeight);
        }
        internal bool FitsHorizontally(float x,float min,float max)=>x-Width/2>=min&&x+Width/2<=max;
    }
    internal static class LayerGrouping
    {
        internal const double Radius=48;
        // Stable world-ordered anchors, independent of screen translation.
        // Neighbor cells are searched by real distance, not just cell ID.
        // Anchors cannot overlap within the radius for the same kind.
        internal static List<LayerGroup> Build(IEnumerable<LayerCandidate> candidates,double radius=Radius)
        {
            radius=Math.Max(1,radius);
            var result=new List<LayerGroup>();
            var cells=new Dictionary<Tuple<int,int,LayerKind>,List<LayerGroup>>();
            foreach(var p in candidates.OrderBy(p=>p.World.Kind).ThenBy(p=>p.World.X).ThenBy(p=>p.World.Z))
            {
                int x=(int)Math.Floor(p.X/radius),y=(int)Math.Floor(p.Y/radius);
                LayerGroup nearest=null;double best=radius*radius;
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                    if(cells.TryGetValue(Tuple.Create(x+dx,y+dy,p.World.Kind),out var list))
                        foreach(var group in list)
                        {
                            double xx=group.Anchor.X-p.X,yy=group.Anchor.Y-p.Y,d=xx*xx+yy*yy;
                            if(d<=best){nearest=group;best=d;}
                        }
                if(nearest!=null){nearest.Members.Add(p.World);continue;}
                var g=new LayerGroup(p);result.Add(g);
                var key=Tuple.Create(x,y,p.World.Kind);
                if(!cells.TryGetValue(key,out var bucket))cells.Add(key,bucket=new List<LayerGroup>());
                bucket.Add(g);
            }
            return result;
        }
    }
}

