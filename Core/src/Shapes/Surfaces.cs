using System;
using System.Collections.Generic;

namespace WobblyMods.Core.Shapes
{
    /// <summary>
    /// The surfaces our own models can be made of (wood, fabric, fur, ...). Each one has a texture,
    /// models\textures\&lt;name&gt;.png, that is wrapped around the part and tinted by the part's colour, so a green
    /// wooden table stays green but gets wood grain. A missing texture just means plain colour, as before.
    /// The pictures are greyscale on purpose: the colour comes from the model (and from Change > Color).
    /// </summary>
    public static class Surfaces
    {
        public const string Wood = "wood";
        public const string Fabric = "fabric";
        public const string Rug = "rug";
        public const string Fur = "fur";
        public const string Leaves = "leaves";
        public const string Metal = "metal";
        public const string Plastic = "plastic";
        public const string Sisal = "sisal";
        public const string Scales = "scales";
        public const string Tire = "tire";
        public const string Sand = "sand";
        public const string Stone = "stone";

        /// <summary>Every surface, in the order the textures are listed in models\textures\README.md.</summary>
        public static readonly string[] All = { Wood, Fabric, Rug, Fur, Leaves, Metal, Plastic, Sisal, Scales, Tire, Sand, Stone };

        // How big one repeat of the picture is, in model units (meters for our own pieces).
        private static readonly Dictionary<string, float> TileSizes = new Dictionary<string, float>
        {
            { Wood, 0.6f }, { Fabric, 0.35f }, { Rug, 0.5f }, { Fur, 0.3f }, { Leaves, 0.3f },
            { Metal, 0.8f }, { Plastic, 0.5f }, { Sisal, 0.25f }, { Scales, 0.25f }, { Tire, 0.2f }, { Sand, 0.6f }, { Stone, 0.5f },
        };

        public static float TileSize(string surface)
        {
            float size;
            return surface != null && TileSizes.TryGetValue(surface, out size) ? size : 1f;
        }

        public static bool IsKnown(string surface)
        {
            return surface != null && TileSizes.ContainsKey(surface);
        }

        /// <summary>
        /// The surface for a model-pack material name (the "usemtl" names in the Kenney furniture kit:
        /// wood, woodDark, carpet, carpetBlue, metalDark, plant, fur, ...). Glass and lamp shades stay plain,
        /// so they keep their clean look. Unknown names stay plain too.
        /// </summary>
        public static string ForMaterial(string materialName)
        {
            if (string.IsNullOrEmpty(materialName)) return null;
            string m = materialName.ToLowerInvariant();
            if (m.StartsWith("glass", StringComparison.Ordinal) || m.StartsWith("lamp", StringComparison.Ordinal)) return null;
            if (m.StartsWith("wood", StringComparison.Ordinal)) return Wood;
            if (m.StartsWith("carpet", StringComparison.Ordinal) || m.StartsWith("fabric", StringComparison.Ordinal) ||
                m.StartsWith("cloth", StringComparison.Ordinal) || m.StartsWith("cushion", StringComparison.Ordinal)) return Fabric;
            if (m.StartsWith("fur", StringComparison.Ordinal)) return Fur;
            if (m.StartsWith("plant", StringComparison.Ordinal) || m.StartsWith("leaf", StringComparison.Ordinal)) return Leaves;
            if (m.StartsWith("metal", StringComparison.Ordinal)) return Metal;
            if (m == "_defaultmat" || m.StartsWith("plastic", StringComparison.Ordinal)) return Plastic;
            return null;
        }

        /// <summary>
        /// Texture coordinates for every vertex of the mesh, by box projection: each vertex takes the two axes
        /// across the side its normal points to most (a top uses X and Z, a front X and Y, a side Z and Y),
        /// divided by the surface's tile size. That needs no hand-made unwrap, and the pattern keeps the same size
        /// on every piece. Returns two floats (u, v) per vertex.
        /// </summary>
        public static float[] BoxUvs(ShapeMesh mesh, float tileSize)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (!(tileSize > 0f)) tileSize = 1f;
            var uvs = new float[mesh.Vertices.Count * 2];
            for (int i = 0; i < mesh.Vertices.Count; i++)
            {
                V3 p = mesh.Vertices[i];
                V3 n = i < mesh.Normals.Count ? mesh.Normals[i] : V3.Up;
                float ax = Math.Abs(n.X), ay = Math.Abs(n.Y), az = Math.Abs(n.Z);
                float u, v;
                if (ay >= ax && ay >= az) { u = p.X; v = p.Z; }      // top or bottom
                else if (ax >= az) { u = p.Z; v = p.Y; }             // left or right side
                else { u = p.X; v = p.Y; }                           // front or back
                uvs[i * 2] = u / tileSize;
                uvs[i * 2 + 1] = v / tileSize;
            }
            return uvs;
        }
    }
}
