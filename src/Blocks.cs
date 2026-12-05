using System;
using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;

namespace TheseOldBones
{
    /// <summary>A small geode in the colour of its host rock. Right-click it with a hammer to crack it open.</summary>
    public class BlockGeode : Block
    {
        public static readonly (string code, int weight)[] Loot =
        {
            ("fossil-ammonite", 20), ("fossil-leaf", 15), ("fossil-fern", 12), ("fossil-trilobite", 12),
            ("fossil-shell", 12), ("fossil-feather", 10), ("fossil-fish", 8), ("fossil-beetle", 5),
            ("game:clearquartz", 6)
        };

        WorldInteraction[] interactions;

        public override void OnLoaded(ICoreAPI api)
        {
            base.OnLoaded(api);
            if (api.Side != EnumAppSide.Client) return;
            interactions = ObjectCacheUtil.GetOrCreate(api, "tobHammerInteractions", () =>
            {
                var hammers = new List<ItemStack>();
                foreach (var item in api.World.Items)
                {
                    if (item?.Code != null && item.Tool == EnumTool.Hammer) hammers.Add(new ItemStack(item));
                }
                return new[] { new WorldInteraction { ActionLangCode = "theseoldbones:blockhelp-crack", MouseButton = EnumMouseButton.Right, Itemstacks = hammers.ToArray() } };
            });
        }

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
            if (slot?.Itemstack?.Collectible?.Tool != EnumTool.Hammer) return base.OnBlockInteractStart(world, byPlayer, blockSel);

            var pos = blockSel.Position;
            world.PlaySoundAt(new AssetLocation("game:sounds/block/rock-break-pickaxe"), pos.X + 0.5, pos.Y + 0.3, pos.Z + 0.5, byPlayer, true, 16, 1f);
            if (world.Side == EnumAppSide.Client)
            {
                (byPlayer as IClientPlayer)?.TriggerFpAnimation(EnumHandInteract.HeldItemAttack);
                return true;
            }

            world.SpawnCubeParticles(pos, pos.ToVec3d().Add(0.5, 0.25, 0.5), 0.6f, 16, 0.6f, byPlayer);
            world.BlockAccessor.SetBlock(0, pos);
            slot.Itemstack.Collectible.DamageItem(world, byPlayer.Entity, slot);

            var stack = RollLoot(world);
            if (stack != null) world.SpawnItemEntity(stack, pos.ToVec3d().Add(0.5, 0.3, 0.5));
            return true;
        }

        public static ItemStack RollLoot(IWorldAccessor world)
        {
            int total = 0;
            foreach (var l in Loot) total += l.weight;
            int r = world.Rand.Next(total);
            foreach (var l in Loot)
            {
                r -= l.weight;
                if (r >= 0) continue;
                var loc = l.code.Contains(":") ? new AssetLocation(l.code) : new AssetLocation(TheseOldBonesMod.Domain, l.code);
                Item item = world.GetItem(loc);
                if (item == null) return null;
                var stack = new ItemStack(item, item.Code.Domain == "game" ? 1 + world.Rand.Next(3) : 1);
                if (item is ItemFossil) stack.Attributes.SetString("quality", world.Rand.NextDouble() < 0.6 ? "pristine" : "fine");
                return stack;
            }
            return null;
        }

        public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
        {
            return (interactions ?? Array.Empty<WorldInteraction>()).Append(base.GetPlacedBlockInteractionHelp(world, selection, forPlayer));
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            dsc.AppendLine(Lang.Get("theseoldbones:geode-help"));
        }
    }

    /// <summary>Long-forgotten pottery. Smash it (break it or right-click it) to find ancient seeds and sometimes a pottery schematic.</summary>
    public class BlockAncientPot : Block
    {
        public static readonly string[] SeedTypes = { "frigid", "cold", "cool", "temperate", "warm", "hot" };

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            if (world.Side == EnumAppSide.Server)
            {
                world.BlockAccessor.BreakBlock(blockSel.Position, byPlayer);
            }
            return true;
        }

        public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
        {
            var drops = new List<ItemStack>();
            var rand = world.Rand;
            int kinds = 1 + rand.Next(2);
            int first = rand.Next(SeedTypes.Length);
            for (int i = 0; i < kinds; i++)
            {
                // a second kind is never the same as the first
                var seed = world.GetItem(new AssetLocation(TheseOldBonesMod.Domain, "ancientseeds-" + SeedTypes[(first + i * (1 + rand.Next(SeedTypes.Length - 1))) % SeedTypes.Length]));
                if (seed != null) drops.Add(new ItemStack(seed, 1 + rand.Next(3)));
            }
            if (rand.NextDouble() < 0.35)
            {
                var sch = world.GetItem(new AssetLocation(TheseOldBonesMod.Domain, "potteryschematic-" + TheseOldBonesMod.SchematicTypes[rand.Next(TheseOldBonesMod.SchematicTypes.Length)]));
                if (sch != null) drops.Add(new ItemStack(sch));
            }
            return drops.ToArray();
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            dsc.AppendLine(Lang.Get("theseoldbones:pot-help"));
        }
    }
}
