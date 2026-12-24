using System;
using System.Globalization;
using System.Text;
namespace ValheimNavigation
{
    internal static class NavigationMath
    {
        internal static double Normalize(double a)=>((a%360)+360)%360;
        internal static double Delta(double target,double heading)=>Normalize(target-heading+180)-180;
        internal static double Bearing(double dx,double dz)=>Normalize(Math.Atan2(dx,dz)*180/Math.PI);
        internal static double Distance(double dx,double dz)=>Math.Sqrt(dx*dx+dz*dz);
        internal static string PinKey(float x,float z,int type,string name)
        {
            var c=CultureInfo.InvariantCulture;
            return Math.Round(x,1,MidpointRounding.AwayFromZero).ToString("F1",c)+"|"+
                Math.Round(z,1,MidpointRounding.AwayFromZero).ToString("F1",c)+"|"+type.ToString(c)+"|"+
                Convert.ToBase64String(Encoding.UTF8.GetBytes(name??""));
        }
        internal static string FormatDistance(double metres,string m,string km)=>metres>=1000?
            (metres/1000).ToString("0.0",CultureInfo.CurrentCulture)+" "+km:
            Math.Round(metres).ToString("0",CultureInfo.CurrentCulture)+" "+m;
        internal static bool Fits(double delta,double fieldOfView)=>Math.Abs(delta)<=fieldOfView/2;
    }
}
