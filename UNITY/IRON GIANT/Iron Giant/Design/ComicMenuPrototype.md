# Interactive comic menu prototype

Open `Assets/Scenes/ComicMenuPrototype.unity` and enter Play Mode. In V4 this is the shared build list's entry scene. The Encounter's forest zoom loads `Chapter01_Forest_2D` through the existing LoadingScreen. The historical menu scenes remain registered. See [game architecture and chapter flow](GameArchitecture.md). The forest preview described below is the V3 baseline and remains the fallback when the chapter destination is unavailable.

## Options website links

- **Visit Project Website** opens the [project's GitHub Pages site](https://nachoslkn.github.io/Desarrollo-Videojuegos/UNITY/IRON%20GIANT/) in the system browser. Edit **Project Website Url** on the `ComicMenuPrototype` component to change the destination.
- **Visit Itch.io** sits alongside it and displays **Coming Soon** while **Itch Io Url** is empty or invalid. To activate the caption when the page is ready, assign an absolute HTTP or HTTPS URL on `itch.io` or one of its subdomains in the same Inspector. The caption becomes clickable and joins keyboard navigation the next time the menu loads.
- Both captions use the existing printed button styling and scale with the comic page. Arrow keys move between enabled captions, Enter activates the focused caption, and Back to Cover sits below the links.

Play Mode checks in Unity 6000.3.10f1 exercised directional focus, hover feedback, and pointer raycasts through the uGUI EventSystem. The GitHub Pages click invoked the browser callback once, and the URL returned HTTP 200. Clicking the disabled itch.io caption produced no click event. Both captions and their labels fit at 1920 × 1080 and 800 × 600.

## Layered artwork · V3

The [previous cover](ComicMenuScreenshots/01-Cover.png) used a typeset masthead and two rectangular crops from a flattened cover. The [V3 cover](ComicMenuScreenshots/V3-Cover-1920x1080.png) keeps the original character illustration and printed spine. A ruled charcoal masthead carries the transparent illustrated title, DC mark, Super-Team Family masthead, issue and price badge, and Comics Code seal. The navigation sits on the cover's sky in two rows. The title is larger than in the first V3 Game view pass, and the lower caption row leaves more space for the Giant's head.

- Ten distinct supplied elements were integrated. Seven are alpha-bounds crops from the original numbered PNG layers in `Assets/Art/UI/HUD/Comics/` (02 barcode, 03 publisher mark, 04 issue and price, 05 Comics Code seal, 06 family masthead, 09 title, and 17 moon). The remaining three are the existing `01_Iron_Giant_Loading.png`, `02_The_Big_League.png`, and `04_Magnus_Iron_Giant.png` used as archival illustrations beside the empty Continue slots. Two of the seven crops replace flattened marks from the baseline.
- `ComicEditorial.png` is a derived 1024 × 512 alpha atlas. The scene binds it and the archive covers using asset references. `Masthead`, its `PublicationMarks` group, and `InteractiveCaptions` are independent uGUI layers. The paper and cover illustration appear first, followed by the title, editorial prints, and interactive captions. New Game receives focus after the reveal. The background print drifts slightly with the pointer while the book stays fixed.
- Interior pages share ink spine rules and a barcode colophon. The Encounter separates the narration and the Giant into framed panels, with a moon behind the Giant. Continue pairs three archive illustrations with clearly labeled disabled slots. Options uses ruled audio and display panels with a framed character cutout. When the target exposes a single quality preset, the stepper is disabled and skipped in keyboard navigation. Exit sets the return caption in a printed band beneath the illustration.
- Forward and reverse turns use a wider moving highlight, a narrow paper bend, and three warm shadow bands. The existing interaction lock stays active through the turn. Forest entry blends in the full-screen art from the panel crop and fades it on reverse. The forest preview continues to use the registered Cancel action and the on-page return caption. Chapter 1 remains unassigned until a playable scene is available.
- The standalone comic scene continues to use the existing looping Iron Giant theme and the Unity AudioListener volume control. The project audio setting and FMOD integration were retained.

Changed files are `Assets/Scripts/UI/ComicMenuPrototype.cs`, `Assets/Scripts/UI/ComicMenuMotion.cs`, `Assets/Scenes/ComicMenuPrototype.unity`, the new `Assets/Art/UI/ComicMenuPrototype/ComicEditorial.png` and its meta, and this document. The pre-edit scene, scripts, and document are in `Backups/ComicArtworkV3-20261202`. The original artwork and the six previous captures remain available.

### V3 live validation

Unity 6000.3.10f1 compiled the revised menu without a compilation failure. After the first cover capture, a second visual pass enlarged the title, added grouping rules, tightened the caption spacing and refined the interiors. The final Game view run used the actual Unity Input System with virtual mouse and keyboard devices.

- All four cover buttons opened by mouse. Arrow navigation, Enter and Escape worked. Continue's three empty slots retained Back to Cover focus when clicked. The Exit page confirmed safely inside the Editor and returned to the cover.
- The cover narrowed and expanded in the expected directions. Both pages were locked during the turn. Forest entry worked from the panel and from its focused caption, resized to 4:3 without stretching, and reversed with either Escape or the return caption.
- The Options volume stepper changed the AudioListener level. Fullscreen toggled the Editor label and stored preference. The active target exposes only PC quality, so its disabled arrows and keyboard bypass were verified. The test restored any changed preferences. Standalone window switching, standalone quit and the multi-preset quality path still need a player or another target.
- The theme had one active looping AudioSource. Its sample position advanced from 417715 to 430886 at 45% source volume. The test verified playback and listener volume inside Unity.
- The final run introduced zero Console errors and zero warnings. The Console history contains four earlier errors from an out-of-range index in the temporary resolution test cleanup. That test code was corrected and is outside the shipped menu.

### V3 Game view captures

- Cover at [1920 × 1080](ComicMenuScreenshots/V3-Cover-1920x1080.png), [1600 × 900](ComicMenuScreenshots/V3-Cover-1600x900.png), [1920 × 1200](ComicMenuScreenshots/V3-Cover-1920x1200.png), [1280 × 960](ComicMenuScreenshots/V3-Cover-1280x960.png), and [800 × 600](ComicMenuScreenshots/V3-Cover-800x600.png).
- [Pointer hover](ComicMenuScreenshots/V3-Cover-Hover.png), [keyboard-selected Continue](ComicMenuScreenshots/V3-Cover-Keyboard.png), and [mid-turn](ComicMenuScreenshots/V3-Page-Turn.png).
- [The Encounter](ComicMenuScreenshots/V3-Encounter.png), [Continue](ComicMenuScreenshots/V3-Continue.png), [Options](ComicMenuScreenshots/V3-Options.png), [Exit](ComicMenuScreenshots/V3-Exit.png), and [forest zoom](ComicMenuScreenshots/V3-Forest-Zoom.png).

### Remaining art and integration

The transparent editorial PNGs needed no Krita extraction. The existing forest composite still shows hard vertical tree-layer seams in the full-screen preview. For a future source-art polish pass, open `Forest.png` in Krita at 1280 × 720, keep the current image as a locked reference, and mask the hard tree edges on duplicate layers using the supplied `14 - Bosque primer plano izquierdo.png`, `15 - Bosque primer plano derecho.png`, and `16 - Bosque lejano.png` as source material. Keep transparent edges on the isolated trees and export a new opaque 1280 × 720 composite with the sky and ground merged behind them. Assign the new texture to ComicBook's Forest Art field. The reading-surface print sits behind the book, the inset print sits inside the Encounter frame, and the zoom copy sits above the book and behind the preview caption. Keeping one shared texture preserves the matching entry and return crop.

## Live Play Mode validation · 2026-12-02

The final run used Unity 6000.3.10f1 and sent virtual mouse and keyboard events through Unity's Input System in the live Game view. The Console reported zero errors and zero warnings before and after the run. Compilation was idle and had no reported failure.

| Interaction | Verified result |
| --- | --- |
| Cover and page turns | The cover reveal completed. New Game and Options opened by mouse. Continue and Exit opened with arrow navigation and Enter. The moving paper edge accompanied the cover as it narrowed forward and expanded in reverse. |
| New Game and forest | Clicking the forest illustration or pressing Enter on its caption opened the full-viewport forest preview. Escape and Back to the Page each reversed the zoom and restored focus to Enter the Forest. Escape then restored cover focus. |
| Continue | Clicking each of the three disabled slots preserved Back to Cover focus. Enter activated the return and restored Continue focus. |
| Options | The volume stepper changed the AudioListener level. The test restored the previous volume preference. Escape returned to the cover. |
| Exit | No, Return received initial focus. Down and Enter activated Yes, Exit and displayed the Editor confirmation. Clicking No, Return restored Exit focus on the cover. |
| Music | The looping `IronGiantTheme` AudioSource reported playback at 45% source volume and advanced from sample 270009 to 284121. This verifies playback inside Unity. |

Two fixes were retested. `ProjectSettings/AudioManager.asset` enables Unity's built-in audio at the project level for the menu's existing AudioSource. Playback passed after restarting the Editor. `Assets/Scripts/UI/ComicMenuPrototype.cs` reserves space between the focus diamond and the caption lettering, verified on the rendered Encounter page.

The final Game view PNGs are 1918 × 1079.

- [Main cover](ComicMenuScreenshots/01-Cover.png)
- [New Game · The Encounter](ComicMenuScreenshots/02-The-Encounter.png)
- [Continue](ComicMenuScreenshots/03-Continue.png)
- [Options](ComicMenuScreenshots/04-Options.png)
- [Exit confirmation](ComicMenuScreenshots/05-Exit.png)
- [Forest zoom](ComicMenuScreenshots/06-Forest-Zoom.png)

Additional viewport sizes, controller input, quality and fullscreen changes, standalone quit and the eventual Chapter 1 scene handoff are outside this run.

## Interactive comic checkpoint

The cover reveals the paper and artwork before settling the masthead and enabling focus on New Game. The publisher and issue crops have ink keylines. Returning from a page restores the previously selected cover caption without replaying the entrance.

- Page turns keep the cover leaf in front in both directions. A broad paper highlight, fine crease, and three shadow bands follow the moving edge. The explicit menu states gate input during the entrance, turns, and zoom. Back uses the project's Input System UI Cancel action.
- The Encounter now introduces Chapter 1 through a forest panel and a short Hogarth caption. Clicking the illustration or activating Enter the Forest zooms from the same crop to the viewport. The book fades as the forest expands. Back reverses the zoom and returns focus to the chapter page. The preview identifies unavailable gameplay and shows a separate failure message if a future configured scene cannot load.
- Continue shows three empty, disabled slots outside the navigation and raycast paths. Options keeps master volume, fullscreen preference, and quality. Fullscreen changes the player window in a standalone build. The Editor updates the saved preview choice. Exit defaults to the return caption, clears the previous confirmation when reopened, and quits only in a standalone player. Interior titles use the cover display font and return captions share cover feedback.
- The comic scene loops the existing `Assets/Audio/Music/IronGiantTheme.mp3` through a Unity AudioSource at 45% source volume. Master volume controls the mix through AudioListener. Page Flip and Caption Click are optional clip bindings. The FMOD settings reference an external Studio project and bank build, and the workspace supplied no usable banks or menu events for this scene.
- The existing scene inventory identified no playable Chapter 1 forest scene or save provider. Encounter Scene stays empty. The forest preview remains the entry destination. No required Krita exports were identified for this implementation.
- Files changed in this checkpoint are `ComicMenuPrototype.cs`, `ComicMenuMotion.cs`, the scene's Menu Music reference, and this document. The pre-edit copies are in `Backups/ComicExperience-20261202-041906`.

### Validation and next milestone

Before the live run, Unity 6000.3.10f1's bundled Roslyn compiler completed the updated gameplay assembly with no diagnostics. Static checks verified seven scene asset links, four cover bindings, spacing including tilt and shadows, and page fit and zoom crop math at 1920 × 1080, 1600 × 900, 1920 × 1200, 1280 × 960 and 800 × 600. Forward and reverse shadow bounds also passed.

1. Extend the visual pass to the additional viewport sizes and capture hover, focus and mid-turn frames.
2. Test controller navigation and Cancel, plus rapid clicks during the turn.
3. Resize during and after the forest zoom. Exercise quality, screen mode, retained settings and confirmed exit in a standalone prototype build.
4. When a playable forest scene is available, register it and LoadingScreen in the prototype build profile, assign its scene path on ComicBook, and verify the loading handoff.

## Main cover checkpoint

- The cover uses the original character composition as its base. The publisher mark and issue stamp are sampled from `03_Iron_Man_vs_Iron_Giant.png` and layered beside the masthead. The masthead uses the existing Iron Giant display font, and a dim forest print fills the reading surface behind the book.
- New Game, Continue, Options and Exit are live printed captions in the sky above the Giant. New Game is the primary caption. The four retain explicit directional navigation and their original destinations. Keyboard or gamepad focus adds a diamond and a colored outline. Hover lifts the ink, and a press sinks it into its shadow while the hit area stays fixed. The masthead settles into place on startup and navigation uses the existing page-turn animation.
- The scene adds `Cover Print` and `Cover Font` references on ComicBook. Original textures, meta files and GUIDs were preserved. The verified pre-edit files are in `Backups/ComicCover-20261202-040903`.
- Unity 6000.3.10f1's bundled Roslyn compiler completed the updated gameplay assembly with no diagnostics using the Bee Debug response file. Static checks passed for scene references, the four destination bindings, caption spacing and viewport fit at 1920 × 1080, 1920 × 1200, 1440 × 1080 and 800 × 600. Play Mode input, rendered composition and fresh Game view captures remain pending. The existing screenshot folder contains the previous checkpoint's captures.

## Interaction

The cover carries four printed captions. New Game opens The Encounter and introduces Chapter 1 in the forest. Enter the Forest scales and centers the illustrated forest panel until it covers the viewport. Continue shows three empty, disabled save slots. Options changes master volume, fullscreen and Unity quality. Exit opens a confirmation page, with Editor-safe confirmation and standalone quit. Arrow keys move focus, Enter activates the selected caption, and Escape turns back to the cover or returns from the forest preview. The captions also support mouse interaction.

## Components and integration

- `ComicMenuPrototype.cs` composes the uGUI book, registers pages and owns navigation, caption handlers, settings preferences and optional click/page-turn AudioClip references.
- `ComicMenuMotion.cs` animates the page edge and scale, gates interaction during each turn through the calling controller, and measures the forest panel in canvas coordinates for the zoom. It also contains caption feedback for focus, hover, press and disabled states.
- Assign the actual Chapter 1 scene path to Encounter Scene on ComicBook once the scene is playable and included in the active build. The prototype will call the existing SceneTransition, whose LoadingScreen starts the asynchronous destination load. The currently registered CharacterTest is the existing menu's target and is not used as Chapter 1.
- Save slots currently display the artwork as a printed vignette and have no save data dependency. Bind a real save provider when available.
- For a standalone prototype build, include ComicMenuPrototype in a separate build profile. Existing scene registrations are in ProjectSettings/EditorBuildSettings.asset. Restore-point copies are in Backups/ComicMenuBaseline.

## Artwork

- Original reference and 18 same-canvas PNG cutouts are in `Assets/Art/UI/HUD/Comics` alongside the original three export archives. These include the reconstructed sky, forest, title, labels, frame, and characters.
- `Assets/Art/Source/Krita/UI/PruebaKrita.kra` is a 512 × 512 Krita file with a single Fondo paint layer. No layered PSD or ORA was found in the workspace or comic export archives reviewed.
- `Assets/Art/UI/ComicMenuPrototype` contains four derived runtime textures. Cover keeps the original character composition and reframes the masthead area for the captions. Paper samples the reconstructed sky texture. Forest reframes the original tree and sun layers for the wide panel. GiantDetail uses the supplied character export. Each can be replaced in the scene inspector by a new Krita export. Keep Krita working files separate from the Unity-ready textures and preserve existing asset GUIDs when replacing a PNG.
- Printed texture is baked into the supplied artwork. The prototype uses no additional fullscreen shader. Refine cutout seams, outlines and halftone in Krita. URP 17.3 uses the project's PC renderer, and the menu uses ordinary overlay uGUI.

## Pending

- Verify the handoff against the playable Chapter 1 scene once it is in this project.
- Connect genuine save metadata and preview screenshots.
- Review final chapter layouts and lettering in Krita. Consider commissioned paper flip and caption sounds if desired.
- Test fullscreen behavior and quit in a standalone build. The prototype currently exposes the directly functional global volume, screen mode and project quality controls.

## Continuation checkpoint

- `Assets/Scripts/UI/ComicMenuPrototype.cs` adds a viewport gutter, preserves keyboard focus on background clicks, wires directional neighbors on New Game, Options and Exit, and moves the forest preview caption toward the bottom so the illustration remains visible. Wide and tall illustrations use aspect-preserving crops, and character cutouts fit their frames.
- `Assets/Scripts/UI/ComicMenuMotion.cs` uses cosine foreshortening and a moving shadow at the page edge. The existing interaction lock covers both turn directions and the forest animation. Caption feedback distinguishes focus, hover, press and disabled states. The forest overlay matches the panel's initial crop, fills the viewport during the zoom and recalculates its crop while the preview is open.
- `Design/ComicMenuPrototype.md` records this checkpoint. The scene and its serialized references still use the same imported artwork and optional audio fields. The restore point is `Backups/ComicMenuContinuation-20261201-072558`.

### Validation

- Unity 6000.3.10f1's bundled Roslyn compiler completed the project gameplay assembly using the current Bee Debug reference list, with no compiler diagnostics. The older non-Debug response file contains moved source paths and was superseded for this check.
- The scene's script GUID and all four texture GUIDs resolve to existing assets. No Chapter 1 scene or save provider was identified in the inspected scene and script inventory. The forest preview and disabled save slots remain available.
- Geometry checks passed at 1920 × 1080, 1920 × 1200, 1440 × 1080 and 800 × 600. The book fits within the 8 px minimum gutter on each edge. The fullscreen forest crop retains 100%, 90% and 75% of the illustration width at 16:9, 16:10 and 4:3 respectively. These are geometry checks.
- Unity CLI 1.1.0 reported `STATUS_DESCRIPTOR_UNREADABLE` for the running Editor, and the Console command could not reach a ready Pipeline instance. The CLI update check also failed to reach Unity's CDN. Live Console, rendered layout, mouse and keyboard interaction, Play Mode, runtime performance and standalone checks remain pending. The six files in `Design/ComicMenuScreenshots` are baseline captures from the previous checkpoint.

### Resume in Unity

1. Open `Assets/Scenes/ComicMenuPrototype.unity` in Unity 6000.3.10f1. Refresh scripts and check Console for new errors. Enter Play Mode with the Game view focused.
2. At 16:9, 16:10 and 4:3, use the mouse and arrow keys plus Enter to open each cover caption. Click the reading surface and check that keyboard focus remains. Double-click during a turn and verify that it starts only one transition. Use Escape and the return captions to verify reverse turns and restored cover focus.
3. On Continue, click each empty slot and press Enter to verify that Back to Cover retained focus. Change master volume and quality, and verify that Exit confirmation keeps the Editor running. On New Game, enter the forest, resize the Game view with the preview open, then return to the panel with Escape and with the return caption.
4. Capture the cover, four destination pages and fullscreen forest preview to `Design/ComicMenuScreenshots` after the visual pass. Use a separate standalone build profile to validate windowed and fullscreen settings and application exit.
5. Once Chapter 1 is playable, register it and the existing LoadingScreen in the active build profile, assign its path in ComicBook's Encounter Scene field, and verify the loading handoff. Music and effects controls still need real mixer routing, and the planned visual effects need a separate URP compatibility pass.

### Latest connectivity and input checkpoint

- The running Unity Editor process was visible and Windows reported it as responding. A fresh Unity CLI status probe failed with `STATUS_DESCRIPTOR_UNREADABLE` and access denied on the project discovery descriptor. The accessible Editor log had no fresh assembly reload or compilation entries, so the Editor's current phase could not be established. Play Mode, Console and fresh captures still require a readable Pipeline connection or the Editor UI.
- Disabled save captions now pass pointer events through to the background, preserving keyboard focus. Static review of the installed Input System's pointer handling confirmed that its background-click setting only suppresses deselection when the hit target has no selection handler. Enabled captions retain their original outline hit area.
- In `ComicMenuPrototype.cs`, book scale and stationary forest framing now update only when the viewport changes, with a forced layout pass when the preview caption is first created. The zoom coroutine still updates the image during the animation.
- Unity's bundled compiler accepted the revised gameplay assembly with no diagnostics. These input and resize changes still need the Play Mode checks above. The pre-edit source and documentation are in `Backups/ComicMenuContinuation-20261201-080015`.


## Iteración V4

- Options incorpora [Controls](Controls.md) con desplazamiento mediante rueda y teclado, y regreso a Options mediante Back o Esc.
- Continue muestra el panel CLANG! facilitado por el usuario en los tres espacios. El estado Empty slot y las acciones desactivadas siguen dependiendo de la ausencia de partidas guardadas.
