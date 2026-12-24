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
        private readonly List<ZNetView> batch=new List<ZNetView>();
        private readonly Action<string> warn;
        private float nextScan,nextSave;
        private int index;
        private bool reported;
        internal bool Available=>Instances!=null;
        internal LayerObserver(Action<string> warn){this.warn=warn;}
        internal void Reset(){batch.Clear();index=0;nextScan=nextSave=0;}
        internal void Tick(ObservedLayers store,Vector3 player,bool enabled,bool allObserved)
        {
            if(!enabled||!store.Ready||ZNetScene.instance==null){if(batch.Count!=0)Reset();return;}
            try
            {
                float now=Time.unscaledTime;
                if(index>=batch.Count&&now>=nextScan)
                {
                    batch.Clear();index=0;nextScan=now+10;
                    if(!(Instances?.GetValue(ZNetScene.instance) is IDictionary instances))
                    {if(!reported){reported=true;warn("Observed layers: native instance registry unavailable.");}return;}
                    foreach(var value in instances.Values)
                        if(value is ZNetView view&&view!=null)batch.Add(view);
                }
                int end=Math.Min(batch.Count,index+256);
                for(;index<end;index++)
                {
                    var view=batch[index];
                    if(view==null||!view.gameObject.activeInHierarchy)continue;
                    var point=view.transform.position;
                    float dx=point.x-player.x,dz=point.z-player.z;
                    if(dx*dx+dz*dz>10000||!LayerCatalog.TryKind(view.gameObject.name,out var kind))continue;
                    if(!allObserved&&!Exploration.Contains(point))continue;
                    store.Observe(kind,point.x,point.z);
                }
                if(index>=batch.Count)batch.Clear();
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
