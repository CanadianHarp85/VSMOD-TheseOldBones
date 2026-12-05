using System;
using System.Linq;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace TheseOldBones
{
    public class TobConfig
    {
        /// <summary>Chance that breaking a sedimentary rock block drops a geode.</summary>
        public float GeodeChance = 0.01f;
        /// <summary>Chance that breaking any other (igneous/metamorphic) rock block drops a geode.</summary>
        public float GeodeChanceOtherRock = 0.004f;
        /// <summary>Chance per chunk column that a fossil skeleton generates.</summary>
        public float SkeletonChancePerChunk = 0.02f;
        /// <summary>Chance per chunk column that a buried ancient pot generates.</summary>
        public float PotChancePerChunk = 0.03f;
        /// <summary>Growth speed multiplier for ancient crops inside their thriving temperature range.</summary>
        public float ThriveGrowthSpeed = 1.6f;
        /// <summary>Growth speed multiplier outside the thriving range (but above/below damage limits).</summary>
        public float OutsideGrowthSpeed = 0.75f;
        /// <summary>Rock voxels that may remain before a fossil counts as freed.</summary>
        public int RockVoxelsLeftToFinish = 3;
    }

    public class TheseOldBonesMod : ModSystem
    {
        public const string Domain = "theseoldbones";
        public static TobConfig Config = new TobConfig();
        public static readonly string[] Sedimentary = { "chalk", "chert", "conglomerate", "limestone", "claystone", "sandstone", "shale" };
        public static readonly string[] AllRocks = { "andesite", "chalk", "chert", "conglomerate", "limestone", "claystone", "granite", "sandstone", "shale", "basalt", "peridotite", "phyllite", "slate", "bauxite" };
        public static readonly string[] SchematicTypes = { "amphora", "urn", "vase" };

        Harmony harmony;
        ICoreAPI api;

        public override void Start(ICoreAPI api)
        {
            this.api = api;
            api.RegisterBlockClass("TobFossilChunk", typeof(BlockFossilChunk));
            api.RegisterBlockEntityClass("TobFossilChunk", typeof(BEFossilChunk));
            api.RegisterBlockClass("TobGeode", typeof(BlockGeode));
            api.RegisterBlockClass("TobAncientPot", typeof(BlockAncientPot));
            api.RegisterItemClass("TobFossil", typeof(ItemFossil));
            api.RegisterItemClass("TobSchematic", typeof(ItemPotterySchematic));
            api.RegisterItemClass("TobAncientSeed", typeof(ItemAncientSeed));

            try
            {
                var cfg = api.LoadModConfig<TobConfig>("theseoldbones.json");
                if (cfg == null) api.StoreModConfig(Config, "theseoldbones.json"); else Config = cfg;
            }
            catch (Exception e)
            {
                api.Logger.Warning("[theseoldbones] Bad config, using defaults: " + e.Message);
            }

            // Only players who have read a schematic can clay-form its pottery
            api.Event.MatchesRecipe += OnMatchesRecipe;

            if (!Harmony.HasAnyPatches(Domain))
            {
                harmony = new Harmony(Domain);
                harmony.PatchAll(typeof(TheseOldBonesMod).Assembly);
            }
        }

        public override void StartServerSide(ICoreServerAPI sapi)
        {
            sapi.Event.DidBreakBlock += OnDidBreakBlock;
            new FossilWorldGen().Init(sapi);
        }

        public override void Dispose()
        {
            if (api != null) api.Event.MatchesRecipe -= OnMatchesRecipe;
            harmony?.UnpatchAll(Domain);
            harmony = null;
        }

        public static string KnowsKey(string type) => Domain + ":knows-" + type;

        public static string RequiredSchematic(AssetLocation code)
        {
            if (code == null || code.Domain != Domain) return null;
            string first = code.FirstCodePart();
            return SchematicTypes.Contains(first) ? first : null;
        }

        private bool OnMatchesRecipe(IPlayer player, IRecipeBase recipe, ItemSlot[] ingredients)
        {
            if (!(recipe is ClayFormingRecipe cr) || player?.Entity == null) return true;
            var code = cr.Output?.ResolvedItemstack?.Collectible?.Code ?? cr.Output?.Code;
            string needed = RequiredSchematic(code);
            if (needed == null) return true;
            if (player.WorldData?.CurrentGameMode == EnumGameMode.Creative) return true;
            return player.Entity.WatchedAttributes.GetBool(KnowsKey(needed));
        }

        private void OnDidBreakBlock(IServerPlayer byPlayer, int oldblockId, BlockSelection blockSel)
        {
            if (byPlayer == null || blockSel == null) return;
            var world = byPlayer.Entity.World;
            Block old = world.GetBlock(oldblockId);
            if (old?.Code == null || old.Code.Domain != "game" || old.FirstCodePart() != "rock") return;
            string rock = old.Variant["rock"];
            if (!AllRocks.Contains(rock)) return;
            float chance = Sedimentary.Contains(rock) ? Config.GeodeChance : Config.GeodeChanceOtherRock;
            if (world.Rand.NextDouble() >= chance) return;

            Block geode = world.GetBlock(new AssetLocation(Domain, "geode-" + rock));
            if (geode == null) return;
            world.SpawnItemEntity(new ItemStack(geode), blockSel.Position.ToVec3d().Add(0.5, 0.5, 0.5));
            byPlayer.SendMessage(0, Lang.GetL(byPlayer.LanguageCode, "theseoldbones:msg-geodefound"), EnumChatType.Notification);
        }
    }
}
