using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ValheimNavigation
{
    // Append-only IDs: original stored IDs 0,1,2 stay intact.
    internal enum LayerKind { Copper=0, Root=1, Skull=2, Tin=3, Silver=4, Obsidian=5, Raspberry=6, Blueberry=7, Cloudberry=8, Mushroom=9, YellowMushroom=10, BlueMushroom=11, JotunPuffs=12, Magecap=13, Thistle=14, Burial=15, SunkenCrypt=16, FrostCave=17, InfestedMine=18, GoblinVillage=19, Dvergr=20, GreydwarfNest=21, Surtling=22, BonePile=23, Trader=24, Boss=25, Fortress=26 }
    internal enum LayerCategory { Ore, Special, Plants, Dungeon, Settlement, Spawner, Landmark }
    internal sealed class LayerDefinition
    {
        internal readonly LayerKind Kind;
        internal readonly LayerCategory Category;
        internal readonly string En,Ru,De,Item,Color;
        internal readonly string[] Prefabs;
        internal readonly bool Location;
        internal LayerDefinition(LayerKind kind,LayerCategory category,string en,string ru,string de,string item,string color,bool location,params string[] prefabs)
        {Kind=kind;Category=category;En=en;Ru=ru;De=de;Item=item;Color=color;Location=location;Prefabs=prefabs;}
    }
    internal static class LayerCatalog
    {
        internal static readonly LayerDefinition[] Definitions={
            new LayerDefinition(LayerKind.Copper,LayerCategory.Ore,"Copper","Медь","Kupfer","CopperOre","DE9D65",false,"rock4_copper","rock4_copper_frac","MineRock_Copper"),
            new LayerDefinition(LayerKind.Root,LayerCategory.Special,"Ancient roots","Древние корни","Uralte Wurzeln","Sap","91D97B",false,"YggdrasilRoot"),
            new LayerDefinition(LayerKind.Skull,LayerCategory.Special,"Giant skulls","Черепа великанов","Riesenschädel","Softtissue","D0B5E7",false,"giant_skull","giant_skull_frac","giant_brain","giant_brain_frac"),
            new LayerDefinition(LayerKind.Tin,LayerCategory.Ore,"Tin","Олово","Zinn","TinOre","CBD2D7",false,"MineRock_Tin","Pickable_Tin"),
            new LayerDefinition(LayerKind.Silver,LayerCategory.Ore,"Silver","Серебро","Silber","SilverOre","B1D7EE",false,"silvervein","silvervein_frac"),
            new LayerDefinition(LayerKind.Obsidian,LayerCategory.Ore,"Obsidian","Обсидиан","Obsidian","Obsidian","A4A6C0",false,"MineRock_Obsidian","Pickable_Obsidian"),
            new LayerDefinition(LayerKind.Raspberry,LayerCategory.Plants,"Raspberries","Малина","Himbeeren","Raspberry","E78799",false,"RaspberryBush"),
            new LayerDefinition(LayerKind.Blueberry,LayerCategory.Plants,"Blueberries","Черника","Blaubeeren","Blueberries","9AB5F3",false,"BlueberryBush"),
            new LayerDefinition(LayerKind.Cloudberry,LayerCategory.Plants,"Cloudberries","Морошка","Moltebeeren","Cloudberry","F3C96F",false,"CloudberryBush"),
            new LayerDefinition(LayerKind.Mushroom,LayerCategory.Plants,"Mushrooms","Грибы","Pilze","Mushroom","EAA18E",false,"Pickable_Mushroom"),
            new LayerDefinition(LayerKind.YellowMushroom,LayerCategory.Plants,"Yellow mushrooms","Жёлтые грибы","Gelbe Pilze","MushroomYellow","E9D369",false,"Pickable_Mushroom_yellow"),
            new LayerDefinition(LayerKind.BlueMushroom,LayerCategory.Plants,"Blue mushrooms","Синие грибы","Blaue Pilze","MushroomBlue","92C9F0",false,"Pickable_Mushroom_blue"),
            new LayerDefinition(LayerKind.JotunPuffs,LayerCategory.Plants,"Jotun puffs","Грибы йотунов","Jotunpilze","JotunPuffs","E8C387",false,"Pickable_Mushroom_JotunPuffs"),
            new LayerDefinition(LayerKind.Magecap,LayerCategory.Plants,"Magecaps","Магические грибы","Magierkappen","Magecap","9DDCED",false,"Pickable_Mushroom_Magecap"),
            new LayerDefinition(LayerKind.Thistle,LayerCategory.Plants,"Thistle","Чертополох","Disteln","Thistle","9BC5E5",false,"Pickable_Thistle"),
            new LayerDefinition(LayerKind.Burial,LayerCategory.Dungeon,"Burial chambers","Погребальные комнаты","Grabkammern",null,"C6BAA8",true,"Crypt2","Crypt3","Crypt4","HalfBurried_ForestCrypt"),
            new LayerDefinition(LayerKind.SunkenCrypt,LayerCategory.Dungeon,"Sunken crypts","Затонувшие склепы","Versunkene Krypten",null,"96BC95",true,"SunkenCrypt1","SunkenCrypt2","SunkenCrypt3","SunkenCrypt4"),
            new LayerDefinition(LayerKind.FrostCave,LayerCategory.Dungeon,"Frost caves","Ледяные пещеры","Frosthöhlen",null,"B1DBF3",true,"MountainCave01","MountainCave02"),
            new LayerDefinition(LayerKind.InfestedMine,LayerCategory.Dungeon,"Infested mines","Заражённые шахты","Verseuchte Minen",null,"BCA6E5",true,"Mistlands_DvergrTownEntrance1","Mistlands_DvergrTownEntrance2"),
            new LayerDefinition(LayerKind.GoblinVillage,LayerCategory.Settlement,"Fuling villages","Деревни гоблинов","Fuling-Dörfer",null,"E3C47C",true,"GoblinCamp1","GoblinCamp2","GoblinCamp2_1"),
            new LayerDefinition(LayerKind.Dvergr,LayerCategory.Settlement,"Dvergr sites","Поселения двергов","Dvergr-Siedlungen",null,"9BD4DB",true,"Mistlands_GuardTower1_new","Mistlands_GuardTower2_new","Mistlands_GuardTower3_new","Mistlands_Lighthouse1_new","Mistlands_Excavation1","Mistlands_Excavation2","Mistlands_Excavation3","Mistlands_Harbour1"),
            new LayerDefinition(LayerKind.GreydwarfNest,LayerCategory.Spawner,"Greydwarf nests","Гнёзда грейдворфов","Grauzwergnester",null,"B3CD91",false,"Spawner_GreydwarfNest"),
            new LayerDefinition(LayerKind.Surtling,LayerCategory.Spawner,"Surtling fire geysers","Гейзеры суртлингов","Surtling-Geysire",null,"F1A36B",true,"FireHole"),
            new LayerDefinition(LayerKind.BonePile,LayerCategory.Spawner,"Evil bone piles","Костяные груды","Knochenhaufen",null,"D4CBC0",false,"BonePileSpawner","BonePileSpawner_swamp"),
            new LayerDefinition(LayerKind.Trader,LayerCategory.Landmark,"Traders","Торговцы","Händler",null,"F2CE7A",true,"Vendor_BlackForest","Hildir_camp","BogWitch_Camp"),
            new LayerDefinition(LayerKind.Boss,LayerCategory.Landmark,"Boss sites","Алтари боссов","Boss-Altäre",null,"EB9B91",true,"Eikthyrnir","GDKing","Bonemass","Dragonqueen","GoblinKing","Mistlands_DvergrBossEntrance1","FaderLocation"),
            new LayerDefinition(LayerKind.Fortress,LayerCategory.Settlement,"Charred fortresses","Обгоревшие крепости","Verkohlte Festungen",null,"E7A47D",true,"CharredFortress")
        };
        internal static readonly LayerKind[] Kinds=Definitions.Select(d=>d.Kind).ToArray();
        internal static readonly LayerCategory[] Categories=(LayerCategory[])Enum.GetValues(typeof(LayerCategory));
        private static readonly Dictionary<string,LayerKind> PrefabKinds=Definitions.SelectMany(d=>d.Prefabs.Select(p=>new{Prefab=p,d.Kind})).ToDictionary(p=>p.Prefab,p=>p.Kind,StringComparer.Ordinal);
        internal static bool Valid(LayerKind k)=>(int)k>=0&&(int)k<Definitions.Length;
        internal static LayerDefinition Get(LayerKind k)=>Definitions[(int)k];
        internal static bool TryKind(string name,out LayerKind kind)
        {
            kind=LayerKind.Copper;
            if(name==null)return false;
            if(name.EndsWith("(Clone)",StringComparison.Ordinal))name=name.Substring(0,name.Length-7).TrimEnd();
            return PrefabKinds.TryGetValue(name,out kind);
        }
        internal static IEnumerable<LayerKind> InCategory(LayerCategory category)=>Definitions.Where(d=>d.Category==category).Select(d=>d.Kind);
        internal static bool DefaultVisible(LayerKind kind)=>(int)kind<3;
    }
    internal sealed class ObservedPoint
    {
        internal readonly LayerKind Kind;
        internal readonly float X,Z;
        internal ObservedPoint(LayerKind kind,float x,float z){Kind=kind;X=x;Z=z;}
    }
    // Local spatial index; the 1m coordinate key also coalesces the intact
    // and fractured variants at the same position. No absence-based deletion.
    internal sealed class ObservedLayers
    {
        internal const int Limit=50000;
        private const int Cell=64;
        private readonly string directory;
        private readonly Action<string> warn;
        private readonly Dictionary<string,ObservedPoint> points=new Dictionary<string,ObservedPoint>(StringComparer.Ordinal);
        private readonly Dictionary<long,List<ObservedPoint>> cells=new Dictionary<long,List<ObservedPoint>>();
        private string scope,path;
        private bool dirty;
        internal ObservedLayers(string directory,Action<string> warn){this.directory=directory;this.warn=warn;}
        internal bool Ready=>path!=null;
        internal int Count=>points.Count;
        internal int Revision{get;private set;}
        private static bool Valid(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&Math.Abs(v)<=100000;
        private static int Sector(float v)=>(int)Math.Floor(v/Cell);
        private static long CellKey(int x,int z)=>((long)x<<32)|(uint)z;
        private static string Key(LayerKind kind,float x,float z)=>((int)kind)+":"+Math.Round(x,MidpointRounding.AwayFromZero)+":"+Math.Round(z,MidpointRounding.AwayFromZero);
        private bool Insert(LayerKind kind,float x,float z)
        {
            if(!LayerCatalog.Valid(kind)||!Valid(x)||!Valid(z)||points.Count>=Limit)return false;
            string key=Key(kind,x,z);
            if(points.ContainsKey(key))return false;
            var point=new ObservedPoint(kind,x,z);points.Add(key,point);
            long cell=CellKey(Sector(x),Sector(z));
            if(!cells.TryGetValue(cell,out var list))cells.Add(cell,list=new List<ObservedPoint>());
            list.Add(point);return true;
        }
        // Skull shell and brain can have slightly different transform origins.
        // Preserve the first known position rather than counting both as skulls.
        internal bool Observe(LayerKind kind,float x,float z)
        {
            if(!Ready||!Valid(x)||!Valid(z))return false;
            if(kind==LayerKind.Skull)
                foreach(var old in Query(x-8,z-8,x+8,z+8))
                    if(old.Kind==kind&&(old.X-x)*(old.X-x)+(old.Z-z)*(old.Z-z)<=64)return false;
            if(!Insert(kind,x,z))return false;
            dirty=true;Revision++;return true;
        }
        internal IEnumerable<ObservedPoint> Query(float x0,float z0,float x1,float z1)
        {
            if(!Valid(x0)||!Valid(z0)||!Valid(x1)||!Valid(z1)||x0>x1||z0>z1)yield break;
            // At world-scale zoom, walking every empty cell can be more
            // expensive than filtering the finite observed index.
            int a=Sector(x0),b=Sector(x1),c=Sector(z0),d=Sector(z1);
            if((long)(b-a+1)*(d-c+1)>cells.Count*2L)
            {
                foreach(var p in points.Values)if(p.X>=x0&&p.X<=x1&&p.Z>=z0&&p.Z<=z1)yield return p;
                yield break;
            }
            for(int x=a;x<=b;x++)for(int z=c;z<=d;z++)
                if(cells.TryGetValue(CellKey(x,z),out var list))
                    foreach(var p in list)if(p.X>=x0&&p.X<=x1&&p.Z>=z0&&p.Z<=z1)yield return p;
        }
        internal void Switch(string next)
        {
            if(scope==next)return;
            Flush();scope=next;path=null;points.Clear();cells.Clear();dirty=false;Revision++;
            if(string.IsNullOrEmpty(next))return;
            try
            {
                Directory.CreateDirectory(directory);
                using(var hash=SHA256.Create())
                    path=Path.Combine(directory,BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(next))).Replace("-","")+".tsv");
                if(!File.Exists(path))return;
                var culture=CultureInfo.InvariantCulture;
                foreach(var line in File.ReadLines(path))
                {
                    var p=line.Split('\t');
                    if(p.Length==3&&int.TryParse(p[0],out int k)&&float.TryParse(p[1],NumberStyles.Float,culture,out float x)&&float.TryParse(p[2],NumberStyles.Float,culture,out float z))
                        Insert((LayerKind)k,x,z);
                }
            }
            catch(Exception e){path=null;points.Clear();cells.Clear();warn("Observed layer storage unavailable: "+e.Message);}
        }
        internal void Flush()
        {
            if(!dirty||path==null)return;
            try
            {
                var culture=CultureInfo.InvariantCulture;string tmp=path+".tmp";
                File.WriteAllLines(tmp,points.Values.Select(p=>((int)p.Kind).ToString(culture)+"\t"+p.X.ToString("R",culture)+"\t"+p.Z.ToString("R",culture)));
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
                dirty=false;
            }
            catch(Exception e){warn("Cannot save observed layers: "+e.Message);}
        }
    }
}
