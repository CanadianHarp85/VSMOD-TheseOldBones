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
    public static class FossilNames
    {
        public static string Species(string species)
        {
            string key = "theseoldbones:species-" + species;
            string s = Lang.Get(key);
            return s == key ? species : s;
        }
        public static string Part(string part)
        {
            string key = "theseoldbones:part-" + part;
            string s = Lang.Get(key);
            return s == key ? part : s;
        }
    }

    /// <summary>Shared rendering of a single skeleton part as a little voxel model.</summary>
    public static class PartMeshes
    {
        public static Block MountBlock(ICoreAPI api) => api.World.GetBlock(new AssetLocation(TheseOldBonesMod.Domain, "skeletonmount-north"));

        public static TextureAtlasPosition Tex(ICoreClientAPI capi, string code)
        {
            var b = MountBlock(capi);
            return b == null ? null : capi.BlockTextureAtlas.GetPosition(b, code);
        }

        /// <summary>Mesh of one part, scaled to fit in a block (for items).</summary>
        public static MeshData ItemMesh(ICoreClientAPI capi, string species, string part, string texCode)
        {
            var model = SkeletonModel.Get(capi, species);
            if (model == null) return null;
            int pi = model.PartIndex(part);
            if (pi < 0) return null;
            byte want = (byte)(pi + 1);
            int x0 = int.MaxValue, y0 = int.MaxValue, z0 = int.MaxValue, x1 = -1, y1 = -1, z1 = -1;
            for (int x = 0; x < model.SX; x++)
                for (int y = 0; y < model.SY; y++)
                    for (int z = 0; z < model.SZ; z++)
                    {
                        if (model.At(x, y, z) != want) continue;
                        x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); z0 = Math.Min(z0, z);
                        x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); z1 = Math.Max(z1, z);
                    }
            if (x1 < 0) return null;
            int sx = x1 - x0 + 1, sy = y1 - y0 + 1, sz = z1 - z0 + 1;
            float vs = 0.95f / Math.Max(sx, Math.Max(sy, sz));
            var tex = Tex(capi, texCode);
            if (tex == null) return null;
            var off = new Vec3f(0.5f - sx * vs / 2, 0, 0.5f - sz * vs / 2);
            return VoxelMesher.Build((x, y, z) => model.At(x + x0, y + y0, z + z0) == want ? (byte)1 : (byte)0, sx, sy, sz, vs, off, m => tex);
        }

        public static void Render(ICoreClientAPI capi, ItemStack stack, string texCode, ref ItemRenderInfo renderinfo)
        {
            string species = stack.Attributes.GetString("species"), part = stack.Attributes.GetString("part");
            if (species == null || part == null) return;
            var cache = ObjectCacheUtil.GetOrCreate(capi, "tobPartMeshes", () => new Dictionary<string, MultiTextureMeshRef>());
            string key = species + "/" + part + "/" + texCode;
            if (!cache.TryGetValue(key, out var meshref))
            {
                var mesh = ItemMesh(capi, species, part, texCode);
                cache[key] = meshref = mesh == null ? null : capi.Render.UploadMultiTextureMesh(mesh);
            }
            if (meshref != null) renderinfo.ModelRef = meshref;
        }
    }

    /// <summary>A real fossil bone (one part of a skeleton). Species and part are stack attributes.</summary>
    public class ItemFossilPart : Item
    {
        public override void OnBeforeRender(ICoreClientAPI capi, ItemStack itemstack, EnumItemRenderTarget target, ref ItemRenderInfo renderinfo)
        {
            PartMeshes.Render(capi, itemstack, "bone", ref renderinfo);
            base.OnBeforeRender(capi, itemstack, target, ref renderinfo);
        }

        public override string GetHeldItemName(ItemStack itemStack)
        {
            string species = itemStack.Attributes.GetString("species"), part = itemStack.Attributes.GetString("part");
            if (species == null || part == null) return base.GetHeldItemName(itemStack);
            string q = itemStack.Attributes.GetString("quality");
            string name = Lang.Get("theseoldbones:fossilpart-name", FossilNames.Species(species), FossilNames.Part(part));
            return q == null ? name : Lang.Get("theseoldbones:quality-" + q) + " " + name;
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            dsc.AppendLine(Lang.Get("theseoldbones:fossilpart-help"));
        }
    }

    /// <summary>A clay copy of a part (raw or fired). Fired ones can stand in for a missing bone on a mount.</summary>
    public class ItemFossilReplica : Item
    {
        bool Fired => Variant["state"] == "fired";

        public override void OnBeforeRender(ICoreClientAPI capi, ItemStack itemstack, EnumItemRenderTarget target, ref ItemRenderInfo renderinfo)
        {
            PartMeshes.Render(capi, itemstack, Fired ? "firedclay" : "rawclay", ref renderinfo);
            base.OnBeforeRender(capi, itemstack, target, ref renderinfo);
        }

        public override string GetHeldItemName(ItemStack itemStack)
        {
            string species = itemStack.Attributes.GetString("species"), part = itemStack.Attributes.GetString("part");
            if (species == null || part == null) return base.GetHeldItemName(itemStack);
            return Lang.Get(Fired ? "theseoldbones:replica-fired-name" : "theseoldbones:replica-raw-name", FossilNames.Species(species), FossilNames.Part(part));
        }

        public override void OnCreatedByCrafting(ItemSlot[] allInputslots, ItemSlot outputSlot, IRecipeBase byRecipe)
        {
            base.OnCreatedByCrafting(allInputslots, outputSlot, byRecipe);
            foreach (var s in allInputslots)
            {
                if (s?.Itemstack?.Collectible is ItemFossilSketch)
                {
                    outputSlot.Itemstack.Attributes.SetString("species", s.Itemstack.Attributes.GetString("species"));
                    outputSlot.Itemstack.Attributes.SetString("part", s.Itemstack.Attributes.GetString("part"));
                }
            }
        }

        // Baking keeps which bone this is (vanilla smelting would forget the attributes)
        public override bool CanSmelt(IWorldAccessor world, ISlotProvider cookingSlotsProvider, ItemStack inputStack, ItemStack outputStack)
        {
            if (Fired) return false;
            var props = GetCombustibleProperties(world, inputStack, null);
            return props?.SmeltedStack?.ResolvedItemstack != null && outputStack == null;
        }

        public override void DoSmelt(IWorldAccessor world, ISlotProvider cookingSlotsProvider, ItemSlot inputSlot, ItemSlot outputSlot)
        {
            if (!CanSmelt(world, cookingSlotsProvider, inputSlot.Itemstack, outputSlot.Itemstack)) return;
            var fired = GetCombustibleProperties(world, inputSlot.Itemstack, null).SmeltedStack.ResolvedItemstack.Clone();
            fired.StackSize = 1;
            fired.Attributes.SetString("species", inputSlot.Itemstack.Attributes.GetString("species"));
            fired.Attributes.SetString("part", inputSlot.Itemstack.Attributes.GetString("part"));
            outputSlot.Itemstack = fired;
            inputSlot.TakeOut(1);
            inputSlot.MarkDirty();
            outputSlot.MarkDirty();
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            dsc.AppendLine(Lang.Get(Fired ? "theseoldbones:replica-fired-help" : "theseoldbones:replica-raw-help"));
        }
    }

    /// <summary>A charcoal sketch of a missing bone. Craft it with clay to get a raw clay copy.</summary>
    public class ItemFossilSketch : Item
    {
        public override string GetHeldItemName(ItemStack itemStack)
        {
            string species = itemStack.Attributes.GetString("species"), part = itemStack.Attributes.GetString("part");
            if (species == null || part == null) return base.GetHeldItemName(itemStack);
            return Lang.Get("theseoldbones:sketch-name", FossilNames.Species(species), FossilNames.Part(part));
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            dsc.AppendLine(Lang.Get("theseoldbones:sketch-help"));
        }
    }
}
