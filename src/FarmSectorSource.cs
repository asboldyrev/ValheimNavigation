using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace ValheimNavigation
{
    // Read-only optional adapter for the existing FarmChunkClient 0.7.4
    // decoded snapshot. No new RPCs, pins, world loading or DLL dependency.
    internal sealed class FarmSectorSource
    {
        private const string PluginId="local.valheim.farmchunkclient";
        private readonly Action<string> warn;
        private readonly List<FarmSector> sectors=new List<FarmSector>();
        private bool warned;
        internal IReadOnlyList<FarmSector> Sectors=>sectors;
        internal FarmSectorStatus Status{get;private set;}
        internal bool Installed=>Chainloader.PluginInfos.TryGetValue(PluginId,out var p)&&p.Instance!=null;
        internal FarmSectorSource(Action<string> warn){this.warn=warn;}
        internal void Clear(){sectors.Clear();Status=FarmSectorStatus.Unavailable;}
        private static object Read(object value,string name)
        {
            if(value==null)return null;
            var field=AccessTools.Field(value.GetType(),name);
            if(field==null)throw new MissingFieldException(value.GetType().FullName,name);
            return field.GetValue(value);
        }
        private static bool Flag(object value,string name)=>Read(value,name) is bool b&&b;
        internal void Refresh(bool enabled)
        {
            Clear();
            if(!enabled)return;
            try
            {
                if(!Chainloader.PluginInfos.TryGetValue(PluginId,out var plugin)||plugin.Instance==null||
                    !plugin.Instance.enabled||ZNet.instance==null||Player.m_localPlayer==null||string.IsNullOrEmpty(GamePins.Scope()))return;
                var stats=Read(plugin.Instance,"stats");
                if(stats==null)return;
                if(!(Read(stats,"integration") is ConfigEntry<bool> integration)||!integration.Value||
                    Flag(stats,"disabled")||Flag(stats,"failed")){Status=FarmSectorStatus.Disabled;return;}
                if(!ReferenceEquals(Read(stats,"world"),ZNet.instance)){Status=FarmSectorStatus.Waiting;return;}
                if(!Flag(stats,"supported")){Status=FarmSectorStatus.Waiting;return;}
                var snapshot=Read(stats,"snapshot");
                if(snapshot==null){Status=FarmSectorStatus.Waiting;return;}
                if(!(Read(stats,"lastReply") is float reply)||!FarmSectorMath.Fresh(Time.realtimeSinceStartup,reply))
                {Status=FarmSectorStatus.Stale;return;}
                if(!(Read(snapshot,"Farms") is IEnumerable farms))return;
                var seen=new HashSet<long>();
                foreach(var farm in farms)
                {
                    if(sectors.Count>=16)break; // Current provider protocol caps active list at 16.
                    if(!(Read(farm,"X") is int x)||!(Read(farm,"Z") is int z)||!FarmSectorMath.Valid(x,z)||
                        !FarmSectorMath.TryLoaded(Read(farm,"Loaded") as string,out bool loaded))continue;
                    long key=((long)x<<32)|(uint)z;
                    if(seen.Add(key))sectors.Add(new FarmSector(x,z,loaded));
                }
                Status=FarmSectorStatus.Ready;
            }
            catch(Exception e)
            {
                Clear();
                if(!warned){warned=true;warn("Optional FarmChunk sector integration unavailable: "+e.Message);}
            }
        }
    }
}
