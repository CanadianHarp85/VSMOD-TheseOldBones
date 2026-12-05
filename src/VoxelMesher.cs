using System;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace TheseOldBones
{
    /// <summary>Builds block meshes out of little cubes (one quad per visible face).</summary>
    public static class VoxelMesher
    {
        /// <param name="mat">material at (x,y,z); 0 = empty</param>
        /// <param name="tex">texture for a material, null = skip</param>
        /// <param name="vs">voxel size in blocks</param>
        public static MeshData Build(Func<int, int, int, byte> mat, int sx, int sy, int sz, float vs, Vec3f offset, Func<byte, TextureAtlasPosition> tex, Func<byte, int> rgba = null)
        {
            var m = new MeshData(24, 36, false, true, true, true);
            for (int x = 0; x < sx; x++)
                for (int y = 0; y < sy; y++)
                    for (int z = 0; z < sz; z++)
                    {
                        byte v = mat(x, y, z);
                        if (v == 0) continue;
                        var tpos = tex(v);
                        if (tpos == null) continue;
                        int col = rgba?.Invoke(v) ?? ColorUtil.WhiteArgb;
                        foreach (var face in BlockFacing.ALLFACES)
                        {
                            int nx = x + face.Normali.X, ny = y + face.Normali.Y, nz = z + face.Normali.Z;
                            if (nx >= 0 && ny >= 0 && nz >= 0 && nx < sx && ny < sy && nz < sz && mat(nx, ny, nz) != 0) continue;
                            AddFace(m, face, offset.X + x * vs, offset.Y + y * vs, offset.Z + z * vs, vs, tpos,
                                ((x * 3 + y * 5) % 14) / 16f, ((z * 3 + y * 7) % 14) / 16f, col);
                        }
                    }
            return m;
        }

        public static void AddFace(MeshData m, BlockFacing face, float x0, float y0, float z0, float s, TextureAtlasPosition tpos, float uo, float vo, int color)
        {
            float w = tpos.x2 - tpos.x1, h = tpos.y2 - tpos.y1;
            float us = w * 0.125f, vsz = h * 0.125f; // 2 px of a 16 px tile
            float u0 = tpos.x1 + Math.Min(uo, 0.875f) * w, v0 = tpos.y1 + Math.Min(vo, 0.875f) * h;
            int f = face.Index;
            int baseIdx = m.VerticesCount;
            int flags = face.NormalPackedFlags;
            for (int i = 0; i < 4; i++)
            {
                int vi = (f * 4 + i) * 3, ui = (f * 4 + i) * 2;
                float x = x0 + (CubeMeshUtil.CubeVertices[vi] + 1) / 2f * s;
                float y = y0 + (CubeMeshUtil.CubeVertices[vi + 1] + 1) / 2f * s;
                float z = z0 + (CubeMeshUtil.CubeVertices[vi + 2] + 1) / 2f * s;
                m.AddVertexWithFlags(x, y, z, u0 + CubeMeshUtil.CubeUvCoords[ui] * us, v0 + CubeMeshUtil.CubeUvCoords[ui + 1] * vsz, color, flags);
            }
            m.AddIndices(baseIdx, baseIdx + 1, baseIdx + 2, baseIdx, baseIdx + 2, baseIdx + 3);
            m.AddTextureId(tpos.atlasTextureId);
        }
    }
}
