using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using WobblyMods.Core;
using WobblyMods.HouseMenu.Tanks;
using WobblyMods.Visuals;

namespace WobblyMods.HouseMenu
{
    /// <summary>
    /// "A catfish in every train car" (Skylar's request, the last item of the fun-features list). Every train car in
    /// the loaded world gets its own redtail catfish and the car's own look is hidden; riders stay visible. Driving,
    /// seats and collisions stay the game's. Picking it again puts the cars back.
    ///
    /// UNBUILT / UNTESTED: nothing in the repo records how the game names its train objects, so cars are found by
    /// name (Core's TrainCarNames) and the first press also LOGS every train-like object it sees (name, path,
    /// renderer count, size) so the guess can be checked and fixed from the log. If it finds none it says so.
    /// Separate fish per car (not one long fish) so it works whatever the carriage layout turns out to be.
    /// </summary>
    internal static class TrainCatfish
    {
        private const int MaxCars = 40;

        private sealed class Car
        {
            public GameObject Root;
            public GameObject Fish;
            public readonly List<Renderer> Hidden = new List<Renderer>();
        }

        private static readonly List<Car> Cars = new List<Car>();
        private static bool _logged;

        /// <summary>Catfish on for every train car, or back to normal if already on. Returns a message for the menu.</summary>
        public static string Toggle()
        {
            if (Cars.Count > 0)
            {
                int n = 0;
                foreach (Car c in Cars)
                {
                    if (c.Root == null) { if (c.Fish != null) UnityEngine.Object.Destroy(c.Fish); continue; }
                    foreach (Renderer r in c.Hidden) if (r != null) r.enabled = true;
                    if (c.Fish != null) UnityEngine.Object.Destroy(c.Fish);
                    n++;
                }
                Cars.Clear();
                return "The train is back to normal. (" + n + ")";
            }

            List<GameObject> found;
            try { found = FindCars(!_logged); _logged = true; }
            catch (Exception e)
            {
                Plugin.Log.LogError("Train catfish: search failed: " + e);
                return "The train catfish got lost.";
            }
            if (found.Count == 0)
            {
                return "No train cars found. Stand near the train, then try again. (The log lists what was looked at.)";
            }

            int made = 0;
            foreach (GameObject car in found)
            {
                if (made >= MaxCars) break;
                try
                {
                    Car c = Apply(car);
                    if (c != null) { Cars.Add(c); made++; }
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("Train catfish: " + car.name + " skipped: " + e.Message);
                }
            }
            Plugin.Log.LogInfo("Train catfish: " + made + " of " + found.Count + " cars are catfish now.");
            return made > 0 ? "A catfish in every train car! (" + made + ")" : "The catfish couldn't swim in.";
        }

        private static Car Apply(GameObject car)
        {
            var c = new Car { Root = car };
            foreach (Renderer r in car.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || IsRider(r)) continue;
                c.Hidden.Add(r);
            }
            if (c.Hidden.Count == 0) return null;

            Bounds local;
            if (!LocalBounds(car.transform, c.Hidden, out local)) return null;

            GameObject fish = LoadFish();
            if (fish == null) return null;
            c.Fish = fish;
            FishTank.MakeVisualOnly(fish);
            fish.transform.SetParent(car.transform, false);
            fish.transform.localPosition = Vector3.zero;
            fish.transform.localRotation = Quaternion.identity;
            fish.transform.localScale = Vector3.one;

            bool sideways = local.size.x > local.size.z * 1.15f;
            float carLength = Mathf.Max(local.size.x, local.size.z);
            float fishLength = 1f;
            bool fishSideways = false;
            Bounds fishLocal = new Bounds();
            var fishRenderers = new List<Renderer>(fish.GetComponentsInChildren<Renderer>());
            if (LocalBounds(fish.transform, fishRenderers, out fishLocal))
            {
                fishLength = Mathf.Max(fishLocal.size.x, fishLocal.size.z);
                fishSideways = fishLocal.size.x > fishLocal.size.z * 1.15f;
            }
            if (sideways != fishSideways) fish.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            // A little shorter than the car so neighbouring fish don't overlap at the couplings.
            if (fishLength > 0.001f) fish.transform.localScale = Vector3.one * (carLength * 0.95f / fishLength);
            Vector3 fishCenter = fish.transform.localRotation * (fishLocal.center * fish.transform.localScale.x);
            fish.transform.localPosition = local.center - fishCenter;
            fish.AddComponent<Wiggle>().Mover = car.transform;

            foreach (Renderer r in c.Hidden) r.enabled = false;
            Plugin.Log.LogInfo("Train catfish: " + car.name + " " + local.size.x.ToString("0.0") + " x " + local.size.z.ToString("0.0") + " is a catfish.");
            return c;
        }

        /// <summary>
        /// Train-like objects in the loaded world, one per car. A matching object that holds two or more separate
        /// matching objects is the whole train, so its children are the cars. With log on, writes everything seen.
        /// </summary>
        private static List<GameObject> FindCars(bool log)
        {
            var matches = new HashSet<Transform>();
            foreach (Transform t in UnityEngine.Object.FindObjectsOfType<Transform>())
            {
                if (t == null || !t.gameObject.scene.IsValid()) continue;
                if (t.GetComponentInParent<Wiggle>() != null) continue; // our own fish
                if (TrainCarNames.LooksLikeCar(t.name) && t.GetComponentInChildren<Renderer>() != null) matches.Add(t);
            }

            var cars = new List<GameObject>();
            var sb = log ? new StringBuilder("Train catfish scan: " + matches.Count + " train-like objects.") : null;
            foreach (Transform t in matches)
            {
                if (HasMatchingAncestor(t, matches)) continue;
                Expand(t, matches, cars, 0);
            }
            if (log)
            {
                foreach (Transform t in matches)
                {
                    sb.Append("\n  ").Append(PathOf(t)).Append(" renderers=").Append(t.GetComponentsInChildren<Renderer>().Length)
                      .Append(" children=").Append(t.childCount).Append(cars.Contains(t.gameObject) ? "  <- CAR" : "");
                }
                Plugin.Log.LogInfo(sb.ToString());
            }
            return cars;
        }

        private static void Expand(Transform t, HashSet<Transform> matches, List<GameObject> cars, int depth)
        {
            var kids = new List<Transform>();
            TopMatches(t, matches, kids);
            if (kids.Count >= 2)
            {
                // Past the depth cap the nearest matches are taken as the cars, never the container.
                foreach (Transform k in kids)
                {
                    if (depth < 4) Expand(k, matches, cars, depth + 1);
                    else cars.Add(k.gameObject);
                }
            }
            else
            {
                cars.Add(t.gameObject);
            }
        }

        /// <summary>The matching objects directly below t (the nearest ones, not their own matching children).</summary>
        private static void TopMatches(Transform t, HashSet<Transform> matches, List<Transform> into)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                if (matches.Contains(c)) into.Add(c);
                else TopMatches(c, matches, into);
            }
        }

        private static bool HasMatchingAncestor(Transform t, HashSet<Transform> matches)
        {
            for (Transform p = t.parent; p != null; p = p.parent) if (matches.Contains(p)) return true;
            return false;
        }

        private static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (Transform p = t; p != null && parts.Count < 6; p = p.parent) parts.Insert(0, p.name);
            return string.Join("/", parts.ToArray());
        }

        private static GameObject LoadFish()
        {
            string problem;
            GameObject prefab = ModelLibrary.Load(CustomModels.AnimalsBundle, "RedtailCatfish", out problem);
            if (prefab != null)
            {
                GameObject fromKit = UnityEngine.Object.Instantiate(prefab);
                fromKit.name = "Redtail train catfish";
                return fromKit;
            }
            try
            {
                GameObject made = ShapeModels.Redtail();
                made.name = "Redtail train catfish";
                return made;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Train catfish: the code-built redtail failed: " + e.Message);
                return null;
            }
        }

        private static bool IsRider(Renderer r)
        {
            Type character = GameReflection.FindType("PlayerCharacter");
            return character != null && r.GetComponentInParent(character) != null;
        }

        private static bool LocalBounds(Transform root, List<Renderer> renderers, out Bounds bounds)
        {
            bounds = new Bounds();
            bool any = false;
            foreach (Renderer r in renderers)
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                Mesh mesh = null;
                SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (skinned != null) mesh = skinned.sharedMesh;
                else if (mf != null) mesh = mf.sharedMesh;
                if (mesh == null) continue;
                Bounds b = mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 inRoot = root.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if (!any) { bounds = new Bounds(inRoot, Vector3.zero); any = true; } else bounds.Encapsulate(inRoot);
                }
            }
            return any;
        }
    }
}
