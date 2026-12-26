using System;
using System.Collections.Generic;
using UnityEngine;

namespace WobblyMods.HouseMenu
{
    /// <summary>
    /// Keeps a catfish ride's car parts hidden. Hiding the vehicle's renderers once, when the catfish goes on,
    /// missed parts that show up later: the game's LODGroups switch renderers back on as the camera moves, and
    /// parts such as wheels, lights or damage pieces are turned on or made after the catfish was added. Those
    /// poked through the fish (Ted's list, item 10).
    /// This (1) switches off the vehicle's LODGroups so they stop re-enabling renderers, and (2) every half
    /// second hides any renderer of the vehicle that isn't the fish, a rider, or a particle effect.
    /// Everything it changed is put back when the fish is destroyed (picking Catfish again, or "every car" off).
    /// Visual only; never touches colliders, physics or the game's own scripts.
    /// </summary>
    internal sealed class RideHideKeeper : MonoBehaviour
    {
        private const float SweepSeconds = 0.5f;

        private GameObject _vehicle;
        private List<Renderer> _hidden;
        private Func<Renderer, bool> _isRider;
        private readonly List<LODGroup> _lodsTurnedOff = new List<LODGroup>();
        private readonly HashSet<Renderer> _known = new HashSet<Renderer>();
        private float _nextSweep;

        /// <param name="hidden">The ride's own list of hidden renderers; this adds the late ones, so they are put back too.</param>
        public void Init(GameObject vehicle, List<Renderer> hidden, Func<Renderer, bool> isRider)
        {
            _vehicle = vehicle;
            _hidden = hidden;
            _isRider = isRider;
            foreach (Renderer r in hidden) _known.Add(r);
            foreach (LODGroup lod in vehicle.GetComponentsInChildren<LODGroup>(true))
            {
                if (lod != null && lod.enabled && !lod.transform.IsChildOf(transform))
                {
                    lod.enabled = false;
                    _lodsTurnedOff.Add(lod);
                }
            }
            _nextSweep = Time.unscaledTime + SweepSeconds;
        }

        private void LateUpdate()
        {
            if (_vehicle == null || Time.unscaledTime < _nextSweep) return;
            _nextSweep = Time.unscaledTime + SweepSeconds;
            try
            {
                Sweep();
            }
            catch (Exception e)
            {
                // Never let a visual tidy-up break the game loop; stop trying on this ride.
                Plugin.Log.LogWarning("Catfish ride: hiding late car parts failed (" + e.Message + "); switching that off for this ride.");
                enabled = false;
            }
        }

        private void Sweep()
        {
            foreach (Renderer r in _vehicle.GetComponentsInChildren<Renderer>())
            {
                if (r == null || !r.enabled) continue;
                if (r is ParticleSystemRenderer) continue;
                if (r.transform.IsChildOf(transform)) continue; // the fish itself
                if (_isRider(r)) continue;                      // players stay visible
                r.enabled = false;
                if (_known.Add(r)) _hidden.Add(r); // a part the game keeps switching back on is listed once
            }
        }

        private void OnDestroy()
        {
            foreach (LODGroup lod in _lodsTurnedOff)
            {
                if (lod != null) lod.enabled = true;
            }
            _lodsTurnedOff.Clear();
        }
    }
}
