using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace TheseOldBones
{
    /// <summary>
    /// Places fossil skeletons (fossil-bearing rock laid out in the shape of a skeleton) deep in sedimentary
    /// rock, and buried ancient pots a few blocks under the surface. Everything is written inside the chunk
    /// column that is being generated, so no neighbouring chunks are touched.
    /// </summary>
    public class FossilWorldGen
    {
        ICoreServerAPI sapi;
        readonly Dictionary<int, int> rockToFossil = new Dictionary<int, int>();
        readonly HashSet<int> sedimentaryIds = new HashSet<int>();
        readonly HashSet<int> potHostIds = new HashSet<int>();
        int potId;
        int chunkSize;

        // Skeleton layout along +X: (x, y, z) offsets. y=0 is the lowest layer.
        static readonly int[][] Skeleton = BuildSkeleton();

        static int[][] BuildSkeleton()
        {
            var l = new List<int[]>();
            // tail
            for (int x = -5; x < 0; x++) l.Add(new[] { x, 2 + (x < -3 ? -1 : 0), 0 });
            // spine
            for (int x = 0; x <= 10; x++) l.Add(new[] { x, 2, 0 });
            // neck + skull
            l.Add(new[] { 11, 3, 0 }); l.Add(new[] { 12, 3, 0 });
            for (int x = 13; x <= 15; x++) for (int y = 2; y <= 4; y++) for (int z = -1; z <= 1; z++)
                        if (!(x == 15 && y == 4) && !(Math.Abs(z) == 1 && y == 4)) l.Add(new[] { x, y, z });
            // ribs
            foreach (int x in new[] { 3, 5, 7, 9 })
            {
                foreach (int s in new[] { -1, 1 })
                {
                    l.Add(new[] { x, 2, s }); l.Add(new[] { x, 1, 2 * s }); l.Add(new[] { x, 0, 2 * s });
                }
            }
            // legs
            foreach (int x in new[] { 1, 9 })
            {
                foreach (int s in new[] { -1, 1 })
                {
                    l.Add(new[] { x, 1, 2 * s }); l.Add(new[] { x + 1, 0, 3 * s }); l.Add(new[] { x + 2, 0, 3 * s });
                }
            }
            return l.ToArray();
        }

        public void Init(ICoreServerAPI api)
        {
            sapi = api;
            api.Event.InitWorldGenerator(OnInit, "standard");
            api.Event.ChunkColumnGeneration(OnChunkColumnGen, EnumWorldGenPass.TerrainFeatures, "standard");
        }

        void OnInit()
        {
            chunkSize = sapi.WorldManager.ChunkSize;
            foreach (var rock in TheseOldBonesMod.AllRocks)
            {
                var r = sapi.World.GetBlock(new AssetLocation("game:rock-" + rock));
                var f = sapi.World.GetBlock(new AssetLocation(TheseOldBonesMod.Domain, "fossilrock-" + rock));
                if (r != null && f != null)
                {
                    rockToFossil[r.BlockId] = f.BlockId;
                    if (Array.IndexOf(TheseOldBonesMod.Sedimentary, rock) >= 0) sedimentaryIds.Add(r.BlockId);
                }
            }
            potId = sapi.World.GetBlock(new AssetLocation(TheseOldBonesMod.Domain, "ancientpot"))?.BlockId ?? 0;
            foreach (var b in sapi.World.Blocks)
            {
                if (b?.Code == null || b.Code.Domain != "game") continue;
                string first = b.FirstCodePart();
                if (first == "soil" || first == "rock" || first == "gravel" || first == "sand" || first == "clay" || first == "muddygravel")
                    potHostIds.Add(b.BlockId);
            }
        }

        int GetId(IServerChunk[] chunks, int lx, int y, int lz)
        {
            int cy = y / chunkSize;
            if (cy < 0 || cy >= chunks.Length) return -1;
            return chunks[cy].Data[((y % chunkSize) * chunkSize + lz) * chunkSize + lx];
        }

        void SetId(IServerChunk[] chunks, int lx, int y, int lz, int id)
        {
            int cy = y / chunkSize;
            if (cy < 0 || cy >= chunks.Length) return;
            chunks[cy].Data[((y % chunkSize) * chunkSize + lz) * chunkSize + lx] = id;
            chunks[cy].MarkModified();
        }

        void OnChunkColumnGen(IChunkColumnGenerateRequest request)
        {
            try
            {
                if (rockToFossil.Count == 0 && potId == 0) return;
                var chunks = request.Chunks;
                var heightMap = chunks[0].MapChunk.WorldGenTerrainHeightMap;
                var rand = new Random(unchecked(sapi.World.Seed * 31 + request.ChunkX * 73856093 ^ request.ChunkZ * 19349663));

                if (rand.NextDouble() < TheseOldBonesMod.Config.SkeletonChancePerChunk)
                {
                    for (int attempt = 0; attempt < 4 && !TryPlaceSkeleton(chunks, heightMap, rand); attempt++) { }
                }
                if (potId != 0 && rand.NextDouble() < TheseOldBonesMod.Config.PotChancePerChunk) TryPlacePot(chunks, heightMap, rand);
            }
            catch (Exception e)
            {
                sapi.Logger.Warning("[theseoldbones] worldgen error: " + e.Message);
            }
        }

        bool TryPlaceSkeleton(IServerChunk[] chunks, ushort[] heightMap, Random rand)
        {
            bool alongX = rand.Next(2) == 0;
            bool flip = rand.Next(2) == 0;
            // skeleton spans x -5..15, z -3..3 -> need margins
            int lx = alongX ? (flip ? 16 : 6) : 4 + rand.Next(chunkSize - 8);
            int lz = alongX ? 4 + rand.Next(chunkSize - 8) : (flip ? 16 : 6);
            int surface = heightMap[lz * chunkSize + lx];
            // Look for sedimentary rock in this column (it is usually in layers near the top of the stone)
            // Fossils prefer sedimentary rock; elsewhere they are only half as likely
            var candidates = new List<int>();
            var sedimentary = new List<int>();
            for (int y = 6; y <= surface - 8; y++)
            {
                int id = GetId(chunks, lx, y + 2, lz);
                if (!rockToFossil.ContainsKey(id)) continue;
                candidates.Add(y);
                if (sedimentaryIds.Contains(id)) sedimentary.Add(y);
            }
            if (sedimentary.Count > 0) candidates = sedimentary;
            else if (rand.NextDouble() < 0.5) return true; // counts as an attempt, nothing placed
            if (candidates.Count == 0) return false;
            int y0 = candidates[rand.Next(candidates.Count)];

            int placed = 0;
            foreach (var o in Skeleton)
            {
                if (rand.NextDouble() < 0.12) continue; // weathered away
                int dx = flip ? -o[0] : o[0];
                int x = alongX ? lx + dx : lx + o[2];
                int z = alongX ? lz + o[2] : lz + dx;
                int y = y0 + o[1];
                if (x < 0 || z < 0 || x >= chunkSize || z >= chunkSize) continue;
                int id = GetId(chunks, x, y, z);
                if (rockToFossil.TryGetValue(id, out int fid))
                {
                    SetId(chunks, x, y, z, fid);
                    placed++;
                }
            }
            // A pot buried near the bones now and then
            if (placed > 0 && potId != 0 && rand.NextDouble() < 0.3)
            {
                int py = y0 + 1, px = lx, pz = alongX ? lz + 4 : lz;
                if (!alongX) px = lx + 4;
                if (px >= 0 && pz >= 0 && px < chunkSize && pz < chunkSize && rockToFossil.ContainsKey(GetId(chunks, px, py, pz)))
                    SetId(chunks, px, py, pz, potId);
            }
            return placed > 0;
        }

        void TryPlacePot(IServerChunk[] chunks, ushort[] heightMap, Random rand)
        {
            int lx = rand.Next(chunkSize), lz = rand.Next(chunkSize);
            int surface = heightMap[lz * chunkSize + lx];
            int y = surface - 2 - rand.Next(8);
            if (y < 2) return;
            if (!potHostIds.Contains(GetId(chunks, lx, y, lz))) return;
            SetId(chunks, lx, y, lz, potId);
        }
    }
}
