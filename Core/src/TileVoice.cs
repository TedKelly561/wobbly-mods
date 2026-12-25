using System;
using System.Collections.Generic;
using System.Text;

namespace WobblyMods.Core
{
    /// <summary>
    /// Pure logic for "menu tiles say their names aloud": which clip file belongs to a label, which labels need
    /// a clip, and when to speak (only once focus has rested on a tile, so skimming past tiles stays quiet).
    /// No Unity here; the mod plays the clips (HouseMenu/src/TileVoice.cs).
    /// </summary>
    public static class TileVoiceNames
    {
        /// <summary>Clip file name (without the extension) for a tile label: lower case a-z and 0-9, other runs become one '-'.</summary>
        public static string Slug(string label)
        {
            if (string.IsNullOrEmpty(label)) return "";
            var sb = new StringBuilder();
            bool pendingDash = false;
            foreach (char raw in label)
            {
                char c = char.ToLowerInvariant(raw);
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    if (pendingDash && sb.Length > 0) sb.Append('-');
                    pendingDash = false;
                    sb.Append(c);
                }
                else
                {
                    pendingDash = true;
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Every distinct tile label reachable from a page, in first-seen order, including sub-pages.
        /// Duplicate labels (same slug) are listed once. Items without a label are skipped.
        /// </summary>
        public static List<string> Collect(MenuPage root)
        {
            var result = new List<string>();
            if (root == null) return result;
            var seenPages = new HashSet<MenuPage>();
            var seenSlugs = new HashSet<string>();
            Walk(root, seenPages, seenSlugs, result);
            return result;
        }

        private static void Walk(MenuPage page, HashSet<MenuPage> seenPages, HashSet<string> seenSlugs, List<string> result)
        {
            if (page == null || !seenPages.Add(page)) return;
            foreach (MenuTab tab in page.Tabs)
            {
                foreach (MenuItem item in tab.Items)
                {
                    string slug = Slug(item.Label);
                    if (slug.Length > 0 && seenSlugs.Add(slug)) result.Add(item.Label);
                    Walk(item.SubPage, seenPages, seenSlugs, result);
                }
            }
        }
    }

    /// <summary>
    /// Decides when a focused tile should be spoken: after focus has stayed on the same tile for
    /// <see cref="DelaySeconds"/>, once. Moving focus again before that cancels the pending speech.
    /// </summary>
    public sealed class TileSpeakGate
    {
        public float DelaySeconds;

        private string _pending;
        private float _since;

        public TileSpeakGate(float delaySeconds = 0.3f)
        {
            DelaySeconds = delaySeconds < 0f ? 0f : delaySeconds;
        }

        /// <summary>Focus landed on a tile (null or empty label = nothing to say, cancels any pending one).</summary>
        public void Focus(string label, float now)
        {
            _pending = string.IsNullOrEmpty(label) ? null : label;
            _since = now;
        }

        /// <summary>Forget any pending tile (menu closed or page changed).</summary>
        public void Cancel()
        {
            _pending = null;
        }

        /// <summary>Call every frame. Returns the label to speak now, or null.</summary>
        public string Tick(float now)
        {
            if (_pending == null || now - _since < DelaySeconds) return null;
            string label = _pending;
            _pending = null;
            return label;
        }
    }
}
