using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ValheimNavigation
{
    internal enum LayerKind { Copper=0, Root=1, Skull=2 }
    internal static class LayerCatalog
    {
        internal static readonly LayerKind[] Kinds={LayerKind.Copper,LayerKind.Root,LayerKind.Skull};
        internal static bool TryKind(string name,out LayerKind kind)
        {
            kind=LayerKind.Copper;
            if(name==null)return false;
            if(name.EndsWith("(Clone)",StringComparison.Ordinal))name=name.Substring(0,name.Length-7).TrimEnd();
            switch(name)
            {
                case "rock4_copper":case "rock4_copper_frac":case "MineRock_Copper":return true;
                case "YggdrasilRoot":kind=LayerKind.Root;return true;
                case "giant_skull":case "giant_skull_frac":case "giant_brain":case "giant_brain_frac":kind=LayerKind.Skull;return true;
                default:return false;
            }
        }
        internal static bool Valid(LayerKind k)=>k>=LayerKind.Copper&&k<=LayerKind.Skull;
    }
    internal sealed class ObservedPoint
    {
        internal readonly LayerKind Kind;
        internal readonly float X,Z;
        internal ObservedPoint(LayerKind kind,float x,float z){Kind=kind;X=x;Z=z;}
    }
    // Local spatial index; the 1m coordinate key also coalesces the intact
    // and fractured variants at the same position. No absence-based deletion.
    internal sealed class ObservedLayers
    {
        internal const int Limit=50000;
        private const int Cell=64;
        private readonly string directory;
        private readonly Action<string> warn;
        private readonly Dictionary<string,ObservedPoint> points=new Dictionary<string,ObservedPoint>(StringComparer.Ordinal);
        private readonly Dictionary<long,List<ObservedPoint>> cells=new Dictionary<long,List<ObservedPoint>>();
        private string scope,path;
        private bool dirty;
        internal ObservedLayers(string directory,Action<string> warn){this.directory=directory;this.warn=warn;}
        internal bool Ready=>path!=null;
        internal int Count=>points.Count;
        internal int Revision{get;private set;}
        private static bool Valid(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&Math.Abs(v)<=100000;
        private static int Sector(float v)=>(int)Math.Floor(v/Cell);
        private static long CellKey(int x,int z)=>((long)x<<32)|(uint)z;
        private static string Key(LayerKind kind,float x,float z)=>((int)kind)+":"+Math.Round(x,MidpointRounding.AwayFromZero)+":"+Math.Round(z,MidpointRounding.AwayFromZero);
        private bool Insert(LayerKind kind,float x,float z)
        {
            if(!LayerCatalog.Valid(kind)||!Valid(x)||!Valid(z)||points.Count>=Limit)return false;
            string key=Key(kind,x,z);
            if(points.ContainsKey(key))return false;
            var point=new ObservedPoint(kind,x,z);points.Add(key,point);
            long cell=CellKey(Sector(x),Sector(z));
            if(!cells.TryGetValue(cell,out var list))cells.Add(cell,list=new List<ObservedPoint>());
            list.Add(point);return true;
        }
        // Skull shell and brain can have slightly different transform origins.
        // Preserve the first known position rather than counting both as skulls.
        internal bool Observe(LayerKind kind,float x,float z)
        {
            if(!Ready||!Valid(x)||!Valid(z))return false;
            if(kind==LayerKind.Skull)
                foreach(var old in Query(x-8,z-8,x+8,z+8))
                    if(old.Kind==kind&&(old.X-x)*(old.X-x)+(old.Z-z)*(old.Z-z)<=64)return false;
            if(!Insert(kind,x,z))return false;
            dirty=true;Revision++;return true;
        }
        internal IEnumerable<ObservedPoint> Query(float x0,float z0,float x1,float z1)
        {
            if(!Valid(x0)||!Valid(z0)||!Valid(x1)||!Valid(z1)||x0>x1||z0>z1)yield break;
            // At world-scale zoom, walking every empty cell can be more
            // expensive than filtering the finite observed index.
            int a=Sector(x0),b=Sector(x1),c=Sector(z0),d=Sector(z1);
            if((long)(b-a+1)*(d-c+1)>cells.Count*2L)
            {
                foreach(var p in points.Values)if(p.X>=x0&&p.X<=x1&&p.Z>=z0&&p.Z<=z1)yield return p;
                yield break;
            }
            for(int x=a;x<=b;x++)for(int z=c;z<=d;z++)
                if(cells.TryGetValue(CellKey(x,z),out var list))
                    foreach(var p in list)if(p.X>=x0&&p.X<=x1&&p.Z>=z0&&p.Z<=z1)yield return p;
        }
        internal void Switch(string next)
        {
            if(scope==next)return;
            Flush();scope=next;path=null;points.Clear();cells.Clear();dirty=false;Revision++;
            if(string.IsNullOrEmpty(next))return;
            try
            {
                Directory.CreateDirectory(directory);
                using(var hash=SHA256.Create())
                    path=Path.Combine(directory,BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(next))).Replace("-","")+".tsv");
                if(!File.Exists(path))return;
                var culture=CultureInfo.InvariantCulture;
                foreach(var line in File.ReadLines(path))
                {
                    var p=line.Split('\t');
                    if(p.Length==3&&int.TryParse(p[0],out int k)&&float.TryParse(p[1],NumberStyles.Float,culture,out float x)&&float.TryParse(p[2],NumberStyles.Float,culture,out float z))
                        Insert((LayerKind)k,x,z);
                }
            }
            catch(Exception e){path=null;points.Clear();cells.Clear();warn("Observed layer storage unavailable: "+e.Message);}
        }
        internal void Flush()
        {
            if(!dirty||path==null)return;
            try
            {
                var culture=CultureInfo.InvariantCulture;string tmp=path+".tmp";
                File.WriteAllLines(tmp,points.Values.Select(p=>((int)p.Kind).ToString(culture)+"\t"+p.X.ToString("R",culture)+"\t"+p.Z.ToString("R",culture)));
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
                dirty=false;
            }
            catch(Exception e){warn("Cannot save observed layers: "+e.Message);}
        }
    }
}
