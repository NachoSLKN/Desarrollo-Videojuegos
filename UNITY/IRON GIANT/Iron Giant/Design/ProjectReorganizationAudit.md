# Iron Giant project reorganization audit

11 December 2026 · Unity 6000.3.10f1 · URP 17.3.0 · Input System 1.18.0 · Pipeline 1.0.1

## Baseline and scene selection

The checkout uses Unity Version Control (`.plastic`). Git reported no repository. The active Editor answered the project-specific status and Console requests. The baseline reported zero errors and one warning, with compilation idle. No scene was executed during the read-only audit. The existing [architecture notes](GameArchitecture.md) record an earlier successful vertical-slice Play Mode run. That historical result does not verify this checkout after relocation.

The intended entry is already enabled at build index 0. `ComicMenuPrototype.encounterScene` resolves to `Chapter01_Forest_2D`, and `ForestChapter.nextScene` resolves to `Chapter02_Rockwell_3D`. Both calls go through `SceneTransition` and the enabled `LoadingScreen`. The Windows build profile inherits the global list. Keep the three production scene names and the loader name stable during this pass. Preserve the enabled legacy route through TitleScreen, MainMenu, CharacterTest and DeanJunkyard until its retirement is tested separately.

## Entire workspace layout and destination map

| Current location | Proposed destination and scope |
| --- | --- |
| `Assets/_IronGiant/Scenes` plus `Assets/Scenes` | `Assets/_IronGiant/Scenes` for the four production and support scenes, with `Legacy` for the enabled old flow and `Archive` for obsolete imported scenes. Preserve scene names and metadata. Start with the four unregistered prototypes listed below. |
| `Assets/_Recovery` and `Assets/Scenes/Archive` | Fold into the scene archive in a later batch after checking Unity recovery state. Keep the snapshots imported with original metadata. |
| `Assets/Scripts`, `Assets/_IronGiant/Scripts`, `Assets/Editor` | Consolidate project scripts under `_IronGiant/Scripts` by feature. Move project Editor tools under `_IronGiant/Editor`. Preserve special Editor folder boundaries, assembly definitions and shader includes. |
| `Assets/Art`, `Animations`, `Animator`, `Prefabs`, `Materials`, `Shaders`, `VFX`, `Video`, `Audio`, `UI Toolkit` | Consolidate owned runtime assets into equivalent subfolders of `_IronGiant`, with animation clips and controllers grouped under Animation and chapter-owned environment assets under Art/Environment. Preserve exact file names and importer settings, including the spaces in Giant prefab names. Review UI Toolkit URL, theme and include paths before relocation. |
| `Assets/Settings` | Keep global URP and Build Profiles in Settings during the project-content migration. Move the Rockwell material, preset and terrain family together into `_IronGiant/Art/Environment/Rockwell` once references validate. |
| `Assets/Plugins`, `Resources`, `TextMesh Pro`, `ThirdParty`, `AuroraVehicles`, `FractureTool`, `Eric VFX Studio`, `Materials/ToonShader` | Retain vendor and special-folder roots through the migration. Several vendor demo materials and assets are used by live scenes. Audit any later vendor move against package updates, native plug-in loading and path-based imports. |
| Root assets `InputSystem_Actions.inputactions`, `DeanUpgradePreview_RT.renderTexture`, `Readme.asset` | Treat input and its generated type as a dedicated migration batch. Put the render texture with owned UI when its references validate. Retain the Unity template readme with its tutorial resources. |
| `Assets/Design`, root `Design`, `Assets/Art/Source` | Make root `Design` authoritative for project notes and store new layered art under `Design/ArtSource`. The current font and SDF are runtime dependencies. Inspect source assets individually before externalizing them. |
| `Backups`, `Packages`, `ProjectSettings`, `.plastic`, `Library`, `Logs`, `Temp`, `UserSettings`, `.vs`, generated solution/project files and FMOD log | Keep these workspace roots in their existing roles. Backups are external to the AssetDatabase. Generated folders and files stay under their tool-managed paths. |

## Scene inventory

The project contains 19 imported scenes and 7 backup scenes. The Unity package cache also contains 72 upstream sample and template scenes, excluded from relocation. Counts below are unique paths in the static GUID dependency walk, including resolved package references and excluding built-ins. The walk follows common Unity serialized asset formats, so it is a baseline rather than an exhaustive Unity import graph.

| Scene | Dependencies found | Purpose and disposition |
| --- | ---: | --- |
| `Assets/_IronGiant/Scenes/Chapter01_Forest_2D.unity` | 26 | Production Chapter 1. ForestChapter, shared input, Hogarth visual prefab, forest composite, ground, foreground cutouts and Giant sprite. |
| `Assets/_IronGiant/Scenes/Chapter02_Rockwell_3D.unity` | 163 | Production Chapter 2. Rockwell rig, both players, terrain, day/night, URP volume, destruction, recovery parts, effects and shared input. |
| `Assets/_Recovery/0 (1).unity` | 13 | Recovery snapshot of the comic. ComicBook script, input, display font and comic textures. |
| `Assets/_Recovery/0.unity` | 100 | Recovery snapshot of the character arena. Players, combat, HUD, currency, FMOD listener and shop trigger. |
| `Assets/AuroraVehicles/Scenes/VehicleShowcase.unity` | 39 | Vendor vehicle showcase. Ten vehicle prefab families, shared URP materials and showcase rig. |
| `Assets/Eric VFX Studio/Dissolve Shader Collection - URP/Scene/Free Dissolve Shader Pack - URP.unity` | 22 | Vendor dissolve demo. EricDissolveBounds, URP volume and dissolve materials. |
| `Assets/FractureTool/Scenes/Demo.unity` | 42 | Vendor fracture demo. FractureController, Voronoi/shooter scripts, demo prefabs and materials. |
| `Assets/Materials/ToonShader/Demo/Scene/Demo.unity` | 33 | Vendor toon shader demonstration. Showcase controller, demo materials and Monkey prefab. |
| `Assets/Scenes/Archive/DeanJunkyard_PreConsolidation.unity` | 25 | Already archived shop snapshot. DeanShopUI, UpgradeManager, comic backdrop, portrait and legacy UI. |
| `Assets/Scenes/CharacterTest.unity` | 100 | Legacy integration scene, still enabled. Players, combat, character switching, FMOD listener, scrap and a live route to DeanJunkyard. |
| `Assets/Scenes/CharacterTest_EffectsPrototype.unity` | 134 | Effects prototype. CharacterTest systems plus breakable buildings, fractured vehicles and ComicImpact. Archive candidate. |
| `Assets/Scenes/ComicMenuPrototype.unity` | 13 | Production entry despite its filename. ComicBook, page/zoom motion, UI input, cover, paper, forest, title art and typeface. |
| `Assets/Scenes/DeanJunkyard.unity` | 35 | Current legacy shop, still enabled. DeanShopUI, carousel, upgrade system, preview composite and render texture. |
| `Assets/Scenes/LoadingScreen.unity` | 20 | Required shared loader. ComicLoadingScreen, SceneTransition, cover rotation, input/UI and progress art. |
| `Assets/Scenes/MainMenu.unity` | 20 | Legacy menu, still enabled. MenuManager, UI, font and menu music. |
| `Assets/Scenes/MainMenu_CLIPrototype.unity` | 29 | Previous stylized menu. MenuManager, eye/entrance animation, palette and logo. Archive candidate. |
| `Assets/Scenes/RockWell_01.unity` | 36 | Early Rockwell blockout. Planes, Hogarth prefab and URP volume. Archive candidate. |
| `Assets/Scenes/RockWell_01_ReassemblyPrototype.unity` | 163 | Rockwell production predecessor and rollback comparison. Same key Rockwell subsystems and shared scene assets. Archive candidate. |
| `Assets/Scenes/TitleScreen.unity` | 17 | Legacy boot scene, still enabled. TitleScreenController, MenuManager, logo, font and menu music. |
| `Backups/ComicArtworkV3-20261202/ComicMenuPrototype.unity` | 10 | Pre-V3 artwork checkpoint. ComicBook, common comic art and V3 transition-era assets. |
| `Backups/ComicCover-20261202-040903/ComicMenuPrototype.unity` | 5 | Comic cover checkpoint. ComicBook and four derived textures. |
| `Backups/ComicExperience-20261202-041906/ComicMenuPrototype.unity` | 9 | Comic experience checkpoint. ComicBook, derived textures and comic page art. |
| `Backups/ComicMenuBaseline/MainMenu.unity` | 20 | Original menu restore copy. MenuManager and legacy UI. |
| `Backups/ComicMenuBaseline/MainMenu_CLIPrototype.unity` | 29 | CLI menu restore copy. MenuManager, styled entrance, animation and palette. |
| `Backups/ComicMenuContinuation-20261201-072558/ComicMenuPrototype.unity` | 5 | Earlier comic continuation checkpoint. ComicBook and four derived textures. |
| `Backups/VerticalSliceV4-20261202/ComicMenuPrototype.unity` | 13 | Pre-V4 restore copy. ComicBook, input, typeface and comic art. |

## Missing references and relocation risks

- The static scan found no duplicate GUIDs among Assets metadata, and no explicit zero-file-ID script references in the inventoried scenes. It resolved script GUIDs against both project and cached package metadata. Unity-imported subassets and local file IDs still require Editor validation.
- Four unresolved texture GUIDs occur in vendor dissolve materials: `3834faa1335fb3941a824e384077d049`, `686b884582e9504479690928d3064273`, `dc940f995c1fad546be3b3a777c06a1d`, `f15657c4945f8e1498b1883d64206931`. `Assets/Eric VFX Studio/Resource/Materials/TopDownDissolve_URP.mat` carries all four. Chapter 2, its predecessor, CharacterTest, the effects prototype, recovery arena and vendor demo reach this family. Verify the affected material properties and their shader defaults in Unity before deciding whether to recover vendor textures. The comic, loader and Chapter 1 had no unresolved GUIDs in this walk.
- Scene-load strings and build-list paths require separate checks from GUIDs. Keep build order, enabled flags and names intact. Validate the Windows profile after any change. Check `Resources.Load`, shader includes, editor path literals, and UI Toolkit references by path before each batch.
- Preserve the FMOD plug-in root, binaries, import settings and settings asset. Its configured external `.fspro` and `Build` directories both exist, with `Master.bank` and `Master.strings.bank` present. The configured output asset path is `FMODBanks`. The project has no local `.bank` files in its authored tree. The banks and runtime audio still need a playback check. Keep the Unity project root fixed because the FMOD source paths are relative to it.
- `Assets/Editor/IronGiantProjectOrganizer.cs` contains an older move map and a delete operation that targets `Assets/_Recovery`. Use a scoped move list instead of running this utility wholesale.
- Backups are older snapshots and may share GUIDs with live files if copied into Assets. Keep rollback copies outside Assets.

## Sky and background art

- The comic binds `Cover.png` (1024 × 1536), `Paper.png` (768 × 1152), `Forest.png` (1280 × 720) and `GiantDetail.png` under `Assets/Art/UI/ComicMenuPrototype`. Chapter 1 shares Forest.png and renders 13–15 and the Giant cutout as separate foreground/ground/pursuer elements. The forest composite has known visible tree seams, documented in [the comic menu notes](ComicMenuPrototype.md).
- `Assets/Art/UI/HUD/Comics` contains the 1024 × 1536 reconstructed sky (18), sun (17), distant trees (16), foreground trees (14–15), rocks (13), characters (11–12), editorial and cover elements (01–10), plus flattened `cielo.png`, `original.png` and three ZIP exports. The layered delivery can rebuild those editable layers from the supplied RGBA PNGs. Keep the existing wide composite as a locked visual reference and export at its original dimensions so the menu and chapter agree.
- `Assets/Art/Source/Krita/UI/PruebaKrita.kra` is a 512 × 512 test document with a single Fondo paint layer. No production KRA or PSD was found in the authored project tree.
- The production scenes serialize Unity's default skybox. Chapter 2 has a `RockwellDayNight` component that sets a runtime skybox from `Assets/Settings/RockwellSkyPrototype.mat` and `Assets/Scripts/Rockwell/RockwellSky.shader`. Its preset drives horizon and zenith colors, sun and moon vectors, night blend and atmosphere. The material declares no textures. A Krita paintover can serve as a concept source, while the actual editable runtime inputs remain the shader, material and day/night preset.

## Migration and validation sequence

1. Save a snapshot of targeted assets and metas outside Assets, and record the original paths, GUIDs and byte hashes. Confirm any open scene is saved before using the Editor for execution.
2. Archive `MainMenu_CLIPrototype`, `CharacterTest_EffectsPrototype`, `RockWell_01` and `RockWell_01_ReassemblyPrototype` in the existing `Assets/Scenes/Archive` as a first batch. Use `AssetDatabase.ValidateMoveAsset` and `AssetDatabase.MoveAsset` through the Unity Editor. Confirm the same GUID resolves at the new path and check hashes and build-list entries. Roll back by applying the inverse move list. Fold that archive into the target structure when consolidating the live scenes.
3. Validate the live flow before moving its assets. In Play Mode open the comic, select New Game, enter the forest and advance through the encounter and escape to Rockwell. Verify player and camera state, Console entries, the day/night renderer and audible FMOD playback. Check the Chapter 2 dissolve path separately. Then migrate production scenes and path-sensitive references in small batches and repeat these checks.
4. Move project-owned art, scripts, prefabs and materials in independent batches. Capture Unity dependency diffs with `AssetDatabase.GetDependencies` and resolve GUIDs with `GUIDToAssetPath`. Check missing components, renderer/material slots and terrain, then recompile and use the Windows Build Profile smoke build. Unity CLI and Pipeline are available for the Editor, Console, Play Mode, compilation and tests. Preserve the Editor state and restore any modified session settings.
5. Produce layered PSDs and staging PNGs outside Assets. Keep the current art assigned while checking the layered source and matching runtime exports. Any later approved replacement should retain the original PNG sidecar and compare dimensions and encoding before reimport.


## Execution after the read-only audit

- Unity moved the four unregistered prototype scenes into `Assets/Scenes/Archive` using `AssetDatabase.MoveAsset`. The table preserves their pre-migration paths. The original scene files and their metadata are backed up in `Backups/ProjectReorganization-20261211`, along with [the move manifest](../Backups/ProjectReorganization-20261211/MoveManifest.tsv). Each destination retained its original GUID and the SHA-256 hashes of both the scene and its metadata. The enabled scene list and order were preserved.
- Play Mode advanced through ComicMenuPrototype (frame 178), Chapter01_Forest_2D (frame 275) and Chapter02_Rockwell_3D (frame 369). The smoke test invoked the menu navigation and forest-entry callbacks, then invoked the forest departure coroutine. This exercised the existing scene loads without replaying the chase or checking physical input. Rockwell reported the shader `IronGiant/Rockwell Sky`. The Console reported no new errors, and the Editor returned to Edit Mode. The Windows build and audible FMOD playback remain unverified.
- [ComicCover-Layered.psd](ArtSource/ComicCover-Layered.psd) contains 18 editable layers and two hidden reference layers at 1024 × 1536. [ForestBackground-Layered.psd](ArtSource/ForestBackground-Layered.psd) contains six editable layers and the hidden current Unity forest reference at 1280 × 720. The forest PSD uses a new crop of the supplied landscape layers with the sun repositioned. Both PSDs were decoded and checked for layer count, layer names and merged pixels. Opening them in Krita remains unverified.
- `Design/ArtSource/UnityPNG` contains byte-identical copies of the three current Unity textures (`Cover.png`, `Paper.png` and `Forest.png`) and composite PNGs from the two new layered documents. The files are staged outside Assets.
- The wider folder consolidation remains pending. The archive was scoped to scenes outside the build list. The four unresolved vendor texture references, the Windows build and FMOD playback are open validation items before relocating the affected production dependencies.


## Iteration V4 verification and art provenance

Initial state and previous archives are recorded above. The timestamped snapshot is `Backups/IterationV4-20261211-160501` on E:. The comic menu, Forest, Rockwell and LoadingScreen retain their original scene GUIDs and global build paths. Windows inherits the global list. The legacy route and the four earlier archives remain available. No further production scene or vendor relocation was completed in V4.

Unity's bundled Roslyn compiler completed the updated Assembly-CSharp using the Editor build response file and a temporary output path. The file-level audit checked the scene GUIDs, serialized component references, six cover sprite entries and all OpenRaster layer PNGs. The currently open Rockwell session advanced to frame 2884 with four cars, the extension, transformers and a character portrait. The health frame was inactive. The probe observed a Rockwell cinematic in progress and resolved both new cover assets as Unity Sprites. This observation preceded the request to move clouds to Rockwell. The Console exposed native allocation in a damage-component field initializer. The code now allocates its block in Awake, and the final compiler check passed. A post-fix runtime pass remains pending. The separate Play Mode test runner timed out at 420 seconds after repeated Unity licensing entitlement errors. Audible FMOD, Windows build, full input traversal and the cloud-scene reload remain unverified.

- [Forest artwork comparison](Evidence/IterationV4/Forest-Background-Art-Comparison.png) shows editable art development. [Comic sticker contact sheet](Evidence/IterationV4/Comic-Sticker-Cutouts.png) shows the transparent cutouts. These are source-art proofs.
- The previous forest composite and portraits come from the project. The V4 sky, celestial bodies, vegetation silhouettes and cloud shapes were produced with an assistant-written deterministic drawing script. The stickers, save panel and two loading covers were user-supplied. The assistant split the sticker sheet and configured the Unity presentation.
- URJC's public guidance requires instructor authorization for AI use in assessed work. The exact 2026–27 course instructions could not be verified via the public guide. The artifacts remain development evidence pending the teacher's requirements. [URJC guidance for students](https://www.urjc.es/images/facultades/poweru/documentos/RECOMENDACIONES_DE_USO_ESTUDIANTES.pdf)

### Cloud relocation

| Previous path | Current path |
| --- | --- |
| `Assets/_IronGiant/Art/Environment/Forest/ForestCloudFar.png` | `Assets/_IronGiant/Art/Environment/Rockwell/RockwellCloudFar.png` |
| `Assets/_IronGiant/Art/Environment/Forest/ForestCloudNear.png` | `Assets/_IronGiant/Art/Environment/Rockwell/RockwellCloudNear.png` |

Unity's AssetDatabase moved both cutouts and verified their original GUIDs. The OpenRaster source still contains the original editable layers. Export the two cloud cutouts to the paths in this table.

### Interactive Play Mode follow-up

The connected Editor recovered after the isolated test runner had failed. In Rockwell, two live billboard cloud layers, the four-car pool, a road change on recycle, the corrected damage initialization and the portrait overlay passed. The full day/night callback ran for 15 seconds, rejected overlap, reached the cloud palette endpoint and restored the gameplay camera. The character rig switched to the Giant and the health model accepted damage. A synthetic T key did not reach gameplay input in that run, so the automated check used the direct controller callback. The menu and forest run verified Options → Controls → Options using the buttons, all three Continue previews, the comic loading route, the forest cinematic framing and restore, bidirectional camera-driven parallax and the Forest departure to Rockwell. The forest departure test used the existing callback without replaying the full chase.

The Editor Console showed a set of Animator teardown warnings from both player movement components. The reset now touches the Animator only while an active controller is initialized. The coastal play session subsequently loaded a 6,741-vertex terrain mesh and its MeshCollider, ocean, pine mesh, eight store signs, cars, clouds and substation.

## Scene consolidation and Rockwell art

All 19 imported scenes now resolve below `Assets/Scenes`. ComicMenuPrototype, Chapter01_Forest_2D, Chapter02_Rockwell_3D and LoadingScreen are directly in that folder. The legacy CharacterTest is in Testing, the recovery snapshots are in Archive/Recovery, and the vendor scenes are separated by publisher in ThirdPartyDemos. The nine moves passed checks for scene hashes, metadata hashes, GUIDs and dependency GUID lists. Editor Build Settings and the inherited Windows build list retain their eight enabled entries and their original order. [Scene move manifest](../Backups/SceneConsolidation-20261211-172044/MoveManifest.tsv)

Rockwell's sky shader, material, preset and cloud cutouts are now grouped in `Assets/_IronGiant/Art/Environment/Rockwell/Sky`. The three Unity print exports are in its sibling Textures folder. The [Rockwell source art guide](ArtSource/Rockwell/README.md) links to the four layered PSDs and two panorama exports. The moves retained GUIDs and byte hashes. [Sky move manifest](../Backups/RockwellSkyAndTextures-20261211-173325/MoveManifest.tsv)
