# V6 · registro de partida · 12 diciembre 2026

Unity 6000.3.10f1, URP e Input System. Workspace de Unity Version Control GiganteDeHierro_GiganteDeHierro. Git no detecta repositorio. Editor abierto en Chapter02_Rockwell_3D con cambios sin guardar. Unity CLI y Pipeline responden. Última compilación correcta. Hay errores históricos de herramientas temporales y avisos del Editor, entre ellos ResetTrigger al desactivar Hogarth. La copia de seguridad local está en Backups/V6-20261212. El inventario incluye la herramienta temporal RockwellWest ya retirada tras el diagnóstico.

| Objetivo | Estado inicial | Indicio y decisión |
|---|---|---|
| Orden de escenas, cargador, perfil Windows | COMPLETE | Ocho entradas, ruta principal en índices 0 a 2. Windows hereda la lista. Mantener legado y archivos. |
| Nueva partida y retorno, pausa y opciones | PARTIAL | SceneTransition y ChapterPresentation. Repetir prueba actual. |
| Opciones persistentes y progreso de sesión | COMPLETE | PlayerPrefs de opciones, managers de sesión. |
| Partidas guardadas y créditos en el cómic | MISSING | Tres huecos inactivos. Sin página propia de créditos. |
| Movimiento, salto de Hogarth, cámara, cambio, vuelo | PARTIAL | Evidencia previa en GameArchitecture. Vuelo requiere desbloqueo. |
| Cornisas y cooperación | UNVERIFIED | Interact, TryTakePalm y ReleaseGiant presentes. |
| Ataques, selección, armadura, recuperación | PARTIAL | Consumidores independientes. Q compartida. F7 y F8 de diagnóstico. |
| Daño físico | PARTIAL | RockwellReassembly y GiantDamagePresentation. Tinte y piezas. |
| Aspectos | PARTIAL | Hero y Explorer existentes. Variante equipada sin CharacterOutfits. |
| Reinicio del Animator | BROKEN | HogarthMovement.ResetInputState escribe sin verificar inicialización. |
| Bosque, paralaje, nubes y timelapse | PARTIAL | Dos capítulos con T, fuentes provisionales, transiciones ya implementadas. |
| Fuentes editables | COMPLETE | ORA, PSD y exportaciones en Design/ArtSource. |
| Ciudad, rutas, tráfico, iluminación y VFX | PARTIAL | Terreno unificado, giro en bordes, seis modelos en cuatro plazas, URP con SSAO. |
| Destrucción y restauración | COMPLETE | Prueba anterior en Play Mode de 33 edificios y restauración. |
| NPC civiles y militares | PARTIAL | Cinco residentes, señales, percepción espaciada, estados y utilidad. Falta distinguir rumor y peligro. |
| Taller y economía | PARTIAL | Siete ofertas con precio inicial cero. Sin reparación explícita. |
| Menú, ilustraciones y transiciones | COMPLETE | Se conserva ComicMenuPrototype, Controls, giro y zoom. |
| Audio | PARTIAL | Plugin FMOD y tema MP3 presentes. Ningún bank en Assets. Reproducción sin verificar. |
| HUD | PARTIAL | Marco y texto antiguos ocultos. Brújula permanente en Rockwell. |
| Rendimiento, compilación Windows y mando físico | UNVERIFIED | Comprobar por separado. |
| Capítulos, enemigos y efectos opcionales | UNVERIFIED | Pospuestos hasta validar la ruta principal. |

Los ficheros Baseline.json y ScenesAndPrefabs.tsv proceden del análisis de referencias externas en YAML. Los doce ficheros sin meta propio están dentro de paquetes nativos FMOD para macOS. Ningún GUID duplicado ni meta huérfano. Quince GUID candidatos en recursos del renderizador y materiales externos requieren comprobación adicional. Las referencias locales y binarias requieren pruebas en Unity.
