using System;

namespace ValheimNavigation
{
    internal sealed class MeasureState<T>
    {
        internal int Count{get;private set;}
        internal T A{get;private set;}
        internal T B{get;private set;}
        internal void Pick(T point)
        {
            if(Count==1){B=point;Count=2;}
            else{A=point;B=default;Count=1;}
        }
        internal void Reset(){Count=0;A=default;B=default;}
    }

    internal static class MapMeasureMath
    {
        // Invert the two local world-space basis vectors sampled from
        // the game's ScreenToWorldPoint. No assumptions about Z sign.
        internal static bool Inverse(double dx,double dz,double ux,double uz,double vx,double vz,out double u,out double v)
        {
            u=v=0;
            double det=ux*vz-uz*vx;
            if(double.IsNaN(det)||double.IsInfinity(det)||Math.Abs(det)<1e-10)return false;
            u=(dx*vz-dz*vx)/det;v=(ux*dz-uz*dx)/det;
            return !double.IsNaN(u)&&!double.IsInfinity(u)&&!double.IsNaN(v)&&!double.IsInfinity(v);
        }
        // Liang-Barsky line clipping in the same canvas units as map chrome.
        internal static bool Clip(double minX,double minY,double maxX,double maxY,ref double x0,ref double y0,ref double x1,ref double y1)
        {
            double dx=x1-x0,dy=y1-y0,t0=0,t1=1;
            if(!Edge(-dx,x0-minX,ref t0,ref t1)||!Edge(dx,maxX-x0,ref t0,ref t1)||
               !Edge(-dy,y0-minY,ref t0,ref t1)||!Edge(dy,maxY-y0,ref t0,ref t1))return false;
            double x=x0,y=y0;x0=x+dx*t0;y0=y+dy*t0;x1=x+dx*t1;y1=y+dy*t1;return true;
        }
        private static bool Edge(double p,double q,ref double lo,ref double hi)
        {
            if(p==0)return q>=0;
            double r=q/p;
            if(p<0){if(r>hi)return false;if(r>lo)lo=r;}
            else{if(r<lo)return false;if(r<hi)hi=r;}
            return true;
        }
        internal static string Distance(double metres,string m,string km)=>metres>=1000?
            (metres/1000).ToString("0.00",System.Globalization.CultureInfo.CurrentCulture)+" "+km:
            metres.ToString("0",System.Globalization.CultureInfo.CurrentCulture)+" "+m;
    }
}
