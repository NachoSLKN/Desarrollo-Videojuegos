# NASCOR VR Metro

![Bienvenida a Metro VR en el andén](img/portada.jpg)

Simulador de conducción de metro desarrollado en Unity con XR Interaction Toolkit.

La demo del portfolio funciona con teclado y ratón mediante el simulador XR. Abre la ficha de Metro VR, pulsa Jugar y amplía la ventana para ver los controles.

Entra en la cabina, atiende el teléfono e introduce la clave antes de usar la palanca y el freno.

## Galería de la demo WebGL

| Controles del simulador XR | Inicio del recorrido |
| --- | --- |
| ![Panel de movimiento e interacción](img/controles.jpg) | ![Pasajero en el andén junto al tren](img/anden.jpg) |


Unity 6000.3.17f1 · Development build · 23 December 2026

Start in Assets/Scenes/SampleScene. Train_2 is additive and supplies the XR handset pivot and socket. It is not a standalone entry point. Train_1 and recovery scenes are preserved.

Al entrar en la cabina, el primer aviso pide descolgar el teléfono para escuchar las instrucciones.

![Vista de la cabina y del túnel al iniciar la tarea](img/cabina.jpg)

## Controls and modes

The Windows player starts with the existing XR simulator. Choose Simulador or Gafas VR in the top left. F2 toggles the two modes. On the headset, press Y on the left controller and select the change button. Connect Quest Link before requesting Gafas VR. If no display starts, the game returns to the simulator. The selector keeps the same scene, rig and driver task. Jugar PC starts conventional desktop controls from the launch menu. This separate desktop option lasts until restart.

The OpenXR loader uses manual initialization for the in-game selector. The Gestor XR editor commands change project defaults and are separate from the live control switch.

## Playing

Press Jugar, then focus the Game view. In the editor the existing XR Interaction Simulator starts automatically. Walk with WASD. The driver entrance is at the Circle near the front of the train. Approach to board. Entry and restart use the same black fade as the cabin handoff.

Pick up TELEFONO and listen through the recording. Bring it within about 11 cm of the cradle to see the built-in blue XR preview, then release it. Lift it again to replay. Enter 4, 7, 2, 6 on the physical keys and press OK. BORRAR corrects one digit. A red ERROR clears the entry. A green OK unlocks ARRANQUE.

Start, release FRENO, then select and push the T-handle up the marked slot. Half travel targets 30 km/h and full travel targets 60 km/h. Release to coast, apply FRENO and wait for zero before APAGAR. Press OK to return to the menu.

Desktop mode runs without active XR or the editor simulator. Use mouse look, E or left click, and Esc to pause. Hold the handle and drag vertically. Press Enter at completion.

## Project map

- Assets/Art contains Station, Train, Characters and Rendering. Train/Animations includes the original pivot controller and door clips.
- Assets/Scripts contains Station, Cabin, Audio, UI, VR, Rendering, ScriptableObjects and Legacy. Legacy preserves earlier exercises and experiments.
- Assets/Editor contains the boarding, material, validation and organization tools. Assets/Scripts/VR/GestorXRModosEditor.cs shares the runtime selector and editor-only Gestor XR commands.
- Assets/Prefabs/XR stores the original rig prefab. XR and XRI retain their original settings and simulator paths.
- Assets/Resources contains runtime-loaded audio, UI, materials and transitions. Keep their relative paths.
- Assets/Settings contains rendering and input configuration. Archives holds installers and source packages.
- NASCOR-moves.txt records AssetDatabase moves. Directory moves include their contents. All 1,188 GUIDs from the pre-organization backup were found afterward, with 428 paths changed before relocating Gestor XR. Its additional move is recorded separately.

## Validation and release checklist

Completed means checked in this editor. Partial means implemented in part or still awaiting acceptance. Pending means additional work is needed. Blocked means an external input or device is needed.

| Area | Completed | Partial | Pending or blocked |
| --- | --- | --- | --- |
| Audit | Project and history inspected. No Git root detected. Backups in sibling Backup_20261223_063133 and Backup_20261223_184343. | Asset inventory and dependency review | Full licensing and visual audit |
| Menu | XR menu start callback, movement lock and release, clear starting view | Controls and Objectives panels, PC start, opening fade, text and navigation | Public link buttons blocked on verified URLs. MenuInicialVR exposes both fields. The live simulator and headset switch needs headset acceptance testing. |
| Desktop | Input System present | Movement, mouse look, E/click, pause, cursor, desk controls, restart | Full PC and WebGL playthrough and browser performance |
| XR | Existing simulator, rig, camera, WASD movement, direct selection and socket release tested | Tracked controls, turning, teleport, world UI | Hardware validation blocked on headset. WebXR deferred. |
| Station | Striped rider moved to the side and held until Play | Station materials, colliders, lighting, train scale, guidance, ventilation and spatial sound | Geometry walkthrough, lighting and collision review |
| Driver entrance | Circle trigger, additive load, cabin placement, task initialization | Door triggers, 1.5 s clips, sound, fade and automatic closing | Visual checks of pivot, clearances and fades on headset |
| Passengers | Four door pairs linked to four rider variants | Sliding, door sounds, alternating steps, entry, waiting, seating, exit and avoidance | Footstep sounds, full-cycle clearance and seating review |
| Phone | XR pickup, playback, native hover preview, return to socket | Replay and subtitle presentation | Approved narration and distribution rights for the existing temporary Spanish voice |
| Keypad | Digit sequence, correction, reject 0000, accept 4726, red and green screen, startup lock | Per-button controller ergonomics, sound balance | Physical headset test |
| Operation | Startup, brake release, proportional acceleration, coast, brake, stop, shutdown and menu return via scripted interactions | Engine pitch, moving station, status display and interlocks | Continuous track seam, physical comfort, dedicated startup, shutdown and braking sounds |
| Objectives | Ordered cabin flow and restart in simulator | World-space current task and completion message | Full visual checklist, dedicated completion panel and parity across platforms |
| Audio | Playback state of phone and motor checked | Ventilation layers, door slides, ring, keypad and completion tones, reduced ambience during calls | Listening pass, richer station background, menu feedback and mixer review |
| Visuals | Rendered console, lever, key labels and screen checked | URP, original train, station and passenger materials | Complete texture and shader review, reflections, shadows and performance |
| Technical | Script compilation, one active EventSystem in cabin, no new errors or warnings during last simulator pass | Missing references, interaction layers, subscriptions and scene reopen | Profiler pass, texture/audio budgets, load timings, native and WebGL builds |

## Test evidence

The W input test held the rig at z 25.33 during the menu and advanced to 27.16 after Play. The striped passenger stayed at (-4.45, 0.14, 24). The XR socket displayed its native preview with the handset 9.2 cm away, then selected the handset on release. The lever test measured 30 and 60 km/h, then 50.39 km/h after coasting and zero under braking. Tests used Unity CLI and temporary editor probes with simulated input and selected callbacks. No headset or release certification is implied.

Earlier Console entries included UnityEditor.SceneViewMotion shortcut exceptions. The run after the project fixes did not reproduce them. The menu now checks the active gravity provider before enabling jumping. The additive scene uses the station EventSystem. Controller haptic feedback is suppressed only on the editor simulator.
