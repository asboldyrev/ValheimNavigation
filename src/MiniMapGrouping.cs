using System;
using System.Collections.Generic;
using System.Linq;

namespace ValheimNavigation
{
    internal enum MiniMapKind { Plants, Ore, Storage, Special, Locations, Spawners, Fish, Monster }

    // Projection of the map's current UV rectangle into the image's local UI units.
    // The affine basis comes from the game, not a hard-coded world or texture size.
    internal struct MiniMapProjection
    {
        internal readonly double X0,Y0,XX,YX,XZ,YZ;
        private MiniMapProjection(double x0,double y0,double xx,double yx,double xz,double yz)
        {X0=x0;Y0=y0;XX=xx;YX=yx;XZ=xz;YZ=yz;}
        private static bool Finite(double d)=>!double.IsNaN(d)&&!double.IsInfinity(d);
        internal static bool TryCreate(double u0,double v0,double ux,double vx,double uz,double vz,
            double uvX,double uvY,double uvW,double uvH,double left,double bottom,double width,double height,out MiniMapProjection projection)
        {
            projection=default;
            if(width<=0||height<=0||Math.Abs(uvW)<1e-10||Math.Abs(uvH)<1e-10)return false;
            double sx=width/uvW,sy=height/uvH;
            var p=new MiniMapProjection(left+(u0-uvX)*sx,bottom+(v0-uvY)*sy,ux*sx,vx*sy,uz*sx,vz*sy);
            double determinant=p.XX*p.YZ-p.XZ*p.YX;
            if(!Finite(p.X0)||!Finite(p.Y0)||!Finite(p.XX)||!Finite(p.YX)||!Finite(p.XZ)||!Finite(p.YZ)||
                !Finite(determinant)||Math.Abs(determinant)<1e-18)return false;
            projection=p;return true;
        }
        internal void Project(double x,double z,out double px,out double py)
        {px=X0+XX*x+XZ*z;py=Y0+YX*x+YZ*z;}
        internal void World(double px,double py,out double x,out double z)
        {
            double dx=px-X0,dy=py-Y0,d=XX*YZ-XZ*YX;
            x=(dx*YZ-dy*XZ)/d;z=(XX*dy-YX*dx)/d;
        }
        internal bool SameScale(MiniMapProjection other)
            =>XX==other.XX&&YX==other.YX&&XZ==other.XZ&&YZ==other.YZ;
        internal double PanSquared(MiniMapProjection other)
        {double dx=X0-other.X0,dy=Y0-other.Y0;return dx*dx+dy*dy;}
    }

    internal sealed class MiniMapCluster
    {
        internal readonly LayerCandidate Anchor;
        internal int Categories{get;private set;}
        internal int ActiveCategories{get;private set;}
        internal int Count{get;private set;}
        internal bool Mixed=>(Categories&(Categories-1))!=0;
        internal MiniMapCluster(LayerCandidate anchor){Anchor=anchor;Add(anchor.World);}
        internal void Add(ObservedPoint point)
        {
            int bit=1<<(int)MiniMapGrouping.Kind(point.Kind);
            Categories|=bit;
            if(!ResourceAvailability.Inactive(point))ActiveCategories|=bit;
            Count++;
        }
    }

    internal static class MiniMapGrouping
    {
        internal const double Radius=15;
        internal static MiniMapKind Kind(LayerKind kind)
        {
            switch(LayerCatalog.Get(kind).Category)
            {
                case LayerCategory.Plants:return MiniMapKind.Plants;
                case LayerCategory.Ore:return MiniMapKind.Ore;
                case LayerCategory.Storage:return MiniMapKind.Storage;
                case LayerCategory.Special:return MiniMapKind.Special;
                case LayerCategory.Spawner:return MiniMapKind.Spawners;
                case LayerCategory.Fish:return MiniMapKind.Fish;
                case LayerCategory.Monster:return MiniMapKind.Monster;
                default:return MiniMapKind.Locations;
            }
        }
        internal static bool Includes(ObservedPoint point,LayerFilterMask mask,bool showDepleted)
            =>LayerCatalog.Enabled(mask,point.Kind)&&ResourceAvailability.Visible(point,showDepleted);

        // Cluster ALL selected kinds together in current local UI units.
        // Fixed world-ordered real anchors avoid jitter and overlap from centroids.
        // A mixed cluster retains every category and per-category inactive state.
        internal static List<MiniMapCluster> Build(IEnumerable<LayerCandidate> candidates,double radius=Radius)
        {
            radius=Math.Max(1,radius);
            var result=new List<MiniMapCluster>();
            var cells=new Dictionary<Tuple<int,int>,List<MiniMapCluster>>();
            foreach(var p in candidates.OrderBy(p=>p.World.X).ThenBy(p=>p.World.Z).ThenBy(p=>p.World.Kind))
            {
                if(double.IsNaN(p.X)||double.IsNaN(p.Y)||double.IsInfinity(p.X)||double.IsInfinity(p.Y))continue;
                int x=(int)Math.Floor(p.X/radius),y=(int)Math.Floor(p.Y/radius);
                MiniMapCluster nearest=null;double best=radius*radius;
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                    if(cells.TryGetValue(Tuple.Create(x+dx,y+dy),out var list))
                        foreach(var group in list)
                        {
                            double xx=group.Anchor.X-p.X,yy=group.Anchor.Y-p.Y,d=xx*xx+yy*yy;
                            if(d<=best){nearest=group;best=d;}
                        }
                if(nearest!=null){nearest.Add(p.World);continue;}
                var cluster=new MiniMapCluster(p);result.Add(cluster);
                var cell=Tuple.Create(x,y);
                if(!cells.TryGetValue(cell,out var bucket))cells.Add(cell,bucket=new List<MiniMapCluster>());
                bucket.Add(cluster);
            }
            return result;
        }
    }
}

