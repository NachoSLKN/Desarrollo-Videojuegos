# Controles de la versión V4

La página del juego se abre en **Options → Controls**. Las asignaciones de acción compartidas proceden de `Assets/InputSystem_Actions.inputactions`. Para atajos directos, la tabla identifica el componente que consume la entrada.

| Acción | Teclado o ratón | Fuente | Ámbito y disponibilidad |
| --- | --- | --- | --- |
| Seleccionar una opción | Flechas o WASD | `InputSystemUIInputModule` | Menú cómic |
| Activar una opción | Enter o clic izquierdo | `InputSystemUIInputModule` | Menú cómic y botones activos |
| Atrás | Esc | `ComicMenuPrototype`, acción Cancel del módulo UI | Menú cómic. En Controls vuelve a Options |
| Desplazar la referencia | Rueda, Av Pág y Re Pág | `ScrollRect`, `ComicMenuPrototype` | Controls |
| Moverse horizontalmente | A / D o ← / → | `Player/Move`, `ForestChapter` | Hogarth, bosque. Solo usa el eje horizontal |
| Saltar | Espacio | `Player/Jump` | Hogarth, bosque y Rockwell |
| Correr | Mayús izq. | `Player/Sprint`, `HogarthMovement` | Hogarth, bosque y Rockwell |
| Reintentar | E o Espacio | `Player/Interact`, `Player/Jump` | Bosque, después de fallar |
| Pausar o reanudar | Esc | `UI/Cancel`, `ForestChapter` | Bosque |
| Alternar día y noche | T | `GameControls.Timelapse`, `ForestSky`, `RockwellDayNight` | Bosque en exploración y en suelo. Rockwell fuera de pausa y recuperación |
| Moverse | WASD o flechas | `Player/Move`, `HogarthMovement`, `IronGiantMovement` | Rockwell, ambos personajes |
| Interactuar | E | `Player/Interact` y respaldo directo | Rockwell. Hogarth puede trepar o soltarse. El Gigante ofrece la mano según el contexto |
| Saltar o soltarse del Gigante | Espacio | `HogarthMovement`, `Player/Jump` | Hogarth, Rockwell |
| Cambiar personaje | Tab | `RockwellPlayerRig`, `Player/SwitchCharacter` | Rockwell. Se aplaza durante la cinemática |
| Pausar o reanudar | P | `GameControls.RockwellPause`, `ChapterPresentation` | Rockwell. Disponible fuera de la cinemática |
| Volver al menú cómic | Clic en Return to Comic Menu | `ChapterPresentation`, `SceneTransition` | Menú de pausa de ambos capítulos |
| Cámara orbital y zoom | Movimiento del ratón y rueda | `ThirdPersonCamera` | Rockwell |
| Liberar o capturar cursor | Esc y clic izquierdo | `ThirdPersonCamera` | Rockwell. Esc también puede saltar la cinemática |
| Despegar y aterrizar | F | `Player/Fly`, `IronGiantMovement` | Gigante tras desbloquear las piernas |
| Ascender y descender | Espacio y Ctrl izq. | `Player/FlyVertical` | Gigante mientras vuela |
| Correr en suelo | Mayús izq. | `IronGiantMovement.UpdateSprintInput` | Gigante, Rockwell |
| Golpe | Clic izquierdo | `IronGiantCannon` | Gigante sin apuntar |
| Apuntar | Mantener clic derecho | `IronGiantCannon` | Extiende los brazos equipados y desplegados |
| Rayo ocular | V o clic derecho sin brazos activos | `IronGiantEyeBeam` | Gigante, si el equipo lo permite |
| Fijar objetivo | Q | `Player/LockOn`, `CharacterLockOn` | Si el componente está activo y hay objetivo elegible |
| Alternar brazo de guerra | Q | `IronGiantCannon.warArmKey` | Gigante con brazo izquierdo equipado |
| Disparar cañón | Clic izquierdo apuntando o C | `IronGiantCannon.fireKey` | Gigante con arma de brazo equipada |
| Disparo explosivo con ambos brazos | Mayús izq. + disparo | `IronGiantCannon` | Brazo izquierdo desplegado y brazo derecho equipado |
| Atajo anterior de día y noche | N | `RockwellDayNight` | Rockwell |
| Saltar la cinemática | Esc | `RockwellDayNightPreset.allowSkip` | Rockwell, si el preset lo permite |
| Mover pieza | WASD | `RockwellReassembly`, Recovery Move | Rockwell durante la recuperación |
| Seleccionar pieza siguiente | Tab | `GameControls.RecoveryNext` | Rockwell durante la recuperación |
| Ensamblar pieza | E | `GameControls.RecoveryDock` | Rockwell, en el punto de montaje |
| Probar daño superficial | F7 | `GameControls.TestDamage` | Rockwell. Gigante activo. Editor, desarrollo o testControls |
| Autodestrucción de prueba | F8 | `GameControls.SelfDestruct` | Rockwell. Editor, desarrollo o testControls |

Q puede accionar el brazo y el bloqueo de objetivo cuando ambos consumidores están activos. Clic izquierdo también recaptura el cursor si estaba liberado. Tab y E quedan reservados para las piezas durante la recuperación. C sigue presente como Crouch en el asset compartido, pero el inventario de los capítulos no encontró un consumidor de agacharse. Enter y las teclas 1 y 2 aparecen en el mapa Player, pero los ataques y la selección de piezas usan sus propios consumidores. Los componentes legacy `IronGiantWarMode` y `IronGiantWarArmToggle` declaran Q mediante Input Manager. El proyecto está configurado con Input System. El flujo alternativo conserva el arranque por tecla o clic en `TitleScreenController`.


## Navegación V8

Barco con W/S o flechas verticales para acelerar y retroceder, A/D o flechas horizontales para virar. Esc pausa o reanuda. En Options seleccionar Photo Album y luego Develop o View. Zoom amplía el encuadre y Reset conserva el original. Cinematics permite Replay tras el desbloqueo. En Rockwell, M muestra los lugares mientras se mantiene pulsada, K cambia atuendo, L conmuta la linterna del explorador, E inicia cooperación y Espacio permite soltarse. T activa el ciclo de luz.
