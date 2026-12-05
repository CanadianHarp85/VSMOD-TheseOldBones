using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace TheseOldBones
{
    public class FossilSite
    {
        public int X, Y, Z;
        public string Species;
    }

    /// <summary>
    /// Buries skeletons (each species in its own climate, between its min and max Y) and ancient pots.
    /// Skeletons are written with the worldgen block accessor inside the chunk column being generated.
    /// </summary>
    public class FossilWorldGen
    {
        ICoreServerAPI sapi;
        IWorldGenBlockAccessor wgBa;
        readonly Dictionary<int, string> rockIdToType = new Dictionary<int, string>();
        readonly Dictionary<string, Block> fossilBlockByRock = new Dictionary<string, Block>();
        readonly HashSet<int> potHostIds = new HashSet<int>();
        int potId;
        int chunkSize;

        public static readonly List<FossilSite> Sites = new List<FossilSite>();
        const string SitesKey = "theseoldbones-sites";

        public void Init(ICoreServerAPI api)
        {
            sapi = api;
            api.Event.InitWorldGenerator(OnInit, "standard");
            api.Event.GetWorldgenBlockAccessor(p => wgBa = p.GetBlockAccessor(true));
            api.Event.ChunkColumnGeneration(OnChunkColumnGen, EnumWorldGenPass.TerrainFeatures, "standard");
            api.Event.SaveGameLoaded += () =>
            {
                lock (Sites)
                {
                    Sites.Clear();
                    try
                    {
                        var bytes = api.WorldManager.SaveGame.GetData(SitesKey);
                        if (bytes != null)
                        {
                            var data = Newtonsoft.Json.JsonConvert.DeserializeObject<List<FossilSite>>(System.Text.Encoding.UTF8.GetString(bytes));
                            if (data != null) Sites.AddRange(data);
                        }
                    }
                    catch (Exception e) { api.Logger.Warning("[theseoldbones] could not read fossil sites: " + e.Message); }
                }
            };
            api.Event.GameWorldSave += () =>
            {
                string json;
                lock (Sites) json = Newtonsoft.Json.JsonConvert.SerializeObject(Sites);
                api.WorldManager.SaveGame.StoreData(SitesKey, System.Text.Encoding.UTF8.GetBytes(json));
            };
        }

        void OnInit()
        {
            chunkSize = sapi.WorldManager.ChunkSize;
            foreach (var rock in TheseOldBonesMod.AllRocks)
            {
                var r = sapi.World.GetBlock(new AssetLocation("game:rock-" + rock));
                var f = sapi.World.GetBlock(new AssetLocation(TheseOldBonesMod.Domain, "fossilbone-" + rock));
                if (r != null && f != null) { rockIdToType[r.BlockId] = rock; fossilBlockByRock[rock] = f; }
            }
            potId = sapi.World.GetBlock(new AssetLocation(TheseOldBonesMod.Domain, "ancientpot"))?.BlockId ?? 0;
            foreach (var b in sapi.World.Blocks)
            {
                if (b?.Code == null || b.Code.Domain != "game") continue;
                string first = b.FirstCodePart();
                if (first == "soil" || first == "rock" || first == "gravel" || first == "sand" || first == "clay")
                    potHostIds.Add(b.BlockId);
            }
            SkeletonModel.All(sapi);
        }

        void OnChunkColumnGen(IChunkColumnGenerateRequest request)
        {
            try
            {
                var chunks = request.Chunks;
                var heightMap = chunks[0].MapChunk.WorldGenTerrainHeightMap;
                var rand = new Random(unchecked(sapi.World.Seed * 31 + request.ChunkX * 73856093 ^ request.ChunkZ * 19349663));

                foreach (var model in SkeletonModel.All(sapi).Values)
                {
                    if (rand.NextDouble() < model.Spawn.ChancePerChunk * TheseOldBonesMod.Config.SkeletonFrequency)
                        TryPlaceSkeleton(request, heightMap, model, rand);
                }
                if (potId != 0 && rand.NextDouble() < TheseOldBonesMod.Config.PotChancePerChunk) TryPlacePot(chunks, heightMap, rand);
            }
            catch (Exception e)
            {
                sapi.Logger.Warning("[theseoldbones] worldgen error: " + e);
            }
        }

        bool TryPlaceSkeleton(IChunkColumnGenerateRequest request, ushort[] heightMap, SkeletonModel model, Random rand)
        {
            if (wgBa == null) return false;
            int rot = rand.Next(4);
            int wx = ((rot & 1) == 0 ? model.SX : model.SZ) / SkeletonModel.VPB;
            int wz = ((rot & 1) == 0 ? model.SZ : model.SX) / SkeletonModel.VPB;
            int hy = model.SY / SkeletonModel.VPB;
            if (wx + 2 > chunkSize || wz + 2 > chunkSize) return false;

            int lx = 1 + rand.Next(chunkSize - wx - 1), lz = 1 + rand.Next(chunkSize - wz - 1);
            int surface = heightMap[(lz + wz / 2) * chunkSize + lx + wx / 2];
            int minY = Math.Max(model.Spawn.MinY, 2), maxY = Math.Min(model.Spawn.MaxY - hy, surface - hy - 4);
            if (maxY < minY) return false;
            int y0 = minY + rand.Next(maxY - minY + 1);

            int bx = request.ChunkX * chunkSize + lx, bz = request.ChunkZ * chunkSize + lz;
            var center = new BlockPos(bx + wx / 2, y0 + hy / 2, bz + wz / 2);

            // the species' home climate
            var climate = wgBa.GetClimateAt(center, EnumGetClimateMode.WorldGenValues);
            if (climate != null)
            {
                var s = model.Spawn;
                if (climate.Temperature < s.MinTemp || climate.Temperature > s.MaxTemp) return false;
                if (climate.WorldgenRainfall < s.MinRain || climate.WorldgenRainfall > s.MaxRain) return false;
                if (climate.ForestDensity < s.MinForest || climate.ForestDensity > s.MaxForest) return false;
            }

            var cells = model.CellsFor(rot);
            int inRock = 0;
            var pos = new BlockPos(0, 0, 0);
            foreach (var c in cells)
            {
                pos.Set(bx + c.Pos.X, y0 + c.Pos.Y, bz + c.Pos.Z);
                if (rockIdToType.ContainsKey(wgBa.GetBlockId(pos))) inRock++;
            }
            if (inRock < cells.Count * 0.8) return false;

            // a few parts may have weathered away
            var lost = new HashSet<string>();
            int nLost = rand.Next(Math.Max(0, model.Spawn.MaxMissingParts) + 1);
            var parts = model.Parts.ToList();
            for (int i = 0; i < nLost && parts.Count > 0; i++) { int k = rand.Next(parts.Count); lost.Add(parts[k]); parts.RemoveAt(k); }

            int placed = 0;
            foreach (var c in cells)
            {
                if (c.KeyPart != null && lost.Contains(c.KeyPart)) continue;
                pos.Set(bx + c.Pos.X, y0 + c.Pos.Y, bz + c.Pos.Z);
                if (!rockIdToType.TryGetValue(wgBa.GetBlockId(pos), out string rock)) continue;
                var fb = fossilBlockByRock[rock];
                wgBa.SetBlock(fb.BlockId, pos);
                wgBa.SpawnBlockEntity(fb.EntityClass, pos);
                if (wgBa.GetBlockEntity(pos) is BEFossilBone be)
                {
                    be.Setup(model.Name, c.Mat, c.KeyPart, true, rand);
                    placed++;
                }
            }
            if (placed > 0)
            {
                lock (Sites) Sites.Add(new FossilSite { X = center.X, Y = center.Y, Z = center.Z, Species = model.Name });
            }
            return placed > 0;
        }

        int GetId(IServerChunk[] chunks, int lx, int y, int lz)
        {
            int cy = y / chunkSize;
            if (cy < 0 || cy >= chunks.Length) return -1;
            return chunks[cy].Data[((y % chunkSize) * chunkSize + lz) * chunkSize + lx];
        }

        void TryPlacePot(IServerChunk[] chunks, ushort[] heightMap, Random rand)
        {
            int lx = rand.Next(chunkSize), lz = rand.Next(chunkSize);
            int surface = heightMap[lz * chunkSize + lx];
            int y = surface - 2 - rand.Next(8);
            if (y < 2) return;
            if (!potHostIds.Contains(GetId(chunks, lx, y, lz))) return;
            int cy = y / chunkSize;
            chunks[cy].Data[((y % chunkSize) * chunkSize + lz) * chunkSize + lx] = potId;
            chunks[cy].MarkModified();
        }

        /// <summary>For /tob spawn: places a whole skeleton embedded in a box of rock at origin.</summary>
        public static int PlaceForCommand(ICoreServerAPI api, SkeletonModel model, BlockPos origin, int rot, string rock)
        {
            var ba = api.World.BlockAccessor;
            var rockBlock = api.World.GetBlock(new AssetLocation("game:rock-" + rock));
            var fb = api.World.GetBlock(new AssetLocation(TheseOldBonesMod.Domain, "fossilbone-" + rock));
            if (rockBlock == null || fb == null) return 0;
            int wx = ((rot & 1) == 0 ? model.SX : model.SZ) / SkeletonModel.VPB;
            int wz = ((rot & 1) == 0 ? model.SZ : model.SX) / SkeletonModel.VPB;
            int hy = model.SY / SkeletonModel.VPB;
            var pos = new BlockPos(0, 0, 0);
            for (int x = -1; x <= wx; x++) for (int y = 0; y <= hy; y++) for (int z = -1; z <= wz; z++)
                    {
                        pos.Set(origin.X + x, origin.Y + y, origin.Z + z);
                        ba.SetBlock(rockBlock.BlockId, pos);
                    }
            var rand = api.World.Rand;
            int placed = 0;
            foreach (var c in model.CellsFor(rot))
            {
                pos.Set(origin.X + c.Pos.X, origin.Y + c.Pos.Y, origin.Z + c.Pos.Z);
                ba.SetBlock(fb.BlockId, pos);
                if (ba.GetBlockEntity(pos) == null) ba.SpawnBlockEntity(fb.EntityClass, pos);
                if (ba.GetBlockEntity(pos) is BEFossilBone be)
                {
                    be.Setup(model.Name, c.Mat, c.KeyPart, true, rand);
                    be.MarkDirty(true);
                    placed++;
                }
            }
            lock (Sites) Sites.Add(new FossilSite { X = origin.X + wx / 2, Y = origin.Y + hy / 2, Z = origin.Z + wz / 2, Species = model.Name });
            return placed;
        }
    }
}
