using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore.UI;

namespace ValheimNavigation
{
    internal sealed class MapLayersView
    {
        private const int MaxMarkers=400;
        private const float Margin=144;
        private sealed class Marker{internal RectTransform Root;internal TextMeshProUGUI Label;internal Image Icon;internal LayerGroup Group;internal int LayoutCount=-1,LayoutPercent=-1;internal LayerMarkerLayout Layout;}
        private readonly List<Marker> pool=new List<Marker>();
        private List<LayerGroup> groups=new List<LayerGroup>(),fishGroups=new List<LayerGroup>(),monsterGroups=new List<LayerGroup>();
        private RectTransform root;
        private float refreshAt,explorationAt;
        private int revision=-1,fishRevision=-1,monsterRevision=-1,previousRadius;
        private LayerFilterMask mask;
        private static readonly Dictionary<LayerKind,Sprite> itemIcons=new Dictionary<LayerKind,Sprite>();
        private static ObjectDB iconDb;
        private bool previousAll,previousShowDepleted;
        private Vector3 previousOrigin,previousU,previousV;
        private Rect previousArea;
        internal int VisibleGroups{get;private set;}
        internal int TotalGroups{get;private set;}
        internal int VisibleObjects{get;private set;}
        internal static string Name(LayerKind k)
        {
            var d=LayerCatalog.Get(k);
            if(LayerCatalog.IsFish(k)&&Localization.instance!=null)
            {
                string key="$animal_fish"+((int)k-(int)LayerKind.FishPerch+1);
                string name=Localization.instance.Localize(key);
                if(!string.IsNullOrEmpty(name)&&name!=key&&name[0]!='[')return name;
            }
            return NavigationPlugin.L(d.En,d.Ru,d.De);
        }
        internal static string CategoryName(LayerCategory category)
        {
            switch(category)
            {
                case LayerCategory.Ore:return NavigationPlugin.L("Ores","Руды","Erze");
                case LayerCategory.Special:return NavigationPlugin.L("Special resources","Особые ресурсы","Besondere Ressourcen");
                case LayerCategory.Plants:return NavigationPlugin.L("Plants","Растительность","Pflanzen");
                case LayerCategory.Dungeon:return NavigationPlugin.L("Dungeons","Подземелья","Verliese");
                case LayerCategory.Settlement:return NavigationPlugin.L("Settlements","Поселения","Siedlungen");
                case LayerCategory.Spawner:return NavigationPlugin.L("Spawners","Спавнеры","Spawner");
                case LayerCategory.Fish:return NavigationPlugin.L("Fish","Рыбы","Fische");
                case LayerCategory.Monster:return NavigationPlugin.L("Monsters","Монстры","Monster");
                case LayerCategory.Storage:return NavigationPlugin.L("Storage","Хранилища","Lagerbehälter");
                default:return NavigationPlugin.L("Landmarks","Особые локации","Besondere Orte");
            }
        }
        internal static string BiomeName(LayerBiome biome)
        {
            switch(biome)
            {
                case LayerBiome.Meadows:return NavigationPlugin.L("Meadows","Луга","Auenland");
                case LayerBiome.BlackForest:return NavigationPlugin.L("Black Forest","Чёрный лес","Dunkelwald");
                case LayerBiome.Swamp:return NavigationPlugin.L("Swamp","Болота","Sumpf");
                case LayerBiome.Mountains:return NavigationPlugin.L("Mountains","Горы","Gebirge");
                case LayerBiome.Plains:return NavigationPlugin.L("Plains","Равнины","Ebenen");
                case LayerBiome.Mistlands:return NavigationPlugin.L("Mistlands","Туманные земли","Nebelande");
                case LayerBiome.Ashlands:return NavigationPlugin.L("Ashlands","Пепельные земли","Aschlande");
                case LayerBiome.DeepNorth:return NavigationPlugin.L("Deep North","Дальний север","Hoher Norden");
                case LayerBiome.Ocean:return NavigationPlugin.L("Ocean","Океан","Ozean");
                case LayerBiome.Storage:return NavigationPlugin.L("Storage","Хранилища","Lagerbehälter");
                default:return NavigationPlugin.L("Multiple biomes","Несколько биомов","Mehrere Biome");
            }
        }
        internal static Color Tint(LayerKind k)=>ColorUtility.TryParseHtmlString("#"+LayerCatalog.Get(k).Color,out var color)?color:Color.white;
        internal static Sprite Icon(LayerKind k,out bool item)
        {
            item=false;var d=LayerCatalog.Get(k);var db=ObjectDB.instance;
            if(iconDb!=db){iconDb=db;itemIcons.Clear();}
            if(db!=null&&d.Item!=null)
            {
                if(!itemIcons.TryGetValue(k,out var sprite))
                {
                    var prefab=db.GetItemPrefab(d.Item);var drop=prefab==null?null:prefab.GetComponent<ItemDrop>();
                    sprite=drop==null?null:drop.m_itemData.GetIcon();itemIcons[k]=sprite;
                }
                if(sprite!=null){item=true;return sprite;}
            }
            var type=d.Category==LayerCategory.Ore?Minimap.PinType.Icon2:d.Category==LayerCategory.Dungeon?Minimap.PinType.Icon4:
                d.Category==LayerCategory.Settlement?Minimap.PinType.Icon1:d.Category==LayerCategory.Landmark?Minimap.PinType.Boss:
                d.Category==LayerCategory.Spawner?Minimap.PinType.Icon0:Minimap.PinType.Icon3;
            return MapBridge.Icon(type);
        }
        internal bool HasHit(Vector2 screen)
        {
            if(root==null||!root.gameObject.activeInHierarchy)return false;
            foreach(var m in pool)
                if(m.Group!=null&&m.Root.gameObject.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint(m.Root,screen))return true;
            return false;
        }
        internal ObservedPoint[] Hit(Vector2 screen,Vector3 player)
        {
            if(root==null||!root.gameObject.activeInHierarchy)return Array.Empty<ObservedPoint>();
            return LayerSelection.Snapshot(pool.Where(m=>m.Group!=null&&m.Root.gameObject.activeInHierarchy&&
                RectTransformUtility.RectangleContainsScreenPoint(m.Root,screen)).Select(m=>m.Group),player.x,player.z);
        }
        internal void ForgetView(){root=null;pool.Clear();groups.Clear();fishGroups.Clear();monsterGroups.Clear();revision=fishRevision=monsterRevision=-1;refreshAt=explorationAt=0;}
        internal void Hide()
        {
            if(root!=null)root.gameObject.SetActive(false);
            VisibleGroups=TotalGroups=VisibleObjects=0;revision=fishRevision=monsterRevision=-1;refreshAt=explorationAt=0;
        }
        private Marker Get(Ui u,int i)
        {
            if(i<pool.Count)return pool[i];
            var r=u.Panel(root,"Observed resource",Surface.Window,1,false);
            var text=u.Text(r,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,false,true);
            Ui.Stretch(text.rectTransform,1,0,1,0);text.raycastTarget=false;text.enableAutoSizing=false;
            text.enableWordWrapping=false;text.margin=Vector4.zero;text.overflowMode=TextOverflowModes.Overflow;
            var icon=Ui.Node(r,"Resource icon");var image=icon.gameObject.AddComponent<Image>();image.preserveAspect=true;image.raycastTarget=false;
            var marker=new Marker{Root=r,Label=text,Icon=image};pool.Add(marker);return marker;
        }
        internal void Render(Ui u,Transform parent,Rect area,float factor,ObservedLayers store,LiveLayerSnapshot fish,LiveLayerSnapshot monsters,LayerFilterMask enabledMask,bool allObserved,int markerPercent,int groupRadius,bool showDepleted)
        {
            if(enabledMask.IsEmpty||!store.Ready||(!allObserved&&!Exploration.Available)){Hide();return;}
            var origin=area.center;
            float step=Mathf.Min(area.width,area.height)*.2f;
            if(!MapBridge.Project(new Vector3(origin.x*factor,origin.y*factor,0),out var w0)||
                !MapBridge.Project(new Vector3((origin.x+step)*factor,origin.y*factor,0),out var wx)||
                !MapBridge.Project(new Vector3(origin.x*factor,(origin.y+step)*factor,0),out var wy)){Hide();return;}
            var basisU=wx-w0;var basisV=wy-w0;
            if(!MapMeasureMath.Inverse(0,0,basisU.x,basisU.z,basisV.x,basisV.z,out _,out _)){Hide();return;}
            Vector2 Project(float x,float z)
            {
                if(!MapMeasureMath.Inverse(x-w0.x,z-w0.z,basisU.x,basisU.z,basisV.x,basisV.z,out var sx,out var sy))
                    return new Vector2(float.NaN,float.NaN);
                return origin+new Vector2((float)sx*step,(float)sy*step);
            }
            bool changed=revision!=store.Revision||mask!=enabledMask||previousAll!=allObserved||!area.Equals(previousArea)||previousRadius!=groupRadius||previousShowDepleted!=showDepleted;
            bool zoomChanged=(basisU-previousU).sqrMagnitude>previousU.sqrMagnitude*.0004f||
                (basisV-previousV).sqrMagnitude>previousV.sqrMagnitude*.0004f;
            bool moved=(Project(previousOrigin.x,previousOrigin.z)-origin).sqrMagnitude>Margin*Margin*.25f;
            float now=Time.unscaledTime;
            // Candidate queries/grouping are throttled, while marker positioning
            // below follows the exact current projection on every rendered frame.
            bool rebuildStatic=changed||(now>=refreshAt&&(moved||zoomChanged||now>=explorationAt));
            bool rebuildFish=rebuildStatic||fishRevision!=fish.Revision;
            bool rebuildMonsters=rebuildStatic||monsterRevision!=monsters.Revision;
            if(rebuildStatic||rebuildFish||rebuildMonsters)
            {
                float minX=float.PositiveInfinity,maxX=float.NegativeInfinity,minZ=float.PositiveInfinity,maxZ=float.NegativeInfinity;
                foreach(float sx in new[]{area.xMin-Margin,area.xMax+Margin})foreach(float sy in new[]{area.yMin-Margin,area.yMax+Margin})
                {
                    var world=w0+basisU*((sx-origin.x)/step)+basisV*((sy-origin.y)/step);
                    minX=Mathf.Min(minX,world.x);maxX=Mathf.Max(maxX,world.x);minZ=Mathf.Min(minZ,world.z);maxZ=Mathf.Max(maxZ,world.z);
                }
                minX=Mathf.Clamp(minX,-100000,100000);maxX=Mathf.Clamp(maxX,-100000,100000);
                minZ=Mathf.Clamp(minZ,-100000,100000);maxZ=Mathf.Clamp(maxZ,-100000,100000);
                List<LayerGroup> Build(IEnumerable<ObservedPoint> points)
                {
                    var candidates=new List<LayerCandidate>();
                    foreach(var p in points)
                    {
                        if(!LayerCatalog.Enabled(enabledMask,p.Kind)||!ResourceAvailability.Visible(p,showDepleted)||(!allObserved&&!Exploration.Contains(new Vector3(p.X,0,p.Z))))continue;
                        var pos=Project(p.X,p.Z);
                        if(float.IsNaN(pos.x)||float.IsNaN(pos.y)||float.IsInfinity(pos.x)||float.IsInfinity(pos.y))continue;
                        candidates.Add(new LayerCandidate(p,pos.x,pos.y));
                    }
                    return LayerGrouping.Build(candidates,groupRadius);
                }
                if(rebuildStatic)
                {
                    refreshAt=now+.10f;explorationAt=now+1;
                    revision=store.Revision;mask=enabledMask;previousAll=allObserved;previousRadius=groupRadius;previousShowDepleted=showDepleted;
                    previousOrigin=w0;previousU=basisU;previousV=basisV;previousArea=area;
                    groups=(enabledMask&LayerCatalog.StaticMask).IsEmpty?new List<LayerGroup>():Build(store.Query(minX,minZ,maxX,maxZ));
                }
                // A moving fish never invalidates the static-resource spatial query.
                if(rebuildFish)
                {
                    fishGroups=(enabledMask&LayerCatalog.FishMask).IsEmpty?new List<LayerGroup>():Build(fish.Query(minX,minZ,maxX,maxZ));
                    fishRevision=fish.Revision;
                }
                if(rebuildMonsters)
                {
                    monsterGroups=(enabledMask&LayerCatalog.MonsterMask).IsEmpty?new List<LayerGroup>():Build(monsters.Query(minX,minZ,maxX,maxZ));
                    monsterRevision=monsters.Revision;
                }
            }
            if(root==null)
            {
                root=Ui.Node(parent,"Observed layers");Ui.Place(root,Vector2.zero,Vector2.zero,0,0,0,0);root.SetAsFirstSibling();
            }
            root.gameObject.SetActive(true);
            float size=markerPercent/100f,edge=24*size;
            var bounds=Rect.MinMaxRect(area.xMin+edge,area.yMin+edge,area.xMax-edge,area.yMax-edge);
            int used=0;TotalGroups=VisibleObjects=0;
            foreach(var g in monsterGroups.Concat(fishGroups).Concat(groups))
            {
                var p=g.Anchor.World;var pos=Project(p.X,p.Z);
                if(!bounds.Contains(pos))continue;
                TotalGroups++;VisibleObjects+=g.Count;
                if(used>=MaxMarkers)continue;
                var marker=Get(u,used);
                bool multiple=g.Count>1;
                if(marker.LayoutCount!=g.Count||marker.LayoutPercent!=markerPercent)
                {
                    marker.Label.fontSize=15*size;
                    string number=g.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    // Measure only when the count or scale changes, never during ordinary pan.
                    float measured=multiple?marker.Label.GetPreferredValues(number,100000,100000).x:0;
                    marker.Layout=LayerMarkerLayout.Create(g.Count,size,measured);
                    marker.LayoutCount=g.Count;marker.LayoutPercent=markerPercent;
                }
                var layout=marker.Layout;
                if(!layout.FitsHorizontally(pos.x,area.xMin,area.xMax)){TotalGroups--;VisibleObjects-=g.Count;continue;}
                used++;
                if(!marker.Root.gameObject.activeSelf)marker.Root.gameObject.SetActive(true);
                Ui.Place(marker.Root,Vector2.zero,new Vector2(.5f,.5f),pos.x,pos.y,layout.Width,layout.Height);
                Ui.Place((RectTransform)marker.Icon.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),layout.IconX,0,layout.IconWidth,layout.IconWidth);
                Ui.Place(marker.Label.rectTransform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),layout.LabelX,0,layout.LabelWidth,layout.LabelHeight);
                if(marker.Group!=g)
                {
                    marker.Group=g;var sprite=Icon(p.Kind,out bool item);
                    marker.Icon.sprite=sprite;marker.Icon.enabled=sprite!=null;
                    bool inactive=g.Members.All(ResourceAvailability.Inactive);
                    var iconColor=item?Color.white:Tint(p.Kind);iconColor.a=inactive ? .42f : 1;marker.Icon.color=iconColor;
                    var labelColor=Tint(p.Kind);labelColor.a=inactive ? .55f : 1;marker.Label.color=labelColor;
                    Ui.Set(marker.Label,multiple?g.Count.ToString(System.Globalization.CultureInfo.InvariantCulture):sprite==null?"•":"");
                }
            }
            for(int i=used;i<pool.Count;i++)if(pool[i].Root.gameObject.activeSelf)pool[i].Root.gameObject.SetActive(false);
            VisibleGroups=used;
        }
    }
}

