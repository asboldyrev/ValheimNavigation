using System;
using System.Collections.Generic;
using UnityEngine;

namespace ValheimNavigation
{
    // Passive reader of the game's existing live Character registry. Never
    // changes simulation distance, loads sectors, spawns entities or requests ZDOs.
    internal sealed class LiveMonsterSource
    {
        private const float SampleInterval=.5f;
        private readonly Action<string> warn;
        private string scope;
        private float nextSample;
        private bool warned,previousAll,previousInterior;
        private int previousRadius;
        private LayerFilterMask previousMask;
        internal LiveLayerSnapshot Snapshot{get;}=new LiveLayerSnapshot(LayerCatalog.IsMonster);
        internal LiveMonsterSource(Action<string> warn){this.warn=warn;}
        internal void Switch(string next)
        {
            if(scope==next)return;
            scope=next;Snapshot.Clear();nextSample=0;previousMask=default;warned=false;
        }
        internal void Tick(Vector3 player,LayerFilterMask mask,bool enabled,bool display,bool allObserved,int configuredRadius)
        {
            var monsters=mask&LayerCatalog.MonsterMask;
            if(!enabled||!display||monsters.IsEmpty||string.IsNullOrEmpty(scope)||ZNetScene.instance==null)
            {Snapshot.Clear();nextSample=0;return;}
            int radius=LiveSearchRange.MonsterRadius(configuredRadius);
            bool interior=player.y>1000;float now=Time.unscaledTime;
            if(now<nextSample&&previousMask==monsters&&previousAll==allObserved&&previousInterior==interior&&previousRadius==radius)return;
            previousMask=monsters;previousAll=allObserved;previousInterior=interior;previousRadius=radius;nextSample=now+SampleInterval;
            try
            {
                var points=new List<ObservedPoint>();
                // GetAllCharacters exposes the native registry; it is not a scene-wide FindObjectsOfType scan.
                foreach(var character in Character.GetAllCharacters())
                {
                    if(character==null||!character.isActiveAndEnabled||!LayerCatalog.TryMonsterKind(character.gameObject.name,out var kind)||
                       !LayerCatalog.Enabled(monsters,kind)||character.IsDead())continue;
                    var p=character.transform.position;
                    if((p.y>1000)!=interior||interior&&Mathf.Abs(p.y-player.y)>80||
                       !LiveSearchRange.Contains(p.x-player.x,p.z-player.z,radius)||!allObserved&&!Exploration.Contains(p))continue;
                    var view=character.GetComponent<ZNetView>();if(view==null||!view.IsValid())continue;
                    float hp=character.GetHealth(),max=character.GetMaxHealth();
                    if(hp<=0)continue;
                    points.Add(new ObservedPoint(kind,p.x,p.z,character.GetInstanceID(),hp,max));
                }
                Snapshot.Replace(points);
            }
            catch(Exception e)
            {
                Snapshot.Clear();nextSample=now+2;
                if(!warned){warned=true;warn("Live monster overlay unavailable: "+e);}
            }
        }
    }
}
