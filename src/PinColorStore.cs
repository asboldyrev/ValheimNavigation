using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ValheimNavigation
{
    internal static class PinPalette
    {
        // Stable IDs in local storage. Do not reorder or reuse IDs.
        private static readonly int[] rgb={0,0xF47777,0xF6AF64,0xF5D76B,0x86D49B,0x80C7F5,0xC6A0F4,0x70D9D5};
        internal static int Count=>rgb.Length;
        internal static bool Valid(int id)=>id>=0&&id<Count;
        internal static int Rgb(int id)=>Valid(id)?rgb[id]:0;
    }

    internal sealed class PinColorStore
    {
        private readonly string directory;
        private readonly Action<string> warn;
        private readonly Dictionary<string,int> values=new Dictionary<string,int>(StringComparer.Ordinal);
        private string scope,path;
        private bool dirty;
        internal PinColorStore(string directory,Action<string> warn){this.directory=directory;this.warn=warn;}
        internal bool Ready=>path!=null;
        internal bool Any=>values.Count>0;
        internal int Get(string key)=>key!=null&&values.TryGetValue(key,out var value)?value:0;
        internal void Switch(string next)
        {
            if(scope==next)return;
            Flush();scope=next;path=null;values.Clear();dirty=false;
            if(string.IsNullOrEmpty(next))return;
            try
            {
                Directory.CreateDirectory(directory);
                using(var hash=SHA256.Create())
                    path=Path.Combine(directory,BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(next))).Replace("-","")+".txt");
                if(File.Exists(path))foreach(var line in File.ReadLines(path))
                {
                    int split=line.IndexOf('\t');
                    if(split<=0||split==line.Length-1||!int.TryParse(line.Substring(0,split),NumberStyles.None,CultureInfo.InvariantCulture,out int id)||id==0||!PinPalette.Valid(id))continue;
                    values[line.Substring(split+1)]=id;
                }
            }
            catch(Exception e){path=null;values.Clear();warn("Pin color storage unavailable: "+e.Message);}
        }
        internal void Set(string key,int id)=>Commit(key,key,id);
        internal void Commit(string previous,string next,int id)
        {
            if(!Ready||string.IsNullOrEmpty(next)||!PinPalette.Valid(id))return;
            if(previous!=null&&previous!=next)dirty|=values.Remove(previous);
            if(id==0)dirty|=values.Remove(next);
            else if(Get(next)!=id){values[next]=id;dirty=true;}
            Flush();
        }
        internal void Flush()
        {
            if(!dirty||path==null)return;
            try
            {
                string tmp=path+".tmp";
                File.WriteAllLines(tmp,values.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>p.Value.ToString(CultureInfo.InvariantCulture)+"\t"+p.Key).ToArray());
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
                dirty=false;
            }
            catch(Exception e){warn("Cannot save pin colors: "+e.Message);}
        }
    }
}
