# Rockwell · Informe de continuidad V6–V8

## Situación inicial y alcance

Unity 6000.3.10f1, URP 17.3.0, Input System y Unity Version Control. No se detectó repositorio Git ni informe independiente V7. [Auditoría inicial](../V6/Initial.md), [inventario](../V6/ScenesAndPrefabs.tsv), [pruebas V6](../V6/Play.log). Las copias en Backups/V6-20261212 y Backups/V8 no incluyen Library. El primer respaldo conserva las rutas completas. No se publicaron cambios. El inventario inicial detectó 15 referencias externas sin resolver en recursos de renderizado y materiales de terceros, fuera de las escenas. No se modificaron esos originales.

Se conservaron los ocho destinos. ComicMenuPrototype, Chapter01_Forest_2D, Chapter02_Rockwell_3D, TitleScreen, MainMenu, LoadingScreen, Testing/CharacterTest y DeanJunkyard. El orden de ejecución de la historia se controla con SceneTransition. No se habilitaron ranuras de Continue.

## Evidencia por sistema

| Sistema | Estado y evidencia |
| --- | --- |
| Atuendos y cooperación | Probado en V6. Explorer, linterna, restauración del aspecto, capa de 187 vértices, variante de brazo, interacción y suelta. [Capa](../V6/03-Hero.png), [armadura](../V6/15-ArmorAfter.png). |
| NPC y daños | Probado parcialmente. Cinco personajes, observador, FSM, utilidad, avisos temporales, reacciones, recuperación de ocho piezas y restitución al 70 %. [Especificación](../../EnemyList.md). No se implementó un BT. |
| Iluminación y audio | Probados los planos de central y faro y la vuelta a la cámara. Se observó una fuente musical en el menú. FMOD instalado, bancos y eventos sin verificar. La música del [MP4](../V6/Rockwell%20Twilight.mp4) solo pertenece al montaje. |
| Escala | Parcial. [Medidas](../../WorldScale.md). Bosque a 26, costa a 18 en reposo y escala jugable sin alterar. No se ha certificado el ajuste del coche en la palma ni el entorno de calibración. |
| Barco y prólogo | Prototipo ejecutado en Rockwell. Control por teclado implementado. La prueba desplaza el barco hasta el umbral. Falta prueba de navegación manual. [Caída](Fall.png), [impacto](Splash.png), [superficie](Surface.png), [giro](Turn.png). |
| Ojos | Dos focos dirigidos. Las dos mediciones antes de LateUpdate dieron 0,66° y 0,68° en el primer recorrido y 4,49° en el último, dentro del semicono interior de 8°. El parpadeo cambia la apertura luminosa. No se verificaron mallas de párpado. |
| Bosque | Prueba guiada con la animación de marcha. El ensayo con colisión de punta falló. Tras restaurar el umbral corporal se registraron cuatro apoyos en seis segundos. [Paso](Stride2.png), [cartela](DaysLater.png), [salida](Later.png), [ciudad](Town.png). No se ha probado una huida manual completa. |
| Fotos | Capturas reales en costa y bosque con claves de prueba. Se verificaron PNG, navegación y revelado en la primera versión. [Álbum](Album.png) y [visor](Print.png) son anteriores al cambio de escala. Zoom y reinicio implementados sin prueba completa. Sin filtros. |
| Cinemáticas | Se probó el regreso de pines a [Cinematics](ReplayReturn.png) antes del ajuste de marcha. Se conectaron atlantic y twilight. Sus repeticiones completas siguen pendientes de prueba. |
| Terreno y materiales | Agua del curso aplicada a la costa durante el prólogo. Nieve y musgo en prototipo. [Vista del norte](Snow.png) anterior al ajuste de luminosidad. El nuevo tono y las piedras con musgo requieren inspección visual. Se conserva la ubicación de la central. [Procedencia](../../ShaderDevelopment.md). |
| Taller | Adquisición y equipamiento de capa verificados mediante callbacks. [Trajes](Outfits.png) y [reparación](Workshop.png). En la vuelta se registró salud 1 y atuendo 1. Precios configurables a cero. La persistencia entre procesos y los cobros reales quedan sin probar. |
| Guardado | PlayerPrefs con prefijos versionados para la colección y el taller. PNG en persistentDataPath. El estado de reparación se transfiere durante la visita. No hay guardado narrativo completo. |
| Presentación | Se conservan el arte original, el paralaje, las nubes y el timelapse. Cartelas temporales sin añadir indicadores fijos. [Flujo de arte](../../ArtDirection.md). |

## Validación

[Registro de las pruebas](Test.log) y [scripts y recursos](Files.txt). Los ensayos se ejecutaron en Play Mode con acciones programáticas. El primer recorrido V6 expiró al repetir una carga. Dos pruebas más específicas completaron el flujo del taller. El error transitorio CS2001 al retirar el grabador se resolvió tras actualizar la base de recursos. Una muestra anterior de 80 fotogramas de Editor dio mediana 10,1 ms y p95 18,9 ms. Es anterior a V8 y no mide el rendimiento final. No hubo prueba de compilación de jugador ni mando físico.

## Siguiente hito

Completar el recorrido manual desde ZARPAR, revisar pasos y luces, validar el guardado tras cerrar el proceso y resolver la escala de la ciudad con pruebas de cámara, conducción y daños. Revisar la entrega académica y declarar asistencia de IA en programación, montaje y documentación.


## Cierre de la prueba

La última ejecución produjo las dos cartelas con trama y confirmó el retorno a Rockwell sin barco. El recorrido de prueba forzó la posición del barco y de Hogarth, usó los métodos de compra y seleccionó páginas desde código. No demuestra el funcionamiento manual de todos los botones ni de los dispositivos. La toma de nieve es previa al ajuste del material. El guion de prueba final está en Backups/V8/Final-V8Check.cs, fuera del jugador. Los ficheros de pruebas IG.test.* no se utilizan en una partida normal.
