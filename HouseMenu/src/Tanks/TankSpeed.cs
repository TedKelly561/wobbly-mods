using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WobblyMods.HouseMenu.Tanks
{
    /// <summary>
    /// Speed-ups for the Big aquarium on a weak graphics card (the Steam Deck). Nothing here changes what you see
    /// from where you stand; each piece removes work that no one can see.
    ///
    ///  1. Shadows: the sun can't reach floors 1 to 4 (the walls and the top floor's slab stop it), so a shadow
    ///     drawn for a fish, plant or rock down there is drawn for nothing. Their shadow casting is turned off,
    ///     which also cuts their cost in the sun's shadow pass. The walls, slabs, the river tank and the ramp
    ///     and bounce-pad openings (where sunlight can come down) keep their shadows.
    ///  2. Far lights: a light only brightens things inside its own range, so a lamp or ripple light that is much
    ///     farther than its range from every player is switched off until someone comes near.
    ///
    /// Both can be turned off in the config ([Aquarium] QuietShadows and FarLights).
    /// </summary>
    internal static class TankSpeed
    {
        public static bool QuietShadows = true;
        public static bool FarLights = true;

        // Sunlight can come down through the ramp well (x > 17) and the bounce-pad openings (x < -19).
        private const float OpenSideRight = 17f, OpenSideLeft = -19f;

        /// <summary>Call once after the building is built. top = the height of the top floor, in the building's own units.</summary>
        public static void Apply(Transform building, float top)
        {
            if (building == null) return;
            int quiet = 0, lights = 0;
            if (QuietShadows) quiet = DropHiddenShadows(building, building.Find("Redtail river"), top);
            if (FarLights)
            {
                Light[] all = building.GetComponentsInChildren<Light>();
                lights = all.Length;
                if (lights > 0) building.gameObject.AddComponent<FarLightCuller>().Setup(building, all);
            }
            Plugin.Log.LogInfo("Big aquarium speed-ups: shadows off for " + quiet + " parts, " + lights + " lights switch off when you are far away.");
        }

        private static int DropHiddenShadows(Transform building, Transform river, float top)
        {
            int count = 0;
            float scale = Mathf.Max(0.0001f, Mathf.Abs(building.lossyScale.y));
            foreach (Renderer r in building.GetComponentsInChildren<Renderer>())
            {
                if (r == null || r.shadowCastingMode == ShadowCastingMode.Off) continue;
                if (river != null && r.transform.IsChildOf(river)) continue;   // the river is open to the sky: leave it as it was
                Bounds world = r.bounds;
                Vector3 center = building.InverseTransformPoint(world.center);
                float reachUp = world.extents.y / scale;
                if (center.y + reachUp >= top - 0.2f) continue;                 // the top floor, the top slab and the tall outer walls keep theirs
                if (center.x > OpenSideRight || center.x < OpenSideLeft) continue;
                r.shadowCastingMode = ShadowCastingMode.Off;
                count++;
            }
            return count;
        }
    }

    /// <summary>
    /// Switches off the aquarium's lights that are far from every player (more than their own range plus a margin),
    /// and back on when someone comes near. Checks twice a second. If no player can be found, every light stays on.
    /// </summary>
    internal sealed class FarLightCuller : MonoBehaviour
    {
        private const float Margin = 30f;      // meters beyond a light's range before it goes off
        private const float Hysteresis = 6f;   // and it only comes back on this much sooner, so it never flickers
        private Transform _building;
        private Light[] _lights;
        private float _next;

        public void Setup(Transform building, Light[] lights)
        {
            _building = building;
            _lights = lights;
        }

        private void Update()
        {
            if (Time.unscaledTime < _next || _lights == null) return;
            _next = Time.unscaledTime + 0.5f;
            List<Vector3> players = Visitors.Now();
            float scale = Mathf.Max(1f, Mathf.Abs(_building.lossyScale.y));
            foreach (Light light in _lights)
            {
                if (light == null) continue;
                bool want = true;
                if (players.Count > 0)
                {
                    float near = float.MaxValue;
                    Vector3 at = light.transform.position;
                    foreach (Vector3 p in players) near = Mathf.Min(near, (p - at).sqrMagnitude);
                    float reach = light.range * scale + Margin + (light.enabled ? Hysteresis : 0f);
                    want = near < reach * reach;
                }
                if (light.enabled != want) light.enabled = want;
            }
        }

        private void OnDisable()
        {
            // If the aquarium is switched off or removed, never leave its lights dark.
            if (_lights == null) return;
            foreach (Light light in _lights) if (light != null) light.enabled = true;
        }
    }
}
