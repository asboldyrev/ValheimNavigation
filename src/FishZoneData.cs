using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ValheimNavigation
{
    internal sealed class FishZoneRule
    {
        internal readonly int Species,Biomes;
        internal readonly float MinAltitude,MaxAltitude;
        internal FishZoneRule(int species,int biomes,float min,float max)
        {Species=species;Biomes=biomes;MinAltitude=min;MaxAltitude=max;}
        internal ulong Match(int biome,float altitude)
            =>altitude<0&&altitude>=MinAltitude&&altitude<=MaxAltitude&&(Biomes&biome)!=0?FishZoneMath.Bit(Species):0;
    }
    internal static class FishZoneMath
    {
        internal const int Step=4;
        internal const int Radius=100;
        internal static ulong Bit(int species)=>species>=1&&species<=64?1UL<<(species-1):0;
        internal static int Cell(float p)=>(int)Math.Floor(p/Step);
        internal static float Center(int cell)=>(cell+.5f)*Step;
        internal static bool Valid(int cell)=>cell>=-25000&&cell<25000;
        internal static int Species(string name)
        {
            if(name==null||!name.StartsWith("Fish",StringComparison.Ordinal)||
               !int.TryParse(name.Substring(4),NumberStyles.None,CultureInfo.InvariantCulture,out int id)||
               Bit(id)==0||name!="Fish"+id.ToString(CultureInfo.InvariantCulture))return 0;
            return id;
        }
        internal static ulong Match(IEnumerable<FishZoneRule> rules,int biome,float altitude)
        {
            ulong mask=0;foreach(var rule in rules)mask|=rule.Match(biome,altitude);return mask;
        }
    }
    internal struct FishZoneCell
    {
        internal readonly int X,Z;
        internal readonly ulong Mask;
        internal FishZoneCell(int x,int z,ulong mask){X=x;Z=z;Mask=mask;}
    }
    internal struct FishZoneSpan
    {
        internal readonly int Start,End,Z;
        internal FishZoneSpan(int start,int end,int z){Start=start;End=end;Z=z;}
        internal static List<FishZoneSpan> Merge(IEnumerable<FishZoneCell> cells)
        {
            var result=new List<FishZoneSpan>();
            foreach(var row in cells.GroupBy(p=>p.Z).OrderBy(g=>g.Key))
            {
                int start=0,end=0;bool any=false;
                foreach(int x in row.Select(p=>p.X).Distinct().OrderBy(x=>x))
                {
                    if(!any){start=end=x;any=true;}
                    else if(x==end+1)end=x;
                    else{result.Add(new FishZoneSpan(start,end,row.Key));start=end=x;}
                }
                if(any)result.Add(new FishZoneSpan(start,end,row.Key));
            }
            return result;
        }
    }
    // A separate local cache; never creates native pins or modifies resource TSVs.
    // Positive observations only, resampling removes areas no longer suitable.
    internal sealed class FishZoneStore
    {
        internal const int Limit=300000;
        private const int BucketSize=16;
        private readonly string directory;
        private readonly Action<string> warn;
        private readonly Dictionary<long,Dictionary<long,FishZoneCell>> buckets=new Dictionary<long,Dictionary<long,FishZoneCell>>();
        private string scope,path;
        private bool dirty;
        internal int Count{get;private set;}
        internal int Revision{get;private set;}
        internal bool Ready=>path!=null;
        internal FishZoneStore(string directory,Action<string> warn){this.directory=directory;this.warn=warn;}
        private static long Key(int x,int z)=>((long)x<<32)|(uint)z;
        private static int Bucket(int p)=>(int)Math.Floor(p/(double)BucketSize);
        internal bool Set(int x,int z,ulong mask)
        {
            if(!Ready||!FishZoneMath.Valid(x)||!FishZoneMath.Valid(z))return false;
            long bucketKey=Key(Bucket(x),Bucket(z)),key=Key(x,z);
            buckets.TryGetValue(bucketKey,out var bucket);
            bool exists=bucket!=null&&bucket.ContainsKey(key);
            if(mask==0)
            {
                if(!exists)return false;
                bucket.Remove(key);Count--;if(bucket.Count==0)buckets.Remove(bucketKey);
            }
            else
            {
                if(exists&&bucket[key].Mask==mask||!exists&&Count>=Limit)return false;
                if(bucket==null)buckets.Add(bucketKey,bucket=new Dictionary<long,FishZoneCell>());
                bucket[key]=new FishZoneCell(x,z,mask);if(!exists)Count++;
            }
            dirty=true;Revision++;return true;
        }
        internal IEnumerable<FishZoneCell> Query(int x0,int z0,int x1,int z1)
        {
            if(!Ready||x0>x1||z0>z1)yield break;
            x0=Math.Max(-25000,x0);z0=Math.Max(-25000,z0);
            x1=Math.Min(24999,x1);z1=Math.Min(24999,z1);
            int a=Bucket(x0),b=Bucket(x1),c=Bucket(z0),d=Bucket(z1);
            if(x0>x1||z0>z1)yield break;
            if((long)(b-a+1)*(d-c+1)>buckets.Count*2L)
            {
                foreach(var bucket in buckets.Values)foreach(var p in bucket.Values)
                    if(p.X>=x0&&p.X<=x1&&p.Z>=z0&&p.Z<=z1)yield return p;
                yield break;
            }
            for(int x=a;x<=b;x++)for(int z=c;z<=d;z++)
                if(buckets.TryGetValue(Key(x,z),out var bucket))foreach(var p in bucket.Values)
                    if(p.X>=x0&&p.X<=x1&&p.Z>=z0&&p.Z<=z1)yield return p;
        }
        internal void Switch(string next)
        {
            if(scope==next)return;
            Flush();scope=next;path=null;buckets.Clear();Count=0;dirty=false;Revision++;
            if(string.IsNullOrEmpty(next))return;
            try
            {
                Directory.CreateDirectory(directory);
                using(var hash=SHA256.Create())
                    path=Path.Combine(directory,BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(next))).Replace("-","")+".tsv");
                if(!File.Exists(path))return;
                foreach(var line in File.ReadLines(path))
                {
                    var p=line.Split('\t');
                    if(p.Length==3&&int.TryParse(p[0],NumberStyles.Integer,CultureInfo.InvariantCulture,out int x)&&
                       int.TryParse(p[1],NumberStyles.Integer,CultureInfo.InvariantCulture,out int z)&&
                       ulong.TryParse(p[2],NumberStyles.HexNumber,CultureInfo.InvariantCulture,out ulong mask)&&mask!=0)Set(x,z,mask);
                    if(Count>=Limit)break;
                }
                dirty=false;
            }
            catch(Exception e){path=null;buckets.Clear();Count=0;dirty=false;warn("Fishing-zone cache unavailable: "+e.Message);}
        }
        internal void Flush()
        {
            if(!dirty||path==null)return;
            try
            {
                var culture=CultureInfo.InvariantCulture;string tmp=path+".tmp";
                File.WriteAllLines(tmp,buckets.Values.SelectMany(b=>b.Values).Select(p=>
                    p.X.ToString(culture)+"\t"+p.Z.ToString(culture)+"\t"+p.Mask.ToString("X",culture)));
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
                dirty=false;
            }
            catch(Exception e){warn("Cannot save fishing zones: "+e.Message);}
        }
    }
}
