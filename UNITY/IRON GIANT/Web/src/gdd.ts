import { chapters as sourceChapters, palette, type Chapter, type Section } from './gddPrevious'
export type {Chapter, Section} from './gddPrevious'
export {palette}

const source = sourceChapters.flatMap(ch => ch.sections)

function original(id:string, key:string, title:string):Section {
  const found = source.find(s=>s.id===id)
  if (!found) throw new Error('Missing source section: '+id)
  return {...found,id:key,title}
}

function pending(id:string,title:string,body='Por definir.'):Section {
  return {id,title,paragraphs:[body]}
}

export const chapters:Chapter[] = [
 {id:"grid-0",title:"Sobre el juego",sections:[original("pitch","sobre-juego","Sobre el juego")]},
 {id:"grid-1",title:"Documento de diseño del juego",sections:[
  original("sobre","sobre","Introducción / Sobre este documento"),
  original("origen","origen","Origen del proyecto y reinterpretación"),
  original("pitch","grid-tactics","The Iron Giant — Descripción general"),
  original("publico","publico","Público objetivo"),
  original("objetivos","objetivo-producto","Objetivo del producto"),
  {
    "id": "estado-actual",
    "title": "Estado actual del prototipo",
    "status": "Prototipo",
    "bullets": [
      "Motor: Unity 6.3 LTS, URP e Input System.",
      "Menú de cómic, pantalla de título, carga y pausa.",
      "Prólogo marítimo del falso faro, casa de Hogarth y encuentro en el bosque.",
      "Capítulo de plataformas y persecución lateral en 2D; Rockwell explorable en 3D.",
      "Dos personajes jugables: Hogarth y el Gigante.",
      "Movimiento, salto, carrera, vuelo, cooperación y cambio de personaje.",
      "Cámara orbital y primera persona; rueda de equipamiento y órdenes al compañero.",
      "Entorno reactivo: vehículos y árboles interactivos, elementos destructibles.",
      "Vida, daño, despiece y reconstrucción del Gigante.",
      "Variantes del Gigante y Hogarth; equipamiento modular y taller de Dean.",
      "Tornillos, compras, reparación y persistencia por ranura.",
      "NPCs, diálogos, retratos, rigging y animaciones con Mixamo.",
      "Rockwell: calles, edificios, puerto, ferrocarril, diner, casa de Hogarth, lago y chatarrería.",
      "Ciclo de día y noche, nieve, vegetación, tráfico y fauna.",
      "Eventos narrativos: reparación de las vías, acusación de Mansley y aparición del ejército.",
      "Dos minijuegos: Cannonball Lake y Junkyard Spin.",
      "Space-Bat-Angel-Dragon: modelo y cinemática de presentación; jefe final en desarrollo.",
      "Álbum de fotografías y galería de cinemáticas desbloqueables.",
      "Audio: integración final con FMOD Studio pendiente."
    ]
  },
  {"id": "mvp", "title": "MVP - Producto mínimo viable", "status": "Prototipo", "paragraphs": ["Prototipo actual: menú, prólogo, capítulo de bosque, Rockwell explorable, dos personajes jugables, taller, actividades y secuencias narrativas. El cierre y la validación del MVP siguen pendientes."]},
  pending("mmp","MMP — Producto mínimo comercializable"),
  pending("map","MAP — Producto mínimo asombroso"),
  original("tecnica","tecnica","Especificaciones técnicas"),
  original("arquitectura","arquitectura","Arquitectura y patrones de diseño"),
  original("plan","plan","Planificación del desarrollo"),
  original("pipeline","pipeline","Pipeline de arte y control de versiones"),
  original("vision","arte","Arte / Estilo visual"),
  original("paleta","paleta","Paleta de colores"),
  original("materiales","materiales","Materiales y sombreado"),
  original("tipografia","tipografia","Tipografía"),
  original("animacion","animacion","Animación"),
    original("vfx","vfx","Efectos visuales"),
  original("hud","interfaces","Interfaces"),
  {id:"archivo-cinematico",title:"Álbum y galería de cinemáticas",status:"Prototipo",paragraphs:["El álbum permite revelar y ampliar fotografías desbloqueadas durante la historia. La galería permite volver a reproducir secuencias ya disponibles."]},
  original("menus","menus","Interfaces — Pantalla de título y carga"),
  original("vision","esteticas","Estéticas y contexto de juego"),
  original("papel","papel","Papel del usuario"),
  original("navegacion","navegacion","Diagrama de navegación de usuario"),
 ]},
 {id:"grid-2",title:"Mecánicas",sections:[
  original("controles","controles","Controles"),
  original("bucle","bucle","Ciclo de juego"),
  pending("movimiento-resistencia","Movimiento por resistencia","No trabajado."),
  original("controles","orientacion","Orientación de unidad"),
  original("tornillos","tornillos","Recolección de tornillos"),
  original("mejoras","mejoras","Mejoras"),
  original("escalada","escalada","Escalada de Hogarth"),
  original("tren","tren","Tren y evento rápido"),
  {id:"minijuegos",title:"Minijuegos de Rockwell",status:"Prototipo",paragraphs:["Cannonball Lake: actividad junto al lago; el jugador pulsa espacio repetidamente durante cuatro segundos para ganar potencia antes del salto.","Junkyard Spin: actividad en la chatarrería de Dean; se pulsan A, S, D y F cuando las letras alcanzan la zona dorada. La precisión y los aciertos determinan la puntuación."]},
  original("reconstruccion","reconstruccion","Desmontaje y reconstrucción"),
 ]},
 {id:"grid-3",title:"Elementos de juego",sections:[
  original("entidades","elementos","Elementos de juego y sus relaciones"),
  {"id": "partida", "title": "Partida", "status": "Prototipo", "paragraphs": ["Las ranuras conservan capítulo, tiempo de partida, saldo, equipamiento y vestuario. Se puede iniciar o continuar desde el menú de cómic."]},
  original("niveles","nivel","Nivel"),
  pending("equipo","Equipo"),
  original("papel","jugador","Jugador"),
  original("entidades","entidad","Entidad"),
  {"id": "unidad", "title": "Unidad / personaje", "status": "Prototipo", "paragraphs": ["Gigante y Hogarth son controlables; habitantes y soldados actúan como NPCs y el dragón es el jefe final en desarrollo."]},
  {"id": "propiedad", "title": "Propiedad / objeto interactivo", "status": "Prototipo", "paragraphs": ["Vehículos, árboles, tornillos y otros objetos pueden ser interactivos según el personaje y el contexto."]},
  {id:"periodicos",title:"Atrezzo narrativo - Periódicos",status:"Prototipo",paragraphs:["Dos ediciones de prensa de los años cincuenta: una sobre el accidente ferroviario y otra que anticipa la llegada del dragón. Se utilizan como atrezo en las escenas de Rockwell. Diseños sujetos a cambios."]},
  original("escenarios-general","mapa","Escenario"),
  pending("tile","Tile / módulo de entorno","No trabajado."),
  original("gigante","gigante","Personaje — El Gigante de Hierro"),
  original("hogarth","hogarth","Personaje — Hogarth"),
  original("dean","dean-npcs","Personajes - Dean y NPCs de Rockwell"),
  original("enemigos","enemigos","Soldados, fauna y antagonistas"),
  {id:"dragon",title:"Jefe final - Space-Bat-Angel-Dragon",status:"Prototipo",paragraphs:["Criatura del libro original The Iron Man de Ted Hughes reinterpretada como jefe final. La llegada se anticipa mediante el periódico de Rockwell y se presenta en la quinta noche.","Durante la cinemática se muestra inicialmente plegado, como una silueta negra suspendida ante el sol. El modelo y la presentación están incorporados; el enfrentamiento final sigue en desarrollo."]},
  {id:"lago",title:"Escenario - Lago de Rockwell",status:"Prototipo",paragraphs:["Zona exterior de Rockwell que alberga Cannonball Lake, una actividad secundaria de salto al agua."]},
  {id:"costa",title:"Escenario - Costa de Rockwell",status:"Prototipo",paragraphs:["Bahía con faro, muelles y embarcaciones. Es el escenario del prólogo marítimo y se integra con Rockwell."]},
  {id:"interiores",title:"Escenarios - Interiores",status:"Prototipo",paragraphs:["Se han incorporado la casa de Hogarth y Annie’s Diner como escenas interiores accesibles desde Rockwell."]},
  original("chatarreria","chatarreria","Escenario — Chatarrería de Dean"),
  original("bosque","bosque","Escenario — Bosque"),
  original("ciudad","ciudad","Escenario — Ciudad low-poly"),
 ]},
 {id:"grid-4",title:"Reglas de juego",sections:[
  original("reglas","reglas","Reglas de juego"),
  original("victoria","victoria","Condición de victoria"),
  original("combate","combate","Combate y jefe de zona"),
  original("ia","ia","IA de juego"),
  original("expresividad","expresividad","Expresividad de entidad"),
  original("guardado","guardado","Guardado y persistencia"),
  original("audio","audio","Audio y música"),
  original("distribucion","distribucion","Monetización y distribución"),
 ]},
 {id:"grid-5",title:"Recursos del documento",sections:[
  original("referencias","referencias","Referencias y recursos del documento"),
  original("glosario","glosario","Glosario"),
  original("historial","historial","Versionado del GDD"),
  original("pendientes","pendientes","Preguntas abiertas"),
 ]},
 {id:"grid-6",title:"Niveles de juego",sections:[
  original("niveles","niveles","Introducción / Niveles de juego"),
  {
    "id": "cinco-noches",
    "title": "Estructura narrativa - Cinco noches",
    "status": "Definido",
    "paragraphs": [
      "El juego se divide en cinco noches, señalizadas mediante cartelas inspiradas en el cómic."
    ],
    "table": {
      "columns": [
        "Noche",
        "Título",
        "Contenido"
      ],
      "rows": [
        [
          "1",
          "The Ship",
          "Prólogo marítimo del falso faro."
        ],
        [
          "2",
          "In the Pines",
          "Hogarth, el bosque y el encuentro con el Gigante."
        ],
        [
          "3",
          "Rockwell",
          "Exploración del pueblo y actividades secundarias."
        ],
        [
          "4",
          "Mansley & the Army",
          "Acusación de Mansley y aparición del ejército."
        ],
        [
          "5",
          "The Last Stand",
          "Llegada del dragón y enfrentamiento final en desarrollo."
        ]
      ]
    }
  },
  {"id": "set1", "title": "Estructura general de los niveles", "status": "Prototipo", "paragraphs": ["Rockwell y su costa, bosque lateral, casa de Hogarth, diner, chatarrería de Dean y lago. La escena DragonFinale está incorporada en la configuración de compilación; su combate final sigue en desarrollo."]},

  {"id": "nivel-1-1", "title": "Noche 1 - THE SHIP", "status": "Prototipo", "paragraphs": ["Primer contacto con el juego. El jugador controla al marinero Earl Stutz y navega en medio de una tormenta hasta chocar contra el Gigante de Hierro, al que confunde con un faro."]},
  pending("anotaciones-1-1","Anotaciones de la noche 1",""),

  {"id": "nivel-1-2", "title": "Noche 2 - IN THE PINES", "status": "Prototipo", "paragraphs": ["Nivel de plataformas 2D en el bosque. Hogarth rescata al Gigante, pero acaba huyendo de él cuando se convierte en una amenaza. El contraste presenta la fuerza del personaje y la incertidumbre de su comportamiento."]},
  pending("anotaciones-1-2","Anotaciones de la noche 2",""),

  {"id": "nivel-1-3", "title": "Noche 3 - ROCKWELL", "status": "Prototipo", "paragraphs": ["Mundo abierto de Rockwell. El jugador alterna entre Hogarth y el Gigante, explora el pueblo y reúne tornillos, el coleccionable principal y moneda de cambio.", "Los tornillos sirven también para avanzar en la historia. Desde Rockwell se accede a los minijuegos Cannonball Lake y Junkyard Spin y al taller de Dean."]},
  pending("anotaciones-1-3","Anotaciones de la noche 3",""),
  {"id": "nivel-1-4", "title": "Noche 4 - MANSLEY & THE ARMY", "status": "Prototipo", "paragraphs": ["Conflicto a dos bandos entre el ejército y el Gigante. Los militares lo consideran una amenaza: después de reparar las vías del tren, lo acusan de haber provocado los daños.", "Cinemática prevista: una acción de Mansley o los militares contra Hogarth provoca que el Gigante pierda el control y entre en modo combate."]},
  {"id": "nivel-1-5", "title": "Noche 5 - THE LAST STAND", "status": "En estudio", "paragraphs": ["El Space-Bat-Angel-Dragon llega a Rockwell. El pueblo pide al Gigante que lo proteja.", "Se plantea un enfrentamiento a tres bandos: ejército, Gigante y dragón. La mecánica de la cama será parte de la resolución definitiva contra el dragón. El combate y su desenlace siguen pendientes de desarrollo."]},
 ]},
 {id:"grid-7",title:"Diseño Visual y Arte Final — Entrega",sections:[
  original("rubrica","rubrica","Primera muestra de avance · 5 noviembre 2026"),
  original("splash","splash","Splash art"),
  original("entregables","entregables","Índice de archivos y presentación"),
  original("decisiones","decisiones","Decisiones y descartes justificados"),
  original("evidencias","evidencias","Evidencias del proceso artístico"),
 ]},
]