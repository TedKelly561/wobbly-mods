using System;
using System.Collections.Generic;
using System.Globalization;

namespace WobblyMods.Core.Shapes
{
    /// <summary>
    /// Reads a Wavefront .obj model (and its .mtl colours) into coloured shape meshes, one per material.
    /// This is how the free furniture pack gets into the game without the Unity editor.
    ///
    /// .obj files are right-handed with counter-clockwise front faces; the game (Unity) is left-handed. So X is
    /// negated and each face's order is reversed, which keeps the library's rule (cross(b-a, c-a) points outward)
    /// and stops the model from coming out mirrored. Faces with more than three corners are split as a fan.
    /// Normals are flat, per face (the low-poly look), except for materials with a picture (map_Kd, as in the KayKit
    /// packs): those keep the file's texture coordinates and normals, and the part names its picture in Texture.
    /// Bad lines are skipped, never thrown on: a broken file gives fewer faces, not a crash.
    /// </summary>
    public static class ObjModel
    {
        public static List<ColoredMesh> Parse(string objText, string mtlText, Rgb fallback)
        {
            Dictionary<string, Rgb> colors = ParseMaterials(mtlText);
            Dictionary<string, string> textures = ParseTextures(mtlText);
            var positions = new List<V3>();
            var texCoords = new List<float>();
            var fileNormals = new List<V3>();
            var order = new List<string>();
            var meshes = new Dictionary<string, ShapeMesh>();
            var partUvs = new Dictionary<string, List<float>>();
            string material = "";
            var corners = new List<int>();
            var cornerUv = new List<int>();
            var cornerNormal = new List<int>();

            foreach (string raw in SplitLines(objText))
            {
                string line = raw.Trim();
                if (line.Length < 2 || line[0] == '#') continue;
                string[] t = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

                if (t[0] == "v" && t.Length >= 4)
                {
                    float x, y, z;
                    if (Num(t[1], out x) && Num(t[2], out y) && Num(t[3], out z)) positions.Add(new V3(-x, y, z));
                    else positions.Add(V3.Zero); // keep the numbering of later vertices right
                }
                else if (t[0] == "vt" && t.Length >= 3)
                {
                    float u, v;
                    if (!Num(t[1], out u)) u = 0f;
                    if (!Num(t[2], out v)) v = 0f;
                    texCoords.Add(u);
                    texCoords.Add(v);
                }
                else if (t[0] == "vn" && t.Length >= 4)
                {
                    float x, y, z;
                    if (Num(t[1], out x) && Num(t[2], out y) && Num(t[3], out z)) fileNormals.Add(new V3(-x, y, z));
                    else fileNormals.Add(V3.Up);
                }
                else if (t[0] == "usemtl")
                {
                    material = t.Length > 1 ? t[1] : "";
                }
                else if (t[0] == "f" && t.Length >= 4)
                {
                    corners.Clear();
                    cornerUv.Clear();
                    cornerNormal.Clear();
                    bool ok = true;
                    for (int i = 1; i < t.Length; i++)
                    {
                        string[] refs = t[i].Split('/');
                        int index;
                        if (!Index(refs[0], positions.Count, out index)) { ok = false; break; }
                        corners.Add(index);
                        int uv, n;
                        cornerUv.Add(refs.Length > 1 && Index(refs[1], texCoords.Count / 2, out uv) ? uv : -1);
                        cornerNormal.Add(refs.Length > 2 && Index(refs[2], fileNormals.Count, out n) ? n : -1);
                    }
                    if (!ok || corners.Count < 3) continue;

                    ShapeMesh mesh;
                    if (!meshes.TryGetValue(material, out mesh))
                    {
                        mesh = new ShapeMesh();
                        meshes[material] = mesh;
                        order.Add(material);
                        if (textures.ContainsKey(material)) partUvs[material] = new List<float>();
                    }
                    List<float> uvs;
                    partUvs.TryGetValue(material, out uvs);
                    for (int i = 1; i + 1 < corners.Count; i++)
                    {
                        // Reversed order (a, c, b) because X was negated.
                        int[] pick = { 0, i + 1, i };
                        V3 a = positions[corners[0]], b = positions[corners[i + 1]], c = positions[corners[i]];
                        V3 normal = V3.Cross(b - a, c - a);
                        if (normal.Length < 1e-9f) continue;
                        normal = normal.Normalized;
                        V3[] at = { a, b, c };
                        int[] made = new int[3];
                        for (int k = 0; k < 3; k++)
                        {
                            // Textured packs (KayKit) are modelled with soft edges, so they keep the file's own
                            // normals; plain-colour packs keep the flat low-poly look.
                            int ni = cornerNormal[pick[k]];
                            V3 useNormal = uvs != null && ni >= 0 ? fileNormals[ni] : normal;
                            made[k] = mesh.AddVertex(at[k], useNormal);
                            if (uvs != null)
                            {
                                int ti = cornerUv[pick[k]];
                                uvs.Add(ti >= 0 ? texCoords[ti * 2] : 0f);
                                uvs.Add(ti >= 0 ? texCoords[ti * 2 + 1] : 0f);
                            }
                        }
                        mesh.AddTriangle(made[0], made[1], made[2]);
                    }
                }
            }

            var parts = new List<ColoredMesh>();
            foreach (string name in order)
            {
                if (meshes[name].Triangles.Count == 0) continue;
                Rgb color;
                var part = new ColoredMesh(meshes[name], colors.TryGetValue(name, out color) ? color : fallback, Surfaces.ForMaterial(name));
                string texture;
                if (textures.TryGetValue(name, out texture))
                {
                    // The model brings its own picture (a colour atlas), so no surface picture goes on top.
                    part.Texture = texture;
                    part.Uvs = partUvs[name].ToArray();
                    part.Surface = null;
                }
                parts.Add(part);
            }
            return parts;
        }

        private static bool Index(string text, int count, out int index)
        {
            index = -1;
            if (string.IsNullOrEmpty(text)) return false;
            int value;
            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) return false;
            index = value < 0 ? count + value : value - 1;
            return index >= 0 && index < count;
        }

        /// <summary>Material name to its picture file (the "map_Kd" line), as written in the .mtl.</summary>
        public static Dictionary<string, string> ParseTextures(string mtlText)
        {
            var textures = new Dictionary<string, string>();
            string current = null;
            foreach (string raw in SplitLines(mtlText))
            {
                string line = raw.Trim();
                string[] t = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (t.Length == 0) continue;
                if (t[0] == "newmtl") current = t.Length > 1 ? t[1] : "";
                else if (t[0] == "map_Kd" && current != null && t.Length >= 2)
                {
                    // The file name is the last word (options such as -s may come before it).
                    string file = t[t.Length - 1].Replace('\\', '/');
                    if (file.IndexOf("..", StringComparison.Ordinal) < 0 && !file.StartsWith("/", StringComparison.Ordinal) && file.IndexOf(':') < 0)
                        textures[current] = file;
                }
            }
            return textures;
        }

        /// <summary>Material name to its diffuse colour (the "Kd r g b" line, 0 to 1 each).</summary>
        public static Dictionary<string, Rgb> ParseMaterials(string mtlText)
        {
            var colors = new Dictionary<string, Rgb>();
            string current = null;
            foreach (string raw in SplitLines(mtlText))
            {
                string[] t = raw.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (t.Length == 0) continue;
                if (t[0] == "newmtl") current = t.Length > 1 ? t[1] : "";
                else if (t[0] == "Kd" && current != null && t.Length >= 4)
                {
                    float r, g, b;
                    if (Num(t[1], out r) && Num(t[2], out g) && Num(t[3], out b)) colors[current] = new Rgb(Byte(r), Byte(g), Byte(b));
                }
            }
            return colors;
        }

        private static IEnumerable<string> SplitLines(string text)
        {
            return string.IsNullOrEmpty(text) ? new string[0] : text.Split('\n');
        }

        private static bool Num(string s, out float value)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                   !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static byte Byte(float unit)
        {
            if (unit <= 0f) return 0;
            if (unit >= 1f) return 255;
            return (byte)Math.Round(unit * 255f);
        }
    }
}
