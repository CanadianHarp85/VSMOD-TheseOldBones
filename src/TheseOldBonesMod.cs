using System;
using System.Linq;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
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
        /// <summary>Multiplies every species' chancePerChunk (from its skeleton file).</summary>
        public float SkeletonFrequency = 1f;
        /// <summary>How far (blocks) prospecting with a fossil and paper can sense a skeleton.</summary>
        public int ProspectRange = 400;
        /// <summary>Chance per chunk column that a buried ancient pot generates.</summary>
        public float PotChancePerChunk = 0.03f;
        /// <summary>Growth speed multiplier for ancient crops inside their thriving temperature range.</summary>
        public float ThriveGrowthSpeed = 1.6f;
        /// <summary>Growth speed multiplier outside the thriving range (but above/below damage limits).</summary>
        public float OutsideGrowthSpeed = 0.75f;
        /// <summary>Rock voxels that may remain before a fossil counts as freed.</summary>
        public int RockVoxelsLeftToFinish = 4;
        /// <summary>Share of the rock that may remain when the last crust falls away on its own.</summary>
        public float RockFractionLeftToFinish = 0.2f;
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
            api.RegisterBlockClass("TobFossilBone", typeof(BlockFossilBone));
            api.RegisterBlockEntityClass("TobFossilBone", typeof(BEFossilBone));
            api.RegisterBlockClass("TobSkeletonMount", typeof(BlockSkeletonMount));
            api.RegisterBlockEntityClass("TobSkeletonMount", typeof(BESkeletonMount));
            api.RegisterItemClass("TobFossilPart", typeof(ItemFossilPart));
            api.RegisterItemClass("TobFossilReplica", typeof(ItemFossilReplica));
            api.RegisterItemClass("TobFossilSketch", typeof(ItemFossilSketch));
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

        public override void AssetsFinalize(ICoreAPI api)
        {
            var stick = api.World.GetItem(new AssetLocation("game", "stick"));
            if (stick == null || api.World.GetItem(new AssetLocation("game", "firestarter")) is not ItemFirestarter firestarter)
                return;

            stick.StorageFlags |= EnumItemStorageFlags.Offhand;
            var existing = stick.CollectibleBehaviors;
            var behaviors = new CollectibleBehavior[existing.Length + 1];
            behaviors[0] = new StickFirestarting(stick, firestarter);
            Array.Copy(existing, 0, behaviors, 1, existing.Length);
            stick.CollectibleBehaviors = behaviors;
        }

        public override void StartServerSide(ICoreServerAPI sapi)
        {
            sapi.Event.DidBreakBlock += OnDidBreakBlock;
            new FossilWorldGen().Init(sapi);
            sapi.Event.RegisterGameTickListener(_ => UpdateHeldKnowledge(sapi), 2000);
            RegisterCommands(sapi);
        }

        public override void Dispose()
        {
            if (api != null) api.Event.MatchesRecipe -= OnMatchesRecipe;
            harmony?.UnpatchAll(Domain);
            harmony = null;
        }

        public static string KnowsKey(string type) => Domain + ":knows-" + type;
        public static string HeldKey(string species, string part) => Domain + ":held-" + species + "-" + part;

        /// <summary>Holding a real fossil part teaches you its shape, so you can clay-form a copy of it.</summary>
        void UpdateHeldKnowledge(ICoreServerAPI sapi)
        {
            foreach (IServerPlayer p in sapi.World.AllOnlinePlayers)
            {
                if (p?.Entity == null || p.ConnectionState != EnumClientState.Playing) continue;
                foreach (var slot in new[] { p.InventoryManager?.ActiveHotbarSlot, p.Entity.LeftHandItemSlot })
                {
                    var st = slot?.Itemstack;
                    if (!(st?.Collectible is ItemFossilPart)) continue;
                    string species = st.Attributes.GetString("species"), part = st.Attributes.GetString("part");
                    if (species == null || part == null) continue;
                    string key = HeldKey(species, part);
                    if (p.Entity.WatchedAttributes.GetBool(key)) continue;
                    p.Entity.WatchedAttributes.SetBool(key, true);
                    p.Entity.WatchedAttributes.MarkPathDirty(key);
                    p.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(p.LanguageCode, "theseoldbones:msg-learnedshape", FossilNames.Part(part), FossilNames.Species(species)), EnumChatType.Notification);
                }
            }
        }

        void RegisterCommands(ICoreServerAPI sapi)
        {
            var parsers = sapi.ChatCommands.Parsers;
            sapi.ChatCommands.Create("tob")
                .WithDescription("These Old Bones tools")
                .RequiresPrivilege(Privilege.gamemode)
                .RequiresPlayer()
                .BeginSubCommand("spawn")
                    .WithDescription("Bury a whole skeleton in a block of rock in front of you: /tob spawn [species] [rock]")
                    .WithArgs(parsers.OptionalWord("species"), parsers.OptionalWord("rock"))
                    .HandleWith(args =>
                    {
                        string species = args[0] as string ?? "raptor";
                        string rock = args[1] as string ?? "limestone";
                        var model = SkeletonModel.Get(sapi, species);
                        if (model == null) return TextCommandResult.Error("Unknown species. Known: " + string.Join(", ", SkeletonModel.All(sapi).Keys));
                        if (!AllRocks.Contains(rock)) return TextCommandResult.Error("Unknown rock. Use one of: " + string.Join(", ", AllRocks));
                        var plr = args.Caller.Player;
                        var facing = BlockFacing.HorizontalFromYaw(plr.Entity.Pos.Yaw);
                        var origin = plr.Entity.Pos.AsBlockPos.AddCopy(facing, 3);
                        if (facing == BlockFacing.WEST) origin.X -= model.SX / SkeletonModel.VPB;
                        if (facing == BlockFacing.NORTH) origin.Z -= model.SX / SkeletonModel.VPB;
                        int rot = facing == BlockFacing.EAST || facing == BlockFacing.WEST ? 0 : 1;
                        int n = FossilWorldGen.PlaceForCommand(sapi, model, origin, rot, rock);
                        return TextCommandResult.Success("Buried a " + FossilNames.Species(species) + " (" + n + " fossil blocks) in " + rock + ".");
                    })
                .EndSubCommand()
                .BeginSubCommand("parts")
                    .WithDescription("Give yourself every part of a skeleton: /tob parts [species]")
                    .WithArgs(parsers.OptionalWord("species"))
                    .HandleWith(args =>
                    {
                        string species = args[0] as string ?? "raptor";
                        var model = SkeletonModel.Get(sapi, species);
                        if (model == null) return TextCommandResult.Error("Unknown species.");
                        var item = sapi.World.GetItem(new AssetLocation(Domain, "fossilpart"));
                        foreach (var part in model.Parts)
                        {
                            var st = new ItemStack(item);
                            st.Attributes.SetString("species", species); st.Attributes.SetString("part", part); st.Attributes.SetString("quality", "pristine");
                            if (!args.Caller.Player.InventoryManager.TryGiveItemstack(st, true)) sapi.World.SpawnItemEntity(st, args.Caller.Player.Entity.Pos.XYZ);
                        }
                        return TextCommandResult.Success("Gave " + model.Parts.Length + " parts.");
                    })
                .EndSubCommand();
        }

        public static string RequiredSchematic(AssetLocation code)
        {
            if (code == null || code.Domain != Domain) return null;
            string first = code.FirstCodePart();
            return SchematicTypes.Contains(first) ? first : null;
        }

        private bool OnMatchesRecipe(IPlayer player, IRecipeBase recipe, ItemSlot[] ingredients)
        {
            if (!(recipe is ClayFormingRecipe cr) || player?.Entity == null) return true;
            var outStack = cr.Output?.ResolvedItemstack;
            if (outStack?.Collectible is ItemFossilReplica)
            {
                if (player.WorldData?.CurrentGameMode == EnumGameMode.Creative) return true;
                return player.Entity.WatchedAttributes.GetBool(HeldKey(outStack.Attributes.GetString("species"), outStack.Attributes.GetString("part")));
            }
            var code = outStack?.Collectible?.Code ?? cr.Output?.Code;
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
