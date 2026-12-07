# HORROR SCAPE ROOM VR final polish

## Project and recovery

- Project folder `E:\Unity\Proyecto Casa VR Unity 6`. Unity Editor `6000.3.17f1`, XR Interaction Toolkit `3.3.1`, OpenXR `1.16.1`, Built-in Render Pipeline.
- The enabled build scene is `Assets/Scenes/ProyectoCasaVR.unity`. The workspace has no Git metadata. The Unity 2021 project was outside the scope of all operations. No GitHub push was made.
- Before modifying the Unity 6 project, backed up `Assets`, `Packages`, and `ProjectSettings` to `E:\Unity\CasaVR-Unity6-Backup-20261207-135956`. The backup preserves scene files and asset metadata.
- Installed Unity Pipeline `1.0.1` for Unity CLI inspection, scene authoring, compilation, and runtime verification.

## Work by phase

| Phase | Result |
| --- | --- |
| 0 · Audit | Confirmed the start scene, active prefab-backed XR Origin, inactive legacy rigs, continuous movement, teleport targets, XR UI module, house wall and floor colliders, existing animation controllers, puzzle callbacks, simulator tools, and imported horror logo. Identified an error shader on a roof material, a duplicate simulator menu registration, gaps in the exterior collision boundary, and objective interactions above normal controller reach. The original scene already had serialized routes for all five objectives. |
| 1 · Organization | Organized the gameplay hierarchy using section roots. Preserved original assets, scene objects, world transforms during reparenting, and prefab links. Existing geometry was retained. New materials live in a single dedicated folder. |
| 2 · House materials | Added five Built-in Standard material variants. Reused the project's grunge, stone, and dark herringbone albedo and normal maps for stone walls, worn floors, ceiling, and wood panels. Set lower gloss on masonry and iron accents with moderate metallic response. Fixed the roof error shader through scene material assignment. Tuned ambient and directional light for façade visibility and removed real-time shadows from existing local accent lights. |
| 3 · Player collisions | Kept XRI's camera-relative Character Controller body manipulation and original structural colliders. Added five simple perimeter blockers outside the interior routes and a dedicated threshold blocker. Added a tracked-head sweep against structural colliders. Guarded teleport requests against threshold crossings, obstructed paths, and overlapped endpoints. |
| 4 · Exterior start | Added a world-space canvas with the imported `Assets/Logotipo de terror VR oxidado.png` and `COMENZAR`. XR UI remains available while locomotion providers wait for start. The original camera-mounted objective display becomes visible inside the room. |
| 5 · Entrance and exit | Added two sliding entrance leaves, a capsule-clearance threshold, a physical lock while objectives are active, automatic exit opening on completion, and the `HAS ESCAPADO` world-space ending panel. |
| 6 · Objectives | Retained existing chest, interior door, window, ghost and butterfly actions. Added reach-height XRI selection controls beside the original puzzles and a one-time completion event. The interior door objective remains independent of the exit gate. |
| 7 · Controls | Updated the existing `Gestor XR` menus for Simulator, Quest Link, Mock HMD, and Inspector access to the continuous move provider. The simulator is restricted to the Editor and is disabled by the hardware profiles. Removed the duplicate registration for the separate sensitivity tool while preserving both files. |
| 8 · Decoration | Added iron braces, stone gate trim, and two shadow-free amber lights at the threshold. Reachable controls use compact dark wood plates and unobtrusive supports. |
| 9 · Validation | Ran Edit Mode and Play Mode checks through Unity CLI against the saved gameplay scene. See results below. |
| 10 · Documentation | Gameplay scene, new materials, script assets, and XR settings saved. |

## Saved changes

- Scene — `Assets/Scenes/ProyectoCasaVR.unity`.
- New gameplay scripts — `Assets/Scripts/CasaEscapeFlow.cs` and `Assets/Scripts/CasaTeleportationProvider.cs`.
- Updated gameplay scripts — `Assets/Scripts/ListaObjetivosCasa.cs`, `Baul.cs`, `BotonPuertaDB.cs`, and `Ventana.cs`. The existing `PuertaDeslizanteZona` mechanism and original butterfly selection event remain in use.
- Editor scripts — `Assets/Editor/GestorXRModosEditor.cs` and the duplicate menu registration in `Assets/Scripts/EscapeRoomSimuladorSensibilidadEditor.cs`.
- XR configuration — `Assets/XR/XRGeneralSettingsPerBuildTarget.asset` and `Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset`. The Simulator profile is selected for immediate Editor testing. Select **Gestor XR → 2 - Meta Quest Link (OpenXR)** for a hardware run.
- Materials in `Assets/Models/Materials/CasaVR/` — `Piedra envejecida`, `Pavimento gastado`, `Techo ahumado`, `Roble oscuro`, and `Hierro oxidado`. Existing texture importers and source files were preserved.
- Prefab adjustments are scene overrides on the current XR rig and teleport interactables. Source prefab files were not edited.
- Pipeline dependency — `Packages/manifest.json` and `Packages/packages-lock.json`.

## Final hierarchy

```text
ProyectoCasaVR
├── ---ENVIRONMENT---
├── ---HOUSE---
│   ├── Casa
│   ├── Puertas interiores
│   ├── Ventanas de la casa
│   ├── Entrada principal
│   └── Contorno de colisión
├── ---PROPS---
├── ---INTERACTABLES---
│   ├── CajaMariposa
│   ├── Mesa de interacciones
│   └── Controles de objetivos
├── ---PLAYER-XR---
│   ├── XR Origin (XR Rig)
│   ├── Destinos de teletransporte
│   └── Legacy XR and simulator objects (inactive)
├── ---UI---
│   ├── Existing canvas and XR EventSystem
│   ├── Menú exterior
│   └── Fin de la experiencia
├── ---LIGHTING---
├── ---AUDIO---
├── ---GAME-MANAGERS---
│   ├── GameManager
│   └── GestorObjetivos
└── ---DECORATION---
    └── Remates y lámparas del umbral
```

The existing objectives canvas is parented under the active XR rig. The escape state component lives on `---GAME-MANAGERS---`.

## Gameplay and locomotion

| State | Behavior |
| --- | --- |
| `WaitingToStart` | Spawn outside. Disable previously enabled XRI locomotion providers while keeping the controllers and tracked-device UI active. Gate blocker is solid. |
| `EnteringHouse` | Start button hides the menu, restores eligible providers, and animates the gate open over 1.2 seconds. The blocker clears at the end of opening. |
| `ObjectivesInProgress` | Crossing into the house through the aperture with radius clearance restores the blocker, closes the leaves, and displays the objective HUD. |
| `ObjectivesCompleted` | The fifth unique objective signals completion. The state waits for the gate to finish its closing animation if necessary. |
| `ExitUnlocked` | The gate opens automatically. Use continuous movement to walk through the threshold. Teleport remains available for clear destinations on the current side. |
| `Finished` | After moving fully outside, the objective HUD hides and `HAS ESCAPADO` appears. |

The five tracked actions are **Abrir el baúl**, **Activar la puerta**, **Liberar la mariposa**, **Abrir la ventana**, and **Descubrir al fantasma**. The sealed window reveals the ghost, and also counts as opening a window. The door control operates the original interior sliding door. The butterfly's original selection event remains wired, and its reachable control plays the same animation and reports the same objective. Repeated actions cannot advance the count twice.

The continuous move provider uses **8.5 scene units/s** (up from 8.0), configurable on the active rig's **Move** object in the Inspector. Character Controller radius is **0.24**, skin width **0.035**, step offset **0.30**, and minimum movement distance **0**. Original input bindings and turn options were retained. Legacy rigs are inactive. Threshold crossings require walking so teleport cannot skip the entrance or exit trigger.

## Validation results

| Check | Result |
| --- | --- |
| Unity compilation and scene save | Passed on `6000.3.17f1`. No new errors. Gameplay scene reopened/reported clean in the Editor. |
| Edit Mode scene audit | One active XRI interaction manager, one XR UI input module, two active UI-capable controller rays, zero missing script components, and zero missing or error-shader renderer materials. |
| Edit Mode XR profiles | Quest Link assigned OpenXR and disabled the simulator. Mock HMD assigned its loader and disabled the simulator. Simulator disabled automatic XR loader initialization and restored the Editor simulator, including prefab fallback. Movement menu selected the Move Inspector. |
| Edit Mode puzzle reachability | 18,156 connected floor samples from the interior entrance using Unity physics queries. All nine reachable controls passed floor connectivity and direct approach checks with the final perimeter. |
| Play Mode full sequence | Passed. Verified outside spawn, blocked move input and teleport before start, tracked-device ray hitting `COMENZAR`, UI click dispatch, gate opening, actual XRI continuous movement across the doorway, gate closure, physical lock, blocked cross-threshold teleport, accepted same-side teleport, all five objective actions through XRI selection, HUD at 0/5 and 5/5, duplicate event suppression, automatic exit unlock, and actual XRI movement out to the ending panel. |
| Play Mode collision follow-up | Passed. Actual XRI continuous input stopped at the solid façade next to the open gate. The floor supported the rig during wall contact. An injected tracked-camera displacement was clipped at the façade. |
| Visual and Console checks | The Unity player-camera render showed the imported logo and readable start button over the textured façade. The last Play Mode run had zero Console errors. Existing Oculus sample deprecation warnings remain. |

Play Mode checks used deterministic movement input through XRI's input readers, the tracked-device UI raycaster and EventSystem, XRI manager selections, and a simulated tracked-camera movement. This validation used the Editor simulator. It included neither physical controller input nor a physical Quest Link session.

## Quest Link checks remaining

- Connect a Quest through Link, select the Quest Link profile, and verify OpenXR starts against the installed PC runtime.
- Run the full sequence with physical controllers. Check UI ray alignment, menu readability in both eyes, puzzle control reach and feedback, floor calibration, crouching and turning comfort, and tracking near door jambs and walls.
- Verify valid teleport destinations with physical controllers and confirm inaccessible points are rejected.
- Verify stable headset frame timing and the appearance of materials and lighting in stereo. An on-headset performance capture and headset playthrough were not performed.

---

# Main menu, entrance and desktop/VR follow-up

## Saved project

Implemented in Unity **6000.3.17f1**, XRI **3.3.1**, and the Built-in Render Pipeline. The active build scene is still `Assets/Scenes/ProyectoCasaVR.unity`. The workspace has no Git metadata. The Unity 2021 project and GitHub were outside the operations.

Before editing, copied `Assets`, `Packages`, `ProjectSettings`, and `Documentation` to `E:\Unity\CasaVR-Menu-Backup-20261207-144056`.

## Entrance and windows

- Removed the scene text object displaying the old **VR SCAPE ROOM** title. The imported horror logo remains assigned to the main menu.
- Removed the two generated gate leaves and bound the original theatre door mesh to the existing state machine. The original mesh translates sideways 21 scene units when opening. The dedicated solid blocker, threshold, façade colliders, and independent interior door actions remain wired.
- Six window animations previously wrote root local X and Z from the ghost window's recorded position. Added a parent pivot at each window's authored position and a scene-specific shared Animator override. The new clip plays a local vertical offset of 0 to 4.78 and retains the original controller states. Root motion is disabled. The original animation assets and window prefabs remain available.
- Opening the sealed ghost window still plays the existing ghost Animator and completes its original objective.

## Menu, checkpoint and interfaces

| Screen | Behavior |
| --- | --- |
| **INICIAR PARTIDA** | Opens the entrance from a fresh exterior spawn. Starting from a paused run reloads the scene and clears previous progress. |
| **CONTINUAR** | Active for a valid checkpoint or paused run. Restores an exterior start or the safe interior checkpoint, objective bits and visited window states. The completed checkpoint is deleted at the ending. A checkpoint stores puzzle state and a safe spawn, rather than a precise headset or desktop pose. |
| **OPCIONES** | Master, music and SFX gains, ambient brightness, quality, shadows and MSAA. Desktop settings cover resolution, window/fullscreen, walk speed, mouse sensitivity, sprint multiplier, maximum duration, recovery and sprint effect strength. XR settings cover walk speed, stick movement, teleportation, turning mode and angle/speed, comfort vignette, controller/hand appearance and optional compass. XR render scale is shown only when the XR display is active. Desktop resolution acts on the desktop player window. |
| **CONTROLES** | Shows desktop bindings and describes the existing XRI controller bindings. Desktop interaction and sprint can be rebound, and the settings persist. |
| **CAMBIAR ESTILO DE JUEGO** | Selects keyboard/mouse or XR. The physical VR route uses the configured OpenXR loader. If it is unavailable in a build, the game stays in desktop mode and displays the Quest Link setup/restart message. |
| **SALIR** | Confirmation page calls Unity's application quit command in a player build. |

The charcoal, oxidized bronze, rust and ivory styling is used in the main menu, pause, controls, options, mode selector, and HUD. The objective text and ending panel share the updated ivory palette. Settings, checkpoints and binding overrides use separate versioned PlayerPrefs keys.

## Runtime modes and controls

The prior keyboard route was the runtime-instantiated `XR Interaction Simulator` driving `DynamicMoveProvider.moveSpeed = 8.5`. The saved build now uses one XR Origin, Camera, AudioListener and Character Controller in either mode. `CasaSession` disables the Simulator, tracked camera pose driver, XR controller objects and XRI locomotion for desktop play. Desktop uses an Input System UI module on the existing EventSystem. VR re-enables tracking, XRI controllers and the tracked-device UI module and disables desktop actions. The existing `Gestor XR` Editor tool still controls the project loader profiles. Runtime has no dependency on that Editor assembly.

| Input | Desktop | VR |
| --- | --- | --- |
| Movement | **WASD** | Left stick, as wired to the active move provider |
| Look or turn | Mouse delta | Head tracking, right-stick snap or continuous turn |
| Interaction | Left click on the visible puzzle plate, rebindable | Grip selects or grabs the target. Trigger activates or presses UI. |
| Teleport | Walk the route | Right-stick teleport aim with the existing XRI mode, release to teleport, grip to cancel. Doorway crossings still require continuous movement. |
| Sprint | **Left Shift**, rebindable | Desktop sprint is unavailable |
| Pause | **Esc** | Left menu button or right secondary button where available |
| Change input style | Main/pause menu | Main/pause menu via the controller ray |

**Desktop speed:** `Assets/Scripts/CasaDesktopController.cs`, component **CasaDesktopController** on `---GAME-MANAGERS---`. The Inspector field **Default Walk Speed** (serialized `defaultWalkSpeed`) initializes runtime **WalkSpeed** at **14 scene units/s**. Options can override it. The controller applies input velocity through `CharacterController.Move`.

**VR speed:** **8.5 scene units/s** on the active rig's `DynamicMoveProvider.moveSpeed`, with a separate Options value. Snap and continuous turn providers are enabled mutually exclusively. The gate and perimeter use the existing shared collider setup.

**Sprint:** defaults to 1.5× for up to 4 seconds, with a 4-second full charge. After exhaustion, releasing sprint and recovering a partial charge allows it again. The desktop HUD shows stamina. The adjustable desktop effect combines a slight field-of-view increase and a peripheral vignette. VR uses an optional comfort vignette with the effect off by default.

**Compass:** smoothed camera yaw against Unity world +Z as north and +X as east. The top-right readout displays cardinal/intercardinal direction and heading. Desktop visibility and optional VR visibility are configurable.

## Hands and asset provenance

- Reused the project's rigged `Assets/Prefabs/HANDS/LeftHand.fbx` and `RightHand.fbx`, with the existing `LeftHandAnimator.controller` and `RightHandAnimator.controller`. The new Standard material gives the hands a dark leather treatment.
- Each visual follows its corresponding tracked controller. `CasaHandPose` drives the existing **Grip** and **Trigger** animator floats. This supplies controller-driven grab and trigger/pinch poses. The controller-vs-hands setting switches visuals without changing interaction bindings.
- The XRI action asset contains Meta Aim Hand and OpenXR Hand Interaction bindings. This scene does not enable articulated hand tracking or a controller-free mode. That requires an enabled compatible hand subsystem/profile and a separate headset validation.
- No third-party package was installed. An external alternative identified during review was the rigged [Free Pack – VR Hands](https://assetstore.unity.com/packages/3d/props/free-pack-vr-hands-402280), listed under the Standard Unity Asset Store EULA. The project's imported hand models were sufficient, so Asset Store entitlement and import were unnecessary. Source licensing metadata for the pre-existing FBX files was not established from the workspace.

## Verification

| Suite | Final result |
| --- | --- |
| Edit Mode | Original door is the only bound entrance mesh and the old title is absent. Six windows have separate pivots, and every open clip sample moved vertically at its own position. Both hand pose components are present. |
| Desktop Play Mode | Actual injected mouse UI click starts the game. Pre-start WASD stays at spawn. Two Editor runs measured approximately **13.84** and **13.86 units/s** with W. Shift+W reached **20.26 units/s** on the final run. Sprint exhausted, recovered to full, and its visual strength could be saved at zero. Esc paused movement and Continue resumed it. The physical gate stopped backward walking. |
| Persistence | Continue was unavailable with no save and restored an interior checkpoint after stopping and restarting Play Mode. Desktop speed and the sprint-effect option restored. A corrupt checkpoint stayed disabled. Starting fresh from pause reloaded the scene with zero objectives and an exterior spawn. |
| Desktop objectives and escape | Virtual mouse-button input through the desktop action map operated all nine plates. Every window moved **(0, 4.78, 0)** at its own location. All five goals, including the ghost, unlocked the door. Keyboard movement reached the ending, and the completed save cleared. |
| XR Simulator | World-space XRI ray resolved to the new Start button. Only XRI locomotion ran. Two hand visuals followed simulated controllers and the appearance setting switched back to controllers. XRI movement entered the room, cross-threshold teleport was rejected while locked, XRI selection completed all five objectives, and XRI movement reached the ending. |
| HUD and bindings | Compass matched N/E/S/O and 000/090/180/270 degrees. Its visibility toggle worked. A virtual keyboard rebind changed the sprint label and saved an override. |
| Compilation and scene | Unity script compilation passed. The Scene command reported the gameplay scene saved and clean. Final Console error count was zero. |

Early test attempts exposed a legacy UI input configuration, retained prefab position overrides on the windows, and Editor focus restrictions on injected devices. The UI modes were split, position overrides corrected, and test fixtures isolated from physical input. The final runs above passed. Known non-blocking warnings cover Oculus sample API deprecations, two negative-scale lockers in the existing scene hierarchy, and simulator haptic capabilities.

### Outstanding manual checks

Physical Quest Link was unavailable for this run. Validate the OpenXR loader and headset-specific tracking, stereo UI readability, controller button mapping and hand model orientation on hardware. Check physical haptics, supported XR render scale, headset frame timing, native resolution/fullscreen changes, and the quit confirmation in a standalone build. No hardware hand tracking or standalone build was exercised.

## Files modified in this follow-up

- `Assets/Scenes/ProyectoCasaVR.unity`
- `Assets/Scripts/CasaEscapeFlow.cs`
- `Assets/Scripts/ListaObjetivosCasa.cs`
- `Assets/Scripts/Ventana.cs`
- `Assets/Scripts/CasaDesktopController.cs` and `.cs.meta`
- `Assets/Scripts/CasaSession.cs` and `.cs.meta`
- `Assets/Scripts/CasaMenu.cs` and `.cs.meta`
- `Assets/Scripts/CasaHandPose.cs` and `.cs.meta`
- `Assets/Animators/Ventana/Ventana abrir local.anim` and `.anim.meta`
- `Assets/Animators/Ventana/Ventana cerrar local.anim` and `.anim.meta`
- `Assets/Animators/Ventana/Ventanas con pivote local.overrideController` and `.overrideController.meta`
- `Assets/Models/Materials/CasaVR/Cuero oscuro de manos.mat` and `.mat.meta`
- `Documentation/Final_Polish_Unity6.md`

The window and hand prefab-instance changes are contained in the scene. The follow-up required no package manifest, project settings, source prefab, or XR Editor tool edits.

---

# Reparación de XR y World Space

Esta sección actualiza la descripción anterior sobre el arranque en escritorio y los Canvas. Se trabajó sobre `ProyectoCasaVR.unity` en Unity **6000.3.17f1** con XRI **3.3.1**. La copia previa a esta reparación está en `E:\Unity\CasaVR-XR-Repair-Backup-20261207-151419`. La comparación se hizo contra `E:\Unity\CasaVR-Menu-Backup-20261207-144056`.

## XR restaurado como modo principal

El XR Origin de la escena sigue enlazado al mismo prefab de XRI que el respaldo anterior. La causa del arranque en primera persona era la llamada a `ApplyMode(false)` incondicional en `CasaSession.Start`. Ahora se aplica directamente el modo elegido y se usa VR por defecto cuando no hay una selección explícita guardada. El componente FPS está deshabilitado en la escena y solo se habilita con la selección de escritorio. Las preferencias de modo que procedían del arranque automático anterior no cuentan como elección explícita.

- **VR:** la `Main Camera` original usa `TrackedPoseDriver`, los controladores izquierdo y derecho conservan sus acciones, y se habilitan Input Action Manager, Locomotion Mediator y XR Body Transformer. La locomoción autorizada sigue usando el Character Controller, Dynamic Move, Turn y el proveedor de teletransporte protegido. Se usa `XRUIInputModule`.
- **Escritorio:** la misma cámara se usa en mono con el seguimiento XR desactivado. Se deshabilitan los controladores, las acciones XR, Mediator, Body Transformer, los proveedores XRI y el Simulator. Se habilitan `CasaDesktopController` y `InputSystemUIInputModule`. Se verificó una cámara activa y un solo EventSystem.
- El prefab original de XRI 3.3.1 usa Near-Far con `SphereInteractionCaster` para interacción cercana y `CurveInteractionCaster` para el rayo, además de Poke y `XRRayInteractor` para teletransporte. Se conservó ese montaje original de agarre y rayos sin añadir un segundo selector cercano que compita por las mismas acciones.
- `Gestor XR` y sus tres perfiles se conservaron. Se seleccionó **Simulator** para la prueba y se dejó VR seleccionado. Si el runtime no está disponible, el arranque sigue en modo VR y el menú permite elegir escritorio de forma explícita con el ratón.
- La puerta, ventanas, objetivos, colisiones, sprint y brújula siguen utilizando su lógica existente.

## Canvas verificados en ejecución

| Canvas del juego | VR | Escritorio | Cámara de eventos |
| --- | --- | --- | --- |
| Menú principal, iniciar, continuar, opciones, controles, modo y pausa | WorldSpace | WorldSpace | Main Camera |
| Canvas_Objetivos | WorldSpace | WorldSpace | Main Camera |
| HUD · Brújula y resistencia | WorldSpace | WorldSpace | Main Camera |
| Fin de la experiencia | WorldSpace | WorldSpace | Main Camera |
| Canvas preexistente | WorldSpace | WorldSpace | Main Camera |

El menú inicial es un único panel físico situado delante del acceso, con el logo existente. Las páginas reutilizan ese panel. La pausa sitúa el panel delante de la cámara y el HUD conserva distancia de mundo respecto a la vista. En VR, el panel usa `TrackedDeviceGraphicRaycaster`. Escritorio usa el `GraphicRaycaster` sobre el mismo Canvas y con la cámara asignada. La interfaz interna del XR Interaction Simulator queda excluida.

## Pruebas independientes

- **VR / Simulator:** se seleccionó el perfil y modo VR. Se desplazaron por separado la cabeza y los dos mandos manipulando la entrada del Simulator. El Near-Far derecho devolvió un impacto en «INICIAR PARTIDA». Un ciclo de presión y liberación del gatillo del dispositivo simulado pulsó el botón por el XR UI Input Module, con el FPS deshabilitado. Después se entró mediante movimiento continuo de XRI, se comprobó el bloqueo del umbral y del teletransporte, se completaron los cinco objetivos mediante selecciones de XRI y se salió hasta mostrar la victoria World Space.
- **Escritorio:** se inició otra sesión, se seleccionó el modo teclado y ratón y se verificó la desactivación de XR. El ratón pulsó el mismo panel físico. Con entradas WASD y Shift inyectadas se midieron **14,00 unidades/s** y **21,00 unidades/s**, con agotamiento y recuperación del sprint. Se verificaron el giro mediante delta de ratón, la pausa World Space, la puerta bloqueada, las nueve placas de interacción, los cinco objetivos y la pantalla de victoria.
- **Verificación final:** los cinco Canvas se inspeccionaron en ambos modos. La escena está guardada y la compilación terminó sin errores. La prueba XR usó Simulator. Continúan pendientes Quest Link, la ergonomía del panel y el rendimiento en un visor físico.

## Archivos de esta reparación

- `Assets/Scripts/CasaSession.cs`
- `Assets/Scripts/CasaMenu.cs`
- `Assets/Scenes/ProyectoCasaVR.unity`
- `Documentation/Final_Polish_Unity6.md`
- [Captura del menú World Space desde la cámara XR](Validation/Menu-WorldSpace-XR.png)
- [Captura de la jerarquía del XR Origin, exportada desde el Editor](Validation/XR-Origin-Hierarchy.txt)

No se restauró la escena antigua ni se hizo push a GitHub.


---

## Iteración final de puertas, altura y modelos de mando

La escena guardada es `Assets/Scenes/ProyectoCasaVR.unity`. Se trabajó con Unity **6000.3.17f1**, Unity CLI **1.3.0**, XRI **3.3.1** y OpenXR **1.16.1**. La copia de seguridad local previa está en `E:\Unity\CasaVR-Iteration-Backup-20261208-001434` e incluye `Assets`, `Packages`, `ProjectSettings` y `Documentation`.

- **Opciones → Modelo de mando.** MANOS y MANDOS alternan los modelos izquierdo y derecho del rig original. Ambos usan las poses, acciones e interactores de los mandos. `CasaSession` guarda la selección en `CasaVR.Options.v1`. Esta escena usa OpenXR con mandos y carece de un rig activo de seguimiento óptico de manos.
- **Puerta D-A y cofre.** La puerta abre al acercarse desde el pasillo. El cierre empieza cuando se supera el plano de la puerta con margen para el radio y la tolerancia de la cápsula. El bloqueador sirve a la locomoción continua, la protección de desplazamiento de cabeza y la validación del teletransporte. El cruce se hace a pie mientras el objetivo está pendiente. La interacción con el cofre desde dentro completa el objetivo y vuelve a abrir la puerta.
- **Puerta D-B y salida.** D-B queda cerrada hasta activar su placa de objetivo y después permanece abierta. Ambas puertas interiores muestrean la misma curva de Animator en ambos sentidos durante un segundo, con bloqueo sólido hasta que la apertura termina. La salida principal sigue vinculada a los cinco objetivos y muestra **HAS ESCAPADO** tras cruzarla.
- **Continuar.** El checkpoint v1 conserva la carga de partidas anteriores. El indicador opcional `chestRoom` reanuda dentro de la sala si se guardó durante el encierro. La máscara de objetivos reconstruye el estado del cofre y de ambas puertas al cargar.
- **Altura.** Se ajustaron a **1,75 m** el offset nominal del XR Origin, la cápsula inicial y la cámara de escritorio. En Simulator se usa ese offset. OpenXR conserva la pose del visor y la altura física cuando el origen de tracking se configura a nivel de suelo. Se elevaron los nueve controles con sus placas, textos e interactores a `Y = 75.48` sobre el plano transitable de referencia `Y = 74.00`, a **1,48 m**.

### Validación ejecutada

| Prueba | Resultado |
| --- | --- |
| Unity CLI, recompilación y consola | Compilación finalizada. 0 errores en consola. |
| Escena principal | 0 componentes con scripts faltantes, contando objetos inactivos. Se recorrieron las referencias de juego al ejecutar la partida. |
| Simulator y escritorio | Cámara a 1,75 m en ambos modos. Ambos modelos de mano y mando alternaron en Simulator. MANDOS se restauró tras cargar de nuevo la escena. Escritorio permitió continuar y mover el personaje. |
| Recorrido automatizado en Simulator | Se usó el Character Controller para cruzar umbrales, con reposicionamiento entre estaciones. Se probó el cierre principal, la apertura de D-A al llegar, la espera con la cápsula en el umbral, el bloqueo físico y la denegación de teletransporte. Se invocaron los eventos serializados de las placas, se verificó la apertura de D-A y D-B, la máscara 31/31 y el panel final al cruzar la salida. |
| Alcance de las placas | Rayos físicos cortos alcanzaron los colliders de las nueve placas elevadas. |
| Guardado y carga | Se verificó el guardado al entrar y al abrir el cofre. Se recargó la escena y se continuó dentro de la sala bloqueada. Un guardado v1 antiguo con ambos objetivos completados abrió las dos puertas interiores. |

La prueba automatizada usó eventos de selección de XRI y rayos físicos. Quedan pendientes el recorrido continuo con entrada real de los mandos, la ergonomía en estéreo y la altura y el seguimiento en un visor OpenXR físico. El Editor quedó fuera de Play Mode con las preferencias y el guardado originales restaurados.
