using System;
using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace TheseOldBones
{
    /// <summary>
    /// One block of a buried skeleton. Looks like plain rock; chisel it (where it was found, or on an anvil)
    /// and the rock comes away layer by layer until the bone inside is free.
    /// </summary>
    public class BlockFossilBone : Block
    {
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

        public static bool IsAnvil(Block b) => b?.Code != null && (b is BlockAnvil || b.FirstCodePart() == "anvil");

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
            if (slot?.Itemstack?.Collectible?.Tool != EnumTool.Chisel) return base.OnBlockInteractStart(world, byPlayer, blockSel);
            if (!(world.BlockAccessor.GetBlockEntity(blockSel.Position) is BEFossilBone be)) return true;

            if (!be.CanWorkHere())
            {
                (world.Api as ICoreClientAPI)?.TriggerIngameError(this, "needanvil", Lang.Get("theseoldbones:error-needanvil"));
                return true;
            }
            if (world.Side == EnumAppSide.Client) (byPlayer as IClientPlayer)?.TriggerFpAnimation(EnumHandInteract.HeldItemAttack);
            be.OnChisel(byPlayer, blockSel);
            return true;
        }

        public override Cuboidf[] GetSelectionBoxes(IBlockAccessor blockAccessor, BlockPos pos)
        {
            if (blockAccessor.GetBlockEntity(pos) is BEFossilBone be) return be.GetSelectionBoxes();
            return base.GetSelectionBoxes(blockAccessor, pos);
        }

        public override Cuboidf[] GetCollisionBoxes(IBlockAccessor blockAccessor, BlockPos pos)
        {
            if (blockAccessor.GetBlockEntity(pos) is BEFossilBone be) return be.GetCollisionBoxes();
            return base.GetCollisionBoxes(blockAccessor, pos);
        }

        public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
        {
            var stack = new ItemStack(this);
            if (world.BlockAccessor.GetBlockEntity(pos) is BEFossilBone be) be.WriteToStack(stack);
            return new[] { stack };
        }

        public override ItemStack OnPickBlock(IWorldAccessor world, BlockPos pos)
        {
            var stack = new ItemStack(this);
            if (world.BlockAccessor.GetBlockEntity(pos) is BEFossilBone be) be.WriteToStack(stack);
            return stack;
        }

        public override string GetHeldItemName(ItemStack itemStack)
        {
            string name = base.GetHeldItemName(itemStack);
            string species = itemStack.Attributes.GetString("species");
            if (species != null) name += " (" + FossilNames.Species(species) + ")";
            return name;
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            dsc.AppendLine(Lang.Get("theseoldbones:fossilbone-help"));
        }

        public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
        {
            return (interactions ?? Array.Empty<WorldInteraction>()).Append(base.GetPlacedBlockInteractionHelp(world, selection, forPlayer));
        }

        // Render carried (half-worked) fossil blocks with their real voxels
        public override void OnBeforeRender(ICoreClientAPI capi, ItemStack itemstack, EnumItemRenderTarget target, ref ItemRenderInfo renderinfo)
        {
            var mat = itemstack.Attributes.GetBytes("mat");
            if (mat != null && mat.Length == 512)
            {
                var cache = ObjectCacheUtil.GetOrCreate(capi, "tobFossilBoneMeshes", () => new Dictionary<string, MultiTextureMeshRef>());
                string key = Code + ":" + Convert.ToBase64String(mat).GetHashCode();
                if (!cache.TryGetValue(key, out var meshref))
                {
                    var mesh = BEFossilBone.GenMesh(capi, this, mat);
                    if (mesh != null) cache[key] = meshref = capi.Render.UploadMultiTextureMesh(mesh);
                }
                if (meshref != null) renderinfo.ModelRef = meshref;
            }
            base.OnBeforeRender(capi, itemstack, target, ref renderinfo);
        }
    }

    public class BEFossilBone : BlockEntity
    {
        const int N = SkeletonModel.VPB;
        const float VS = 1f / N;
        public const byte EMPTY = 0, ROCK = 1, AMBER = 2; // 3+ = bone of part (value-3)

        byte[] mat;
        public string Species;
        public string KeyPart;
        public bool Natural;      // still where it was found in the world
        int rockInitial, boneInitial;
        MeshData mesh;

        static int Idx(int x, int y, int z) => (y * N + z) * N + x;
        byte Get(int x, int y, int z) => x < 0 || y < 0 || z < 0 || x >= N || y >= N || z >= N || mat == null ? (byte)0 : mat[Idx(x, y, z)];
        public byte MaterialAt(int x, int y, int z) => Get(x, y, z);

        /// <summary>Called by worldgen / commands right after spawning the block entity.</summary>
        public void Setup(string species, byte[] cellMat, string keyPart, bool natural, Random rand)
        {
            Species = species; KeyPart = keyPart; Natural = natural;
            mat = (byte[])cellMat.Clone();
            // amber: a little blob in the rock of some non-key blocks
            if (keyPart == null && rand.NextDouble() < 0.15)
            {
                int ax = 1 + rand.Next(N - 3), ay = 1 + rand.Next(N - 3), az = 1 + rand.Next(N - 3);
                for (int dx = 0; dx < 2; dx++) for (int dy = 0; dy < 2; dy++) for (int dz = 0; dz < 2; dz++)
                            if (mat[Idx(ax + dx, ay + dy, az + dz)] == ROCK) mat[Idx(ax + dx, ay + dy, az + dz)] = AMBER;
            }
            CountInitial();
        }

        void CountInitial()
        {
            rockInitial = 0; boneInitial = 0;
            foreach (var b in mat) { if (b == ROCK) rockInitial++; else if (b >= 3) boneInitial++; }
        }

        int Count(System.Func<byte, bool> f)
        {
            int n = 0;
            if (mat == null) return 0;
            foreach (var b in mat) if (f(b)) n++;
            return n;
        }

        public override void Initialize(ICoreAPI api)
        {
            base.Initialize(api);
            if (mat == null && api.Side == EnumAppSide.Server) GenerateRandom(api);
        }

        void GenerateRandom(ICoreAPI api)
        {
            // Placed from the creative inventory: pick a random block of a random skeleton
            var all = SkeletonModel.All(api);
            if (all.Count == 0) { mat = new byte[N * N * N]; for (int i = 0; i < mat.Length; i++) mat[i] = ROCK; CountInitial(); return; }
            var list = new List<SkeletonModel>(all.Values);
            var model = list[api.World.Rand.Next(list.Count)];
            var cells = model.CellsFor(0);
            var cell = cells[api.World.Rand.Next(cells.Count)];
            Setup(model.Name, cell.Mat, cell.KeyPart, false, api.World.Rand);
        }

        public override void OnBlockPlaced(ItemStack byItemStack = null)
        {
            base.OnBlockPlaced(byItemStack);
            var a = byItemStack?.Attributes;
            var m = a?.GetBytes("mat");
            if (m != null && m.Length == N * N * N)
            {
                mat = m;
                Species = a.GetString("species");
                KeyPart = a.GetString("keyPart");
                rockInitial = a.GetInt("rockInitial", 1);
                boneInitial = a.GetInt("boneInitial", 1);
                Natural = false;
            }
            else if (mat == null && Api.Side == EnumAppSide.Server) GenerateRandom(Api);
            MarkDirty(true);
        }

        public void WriteToStack(ItemStack stack)
        {
            if (mat == null) return;
            stack.Attributes.SetBytes("mat", mat);
            if (Species != null) stack.Attributes.SetString("species", Species);
            if (KeyPart != null) stack.Attributes.SetString("keyPart", KeyPart);
            stack.Attributes.SetInt("rockInitial", rockInitial);
            stack.Attributes.SetInt("boneInitial", boneInitial);
        }

        public bool CanWorkHere() => Natural || BlockFossilBone.IsAnvil(Api.World.BlockAccessor.GetBlock(Pos.DownCopy()));

        bool Untouched() => mat != null && Count(b => b == EMPTY) == 0;

        public Cuboidf[] GetSelectionBoxes()
        {
            if (mat == null || Untouched()) return new[] { new Cuboidf(0, 0, 0, 1, 1, 1) };
            var list = new List<Cuboidf>();
            for (int x = 0; x < N; x++)
                for (int y = 0; y < N; y++)
                    for (int z = 0; z < N; z++)
                    {
                        if (Get(x, y, z) == EMPTY || !Exposed(x, y, z)) continue;
                        list.Add(new Cuboidf(x * VS, y * VS, z * VS, (x + 1) * VS, (y + 1) * VS, (z + 1) * VS));
                    }
            if (list.Count == 0) list.Add(new Cuboidf(0.4f, 0, 0.4f, 0.6f, 0.1f, 0.6f));
            return list.ToArray();
        }

        public Cuboidf[] GetCollisionBoxes()
        {
            if (mat == null || Untouched()) return new[] { new Cuboidf(0, 0, 0, 1, 1, 1) };
            int x0 = N, y0 = N, z0 = N, x1 = -1, y1 = -1, z1 = -1;
            for (int x = 0; x < N; x++)
                for (int y = 0; y < N; y++)
                    for (int z = 0; z < N; z++)
                    {
                        if (Get(x, y, z) == EMPTY) continue;
                        x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); z0 = Math.Min(z0, z);
                        x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); z1 = Math.Max(z1, z);
                    }
            if (x1 < 0) return Array.Empty<Cuboidf>();
            return new[] { new Cuboidf(x0 * VS, y0 * VS, z0 * VS, (x1 + 1) * VS, (y1 + 1) * VS, (z1 + 1) * VS) };
        }

        bool Exposed(int x, int y, int z)
        {
            foreach (var f in BlockFacing.ALLFACES)
            {
                int nx = x + f.Normali.X, ny = y + f.Normali.Y, nz = z + f.Normali.Z;
                if (nx < 0 || ny < 0 || nz < 0 || nx >= N || ny >= N || nz >= N || mat[Idx(nx, ny, nz)] == EMPTY) return true;
            }
            return false;
        }

        Vec3i VoxelAt(BlockSelection sel)
        {
            var hit = sel.HitPosition;
            if (hit == null || mat == null) return null;
            var n = sel.Face?.Normalf ?? new Vec3f(0, 1, 0);
            double px = hit.X - n.X * 0.01, py = hit.Y - n.Y * 0.01, pz = hit.Z - n.Z * 0.01;
            int x = (int)Math.Floor(px / VS), y = (int)Math.Floor(py / VS), z = (int)Math.Floor(pz / VS);
            if (Get(x, y, z) != EMPTY) return new Vec3i(x, y, z);
            Vec3i best = null; double bd = double.MaxValue;
            for (int ix = 0; ix < N; ix++)
                for (int iy = 0; iy < N; iy++)
                    for (int iz = 0; iz < N; iz++)
                    {
                        if (mat[Idx(ix, iy, iz)] == EMPTY) continue;
                        double d = Math.Pow((ix + 0.5) * VS - px, 2) + Math.Pow((iy + 0.5) * VS - py, 2) + Math.Pow((iz + 0.5) * VS - pz, 2);
                        if (d < bd) { bd = d; best = new Vec3i(ix, iy, iz); }
                    }
            return bd < 0.03 ? best : null;
        }

        public void OnChisel(IPlayer byPlayer, BlockSelection sel)
        {
            if (mat == null) return;
            Api.World.PlaySoundAt(new AssetLocation("game:sounds/block/rock-hit-pickaxe"), Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5, byPlayer, true, 12, 0.6f);
            if (Api.Side != EnumAppSide.Server) return;
            var v = VoxelAt(sel);
            if (v != null) Strike(v, byPlayer);
        }

        bool NextToFossil(int x, int y, int z)
        {
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) for (int dz = -1; dz <= 1; dz++)
                        if (Get(x + dx, y + dy, z + dz) >= AMBER) return true;
            return false;
        }

        /// <summary>One chisel strike on voxel v (server side).</summary>
        public void Strike(Vec3i v, IPlayer byPlayer)
        {
            byte m = Get(v.X, v.Y, v.Z);
            if (m == EMPTY) return;
            SpawnChips(v, m);

            if (m == ROCK)
            {
                // Chip away the rock: a small bite right where you strike, and a bigger bite of rock that is
                // well clear of any bone, so the stone comes off in layers and slows down near the fossil.
                for (int dx = -4; dx <= 4; dx++) for (int dy = -4; dy <= 4; dy++) for (int dz = -4; dz <= 4; dz++)
                        {
                            int x = v.X + dx, y = v.Y + dy, z = v.Z + dz;
                            if (Get(x, y, z) != ROCK) continue;
                            double d2 = dx * dx + dy * dy + dz * dz;
                            if (d2 <= 5.1 || (d2 <= 12.5 && !NextToFossil(x, y, z))) mat[Idx(x, y, z)] = EMPTY;
                        }
            }
            else
            {
                // Struck the fossil itself
                mat[Idx(v.X, v.Y, v.Z)] = EMPTY;
                (byPlayer as IServerPlayer)?.SendIngameError("chippedfossil", Lang.Get(m == AMBER ? "theseoldbones:error-chippedamber" : "theseoldbones:error-chipped"));
            }

            var slot = byPlayer?.InventoryManager?.ActiveHotbarSlot;
            if (slot?.Itemstack != null) slot.Itemstack.Collectible.DamageItem(Api.World, byPlayer.Entity, slot);

            int rockLeft = Count(b => b == ROCK);
            if (rockLeft <= Math.Max(TheseOldBonesMod.Config.RockVoxelsLeftToFinish, (int)(rockInitial * TheseOldBonesMod.Config.RockFractionLeftToFinish)))
            {
                Free(byPlayer);
                return;
            }
            MarkDirty(true);
        }

        void SpawnChips(Vec3i v, byte m)
        {
            int color = m >= 3 ? ColorUtil.ToRgba(255, 205, 185, 150) : m == AMBER ? ColorUtil.ToRgba(255, 40, 150, 230) : ColorUtil.ToRgba(255, 135, 130, 120);
            var props = new SimpleParticleProperties(6, 10, color,
                new Vec3d(Pos.X + v.X * VS, Pos.Y + v.Y * VS, Pos.Z + v.Z * VS),
                new Vec3d(Pos.X + (v.X + 1) * VS, Pos.Y + (v.Y + 1) * VS, Pos.Z + (v.Z + 1) * VS),
                new Vec3f(-1.5f, 0.5f, -1.5f), new Vec3f(1.5f, 2.5f, 1.5f), 0.8f, 1f, 0.15f, 0.35f, EnumParticleModel.Cube);
            Api.World.SpawnParticles(props);
        }

        /// <summary>All rock is gone: the bone comes loose and drops as an item.</summary>
        void Free(IPlayer byPlayer)
        {
            var world = Api.World;
            int bone = Count(b => b >= 3), amber = Count(b => b == AMBER);
            var pos = Pos.ToVec3d().Add(0.5, 0.4, 0.5);
            world.PlaySoundAt(new AssetLocation("game:sounds/block/rock-break-pickaxe"), pos.X, pos.Y, pos.Z, null, true, 16, 1f);
            world.BlockAccessor.SetBlock(0, Pos);

            if (KeyPart != null && Species != null)
            {
                if (bone == 0)
                {
                    (byPlayer as IServerPlayer)?.SendIngameError("fossilruined", Lang.Get("theseoldbones:error-ruined"));
                }
                else
                {
                    var part = world.GetItem(new AssetLocation(TheseOldBonesMod.Domain, "fossilpart"));
                    var st = new ItemStack(part);
                    st.Attributes.SetString("species", Species);
                    st.Attributes.SetString("part", KeyPart);
                    st.Attributes.SetString("quality", ItemFossil.QualityFor(boneInitial > 0 ? (double)bone / boneInitial : 1));
                    world.SpawnItemEntity(st, pos);
                    (byPlayer as IServerPlayer)?.SendMessage(GlobalConstants.GeneralChatGroup,
                        Lang.GetL((byPlayer as IServerPlayer).LanguageCode, "theseoldbones:msg-partfreed", FossilNames.Part(KeyPart), FossilNames.Species(Species)), EnumChatType.Notification);
                }
            }
            else if (bone > 0)
            {
                var b = world.GetItem(new AssetLocation("game:bone"));
                if (b != null) world.SpawnItemEntity(new ItemStack(b, 1 + bone / 60), pos);
            }

            if (amber >= 4)
            {
                var beetle = world.GetItem(new AssetLocation(TheseOldBonesMod.Domain, "fossil-beetle"));
                if (beetle != null)
                {
                    var st = new ItemStack(beetle);
                    st.Attributes.SetString("quality", amber >= 8 ? "pristine" : "fine");
                    world.SpawnItemEntity(st, pos);
                }
            }
        }

        public override void ToTreeAttributes(ITreeAttribute tree)
        {
            base.ToTreeAttributes(tree);
            if (mat != null) tree.SetBytes("mat", mat);
            if (Species != null) tree.SetString("species", Species);
            if (KeyPart != null) tree.SetString("keyPart", KeyPart);
            tree.SetBool("natural", Natural);
            tree.SetInt("rockInitial", rockInitial);
            tree.SetInt("boneInitial", boneInitial);
        }

        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
        {
            base.FromTreeAttributes(tree, worldAccessForResolve);
            var b = tree.GetBytes("mat");
            if (b != null && b.Length == N * N * N) mat = b;
            Species = tree.GetString("species");
            KeyPart = tree.GetString("keyPart");
            Natural = tree.GetBool("natural");
            rockInitial = tree.GetInt("rockInitial");
            boneInitial = tree.GetInt("boneInitial");
            mesh = null;
            if (Api?.Side == EnumAppSide.Client) MarkDirty(true);
        }

        public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
        {
            if (mat == null) return false;
            if (mesh == null) mesh = GenMesh(Api as ICoreClientAPI, Block, mat);
            if (mesh == null) return false;
            mesher.AddMeshData(mesh);
            return true;
        }

        public static MeshData GenMesh(ICoreClientAPI capi, Block block, byte[] mat)
        {
            if (capi == null) return null;
            var atlas = capi.BlockTextureAtlas;
            var tRock = atlas.GetPosition(block, "rock");
            var tBone = atlas.GetPosition(block, "bone");
            var tAmber = atlas.GetPosition(block, "amber");
            return VoxelMesher.Build((x, y, z) => mat[Idx(x, y, z)], N, N, N, VS, new Vec3f(0, 0, 0),
                m => m == ROCK ? tRock : m == AMBER ? tAmber : tBone);
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            base.GetBlockInfo(forPlayer, dsc);
            if (mat == null) return;
            if (Count(b => b == EMPTY) > 0)
            {
                int rock = Count(b => b == ROCK);
                dsc.AppendLine(Lang.Get("theseoldbones:fossilbone-progress", rockInitial > 0 ? 100 - rock * 100 / rockInitial : 0));
            }
            if (!CanWorkHere()) dsc.AppendLine(Lang.Get("theseoldbones:error-needanvil"));
        }
    }
}
