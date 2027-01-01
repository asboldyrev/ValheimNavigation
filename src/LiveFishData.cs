using System;
using System.Collections.Generic;
using System.Linq;

namespace ValheimNavigation
{
    // One point per currently loaded native fish. Intentionally independent
    // of ObservedLayers, its spatial index and its persistent resource state.
    internal sealed class LiveFishSnapshot
    {
        private ObservedPoint[] points=Array.Empty<ObservedPoint>();
        internal int Revision{get;private set;}
        internal int Count=>points.Length;
        internal void Replace(IEnumerable<ObservedPoint> next)
        {
            var valid=next.Where(p=>p!=null&&LayerCatalog.IsFish(p.Kind)&&Finite(p.X)&&Finite(p.Z)).ToArray();
            if(valid.Length==0&&points.Length==0)return;
            points=valid;Revision++;
        }
        internal void Clear()
        {
            if(points.Length==0)return;
            points=Array.Empty<ObservedPoint>();Revision++;
        }
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&Math.Abs(v)<=100000;
        internal IEnumerable<ObservedPoint> Query(float x0,float z0,float x1,float z1)
        {
            foreach(var p in points)if(p.X>=x0&&p.X<=x1&&p.Z>=z0&&p.Z<=z1)yield return p;
        }
    }
}
