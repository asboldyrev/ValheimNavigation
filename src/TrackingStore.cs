using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
namespace ValheimNavigation
{
    internal sealed class TrackingStore
    {
        private readonly string directory;
        private readonly Action<string> warn;
        private readonly HashSet<string> keys=new HashSet<string>(StringComparer.Ordinal);
        private string scope,path;
        private bool dirty;
        internal TrackingStore(string directory,Action<string> warn){this.directory=directory;this.warn=warn;}
        internal bool Ready=>path!=null;
        internal bool Contains(string key)=>keys.Contains(key);
        internal void Switch(string next)
        {
            if(scope==next)return;
            Flush();
            scope=next;path=null;keys.Clear();dirty=false;
            if(string.IsNullOrEmpty(next))return;
            try
            {
                Directory.CreateDirectory(directory);
                using(var hash=SHA256.Create())
                    path=Path.Combine(directory,BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(next))).Replace("-","")+".txt");
                if(File.Exists(path))foreach(var line in File.ReadLines(path))if(!string.IsNullOrEmpty(line))keys.Add(line);
            }
            catch(Exception e){path=null;keys.Clear();warn("Tracking storage unavailable: "+e.Message);}
        }
        internal void Toggle(string key)
        {
            if(!Ready)return;
            if(!keys.Remove(key))keys.Add(key);
            dirty=true;Flush();
        }
        internal void Set(string key,bool value)
        {
            if(!Ready)return;
            bool changed=value?keys.Add(key):keys.Remove(key);
            if(changed){dirty=true;Flush();}
        }
        internal void Replace(string previous,string next,bool tracked)
        {
            if(!Ready)return;
            if(previous!=next)keys.Remove(previous);
            if(tracked)keys.Add(next);else keys.Remove(next);
            dirty=true;Flush();
        }
        internal void Clear(){if(!Ready)return;keys.Clear();dirty=true;Flush();}
        internal void Flush()
        {
            if(!dirty||path==null)return;
            try
            {
                string tmp=path+".tmp";
                File.WriteAllLines(tmp,keys.OrderBy(k=>k,StringComparer.Ordinal).ToArray());
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
                dirty=false;
            }
            catch(Exception e){warn("Cannot save tracked pins: "+e.Message);}
        }
    }
}
