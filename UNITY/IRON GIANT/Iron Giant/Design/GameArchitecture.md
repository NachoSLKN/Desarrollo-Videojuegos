# Iron Giant game architecture

The production vertical slice opens with the existing comic menu and uses two chapter scenes under `Assets/_IronGiant/Scenes`. New project-owned gameplay code lives under `Assets/_IronGiant/Scripts/Gameplay`. Existing scenes, prefabs, input definitions, controllers, artwork and third-party folders retain their original paths and GUIDs. New scene and script names use PascalCase with chapter prefixes for build entry points.

| Scene | Role |
| --- | --- |
| `Assets/Scenes/ComicMenuPrototype.unity` | First scene in the shared build list. New Game opens The Encounter and zooms into the forest panel. Continue uses the existing disabled empty slots. |
| `Assets/Scenes/LoadingScreen.unity` | Shared loader. `SceneTransition` serializes load requests and releases the pending destination after a successful single-scene load. |
| `Chapter01_Forest_2D.unity` | Orthographic trail; `ForestChapter` owns the playable level, 2D collision and movement, pursuit, pause, retry and departure. |
| `Chapter02_Rockwell_3D.unity` | Production copy of `RockWell_01_ReassemblyPrototype`, with Hogarth selected on entry and manual destruction test controls disabled. Preserves its orbit cameras, terrain, Giant variants and recovery systems. |
| `Assets/Scenes/CharacterTest.unity` | Legacy 3D character and HUD integration test. The existing switcher uses the shared action and rejects a duplicate switch in the same frame from the older input adapter. |

## Input and ownership

`Assets/InputSystem_Actions.inputactions` is the shared source. The comic uses the UI module. The forest uses an instance of the actions asset with Move, Jump, Sprint, Interact and Cancel enabled individually. It reads only horizontal Move input. The forest visual is the original Hogarth 3D rig and animator, presented side-on with root motion disabled. The root has a Rigidbody2D and capsule, and the level uses BoxCollider2D. The original 3D movement scripts, PlayerInput and 3D colliders are disabled on the visual instance.

Rockwell retains `RockwellPlayerRig`, the original `HogarthMovement` and `IronGiantMovement`, and the two existing orbit behaviors. Tab is resolved from the shared SwitchCharacter action. The departing role releases its PlayerInput before the receiving role enables its own input and orbit camera. Uncontrolled characters clear their movement input and retain collision and gravity. Passing control away from a flying Giant cancels flight. Recovery and cinematic states still gate switching.

## Forest gameplay

A/D or left/right moves Hogarth. Space jumps, Shift sprints and Escape pauses. Traverse both branch obstacles and reach the east end. The encounter briefly holds input before starting the chase. Sprint back to the marked trailhead and jump the same obstacles in reverse. Failure enables retry with Space or E. Crossing the trailhead while being chased triggers the departure and loads Rockwell through the shared loading screen.

The backdrop is the supplied forest composite. Separate foreground tree exports move against the camera. The supplied ground print lines the trail, and the original full-body Giant cutout represents the pursuer. The branches use simple ink shapes over their colliders and the trailhead uses a colored marker. Four destructible buildings in the production Rockwell copy were lowered onto the existing terrain. Final trail art, cleaned forest seams, Giant pursuit animation and additional narrative interactions are separate visual and gameplay milestones.

## Restore and resume

`Backups/VerticalSliceV4-20261202` contains pre-edit copies of the existing menu scene, build scene list and affected character scripts. The original Rockwell prototype is the restore source for its unmodified scene. New chapters have their own scene GUIDs.

To resume, open `ComicMenuPrototype.unity`, enter Play Mode and play New Game from the cover. To isolate either chapter, open its scene directly. Keep the shared loading scene registered before testing a chapter handoff.

From the project directory, request the normal Unity CLI approval if required, then open the entry scene with:

```powershell
unity command --project-path "$PWD" --caller plugin --skill unity-cli scene open --path Assets/Scenes/ComicMenuPrototype.unity
```

## Live validation · Unity 6000.3.10f1

- The comic-to-forest and forest-to-Rockwell scene loads passed in one Play Mode run using virtual Input System keyboard events. The test walked, sprinted and jumped over both branches, reached the encounter, got caught, retried and escaped west. It also checked pause, both camera bounds and the player's fixed depth.
- Rockwell started on Hogarth with a single active orbit. The original controller walked, sprinted and jumped. Tab transferred control to the Giant, whose movement and flight ascent passed. A second Tab restored Hogarth. Each inactive character landed under gravity when switched out in the air.
- The original CharacterTest still started on the Giant and switched exactly once per Tab in both directions. Neither the production tests nor the legacy test added Console errors or warnings. The four errors still in the Editor history are from the earlier V3 screenshot harness.

Game views: [trailhead](VerticalSliceScreenshots/01-Forest-Trailhead.png), [pursuit](VerticalSliceScreenshots/02-Forest-Chase.png), [Rockwell as Hogarth](VerticalSliceScreenshots/03-Rockwell-Hogarth.png), [Rockwell as the Giant](VerticalSliceScreenshots/04-Rockwell-Giant.png).

Implementation files are `ForestChapter.cs`, the two production scenes and their new metas, `HogarthMovement.cs`, `IronGiantMovement.cs`, `CharacterSwitcher.cs`, `RockwellPlayerRig.cs`, `ComicMenuPrototype.unity` and `EditorBuildSettings.asset`. No new player prefab was needed.

The next integration pass is to test ledge grabbing, the eye beam, War Mode, destruction, reassembly and collectibles in the production Rockwell scene, then profile the packaged player. Final forest art needs continuous ground and cleaned tree masks. Controller hardware, standalone builds and performance were outside the Play Mode run.


## Integración V6 y V8

StreetSignals y StreetSense implementan el patrón observador. CivilianRoutine y MilitaryPatrol encapsulan sus máquinas de estados. RockwellPlayerRig controla el acceso a la cámara durante las cinemáticas. SceneTransition sigue gestionando las cargas. La galería usa StoryArchive para separar los datos de las páginas de ComicMenuPrototype.
