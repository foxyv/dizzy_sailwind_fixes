# Bug Tracker

Bugs to fix later. Add new entries at the top of **Open**, and move an entry to **Fixed** once its fix ships. **Watch list** holds known risks nobody has reported yet; check it when a new bug comes in. **Will not fix** keeps entries we decided to leave alone, in case they come up again.

Copy this template for a new entry:

```markdown
### Short title

- **Reported:** YYYY-MM-DD
- **Area:** look and aim / held items / save and load / shops / sailing / UI
- **Steps:** what you did when it happened
- **Expected:** what should happen
- **Actual:** what happens instead
- **Notes:** how often, related fixes, ideas
```

## Open

### Fix descriptions are hard to understand

- **Reported:** 2026-10-03 (several users)
- **Area:** config / docs
- **Steps:** Read a fix's description in `com.dizzy.sailwind.fixes.cfg`, in the in-game ConfigurationManager, or in the README fixes table.
- **Expected:** A short, plain line on what the fix changes for the player, so users can decide whether to turn it off.
- **Actual:** Users report the descriptions are bad: hard to follow, and they don't explain what each fix does.
- **Notes:** The 32 descriptions in `FixesConfig.cs` average 44 words; the longest are `AlignPlacedItemToSurface` (92), `KeepChipLogDeployed` (78), `DropBigCratePastOtherCrates` (65), `KeepCrateContentsWithBoat` (61) and `KeepLoadedSailsUnfurled` (60). Many explain vanilla internals instead of player-visible behavior, e.g. "world-space TextMesh shares the transparent queue" (`KeepLookTextAboveSmoke`), "kinematic ... angularDrag" (`DampenItemRoll`), "ShiftSmoothly waits 100 physics ticks" (`SkipSmoothOriginShift`). The same text is repeated in the README table, so fix both together. Keep the internals in code comments; the description should say what the player sees with the fix on vs off. Ask the reporting users which fixes confused them most. Related: the mooring distance entry below (labeled feet, actually meters).

### Container or barrel highlights while placing an item on it

- **Reported:** 2026-10-03
- **Source:** Vanilla behavior; not caused by `AlignPlacedItemToSurface`.
- **Area:** look and aim / item placement
- **Steps:** Hold a pipe or quadrant (or any placeable item) over a crate, container or barrel to set it down.
- **Expected:** Only the placement preview shows; the surface you're placing onto doesn't light up.
- **Actual:** The container or barrel shows its look highlight the whole time you're placing.
- **Notes:** Vanilla keeps calling `Look()` on the surface while you hold an item over it (`GoPointer.DoRaycast`), and its place preview (`GoPointer.LateUpdate`) depends on that surface staying `pointedAtButton`, so `GoPointerButton.UpdateColor` draws the looked-at outline. Tables have no visible outline, so it only shows on items like crates and barrels. A fix would have to hide the outline without clearing `pointedAtButton`, e.g. a prefix on `UpdateColor` for the placement target (see how `DropBigCrateOutlinePatch` suppresses outlines). Decide first whether it applies only to pipes and quadrants or to every placed item.

## Will not fix

### Allow using items from the third-person view (C) with co-op and player model mods

- **Reported:** 2026-10-03
- **Status:** Will not fix here (decided 2026-10-04). Left to Sadpan, the author of SailwindCoop and SailwindPlayerModel, to add to those mods if they want it.
- **Source:** Feature idea; vanilla behavior with the SailwindCoop and SailwindPlayerModel mods.
- **Area:** look and aim / third-person camera
- **Steps:** With SailwindCoop and SailwindPlayerModel installed, press C to switch to the third-person view and try to use or pick up an item.
- **Expected:** Possibly allow aiming and using items from that view, since those mods make it a real third-person player view, not just a boat-steering camera.
- **Actual:** Items can't be targeted or used from that view.
- **Notes:** C is vanilla `BoatCamera` (the `CameraMode` toggle `MuteCameraModeSound` also patches). Vanilla `GoPointer.DoRaycast` clears the target whenever `BoatCamera.on`, and since 0.3.2 the look fixes follow the same rule through `LookRay.VanillaAims`. Allowing use would mean letting `DoRaycast` aim while `BoatCamera.on` (likely only when SailwindPlayerModel is installed), casting from the right point (the player model's view, not the orbiting camera), and dropping the `BoatCamera.on` check from `VanillaAims` in the same case. Check how SailwindCoop and SailwindPlayerModel handle C before deciding.
- **If Sadpan adds it:** SailwindPlayerModel's follow view sets `BoatCamera.on` (its `PlayerOrbitCamera` patch on `BoatCamera.Update`; `PlayerOrbitCamera.Following` is a public static flag), so vanilla `GoPointer.DoRaycast` stops aiming there. Dizzy Fixes' look fixes follow the same rule through `LookRay.VanillaAims` (`LookRayPatches.cs`), so they'd need a matching exception, e.g. treat `PlayerOrbitCamera.Following` as aiming, read through reflection so there's no hard dependency.

### Mooring throw distance is labeled feet but is meters

- **Reported:** 2026-10-02
- **Status:** Will not fix (decided 2026-10-04). Left as is for now; the entry stays in case it comes up again.
- **Area:** mooring / config
- **Steps:** Read the `RightClickNearestDockMooringFeet` description in `com.dizzy.sailwind.fixes.cfg` or the README fixes table.
- **Expected:** The label matches the unit the value is used in.
- **Actual:** The config and README say "in-game feet (world units)", but `DockMooringSnap.Range` uses the value directly as world units. Sailwind's world units are meters (Unity's convention; 9,000 units per degree of latitude, about 1.8 units of arm reach), so the default 15 is about 15 m, not 15 ft.
- **Notes:** Fix the wording in `FixesConfig.cs` and `README.md`. Renaming the key (for example to `RightClickNearestDockMooringMeters`) would orphan the value in existing configs, so either keep the key and fix only the text, or migrate the old value.

## Watch list

### Items thrown out of a player house are never cleaned up

- **Noted:** 2026-10-03 (review of the 0.3.3 `KeepHouseItemsWhenAway` fix; not expected to be a problem)
- **Area:** player housing / item cleanup
- **Possible symptoms:** junk piles up outside a player house over a long game, or an item thrown out of a house into the water is still floating there sessions later. Save files grow slightly.
- **Why it can happen:** vanilla `ShipItem.ExitHouse` only clears an item's house parent if the item is held when it leaves the house trigger. An item thrown, knocked, rolled or kicked out keeps the house as its save parent. Before 0.3.3, vanilla's 600 m range destroy deleted it anyway; `KeepHouseItemsWhenAway` now protects every unheld item whose save parent is a house, so it stays (frozen while you're away, cached and restored by the house at 1000 m). Dock trash and items dropped off a boat are not affected: leaving the boat's embark trigger runs `ExitBoat()` and resets the parent to -1, so they're still deleted at 600 m.
- **If a bug points here:** in `HouseItems.BelongsToSaveableObject` (`HouseItemsPatches.cs`), when the save parent is a house, only protect the item while it is inside that house's trigger collider (check its real shape, e.g. `ClosestPoint`). Leave boat items as they are.

### Trade book can count a good that left the warehouse yard without a trigger exit

- **Noted:** 2026-10-03 (modcheck plan step 8 review); mostly resolved by probe on 2026-10-04
- **Area:** shops and trade
- **Possible symptoms:** the trade book lists more crates or barrels than are in the yard, or selling through it destroys a crate that is no longer there.
- **What the probe showed (Gold Rock):** carrying a good out of the yard fires `OnTriggerExit` (`held=True`) and `RemoveGood`, and carrying it back in fires `OnTriggerEnter` and `AddGood`. So picking a good up and carrying it away is tracked. Vanilla `OnTriggerEnter` never checks `held`, so a crate you're carrying counts as stock while you're inside the yard.
- **Still possible:** a good leaving without a trigger exit by other means (Unity doesn't fire `OnTriggerExit` when a collider is disabled). Our `WarehouseSync.Validate` (`TradeBookFailedSalePatches.cs`) prunes destroyed goods and adds missed ones, but keeps listed goods that still exist even if they no longer overlap the yard.
- **If a bug points here:** in `Validate`, also drop listed goods that no longer overlap the trigger (existing `Overlaps(col, hit)` check), and consider skipping held goods.

### Look fixes can target things behind walls, decks or hulls

- **Noted:** 2026-10-03 (modcheck SW501; plan step 7, marked won't fix)
- **Area:** look and aim
- **Possible symptoms:** a stove item, stove fuel, a lantern on a lamp hook, or a shelf or drying rack (while holding food or firewood) gets highlighted or clicked through a wall, deck, hull or terrain. It could also show up as the wrong target winning when something solid sits between you and it.
- **Why it can happen:** the stove (`StoveHoverFlickerPatches.cs`), lamp hook (`OccupiedHookHoverPatches.cs`) and held food/firewood (`HeldItemLookPatches.cs`) look fixes walk every hit from `LookRay.Cast` and pick the best target by their own rules, without stopping at the nearest solid collider. Vanilla's look ray also skips layers 12 (OnlyPlayerCol+Paintable) and 19 (IgnoreSmallItems), so vanilla itself targets tables and stoves through walls on those layers. That part is vanilla and players don't mind it.
- **Not affected:** the dropped anchor and mooring line fixes look through ground and dock mesh on purpose. `SittingItemLook` already only accepts items in front of vanilla's first hit.
- **If a bug points here:** the dropped step 7 approach was a `LookRay.BehindBlocker(ray, distance)` check. It finds the nearest non-trigger hit with no `GoPointerButton` on it or its parents (walls, decks, hulls, terrain; items and furniture never block), then each fix skips targets more than 5 cm past it. That only covers walls on layers the look ray hits. Walls on layers 12 and 19 would need a second cast with those layers added, but not Player (11), BoatCapsule (13) or invis (16), which would block everything on a boat or at a dock. Consider making it an optional, off-by-default fix.

## Fixed

### Mooring coil tooltip shows the wrong controls

- **Reported:** 2026-10-10 ([#14](https://github.com/foxyv/dizzy_sailwind_fixes/issues/14))
- **Fixed:** 2026-12-09 (0.3.11)
- **Area:** UI / sailing
- **Steps:** Look at the coil of a tied line on the boat.
- **Expected:** The pick-up key is labelled "change length" and the activate key "untie".
- **Actual:** Only the activate key shows, labelled "change length", but with `RightClickBoatMooringCastOff` on it casts off.
- **Notes:** Fixed in 0.3.11 with a `LookUI.ShowLookText` postfix; confirmed in game. The dock knot's tooltip is correct and unchanged.

### Right-click cast-off stops working after loading a save

- **Reported:** 2026-12-09
- **Fixed:** 2026-12-09 (0.3.11)
- **Source:** Vanilla save/load; MooringLineFix (DogEggz) is meant to cover it but logged no re-ties in `dizzy-test-pack`.
- **Area:** save and load / sailing
- **Steps:** Tie a dock line, save, load. Right-click the coil on the boat.
- **Expected:** The line is cast off.
- **Actual:** Nothing happens. The line still looks tied.
- **Cause on load:** `SaveableObject.Load` puts a tied line's dock end back at its cleat under `Refs.shiftingWorld` but never calls `MoorTo`, so `mooredToSpring` is null and `IsMoored()` is false. `MooringRopeLengthAdjuster.Update` then keeps the coil collider off, so the right-click never reaches our patch.
- **Notes:** Added `RetieLoadedDockLines` in 0.3.7: re-ties each loaded line to the free cleat within 1 m, retrying for 60 s, and logs the result. The right-click cast-off now logs every click on a coil. Confirmed in game.
- **Second cause (0.3.8):** The 0.3.7 log showed the line was already re-tied after loading and the cast-off ran, but the line stayed stuck. The cast-off called `rope.OnDrop()` after `Unmoor()`. `Unmoor` re-enables the cleat collider, and `OnDrop` throws the line to the nearest cleat closer than the boat, which is the one the knot sits on, so the trigger re-ties it at once. 0.3.8 sends the line home with `ThrowRopeSequenceLocal(initialPos)` instead and logs `moored`/`atBoat` 1.5 s later.
- **Root cause (game update, 2026-12-08):** Raw Lion changed `PickupableBoatMooringRope.OnDrop`. It used to always send the line home (`ThrowRopeSequenceLocal(initialPos)`). It now throws a dropped line onto the nearest cleat within 10 m that is closer than the boat (within 1 m if `justUnmoored`, set in `OnPickup`). Our cast-off relied on the old `OnDrop`. 0.3.8 calls `ThrowRopeSequenceLocal` itself, which is the old behavior, and patches neither `OnDrop` nor `OnPickup`, so the new drop-to-cleat behavior for a held line is untouched. `DockMooringSnapPatch` is unaffected: `ThrowRope` sets `throwing` before its `OnDrop` call, so the new code returns early.
- **Stall gap (0.3.9):** `ThrowRopeSequenceLocal` adds `Time.deltaTime` to its timer and stops at 0.8 s, so one long frame can leave the line floating partway home (0.3.8 log: `moored=False atBoat=False`). 1.5 s after a cast-off, if the line is not tied, held, mid-throw or home, 0.3.9 calls `ResetRopePos()` and logs it.

### Big carried items (stove, drying rack, smoking rack) vanish below deck on the large dhow

- **Reported:** 2026-10-25
- **Fixed:** 2026-10-25 (`PreventHeldItemVanishing`, `HeldItemDecollisionPatches.cs`)
- **Source:** Vanilla bug.
- **Area:** held items / large dhow
- **Actual (before the fix):** While carrying a stove, drying rack or smoking rack in the large dhow's galley or hold, the item sometimes vanished and stayed gone, with NullReference/NaN errors in the log.
- **Cause:** `GoPointer.LateUpdate` holds a big item at `pointer.TransformPoint(decolLocalPos)`, adding `PickupableItemCollisionChecker.GetDecollision()` each frame and range-checking with `<` and `>` only, which are false for NaN. `GetDecollision` ignores the return value of `Physics.ComputePenetration`. For the dhow's non-convex mesh colliders (for example `Cube_023`, `mast_001`, `Cube_043`) it returns false and leaves `direction` undefined, sometimes garbage such as 1.7e15, and garbage times a distance of zero is NaN. `decolLocalPos` then stays NaN (a lerp from NaN is NaN) until the item is picked up again. It is intermittent because the garbage varies.
- **Fix:** a prefix on `GetDecollision` that replaces it with the same sum, skipping destroyed colliders, colliders `ComputePenetration` fails for, and non-finite results.
- **Verified:** with the guard in a diagnostic plugin, a playtest in the galley gave 0 NaN warnings. Not yet playtested with this fix.

### Items from an open crate get added to a nearby stove

- **Reported:** 2026-10-02 (again on 2026-10-05: also the smoker)
- **Fixed:** 2026-10-05 in 0.3.6 (`KeepCrateItemsOutOfStove`, `CrateStovePatches.cs`)
- **Source:** Vanilla bug.
- **Area:** stoves / crates
- **Actual (before the fix):** Opening a crate next to a stove or smoker pulled the crate items whose grid squares overlapped the stove into it, while they still half stayed in the crate.
- **Cause:** while a crate's grid is open, `CrateInventory.LateUpdate` stops pinning its items to the crate and they're laid out in the world on the grid squares. `StoveCookTrigger.OnTriggerEnter` inserts any `CookableFood` that enters an empty cook slot (smokers are stoves with `smoker` set and use the same trigger), and `StoveFuel.Update` calls `StoveFuelTrigger.InsertFuel` for any firewood touching the fuel trigger that isn't held. Neither checks `SaveablePrefab.currentCrateId`, so the item ended up in the stove and still in the crate's `containedItems`. The debug probes (2026-10-04) caught crate-linked tuna entering empty cook slots with the grid open (layer 2) and closed (layer 0), so the layer isn't a reliable marker.
- **Fix:** prefixes on `StoveCookTrigger.OnTriggerEnter` and `StoveFuelTrigger.InsertFuel` skip items with `currentCrateId > 0`. `CrateInventory.WithdrawItem` clears it before an item is free, so food and firewood taken out of a crate still cook and burn. Dizzy.FirewoodBundle's `InsertFuel` prefix (bundles stay out) also only skips, so the two don't conflict.
- **Verified:** playtest on the Testing Rig pack, 0.3.6: opening a crate next to a stove and a smoker left its items in the crate.

### Hotbar items picked up in a player house vanish while you're away from the house

- **Reported:** 2026-10-03 (found with the debug probes, then reproduced in game)
- **Fixed:** 2026-10-04 in 0.3.4 (`KeepHotbarItemsWhenAway`, `HouseItemsPatches.cs`)
- **Source:** Vanilla bug.
- **Area:** player housing / inventory
- **Actual (before the fix):** Items put in the hotbar inside a player house vanished from the hotbar once you were about 1 km from the house, and came back into their slots when you returned.
- **Cause:** `ShipItem.EnterHouse` sets an item's save parent to the house, and `ShipItem.OnEnterInventory` only calls `ExitBoat()`, so a hotbar item kept the house as its parent (End probe: compass, hammer, mug, spyglass with `parent=201` on layer 5, and still `parent=201` on layer 16 after the house restored them). At 1000 m, `BoatLocalItems.CacheCurrentItems` stores every prefab with that parent, without skipping inventory items, and marks them -2 so they're destroyed. `SaveablePrefab.Load` then puts them back with `PutInInventory` when the house respawns its items.
- **Fix:** a postfix on `ItemRigidbody.EnterInventorySlot`, the one path for every hotbar insert (pickup and `PutInInventory` after a load), clears a save parent above 0 (`SetParentObject(-1)`) and parents the transform to the world, as `ExitHouse` does. Hotbar items already tied to a house in an old save are released the next time they're put back into their slot.
- **Verified:** playtest on the Dizzy Sept 2026 pack, 0.3.4: after loading near house 201 and picking up more items inside it, the hotbar stayed full while sailing more than 1 km away.

### Chip log reels straight back in as soon as the line stretches

- **Reported:** 2026-10-04 (seen with the Gold Rock chip log while testing the dial)
- **Fixed:** 2026-10-04 in 0.3.4 (`KeepChipLogDeployed`, `ChipLogAutoReelPatches.cs`)
- **Source:** Our bug, from the 0.2.82 stranded-bobber recovery.
- **Area:** sailing / chip log
- **Actual (before the fix):** A thrown chip log reeled the bobber straight back in once the line started to stretch.
- **Cause:** `ChipLogDeployed.RecoverLostBobber` treated the bobber as stranded as soon as it was more than 1 m past the line's `maxLength`. Both vanilla chip logs (prefabs 92 and 93) have `maxLength` 14 m and a springy line joint, so a full line at speed easily passed 15 m.
- **Fix:** a bobber only counts as stranded when it's more than 50 m past `maxLength`. Stretches past the old limit are logged (`KeepChipLogDeployed: line stretched to ...`), and so is a real recovery.
- **Verified:** playtest with the Gold Rock chip log: the line stayed out.

### Player housing despawns all items when you go too far away

- **Reported:** 2026-10-02
- **Fixed:** 2026-10-03 in 0.3.3 (`KeepHouseItemsWhenAway`, `HouseItemsPatches.cs`)
- **Source:** Vanilla bug (also happens without mods).
- **Area:** save and load / player housing
- **Steps:** Leave items in a player house, then sail away from it. A save and reload near the house does not trigger it.
- **Actual (before the fix):** All items in the house are gone when you come back, and a save and reload does not bring them back.
- **Cause:** `ItemRigidbody.FixedUpdate` checks each item's distance from the camera every 5-8 s and destroys any sold item more than 600 m away that is not on a boat walk collider (`currentWalkCol == null`), logging "is out of range and not on boat, destroying!". House items are never on a walk collider, so they were deleted at 600 m, before the house's own `BoatLocalItems` could cache them at 1000 m. The six houses ("house trigger (201)" to "(206)" in `level24`) each have a `BoatLocalItems` and `BoatHorizon` like a boat.
- **Fix:** a prefix on `ItemRigidbody.FixedUpdate` keeps `framesUntilDestroy` at 0 for sold items whose save parent is a saveable object (index > 0) and that are not on a walk collider, so vanilla only freezes them while out of range. Past 1000 m the house or boat caches them as usual.
- **Also found:** the same 600 m destroy hit items that belong to a boat but aren't on its walk collider (14 items on the small dhow in the test, including a table, lantern, barrel and oar). The fix keeps those too, and the boat then caches them at 1000 m.
- **Verified:** playtest on the Dizzy Sept 2026 pack, 0.3.3: items in house 201 stayed after sailing 1+ km away and back, and after a save and reload while away. The BepInEx log showed 35 house items and 14 dhow items kept.

