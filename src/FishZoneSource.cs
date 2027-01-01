using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimNavigation
{
    // Reads the native zone prefab's fish spawn definitions, then samples only
    // nearby loaded, explored surface terrain. No spawns, world generation,
    // creature positions, RPCs or changes to the game.
    internal sealed class FishZoneSource:IDisposable
    {
        private static readonly FieldInfo ZoneCtrl=AccessTools.Field(typeof(ZoneSystem),"m_zoneCtrlPrefab");
        private static readonly FieldInfo Sea=AccessTools.Field(typeof(ZoneSystem),"m_waterLevel");
        private static readonly MethodInfo Find=AccessTools.Method(typeof(Heightmap),"FindHeightmap",new[]{typeof(Vector3)});
        private static readonly MethodInfo Ground=AccessTools.Method(typeof(ZoneSystem),"GetGroundData",new[]{
            typeof(Vector3).MakeByRefType(),typeof(Vector3).MakeByRefType(),typeof(Heightmap.Biome).MakeByRefType(),
            typeof(Heightmap.BiomeArea).MakeByRefType(),typeof(Heightmap).MakeByRefType()});
        private static readonly MethodInfo Height=AccessTools.Method(typeof(Heightmap),"GetWorldHeight",new[]{typeof(Vector3),typeof(float).MakeByRefType()});
        private static readonly MethodInfo Biome=AccessTools.Method(typeof(Heightmap),"GetBiome",new[]{typeof(Vector3)});
        private static readonly MethodInfo BiomeExtended=AccessTools.Method(typeof(Heightmap),"GetBiome",new[]{typeof(Vector3),typeof(float),typeof(bool)});
        private readonly Action<string> warn;
        private readonly List<FishZoneRule> rules=new List<FishZoneRule>();
        private readonly Dictionary<int,string> names=new Dictionary<int,string>();
        private readonly List<Vector2Int> pending=new List<Vector2Int>();
        private string scope;
        private bool warned,wasEnabled;
        private float retryAt,scanAt,saveAt;
        private int index;
        internal readonly FishZoneStore Store;
        internal bool Ready=>rules.Count>0&&Store.Ready&&Exploration.Available;
        internal int CatalogRevision{get;private set;}
        internal FishZoneSource(string directory,Action<string> warn){this.warn=warn;Store=new FishZoneStore(directory,warn);}
        internal static object Read(object value,string field)=>value==null?null:AccessTools.Field(value.GetType(),field)?.GetValue(value);
        private void Report(string message){if(!warned){warned=true;warn(message);}}
        internal void Switch(string next)
        {
            if(scope==next)return;
            Store.Switch(null);scope=next;rules.Clear();names.Clear();pending.Clear();index=0;
            retryAt=scanAt=saveAt=0;warned=wasEnabled=false;CatalogRevision++;
        }
        internal int[] Species=>names.Keys.OrderBy(i=>i).ToArray();
        internal string Name(int id)
        {
            if(id==0)return NavigationPlugin.L("All fish","Все рыбы","Alle Fische");
            if(!names.TryGetValue(id,out string name))return "Fish"+id;
            return Localization.instance!=null?Localization.instance.Localize(name):name;
        }
        internal int Next(int current,int direction)
        {
            var ids=new[]{0}.Concat(Species).ToArray();
            int i=Array.IndexOf(ids,current);if(i<0)i=0;
            return ids[(i+direction+ids.Length)%ids.Length];
        }
        internal ulong Selection(int id)
        {
            ulong available=0;foreach(int species in names.Keys)available|=FishZoneMath.Bit(species);
            return id==0?available:available&FishZoneMath.Bit(id);
        }
        internal static IEnumerable<object> SpawnEntries()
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
        internal static bool EnabledPrefab(object spawn,out GameObject prefab)
        {
            prefab=Read(spawn,"m_prefab") as GameObject;
            return prefab!=null&&Read(spawn,"m_enabled") is bool enabled&&enabled&&
                !(Read(spawn,"m_devDisabled") is bool disabled&&disabled)&&
                !(Read(spawn,"m_spawnChance") is float chance&&chance<=0);
        }
        private bool LoadRules()
        {
            if(ZoneSystem.instance==null||Sea==null||Find==null||(Ground==null&&(Height==null||(Biome==null&&BiomeExtended==null))))return false;
            var found=new List<FishZoneRule>();var foundNames=new Dictionary<int,string>();
            foreach(var spawn in SpawnEntries())
            {
                if(!EnabledPrefab(spawn,out var fish))continue;
                int id=FishZoneMath.Species(fish.name);
                if(id==0||fish.GetComponent<Fish>()==null)continue;
                var biome=Read(spawn,"m_biome");
                if(biome==null||!(Read(spawn,"m_minAltitude") is float min)||!(Read(spawn,"m_maxAltitude") is float max)||
                    float.IsNaN(min)||float.IsNaN(max)||min>max||min>=0)continue;
                int biomes=Convert.ToInt32(biome,CultureInfo.InvariantCulture);
                if(biomes==0)continue;
                found.Add(new FishZoneRule(id,biomes,min,max));
                var item=fish.GetComponent<ItemDrop>();
                if(item==null&&ObjectDB.instance!=null)
                {var itemPrefab=ObjectDB.instance.GetItemPrefab(fish.name);if(itemPrefab!=null)item=itemPrefab.GetComponent<ItemDrop>();}
                foundNames[id]=item==null?(Read(fish.GetComponent<Fish>(),"m_name") as string??fish.name):item.m_itemData.m_shared.m_name;
            }
            if(found.Count==0)return false;
            // Do not reuse masks from a different game/spawn-rule revision.
            string signature=string.Join(";",found.Select(r=>r.Species+":"+r.Biomes+":"+r.MinAltitude.ToString("R",CultureInfo.InvariantCulture)+":"+r.MaxAltitude.ToString("R",CultureInfo.InvariantCulture)).Distinct().OrderBy(r=>r,StringComparer.Ordinal));
            Store.Switch(scope+"\nfish-zones-v1\n"+signature);
            rules.AddRange(found);foreach(var pair in foundNames)names.Add(pair.Key,pair.Value);
            CatalogRevision++;return true;
        }
        private static bool Terrain(Heightmap loaded,Vector3 point,out float y,out int biome)
        {
            y=0;biome=0;
            if(Ground!=null)
            {
                var args=new object[]{point,Vector3.up,default(Heightmap.Biome),default(Heightmap.BiomeArea),null};
                Ground.Invoke(ZoneSystem.instance,args);
                if(args[0] is Vector3 ground&&args[2] is Heightmap.Biome nativeBiome&&args[4] is Heightmap map&&map!=null)
                {y=ground.y;biome=(int)nativeBiome;return biome!=0&&!float.IsNaN(y)&&!float.IsInfinity(y);}
            }
            if(Height==null||(Biome==null&&BiomeExtended==null))return false;
            var heightArgs=new object[]{point,0f};
            if(!(Height.Invoke(loaded,heightArgs) is bool success)||!success||!(heightArgs[1] is float elevation))return false;
            object value;
            if(Biome!=null)value=Biome.Invoke(loaded,new object[]{point});
            else
            {
                var parameters=BiomeExtended.GetParameters();
                if(!parameters[1].HasDefaultValue||!parameters[2].HasDefaultValue)return false;
                value=BiomeExtended.Invoke(loaded,new[]{(object)point,parameters[1].DefaultValue,parameters[2].DefaultValue});
            }
            if(!(value is Heightmap.Biome b))return false;
            y=elevation;biome=(int)b;return biome!=0&&!float.IsNaN(y)&&!float.IsInfinity(y);
        }
        private void Begin(Vector3 player)
        {
            pending.Clear();index=0;
            int x0=FishZoneMath.Cell(player.x-FishZoneMath.Radius),x1=FishZoneMath.Cell(player.x+FishZoneMath.Radius);
            int z0=FishZoneMath.Cell(player.z-FishZoneMath.Radius),z1=FishZoneMath.Cell(player.z+FishZoneMath.Radius);
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)
            {
                float dx=FishZoneMath.Center(x)-player.x,dz=FishZoneMath.Center(z)-player.z;
                if(dx*dx+dz*dz<=FishZoneMath.Radius*FishZoneMath.Radius)pending.Add(new Vector2Int(x,z));
            }
        }
        internal void Tick(Vector3 player,bool enabled)
        {
            if(!enabled||string.IsNullOrEmpty(scope)||player.y>1000||!Exploration.Available)
            {pending.Clear();index=0;if(wasEnabled)Store.Flush();wasEnabled=false;scanAt=0;return;}
            wasEnabled=true;
            float now=Time.unscaledTime;
            try
            {
                if(rules.Count==0)
                {
                    if(now<retryAt)return;retryAt=now+5;
                    if(!LoadRules()){Report("Fishing zones: spawn rules or terrain API not available yet.");return;}
                }
                if(!Ready||ZoneSystem.instance==null||!(Sea.GetValue(ZoneSystem.instance) is float water))return;
                if(index>=pending.Count)
                {
                    if(now<scanAt)return;Begin(player);scanAt=now+7;
                }
                // A fixed budget avoids full-area scans on a single frame.
                int end=Math.Min(index+64,pending.Count);
                for(;index<end;index++)
                {
                    var p=pending[index];var point=new Vector3(FishZoneMath.Center(p.x),player.y,FishZoneMath.Center(p.y));
                    if(!Exploration.Contains(point))continue;
                    float dx=player.x-point.x,dz=player.z-point.z;
                    if(dx*dx+dz*dz>FishZoneMath.Radius*FishZoneMath.Radius||!(Find.Invoke(null,new object[]{point}) is Heightmap loaded)||loaded==null)continue;
                    if(!Terrain(loaded,point,out float elevation,out int biome))continue;
                    Store.Set(p.x,p.y,FishZoneMath.Match(rules,biome,elevation-water));
                }
                if(now>=saveAt){saveAt=now+30;Store.Flush();}
            }
            catch(Exception e)
            {
                Report("Fishing-zone survey unavailable: "+e);pending.Clear();index=0;scanAt=now+10;
            }
        }
        public void Dispose()=>Store.Flush();
    }
}
