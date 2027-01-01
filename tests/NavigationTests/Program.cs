using System.Linq;
using System;
using System.IO;
using ValheimNavigation;
static class Program
{
    static void Check(bool v,string label){if(!v)throw new Exception(label);}
    static void Main()
    {
        Check(PinEditName.Latest("Ванильная метка","Новое имя")=="Новое имя","use live input when callback is stale");
        Check(PinEditName.Latest("Старое имя","")=="","explicit blank name is retained");
        Check(PinEditName.Latest("Черновик",null)=="Черновик","preserve draft when UI is rebuilt");
        Check(PinEditName.Latest(null,null)=="","missing names normalize to empty");
        Check(PinEditName.Clean(PinEditName.Latest("Old","  Новый <дом>  "))=="Новый дом","rename sanitizes current input");
        Check(PinEditName.Clean(PinEditName.Latest("Old",""))=="","clear a previously named pin");
        Check(FishZoneMath.Species("Fish12")==12&&FishZoneMath.Species("Fish12(Clone)")==0&&FishZoneMath.Species("Fish01")==0,"exact fish prefab ids");
        Check(FishZoneMath.Cell(-.1f)==-1&&FishZoneMath.Center(-1)==-2&&FishZoneMath.Center(0)==2,"negative grid coordinates");
        var fishRules=new[]{new FishZoneRule(1,3,-3,-1.5f),new FishZoneRule(2,1,-5,-2)};
        ulong fish1=FishZoneMath.Bit(1),fish2=FishZoneMath.Bit(2);
        Check(FishZoneMath.Match(fishRules,1,-2)==(fish1|fish2),"overlapping fish habitats");
        Check(FishZoneMath.Match(fishRules,2,-2)==fish1&&FishZoneMath.Match(fishRules,4,-2)==0,"biome filter");
        Check(FishZoneMath.Match(fishRules,1,0)==0&&FishZoneMath.Match(fishRules,1,-6)==0,"land and depth rejected");
        var fishSpans=FishZoneSpan.Merge(new[]{new FishZoneCell(2,1,fish1),new FishZoneCell(0,1,fish1),new FishZoneCell(1,1,fish2),new FishZoneCell(4,1,fish1),new FishZoneCell(1,2,fish1)});
        Check(fishSpans.Count==3&&fishSpans[0].Start==0&&fishSpans[0].End==2&&fishSpans[1].Start==4,"runs preserve water gaps");
        string fishDir=Path.Combine(Path.GetTempPath(),"nav-fish-tests-"+Guid.NewGuid());
        try
        {
            var zones=new FishZoneStore(fishDir,m=>throw new Exception(m));
            zones.Switch("world-a/player-a");Check(zones.Set(-1,0,fish1)&&!zones.Set(-1,0,fish1),"deduplicate grid cell");
            Check(zones.Set(16,0,fish2)&&zones.Query(-2,-1,0,1).Single().Mask==fish1,"indexed region query");
            Check(zones.Set(-1,0,fish1|fish2)&&zones.Count==2,"replace overlapping mask");
            zones.Flush();zones.Switch("world-b/player-a");Check(zones.Count==0,"world isolation");
            zones.Switch("world-a/player-b");Check(zones.Count==0,"character isolation");
            zones.Switch("world-a/player-a");Check(zones.Query(-1,0,-1,0).Single().Mask==(fish1|fish2),"persist and reload");
            Check(zones.Set(-1,0,0)&&zones.Count==1&&!zones.Query(-1,0,-1,0).Any(),"resurvey removes unsuitable cell");
            zones.Switch(null);Check(!zones.Ready&&zones.Count==0,"disconnect releases cache");
        }
        finally{if(Directory.Exists(fishDir))Directory.Delete(fishDir,true);}
        var press=new MapSelectionPress();
        Check(!press.Blocks(0)&&!press.Captured,"ordinary clicks not consumed");
        press.Begin(10,20,"world-a");press.Update(14,22,"world-a",true);
        Check(press.Blocks(3)&&press.Release(3)&&press.Blocks(3)&&!press.Blocks(4),"modified click captures and blocks native release");
        press.Begin(10,20,"world-a");press.Update(19,20,"world-a",true);press.Update(10,20,"world-a",true);
        Check(press.Blocks(5)&&!press.Release(5)&&press.Blocks(5),"drag cancels selection but consumes release");
        press.Begin(10,20,"world-a");press.Update(10,20,"world-b",true);
        Check(!press.Release(6),"scope change cancels selection");
        press.Begin(10,20,"world-a");press.Update(10,20,"world-a",false);
        Check(!press.Release(7),"modal or invalid map cancels selection");
        press.Begin(10,20,null);Check(!press.Release(8)&&press.Blocks(8),"unknown scope cannot edit");
        press.Reset();Check(!press.Blocks(8),"close map clears gesture state");
        Check(NavigationMath.Normalize(-1)==359,"normalize");
        Check(NavigationMath.Delta(1,359)==2,"north seam");
        Check(NavigationMath.Delta(359,1)==-2,"reverse seam");
        Check(NavigationMath.Bearing(1,0)==90,"east");
        Check(NavigationMath.Bearing(0,-1)==180,"south");
        Check(NavigationMath.Bearing(-1,0)==270,"west");
        Check(NavigationMath.Distance(3,4)==5,"distance");
        Check(NavigationMath.FormatDistance(0,"m","km")=="0 m","zero distance");
        Check(NavigationMath.FormatDistance(126,"м","км")=="126 м","distance metres");
        Check(NavigationMath.FormatDistance(1200,"m","km")==(1.2).ToString("0.0")+" km","distance kilometres");
        Check(NavigationMath.Fits(60,120)&&!NavigationMath.Fits(61,120),"view span");
        var key=NavigationMath.PinKey(1,2,3,"Дом|\n");
        Check(key==NavigationMath.PinKey(1,2,3,"Дом|\n"),"stable key");
        Check(key!=NavigationMath.PinKey(1,2,4,"Дом|\n"),"type isolation");
        string dir=Path.Combine(Path.GetTempPath(),"nav-tests-"+Guid.NewGuid());
        try{
            var s=new TrackingStore(dir,m=>throw new Exception(m));
            s.Switch("world-a\nplayer-a");s.Toggle(key);Check(s.Contains(key),"track");
            s.Switch("world-b\nplayer-a");Check(!s.Contains(key),"world isolation");
            s.Switch("world-a\nplayer-b");Check(!s.Contains(key),"character isolation");
            s.Switch("world-a\nplayer-a");Check(s.Contains(key),"reload");
            var changed=NavigationMath.PinKey(1,2,3,"Renamed");
            s.Replace(key,changed,true);Check(!s.Contains(key)&&s.Contains(changed),"rename migrates tracking");
            s.Set(changed,false);var other=new TrackingStore(dir,m=>throw new Exception(m));other.Switch("world-a\nplayer-a");Check(!other.Contains(changed)&&!other.Contains(key),"untrack persisted");
            s.Switch(null);Check(!s.Ready,"disconnect");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        var filters=new MapFilterState();
        var native=new[]{true,true,true,true,true,true,true,true};
        filters.Capture(native,new[]{0,1,2,3,4,5,6});
        foreach(int i in new[]{0,2,3,4,5,6})Check(filters.Toggle(i),"explicit category toggle");
        Check(filters.Apply(native)&&native[1]&&!native[3],"houses only");
        native[3]=true;
        filters.Capture(native,new[]{0,1,2,3,4,5,6});
        Check(filters.Apply(native)&&!native[3],"reopening does not enable dots");
        native[7]=false;
        Check(!filters.Apply(native)&&!native[7],"unmanaged category untouched");
        filters.Toggle(1);filters.Apply(native);
        Check(!native[1]&&!native[3],"all managed categories may be hidden");
        // Opening, choosing a draft type, cancellation or failed creation
        // must not commit visibility. Only a successful creation enables it.
        Check(!filters.EnableAfterCreate(3,false)&&!filters.Visible(3,true),"cancel or failed creation leaves category hidden");
        Check(!filters.EnableAfterCreate(7,true),"unmanaged category not modified");
        Check(filters.EnableAfterCreate(3,true),"successful save enables final type");
        Check(filters.Apply(native)&&native[3]&&!native[1]&&!native[0],"only saved category enabled");
        Check(!filters.EnableAfterCreate(3,true)&&native[3],"saving again does not toggle off");
        native[3]=false;filters.Apply(native);
        Check(native[3]&&!native[1],"saved visibility survives reopen");
        Check(filters.Toggle(3)&&filters.Apply(native)&&!native[3],"manual hiding still works after save");
        filters.Reset();native[3]=true;filters.Capture(native,new[]{3});
        Check(filters.Visible(3,false),"new session adopts native state");
        Check(PinScaleMath.Factor(0)==.5f&&PinScaleMath.Factor(300)==2f&&PinScaleMath.Factor(100)==1f,"map scale bounds");
        var scale=new ScaleBaseline<float>();Func<float,float,float> multiply=(v,s)=>v*s;
        Check(scale.Apply(32,1.5f,multiply)==48,"scale native size");
        Check(scale.Apply(48,1.5f,multiply)==48,"no accumulation");
        Check(scale.Apply(48,.5f,multiply)==16,"slider uses original baseline");
        Check(scale.Apply(40,2f,multiply)==80,"native zoom changes baseline");
        Check(scale.Restore(80)==40&&scale.Restore(50)==50,"restore only owned value");
        var labelScale=new ScaleBaseline<float>();
        Check(labelScale.Apply(1,.5f,multiply)==.5f&&scale.Restore(80)==40,"independent text scaling");
        var iconFaults=new ScaleFaults<string>();var nameFaults=new ScaleFaults<string>();
        nameFaults.Record("destroyed label");
        Check(nameFaults.IsBlocked("destroyed label")&&!nameFaults.IsBlocked("healthy label"),"bad label isolated from other labels");
        Check(!iconFaults.IsBlocked("destroyed label"),"label fault does not block icon channel");
        iconFaults.Record("bad icon");
        Check(!nameFaults.IsBlocked("bad icon"),"icon fault does not block label channel");
        nameFaults.Reset();
        Check(!nameFaults.IsBlocked("destroyed label")&&iconFaults.IsBlocked("bad icon"),"independent retry on slider change");
        iconFaults.Reset();
        Check(!iconFaults.IsBlocked("bad icon"),"retry after map reopen");
        Check(PinScaleMath.Factor(50)==.5f&&PinScaleMath.Factor(95)==.95f,"reported scale combination");
        Check(scale.Apply(40,.5f,multiply)==20&&labelScale.Apply(1,.95f,multiply)==.95f,"independent scale sequence");
        Check(scale.Apply(20,1f,multiply)==40,"return to native icon size");
        Check(MapSearchMath.Matches("Медная жила 12","ЖИЛА медная"),"case-insensitive token search");
        Check(!MapSearchMath.Matches("Портал","медь")&&MapSearchMath.Matches("Портал"," "),"empty or nonmatching search");
        Check(MapSearchMath.TryCoordinates("-1234, 5678",out float x,out float z)&&x==-1234&&z==5678,"clipboard pair");
        Check(MapSearchMath.TryCoordinates("X -123 Z 456",out x,out z)&&x==-123&&z==456,"labeled pair");
        Check(MapSearchMath.TryCoordinates("-12,5; 34,25",out x,out z)&&x==-12.5f&&z==34.25f,"decimal comma semicolon");
        Check(MapSearchMath.TryCoordinates("−12.5 34.25",out x,out z)&&x==-12.5f&&z==34.25f,"unicode minus");
        Check(!MapSearchMath.TryCoordinates("1, 2, 3",out x,out z)&&!MapSearchMath.TryCoordinates("NaN, 0",out x,out z)&&!MapSearchMath.TryCoordinates("999999, 0",out x,out z),"invalid coordinate input");
        string colorsDir=Path.Combine(Path.GetTempPath(),"nav-color-tests-"+Guid.NewGuid());
        try
        {
            var colors=new PinColorStore(colorsDir,m=>throw new Exception(m));
            colors.Switch("world-a\nplayer-a");
            Check(colors.Ready&&!colors.Any&&colors.Get(key)==0,"default color");
            colors.Set(key,4);Check(colors.Any&&colors.Get(key)==4,"set color");
            colors.Set(key,99);Check(colors.Get(key)==4,"invalid palette id ignored");
            colors.Switch("world-b\nplayer-a");Check(colors.Get(key)==0,"color world isolation");
            colors.Switch("world-a\nplayer-b");Check(colors.Get(key)==0,"color player isolation");
            colors.Switch("world-a\nplayer-a");Check(colors.Get(key)==4,"persist color");
            string renamed=NavigationMath.PinKey(1,2,4,"renamed");
            colors.Commit(key,renamed,4);Check(colors.Get(key)==0&&colors.Get(renamed)==4,"move color on edit");
            var reload=new PinColorStore(colorsDir,m=>throw new Exception(m));reload.Switch("world-a\nplayer-a");
            Check(reload.Get(renamed)==4,"renamed color persisted");
            reload.Set(renamed,0);Check(!reload.Any,"reset native color");
            colors.Switch(null);Check(!colors.Ready&&!colors.Any,"disconnect clears memory");
            colors.Switch("world-a\nplayer-a");Check(colors.Get(renamed)==0,"reset persisted");
            Check(PinPalette.Count==8&&PinPalette.Valid(7)&&!PinPalette.Valid(8),"stable palette");
        }
        finally{if(Directory.Exists(colorsDir))Directory.Delete(colorsDir,true);}
        var measure=new MeasureState<int>();
        measure.Pick(1);Check(measure.Count==1&&measure.A==1,"first point");
        measure.Pick(2);Check(measure.Count==2&&measure.A==1&&measure.B==2,"second point");
        measure.Pick(3);Check(measure.Count==1&&measure.A==3,"third click starts next measurement");
        measure.Reset();Check(measure.Count==0,"clear measurement");
        Check(MapMeasureMath.Inverse(6,-8,2,0,0,-4,out double projectedU,out double projectedV)&&projectedU==3&&projectedV==2,"inverse native projection with negative Z");
        Check(MapMeasureMath.Inverse(4,7,1,1,2,-1,out projectedU,out projectedV)&&projectedU==6&&projectedV==-1,"inverse non-axis-aligned basis");
        Check(!MapMeasureMath.Inverse(1,1,1,1,2,2,out projectedU,out projectedV),"singular projection");
        double x0=-5,y0=5,x1=15,y1=5;
        Check(MapMeasureMath.Clip(0,0,10,10,ref x0,ref y0,ref x1,ref y1)&&x0==0&&x1==10&&y0==5&&y1==5,"clip line crossing map");
        x0=-5;y0=-1;x1=15;y1=-1;
        Check(!MapMeasureMath.Clip(0,0,10,10,ref x0,ref y0,ref x1,ref y1),"offscreen line hidden");
        x0=2;y0=3;x1=2;y1=3;
        Check(MapMeasureMath.Clip(0,0,10,10,ref x0,ref y0,ref x1,ref y1)&&x0==2&&y0==3,"zero-length line");
        Check(MapMeasureMath.Distance(1250,"m","km")==1.25.ToString("0.00")+" km","kilometre precision");
        var goal=new TemporaryGoal<int>();
        Check(!goal.Set(1)&&!goal.Active,"no goal outside world");
        goal.Switch("world-a/player-a");Check(goal.Set(5)&&goal.Active&&goal.Point==5,"set temporary goal");
        goal.Switch("world-a/player-a");Check(goal.Active&&goal.Point==5,"same scope preserves goal");
        goal.Set(9);Check(goal.Point==9,"replace goal");
        goal.Switch("world-b/player-a");Check(!goal.Active,"world change clears goal");
        goal.Set(2);goal.Switch("world-b/player-b");Check(!goal.Active,"character change clears goal");
        goal.Set(3);goal.Clear();Check(!goal.Active&&goal.Ready,"explicit clear");
        goal.Set(4);goal.Switch(null);Check(!goal.Active&&!goal.Ready,"disconnect clears goal");
        Check(GoalMath.DisplayDelta(145,120)==60&&GoalMath.Edge(145,120)==1,"offscreen right");
        Check(GoalMath.DisplayDelta(-145,120)==-60&&GoalMath.Edge(-145,120)==-1,"offscreen left");
        Check(GoalMath.DisplayDelta(25,120)==25&&GoalMath.Edge(25,120)==0,"inside view");
        Check(LayerCatalog.TryKind("rock4_copper(Clone)",out var kind)&&kind==LayerKind.Copper,"intact copper");
        Check(LayerCatalog.TryKind("rock4_copper_frac",out kind)&&kind==LayerKind.Copper,"fractured copper");
        Check(LayerCatalog.TryKind("YggdrasilRoot",out kind)&&kind==LayerKind.Root,"ancient root");
        Check(LayerCatalog.TryKind("giant_skull_frac",out kind)&&kind==LayerKind.Skull,"skull");
        Check(!LayerCatalog.TryKind("giant_ribs",out kind)&&!LayerCatalog.TryKind("CopperOre",out kind),"exact prefab whitelist");
        string layerDir=Path.Combine(Path.GetTempPath(),"nav-layer-tests-"+Guid.NewGuid());
        try
        {
            var observed=new ObservedLayers(layerDir,m=>throw new Exception(m));
            Check(!observed.Observe(LayerKind.Copper,1,1),"no collection without scope");
            observed.Switch("world-a/player-a");
            Check(observed.Observe(LayerKind.Copper,-64.1f,63.9f),"observe negative sector");
            Check(!observed.Observe(LayerKind.Copper,-64.2f,63.8f),"deduplicate");
            Check(observed.Observe(LayerKind.Root,-64.1f,63.9f),"separate type");
            Check(observed.Observe(LayerKind.Skull,512,512),"distant object");
            Check(!observed.Observe(LayerKind.Copper,float.NaN,0),"reject bad coordinates");
            Check(System.Linq.Enumerable.Count(observed.Query(-65,63,-63,65))==2,"spatial query");
            Check(System.Linq.Enumerable.Count(observed.Query(-1000,-1000,1000,1000))==3,"wide query");
            observed.Switch("world-b/player-a");Check(observed.Count==0,"world isolation");
            observed.Switch("world-a/player-b");Check(observed.Count==0,"character isolation");
            observed.Switch("world-a/player-a");Check(observed.Count==3,"persistent observations");
            observed.Switch(null);Check(!observed.Ready&&observed.Count==0,"disconnect");
        }
        finally{if(Directory.Exists(layerDir))Directory.Delete(layerDir,true);}
        Check(LayerCatalog.TryKind("giant_brain_frac(Clone)",out var brainKind)&&brainKind==LayerKind.Skull,"brain fallback");
        // A complete count should fit beside the icon at every supported markerScale.
        foreach(float markerScale in new[]{.75f,1f,1.5f})
        {
            var single=LayerMarkerLayout.Create(1,markerScale,0);
            Check(single.Width==24*markerScale&&single.IconX==0,"single marker stays compact");
            float lastWidth=single.Width;
            foreach(int count in new[]{9,13,249,9999,100000,int.MaxValue})
            {
                float measured=count.ToString().Length*10.5f*markerScale;
                var layout=LayerMarkerLayout.Create(count,markerScale,measured);
                Check(layout.Width>lastWidth&&layout.Height==24*markerScale,"grow the cluster width, not height");
                Check(layout.LabelWidth>=measured+3.99f*markerScale,"full count with inner padding");
                Check(layout.IconX+layout.IconWidth/2<layout.LabelX-layout.LabelWidth/2,"icon and count never overlap");
                Check(layout.LabelX+layout.LabelWidth/2<=layout.Width/2-1.99f*markerScale,"count stays within the frame");
                Check(layout.FitsHorizontally(1000,0,2000)&&!layout.FitsHorizontally(1,0,2000),"wide marker respects map edges");
                lastWidth=layout.Width;
            }
            var fallback=LayerMarkerLayout.Create(249,markerScale,float.NaN);
            Check(fallback.LabelWidth>=27*markerScale,"missing font measurement still reserves room for every digit");
        }
        var grouped=LayerGrouping.Build(new[]{
            new LayerCandidate(new ObservedPoint(LayerKind.Copper,0,0),47,0),
            new LayerCandidate(new ObservedPoint(LayerKind.Copper,1,0),49,0),
            new LayerCandidate(new ObservedPoint(LayerKind.Copper,2,0),110,0),
            new LayerCandidate(new ObservedPoint(LayerKind.Root,1,0),49,0)
        });
        Check(grouped.Count==3&&grouped[0].Count==2,"distance across bin boundary; preserve kinds");
        var translated=LayerGrouping.Build(new[]{
            new LayerCandidate(new ObservedPoint(LayerKind.Copper,0,0),-100,30),
            new LayerCandidate(new ObservedPoint(LayerKind.Copper,1,0),-98,30)
        });
        Check(translated.Count==1&&translated[0].Count==2,"translation independent grouping");
        string skullDir=Path.Combine(Path.GetTempPath(),"nav-skull-tests-"+Guid.NewGuid());
        try
        {
            var skulls=new ObservedLayers(skullDir,m=>throw new Exception(m));skulls.Switch("world");
            Check(skulls.Observe(LayerKind.Skull,0,0)&&!skulls.Observe(LayerKind.Skull,3,4),"coalesce brain and shell");
            Check(skulls.Observe(LayerKind.Skull,10,0),"separate skulls");
            skulls.Switch(null);
        }
        finally{if(Directory.Exists(skullDir))Directory.Delete(skullDir,true);}
        Check((int)LayerKind.Copper==0&&(int)LayerKind.Root==1&&(int)LayerKind.Skull==2,"stable original layer IDs");
        Check((int)LayerKind.Fortress==26&&(int)LayerKind.OatGranary==53&&(int)LayerKind.WildBeehive==56&&LayerCatalog.Kinds.Length==75&&LayerCatalog.Definitions.Length<=128,"append-only IDs and dual-word mask capacity");
        Check(LayerCatalog.Definitions.Select(d=>(int)d.Kind).SequenceEqual(Enumerable.Range(0,LayerCatalog.Definitions.Length)),"catalog indices match persisted IDs");
        LayerFilterMask layerMask=LayerCatalog.Bit(LayerKind.Copper)|LayerCatalog.Bit(LayerKind.Flametal)|LayerCatalog.Bit(LayerKind.Lingonberry)|LayerCatalog.Bit(LayerKind.Poteitr);
        Check(LayerCatalog.Enabled(layerMask,LayerKind.Copper)&&LayerCatalog.Enabled(layerMask,LayerKind.Flametal)&&
            LayerCatalog.Enabled(layerMask,LayerKind.Lingonberry)&&LayerCatalog.Enabled(layerMask,LayerKind.Poteitr),"high and low bits independent");
        Check(!LayerCatalog.Enabled(layerMask,LayerKind.Proustite)&&!LayerCatalog.Enabled(layerMask,LayerKind.Silver)&&!LayerCatalog.Enabled(layerMask,(LayerKind)64),"no wrapped mask bits");
        Check(LayerCatalog.FishKinds.Length==12&&LayerCatalog.InCategory(LayerCategory.Fish).SequenceEqual(LayerCatalog.FishKinds),"one live fish category");
        Check(LayerCatalog.MonsterKinds.Length==2&&LayerCatalog.InCategory(LayerCategory.Monster).SequenceEqual(LayerCatalog.MonsterKinds)&&
            LayerCatalog.Biome(LayerKind.MonsterSerpent)==LayerBiome.Ocean&&LayerCatalog.Biome(LayerKind.MonsterBonemaw)==LayerBiome.Ashlands,"two marine monsters in their natural biomes");
        Check((LayerCatalog.MonsterMask&LayerCatalog.StaticMask).IsEmpty&&(LayerCatalog.MonsterMask&LayerCatalog.FishMask).IsEmpty&&
            LayerCatalog.MonsterMask.High==((1UL<<11)|(1UL<<12))&&LayerCatalog.MonsterKinds.All(k=>!LayerCatalog.Persisted(k)&&!LayerCatalog.DefaultVisible(k)),"monster flags independent, opt in and never persistent");
        Check(LayerCatalog.TryMonsterKind("Serpent(Clone)",out var serpentKind)&&serpentKind==LayerKind.MonsterSerpent&&
            LayerCatalog.TryMonsterKind("BonemawSerpent",out var bonemawKind)&&bonemawKind==LayerKind.MonsterBonemaw&&
            !LayerCatalog.TryMonsterKind("SerpentScale",out _)&&!LayerCatalog.TryMonsterKind("TrophyBonemawSerpent",out _)&&
            !LayerCatalog.TryKind("Serpent",out _)&&!LayerCatalog.TryFishKind("Serpent",out _),"only exact creature prefabs, never loot or fish");
        Check(LiveSearchRange.FishRadius==200&&LiveSearchRange.MonsterDefault==500&&LiveSearchRange.MonsterRadius(2000)==1000&&LiveSearchRange.MonsterRadius(1)==100&&
            LiveSearchRange.Contains(300,400,LiveSearchRange.MonsterDefault)&&!LiveSearchRange.Contains(300,400,LiveSearchRange.FishRadius)&&
            !LiveSearchRange.Contains(301,400,LiveSearchRange.MonsterDefault),"larger independent horizontal radius only for monsters");
        var monsterSnapshot=new LiveLayerSnapshot(LayerCatalog.IsMonster);
        var monsterA=new ObservedPoint(LayerKind.MonsterSerpent,250,0,5001,400,400);
        var monsterB=new ObservedPoint(LayerKind.MonsterBonemaw,300,0,5002,1100,1100);
        monsterSnapshot.Replace(new[]{monsterA,monsterB,new ObservedPoint(LayerKind.FishPerch,1,1,5003)});
        Check(monsterSnapshot.Count==2&&monsterSnapshot.Query(200,-1,500,1).Count()==2,"independent live source with coordinates outside fish radius");
        monsterSnapshot.Replace(new[]{new ObservedPoint(LayerKind.MonsterSerpent,320,0,5001,251.5f,400)});
        Check(monsterSnapshot.Resolve(monsterA)?.Health==251.5f&&monsterSnapshot.Resolve(monsterA)?.X==320&&monsterSnapshot.Resolve(monsterB)==null,"moving monster health and removal refresh by identity");
        Check(MiniMapGrouping.Kind(LayerKind.MonsterSerpent)==MiniMapKind.Monster&&MiniMapGrouping.Kind(LayerKind.MonsterBonemaw)==MiniMapKind.Monster,"independent minimap monster color category");
        var liveMask=LayerCatalog.Bit(LayerKind.FishPerch)|LayerCatalog.Bit(LayerKind.FishPike)|LayerCatalog.Bit(LayerKind.FishPuffer);
        Check(liveMask.Low==(1UL<<63)&&liveMask.High==((1UL<<0)|(1UL<<10))&&
            LayerCatalog.Enabled(liveMask,LayerKind.FishPerch)&&LayerCatalog.Enabled(liveMask,LayerKind.FishPike)&&LayerCatalog.Enabled(liveMask,LayerKind.FishPuffer)&&
            !LayerCatalog.Enabled(liveMask,LayerKind.Copper)&&!LayerCatalog.Enabled(liveMask,LayerKind.FishTuna),"fish bits straddle word boundary without changing old resources");
        Check((LayerCatalog.StaticMask&LayerCatalog.FishMask).IsEmpty&&LayerCatalog.FishKinds.All(k=>!LayerCatalog.DefaultVisible(k)&&!LayerCatalog.Persisted(k)),"fish opt in, not persistent");
        Check(LayerCatalog.TryFishKind("Fish4_cave(Clone)",out var tetra)&&tetra==LayerKind.FishTetra&&
            LayerCatalog.TryFishKind("Fish12",out var puffer)&&puffer==LayerKind.FishPuffer&&!LayerCatalog.TryFishKind("FishRaw",out _)&&
            !LayerCatalog.TryKind("Fish4_cave",out _)&&!LayerCatalog.TryKind("Fish1(Clone)",out _),"exact live-fish prefab whitelist disjoint from resource scanner");
        Check(LayerCatalog.Biome(LayerKind.FishPerch)==LayerBiome.Shared&&LayerCatalog.Biome(LayerKind.FishPike)==LayerBiome.Shared&&
            LayerCatalog.Biome(LayerKind.FishPuffer)==LayerBiome.Shared&&LayerCatalog.Biome(LayerKind.FishTuna)==LayerBiome.Ocean&&
            LayerCatalog.Biome(LayerKind.FishTetra)==LayerBiome.Mountains&&LayerCatalog.Biome(LayerKind.FishSalmon)==LayerBiome.DeepNorth,"vanilla habitat fallback");
        Check(LayerCatalog.FishHome(new[]{LayerBiome.Ocean,LayerBiome.Ocean})==LayerBiome.Ocean&&
            LayerCatalog.FishHome(new[]{LayerBiome.Mistlands,LayerBiome.Ocean})==LayerBiome.Shared,"union of natural biomes, one shared filter for multi-biome species");
        Check(LayerCatalog.InBiome(LayerBiome.Ocean,k=>k==LayerKind.FishPerch?LayerBiome.Ocean:LayerCatalog.Biome(k)).Contains(LayerKind.FishPerch)&&
            !LayerCatalog.InBiome(LayerBiome.Shared,k=>k==LayerKind.FishPerch?LayerBiome.Ocean:LayerCatalog.Biome(k)).Contains(LayerKind.FishPerch),"runtime habitat override moves the same filter");
        var liveSnapshot=new LiveLayerSnapshot(LayerCatalog.IsFish);
        var liveA=new ObservedPoint(LayerKind.FishPerch,1,2,101);
        var liveB=new ObservedPoint(LayerKind.FishPerch,1,2,102);
        liveSnapshot.Replace(new[]{liveA,liveB,new ObservedPoint(LayerKind.Copper,1,2),new ObservedPoint(LayerKind.FishPike,float.NaN,2,103)});
        Check(liveSnapshot.Count==2&&liveSnapshot.Query(0,0,3,3).Count()==2,"distinct fish at the same coordinate, invalid and static points excluded");
        int liveRev=liveSnapshot.Revision;
        liveSnapshot.Replace(new[]{new ObservedPoint(LayerKind.FishPerch,20,20,101)});
        Check(liveSnapshot.Revision>liveRev&&liveSnapshot.Count==1&&!liveSnapshot.Query(0,0,3,3).Any(),"moving and caught fish replace previous positions");
        Check(liveSnapshot.Resolve(liveA)?.X==20&&liveSnapshot.Resolve(liveB)==null,"resolve by identity, not coincident coordinates");
        var fishCardMembers=new[]{liveB,liveA};int fishCardSelected=1;
        Check(LayerSelection.Refresh(ref fishCardMembers,ref fishCardSelected,liveSnapshot.Resolve)&&fishCardMembers.Length==1&&fishCardSelected==0&&fishCardMembers[0].X==20,"open card follows selected fish across movement and removal of another fish");
        liveSnapshot.Replace(new[]{new ObservedPoint(LayerKind.FishPerch,30,31,101),new ObservedPoint(LayerKind.FishPike,1,2,104)});
        Check(!LayerSelection.Refresh(ref fishCardMembers,ref fishCardSelected,liveSnapshot.Resolve)&&fishCardMembers[0].Z==31,"refresh same selected fish without rebuilding its card");
        Check(liveSnapshot.Resolve(new ObservedPoint(LayerKind.FishPike,1,2,101))==null,"reject identity reused for another species");
        liveSnapshot.Clear();Check(liveSnapshot.Count==0&&liveSnapshot.Resolve(liveA)==null,"live layer clears on unload or disable");
        Check(LayerSelection.Refresh(ref fishCardMembers,ref fishCardSelected,liveSnapshot.Resolve)&&fishCardMembers.Length==0,"close card when its last fish disappears");
        Check(LayerCatalog.FishKinds.All(k=>!string.IsNullOrEmpty(FishBaitCatalog.Prefab(k)))&&FishBaitCatalog.Prefab(LayerKind.Copper)==null,"fallback bait covers only all twelve fish");
        Check(FishBaitCatalog.Prefab(LayerKind.FishPerch)=="FishingBait"&&FishBaitCatalog.Prefab(LayerKind.FishPike)=="FishingBait"&&
            FishBaitCatalog.Prefab(LayerKind.FishTetra)=="FishingBaitCave"&&FishBaitCatalog.Prefab(LayerKind.FishTuna)=="FishingBaitOcean"&&
            FishBaitCatalog.Prefab(LayerKind.FishPuffer)=="FishingBaitMistlands"&&FishBaitCatalog.Prefab(LayerKind.FishSalmon)=="FishingBaitDeepNorth","known vanilla bait variants");
        string liveDir=Path.Combine(Path.GetTempPath(),"nav-live-fish-tests-"+Guid.NewGuid());
        try
        {
            var fixedStore=new ObservedLayers(liveDir,m=>throw new Exception(m));
            fixedStore.Switch("fish-world");
            Check(!fixedStore.Observe(LayerKind.FishPerch,1,2)&&fixedStore.Count==0&&!fixedStore.Contains(liveA),"live points cannot enter resource storage");
            Check(!fixedStore.Observe(LayerKind.MonsterSerpent,250,0)&&!fixedStore.Contains(monsterA)&&fixedStore.Count==0,"monsters never enter resource storage");
            Check(fixedStore.Observe(LayerKind.Copper,1,2)&&fixedStore.Count==1,"ordinary resource persistence unchanged");
            fixedStore.Flush();fixedStore.Switch(null);fixedStore.Switch("fish-world");
            Check(fixedStore.Count==1&&fixedStore.Query(0,0,3,3).Single().Kind==LayerKind.Copper,"only static resources restored after reload");
        }
        finally{if(Directory.Exists(liveDir))Directory.Delete(liveDir,true);}
        Check(MiniMapGrouping.Kind(LayerKind.FishPuffer)==MiniMapKind.Fish&&
            MiniMapGrouping.Includes(liveA,liveMask,false),"blue fish category and matching minimap filter");
        var school=LayerGrouping.Build(new[]{new LayerCandidate(liveA,0,0),new LayerCandidate(liveB,1,1)});
        Check(school.Single().Count==2,"school count on large map");
        Check(LayerCatalog.Biomes.SelectMany(LayerCatalog.InBiome).OrderBy(k=>k).SequenceEqual(LayerCatalog.Kinds),"biome groups cover every layer once");
        Check(LayerCatalog.InBiome(LayerBiome.Ashlands).First()==LayerKind.Fiddlehead&&LayerCatalog.InBiome(LayerBiome.DeepNorth).First()==LayerKind.Lingonberry,"plants first in late biomes");
        Check(LayerCatalog.TryKind("Pickable_Fiddlehead(Clone)",out var fern)&&fern==LayerKind.Fiddlehead&&
            LayerCatalog.TryKind("VineAsh",out var vine)&&vine==LayerKind.Vineberry&&LayerCatalog.TryKind("Pickable_SmokePuff",out var puff)&&puff==LayerKind.SmokePuff,"Ashlands plants");
        Check(LayerCatalog.TryKind("LingonberryBush(Clone)",out var lingon)&&lingon==LayerKind.Lingonberry&&
            LayerCatalog.TryKind("Pickable_SeedKale",out var kale)&&kale==LayerKind.KaleSeeds&&LayerCatalog.TryKind("Pickable_Oat",out var oat)&&oat==LayerKind.OatSeeds,"Deep North plants");
        Check(LayerCatalog.TryKind("IcePond_rock_frac",out var ice)&&ice==LayerKind.Ice&&
            LayerCatalog.TryKind("goldvein_frac",out var gold)&&gold==LayerKind.GoldOre,"northern deposits");
        Check(!LayerCatalog.TryKind("Lingonberry",out _)&&!LayerCatalog.TryKind("FlametalOreNew",out _)&&!LayerCatalog.TryKind("OatSeeds",out _),"new dropped items excluded");
        Check(ResourceAvailability.SupportsAutomatic(LayerKind.Fiddlehead)&&ResourceAvailability.SupportsAutomatic(LayerKind.Sulfur)&&
            !ResourceAvailability.SupportsAutomatic(LayerKind.OatGranary),"new availability scope");
        Check(!LayerCatalog.Valid(LayerKind.Timberwood)&&!LayerCatalog.Valid(LayerKind.Ashwood)&&LayerCatalog.Bit(LayerKind.Ashwood)==0UL&&
            !LayerCatalog.TryKind("FirTree_big",out _)&&!LayerCatalog.TryKind("AshlandsTree1",out _),"retired trees not collected or rendered");
        Check(LayerCatalog.TryKind("Beehive(Clone)",out var hive)&&hive==LayerKind.WildBeehive&&
            !LayerCatalog.TryKind("piece_beehive",out _)&&!LayerCatalog.TryKind("QueenBee",out _),"wild hive distinct from placed hive and dropped queen");
        Check(LayerCatalog.TryKind("TreasureChest_mountains(Clone)",out var onionChest)&&onionChest==LayerKind.MountainOnionChest&&
            !LayerCatalog.TryKind("Pickable_SeedOnion",out _)&&!LayerCatalog.TryKind("OnionSeeds",out _),"onion seed source, not farms or drops");
        Check(LayerCatalog.TryKind("loot_deepNorth_Granary",out var granary)&&granary==LayerKind.OatGranary&&
            LayerCatalog.Get(granary).ConfigKey=="Oat seed granaries","shared seed barrel and config compatibility");
        Check(LayerCatalog.TryKind("Pickable_Poteitr(Clone)",out var potato)&&potato==LayerKind.Poteitr&&
            !LayerCatalog.TryKind("Poteitr",out _)&&!LayerCatalog.TryKind("PoteitrSeeds",out _),"cultivated crop only");
        Check(LayerCatalog.Biome(hive)==LayerBiome.Meadows&&LayerCatalog.Biome(onionChest)==LayerBiome.Storage&&
            LayerCatalog.Biome(potato)==LayerBiome.DeepNorth,"new home groups");
        Check(ResourceAvailability.SupportsAutomatic(hive)&&ResourceAvailability.SupportsAutomatic(potato)&&
            !ResourceAvailability.SupportsAutomatic(onionChest)&&!ResourceAvailability.SupportsAutomatic(granary),"no automatic claim of chest contents");
        var storageKinds=new[]{LayerKind.OatGranary,LayerKind.MountainOnionChest,LayerKind.LootChest,LayerKind.LootBarrel,LayerKind.LootCrate,LayerKind.LootPot};
        Check(LayerCatalog.InBiome(LayerBiome.Storage).SequenceEqual(storageKinds)&&
            LayerCatalog.InCategory(LayerCategory.Storage).SequenceEqual(storageKinds),"one global storage group in both browsers");
        Check(LayerCatalog.Get(onionChest).ConfigKey=="Mountain chests (onion seeds)"&&
            LayerCatalog.Get(granary).ConfigKey=="Oat seed granaries","storage regrouping preserves settings keys");
        Check(new[]{"TreasureChest_ashland_stone","TreasureChest_blackforest","TreasureChest_charredfortress","TreasureChest_deepnorth_village","TreasureChest_dvergr_loose_stone","TreasureChest_dvergrtower","TreasureChest_dvergrtown","TreasureChest_fCrypt","TreasureChest_forestcrypt","TreasureChest_forestcrypt_hildir","TreasureChest_heath","TreasureChest_heath_hildir","TreasureChest_meadows","TreasureChest_meadows_01","TreasureChest_meadows_02","TreasureChest_meadows_combat","TreasureChest_morkhalla","TreasureChest_mountaincave","TreasureChest_mountaincave_hildir","TreasureChest_plains_stone","TreasureChest_plainsfortress_hildir","TreasureChest_sunkencrypt","TreasureChest_swamp","TreasureChest_trollcave","loot_chest_stone","loot_chest_wood","Morkhalla_ChestAncient"}.All(p=>LayerCatalog.TryKind(p+"(Clone)",out var k)&&k==LayerKind.LootChest),"world chest whitelist across biomes");
        Check(new[]{"loot_deepNorth_TimberHall","dvergrprops_barrel"}.All(p=>LayerCatalog.TryKind(p,out var k)&&k==LayerKind.LootBarrel),"world barrel whitelist");
        Check(new[]{"dvergrprops_crate","dvergrprops_crate_ashlands","dvergrprops_crate_long"}.All(p=>LayerCatalog.TryKind(p,out var k)&&k==LayerKind.LootCrate),"world crate whitelist");
        Check(new[]{"ashland_pot1_green","ashland_pot1_red","ashland_pot2_green","ashland_pot2_red","ashland_pot3_green","ashland_pot3_red"}.All(p=>LayerCatalog.TryKind(p,out var k)&&k==LayerKind.LootPot),"world pot whitelist");
        Check(new[]{"piece_chest_wood","piece_chest","piece_chest_blackmetal","piece_chest_barrel","CargoCrate","Chest","barrell","TreasureChest_meadows_buried","TreasureChest_memorial_buried","TreasureChest_unknown"}.All(p=>!LayerCatalog.TryKind(p,out _)),"no player storage, mobile cargo, buried or guessed chest prefabs");
        var storageMask=storageKinds.Aggregate(default(LayerFilterMask),(m,k)=>m|LayerCatalog.Bit(k));
        Check(storageKinds.All(k=>LayerCatalog.Enabled(storageMask,k)&&!LayerCatalog.DefaultVisible(k))&&
            !LayerCatalog.Enabled(storageMask,LayerKind.Poteitr)&&LayerCatalog.Bit(LayerKind.LootPot)==(1UL<<62),"independent storage switches and high mask bits");
        Check(!ResourceAvailability.SupportsAutomatic(LayerKind.LootChest)&&!ResourceAvailability.SupportsAutomatic(LayerKind.LootBarrel)&&
            ResourceAvailability.SupportsAutomatic(LayerKind.LootCrate)&&ResourceAvailability.SupportsAutomatic(LayerKind.LootPot),"storage contents unknown, breakable crates and pots track destruction");
        Check(MiniMapGrouping.Kind(LayerKind.Raspberry)==MiniMapKind.Plants&&
            MiniMapGrouping.Kind(LayerKind.CarrotSeeds)==MiniMapKind.Plants&&MiniMapGrouping.Kind(LayerKind.Mushroom)==MiniMapKind.Plants&&
            MiniMapGrouping.Kind(LayerKind.Copper)==MiniMapKind.Ore&&MiniMapGrouping.Kind(LayerKind.OatGranary)==MiniMapKind.Storage&&
            MiniMapGrouping.Kind(LayerKind.LootPot)==MiniMapKind.Storage&&MiniMapGrouping.Kind(LayerKind.Root)==MiniMapKind.Special&&
            MiniMapGrouping.Kind(LayerKind.FrostCave)==MiniMapKind.Locations&&MiniMapGrouping.Kind(LayerKind.Fortress)==MiniMapKind.Locations&&
            MiniMapGrouping.Kind(LayerKind.Trader)==MiniMapKind.Locations&&MiniMapGrouping.Kind(LayerKind.GreydwarfNest)==MiniMapKind.Spawners,"minimap category palette");
        var miniBerry=new ObservedPoint(LayerKind.Raspberry,0,0);
        var miniSeed=new ObservedPoint(LayerKind.CarrotSeeds,5,0){AutomaticState=ResourceState.Picked};
        var miniOre=new ObservedPoint(LayerKind.Copper,10,0){ManualDepleted=true};
        var miniChest=new ObservedPoint(LayerKind.LootChest,30,0);
        LayerFilterMask miniMask=LayerCatalog.Bit(LayerKind.Raspberry)|LayerCatalog.Bit(LayerKind.CarrotSeeds)|LayerCatalog.Bit(LayerKind.Copper);
        Check(MiniMapGrouping.Includes(miniBerry,miniMask,false)&&MiniMapGrouping.Includes(miniSeed,miniMask,false)&&
            !MiniMapGrouping.Includes(miniOre,miniMask,false)&&MiniMapGrouping.Includes(miniOre,miniMask,true)&&
            !MiniMapGrouping.Includes(miniChest,miniMask,true),"minimap uses identical kind mask and depleted visibility");
        var miniCandidates=new[]{new LayerCandidate(miniOre,10,0),new LayerCandidate(miniChest,30,0),
            new LayerCandidate(miniSeed,5,0),new LayerCandidate(miniBerry,0,0)};
        var miniClusters=MiniMapGrouping.Build(miniCandidates);
        int plantBit=1<<(int)MiniMapKind.Plants,oreBit=1<<(int)MiniMapKind.Ore;
        Check(miniClusters.Count==2&&miniClusters[0].Anchor.World==miniBerry&&miniClusters[0].Count==3&&
            miniClusters[0].Mixed&&miniClusters[0].Categories==(plantBit|oreBit)&&miniClusters[0].ActiveCategories==plantBit&&
            miniClusters[1].Count==1&&!miniClusters[1].Mixed,"mixed cluster retains categories and inactive sectors");
        Check(MiniMapGrouping.Build(miniCandidates.Where(c=>c.World!=miniOre&&c.World!=miniChest)).Single().Count==2&&
            !MiniMapGrouping.Build(miniCandidates.Where(c=>c.World!=miniOre&&c.World!=miniChest)).Single().Mixed,"different plant kinds combine in one category");
        Check(MiniMapGrouping.Build(miniCandidates.Select(c=>new LayerCandidate(c.World,c.X*4,c.Y*4))).Count==4,"zoom-in splits clusters");
        var miniPanned=MiniMapGrouping.Build(miniCandidates.Select(c=>new LayerCandidate(c.World,c.X-123,c.Y+77)));
        Check(miniPanned.Select(c=>c.Anchor.World).SequenceEqual(miniClusters.Select(c=>c.Anchor.World))&&miniPanned.Select(c=>c.Count).SequenceEqual(miniClusters.Select(c=>c.Count)),"pan preserves anchors and clusters");
        Check(MiniMapProjection.TryCreate(.5,.5,.0001,0,0,.0001,.4,.4,.2,.2,-100,-100,200,200,out var miniProjection),"minimap affine UV projection");
        miniProjection.Project(100,50,out var miniX,out var miniY);
        miniProjection.World(miniX,miniY,out var miniWX,out var miniWZ);
        Check(Math.Abs(miniX-10)<1e-8&&Math.Abs(miniY-5)<1e-8&&Math.Abs(miniWX-100)<1e-8&&Math.Abs(miniWZ-50)<1e-8,"projection and inverse follow actual image bounds");
        Check(MiniMapProjection.TryCreate(.5,.5,.0001,0,0,.0001,.45,.45,.1,.1,-100,-100,200,200,out var miniZoom),"minimap zoom projection");
        miniZoom.Project(100,50,out var miniZoomX,out var miniZoomY);
        Check(!miniProjection.SameScale(miniZoom)&&Math.Abs(miniZoomX-20)<1e-8&&Math.Abs(miniZoomY-10)<1e-8,"zoom doubles local separation");
        Check(MiniMapProjection.TryCreate(.5,.5,.0001,0,0,.0001,.41,.4,.2,.2,-100,-100,200,200,out var miniPan)&&
            miniProjection.SameScale(miniPan)&&Math.Abs(miniPan.PanSquared(miniProjection)-100)<1e-6,"UV movement pans without scale change");
        Check(!MiniMapProjection.TryCreate(.5,.5,0,0,0,0,.4,.4,.2,.2,-100,-100,200,200,out _)&&
            !MiniMapProjection.TryCreate(.5,.5,.0001,0,0,.0001,.4,.4,0,.2,-100,-100,200,200,out _),"reject singular frame and invalid UV span");
        Check(LayerCatalog.Categories.SelectMany(LayerCatalog.InCategory).OrderBy(k=>k).SequenceEqual(LayerCatalog.Kinds),"category groups exclude retired IDs");
        Check(LayerCatalog.Definitions.Select(d=>d.Kind).Distinct().Count()==LayerCatalog.Definitions.Length,"unique kind IDs");
        Check(LayerCatalog.Kinds.Count(LayerCatalog.DefaultVisible)==3,"new layers opt-in");
        Check(LayerCatalog.TryKind("MineRock_Tin(Clone)",out var tinKind)&&tinKind==LayerKind.Tin,"tin deposit");
        Check(LayerCatalog.TryKind("Mistlands_DvergrTownEntrance2(Clone)",out var mineKind)&&mineKind==LayerKind.InfestedMine&&LayerCatalog.Get(mineKind).Location,"loaded location");
        Check(!LayerCatalog.TryKind("CopperOre",out _)&&!LayerCatalog.TryKind("Raspberry",out _),"dropped items excluded");
        var customRadius=new[]{
            new LayerCandidate(new ObservedPoint(LayerKind.Tin,0,0),0,0),
            new LayerCandidate(new ObservedPoint(LayerKind.Tin,1,0),50,0)
        };
        Check(LayerGrouping.Build(customRadius,32).Count==2&&LayerGrouping.Build(customRadius,64).Count==1,"configurable grouping radius");
        var cardMembers=LayerSelection.Snapshot(grouped,2,0);
        Check(cardMembers.Length==4,"card retains all real grouped objects");
        Check(cardMembers[0].X==2&&cardMembers[0].Z==0,"nearest actual object selected");
        Check(cardMembers.Count(p=>p.Kind==LayerKind.Copper)==3&&cardMembers.Count(p=>p.Kind==LayerKind.Root)==1,"overlap preserves individual types");
        Check(LayerSelection.Snapshot(new[]{grouped[0],grouped[0]},0,0).Length==2,"no repeated members in snapshot");
        var snapshot=LayerSelection.Snapshot(LayerGrouping.Build(customRadius,64),1,0);
        Check(snapshot.Length==2&&snapshot[0].X==1&&snapshot[1].X==0,"group goal uses actual member coordinates");
        string availabilityDir=Path.Combine(Path.GetTempPath(),"nav-availability-"+Guid.NewGuid());
        try
        {
            var resources=new ObservedLayers(availabilityDir,m=>throw new Exception(m));
            resources.Switch("world-a");
            Check(resources.Observe(LayerKind.Raspberry,1,2),"legacy point");
            var legacy=resources.Query(0,0,3,3).Single();
            Check(legacy.State==ResourceState.Unknown&&legacy.CheckedUtcTicks==0,"legacy unverified");
            resources.Flush();
            resources.Switch(null);resources.Switch("world-a");
            Check(resources.Query(0,0,3,3).Single().State==ResourceState.Unknown,"read legacy TSV");
            resources.Observe(LayerKind.Raspberry,1,2,ResourceState.Available,out var berry);
            Check(berry.State==ResourceState.Available&&berry.CheckedUtcTicks>0,"positive evidence");
            Check(resources.SetAutomatic(berry,ResourceState.Picked)&&ResourceAvailability.Inactive(berry)&&ResourceAvailability.Visible(berry,false),"picked visible for regrowth");
            Check(!resources.SetAutomatic(berry,ResourceState.Unknown)&&berry.State==ResourceState.Picked,"no absence based change");
            Check(resources.SetAutomatic(berry,ResourceState.Available),"regrowth");
            resources.Observe(LayerKind.Copper,4,5,ResourceState.Available,out var ore);
            Check(resources.SetAutomatic(ore,ResourceState.Depleted)&&!ResourceAvailability.Visible(ore,false)&&ResourceAvailability.Visible(ore,true),"confirmed destruction hidden reversibly");
            resources.Observe(LayerKind.Skull,10,10,ResourceState.Available,out var shell);
            Check(shell.State==ResourceState.Unknown&&!resources.SetAutomatic(shell,ResourceState.Depleted),"skull presence not availability proof");
            Check(resources.SetManual(shell,true)&&shell.ManualDepleted,"manual mark");
            Check(resources.SetManual(berry,true),"manual override");
            resources.SetAutomatic(berry,ResourceState.Picked);
            Check(berry.State==ResourceState.Depleted,"manual override retained");
            resources.Observe(LayerKind.Lingonberry,21,22,ResourceState.Picked,out _);
            Check(!resources.Observe(LayerKind.Ashwood,25,26),"retired observation rejected");
            resources.Observe(LayerKind.WildBeehive,26,27,ResourceState.Available,out var wildHive);
            Check(resources.SetAutomatic(wildHive,ResourceState.Depleted),"wild hive destruction state");
            resources.Flush();
            File.AppendAllText(Directory.GetFiles(availabilityDir,"*.tsv").Single(),"54\t30\t31\n55\t32\t33\n");
            resources.Switch("world-b");Check(resources.Count==0&&!resources.Contains(ore),"scope isolation");
            resources.Switch("world-a");
            berry=resources.Query(0,0,3,3).Single();
            ore=resources.Query(3,4,5,6).Single();
            shell=resources.Query(9,9,11,11).Single();
            Check(resources.Query(20,20,23,23).Single().Kind==LayerKind.Lingonberry&&resources.Query(20,20,23,23).Single().State==ResourceState.Picked,"high ID coordinate and state persistence");
            Check(!resources.Query(30,30,34,34).Any()&&resources.Query(26,27,26,27).Single().State==ResourceState.Depleted,"retired legacy rows ignored and new hive state persisted");
            Check(berry.ManualDepleted&&berry.AutomaticState==ResourceState.Picked&&ore.State==ResourceState.Depleted&&shell.ManualDepleted,"state sidecar persistence");
            Check(resources.RestoreAvailability(berry)&&berry.State==ResourceState.Picked,"restore preserves last automatic evidence");
            Check(resources.RestoreAvailability(ore)&&ore.State==ResourceState.Unknown,"restore exhausted record to unverified");
            Check(resources.RestoreAvailability(shell)&&shell.State==ResourceState.Unknown,"restore manual skull");
            resources.Observe(LayerKind.Copper,4,5,ResourceState.Available,out ore);
            Check(ore.State==ResourceState.Available,"rediscovery restores positive evidence");
            resources.Switch(null);resources.Switch("world-a");
            Check(resources.Query(3,4,5,6).Single().State==ResourceState.Available,"restored state saved");
            Check(File.ReadAllLines(Directory.GetFiles(availabilityDir,"*.tsv").Single()).All(line=>line.Split('\t').Length==3),"legacy coordinate format unchanged");
            resources.Switch(null);
        }
        finally{if(Directory.Exists(availabilityDir))Directory.Delete(availabilityDir,true);}
        Check(FarmSectorMath.HalfSize*2==64,"farm sector width");
        Check(FarmSectorMath.Fresh(100,90)&&FarmSectorMath.Fresh(100,75),"fresh farm stats");
        Check(!FarmSectorMath.Fresh(100,74)&&!FarmSectorMath.Fresh(100,0)&&!FarmSectorMath.Fresh(100,101),"stale or invalid farm stats rejected");
        Check(!FarmSectorMath.Fresh(float.NaN,90)&&!FarmSectorMath.Fresh(100,float.PositiveInfinity),"nonfinite farm reply rejected");
        Check(FarmSectorMath.Valid(-1000,1000)&&!FarmSectorMath.Valid(1001,0),"farm sector bounds");
        Check(FarmSectorMath.TryLoaded("yes",out bool loadedFarm)&&loadedFarm,"loaded sector");
        Check(FarmSectorMath.TryLoaded("pending",out loadedFarm)&&!loadedFarm,"pending sector");
        Check(!FarmSectorMath.TryLoaded("unknown",out loadedFarm),"unknown state rejected");
        Console.WriteLine("Navigation tests passed.");
    }
}

