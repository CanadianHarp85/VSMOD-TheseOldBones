using System;
using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace TheseOldBones
{
    /// <summary>
    /// A lump of fossil-bearing rock. Place it on an anvil and strike it with a chisel to chip away
    /// the rock voxels (like knocking slag off an iron bloom) until only the fossil is left.
    /// </summary>
    public class BlockFossilChunk : Block
    {
        public static readonly string[] BoneTypes = { "skull", "vertebra", "rib", "femur", "tooth", "claw" };

        WorldInteraction[] interactions;

        public override void OnLoaded(ICoreAPI api)
        {
            base.OnLoaded(api);
            if (api.Side != EnumAppSide.Client) return;
            interactions = ObjectCacheUtil.GetOrCreate(api, "tobChiselInteractions", () =>
            {
                var chisels = new List<ItemStack>();
                foreach (var item in api.World.Items)
                {
                    if (item?.Code != null && item.Tool == EnumTool.Chisel) chisels.Add(new ItemStack(item));
                }
                return new[] { new WorldInteraction { ActionLangCode = "theseoldbones:blockhelp-chisel", MouseButton = EnumMouseButton.Right, Itemstacks = chisels.ToArray() } };
            });
        }

        public static bool IsAnvil(Block b)
        {
            if (b?.Code == null) return false;
            return b is BlockAnvil || b.FirstCodePart() == "anvil";
        }

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
            if (slot?.Itemstack?.Collectible?.Tool != EnumTool.Chisel) return base.OnBlockInteractStart(world, byPlayer, blockSel);

            if (!IsAnvil(world.BlockAccessor.GetBlock(blockSel.Position.DownCopy())))
            {
                (world.Api as ICoreClientAPI)?.TriggerIngameError(this, "needanvil", Lang.Get("theseoldbones:error-needanvil"));
                return true;
            }

            if (world.BlockAccessor.GetBlockEntity(blockSel.Position) is BEFossilChunk be)
            {
                if (world.Side == EnumAppSide.Client)
                {
                    (byPlayer as IClientPlayer)?.TriggerFpAnimation(EnumHandInteract.HeldItemAttack);
                }
                be.OnChisel(byPlayer, blockSel);
            }
            return true;
        }

        public override Cuboidf[] GetSelectionBoxes(IBlockAccessor blockAccessor, BlockPos pos)
        {
            if (blockAccessor.GetBlockEntity(pos) is BEFossilChunk be) return be.GetSelectionBoxes();
            return base.GetSelectionBoxes(blockAccessor, pos);
        }

        public override Cuboidf[] GetCollisionBoxes(IBlockAccessor blockAccessor, BlockPos pos)
        {
            return base.GetCollisionBoxes(blockAccessor, pos);
        }

        public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
        {
            var stack = new ItemStack(this);
            if (world.BlockAccessor.GetBlockEntity(pos) is BEFossilChunk be) be.WriteToStack(stack);
            return new[] { stack };
        }

        public override ItemStack OnPickBlock(IWorldAccessor world, BlockPos pos) => new ItemStack(this);

        public override string GetHeldItemName(ItemStack itemStack)
        {
            if (itemStack.Attributes.HasAttribute("vox")) return Lang.Get("theseoldbones:partially-worked", base.GetHeldItemName(itemStack));
            return base.GetHeldItemName(itemStack);
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            dsc.AppendLine(Lang.Get("theseoldbones:chunk-help"));
        }

        public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
        {
            return (interactions ?? Array.Empty<WorldInteraction>()).Append(base.GetPlacedBlockInteractionHelp(world, selection, forPlayer));
        }
    }

    public class BEFossilChunk : BlockEntity
    {
        public const int GX = 6, GY = 5, GZ = 6;
        const float VS = 2f / 16f;          // voxel size in blocks
        const float OX = 2f / 16f, OZ = 2f / 16f;

        // 0 empty, 1 rock, 2 fossil
        byte[] vox;
        string fossilType;
        int fossilInitial;
        MeshData mesh;

        static int Idx(int x, int y, int z) => (y * GZ + z) * GX + x;

        public override void Initialize(ICoreAPI api)
        {
            base.Initialize(api);
            if (vox == null && api.Side == EnumAppSide.Server) Generate(api.World.Rand);
        }

        public override void OnBlockPlaced(ItemStack byItemStack = null)
        {
            base.OnBlockPlaced(byItemStack);
            if (byItemStack != null && byItemStack.Attributes.HasAttribute("vox"))
            {
                vox = byItemStack.Attributes.GetBytes("vox");
                fossilType = byItemStack.Attributes.GetString("fossil");
                fossilInitial = byItemStack.Attributes.GetInt("fossilInitial");
                if (vox == null || vox.Length != GX * GY * GZ) vox = null;
            }
            if (vox == null) Generate(Api.World.Rand);
            MarkDirty(true);
        }

        public void WriteToStack(ItemStack stack)
        {
            if (vox == null || !IsWorked()) return;
            stack.Attributes.SetBytes("vox", vox);
            stack.Attributes.SetString("fossil", fossilType);
            stack.Attributes.SetInt("fossilInitial", fossilInitial);
        }

        bool IsWorked()
        {
            int rock = Count(1), fossil = Count(2);
            return fossil < fossilInitial || rock < initialRockEstimate;
        }
        int initialRockEstimate = int.MaxValue;

        int Count(byte mat)
        {
            int n = 0;
            if (vox == null) return 0;
            foreach (var b in vox) if (b == mat) n++;
            return n;
        }

        void Generate(Random rand)
        {
            vox = new byte[GX * GY * GZ];
            fossilType = BlockFossilChunk.BoneTypes[rand.Next(BlockFossilChunk.BoneTypes.Length)];
            double cx = (GX - 1) / 2.0, cz = (GZ - 1) / 2.0;
            for (int x = 0; x < GX; x++)
                for (int y = 0; y < GY; y++)
                    for (int z = 0; z < GZ; z++)
                    {
                        double d = Math.Pow((x - cx) / 2.9, 2) + Math.Pow((y - 1.4) / 3.0, 2) + Math.Pow((z - cz) / 2.9, 2);
                        if (d <= 1.0 + (rand.NextDouble() - 0.5) * 0.35 || y == 0 && d < 1.2) vox[Idx(x, y, z)] = 1;
                    }

            // Fossil: a short winding bone inside the lump, never touching the outer surface
            int fx = 2 + rand.Next(2), fy = 1 + rand.Next(2), fz = 2 + rand.Next(2);
            int want = 5 + rand.Next(4);
            for (int i = 0; i < 40 && Count(2) < want; i++)
            {
                if (IsInterior(fx, fy, fz)) vox[Idx(fx, fy, fz)] = 2;
                switch (rand.Next(5))
                {
                    case 0: fx++; break;
                    case 1: fx--; break;
                    case 2: fz++; break;
                    case 3: fz--; break;
                    default: fy += rand.Next(2) == 0 ? 1 : -1; break;
                }
                fx = GameMath.Clamp(fx, 1, GX - 2); fy = GameMath.Clamp(fy, 1, GY - 2); fz = GameMath.Clamp(fz, 1, GZ - 2);
            }
            if (Count(2) == 0) vox[Idx(2, 1, 2)] = 2;
            fossilInitial = Count(2);
            initialRockEstimate = Count(1);
        }

        bool IsInterior(int x, int y, int z)
        {
            if (x <= 0 || x >= GX - 1 || z <= 0 || z >= GZ - 1 || y < 1 || y >= GY - 1) return false;
            foreach (var f in BlockFacing.ALLFACES)
            {
                int nx = x + f.Normali.X, ny = y + f.Normali.Y, nz = z + f.Normali.Z;
                if (Get(nx, ny, nz) == 0) return false;
            }
            return true;
        }

        byte Get(int x, int y, int z)
        {
            if (x < 0 || y < 0 || z < 0 || x >= GX || y >= GY || z >= GZ) return 0;
            return vox[Idx(x, y, z)];
        }

        public Cuboidf[] GetSelectionBoxes()
        {
            if (vox == null) return new[] { new Cuboidf(0.125f, 0, 0.125f, 0.875f, 0.625f, 0.875f) };
            var list = new List<Cuboidf>();
            for (int x = 0; x < GX; x++)
                for (int y = 0; y < GY; y++)
                    for (int z = 0; z < GZ; z++)
                    {
                        if (vox[Idx(x, y, z)] == 0) continue;
                        list.Add(new Cuboidf(OX + x * VS, y * VS, OZ + z * VS, OX + (x + 1) * VS, (y + 1) * VS, OZ + (z + 1) * VS));
                    }
            if (list.Count == 0) list.Add(new Cuboidf(0.4f, 0, 0.4f, 0.6f, 0.1f, 0.6f));
            return list.ToArray();
        }

        Vec3i VoxelAt(BlockSelection sel)
        {
            var hit = sel.HitPosition;
            if (hit == null) return null;
            var n = sel.Face?.Normalf ?? new Vec3f(0, 1, 0);
            double px = hit.X - n.X * 0.01, py = hit.Y - n.Y * 0.01, pz = hit.Z - n.Z * 0.01;
            int x = (int)Math.Floor((px - OX) / VS), y = (int)Math.Floor(py / VS), z = (int)Math.Floor((pz - OZ) / VS);
            if (Get(x, y, z) != 0) return new Vec3i(x, y, z);
            // fall back: nearest non-empty voxel
            Vec3i best = null; double bd = double.MaxValue;
            for (int ix = 0; ix < GX; ix++)
                for (int iy = 0; iy < GY; iy++)
                    for (int iz = 0; iz < GZ; iz++)
                    {
                        if (vox[Idx(ix, iy, iz)] == 0) continue;
                        double d = Math.Pow(OX + (ix + 0.5) * VS - px, 2) + Math.Pow((iy + 0.5) * VS - py, 2) + Math.Pow(OZ + (iz + 0.5) * VS - pz, 2);
                        if (d < bd) { bd = d; best = new Vec3i(ix, iy, iz); }
                    }
            return bd < 0.02 ? best : null;
        }

        public void OnChisel(IPlayer byPlayer, BlockSelection sel)
        {
            if (vox == null) return;
            var world = Api.World;
            world.PlaySoundAt(new AssetLocation("game:sounds/block/rock-hit-pickaxe"), Pos.X + 0.5, Pos.Y + 0.3, Pos.Z + 0.5, byPlayer, true, 12, 0.6f);
            if (Api.Side != EnumAppSide.Server) return;

            var v = VoxelAt(sel);
            if (v == null) return;
            Strike(v, byPlayer);
        }

        /// <summary>Server side: one chisel strike on voxel v. Public so it can be tested without a client.</summary>
        public void Strike(Vec3i v, IPlayer byPlayer)
        {
            var world = Api.World;
            if (vox == null || Get(v.X, v.Y, v.Z) == 0) return;
            byte mat = vox[Idx(v.X, v.Y, v.Z)];
            var rand = world.Rand;

            SpawnChips(v, mat);

            if (mat == 1)
            {
                vox[Idx(v.X, v.Y, v.Z)] = 0;
                // Like knocking slag off a bloom, a good strike knocks loose neighbouring bits of rock too
                int extra = (rand.NextDouble() < 0.8 ? 1 : 0) + (rand.NextDouble() < 0.5 ? 1 : 0);
                var faces = BlockFacing.ALLFACES;
                int start = rand.Next(6);
                for (int i = 0; i < 6 && extra > 0; i++)
                {
                    var f = faces[(start + i) % 6];
                    int nx = v.X + f.Normali.X, ny = v.Y + f.Normali.Y, nz = v.Z + f.Normali.Z;
                    if (Get(nx, ny, nz) == 1) { vox[Idx(nx, ny, nz)] = 0; extra--; }
                }
            }
            else if (mat == 2)
            {
                vox[Idx(v.X, v.Y, v.Z)] = 0;
                (byPlayer as Vintagestory.API.Server.IServerPlayer)?.SendIngameError("chippedfossil", Lang.Get("theseoldbones:error-chipped"));
            }

            var slot = byPlayer?.InventoryManager?.ActiveHotbarSlot;
            if (slot?.Itemstack != null) slot.Itemstack.Collectible.DamageItem(world, byPlayer.Entity, slot);

            if (Count(1) <= TheseOldBonesMod.Config.RockVoxelsLeftToFinish)
            {
                Finish(byPlayer);
                return;
            }
            MarkDirty(true);
        }

        /// <summary>For tests: material at a voxel (0 empty, 1 rock, 2 fossil).</summary>
        public byte MaterialAt(int x, int y, int z) => vox == null ? (byte)0 : Get(x, y, z);

        void SpawnChips(Vec3i v, byte mat)
        {
            int color = mat == 2 ? ColorUtil.ToRgba(255, 205, 185, 150) : ColorUtil.ToRgba(255, 140, 135, 125);
            var props = new SimpleParticleProperties(4, 8, color,
                new Vec3d(Pos.X + OX + v.X * VS, Pos.Y + v.Y * VS, Pos.Z + OZ + v.Z * VS),
                new Vec3d(Pos.X + OX + (v.X + 1) * VS, Pos.Y + (v.Y + 1) * VS, Pos.Z + OZ + (v.Z + 1) * VS),
                new Vec3f(-1.5f, 0.5f, -1.5f), new Vec3f(1.5f, 2.5f, 1.5f), 0.8f, 1f, 0.15f, 0.35f, EnumParticleModel.Cube);
            Api.World.SpawnParticles(props);
        }

        void Finish(IPlayer byPlayer)
        {
            var world = Api.World;
            int left = Count(2);
            double frac = fossilInitial > 0 ? (double)left / fossilInitial : 0;
            var pos = Pos.ToVec3d().Add(0.5, 0.3, 0.5);
            world.PlaySoundAt(new AssetLocation("game:sounds/block/rock-break-pickaxe"), pos.X, pos.Y, pos.Z, null, true, 16, 1f);
            world.BlockAccessor.SetBlock(0, Pos);

            if (left == 0)
            {
                (byPlayer as Vintagestory.API.Server.IServerPlayer)?.SendIngameError("fossilruined", Lang.Get("theseoldbones:error-ruined"));
                world.SpawnItemEntity(new ItemStack(world.GetItem(new AssetLocation("game:bonemeal")) ?? world.GetItem(new AssetLocation("game:bone")), 1), pos);
                return;
            }

            Item fossil = world.GetItem(new AssetLocation(TheseOldBonesMod.Domain, "fossil-" + (fossilType ?? "vertebra")));
            if (fossil == null) return;
            var stack = new ItemStack(fossil);
            stack.Attributes.SetString("quality", ItemFossil.QualityFor(frac));
            world.SpawnItemEntity(stack, pos);
        }

        public override void ToTreeAttributes(ITreeAttribute tree)
        {
            base.ToTreeAttributes(tree);
            if (vox != null) tree.SetBytes("vox", vox);
            if (fossilType != null) tree.SetString("fossil", fossilType);
            tree.SetInt("fossilInitial", fossilInitial);
            tree.SetInt("rockInitial", initialRockEstimate == int.MaxValue ? -1 : initialRockEstimate);
        }

        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
        {
            base.FromTreeAttributes(tree, worldAccessForResolve);
            var b = tree.GetBytes("vox");
            if (b != null && b.Length == GX * GY * GZ) vox = b;
            fossilType = tree.GetString("fossil", fossilType);
            fossilInitial = tree.GetInt("fossilInitial", fossilInitial);
            int ri = tree.GetInt("rockInitial", -1);
            initialRockEstimate = ri < 0 ? int.MaxValue : ri;
            mesh = null;
            if (Api?.Side == EnumAppSide.Client) MarkDirty(true);
        }

        public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
        {
            if (vox == null) return false;
            if (mesh == null) mesh = GenMesh(Api as ICoreClientAPI);
            if (mesh == null) return false;
            mesher.AddMeshData(mesh);
            return true;
        }

        MeshData GenMesh(ICoreClientAPI capi)
        {
            if (capi == null) return null;
            var atlas = capi.BlockTextureAtlas;
            var tposRock = atlas.GetPosition(Block, "rock");
            var tposBone = atlas.GetPosition(Block, "bone");
            if (tposRock == null || tposBone == null) return null;

            var result = new MeshData(24, 36, false, true, true, true);
            float texSpan = 32f;
            for (int x = 0; x < GX; x++)
                for (int y = 0; y < GY; y++)
                    for (int z = 0; z < GZ; z++)
                    {
                        byte m = vox[Idx(x, y, z)];
                        if (m == 0) continue;
                        var tpos = m == 2 ? tposBone : tposRock;
                        foreach (var face in BlockFacing.ALLFACES)
                        {
                            int nx = x + face.Normali.X, ny = y + face.Normali.Y, nz = z + face.Normali.Z;
                            if (Get(nx, ny, nz) != 0) continue;
                            AddFace(result, face, OX + x * VS, y * VS, OZ + z * VS, tpos, (x * 2 + y * 3) % 16 / texSpan * 2f, (z * 2 + y * 5) % 16 / texSpan * 2f);
                        }
                    }
            return result;
        }

        static void AddFace(MeshData m, BlockFacing face, float x0, float y0, float z0, TextureAtlasPosition tpos, float uo, float vo)
        {
            float s = VS;
            float w = tpos.x2 - tpos.x1, h = tpos.y2 - tpos.y1;
            float us = w * 0.125f, vs = h * 0.125f; // 2px of a 16px tile
            float u0 = tpos.x1 + (uo % 0.875f) * w, v0 = tpos.y1 + (vo % 0.875f) * h;
            int f = face.Index;
            int baseIdx = m.VerticesCount;
            int flags = face.NormalPackedFlags;
            for (int i = 0; i < 4; i++)
            {
                int vi = (f * 4 + i) * 3, ui = (f * 4 + i) * 2;
                float x = x0 + (CubeMeshUtil.CubeVertices[vi] + 1) / 2f * s;
                float y = y0 + (CubeMeshUtil.CubeVertices[vi + 1] + 1) / 2f * s;
                float z = z0 + (CubeMeshUtil.CubeVertices[vi + 2] + 1) / 2f * s;
                float u = u0 + CubeMeshUtil.CubeUvCoords[ui] * us;
                float v = v0 + CubeMeshUtil.CubeUvCoords[ui + 1] * vs;
                m.AddVertexWithFlags(x, y, z, u, v, ColorUtil.WhiteArgb, flags);
            }
            m.AddIndices(baseIdx, baseIdx + 1, baseIdx + 2, baseIdx, baseIdx + 2, baseIdx + 3);
            m.AddTextureId(tpos.atlasTextureId);
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            base.GetBlockInfo(forPlayer, dsc);
            if (vox == null) return;
            dsc.AppendLine(Lang.Get("theseoldbones:chunk-progress", Count(1)));
            if (!BlockFossilChunk.IsAnvil(Api.World.BlockAccessor.GetBlock(Pos.DownCopy())))
                dsc.AppendLine(Lang.Get("theseoldbones:error-needanvil"));
        }
    }
}
