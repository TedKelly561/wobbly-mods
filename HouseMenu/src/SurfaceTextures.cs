using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WobblyMods.Core.Shapes;

namespace WobblyMods.HouseMenu
{
    /// <summary>
    /// The surface pictures (wood grain, fabric, fur, ...) for our own models, and the model packs' own pictures
    /// (the KayKit colour atlases). Surface pictures are read from
    /// plugins\WobblyMods\models\textures\&lt;surface&gt;.png (Core Surfaces lists the names). Each is loaded once.
    /// If a picture is missing or can't be read, that surface stays plain colour and nothing else changes.
    /// </summary>
    internal static class SurfaceTextures
    {
        private static readonly Dictionary<string, Texture2D> Loaded = new Dictionary<string, Texture2D>();

        public static string Folder
        {
            get { return Path.Combine(Path.Combine(Path.Combine(BepInEx.Paths.PluginPath, "WobblyMods"), "models"), "textures"); }
        }

        /// <summary>The texture for that surface, or null (plain colour).</summary>
        public static Texture2D Get(string surface)
        {
            if (!Surfaces.IsKnown(surface)) return null;
            return Load(surface, Path.Combine(Folder, surface + ".png"));
        }

        /// <summary>A model's own picture (full path, from ModelPack), or null if it can't be read.</summary>
        public static Texture2D GetFile(string path)
        {
            return string.IsNullOrEmpty(path) ? null : Load("file:" + path, path);
        }

        private static Texture2D Load(string key, string path)
        {
            string surface = Path.GetFileNameWithoutExtension(path);
            Texture2D tex;
            if (Loaded.TryGetValue(key, out tex)) return tex;
            tex = null;
            try
            {
                if (File.Exists(path))
                {
                    tex = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "Surface " + surface };
                    if (ImageConversion.LoadImage(tex, File.ReadAllBytes(path), false))
                    {
                        tex.wrapMode = TextureWrapMode.Repeat;
                        tex.filterMode = FilterMode.Trilinear;
                        tex.anisoLevel = 4;
                        tex.Apply(true, true); // mipmaps, then free the CPU copy
                        Plugin.Log.LogInfo("Surface " + surface + ": " + tex.width + " x " + tex.height + " from " + path);
                    }
                    else
                    {
                        Plugin.Log.LogWarning("Surface " + surface + ": " + path + " isn't a picture Unity can read; plain colour instead.");
                        UnityEngine.Object.Destroy(tex);
                        tex = null;
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Surface " + surface + ": reading " + path + " failed (" + e.Message + "); plain colour instead.");
                tex = null;
            }
            Loaded[key] = tex;
            return tex;
        }

        /// <summary>Puts the surface's picture on a material (both property names, as for colours).</summary>
        public static bool Apply(Material m, string surface)
        {
            Texture2D tex = Get(surface);
            if (tex == null) return false;
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            return true;
        }
    }
}
