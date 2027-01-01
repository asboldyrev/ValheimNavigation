using System;
using System.Collections.Generic;
using System.Linq;

namespace ValheimNavigation
{
    // Prefab fallback only when the live Fish bait field is unavailable.
    internal static class FishBaitCatalog
    {
        internal static string Prefab(LayerKind kind)
        {
            switch(kind)
            {
                case LayerKind.FishPerch:case LayerKind.FishPike:return "FishingBait";
                case LayerKind.FishTuna:case LayerKind.FishCoralCod:return "FishingBaitOcean";
                case LayerKind.FishTetra:return "FishingBaitCave";
                case LayerKind.FishTroll:return "FishingBaitForest";
                case LayerKind.FishHerring:return "FishingBaitSwamp";
                case LayerKind.FishGrouper:return "FishingBaitPlains";
                case LayerKind.FishAngler:case LayerKind.FishPuffer:return "FishingBaitMistlands";
                case LayerKind.FishSalmon:return "FishingBaitDeepNorth";
                case LayerKind.FishMagma:return "FishingBaitAshlands";
                default:return null;
            }
        }
    }
    internal static class LiveSearchRange
    {
        internal const int FishRadius=200,MonsterMin=100,MonsterDefault=500,MonsterMax=1000;
        internal static int MonsterRadius(int configured)=>Math.Max(MonsterMin,Math.Min(MonsterMax,configured));
        internal static bool Contains(float dx,float dz,int radius)=>dx*dx+dz*dz<=radius*radius;
    }
    // One point per currently loaded native creature. Intentionally independent
    // of ObservedLayers, its spatial index and its persistent resource state.
    internal sealed class LiveLayerSnapshot
    {
        private ObservedPoint[] points=Array.Empty<ObservedPoint>();
        private readonly Func<LayerKind,bool> accepts;
        internal LiveLayerSnapshot(Func<LayerKind,bool> accepts){this.accepts=accepts;}
        private readonly Dictionary<int,ObservedPoint> byId=new Dictionary<int,ObservedPoint>();
        internal int Revision{get;private set;}
        internal int Count=>points.Length;
        internal void Replace(IEnumerable<ObservedPoint> next)
        {
            var valid=next.Where(p=>p!=null&&p.LiveId!=0&&accepts(p.Kind)&&Finite(p.X)&&Finite(p.Z))
                .GroupBy(p=>p.LiveId).Select(g=>g.Last()).ToArray();
            if(valid.Length==0&&points.Length==0)return;
            points=valid;byId.Clear();foreach(var p in valid)byId.Add(p.LiveId,p);Revision++;
        }
        internal void Clear()
        {
            if(points.Length==0)return;
            points=Array.Empty<ObservedPoint>();byId.Clear();Revision++;
        }
        internal ObservedPoint Resolve(ObservedPoint previous)
            =>previous!=null&&previous.LiveId!=0&&byId.TryGetValue(previous.LiveId,out var p)&&p.Kind==previous.Kind?p:null;
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&Math.Abs(v)<=100000;
        internal IEnumerable<ObservedPoint> Query(float x0,float z0,float x1,float z1)
        {
            foreach(var p in points)if(p.X>=x0&&p.X<=x1&&p.Z>=z0&&p.Z<=z1)yield return p;
        }
    }
}
