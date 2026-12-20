using System.Collections.Generic;
using UnityEngine;
using WobblyMods.Core.Shapes;
using WobblyMods.HouseMenu.Tanks;

namespace WobblyMods.HouseMenu
{
    /// <summary>
    /// Turns models made in code with the shape library (Core/src/Shapes, e.g. RedtailModel) into Unity objects:
    /// one child per colored part. Visual only (no colliders). This is how Skylar's redtail gets into the game
    /// without the Unity kit.
    /// </summary>
    internal static class ShapeModels
    {
        private static readonly Dictionary<string, Mesh[]> MeshCache = new Dictionary<string, Mesh[]>();

        /// <summary>Skylar's redtail catfish: 1 unit long, nose toward +Z, belly down.</summary>
        public static GameObject Redtail()
        {
            return Build("Redtail catfish", RedtailModel.Build());
        }

        public static GameObject Build(string name, IList<ColoredMesh> parts)
        {
            Mesh[] meshes;
            if (!MeshCache.TryGetValue(name, out meshes))
            {
                meshes = new Mesh[parts.Count];
                for (int i = 0; i < parts.Count; i++) meshes[i] = ToMesh(parts[i], name + " part " + i);
                MeshCache[name] = meshes;
            }

            var root = new GameObject(name);
            for (int i = 0; i < parts.Count; i++)
            {
                var child = new GameObject("part " + i);
                child.transform.SetParent(root.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                Rgb c = parts[i].Color;
                child.AddComponent<MeshRenderer>().sharedMaterial = MaterialFor(new Color32(c.R, c.G, c.B, 255), parts[i].Surface, parts[i].Texture);
            }
            return root;
        }

        /// <summary>Like Build, but solid: each part gets a mesh collider (our meshes are made here, so they can be).</summary>
        public static GameObject BuildSolid(string name, IList<ColoredMesh> parts)
        {
            GameObject root = Build(name, parts);
            foreach (Transform child in root.transform)
            {
                MeshFilter mf = child.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) child.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            return root;
        }

        private static Mesh ToMesh(ColoredMesh part, string name)
        {
            ShapeMesh shape = part.Mesh;
            string surface = part.Surface;
            var verts = new List<Vector3>(shape.Vertices.Count);
            var normals = new List<Vector3>(shape.Normals.Count);
            foreach (V3 v in shape.Vertices) verts.Add(new Vector3(v.X, v.Y, v.Z));
            foreach (V3 n in shape.Normals) normals.Add(new Vector3(n.X, n.Y, n.Z));

            // The library's rule (cross(b-a, c-a) points outward) is Unity's front face. The reversed copies are a
            // safety net: if that ever turned out wrong in game, parts would look a bit dark instead of invisible.
            var tris = new List<int>(shape.Triangles.Count * 2);
            tris.AddRange(shape.Triangles);
            for (int i = 0; i + 2 < shape.Triangles.Count; i += 3)
            {
                tris.Add(shape.Triangles[i]); tris.Add(shape.Triangles[i + 2]); tris.Add(shape.Triangles[i + 1]);
            }

            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            if (part.Texture != null && part.Uvs != null && part.Uvs.Length == shape.Vertices.Count * 2)
            {
                // The model's own texture coordinates (KayKit colour atlas).
                var own = new List<Vector2>(shape.Vertices.Count);
                for (int i = 0; i < shape.Vertices.Count; i++) own.Add(new Vector2(part.Uvs[i * 2], part.Uvs[i * 2 + 1]));
                mesh.SetUVs(0, own);
            }
            else if (Surfaces.IsKnown(surface))
            {
                // Box-projected texture coordinates, so the surface picture wraps around with no hand-made unwrap.
                float[] uv = Surfaces.BoxUvs(shape, Surfaces.TileSize(surface));
                var uvs = new List<Vector2>(shape.Vertices.Count);
                for (int i = 0; i < shape.Vertices.Count; i++) uvs.Add(new Vector2(uv[i * 2], uv[i * 2 + 1]));
                mesh.SetUVs(0, uvs);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        // The surface pictures average about this bright (models\textures\README.md), so the colour is lifted by
        // as much to keep a textured piece as bright as its plain colour.
        private const float SurfaceBrightness = 0.85f;

        private static Material MaterialFor(Color32 color, string surface, string textureFile)
        {
            Texture2D own = textureFile != null ? SurfaceTextures.GetFile(textureFile) : null;
            if (own != null)
            {
                string ownKey = color.r + "," + color.g + "," + color.b + ",file:" + textureFile;
                Material t;
                if (!Materials.TryGetValue(ownKey, out t) || t == null)
                {
                    t = TankMaterials.Solid(color);
                    if (t.HasProperty("_MainTex")) t.SetTexture("_MainTex", own);
                    if (t.HasProperty("_BaseMap")) t.SetTexture("_BaseMap", own);
                    t.name = "Shape model " + System.IO.Path.GetFileNameWithoutExtension(textureFile);
                    t.enableInstancing = true;
                    Materials[ownKey] = t;
                }
                return t;
            }
            bool textured = SurfaceTextures.Get(surface) != null;
            string key = color.r + "," + color.g + "," + color.b + (textured ? "," + surface : "");
            Material m;
            if (!Materials.TryGetValue(key, out m) || m == null)
            {
                Color tint = color;
                if (textured)
                {
                    tint = new Color(Mathf.Min(1f, tint.r / SurfaceBrightness), Mathf.Min(1f, tint.g / SurfaceBrightness),
                                     Mathf.Min(1f, tint.b / SurfaceBrightness), 1f);
                }
                m = TankMaterials.Solid(tint);
                if (textured) SurfaceTextures.Apply(m, surface);
                m.name = textured ? "Shape model " + surface : "Shape model";
                m.enableInstancing = true; // sixty trees share six shapes: let the graphics card draw each shape in one go
                Materials[key] = m;
            }
            return m;
        }
    }
}
