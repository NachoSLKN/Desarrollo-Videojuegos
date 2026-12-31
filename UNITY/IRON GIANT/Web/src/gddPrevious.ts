export type Section = {
  id:string
  title:string
  status?:'Definido'|'Prototipo'|'En estudio'|'Pendiente'
  paragraphs?:string[]
  bullets?:string[]
  note?:string
  table?:{columns:string[]; rows:string[][]}
}

export type Chapter = {id:string; title:string; sections:Section[]}

export const chapters:Chapter[] = [
 {id:'introduccion',title:'01 · Introducción',sections:[
  {id:'sobre',title:'Sobre este documento',paragraphs:[
   'Este documento funciona simultáneamente como GDD y memoria de desarrollo.',
   'Las secciones aún no desarrolladas se mantienen para poder ampliar el documento durante el proyecto.'
  ]},
  {id:'origen',title:'Origen del proyecto y reinterpretación',paragraphs:[
   'El modelo fue realizado por el autor del proyecto.',
   'El proyecto actual reutiliza este material para crear una nueva propuesta visual y jugable en Unity.'
  ]},
  {id:'pitch',title:'Concepto y pitch',paragraphs:[
   'Juego 3D en tercera persona.',
   "La propuesta actual combina un prólogo y secuencias narrativas, un tramo de plataformas 2D con Hogarth y exploración 3D de Rockwell controlando alternativamente a Hogarth y al Gigante."
  ]},
  {id:'publico',title:'Público objetivo',paragraphs:[
   "Aficionados a la película El Gigante de Hierro."
  ]},
  {id:'objetivos',title:'Objetivo del producto',paragraphs:['Crear una demo jugable y visualmente coherente.',
   "El prototipo busca combinar la exploración, la cooperación entre ambos personajes y la recreación estilizada del mundo de la película y del libro.",
   "Proyecto personal y académico para la asignatura de Arte y Diseño Final, correspondiente a cuarto curso del grado.",
   "Experimentar con la inteligencia artificial para agilizar el desarrollo y valorar un posible primer lanzamiento en Steam, sujeto a las autorizaciones pertinentes."
  ]}
 ]},

 {id:'produccion',title:'02 · Producción y técnica',sections:[
  {id:'tecnica',title:'Especificaciones técnicas',bullets:[
   'Unity 6.3 LTS.',
   'C#.',
   'Universal Render Pipeline (URP).',
   'Blender.',
   'Krita.',
   'Git y GitHub.',
   'React, TypeScript y Vite para la web.',
   "PC (Windows), Unity Input System, TextMeshPro. FMOD Studio integrado como plugin; diseño sonoro pendiente."
  ]},
  {id:'arquitectura',title:'Arquitectura del proyecto',paragraphs:['El código se seguirá reorganizando para mantener los sistemas escalables y aplicar estados y patrones de diseño cuando sean necesarios.',
   "El proyecto usa componentes C# separados para movimiento, cámara, interacción, equipamiento, economía, guardado, transición de escenas y presentación de capítulos.",
   "StreetSignals y StreetSense se comunican mediante Observer. CivilianRoutine y MilitaryPatrol utilizan máquinas de estados."
  ]},
  {id:'plan',title:'Planificación del desarrollo',paragraphs:[
   "Estado anterior: La fase actual está centrada en la dirección artística y en documentar el trabajo realizado. El resto del proyecto se ampliará en siguientes fases.",
   "La fase actual amplía el prototipo jugable de Rockwell: actividades secundarias, personajes no jugables, narrativa, ambiente urbano y llegada del jefe final.",
   "La integración y el diseño sonoro mediante FMOD Studio quedan pendientes."
  ]},
  {id:'pipeline',title:'Pipeline y control de versiones',paragraphs:[
   'Blender y Krita se utilizan para crear y editar recursos; Unity para integrarlos y probarlos; GitHub para control de versiones y documentación.',
   "Se utiliza Mixamo para los rigs y animaciones de personajes y Codex como apoyo para integrar y revisar cambios en Unity."
  ]},
  {id:'equipo',title:'Equipo y responsabilidades',paragraphs:['Por definir.']}
 ]},

 {id:'arte',title:'03 · Dirección artística',sections:[
  {id:'vision',title:'Estilo visual y referencias',paragraphs:[
   'La dirección visual combina 3D, cel shading, contornos y recursos gráficos inspirados en el cómic y el pop-art.'
  ]},
  {id:'paleta',title:'Paleta cromática'},
  {id:'materiales',title:'Materiales, texturas y sombreado',paragraphs:[
   'El sombreado actual utiliza Flat Kit: Toon Shading and Water.',
   'Se ha aplicado cel shading y contorno al Gigante y a elementos de prueba de la escena.',
   "Rockwell incorpora materiales estilizados, vegetación otoñal, nieve local y variaciones del cielo y la iluminación según la hora."
  ]},
  {id:'tipografia',title:'Tipografía y rotulación',paragraphs:[
   'Se ha creado una fuente propia basada en la tipografía original de la película para utilizarla en el proyecto.',
   'La fuente ya se utiliza en los títulos de esta web y se seguirá aplicando a los elementos gráficos donde mantenga una buena legibilidad.'
  ]},
  {id:'animacion',title:'Animación y movimiento',paragraphs:["El Gigante dispone de movimiento y vuelo. Las animaciones todavía necesitan trabajo y se seguirán ajustando.",
   "Para el rigging de los personajes civiles de Rockwell se utiliza Adobe Mixamo Auto-Rigger: se prepara el modelo en pose T y se posicionan los marcadores anatómicos antes de generar el esqueleto. La captura documenta esta fase; la integración en Unity se apoya en Codex y herramientas de línea de comandos.",
   "Se ha ampliado el reparto de NPCs de Rockwell, incluidos civiles y personajes de la historia. Adobe Mixamo se utiliza para preparar modelos en pose T, generar el rig y obtener animaciones que se integran en Unity.",
   "El rig de los personajes se reutiliza para locomoción y acciones; las variantes del Gigante comparten la escala y el estilo del modelo."
  ]},
  {id:'vfx',title:'Efectos visuales',paragraphs:['Se han probado rayos oculares y feedback gráfico de cómic dentro del gameplay.',
   'Al destruir un bloque puede aparecer brevemente un gráfico CRASH! con desvanecimiento. Se plantean variantes como BOOM! y efectos de impulso para el vuelo.',
   "Se han añadido cartelas de capítulo, efectos de daño y reconstrucción del Gigante, además de transiciones de escena y efectos ambientales.",
   "Se han integrado nieve, huellas, cambios meteorológicos, nubes y estrellas fugaces como efectos ambientales de prototipo."
  ]}
 ]},

 {id:'personajes',title:'04 · Personajes',sections:[
  {id:'gigante',title:'El Gigante de Hierro',paragraphs:['Modelo 3D propio reutilizado para este proyecto.',
   'El personaje se documenta mediante vistas frontal, lateral, tres cuartos frontal, tres cuartos trasero y trasera.',
   "Dispone de locomoción, vuelo desbloqueable, variantes de armadura y vestuario, interacción con Hogarth, recogida, consumo y lanzamiento de objetos del escenario.",
   "Variantes visuales: aspecto clásico, capa y diseño inspirado en el libro. El equipamiento modular admite brazos, piernas y armadura completa."
  ]},
  {id:'hogarth',title:'Hogarth',paragraphs:[
   'Hogarth está integrado en Unity y se utiliza también para comprobar la diferencia de escala respecto al Gigante.',
   "Hogarth cuenta con carrera, salto, plataformas y persecución en el bosque, interacción con NPCs y objetos, y variantes de vestuario de explorador. Puede trepar o subir al Gigante y cambiar de personaje durante la exploración."
  ]},
  {id:'dean',title:'Dean y NPC',paragraphs:["Dean participa en la chatarrería y en las actividades del lago y del desguace.",
   "El reparto de Rockwell incluye habitantes, visitantes del diner y personajes de la historia como Kent Mansley. Se incorporan animaciones, retratos e interacciones mediante diálogos.",
   "Personajes identificados: Annie Hughes, Dean McCoppin, Kent Mansley, general Rogard, operador de radio, soldados, trabajadores, escolares y vecinos."
  ]},
  {id:'enemigos',title:'Soldados, fauna y dragón',paragraphs:[
   "El prototipo incluye soldados y la respuesta militar de Rockwell, además de fauna costera. El antagonista final es el Space-Bat-Angel-Dragon, basado en el libro original de Ted Hughes."
  ]}
 ]},

 {id:'escenarios',title:'05 · Escenarios',sections:[
  {id:'escenarios-general',title:'Escenario',paragraphs:[
   "Se ha realizado una primera propuesta de escenario para situar al Gigante en la chatarrería de Dean.",
   "Rockwell funciona como escenario 3D explorable que conecta el pueblo, sus exteriores, el lago y la chatarrería de Dean."
  ]},
  {id:'chatarreria',title:'Chatarrería de Dean',paragraphs:[
   "La chatarrería de Dean dispone de acceso mediante interacción. Allí se incorpora Junkyard Spin, un minijuego de pulsaciones rítmicas con un vehículo."
  ]},
  {id:'bosque',title:'Bosque y secuencia de introducción',paragraphs:[
   "El primer capítulo incluye un recorrido de plataformas lateral y una persecución del Gigante. Hogarth puede correr, saltar, usar la linterna y accionar el interruptor de la subestación; al escapar regresa la historia a Rockwell."
  ]},
  {id:'ciudad',title:'Ciudad low-poly',paragraphs:["Existe una escena urbana de prueba utilizada para integrar personajes, edificios, cel shading y destrucción de bloques.",
   "Rockwell se amplía con edificios y comercios de estética low-poly inspirada en los años cincuenta, calles, vías del tren, vegetación, vehículos y población civil.",
   "El ciclo de día y noche modifica la iluminación, el cielo y la atmósfera del pueblo.",
   "Elementos de Rockwell: calle comercial, cine, viviendas, faro, puerto, muelles, bosque, zona nevada, puente ferroviario y subestación. Se ha incorporado un reloj en la fachada del diner."
  ]},
  {id:'niveles',title:'Progresión de niveles',paragraphs:[
   "Ruta narrativa del prototipo: prólogo marítimo, llegada a la casa de Hogarth, bosque y persecución, exploración de Rockwell, actividades secundarias, intervención del ejército y presentación del jefe final."
  ]},
  {id:'sintesis-escena',title:'Composición y documentación del escenario',paragraphs:[
   'Se seguirán incorporando capturas de las escenas conforme avance el trabajo artístico.'
  ]}
 ]},

 {id:'interfaz',title:'06 · Interfaz y navegación',sections:[
  {id:'hud',title:'HUD de juego',paragraphs:[
   'Existe un HUD integrado en Unity con información de personaje, salud, recursos, lock-on y controles de prueba.',
   "El HUD muestra retratos, vida, recursos, brújula y diálogos. Las ruedas de equipamiento y de órdenes Stay/Follow permiten seleccionar acciones y variantes según el personaje."
  ]},
  {id:'menus',title:'Title Screen, menú principal y carga',paragraphs:[
   'Existen pruebas de pantalla de título, menú y carga. Los cómics del proyecto se utilizarán también como recurso visual en las pantallas de carga.',
   "El menú principal es interactivo y tiene diseño de cómic, con ranuras de partida, opciones, controles, álbum fotográfico y galería de cinemáticas. Las pantallas de pausa ofrecen reanudar, opciones, controles, vestuario y regresar a la portada."
  ]},
  {id:'navegacion',title:'Diagrama de navegación',paragraphs:[
   'Title Screen → Menú → Carga → Partida.',
   "Flujo actual: portada de cómic → partida nueva o continuar → prólogo/capítulo guardado. Las transiciones de escena también conectan el taller, el diner y la casa de Hogarth; el menú de pausa permite regresar a la portada."
  ]},
  {id:'accesibilidad',title:'Accesibilidad y localización',paragraphs:['Por definir.']}
 ]},

 {id:'mecanicas',title:'07 · Mecánicas de juego',sections:[
  {id:'papel',title:'Papel del jugador',paragraphs:[
   'El jugador controla al Gigante y a Hogarth.',
   "Hogarth explora a escala humana, supera obstáculos y habla con los habitantes; el Gigante ofrece una perspectiva a gran escala y puede interactuar con el entorno, transportar a Hogarth y utilizar equipamiento."
  ]},
  {id:'controles',title:'Controles',paragraphs:[
   'Existen controles de movimiento y diferentes acciones del Gigante.',
   "En Rockwell: WASD para moverse, E para interactuar, Tab para cambiar personaje, R/LB para la rueda de equipo y órdenes, V/R3 para primera persona, Esc/P para pausa.",
   "Hogarth usa espacio para saltar y Mayús para correr. El Gigante puede recoger y lanzar objetos, y volar después de desbloquear las piernas. El menú incluye la referencia de controles."
  ]},
  {id:'bucle',title:'Ciclo de juego',paragraphs:[
   "Explorar y avanzar en los capítulos, alternar entre Hogarth y el Gigante, recoger tornillos, desbloquear mejoras en el taller de Dean, realizar actividades opcionales y avanzar en el conflicto de Rockwell."
  ]},
  {id:'tornillos',title:'Tornillos y recursos',paragraphs:[
   'Los tornillos funcionan como recurso del proyecto y ya existe un contador integrado en el HUD.',
   'Los bloques destructibles pueden añadir tornillos al romperse.',
   "Se han integrado tornillos recogibles en Rockwell. La historia utiliza un contador específico para activar el evento de reparación de la vía; el saldo del taller se mantiene aparte."
  ]},
  {id:'mejoras',title:'Sistema de mejoras',paragraphs:['Estado anterior: se han preparado variantes visuales del Gigante con diferentes piezas. El sistema jugable de mejoras todavía está por definir.',
   "El taller de Dean permite comprar, equipar o retirar mejoras, variantes de armadura y vestuario, desbloquear el vuelo y reparar al Gigante. Las compras y el equipo se conservan por ranura.",
   "Moneda del taller: tornillos. Opciones: variantes combinables, desbloqueo del láser y vuelo, atuendos y reparación."
  ]},
  {id:'escalada',title:'Escalada sobre el Gigante',paragraphs:[
   'Propuesta inicial. La idea es que Hogarth pueda utilizar el cuerpo del Gigante para alcanzar determinadas zonas.',
   "En el prototipo de Rockwell, Hogarth puede trepar o subir al Gigante y soltarse. El sistema de interacción permite que ambos personajes cooperen durante la exploración."
  ]},
  {id:'tren',title:'Tren y Quick Time Event',paragraphs:[
   "Rockwell contiene vías y un tren en movimiento. La recolección de tornillos activa la reparación de las vías y la secuencia de acusación que desencadena la llegada del ejército. El QTE específico sigue sujeto a revisión."
  ]},
  {id:'reconstruccion',title:'Derrota y reconstrucción',paragraphs:[
   "Se ha implementado un prototipo de pérdida de vida, despiece y recuperación del Gigante: el jugador selecciona las piezas desprendidas, las mueve y las acopla en el punto de reconstrucción para recuperar parte de la vida."
  ]},
  {id:'combate',title:'Combate y jefe de zona',paragraphs:[
   "Estado anterior: Actualmente existen pruebas de ataque mediante rayos oculares. El resto del combate está por desarrollar.",
   "El prototipo incluye ajustes de equipamiento y de cámaras del Gigante.",
   "Se ha incorporado el dragón como jefe final y una cinemática de presentación. El combate final completo aún requiere desarrollo y validación."
  ]}
 ]},

 {id:'sistemas',title:'08 · Sistemas y elementos',sections:[
  {id:'entidades',title:'Entidades y componentes',paragraphs:[
   'Actualmente se trabaja con personajes jugables, objetos destructibles y elementos interactivos básicos.',
   "Personajes controlables, habitantes, soldados, fauna, vehículos, objetos interactivos y destructibles, coleccionables, edificios y zonas de actividad se integran en Rockwell."
  ]},
  {id:'reglas',title:'Reglas del juego',paragraphs:["La progresión depende del capítulo, las interacciones y los recursos. Los minijuegos tienen sus propias instrucciones y resultados; el taller permite desbloquear y equipar mejoras.",
   "El juego se estructura en cinco noches. Cada noche tiene sus propios objetivos y reglas de progreso."
  ]},
  {id:'victoria',title:'Condiciones de victoria y derrota',paragraphs:["Las actividades y secuencias tienen objetivos individuales; todavía no está validada una condición global de victoria para la aventura completa ni el combate final.",
   "Objetivo final previsto: derrotar definitivamente al dragón mediante el enfrentamiento y la mecánica de la cama."
  ]},
  {id:'ia',title:'IA y comportamiento',paragraphs:["Rockwell incorpora población civil, movimiento de residentes y respuesta militar a acciones del Gigante. Los comportamientos y su integración siguen en fase de prototipo.",
   "Rutinas de civiles: recorrer, observar, investigar, avisar, huir y volver. Las patrullas militares reaccionan a incidentes y alertas compartidas."
  ]},
  {id:'expresividad',title:'Expresividad y feedback',paragraphs:[
   'Se están probando animación, efectos, UI y recursos gráficos de cómic como feedback de las acciones.',
   "Los diálogos incorporan retratos, bocadillos y avance por líneas; las animaciones de habitantes y soldados y la reacción de la ciudad refuerzan la narrativa."
  ]},
  {id:'guardado',title:'Guardado y persistencia',paragraphs:["El proyecto cuenta con un sistema de ranuras de partida que conserva el capítulo, el inventario y los recursos. Se continúa revisando su integración.",
   "El álbum y la galería guardan las fotografías y cinemáticas desbloqueadas de forma persistente."
  ]},
  {id:'audio',title:'Audio y música',paragraphs:[
   "Pendiente de desarrollo. Se utilizará FMOD Studio y su integración con Unity para implementar el diseño sonoro, la música, los efectos y el audio espacial.",
   "La presencia del plugin y el proyecto FMOD no equivale a una implementación sonora final ni validada."
  ]},
  {id:'distribucion',title:'Publicación y distribución',paragraphs:[
   "La documentación del proyecto está publicada en GitHub Pages y existe una demo temprana en itch.io. La versión definitiva y sus condiciones de distribución permanecen por definir."
  ]}
 ]},

 {id:'entrega',title:'09 · Arte Final: entrega',sections:[
  {id:'rubrica',title:'Primera muestra de avance · 5 noviembre 2026',paragraphs:[
   'La primera fase reúne el trabajo realizado sobre personaje, escenario, imagen de marketing e interfaz.'
  ]},
  {id:'splash',title:'Splash art',paragraphs:[
   'El cómic es un elemento presente en la película y se utiliza como punto de partida para la identidad gráfica del proyecto.'
  ]},
  {id:'entregables',title:'Índice de archivos y presentación',paragraphs:['Se completará con el material de la entrega.']},
  {id:'decisiones',title:'Decisiones y descartes justificados',paragraphs:[
   'En esta fase se ha priorizado definir y probar la dirección artística antes de ampliar el alcance jugable.'
  ]},
  {id:'evidencias',title:'Evidencias del proceso artístico',paragraphs:[
   'Las capturas y piezas de esta web documentan el trabajo realizado durante el desarrollo.',
   "El GDD documenta solo avances constatados; las capturas adicionales se reservarán hasta que el arte y las mecánicas estén más consolidados."
  ]}
 ]},

 {id:'anexos',title:'10 · Anexos y referencias',sections:[
  {id:'referencias',title:'Referencias principales',bullets:['The Iron Giant.','The Iron Man, Ted Hughes.','Cómic clásico y pop-art.']},
  {id:'glosario',title:'Glosario',table:{
   columns:['Término','Significado'],
   rows:[
    ['GDD','Game Design Document'],
    ['HUD','Head-Up Display'],
    ['Turnaround','Conjunto de vistas utilizado para documentar un personaje'],
    ['Cel shading','Sombreado estilizado con transiciones marcadas entre luces y sombras']
   ]
  }},
  {id:'historial',title:'Historial de decisiones y versiones',table:{
   columns:['Fecha','Cambio'],
   rows:[
    ['29/09/2026','Propuesta inicial'],
    ['01/11/2026','Primera estructura extensa del GDD'],
    ['05/11/2026','Reescritura del GDD como memoria de desarrollo'],
    ['31/12/2026','Devlog: Rockwell, NPCs, Cannonball Lake, Junkyard Spin y Space-Bat-Angel-Dragon; audio FMOD pendiente']
   ]
  }},
  {id:'pendientes',title:'Preguntas abiertas',paragraphs:["Implementación y mezcla de audio mediante FMOD Studio; ajustes y validación de la narrativa, los minijuegos y el combate final.",
   "La presentación definitiva del jefe final, el equilibrio, el pulido de las animaciones, el rendimiento y la validación del ejecutable completo siguen pendientes."
  ]}
 ]}
]

export const palette=[
 ['Carbón','#1E1E1E'],
 ['Gris oscuro','#2F3236'],
 ['Gris UI','#4A4E54'],
 ['Acero','#70767D'],
 ['Blanco roto','#F2F2F0'],
 ['Gris claro','#C9CDD1'],
 ['Naranja pastel','#E79A62'],
 ['Naranja luz','#F2B47C'],
 ['Rojo pastel','#D66A6A'],
 ['Azul energía','#7FA9C7'],
 ['Burdeos cómic','#8F1D2C'],
 ['Rojo tinta','#C92F2A'],
 ['Naranja quemado','#E06A2A'],
 ['Mostaza','#D99B38'],
 ['Crema envejecido','#E6D1A7'],
 ['Beige papel','#B7A58A'],
 ['Azul grisáceo','#596D73'],
 ['Azul petróleo','#31566B'],
 ['Azul noche','#26323A'],
 ['Negro tinta','#201F1D']
]
