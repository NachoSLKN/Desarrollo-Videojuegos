# ConfiguraciÃ³n de escenas

## Menu

### Objetivo

Pantalla principal temporal que permita comenzar la partida y acceder en el futuro a opciones, crÃ©ditos y salida.

### JerarquÃ­a prevista

```text
Menu
â”œâ”€â”€ Main Camera
â”œâ”€â”€ Canvas
â”‚   â”œâ”€â”€ Background
â”‚   â”œâ”€â”€ Title
â”‚   â”œâ”€â”€ MenuPanel
â”‚   â”‚   â”œâ”€â”€ Button_Play
â”‚   â”‚   â”œâ”€â”€ Button_Options
â”‚   â”‚   â”œâ”€â”€ Button_Credits
â”‚   â”‚   â””â”€â”€ Button_Quit
â”‚   â””â”€â”€ FadePanel
â”œâ”€â”€ EventSystem
â””â”€â”€ MenuManager
```

### Canvas

- Render Mode: Screen Space - Overlay.
- UI Scale Mode: Scale With Screen Size.
- Reference Resolution: 1920 Ã— 1080.
- Match: 0.5.

### Funciones

- `PlayGame()` carga `CharacterTest`.
- `Options()` abre un panel provisional.
- `Credits()` abre un panel provisional.
- `QuitGame()` cierra el juego.

---

## CharacterTest

### Objetivo

Laboratorio para probar modelo, rig, animaciones, cÃ¡mara, control y combate sin romper la escena de juego.

### JerarquÃ­a prevista

```text
CharacterTest
â”œâ”€â”€ Main Camera
â”œâ”€â”€ Directional Light
â”œâ”€â”€ Environment
â”‚   â””â”€â”€ Ground
â”œâ”€â”€ IronGiant_Player
â”‚   â”œâ”€â”€ Mesh
â”‚   â”œâ”€â”€ Armature
â”‚   â””â”€â”€ CameraTarget
â””â”€â”€ TestManager
```

### Normas

- Solo un Gigante completo en la escena.
- Los demÃ¡s FBX se usan como fuentes de animaciÃ³n.
- No aÃ±adir assets de ciudad definitivos aquÃ­.
- Mantener esta escena como sandbox permanente.

---

## CityPrototype

### Objetivo

Primera escena jugable con una ciudad hecha mediante bloques simples.

### Contenido inicial

- Plano o terreno.
- Calles anchas.
- Cubos como edificios.
- Gigante.
- CÃ¡mara.
- Un enemigo provisional.
- Algunos props a escala.

## IteraciÃ³n V4

- Los tres capÃ­tulos de producciÃ³n conservan sus rutas y los cuatro prototipos archivados constan en [ProjectReorganizationAudit.md](ProjectReorganizationAudit.md). La escena de arranque es ComicMenuPrototype. LoadingScreen sigue siendo el cargador compartido.
- Chapter01 aÃ±ade ForestSky junto al controlador existente. La escena usa 15 s, cielo base anclado, nubes con factores de desplazamiento de 0,035 y 0,09, lÃ­nea de Ã¡rboles con 0,20 y recortes de primer plano con 0,12. El cielo conserva el arte anterior en la referencia del controlador. El encuadre de la cinemÃ¡tica congela la posiciÃ³n de seguimiento usada por las capas hasta restaurar la cÃ¡mara.
- Chapter02 conserva RockwellDayNight, su shader, las luces, niebla y estado de recuperaciÃ³n. El preset usa 15 s. El ciclo automÃ¡tico estÃ¡ desactivado en la escena. La restauraciÃ³n del mundo al amanecer sigue configurada en el preset. La salida de escena y la desactivaciÃ³n limpian el estado de cÃ¡mara de la cinemÃ¡tica.
- ChapterPresentation usa los iconos existentes. El bosque conserva el aviso de fallo. Rockwell oculta Health Frame, Status y el botÃ³n de autodestrucciÃ³n. Los eventos de salud, las piezas, los tornillos y la tienda siguen disponibles.
- RockwellRoadside genera una plataforma transitable al este del terreno, tres carreteras, cuatro vehÃ­culos reutilizables y una subestaciÃ³n. Cada coche cambia a otra carretera al salir de su carril. El trÃ¡fico es ambiental y la subestaciÃ³n muestra una descarga visual cercana.
- El paisaje editable estÃ¡ en [ArtSource/ForestSky-V4.ora](ArtSource/ForestSky-V4.ora). Exportar el elemento editado a `Assets/_IronGiant/Art/Environment/Forest` con su archivo PNG y el mismo encuadre. ForestSky tambiÃ©n admite asignar una textura distinta desde el Inspector. Los PSD del pase anterior permanecen en ArtSource.
- Los seis stickers estÃ¡n en `Assets/_IronGiant/Art/VFX/ComicStickers`. RockwellComicEffects conserva el prefab y el temporizado del impacto existente, con CLANG para tornillos, ZAP para rayo y subestaciÃ³n, WHOOSH para despegue y BEEP para trÃ¡fico. La orientaciÃ³n sigue la cÃ¡mara principal cada fotograma. BOOM y CRASH quedan disponibles como recortes adicionales.


### Rockwell coast and traffic

The production Rockwell scene generates a continuous coastal blockout off the existing terrain. It includes a collidable rocky headland, a narrow beach, ocean, pine ridges and cottages. Main Street uses eight mid-century storefronts, sidewalks, colored façades, striped awnings and shop lettering. The working substation and pooled traffic share the extension. The four car prefabs use VehicleVisuals.SetWheel with their VehicleCatalog rolling radii. The angular travel uses distance moved in the current frame and retains wheel phase when a vehicle changes roads.

The supplied coastline, storefront, night, facade and winter references are in [References/Rockwell](References/Rockwell). The blockout captures those landmarks and proportions at prototype detail. Snow accumulation, film-matched dressing and period replacement vehicles remain art tasks. The loading comic rotation contains eight covers under `Assets/Art/UI/Comics`.

## Rockwell scene and production folders

- Abrir `Assets/Scenes/Chapter02_Rockwell_3D.unity`. El suelo extendido usa la capa Ground y se une al terreno original. El bloque oriental contiene la costa y el faro. Las laderas y las casas pequeñas rodean el resto del pueblo.
- Las letras de Main Street usan texto 3D con ocultación por distancia y orientación. Las ventanas y faros de los coches reciben la paleta nocturna del controlador existente. El faro tiene una luz puntual con un alcance de 15 m.
- Los efectos de cómic se mantienen en `Assets/_IronGiant/Art/VFX/ComicStickers`. El material de entorno y los coches comparten el shader cartoon, con refuerzo de luz puntual en las superficies de Rockwell. Las texturas de detalle se pueden sustituir desde [los PSD de Rockwell](ArtSource/Rockwell/README.md).
- RockwellRailLoop genera un circuito con una locomotora y dos vagones. El hueco visible omite tres tramos de vía; el recorrido matemático se conserva para el prototipo estético.


## V8 · Escenas compartidas

ComicMenuPrototype → LoadingScreen → Chapter02_Rockwell_3D con SeaPrologue → Chapter01_Forest_2D → Chapter02_Rockwell_3D libre. Para la introducción usar Nueva partida y ZARPAR. Al abrir Rockwell directamente se mantiene el modo jugable normal. La galería se abre en Options. El perfil Windows hereda la lista de ocho escenas. El prólogo separado queda archivado en Backups/V8.
