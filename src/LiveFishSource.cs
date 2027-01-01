using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ValheimNavigation
{
    // Observe instantiated Fish components only. No unloaded ZDO lookup,
    // creature spawning, saved pins, or server requests.
    internal sealed class LiveFishSource:IDisposable
    {
        private static readonly FieldInfo ZoneCtrl=AccessTools.Field(typeof(ZoneSystem),"m_zoneCtrlPrefab");
        private const float SampleInterval=.5f;
        private readonly Action<string> warn;
        private readonly Harmony hooks=new Harmony(NavigationPlugin.Guid+".live-fish");
        private static LiveFishSource instance;
        private readonly HashSet<Fish> loaded=new HashSet<Fish>();
        private readonly Dictionary<LayerKind,LayerBiome> homes=new Dictionary<LayerKind,LayerBiome>();
        private bool collecting,hooked,warned,habitatWarned,baitWarned;
        private string scope;
        private float nextSample,nextSeed,nextHabitat;
        private LayerFilterMask previousMask;
        private bool previousAll,previousInterior;
        internal LiveLayerSnapshot Snapshot{get;}=new LiveLayerSnapshot(LayerCatalog.IsFish);
        internal int CatalogRevision{get;private set;}
        internal LiveFishSource(Action<string> warn)
        {
            this.warn=warn;instance=this;
            try
            {
                var awake=AccessTools.Method(typeof(Fish),"Awake",Type.EmptyTypes);
                if(awake==null)return;
                hooks.Patch(awake,postfix:new HarmonyMethod(typeof(LiveFishSource),nameof(FishAwake)));
                hooked=true;
            }
            catch(Exception e){warn("Fish lifecycle hook unavailable; using throttled scene scans: "+e.Message);}
        }
        private static void FishAwake(Fish __instance)
        {
            if(instance!=null&&instance.collecting&&__instance!=null)instance.loaded.Add(__instance);
        }
        internal LayerBiome Home(LayerKind kind)=>homes.TryGetValue(kind,out var home)?home:LayerCatalog.Biome(kind);
        private static IEnumerable<LayerBiome> Habitats(int mask)
        {
            var known=new[]{
                new{Native="Meadows",Home=LayerBiome.Meadows},new{Native="BlackForest",Home=LayerBiome.BlackForest},
                new{Native="Swamp",Home=LayerBiome.Swamp},new{Native="Mountain",Home=LayerBiome.Mountains},
                new{Native="Plains",Home=LayerBiome.Plains},new{Native="Mistlands",Home=LayerBiome.Mistlands},
                new{Native="AshLands",Home=LayerBiome.Ashlands},new{Native="DeepNorth",Home=LayerBiome.DeepNorth},
                new{Native="Ocean",Home=LayerBiome.Ocean}};
            int covered=0;
            foreach(var pair in known)
            {
                if(!Enum.TryParse(pair.Native,true,out Heightmap.Biome biome))continue;
                int bit=(int)biome;covered|=bit;
                if((mask&bit)!=0)yield return pair.Home;
            }
            if((mask&~covered)!=0)yield return LayerBiome.Shared;
        }
        // Native spawn definitions are used only for grouping live species; no terrain survey.
        private static object Read(object value,string field)=>value==null?null:AccessTools.Field(value.GetType(),field)?.GetValue(value);
        private static IEnumerable<object> SpawnEntries()
        {
            var zone=ZoneSystem.instance;
            if(zone==null||ZoneCtrl==null)yield break;
            var prefab=ZoneCtrl.GetValue(zone) as GameObject;
            var system=prefab==null?null:prefab.GetComponent<SpawnSystem>();
            if(system==null)yield break;
            if(Read(system,"m_spawnLists") is IEnumerable groups)
                foreach(var group in groups)if(Read(group,"m_spawners") is IEnumerable spawners)
                    foreach(var spawn in spawners)yield return spawn;
            if(Read(system,"m_spawners") is IEnumerable oldList)
                foreach(var spawn in oldList)yield return spawn;
        }
        private static bool EnabledPrefab(object spawn,out GameObject prefab)
        {
            prefab=Read(spawn,"m_prefab") as GameObject;
            return prefab!=null&&Read(spawn,"m_enabled") is bool enabled&&enabled&&
                !(Read(spawn,"m_devDisabled") is bool disabled&&disabled)&&
                !(Read(spawn,"m_spawnChance") is float chance&&chance<=0);
        }
        private void RefreshHabitats(float now)
        {
            if(now<nextHabitat)return;
            nextHabitat=now+5;
            try
            {
                var biomes=new Dictionary<LayerKind,int>();
                foreach(var spawn in SpawnEntries())
                {
                    if(!EnabledPrefab(spawn,out var prefab)||!LayerCatalog.TryFishKind(prefab.name,out var kind)||
                       prefab.GetComponent<Fish>()==null||!(Read(spawn,"m_biome") is Heightmap.Biome flags)||(int)flags==0)continue;
                    biomes.TryGetValue(kind,out int mask);biomes[kind]=mask|(int)flags;
                }
                if(biomes.Count==0)return; // use documented vanilla home groups until game rules load
                var next=biomes.ToDictionary(p=>p.Key,p=>LayerCatalog.FishHome(Habitats(p.Value)));
                if(next.Count!=homes.Count||next.Any(p=>!homes.TryGetValue(p.Key,out var h)||h!=p.Value))
                {
                    homes.Clear();foreach(var pair in next)homes.Add(pair.Key,pair.Value);CatalogRevision++;
                }
                nextHabitat=now+30;
            }
            catch(Exception e){if(!habitatWarned){habitatWarned=true;warn("Fish habitat groups: using vanilla fallback for unavailable spawn rules. "+e.Message);}}
        }
        // Observe native bait settings on the selected instance, not inferred habitat.
        // ItemDrop includes the game's localized name and icon; no inventory changes.
        internal ItemDrop[] Baits(ObservedPoint point)
        {
            if(point==null||!LayerCatalog.IsFish(point.Kind))return Array.Empty<ItemDrop>();
            try
            {
                var fish=loaded.FirstOrDefault(f=>f!=null&&f.GetInstanceID()==point.LiveId);
                if(fish!=null&&Read(fish,"m_baits") is System.Collections.IEnumerable entries)
                {
                    var result=new List<ItemDrop>();
                    var seen=new HashSet<string>(StringComparer.Ordinal);
                    foreach(var entry in entries)
                    {
                        if(Read(entry,"m_chance") is float chance&&chance<=0)continue;
                        if(!(Read(entry,"m_bait") is ItemDrop bait)||bait==null||bait.m_itemData?.m_shared==null)continue;
                        if(seen.Add(bait.m_itemData.m_shared.m_name))result.Add(bait);
                    }
                    return result.ToArray(); // authoritative even if no bait is accepted
                }
            }
            catch(Exception e){if(!baitWarned){baitWarned=true;warn("Live fish bait settings unavailable; using vanilla fallback: "+e.Message);}}
            var name=FishBaitCatalog.Prefab(point.Kind);
            var prefab=name==null||ObjectDB.instance==null?null:ObjectDB.instance.GetItemPrefab(name);
            var fallback=prefab==null?null:prefab.GetComponent<ItemDrop>();
            return fallback==null?Array.Empty<ItemDrop>():new[]{fallback};
        }
        private void Stop()
        {
            collecting=false;loaded.Clear();Snapshot.Clear();nextSeed=nextSample=0;
        }
        internal void Switch(string next)
        {
            if(scope==next)return;
            Stop();scope=next;homes.Clear();nextHabitat=0;CatalogRevision++;
            warned=habitatWarned=baitWarned=false;previousMask=default;
        }
        internal void Tick(Vector3 player,LayerFilterMask mask,bool enabled,bool display,bool allObserved)
        {
            if(!enabled||string.IsNullOrEmpty(scope)||ZNetScene.instance==null){Stop();return;}
            float now=Time.unscaledTime;
            RefreshHabitats(now);
            var fishMask=mask&LayerCatalog.FishMask;
            if(fishMask.IsEmpty){Stop();return;}
            try
            {
                if(!collecting){collecting=true;nextSeed=nextSample=0;}
                // Normally seed once and register new instances through Awake.
                // Occasional reconciliation also covers objects enabled later
                // and game versions where the native hook is unavailable.
                if(now>=nextSeed)
                {
                    nextSeed=now+(hooked?20f:2f);
                    loaded.RemoveWhere(f=>f==null);
                    foreach(var fish in UnityEngine.Object.FindObjectsOfType<Fish>())
                        if(fish!=null)loaded.Add(fish);
                }
                if(!display){Snapshot.Clear();nextSample=0;return;}
                bool interior=player.y>1000;
                if(now<nextSample&&previousMask==fishMask&&previousAll==allObserved&&previousInterior==interior)return;
                previousMask=fishMask;previousAll=allObserved;previousInterior=interior;nextSample=now+SampleInterval;
                var points=new List<ObservedPoint>();
                loaded.RemoveWhere(f=>f==null);
                foreach(var fish in loaded)
                {
                    if(fish==null||!fish.isActiveAndEnabled||!LayerCatalog.TryFishKind(fish.gameObject.name,out var kind)||
                       !LayerCatalog.Enabled(fishMask,kind))continue;
                    var view=fish.GetComponent<ZNetView>();
                    if(view==null||!view.IsValid())continue;
                    var p=fish.transform.position;
                    float dx=p.x-player.x,dz=p.z-player.z;
                    // Do not mix the surface with a dungeon at the same X/Z.
                    if((p.y>1000)!=interior||interior&&Mathf.Abs(p.y-player.y)>80||
                       !LiveSearchRange.Contains(dx,dz)||(!allObserved&&!Exploration.Contains(p)))continue;
                    points.Add(new ObservedPoint(kind,p.x,p.z,fish.GetInstanceID()));
                }
                Snapshot.Replace(points);
            }
            catch(Exception e)
            {
                Snapshot.Clear();nextSample=now+2;
                if(!warned){warned=true;warn("Live fish overlay unavailable: "+e);}
            }
        }
        public void Dispose()
        {
            Stop();if(instance==this)instance=null;hooks.UnpatchSelf();
        }
    }
}
