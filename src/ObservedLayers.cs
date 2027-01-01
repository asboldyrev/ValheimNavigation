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
    internal enum LayerKind { Copper=0, Root=1, Skull=2, Tin=3, Silver=4, Obsidian=5, Raspberry=6, Blueberry=7, Cloudberry=8, Mushroom=9, YellowMushroom=10, BlueMushroom=11, JotunPuffs=12, Magecap=13, Thistle=14, Burial=15, SunkenCrypt=16, FrostCave=17, InfestedMine=18, GoblinVillage=19, Dvergr=20, GreydwarfNest=21, Surtling=22, BonePile=23, Trader=24, Boss=25, Fortress=26, Fiddlehead=27, SmokePuff=28, Vineberry=29, Sulfur=30, Flametal=31, Proustite=32, Grausten=33, VoltureEgg=34, CharredSkull=35, Lingonberry=36, KaleSeeds=37, OatSeeds=38, Kale=39, GoldOre=40, Ice=41, Snowball=42, Dandelion=43, CarrotSeeds=44, TurnipSeeds=45, Barley=46, Flax=47, BogIron=48, DragonEgg=49, AshRuins=50, MorgenHole=51, NorthVillage=52, OatGranary=53, Timberwood=54, Ashwood=55, WildBeehive=56, MountainOnionChest=57, Poteitr=58, LootChest=59, LootBarrel=60, LootCrate=61, LootPot=62, FishPerch=63, FishPike=64, FishTuna=65, FishTetra=66, FishTroll=67, FishHerring=68, FishGrouper=69, FishCoralCod=70, FishAngler=71, FishSalmon=72, FishMagma=73, FishPuffer=74, MonsterSerpent=75, MonsterBonemaw=76 }
    internal enum LayerBiome { Meadows, BlackForest, Swamp, Mountains, Plains, Mistlands, Ashlands, DeepNorth, Shared, Storage, Ocean }
    internal enum LayerCategory { Ore, Special, Plants, Dungeon, Settlement, Spawner, Landmark, Storage, Fish, Monster }
    // Two independent words: the first new species straddles the original
    // 64-bit resource filter boundary. Never wrap high IDs onto old resources.
    internal readonly struct LayerFilterMask:IEquatable<LayerFilterMask>
    {
        internal readonly ulong Low,High;
        internal LayerFilterMask(ulong low,ulong high){Low=low;High=high;}
        internal bool IsEmpty=>Low==0&&High==0;
        public static implicit operator LayerFilterMask(ulong low)=>new LayerFilterMask(low,0);
        public static LayerFilterMask operator |(LayerFilterMask a,LayerFilterMask b)=>new LayerFilterMask(a.Low|b.Low,a.High|b.High);
        public static LayerFilterMask operator &(LayerFilterMask a,LayerFilterMask b)=>new LayerFilterMask(a.Low&b.Low,a.High&b.High);
        public static bool operator ==(LayerFilterMask a,LayerFilterMask b)=>a.Equals(b);
        public static bool operator !=(LayerFilterMask a,LayerFilterMask b)=>!a.Equals(b);
        public bool Equals(LayerFilterMask other)=>Low==other.Low&&High==other.High;
        public override bool Equals(object obj)=>obj is LayerFilterMask m&&Equals(m);
        public override int GetHashCode()=>Low.GetHashCode()^High.GetHashCode();
        public override string ToString()=>Low.ToString("X16")+":"+High.ToString("X16");
    }
    internal sealed class LayerDefinition
    {
        internal readonly LayerKind Kind;
        internal readonly LayerCategory Category;
        internal readonly string En,Ru,De,Item,Color;
        internal readonly string[] Prefabs;
        internal readonly bool Location;
        // Keep the 1.1.0 granary config key when broadening its display name.
        internal string ConfigKey=>Kind==LayerKind.OatGranary?"Oat seed granaries":En;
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
            new LayerDefinition(LayerKind.Fortress,LayerCategory.Settlement,"Charred fortresses","Обгоревшие крепости","Verkohlte Festungen",null,"E7A47D",true,"CharredFortress"),
            new LayerDefinition(LayerKind.Fiddlehead,LayerCategory.Plants,"Fiddleheads","Папоротник","Farnspitzen","Fiddleheadfern","7FBF83",false,"Pickable_Fiddlehead"),
            new LayerDefinition(LayerKind.SmokePuff,LayerCategory.Plants,"Smoke puffs","Дымные грибы","Rauchpilze","MushroomSmokePuff","DDBA95",false,"Pickable_SmokePuff"),
            new LayerDefinition(LayerKind.Vineberry,LayerCategory.Plants,"Vineberries","Виноградные ягоды","Rebenbeeren","Vineberry","A9C477",false,"VineAsh"),
            new LayerDefinition(LayerKind.Sulfur,LayerCategory.Special,"Sulfur","Сера","Schwefel","SulfurStone","E7D05D",false,"Pickable_SulfurRock"),
            new LayerDefinition(LayerKind.Flametal,LayerCategory.Ore,"Flametal ore","Огнеметаллическая руда","Flammenmetallerz","FlametalOreNew","F09B5A",false,"LeviathanLava"),
            new LayerDefinition(LayerKind.Proustite,LayerCategory.Special,"Proustite rocks","Камни с пруститом","Proustitgestein","ProustitePowder","EA837C",false,"UnstableLavaRock"),
            new LayerDefinition(LayerKind.Grausten,LayerCategory.Special,"Grausten stones","Камни граустена","Grausten-Steine","Grausten","B0A4A0",false,"Pickable_Ashstone"),
            new LayerDefinition(LayerKind.VoltureEgg,LayerCategory.Special,"Volture eggs","Яйца стервулканника","Volture-Eier","VoltureEgg","EBD6A5",false,"Pickable_VoltureEgg"),
            new LayerDefinition(LayerKind.CharredSkull,LayerCategory.Special,"Charred skulls","Обгоревшие черепа","Verkohlte Schädel","Charredskull","BCAE98",false,"Pickable_Charredskull"),
            new LayerDefinition(LayerKind.Lingonberry,LayerCategory.Plants,"Lingonberries","Брусника","Preiselbeeren","Lingonberry","E88C99",false,"LingonberryBush"),
            new LayerDefinition(LayerKind.KaleSeeds,LayerCategory.Plants,"Kale seeds","Семена капусты","Grünkohlsamen","KaleSeeds","83CB94",false,"Pickable_SeedKale"),
            new LayerDefinition(LayerKind.OatSeeds,LayerCategory.Plants,"Oat plants","Овёс","Haferpflanzen","OatSeeds","E6CF9C",false,"Pickable_Oat"),
            new LayerDefinition(LayerKind.Kale,LayerCategory.Plants,"Kale","Капуста","Grünkohl","Kale","8FCA87",false,"Pickable_Kale"),
            new LayerDefinition(LayerKind.GoldOre,LayerCategory.Ore,"Petrified tissue","Окаменевшая ткань","Versteinertes Gewebe","GoldOre","E9C07C",false,"goldvein","goldvein_frac","TrollFrost_Dead","TrollFrost_Frac"),
            new LayerDefinition(LayerKind.Ice,LayerCategory.Special,"Ice deposits","Лёд","Eisvorkommen","Ice","A5DDF2",false,"IcePond_rock","IcePond_rock_frac"),
            new LayerDefinition(LayerKind.Snowball,LayerCategory.Special,"Snowballs","Снежки","Schneebälle","Snowball","E6F3FD",false,"Pickable_Snowball"),
            new LayerDefinition(LayerKind.Dandelion,LayerCategory.Plants,"Dandelions","Одуванчики","Löwenzahn","Dandelion","F0D15D",false,"Pickable_Dandelion"),
            new LayerDefinition(LayerKind.CarrotSeeds,LayerCategory.Plants,"Carrot seeds","Семена моркови","Karottensamen","CarrotSeeds","E5E5D3",false,"Pickable_SeedCarrot"),
            new LayerDefinition(LayerKind.TurnipSeeds,LayerCategory.Plants,"Turnip seeds","Семена репы","Rübensamen","TurnipSeeds","E5D46F",false,"Pickable_SeedTurnip"),
            new LayerDefinition(LayerKind.Barley,LayerCategory.Plants,"Barley","Ячмень","Gerste","Barley","E7C77B",false,"Pickable_Barley"),
            new LayerDefinition(LayerKind.Flax,LayerCategory.Plants,"Flax","Лён","Flachs","Flax","9EBFF5",false,"Pickable_Flax"),
            new LayerDefinition(LayerKind.BogIron,LayerCategory.Ore,"Bog iron","Болотное железо","Raseneisenstein","IronScrap","A9B0B5",false,"Pickable_BogIronOre"),
            new LayerDefinition(LayerKind.DragonEgg,LayerCategory.Special,"Dragon eggs","Яйца дракона","Dracheneier","DragonEgg","C7A7E5",false,"Pickable_DragonEgg"),
            new LayerDefinition(LayerKind.AshRuins,LayerCategory.Settlement,"Ashlands ruins","Руины Пепельных земель","Aschlandruinen",null,"C9A88D",true,"CharredTowerRuins1","CharredTowerRuins1_dvergr","CharredTowerRuins2"),
            new LayerDefinition(LayerKind.MorgenHole,LayerCategory.Dungeon,"Morgen holes","Логова моргенов","Morgenhöhlen",null,"BD9CB2",true,"MorgenHole1","MorgenHole2","MorgenHole3"),
            new LayerDefinition(LayerKind.NorthVillage,LayerCategory.Settlement,"Northern villages","Северные деревни","Norddörfer",null,"C4C8D9",true,"NorthVillage"),
            new LayerDefinition(LayerKind.OatGranary,LayerCategory.Storage,"Oat and poteitr seed barrels","Бочки с семенами овса и картофеля","Fässer mit Hafer- und Poteitrsamen","OatSeeds","E9D1A4",false,"loot_deepNorth_Granary"),
            // Retired tree IDs 54 and 55: never reuse IDs or reinterpret old records.
            new LayerDefinition(LayerKind.Timberwood,LayerCategory.Special,"Timber trees","Северная древесина (деревья)","Timberbäume",null,"AFC9C0",false),
            new LayerDefinition(LayerKind.Ashwood,LayerCategory.Special,"Scorched trees","Обугленные деревья","Verkohlte Bäume",null,"BCA48E",false),
            new LayerDefinition(LayerKind.WildBeehive,LayerCategory.Special,"Wild beehives","Дикие ульи","Wilde Bienenstöcke","QueenBee","EBC76A",false,"Beehive"),
            new LayerDefinition(LayerKind.MountainOnionChest,LayerCategory.Storage,"Mountain chests (onion seeds)","Горные сундуки (семена лука)","Gebirgstruhen (Zwiebelsamen)","OnionSeeds","E1C28E",false,"TreasureChest_mountains"),
            new LayerDefinition(LayerKind.Poteitr,LayerCategory.Plants,"Poteitr crops","Картофель (посадки)","Poteitr-Pflanzen","Poteitr","C6BA8F",false,"Pickable_Poteitr"),
            // Fixed world loot only. Exclude player storage, buried chests and mobile cargo.
            new LayerDefinition(LayerKind.LootChest,LayerCategory.Storage,"Other loot chests","Прочие сундуки","Weitere Beutetruhen",null,"EAC28C",false,"TreasureChest_ashland_stone","TreasureChest_blackforest","TreasureChest_charredfortress","TreasureChest_deepnorth_village","TreasureChest_dvergr_loose_stone","TreasureChest_dvergrtower","TreasureChest_dvergrtown","TreasureChest_fCrypt","TreasureChest_forestcrypt","TreasureChest_forestcrypt_hildir","TreasureChest_heath","TreasureChest_heath_hildir","TreasureChest_meadows","TreasureChest_meadows_01","TreasureChest_meadows_02","TreasureChest_meadows_combat","TreasureChest_morkhalla","TreasureChest_mountaincave","TreasureChest_mountaincave_hildir","TreasureChest_plains_stone","TreasureChest_plainsfortress_hildir","TreasureChest_sunkencrypt","TreasureChest_swamp","TreasureChest_trollcave","loot_chest_stone","loot_chest_wood","Morkhalla_ChestAncient"),
            new LayerDefinition(LayerKind.LootBarrel,LayerCategory.Storage,"Other loot barrels","Прочие бочки","Weitere Beutefässer",null,"C9A779",false,"loot_deepNorth_TimberHall","dvergrprops_barrel"),
            new LayerDefinition(LayerKind.LootCrate,LayerCategory.Storage,"Loot crates","Ящики с добычей","Beutekisten",null,"B8C6D9",false,"dvergrprops_crate","dvergrprops_crate_ashlands","dvergrprops_crate_long"),
            new LayerDefinition(LayerKind.LootPot,LayerCategory.Storage,"Ancient pots","Древние сосуды","Uralte Gefäße",null,"EDA78B",false,"ashland_pot1_green","ashland_pot1_red","ashland_pot2_green","ashland_pot2_red","ashland_pot3_green","ashland_pot3_red"),
            // Live kinds have item icons but no persistent resource prefab aliases.
            new LayerDefinition(LayerKind.FishPerch,LayerCategory.Fish,"Perch","Окунь","Barsch","Fish1","79B5FF",false),
            new LayerDefinition(LayerKind.FishPike,LayerCategory.Fish,"Pike","Щука","Hecht","Fish2","79B5FF",false),
            new LayerDefinition(LayerKind.FishTuna,LayerCategory.Fish,"Tuna","Тунец","Thunfisch","Fish3","79B5FF",false),
            new LayerDefinition(LayerKind.FishTetra,LayerCategory.Fish,"Tetra","Тетра","Tetra","Fish4_cave","79B5FF",false),
            new LayerDefinition(LayerKind.FishTroll,LayerCategory.Fish,"Trollfish","Тролль-рыба","Trollfisch","Fish5","79B5FF",false),
            new LayerDefinition(LayerKind.FishHerring,LayerCategory.Fish,"Giant herring","Гигантская сельдь","Riesenhering","Fish6","79B5FF",false),
            new LayerDefinition(LayerKind.FishGrouper,LayerCategory.Fish,"Grouper","Групер","Zackenbarsch","Fish7","79B5FF",false),
            new LayerDefinition(LayerKind.FishCoralCod,LayerCategory.Fish,"Coral cod","Коралловая треска","Korallendorsch","Fish8","79B5FF",false),
            new LayerDefinition(LayerKind.FishAngler,LayerCategory.Fish,"Anglerfish","Удильщик","Anglerfisch","Fish9","79B5FF",false),
            new LayerDefinition(LayerKind.FishSalmon,LayerCategory.Fish,"Northern salmon","Северный лосось","Nordlachs","Fish10","79B5FF",false),
            new LayerDefinition(LayerKind.FishMagma,LayerCategory.Fish,"Magmafish","Магмовая рыба","Magmafisch","Fish11","79B5FF",false),
            new LayerDefinition(LayerKind.FishPuffer,LayerCategory.Fish,"Pufferfish","Рыба-фугу","Kugelfisch","Fish12","79B5FF",false),
            new LayerDefinition(LayerKind.MonsterSerpent,LayerCategory.Monster,"Serpent","Змей","Seeschlange","TrophySerpent","FF524A",false),
            new LayerDefinition(LayerKind.MonsterBonemaw,LayerCategory.Monster,"Bonemaw","Костегрыз","Knochenmaul","TrophyBonemawSerpent","FF524A",false)
        };
        internal static readonly LayerKind[] Kinds=Definitions.Where(d=>!Retired(d.Kind)).Select(d=>d.Kind).ToArray();
        internal static readonly LayerBiome[] Biomes=((LayerBiome[])Enum.GetValues(typeof(LayerBiome))).OrderBy(b=>b==LayerBiome.Ocean?8:b==LayerBiome.Shared?9:b==LayerBiome.Storage?10:(int)b).ToArray();
        internal static readonly LayerCategory[] Categories=(LayerCategory[])Enum.GetValues(typeof(LayerCategory));
        internal static readonly LayerKind[] FishKinds=Kinds.Where(IsFish).ToArray();
        internal static readonly LayerFilterMask FishMask=FishKinds.Aggregate(default(LayerFilterMask),(m,k)=>m|Bit(k));
        internal static readonly LayerKind[] MonsterKinds=Kinds.Where(IsMonster).ToArray();
        internal static readonly LayerFilterMask MonsterMask=MonsterKinds.Aggregate(default(LayerFilterMask),(m,k)=>m|Bit(k));
        internal static readonly LayerFilterMask LiveMask=FishMask|MonsterMask;
        internal static readonly LayerFilterMask StaticMask=Kinds.Where(Persisted).Aggregate(default(LayerFilterMask),(m,k)=>m|Bit(k));
        private static readonly Dictionary<string,LayerKind> FishPrefabs=Definitions.Where(d=>d.Category==LayerCategory.Fish).ToDictionary(d=>d.Item,d=>d.Kind,StringComparer.Ordinal);
        private static readonly Dictionary<string,LayerKind> PrefabKinds=Definitions.Where(d=>!Retired(d.Kind)).SelectMany(d=>d.Prefabs.Select(p=>new{Prefab=p,d.Kind})).ToDictionary(p=>p.Prefab,p=>p.Kind,StringComparer.Ordinal);
        internal static bool Retired(LayerKind kind)=>kind==LayerKind.Timberwood||kind==LayerKind.Ashwood;
        internal static bool Valid(LayerKind k)=>(int)k>=0&&(int)k<Definitions.Length&&!Retired(k);
        internal static LayerDefinition Get(LayerKind k)=>Definitions[(int)k];
        internal static bool IsFish(LayerKind k)=>Valid(k)&&Get(k).Category==LayerCategory.Fish;
        internal static bool IsMonster(LayerKind k)=>Valid(k)&&Get(k).Category==LayerCategory.Monster;
        internal static bool IsLive(LayerKind k)=>IsFish(k)||IsMonster(k);
        internal static bool Persisted(LayerKind k)=>Valid(k)&&!IsLive(k);
        internal static bool TryMonsterKind(string name,out LayerKind kind)
        {
            kind=LayerKind.MonsterSerpent;
            if(name==null)return false;
            if(name.EndsWith("(Clone)",StringComparison.Ordinal))name=name.Substring(0,name.Length-7).TrimEnd();
            switch(name)
            {
                case "Serpent":return true;
                case "BonemawSerpent":kind=LayerKind.MonsterBonemaw;return true;
                default:return false;
            }
        }
        internal static bool TryFishKind(string name,out LayerKind kind)
        {
            kind=LayerKind.FishPerch;
            if(name==null)return false;
            if(name.EndsWith("(Clone)",StringComparison.Ordinal))name=name.Substring(0,name.Length-7).TrimEnd();
            return FishPrefabs.TryGetValue(name,out kind);
        }
        internal static bool TryKind(string name,out LayerKind kind)
        {
            kind=LayerKind.Copper;
            if(name==null)return false;
            if(name.EndsWith("(Clone)",StringComparison.Ordinal))name=name.Substring(0,name.Length-7).TrimEnd();
            return PrefabKinds.TryGetValue(name,out kind);
        }
        internal static IEnumerable<LayerKind> InCategory(LayerCategory category)=>Definitions.Where(d=>Valid(d.Kind)&&d.Category==category).Select(d=>d.Kind);
        // One home group per kind; storage is a single group across all biomes.
        internal static LayerBiome Biome(LayerKind kind)
        {
            switch(kind)
            {
                case LayerKind.OatGranary:case LayerKind.MountainOnionChest:case LayerKind.LootChest:
                case LayerKind.LootBarrel:case LayerKind.LootCrate:case LayerKind.LootPot:return LayerBiome.Storage;
                case LayerKind.Raspberry:case LayerKind.Dandelion:case LayerKind.WildBeehive:return LayerBiome.Meadows;
                case LayerKind.Copper:case LayerKind.Tin:case LayerKind.Blueberry:case LayerKind.CarrotSeeds:case LayerKind.Burial:case LayerKind.GreydwarfNest:return LayerBiome.BlackForest;
                case LayerKind.TurnipSeeds:case LayerKind.BogIron:case LayerKind.SunkenCrypt:case LayerKind.Surtling:return LayerBiome.Swamp;
                case LayerKind.Silver:case LayerKind.Obsidian:case LayerKind.DragonEgg:case LayerKind.FrostCave:return LayerBiome.Mountains;
                case LayerKind.Cloudberry:case LayerKind.Barley:case LayerKind.Flax:case LayerKind.GoblinVillage:return LayerBiome.Plains;
                case LayerKind.Root:case LayerKind.Skull:case LayerKind.JotunPuffs:case LayerKind.Magecap:case LayerKind.InfestedMine:case LayerKind.Dvergr:return LayerBiome.Mistlands;
                case LayerKind.Fiddlehead:case LayerKind.SmokePuff:case LayerKind.Vineberry:case LayerKind.Sulfur:
                case LayerKind.Flametal:case LayerKind.Proustite:case LayerKind.Grausten:case LayerKind.VoltureEgg:case LayerKind.CharredSkull:
                case LayerKind.Fortress:case LayerKind.AshRuins:case LayerKind.MorgenHole:return LayerBiome.Ashlands;
                case LayerKind.Lingonberry:case LayerKind.KaleSeeds:case LayerKind.OatSeeds:case LayerKind.Kale:case LayerKind.GoldOre:
                case LayerKind.Ice:case LayerKind.Snowball:case LayerKind.NorthVillage:case LayerKind.Poteitr:return LayerBiome.DeepNorth;
                case LayerKind.FishTuna:case LayerKind.FishCoralCod:case LayerKind.MonsterSerpent:return LayerBiome.Ocean;
                case LayerKind.FishTetra:return LayerBiome.Mountains;
                case LayerKind.FishTroll:return LayerBiome.BlackForest;
                case LayerKind.FishHerring:return LayerBiome.Swamp;
                case LayerKind.FishGrouper:return LayerBiome.Plains;
                case LayerKind.FishAngler:return LayerBiome.Mistlands;
                case LayerKind.FishSalmon:return LayerBiome.DeepNorth;
                case LayerKind.FishMagma:case LayerKind.MonsterBonemaw:return LayerBiome.Ashlands;
                default:return LayerBiome.Shared;
            }
        }
        internal static IEnumerable<LayerKind> InBiome(LayerBiome biome)=>InBiome(biome,Biome);
        internal static IEnumerable<LayerKind> InBiome(LayerBiome biome,Func<LayerKind,LayerBiome> home)=>Definitions.Where(d=>Valid(d.Kind)&&home(d.Kind)==biome)
            .OrderBy(d=>d.Category==LayerCategory.Plants?0:d.Category==LayerCategory.Ore?1:d.Category==LayerCategory.Special?2:3)
            .Select(d=>d.Kind);
        // Group by all natural habitats, not the current fish position.
        internal static LayerBiome FishHome(IEnumerable<LayerBiome> habitats)
        {
            var distinct=habitats.Distinct().ToArray();
            return distinct.Length==1?distinct[0]:LayerBiome.Shared;
        }
        internal static LayerFilterMask Bit(LayerKind kind)
        {
            int id=(int)kind;
            return !Valid(kind)||id>=128?default: id<64?new LayerFilterMask(1UL<<id,0):new LayerFilterMask(0,1UL<<(id-64));
        }
        internal static bool Enabled(LayerFilterMask mask,LayerKind kind)=>!(mask&Bit(kind)).IsEmpty;
        internal static bool DefaultVisible(LayerKind kind)=>(int)kind<3;
    }
    internal enum ResourceState { Unknown=0, Available=1, Picked=2, Depleted=3 }
    internal static class ResourceAvailability
    {
        internal static bool SupportsAutomatic(LayerKind kind)
        {
            if(!LayerCatalog.Valid(kind))return false;
            var category=LayerCatalog.Get(kind).Category;
            return category==LayerCategory.Ore||category==LayerCategory.Plants||
                kind==LayerKind.GreydwarfNest||kind==LayerKind.BonePile||
                kind==LayerKind.Sulfur||kind==LayerKind.Proustite||kind==LayerKind.Grausten||kind==LayerKind.VoltureEgg||
                kind==LayerKind.CharredSkull||kind==LayerKind.Ice||kind==LayerKind.Snowball||kind==LayerKind.DragonEgg||kind==LayerKind.WildBeehive||
                kind==LayerKind.LootCrate||kind==LayerKind.LootPot;
        }
        internal static bool Valid(ResourceState state)=>(int)state>=0&&(int)state<=3;
        internal static bool Visible(ObservedPoint point,bool showDepleted)=>showDepleted||point.State!=ResourceState.Depleted;
        internal static bool Inactive(ObservedPoint point)=>point.State==ResourceState.Picked||point.State==ResourceState.Depleted;
    }
    internal sealed class ObservedPoint
    {
        internal readonly LayerKind Kind;
        internal readonly float X,Z;
        internal readonly int LiveId; // Runtime-only native instance identity; zero for fixed resources.
        internal readonly float Health,MaxHealth;
        internal ResourceState AutomaticState;
        internal bool ManualDepleted;
        internal long CheckedUtcTicks;
        internal ResourceState State=>ManualDepleted?ResourceState.Depleted:AutomaticState;
        internal ObservedPoint(LayerKind kind,float x,float z,int liveId=0,float health=float.NaN,float maxHealth=float.NaN){Kind=kind;X=x;Z=z;LiveId=liveId;Health=health;MaxHealth=maxHealth;}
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
        private bool dirty,stateDirty;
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
            if(!LayerCatalog.Persisted(kind)||!Valid(x)||!Valid(z)||points.Count>=Limit)return false;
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
            =>Observe(kind,x,z,ResourceState.Unknown,out _);
        internal bool Observe(LayerKind kind,float x,float z,ResourceState state,out ObservedPoint point)
        {
            point=null;
            if(!Ready||!LayerCatalog.Persisted(kind)||!Valid(x)||!Valid(z)||!ResourceAvailability.Valid(state))return false;
            string key=Key(kind,x,z);
            bool added=false;
            if(!points.TryGetValue(key,out point))
            {
                if(kind==LayerKind.Skull)
                    foreach(var old in Query(x-8,z-8,x+8,z+8))
                        if(old.Kind==kind&&(old.X-x)*(old.X-x)+(old.Z-z)*(old.Z-z)<=64){point=old;break;}
                if(point==null)
                {
                    if(!Insert(kind,x,z))return false;
                    point=points[key];dirty=true;Revision++;added=true;
                }
            }
            if(state!=ResourceState.Unknown)SetAutomatic(point,state);
            return added;
        }
        internal bool Contains(ObservedPoint p)=>Ready&&p!=null&&points.TryGetValue(Key(p.Kind,p.X,p.Z),out var actual)&&ReferenceEquals(p,actual);
        internal bool SetAutomatic(ObservedPoint p,ResourceState state)
        {
            // Unknown is not evidence that a known resource changed state.
            if(!Contains(p)||!ResourceAvailability.Valid(state)||state==ResourceState.Unknown||!ResourceAvailability.SupportsAutomatic(p.Kind))return false;
            long now=DateTime.UtcNow.Ticks;
            bool changed=p.AutomaticState!=state;
            if(changed||p.CheckedUtcTicks==0||now-p.CheckedUtcTicks>=TimeSpan.TicksPerMinute*10||now<p.CheckedUtcTicks)
            {
                p.CheckedUtcTicks=now;stateDirty=true;
            }
            if(changed){p.AutomaticState=state;Revision++;}
            return changed;
        }
        internal bool SetManual(ObservedPoint p,bool depleted)
        {
            if(!Contains(p)||p.ManualDepleted==depleted)return false;
            p.ManualDepleted=depleted;stateDirty=true;Revision++;Flush();return true;
        }
        // Keep the original three-column TSV readable by older versions.
        // Availability metadata is an independently atomic sidecar.
        internal bool RestoreAvailability(ObservedPoint point)
        {
            if(!Contains(point)||point.State!=ResourceState.Depleted)return false;
            point.ManualDepleted=false;
            if(point.AutomaticState==ResourceState.Depleted)
            {point.AutomaticState=ResourceState.Unknown;point.CheckedUtcTicks=0;}
            stateDirty=true;Revision++;Flush();return true;
        }
        private void LoadStates()
        {
            string file=path+".state";
            if(!File.Exists(file))return;
            try
            {
                var culture=CultureInfo.InvariantCulture;
                foreach(var line in File.ReadLines(file))
                {
                    var p=line.Split('\t');
                    if(p.Length!=6||!int.TryParse(p[0],out int k)||!LayerCatalog.Valid((LayerKind)k)||
                       !float.TryParse(p[1],NumberStyles.Float,culture,out float x)||!float.TryParse(p[2],NumberStyles.Float,culture,out float z)||
                       !Valid(x)||!Valid(z)||!int.TryParse(p[3],out int status)||!ResourceAvailability.Valid((ResourceState)status)||
                       !bool.TryParse(p[4],out bool manual)||!long.TryParse(p[5],out long ticks)||
                       !points.TryGetValue(Key((LayerKind)k,x,z),out var point))continue;
                    point.AutomaticState=ResourceAvailability.SupportsAutomatic(point.Kind)?(ResourceState)status:ResourceState.Unknown;
                    point.ManualDepleted=manual;point.CheckedUtcTicks=ticks>=0&&ticks<=DateTime.MaxValue.Ticks?ticks:0;
                }
            }
            catch(Exception e){warn("Cannot load observed availability: "+e.Message);}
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
            Flush();scope=next;path=null;points.Clear();cells.Clear();dirty=stateDirty=false;Revision++;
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
                LoadStates();
            }
            catch(Exception e){path=null;points.Clear();cells.Clear();warn("Observed layer storage unavailable: "+e.Message);}
        }
        internal void Flush()
        {
            if((!dirty&&!stateDirty)||path==null)return;
            try
            {
                var culture=CultureInfo.InvariantCulture;
                string Coordinates(ObservedPoint p)=>((int)p.Kind).ToString(culture)+"\t"+p.X.ToString("R",culture)+"\t"+p.Z.ToString("R",culture);
                if(dirty)
                {
                    WriteAtomic(path,points.Values.Select(Coordinates));dirty=false;
                }
                if(stateDirty)
                {
                    WriteAtomic(path+".state",points.Values.Where(p=>p.AutomaticState!=ResourceState.Unknown||p.ManualDepleted)
                        .Select(p=>Coordinates(p)+"\t"+((int)p.AutomaticState).ToString(culture)+"\t"+p.ManualDepleted+"\t"+p.CheckedUtcTicks.ToString(culture)));
                    stateDirty=false;
                }
            }
            catch(Exception e){warn("Cannot save observed layers: "+e.Message);}
        }
        private static void WriteAtomic(string file,IEnumerable<string> lines)
        {
            string tmp=file+".tmp";File.WriteAllLines(tmp,lines);
            if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
        }
    }
}

