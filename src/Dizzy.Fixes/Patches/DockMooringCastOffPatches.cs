using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Dizzy.Fixes
{
    // The boat-end coil is MooringRopeLengthAdjuster. Vanilla left-click
    // picks it up to pay the line in/out. Vanilla right-click does the
    // same PickUpItem. Cast-off is walking to the dock knot and picking
    // it up (Unmoor on PickupableBoatMooringRope.OnPickup).
    internal static class BoatMooringCastOff
    {
        internal static bool Enabled()
        {
            return FixesConfig.RightClickBoatMooringCastOff != null
                && FixesConfig.RightClickBoatMooringCastOff.Value;
        }

        internal static bool TryCastOff(MooringRopeLengthAdjuster coil)
        {
            if (!Enabled() || coil == null)
                return false;

            PickupableBoatMooringRope rope = coil.mooringRope;
            Plugin.Log.LogInfo("RightClickBoatMooringCastOff: right-click on coil '" + coil.name
                + "' held=" + (coil.held != null)
                + " rope=" + (rope != null ? DockMooringRetie.Describe(rope) : "null")
                + " moored=" + (rope != null && rope.IsMoored()));

            if (coil.held != null)
                return false;
            if (rope == null || !rope.IsMoored())
                return false;

            try
            {
                rope.Unmoor();
                // Not rope.OnDrop(): Unmoor re-enables the cleat collider and
                // OnDrop throws the line to the nearest cleat closer than the
                // boat, which is the one the knot is sitting on, so the
                // trigger ties it straight back. Send it home instead.
                ReturnToBoat(rope);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("RightClickBoatMooringCastOff: Unmoor failed: " + e.Message);
                return false;
            }

            // Vanilla unmoor is PickUpItem on the dock knot, which plays
            // itemPickup. This path never picks the rope up, so play it here.
            Plugin.Log.LogInfo("RightClickBoatMooringCastOff: cast off " + DockMooringRetie.Describe(rope) + ".");
            if (UISoundPlayer.instance != null)
                UISoundPlayer.instance.PlayUISound(UISounds.itemPickup, 0.45f, 1.5f);

            if (Plugin.Instance != null)
                Plugin.Instance.StartCoroutine(CheckLater(rope));

            return true;
        }

        private static readonly AccessTools.FieldRef<PickupableBoatMooringRope, Vector3> InitialPos =
            AccessTools.FieldRefAccess<PickupableBoatMooringRope, Vector3>("initialPos");

        private static readonly AccessTools.FieldRef<PickupableBoatMooringRope, Quaternion> InitialRot =
            AccessTools.FieldRefAccess<PickupableBoatMooringRope, Quaternion>("initialRot");

        private static readonly AccessTools.FieldRef<PickupableBoatMooringRope, bool> Throwing =
            AccessTools.FieldRefAccess<PickupableBoatMooringRope, bool>("throwing");

        private static readonly MethodInfo ThrowLocal =
            AccessTools.Method(typeof(PickupableBoatMooringRope), "ThrowRopeSequenceLocal");

        private static void ReturnToBoat(PickupableBoatMooringRope rope)
        {
            Vector3 home = InitialPos(rope);
            rope.transform.localRotation = InitialRot(rope);
            if (ThrowLocal != null)
            {
                rope.StartCoroutine((IEnumerator)ThrowLocal.Invoke(rope, new object[] { home }));
            }
            else
            {
                Plugin.Log.LogWarning("RightClickBoatMooringCastOff: ThrowRopeSequenceLocal not found; snapping line home.");
                rope.ResetRopePos();
            }
        }

        private static IEnumerator CheckLater(PickupableBoatMooringRope rope)
        {
            yield return new WaitForSeconds(1.5f);
            if (rope == null)
                yield break;
            bool moored = rope.IsMoored();
            bool atBoat = rope.IsAtInitialPos();
            Plugin.Log.LogInfo("RightClickBoatMooringCastOff: 1.5 s after cast off " + DockMooringRetie.Describe(rope)
                + " moored=" + moored + " atBoat=" + atBoat
                + " held=" + (rope.held != null) + " throwing=" + Throwing(rope)
                + " offset=" + Vector3.Distance(rope.transform.localPosition, InitialPos(rope)).ToString("0.00") + " m");

            // ThrowRopeSequenceLocal stops once its timer passes 0.8 s, so one
            // long frame (common right after loading) can leave the line
            // floating partway home. Put it back if nothing else has it.
            if (!moored && !atBoat && rope.held == null && !Throwing(rope))
            {
                rope.ResetRopePos();
                Plugin.Log.LogInfo("RightClickBoatMooringCastOff: line stopped short of the boat; snapped " + DockMooringRetie.Describe(rope) + " home.");
            }
        }
    }

    [HarmonyPatch(typeof(MooringRopeLengthAdjuster), nameof(MooringRopeLengthAdjuster.OnAltActivate), typeof(GoPointer))]
    internal static class BoatMooringCastOffPatch
    {
        private static bool Prefix(MooringRopeLengthAdjuster __instance)
        {
            return !BoatMooringCastOff.TryCastOff(__instance);
        }
    }

    // Vanilla shows only the Activate key on the boat coil, labelled
    // "change length". With cast-off on, that key unties, and the PickUp
    // key is the one that changes length (issue #14).
    [HarmonyPatch(typeof(LookUI), nameof(LookUI.ShowLookText))]
    internal static class BoatMooringCastOffTooltipPatch
    {
        private static readonly AccessTools.FieldRef<LookUI, TextMesh> ControlsText =
            AccessTools.FieldRefAccess<LookUI, TextMesh>("controlsText");

        private static readonly MethodInfo ShowLicon = AccessTools.Method(typeof(LookUI), "ShowLicon");

        private static void Postfix(LookUI __instance, GoPointerButton button)
        {
            if (!BoatMooringCastOff.Enabled() || ShowLicon == null)
                return;
            MooringRopeLengthAdjuster coil = button as MooringRopeLengthAdjuster;
            if (coil == null || coil.mooringRope == null || !coil.mooringRope.IsMoored())
                return;

            TextMesh controls = ControlsText(__instance);
            // Only rewrite the vanilla coil prompt; leave it alone when the
            // controls text is off or something else wrote it.
            if (controls == null || controls.text != "\nchange length")
                return;

            ShowLicon.Invoke(__instance, null);
            controls.text = "change length\nuntie";
        }
    }
}
