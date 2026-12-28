# Rockwell and Dean’s Junkyard — 20 December 2026

The working project is ESTUDIO, Unity 6000.3.10f1 with URP. No changes were committed or pushed.

## Controls

Use V or the right stick button to toggle first person during ordinary Rockwell play. The view stops at 65 degrees up, 52 down and 85 left or right. Use G within 12 m while grounded to pick up a vehicle or tree. Vehicles keep priority. Look around to twist the torso, use B for a bite and G to throw in the direction the torso faces. The feet stay planted until the action ends. Pausing suspends the carry animation. Drag with the left mouse button in the workshop preview. Automatic rotation resumes after three seconds.

## Changes

- RockwellCoastalScenery and GroundTracks share the snow boundary and surface height. RockwellDayNight.Weather handles local snowfall, gusts, haze, frost and shooting stars. Select Light, Moderate, Blizzard or Variable and adjust frost, transition and shooting interval fields on RockwellDayNight. RockwellSky follows the night blend during normal play and timelapse. The larger star stays at a fixed sky direction.
- The memorial uses the original Giant mesh and a separate plinth, aged material and eye focus points. The active Rockwell scene holds the idle pose and English dedication. Preserve the scene instance when staging future shots. No final credits sequence was added. The existing MemorialGlance is also called by the night timelapse in this ESTUDIO revision. Review this separately before using a gesture exclusively in the ending.
- Main Street shops, cottages and 30 Heights buildings have new period details. The six existing traffic models use period paint, bumper trim and grille ribs. The structures keep their original roots and vehicle physics. The 16 black courtyard trees have three rounded maple crowns each. Green pine groves retain the previous conifer meshes and tree breaking behavior. Seasonal paint and shared trim meshes live in Assets/Settings/RockwellAutumn.
- RockwellRailLoop raises the west valley road junction before the existing grade limiter. The train, track, deck and support construction all use that route.
- The forest chapter uses the existing night cycle with a blue sky, moon and brighter ambient fill. CharacterOutfits and ExplorerInk supply an olive helmet, tan band and red, cream and blue shirt. FlightCape uses a wider, higher collar and ankle-length cloth.
- DeanPrototypeCarousel uses a repair Button with hover, pressed and disabled states. The shop still controls prices, eligibility and purchases. DeanUpgradePreview uses the existing outfits and a visual-only Hogarth, fits the armor after skinning and supports mouse drag.
- EncounterEyes animates the two emissive lenses and only allows fallback geometry on story rigs. Giant sprint speed is 16 m/s, with the existing upgraded leg bonus. Hogarth runs at 6.25 m/s, with a 10% slower walk animation. StrideRate is a locomotion-only Animator parameter.
- GiantVehicleThrow uses spine yaw and arm IK while IronGiantMovement suppresses movement. RockwellForest removes the selected tree from its batch and uses the existing ThrowableVehicle lifecycle. The two derived mesh assets in Assets/Resources, GiantBite and ArmorBite, retain the original skinning and add MechanicalBite to the 1,977 connected chin vertices. The original FBX files are unchanged. Recheck the blend shapes if the source meshes change.

## Validation

- Unity recompiled successfully. No new console errors were returned after the final compilation cursor, although the Editor retained earlier messages.
- Play Mode sampled 687 nearby road and track pairs. Minimum underside clearance was 21.60 m for the 19.5 m Giant. Maximum track grade was 8.50% within float rounding.
- Confirmed 98 original groves containing 8,170 trees and 48 replacement crowns on the 16 courtyard trees. Rendered the courtyard, Heights, main street, snow ridge, plaque and normal Giant’s open jaw. The active normal Giant had two original eye meshes and no extra eye lamps.
- A temporary test of the preview component using prefab visuals rendered the striped Explorer and full armor. The full Junkyard scene, mouse input, repair transaction, individual armor combinations and cape fit still need an end-to-end pass.
- A controlled Play Mode test used a cloned stand and invoked the carry, bite and throw phases. A 50-degree torso turn left foot position unchanged. Jaw weight reached 100 then returned to zero, bites decreased from three to two, release speed reached 46 m/s and movement unlocked. Both jaw assets have two blend shape frames and 1,977 moving vertices. Only the normal model received a visual bite check.
- A temporary camera verified the first-person pitch and yaw stops in both directions. The original pause state was restored. Final movement feel, full forest lighting, storm transitions, frame cost and a standalone build remain unverified.

## Hughes home, forest and archive (2026-12-21)

The house near Fir grove 37 sits at (-237.28, 13.33, 69.08) with a hillside approach. E uses the diner interaction to load and leave HughesHome. The story goes from the ship to the bedroom meteor shot and then the forest. At the end of the arrival walk Hogarth sends the Giant to Dean's.

Screw markers use the inventory icon. The second pickup queues the track repair, pointing witness and army convoy. The story slot records railScrews separately from currency. Cinematics offers Hogarth’s Window and The Accusation immediately. Replays bypass the forest checkpoint and screw progress respectively. Both share the album layout.

Forest jump and landing use the Rockwell animator transitions. During the chase camera swing and POV, hold A or W to escape and D or S to reverse. Sprint and jump use existing bindings. The trail is still one dimensional. The side camera has more terrain clearance and the existing eye spotlights track Hogarth. Outfit material properties recover after a script reload.

Earlier Play Mode checks covered two pickups through convoy arrival and walking between interior floors. Recheck the relocated outdoor steps, both menu replays, bedroom-to-forest handoff, farewell, foreground clipping, light visibility and POV controls in Unity. The updated gameplay assembly compiled with the Unity Roslyn compiler and the cached Editor response file. No visual verification of the latest changes.

## Chapter 1 trail and return to Dean's (2026-12-22)

- The story route retains the ship, Hughes home window shot, ForestRoad and substation sequence. The pines replay still goes directly to the rescue. Test the tutorial from the Forest story checkpoint.
- ForestChapter and its ForestCrossings partial class share the sampled trail and Player actions. Move right, hold Shift to run and press Space to jump. ControlTile displays one key at a time. Landing heights use distance along the trail. The jump buffer is 130 ms with 90 ms of grace after stepping off an edge. E operates the switch.
- The outbound path has 17 crossings. The recovery adds 12 obstacles for the return. Shift and left lead away from the station. Forward also works during the Giant POV. A failed chase moves the Giant into a crouch and pins Hogarth's right ankle between his fingers. E or Space retries the chase after the lift.
- GroundTracks supplies the tread silhouette. DisplayCar uses the traffic prefab list, preferring Heritage_Wagon. ThrowableVehicle shares visual crumpling without registering wrecks or the yard car as gameplay pickups.
- After the parting shot the existing arrival flag leaves the Giant waiting at the gate. While seated he turns the spare car and bites metal in a ten-second loop. Taking control, calling him away or beginning a cinematic stows both props. No inventory rewards.
- Unity 6000.3.10f1 loaded the updated assembly. Temporary Edit Mode simulations of a representative 426 m course completed both routes at 30, 60 and 120 fps. A 1.08 m obstacle stopped forward movement, supported a landing and allowed a grounded dismount. Isolated prefab probes measured zero ankle separation at pickup and overhead, the head below the ankle, 18 hidden wreck parts, jaw opening and prop cleanup. These tests did not run the full story. Check the actual terrain, camera, contact poses in motion, costume variants, retry and yard handoff in Play Mode. TitleScreen stayed open.
