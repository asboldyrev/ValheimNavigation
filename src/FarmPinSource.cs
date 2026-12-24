using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;

namespace ValheimNavigation
{
    // Optional adapter for FarmChunkClient 0.7.3. It reads the exact list of
    // farm pins, rather than treating every transient vanilla pin as a target.
    // FarmChunk removes its map pins on map close; retain the last observed
    // position/name/icon locally until the next authoritative map update.
    internal sealed class FarmPinSource
    {
        private const string PluginId="local.valheim.farmchunkclient";
        private readonly Action<string> warn;
        private readonly List<Minimap.PinData> cached=new List<Minimap.PinData>();
        private ZNet world;
        private Player player;
        private string scope;
        private bool warned;
        internal List<Minimap.PinData> Pins=>cached;
        internal FarmPinSource(Action<string> warn){this.warn=warn;}
        internal void Clear(){cached.Clear();world=null;player=null;scope=null;}
        private static object Read(object instance,string name)
        {
            if(instance==null)return null;
            var field=AccessTools.Field(instance.GetType(),name);
            if(field==null)throw new MissingFieldException(instance.GetType().FullName,name);
            return field.GetValue(instance);
        }
        private static bool Flag(object instance,string name)=>Read(instance,name) is bool b&&b;
        private static bool Enabled(object instance,string name)=>Read(instance,name) is ConfigEntry<bool> c&&c.Value;
        internal void Refresh(bool enabled)
        {
            try
            {
                if(!enabled||ZNet.instance==null||Player.m_localPlayer==null||
                    !Chainloader.PluginInfos.TryGetValue(PluginId,out var plugin)||plugin.Instance==null||!plugin.Instance.enabled)
                {Clear();return;}
                string current=GamePins.Scope();
                if(world!=ZNet.instance||player!=Player.m_localPlayer||scope!=current)
                {Clear();world=ZNet.instance;player=Player.m_localPlayer;scope=current;}
                var stats=Read(plugin.Instance,"stats");
                if(stats==null||!Enabled(stats,"integration")||!Enabled(stats,"mapPins")||
                    !ReferenceEquals(Read(stats,"world"),ZNet.instance)||!Flag(stats,"supported")||Flag(stats,"failed")||Flag(stats,"disabled"))
                {cached.Clear();return;}
                if(!GamePins.Large)return;
                var map=Read(stats,"map");
                var live=Read(map,"pins") as List<Minimap.PinData>;
                if(live==null){cached.Clear();return;}
                cached.Clear();
                foreach(var pin in live)
                    if(pin!=null)cached.Add(pin);
            }
            catch(Exception e)
            {
                Clear();
                if(!warned){warned=true;warn("Optional FarmChunk integration unavailable: "+e.Message);}
            }
        }
    }
}
