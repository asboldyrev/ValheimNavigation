using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimNavigation
{
    internal static class Exploration
    {
        private static readonly MethodInfo IsExplored=AccessTools.Method(typeof(Minimap),"IsExplored",new[]{typeof(Vector3)});
        private static Minimap owner;
        private static Func<Vector3,bool> check;
        private static bool failed;
        internal static bool Available=>IsExplored!=null&&IsExplored.ReturnType==typeof(bool);
        internal static bool Contains(Vector3 point)
        {
            var map=Minimap.instance;
            if(map==null||!Available)return false;
            if(owner!=map)
            {
                owner=map;check=null;failed=false;
                try{check=(Func<Vector3,bool>)IsExplored.CreateDelegate(typeof(Func<Vector3,bool>),map);}
                catch{/* Reflection fallback is still fail-closed. */}
            }
            if(failed)return false;
            try{return check!=null?check(point):IsExplored.Invoke(map,new object[]{point}) is bool value&&value;}
            catch{failed=true;return false;}
        }
    }
    // Only instantiated network views; never enumerate unloaded ZDOs,
    // ask the server, or run world generation.
    internal sealed class LayerObserver
    {
        private static readonly FieldInfo Instances=AccessTools.Field(typeof(ZNetScene),"m_instances");
        private static readonly FieldInfo ProxyInstance=AccessTools.Field(typeof(LocationProxy),"m_instance");
        private readonly List<ZNetView> batch=new List<ZNetView>();
        private readonly HashSet<string> diagnostics=new HashSet<string>(StringComparer.Ordinal);
        private static readonly MethodInfo GetZdo=AccessTools.Method(typeof(ZNetView),"GetZDO",Type.EmptyTypes);
        private static readonly MethodInfo GetPrefab=AccessTools.Method(typeof(ZDO),"GetPrefab",Type.EmptyTypes);
        private static readonly MethodInfo FindPrefab=AccessTools.Method(typeof(ZNetScene),"GetPrefab",new[]{typeof(int)});
        private readonly Dictionary<int,string> prefabNames=new Dictionary<int,string>();
        private readonly List<Transform> skullBatch=new List<Transform>();
        private int skullIndex;
        private bool wasEnabled;
        private readonly Action<string> warn;
        private float nextScan,nextSave;
        private int index;
        private bool reported;
        internal bool Available=>Instances!=null;
        internal LayerObserver(Action<string> warn){this.warn=warn;}
        internal void Reset(){batch.Clear();skullBatch.Clear();index=skullIndex=0;nextScan=nextSave=0;diagnostics.Clear();prefabNames.Clear();wasEnabled=false;}
        private string PrefabName(ZNetView view)
        {
            if(GetZdo==null||GetPrefab==null||FindPrefab==null)return null;
            var zdo=GetZdo.Invoke(view,null);
            if(zdo==null||!(GetPrefab.Invoke(zdo,null) is int hash))return null;
            if(!prefabNames.TryGetValue(hash,out var name))
            {
                var prefab=FindPrefab.Invoke(ZNetScene.instance,new object[]{hash}) as GameObject;
                name=prefab==null?null:prefab.name;prefabNames[hash]=name;
            }
            return name;
        }
        private void Observe(ObservedLayers store,Transform t,Vector3 player,bool allObserved,bool allowOther,ZNetView view=null)
        {
            if(t==null||!t.gameObject.activeInHierarchy)return;
            var point=t.position;
            float dx=point.x-player.x,dz=point.z-player.z;
            if(dx*dx+dz*dz>10000)return;
            string name=t.gameObject.name,canonical=null;
            bool matched=LayerCatalog.TryKind(name,out var kind);
            if(!matched&&view!=null)
            {
                try{canonical=PrefabName(view);matched=LayerCatalog.TryKind(canonical,out kind);}
                catch{/* Local name and collider hierarchy remain available. */}
            }
            if(!matched||(!allowOther&&kind!=LayerKind.Skull&&!LayerCatalog.Get(kind).Location)||point.y>1000)return;
            bool explored=allObserved||Exploration.Contains(point);
            if(kind==LayerKind.Skull&&diagnostics.Count<16)
            {
                string key=name+"|"+canonical+"|"+explored;
                if(diagnostics.Add(key))warn("Skull candidate: "+name+"; prefab="+(canonical??"local")+
                    "; X/Z="+point.x.ToString("0")+","+point.z.ToString("0")+"; permitted="+explored);
            }
            if(explored)store.Observe(kind,point.x,point.z);
        }
        private void CollectNearbySkulls(Vector3 player)
        {
            skullBatch.Clear();skullIndex=0;
            // Colliders provide a second path to instantiated objects which
            // are nested in location hierarchies or omitted from the registry.
            // No raycast/visibility assumptions; only nearby loaded colliders.
            var seen=new HashSet<Transform>();
            foreach(var collider in Physics.OverlapSphere(player,100f,~0,QueryTriggerInteraction.Ignore))
            {
                if(collider==null)continue;
                for(var t=collider.transform;t!=null;t=t.parent)
                {
                    if(!LayerCatalog.TryKind(t.gameObject.name,out var kind)||(kind!=LayerKind.Skull&&!LayerCatalog.Get(kind).Location))continue;
                    if(seen.Add(t))skullBatch.Add(t);
                    break;
                }
            }
        }
        internal void Tick(ObservedLayers store,Vector3 player,bool enabled,bool allObserved)
        {
            if(!enabled||!store.Ready||ZNetScene.instance==null||player.y>1000){if(wasEnabled){store.Flush();Reset();}return;}
            wasEnabled=true;
            try
            {
                float now=Time.unscaledTime;
                if(index>=batch.Count&&skullIndex>=skullBatch.Count&&now>=nextScan)
                {
                    batch.Clear();index=0;nextScan=now+10;
                    if(!(Instances?.GetValue(ZNetScene.instance) is IDictionary instances))
                    {if(!reported){reported=true;warn("Observed layers: native instance registry unavailable.");}return;}
                    foreach(var value in instances.Values)
                        if(value is ZNetView view&&view!=null)batch.Add(view);
                    try{CollectNearbySkulls(player);}
                    catch(Exception e){if(diagnostics.Count<16&&diagnostics.Add("collider-error"))warn("Skull collider scan: "+e.Message);}
                }
                int end=Math.Min(batch.Count,index+256);
                for(;index<end;index++)
                {
                    var view=batch[index];
                    if(view==null)continue;
                    Observe(store,view.transform,player,allObserved,true,view);
                    // Only loaded instantiated location roots, not generated positions.
                    var proxy=view.GetComponent<LocationProxy>();
                    if(proxy!=null&&ProxyInstance!=null)
                    {
                        try
                        {
                            if(ProxyInstance.GetValue(proxy) is GameObject instance&&instance!=null)
                                Observe(store,instance.transform,player,allObserved,false);
                        }
                        catch(Exception e){if(diagnostics.Count<16&&diagnostics.Add("location-proxy-error"))warn("Location proxy scan: "+e.Message);}
                    }
                }
                if(index>=batch.Count)batch.Clear();
                int skullEnd=Math.Min(skullBatch.Count,skullIndex+64);
                for(;skullIndex<skullEnd;skullIndex++)Observe(store,skullBatch[skullIndex],player,allObserved,false);
                if(skullIndex>=skullBatch.Count)skullBatch.Clear();
                if(now>=nextSave){nextSave=now+30;store.Flush();}
            }
            catch(Exception e)
            {
                Reset();nextScan=Time.unscaledTime+10;
                if(!reported){reported=true;warn("Observed layers scan: "+e);}
            }
        }
    }
}
