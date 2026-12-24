using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace ValheimNavigation
{
    internal static class MapSearchMath
    {
        internal static bool Matches(string name,string query)
        {
            var words=(query??"").Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
            return words.All(w=>CultureInfo.CurrentCulture.CompareInfo.IndexOf(name??"",w,CompareOptions.IgnoreCase)>=0);
        }
        // Accept the mod's clipboard format, whitespace-separated coordinates,
        // and explicit X/Z labels. Decimal comma requires a space or semicolon
        // separator so it cannot be confused with the clipboard comma.
        internal static bool TryCoordinates(string input,out float x,out float z)
        {
            x=z=0;
            if(string.IsNullOrWhiteSpace(input))return false;
            string clean=Regex.Replace(input.Trim(),@"[xXzZхХзЗ]\s*[:=]?\s*","").Trim().Replace('−','-');
            var parts=clean.Contains(";")?clean.Split(';'):
                Regex.Split(clean,@"\s*,\s+|\s+");
            if(parts.Length!=2)parts=clean.Split(',');
            if(parts.Length!=2)return false;
            if(!Number(parts[0],out float a)||!Number(parts[1],out float b))return false;
            x=a;z=b;return true;
        }
        private static bool Number(string raw,out float value)
        {
            // Guard against nonsensical offsets; not an exploration boundary.
            return float.TryParse(raw.Trim().Replace(',','.'),NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value)
                &&!float.IsNaN(value)&&!float.IsInfinity(value)&&Math.Abs(value)<=100000;
        }
    }
}
