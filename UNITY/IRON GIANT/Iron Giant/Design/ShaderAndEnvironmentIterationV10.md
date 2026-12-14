# The Iron Giant · Shader and environment iteration V10

[Course inventory and original references](V10Inventory.md) · [Play Mode evidence](Evidence/V10/)

## Source and compatibility

The 616,741,867-byte RAR on E: was listed with Windows tar. The isolated extraction includes the course Assets, Packages and ProjectSettings under ShaderCourse_Extracted. Library and caches were excluded. No course code was executed. The archive is unchanged. The main workspace has no Git repository at its root. Nothing was pushed. Backups of touched scripts and original metadata are in Backups/V10/Assets with an additional wildlife checkpoint in Backups/V10/Wildlife. V10 changes runtime assignments. The later campaign request changed the destinations in TitleScreen and LoadingScreen and reordered the build list. Backups are in Backups/V10/Campaign. No existing gameplay scene, prefab, imported model or material was edited.

Unity 2023.1.0f1 used Shader Graph and URP 15.0.6. The game uses 6000.3.10f1 and 17.3.0. All five course graphs retain their source bytes and GUIDs. Water, Snow, Moss, their helper graphs and the deformation texture were already present in Assets/CourseV8. Fire, Smoke and Scrolling Simple Noise were added there. Assets/Resources/CourseWater, CourseFire and CourseSmoke are imported material presets. Unity upgraded the URP material metadata from 7 to 10 on these copies. No package or pipeline changes. Original presets remain in the isolated project. PC has depth and opaque textures enabled. Mobile does not and needs independent validation. No external HLSL requirement was found in the selected graphs.

Fire, Water, Ground Snow and Smoke have direct demo scene material references. The dedicated Moss material has no direct scene use found. Other materials also use its graph. This establishes usage but cannot confirm course completion. The game retains its own RockwellSnow and RockwellMoss presets instead of importing the castle palette and snow sparkle texture. No shader graph edits were required. Unity reported all five supported with ShaderHasError false.

## Environment

- CourseSea creates material variants and gridded surfaces. Water uses Scene Depth, depth fade, foam and refraction inputs. Middle depth is a continuous blend. Two moving ink and cream ribbons follow the beach profile. Lake motion and foam are reduced. The storm reuses the boat height function on a 129 by 129 CPU grid. Normals are updated each frame. This keeps hull motion aligned but needs performance profiling.
- SeaPrologue conceals the character renderers during the initial dark mass and restores each renderer at emergence. The existing rotating lighthouse targets the splash and surfaced visitor, or the playable Giant in the ocean. Moving out of the water returns it to its sweep.
- Rockwell's north ridge retains the Snow graph on ground, trees and ledges. Lake rocks, selected fallen logs and broken stumps use Moss. Pine foliage retains the existing toon bands and contours. The power station remains separate from town.
- GroundTracks uses a fixed ring of 84 reusable marks. Split treads scale with the 19.5 m Giant. Boot soles are 24 cm long. The system uses alternating animated foot heights, downward ground checks and the chase's existing support switch and camera response. Snow lasts 1.35 times the 24 second default. Wet sand lasts 0.21 times that duration. The default distance cutoff is 100 m. Marks disappear without deforming terrain. The material rules approximate surface regions by position and slope, excluding roads, town hardscape and cliffs. A synthesized contact sound changes pitch by surface. No existing dedicated step event was located. FMOD was left alone.
- RoadPines responds to foot proximity and chase distance. A falling upper mesh lasts 12 seconds. Five short-lived visual chips and a sound accent accompany the break. Stumps remain across retries in the loaded chapter. The decorative stumps have no collision or save persistence. Distant batched trees remain scenery.
- FracturableTarget still owns damage, rewards, fragments and captions. FractureBurn is opt-in for traffic and grouped destructible facades. A 0.16 second light flash precedes three course flame cards, seven shrinking smoke puffs, eight seconds of burn and up to three seconds of smoke tail. Traffic recycling waits for completion. The crushed shell remains for up to another 32 seconds or until its source burns again. Facades leave rubble.
- ExplosionSlowMotion responds to StreetSignals blasts, collapses and projectile impacts. It holds 5.5 percent speed for 0.44 real seconds and releases over 0.56 seconds. Overlapping blasts cannot extend the hold past 1.05 seconds. Pause suspends the timer. The previous time scale and fixed step are restored.
- StationCurrent samples the actual six wires of Central engineering 2 in station-relative metres. Moving highlights and comic ZAPs run within 150 m. Three additional pulses follow the wrapped rescue cables and stop when power is cut.
- ForestChapter distributes 13 deer in unevenly spaced families and solitary clearings with individual alert, roaming and escape parameters. ForestBirds varies spacing by path distance, trunk direction, group size, perch selection, pecking, heading, takeoff timing, climb, speed and wing cadence. Quiet gaps and unoccupied logs are intentional. The existing wildlife prefabs are unchanged.

## Character visuals and controls

- SwimMotion runs inside the existing controller movement pass. Shallows produce ripples. Buoyancy engages at a character-scaled immersion depth. Giant draft is reduced so the existing shallow lake supports a prone pose. A bounded eight-pair foam and ink ring pool follows movement. WaterAt uses the procedural coast and lake masks, excluding cinematics. The project contained a humanoid Run To Dive clip and no identifiable swimming loop in 74 animation asset paths. SwimEntry references that clip for moving entry. A procedural humanoid stroke, kick and tread supply the loop. Wakes are surface geometry.
- ForestChapter holds the grounded pose 15 seconds after the 1.48 second fall, turns the lenses and attached lights off until wake, then rises for 3.95 seconds. Four camera-facing course Smoke cards vent from the chest and taper off before wake.
- RecoveryEffects binds two ComicImpactBurst instances 0.23 seconds apart to the existing Boom.png through BreakupArt. Course Fire and Smoke follow detached pieces and clear within ten seconds. PartBadge draws screen-space nut markers, orange for the selected part and a plus for the assembly site. Markers disappear on docking. Pieces behind the camera have bottom edge indicators.
- FullArmor uses two weighted points sampled from the 16,126-vertex Head mesh in IronGiantPlasmaCanon.fbx. They use the actual Neck and Head bind poses. The normal rig keeps its existing eye bones. Recheck socket samples after replacing the model. UpgradeManager restores its singleton on script reload before armor is displayed. Input actions can be recreated after reload. The orbit camera shifts during right-click aim for arm visibility.

## Evidence and limits

Editor tests used isolated slots, repositioned actors, direct event invocation and synthetic input. No standalone or mobile build was tested. No matching pre-V10 screenshots were captured. The save schema, purchases, navigation, rescue sequence and chapter transitions were preserved.

- [Surf](Evidence/V10/Surf.png), [lake](Evidence/V10/Lake.png), [boat](Evidence/V10/Prologue.png), [snow](Evidence/V10/Snow.png), [sand](Evidence/V10/Sand.png) and [station](Evidence/V10/Electric.png) were rendered in Play Mode. The collision led to ForestChapter.Exploring. The ship was repositioned close to impact. The scripted approach was not a full manual playthrough.
- [Swimming results](Evidence/V10/Swimming.txt) show both characters afloat in both regions, with lighthouse tracking only for the ocean Giant. Entry from running and transitions back to shore still need manual review.
- [Explosion timing](Evidence/V10/Slow.txt) covers car, building, pause, recovery and breakup. [Breakup](Evidence/V10/Boom.png) shows two captions. Eight Fire and eight Smoke renderers were active on recoverable parts and cleared after the burn. [Badges](Evidence/V10/Markers.png) were captured before the final behind-camera adjustment.
- [Recovery timing](Evidence/V10/Hold.txt) and [fallen pose](Evidence/V10/Down.png) show disabled eyes, smoke, return of both lights and the start of the chase. In the tree test the number of upper sections decreased from 26 to 25 with one stump remaining. Chase foot contacts produced marks and additional stumps.
- [Eye placement](Evidence/V10/Eyes.png) was checked on the armoured model. Tests counted 38 active and visible skinned renderers during full aim. Verify feel on a physical mouse. FMOD playback, all outfits and purchases, full docking, every menu and every save path were not exhaustively regression tested.
- The Unity workflow used the using-unity skill and its unity-cli, integration-advanced and playmode-verification-loop references.


## Campaign and visual follow-up

[Campaign log](Evidence/V10/Campaign.txt) records a Play Mode pass from TitleScreen through ComicMenuPrototype, the boat collision, rescue, chase and playable Rockwell. The boat, forest and town share Chapter02_Rockwell_3D. The test drove menu callbacks, synthetic inputs and shortened distances in an isolated slot. A full real-time manual playthrough and a standalone build remain unverified.

[Recovery](Evidence/V10/Arrival.txt) includes sprint and jump during the 15 second hold. The chase carries forward Hogarth's motion. The nine second arrival tracks the two actors leaving the forest and cuts to a crane shot over the northern approach. [First shot](Evidence/V10/Arrival1.png) and [town shot](Evidence/V10/Arrival2.png) show the second camera pass. INTO ROCKWELL unlocks on completion. Replay returned to ComicMenuPrototype through StoryArchive. The archive uses four rows.

[Wildlife](Evidence/V10/Wildlife.txt) records two placements. [Arm input](Evidence/V10/ArmInput.txt) records four alternating requests through the gameplay handler. The [steep view](Evidence/V10/Steep.png) checks the skinned mesh pose. V activates unlocked eye beams. Test physical mouse input separately.

## Workshop and controls

[Workshop](Evidence/V10/Dean.txt) covers the 12 carousel entries at zero cost. The freeUpgrades Inspector toggle on DeanShopUI overrides costs in memory. Repair was tested with an injected damaged condition. Legs include flight. The compass stays visible in live exploration. Nine extra cottages passed the initial occupancy check in the tested world. Existing roof geometry, collision and fracture profiles are reused.

The comic menu lists outfits per occupied slot. The in-game pause menu uses the active inventory. Both outfits are free. The first forest visit defaults to Explorer unless overridden. The Explorer shader recolors the jacket. The helmet retains the goggles and the left hand carries the point light. Backups for this pass are under Backups/V10/Arrival, Outfits, Dean, Pause and Hands.
