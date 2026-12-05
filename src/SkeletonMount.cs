using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace TheseOldBones
{
    /// <summary>
    /// A display mount. Right-click it with fossil parts (or fired clay copies) and each one snaps into its
    /// place on the full-size skeleton. Paper + charcoal sketches a missing part once only a few are missing.
    /// </summary>
    public class BlockSkeletonMount : Block
    {
        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            if (world.BlockAccessor.GetBlockEntity(blockSel.Position) is BESkeletonMount be)
            {
                return be.OnInteract(byPlayer);
            }
            return base.OnBlockInteractStart(world, byPlayer, blockSel);
        }

        public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
        {
            return new[]
            {
                new WorldInteraction { ActionLangCode = "theseoldbones:blockhelp-mount-add", MouseButton = EnumMouseButton.Right },
                new WorldInteraction { ActionLangCode = "theseoldbones:blockhelp-mount-sketch", MouseButton = EnumMouseButton.Right },
                new WorldInteraction { ActionLangCode = "theseoldbones:blockhelp-mount-take", MouseButton = EnumMouseButton.Right, HotKeyCode = "shift" },
            }.Append(base.GetPlacedBlockInteractionHelp(world, selection, forPlayer));
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            dsc.AppendLine(Lang.Get("theseoldbones:mount-help"));
        }
    }

    public class BESkeletonMount : BlockEntity
    {
        public string Species;
        // part -> "real" or "clay"
        readonly Dictionary<string, string> mounted = new Dictionary<string, string>();
        readonly Dictionary<string, string> quality = new Dictionary<string, string>();
        readonly List<string> order = new List<string>();
        MeshData mesh;

        public int MountedCount => mounted.Count;

        float YRotation()
        {
            string side = Block?.Variant?["side"] ?? "north";
            switch (side)
            {
                case "east": return GameMath.PIHALF * 3; // matches vanilla horizontal orientation convention
                case "south": return GameMath.PI;
                case "west": return GameMath.PIHALF;
                default: return 0;
            }
        }

        public bool OnInteract(IPlayer byPlayer)
        {
            var world = Api.World;
            var active = byPlayer.InventoryManager.ActiveHotbarSlot;
            var off = byPlayer.Entity.LeftHandItemSlot;
            var stack = active?.Itemstack;

            // Take the last part back
            if (byPlayer.Entity.Controls.ShiftKey && stack == null)
            {
                if (order.Count == 0) return true;
                if (Api.Side == EnumAppSide.Server)
                {
                    string part = order[order.Count - 1];
                    var st = MakeStack(part);
                    order.RemoveAt(order.Count - 1); mounted.Remove(part); quality.Remove(part);
                    if (order.Count == 0) Species = null;
                    if (st != null && !byPlayer.InventoryManager.TryGiveItemstack(st, true)) world.SpawnItemEntity(st, Pos.ToVec3d().Add(0.5, 1, 0.5));
                    MarkDirty(true);
                }
                return true;
            }

            // Sketch a missing part: paper in one hand, charcoal in the other
            if (IsPaper(stack) && IsCharcoal(off?.Itemstack) || IsCharcoal(stack) && IsPaper(off?.Itemstack))
            {
                if (Api.Side == EnumAppSide.Server) TrySketch(byPlayer, active, off);
                return true;
            }

            if (stack == null) return false;
            string kind = stack.Collectible is ItemFossilPart ? "real" : (stack.Collectible is ItemFossilReplica && stack.Collectible.Variant["state"] == "fired" ? "clay" : null);
            if (kind == null)
            {
                if (stack.Collectible is ItemFossilReplica) Error(byPlayer, "theseoldbones:error-mount-unfired");
                return false;
            }
            string species = stack.Attributes.GetString("species"), partName = stack.Attributes.GetString("part");
            if (species == null || partName == null) return true;
            if (Species != null && Species != species) { Error(byPlayer, "theseoldbones:error-mount-species"); return true; }
            if (mounted.ContainsKey(partName)) { Error(byPlayer, "theseoldbones:error-mount-has"); return true; }

            if (Api.Side == EnumAppSide.Server)
            {
                Species = species;
                mounted[partName] = kind;
                if (kind == "real") quality[partName] = stack.Attributes.GetString("quality", "fine");
                order.Add(partName);
                active.TakeOut(1);
                active.MarkDirty();
                world.PlaySoundAt(new AssetLocation("game:sounds/block/rock-hit-pickaxe"), Pos.X + 0.5, Pos.Y + 1, Pos.Z + 0.5, null, true, 12, 0.6f);
                var model = SkeletonModel.Get(Api, Species);
                if (model != null && mounted.Count == model.Parts.Length)
                    (byPlayer as IServerPlayer)?.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL((byPlayer as IServerPlayer).LanguageCode, "theseoldbones:msg-complete", FossilNames.Species(Species)), EnumChatType.Notification);
                MarkDirty(true);
            }
            return true;
        }

        static bool IsPaper(ItemStack s) => s?.Collectible?.Code != null && s.Collectible.FirstCodePart() == "paper";
        static bool IsCharcoal(ItemStack s) => s?.Collectible?.Code != null && s.Collectible.Code.Path == "charcoal";

        void Error(IPlayer p, string key)
        {
            (Api as ICoreClientAPI)?.TriggerIngameError(this, "mount", Lang.Get(key));
        }

        void TrySketch(IPlayer byPlayer, ItemSlot a, ItemSlot b)
        {
            var sp = byPlayer as IServerPlayer;
            var model = SkeletonModel.Get(Api, Species);
            if (model == null) { sp?.SendIngameError("nosketch", Lang.GetL(sp.LanguageCode, "theseoldbones:error-sketch-empty")); return; }
            var missing = model.Parts.Where(p => !mounted.ContainsKey(p)).ToList();
            if (missing.Count == 0) { sp?.SendIngameError("nosketch", Lang.GetL(sp.LanguageCode, "theseoldbones:error-sketch-complete")); return; }
            if (missing.Count > 5) { sp?.SendIngameError("nosketch", Lang.GetL(sp.LanguageCode, "theseoldbones:error-sketch-toomany", missing.Count)); return; }

            var sketch = new ItemStack(Api.World.GetItem(new AssetLocation(TheseOldBonesMod.Domain, "fossilsketch")));
            sketch.Attributes.SetString("species", Species);
            sketch.Attributes.SetString("part", missing[0]);
            a.TakeOut(1); a.MarkDirty();
            b.TakeOut(1); b.MarkDirty();
            if (!byPlayer.InventoryManager.TryGiveItemstack(sketch, true)) Api.World.SpawnItemEntity(sketch, Pos.ToVec3d().Add(0.5, 1, 0.5));
            Api.World.PlaySoundAt(new AssetLocation("game:sounds/effect/writing"), Pos.X + 0.5, Pos.Y + 1, Pos.Z + 0.5, null, true, 8);
            sp?.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(sp.LanguageCode, "theseoldbones:msg-sketched", FossilNames.Part(missing[0])), EnumChatType.Notification);
        }

        ItemStack MakeStack(string part)
        {
            Item item = mounted[part] == "real"
                ? Api.World.GetItem(new AssetLocation(TheseOldBonesMod.Domain, "fossilpart"))
                : Api.World.GetItem(new AssetLocation(TheseOldBonesMod.Domain, "fossilreplica-fired"));
            if (item == null) return null;
            var st = new ItemStack(item);
            st.Attributes.SetString("species", Species);
            st.Attributes.SetString("part", part);
            if (quality.TryGetValue(part, out var q)) st.Attributes.SetString("quality", q);
            return st;
        }

        public override void OnBlockBroken(IPlayer byPlayer = null)
        {
            if (Api.Side == EnumAppSide.Server)
            {
                foreach (var part in order.ToArray())
                {
                    var st = MakeStack(part);
                    if (st != null) Api.World.SpawnItemEntity(st, Pos.ToVec3d().Add(0.5, 0.5, 0.5));
                }
            }
            base.OnBlockBroken(byPlayer);
        }

        public override void ToTreeAttributes(ITreeAttribute tree)
        {
            base.ToTreeAttributes(tree);
            if (Species != null) tree.SetString("species", Species);
            tree.SetString("order", string.Join(",", order));
            tree.SetString("kinds", string.Join(",", order.Select(p => mounted[p])));
            tree.SetString("quality", string.Join(",", order.Select(p => quality.TryGetValue(p, out var q) ? q : "")));
        }

        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
        {
            base.FromTreeAttributes(tree, worldAccessForResolve);
            Species = tree.GetString("species");
            order.Clear(); mounted.Clear(); quality.Clear();
            var o = (tree.GetString("order") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            var k = (tree.GetString("kinds") ?? "").Split(',');
            var q = (tree.GetString("quality") ?? "").Split(',');
            for (int i = 0; i < o.Length; i++)
            {
                order.Add(o[i]);
                mounted[o[i]] = i < k.Length ? k[i] : "real";
                if (i < q.Length && q[i] != "") quality[o[i]] = q[i];
            }
            mesh = null;
            if (Api?.Side == EnumAppSide.Client) MarkDirty(true);
        }

        public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
        {
            if (Species != null && mounted.Count > 0)
            {
                if (mesh == null) mesh = GenMesh(Api as ICoreClientAPI);
                if (mesh != null) mesher.AddMeshData(mesh);
            }
            return false; // also draw the plinth itself
        }

        MeshData GenMesh(ICoreClientAPI capi)
        {
            var model = SkeletonModel.Get(capi, Species);
            if (model == null) return null;
            var tBone = capi.BlockTextureAtlas.GetPosition(Block, "bone");
            var tClay = capi.BlockTextureAtlas.GetPosition(Block, "firedclay");
            var kindByIndex = new string[model.Parts.Length + 1];
            for (int i = 0; i < model.Parts.Length; i++) mounted.TryGetValue(model.Parts[i], out kindByIndex[i + 1]);
            float vs = 1f / SkeletonModel.VPB;
            // the skeleton stands on top of the plinth, centred over this block
            var off = new Vec3f(0.5f - model.SX * vs / 2f, 0.25f, 0.5f - model.SZ * vs / 2f);
            var m = VoxelMesher.Build((x, y, z) =>
            {
                byte v = model.At(x, y, z);
                return v != 0 && kindByIndex[v] != null ? v : (byte)0;
            }, model.SX, model.SY, model.SZ, vs, off, v => kindByIndex[v] == "real" ? tBone : tClay);
            m.Rotate(new Vec3f(0.5f, 0, 0.5f), 0, YRotation(), 0);
            return m;
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            base.GetBlockInfo(forPlayer, dsc);
            var model = SkeletonModel.Get(Api, Species);
            if (model == null) { dsc.AppendLine(Lang.Get("theseoldbones:mount-empty")); return; }
            dsc.AppendLine(Lang.Get("theseoldbones:mount-status", FossilNames.Species(Species), mounted.Count, model.Parts.Length));
            var missing = model.Parts.Where(p => !mounted.ContainsKey(p)).Select(FossilNames.Part).ToList();
            if (missing.Count > 0) dsc.AppendLine(Lang.Get("theseoldbones:mount-missing", string.Join(", ", missing)));
        }
    }
}
