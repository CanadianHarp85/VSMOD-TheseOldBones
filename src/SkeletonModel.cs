using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace TheseOldBones
{
    /// <summary>
    /// A skeleton as a voxel model (2px voxels, 8 per block). Each voxel holds 0 (nothing) or 1+part index.
    /// Loaded from assets/theseoldbones/config/skeletons/&lt;name&gt;.json (made by tools/gen_raptor.py).
    /// </summary>
    public class SkeletonModel
    {
        public const int VPB = 8; // voxels per block
        public string Name;
        public int SX, SY, SZ;
        public string[] Parts;
        public byte[] Vox; // index (y*SZ + z)*SX + x
        public Dictionary<string, Vec3i> KeyCells = new Dictionary<string, Vec3i>();
        public string DisplayName;
        public SpawnConditions Spawn = new SpawnConditions();

        public class SpawnConditions
        {
            public float ChancePerChunk = 0.015f;
            public int MinY = 40, MaxY = 90;
            public float MinTemp = -50, MaxTemp = 50;
            public float MinRain = 0, MaxRain = 1;
            public float MinForest = 0, MaxForest = 1;
            public int MaxMissingParts = 3;
        }

        static Dictionary<string, SkeletonModel> all;

        /// <summary>Every species found in any mod's assets under config/skeletons/ (any domain).</summary>
        public static Dictionary<string, SkeletonModel> All(ICoreAPI api)
        {
            lock (typeof(SkeletonModel))
            {
                if (all != null) return all;
                var d = new Dictionary<string, SkeletonModel>();
                foreach (var asset in api.Assets.GetMany("config/skeletons/"))
                {
                    if (!asset.Name.EndsWith(".json")) continue;
                    try
                    {
                        var m = Parse(JObject.Parse(asset.ToText()));
                        if (m.Name == null) m.Name = asset.Name.Replace(".json", "");
                        d[m.Name] = m;
                    }
                    catch (Exception e)
                    {
                        api.Logger.Error("[theseoldbones] Could not load skeleton {0}: {1}", asset.Location, e.Message);
                    }
                }
                api.Logger.Notification("[theseoldbones] Loaded {0} skeleton species: {1}", d.Count, string.Join(", ", d.Keys));
                all = d;
                return all;
            }
        }

        public static SkeletonModel Get(ICoreAPI api, string name)
        {
            if (name == null) return null;
            All(api).TryGetValue(name, out var m);
            return m;
        }

        public static void ClearCache() { lock (typeof(SkeletonModel)) all = null; }

        static SkeletonModel Parse(JObject o)
        {
            var m = new SkeletonModel();
            m.Name = (string)o["name"];
            var size = (JArray)o["size"];
            m.SX = (int)size[0]; m.SY = (int)size[1]; m.SZ = (int)size[2];
            m.Parts = ((JArray)o["parts"]).ToObject<string[]>();
            m.Vox = new byte[m.SX * m.SY * m.SZ];
            string rle = (string)o["rle"];
            int pos = 0, num = 0;
            foreach (char c in rle)
            {
                if (char.IsDigit(c)) { num = num * 10 + (c - '0'); continue; }
                byte v = c == '.' ? (byte)0 : (byte)(c - 'a' + 1);
                for (int i = 0; i < num && pos < m.Vox.Length; i++) m.Vox[pos++] = v;
                num = 0;
            }
            m.DisplayName = (string)o["displayName"];
            if (o["spawn"] is JObject sp) m.Spawn = sp.ToObject<SpawnConditions>();
            if (o["keys"] is JObject keys)
            {
                foreach (var kv in keys)
                {
                    var a = (JArray)kv.Value;
                    m.KeyCells[kv.Key] = new Vec3i((int)a[0], (int)a[1], (int)a[2]);
                }
            }
            return m;
        }

        public byte At(int x, int y, int z)
        {
            if (x < 0 || y < 0 || z < 0 || x >= SX || y >= SY || z >= SZ) return 0;
            return Vox[(y * SZ + z) * SX + x];
        }

        public int PartIndex(string part) => Array.IndexOf(Parts, part);

        /// <summary>Rotates model voxel coords (x,z) by r*90° around Y. Returns rotated (x,z).</summary>
        public void Rotate(int x, int z, int r, out int rx, out int rz)
        {
            switch (r & 3)
            {
                case 1: rx = SZ - 1 - z; rz = x; break;
                case 2: rx = SX - 1 - x; rz = SZ - 1 - z; break;
                case 3: rx = z; rz = SX - 1 - x; break;
                default: rx = x; rz = z; break;
            }
        }

        public Vec3i RotateCell(Vec3i cell, int r)
        {
            // rotate the cell's first voxel and take the cell it lands in (cells are whole because sizes are multiples of 8)
            Rotate(cell.X * VPB, cell.Z * VPB, r, out int ax, out int az);
            Rotate(cell.X * VPB + VPB - 1, cell.Z * VPB + VPB - 1, r, out int bx, out int bz);
            return new Vec3i(Math.Min(ax, bx) / VPB, cell.Y, Math.Min(az, bz) / VPB);
        }

        public class Cell
        {
            public Vec3i Pos;          // in rotated cell coordinates
            public byte[] Mat;         // 512: 0 empty(not used), 1 rock, 3+partIndex bone
            public string KeyPart;     // set when this cell is the home of a part
            public int BoneCount;
        }

        /// <summary>
        /// Cuts the model into block cells for rotation r. Bone voxels on a cell face that borders a cell
        /// without bone are turned to rock so a freshly found fossil block looks like plain stone.
        /// </summary>
        public List<Cell> CellsFor(int r)
        {
            int rsx = (r & 1) == 0 ? SX : SZ, rsz = (r & 1) == 0 ? SZ : SX;
            int cx = rsx / VPB, cy = SY / VPB, cz = rsz / VPB;
            var cells = new Cell[cx, cy, cz];
            for (int x = 0; x < SX; x++)
                for (int y = 0; y < SY; y++)
                    for (int z = 0; z < SZ; z++)
                    {
                        byte v = Vox[(y * SZ + z) * SX + x];
                        if (v == 0) continue;
                        Rotate(x, z, r, out int rx, out int rz);
                        var c = cells[rx / VPB, y / VPB, rz / VPB];
                        if (c == null)
                        {
                            c = cells[rx / VPB, y / VPB, rz / VPB] = new Cell { Pos = new Vec3i(rx / VPB, y / VPB, rz / VPB), Mat = new byte[VPB * VPB * VPB] };
                            for (int i = 0; i < c.Mat.Length; i++) c.Mat[i] = 1;
                        }
                        c.Mat[Idx(rx % VPB, y % VPB, rz % VPB)] = (byte)(2 + v);
                    }

            var result = new List<Cell>();
            foreach (var c in cells)
            {
                if (c == null) continue;
                // hide bone on faces that border plain rock
                foreach (var f in BlockFacing.ALLFACES)
                {
                    int nx = c.Pos.X + f.Normali.X, ny = c.Pos.Y + f.Normali.Y, nz = c.Pos.Z + f.Normali.Z;
                    bool neighbourHasBone = nx >= 0 && ny >= 0 && nz >= 0 && nx < cx && ny < cy && nz < cz && cells[nx, ny, nz] != null;
                    if (neighbourHasBone) continue;
                    for (int a = 0; a < VPB; a++)
                        for (int b = 0; b < VPB; b++)
                        {
                            int x, y, z;
                            switch (f.Index)
                            {
                                case 0: x = a; y = b; z = 0; break;
                                case 1: x = VPB - 1; y = b; z = a; break;
                                case 2: x = a; y = b; z = VPB - 1; break;
                                case 3: x = 0; y = b; z = a; break;
                                case 4: x = a; y = VPB - 1; z = b; break;
                                default: x = a; y = 0; z = b; break;
                            }
                            int i = Idx(x, y, z);
                            if (c.Mat[i] >= 3) c.Mat[i] = 1;
                        }
                }
                foreach (var m in c.Mat) if (m >= 3) c.BoneCount++;
                if (c.BoneCount > 0) result.Add(c);
            }

            foreach (var kv in KeyCells)
            {
                var rc = RotateCell(kv.Value, r);
                foreach (var c in result) if (c.Pos.X == rc.X && c.Pos.Y == rc.Y && c.Pos.Z == rc.Z) c.KeyPart = kv.Key;
            }
            return result;
        }

        public static int Idx(int x, int y, int z) => (y * VPB + z) * VPB + x;
    }
}
