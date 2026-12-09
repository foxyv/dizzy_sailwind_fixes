using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dizzy.Fixes
{
    // Vanilla SaveableObject.Load puts a saved tied line's dock end back at
    // its cleat (parented to Refs.shiftingWorld) but never calls MoorTo, so
    // mooredToSpring stays null and IsMoored() is false. The line looks tied
    // but holds nothing, and MooringRopeLengthAdjuster.Update turns the coil's
    // collider off, so right-click cast-off can't target it. Re-tie each
    // loaded line to the free cleat it sits on, retrying while dock scenes
    // finish loading.
    internal static class DockMooringRetie
    {
        private const float MaxCleatDistance = 1f;
        private const float RetryInterval = 0.5f;
        private const float GiveUpAfter = 60f;

        private static readonly AccessTools.FieldRef<PickupableBoatMooringRope, bool> WasKinematic =
            AccessTools.FieldRefAccess<PickupableBoatMooringRope, bool>("wasKinematic");

        private static readonly AccessTools.FieldRef<SaveableObject, bool> Loaded =
            AccessTools.FieldRefAccess<SaveableObject, bool>("loaded");

        private class Pending
        {
            public float Since;
            public float NextTry;
            public int Tries;
        }

        private static readonly Dictionary<PickupableBoatMooringRope, Pending> PendingLines =
            new Dictionary<PickupableBoatMooringRope, Pending>();

        internal static bool Enabled()
        {
            return FixesConfig.RetieLoadedDockLines != null
                && FixesConfig.RetieLoadedDockLines.Value;
        }

        internal static void AfterLoad(SaveableObject saveable, SaveObjectData data)
        {
            if (saveable == null || data == null || !data.extraSetting)
                return;
            PickupableBoatMooringRope rope = saveable.GetComponent<PickupableBoatMooringRope>();
            if (rope == null)
                return;

            bool loaded = Loaded(saveable);
            Plugin.Log.LogInfo("RetieLoadedDockLines: loaded tied line " + Describe(rope)
                + " moored=" + rope.IsMoored() + " vanillaLoaded=" + loaded
                + " pos=" + rope.transform.position + " enabled=" + Enabled());

            if (!Enabled() || !loaded || rope.IsMoored())
                return;

            PendingLines[rope] = new Pending { Since = Time.unscaledTime, NextTry = 0f };
        }

        internal static void AfterRopeUpdate(PickupableBoatMooringRope rope)
        {
            if (PendingLines.Count == 0 || rope == null)
                return;
            Pending pending;
            if (!PendingLines.TryGetValue(rope, out pending))
                return;

            if (rope.IsMoored())
            {
                PendingLines.Remove(rope);
                Plugin.Log.LogInfo("RetieLoadedDockLines: " + Describe(rope) + " was tied by something else after "
                    + pending.Tries + " tries.");
                return;
            }
            if (rope.held != null)
            {
                PendingLines.Remove(rope);
                Plugin.Log.LogInfo("RetieLoadedDockLines: " + Describe(rope) + " was picked up before it was re-tied.");
                return;
            }
            if (Time.unscaledTime < pending.NextTry)
                return;
            pending.NextTry = Time.unscaledTime + RetryInterval;
            pending.Tries++;

            float nearest;
            GPButtonDockMooring cleat = FindCleat(rope, out nearest);
            if (cleat != null)
            {
                rope.MoorTo(cleat);
                // Let vanilla Update reset the length once the boat stops
                // being kinematic after load (BoatRigidbodyFix).
                WasKinematic(rope) = true;
                PendingLines.Remove(rope);
                Plugin.Log.LogInfo("RetieLoadedDockLines: re-tied " + Describe(rope) + " to " + cleat.name
                    + " (" + nearest.ToString("0.00") + " m) after " + pending.Tries + " tries.");
                return;
            }

            if (Time.unscaledTime - pending.Since > GiveUpAfter)
            {
                PendingLines.Remove(rope);
                Plugin.Log.LogWarning("RetieLoadedDockLines: gave up on " + Describe(rope) + " at " + rope.transform.position
                    + "; nearest free cleat " + (float.IsPositiveInfinity(nearest) ? "none" : nearest.ToString("0.00") + " m")
                    + " after " + pending.Tries + " tries.");
            }
        }

        private static GPButtonDockMooring FindCleat(PickupableBoatMooringRope rope, out float nearest)
        {
            nearest = float.PositiveInfinity;
            Rigidbody boat = rope.GetBoatRigidbody();
            if (boat == null)
                return null;

            Vector3 end = rope.transform.position;
            GPButtonDockMooring best = null;
            foreach (GPButtonDockMooring c in Resources.FindObjectsOfTypeAll<GPButtonDockMooring>())
            {
                if (c == null || !c.gameObject.activeInHierarchy)
                    continue;
                Scene scene = c.gameObject.scene;
                if (!scene.IsValid() || !scene.isLoaded)
                    continue;
                if (c.transform.IsChildOf(boat.transform))
                    continue;
                if (c.spring == null)
                    c.spring = c.GetComponent<SpringJoint>();
                if (c.spring == null || c.spring.connectedBody != null)
                    continue;

                float d = Vector3.Distance(c.transform.position, end);
                if (d < nearest)
                {
                    nearest = d;
                    best = c;
                }
            }
            return nearest <= MaxCleatDistance ? best : null;
        }

        internal static string Describe(PickupableBoatMooringRope rope)
        {
            Rigidbody boat = rope.GetBoatRigidbody();
            return "'" + rope.name + "' on " + (boat != null ? boat.name : "?");
        }
    }

    [HarmonyPatch(typeof(SaveableObject), nameof(SaveableObject.Load))]
    internal static class DockMooringRetieLoadPatch
    {
        private static void Postfix(SaveableObject __instance, SaveObjectData data)
        {
            DockMooringRetie.AfterLoad(__instance, data);
        }
    }

    [HarmonyPatch(typeof(PickupableBoatMooringRope), "Update")]
    internal static class DockMooringRetieUpdatePatch
    {
        private static void Postfix(PickupableBoatMooringRope __instance)
        {
            DockMooringRetie.AfterRopeUpdate(__instance);
        }
    }
}
