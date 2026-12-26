using System.Collections.Generic;
using UnityEngine;
using WobblyMods.Core.Shapes;

namespace WobblyMods.HouseMenu.Tanks
{
    /// <summary>
    /// Surface pictures (sand, stone, wood, metal, plastic, leaves, rug) for the tanks, aquariums and lamps, which
    /// are built from Unity's plain boxes, cylinders and spheres. Two things are needed: a material that carries the
    /// picture (tinted by the part's colour, like our own models), and texture coordinates that follow the part's
    /// real size. Unity's built-in shapes are 1 unit wide, so a stretched box would also stretch the picture; Fit()
    /// gives each size its own copy of the shape with box-projected coordinates (the same idea as Surfaces.BoxUvs).
    /// If a picture is missing, the part keeps its plain colour and nothing else changes.
    /// </summary>
    internal static class TankSurfaces
    {
        // The surface pictures average about this bright, so the colour is lifted by as much (see ShapeModels).
        private const float SurfaceBrightness = 0.85f;

        private struct Key
        {
            public Color32 Color;
            public string Surface;
            public override int GetHashCode() { return (Color.r | Color.g << 8 | Color.b << 16 | Color.a << 24) ^ Surface.GetHashCode(); }
            public override bool Equals(object o)
            {
                if (!(o is Key)) return false;
                Key k = (Key)o;
                return k.Surface == Surface && k.Color.r == Color.r && k.Color.g == Color.g && k.Color.b == Color.b && k.Color.a == Color.a;
            }
        }

        private static readonly Dictionary<Key, Material> Materials = new Dictionary<Key, Material>();
        private static readonly Dictionary<Material, string> SurfaceOf = new Dictionary<Material, string>();
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        /// <summary>
        /// One shared material per colour and surface (never change it; see TankMaterials.Shared). Plain colour
        /// if that surface has no picture. FishTank.Box and Aquarium.Shape fit their shape's coordinates by themselves
        /// when given one of these.
        /// </summary>
        public static Material Shared(Color color, string surface)
        {
            if (SurfaceTextures.Get(surface) == null) return TankMaterials.Shared(color);
            var key = new Key { Color = color, Surface = surface };
            Material m;
            if (!Materials.TryGetValue(key, out m) || m == null)
            {
                Color tint = new Color(Mathf.Min(1f, color.r / SurfaceBrightness), Mathf.Min(1f, color.g / SurfaceBrightness),
                                       Mathf.Min(1f, color.b / SurfaceBrightness), 1f);
                m = TankMaterials.Solid(tint);
                SurfaceTextures.Apply(m, surface);
                m.name = "Tank " + surface + " (shared)";
                m.enableInstancing = TankMaterials.Instancing;
                Materials[key] = m;
                SurfaceOf[m] = surface;
            }
            return m;
        }

        /// <summary>Gives a shape you made yourself (a rock, a log) the surface, and fits its coordinates.</summary>
        public static void Apply(GameObject go, Color color, string surface)
        {
            Material m = Shared(color, surface);
            go.GetComponent<Renderer>().sharedMaterial = m;
            FitFor(go, m);
        }

        /// <summary>Fits the shape's coordinates if the material came from Shared(); otherwise does nothing.</summary>
        public static void FitFor(GameObject go, Material material)
        {
            string surface;
            if (material != null && SurfaceOf.TryGetValue(material, out surface)) Fit(go, surface);
        }

        /// <summary>
        /// Replaces the shape's mesh with a copy whose coordinates follow its size: each vertex takes the two axes
        /// across the side its (scaled) normal points to most, in metres, divided by the surface's tile size.
        /// Copies are shared by every shape of the same kind, size and surface.
        /// </summary>
        public static void Fit(GameObject go, string surface)
        {
            var filter = go.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return;
            Mesh src = filter.sharedMesh;
            Vector3 s = go.transform.lossyScale; // the size it really has, parents included (call after SetParent)
            string id = src.name + "|" + surface + "|" + Mathf.Round(s.x * 100f) + "," + Mathf.Round(s.y * 100f) + "," + Mathf.Round(s.z * 100f);
            Mesh fitted;
            if (!Meshes.TryGetValue(id, out fitted) || fitted == null)
            {
                fitted = Object.Instantiate(src);
                fitted.name = id;
                Vector3[] v = src.vertices;
                Vector3[] n = src.normals;
                var uv = new Vector2[v.Length];
                float tile = Surfaces.TileSize(surface);
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 p = Vector3.Scale(v[i], s);
                    // A normal turns by the inverse of the scale.
                    Vector3 nn = i < n.Length ? new Vector3(n[i].x / SafeNonZero(s.x), n[i].y / SafeNonZero(s.y), n[i].z / SafeNonZero(s.z)) : Vector3.up;
                    float ax = Mathf.Abs(nn.x), ay = Mathf.Abs(nn.y), az = Mathf.Abs(nn.z);
                    Vector2 c;
                    if (ay >= ax && ay >= az) c = new Vector2(p.x, p.z);        // top or bottom
                    else if (az >= ax) c = new Vector2(p.x, p.y);               // front or back
                    else c = new Vector2(p.z, p.y);                             // sides
                    uv[i] = c / tile;
                }
                fitted.uv = uv;
                Meshes[id] = fitted;
            }
            filter.sharedMesh = fitted;
        }

        private static float SafeNonZero(float v)
        {
            return Mathf.Abs(v) < 0.0001f ? 0.0001f : v;
        }
    }
}
