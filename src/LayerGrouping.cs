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
        internal int Count=1;
        internal LayerGroup(LayerCandidate anchor){Anchor=anchor;}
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
                if(nearest!=null){nearest.Count++;continue;}
                var g=new LayerGroup(p);result.Add(g);
                var key=Tuple.Create(x,y,p.World.Kind);
                if(!cells.TryGetValue(key,out var bucket))cells.Add(key,bucket=new List<LayerGroup>());
                bucket.Add(g);
            }
            return result;
        }
    }
}
