# Enemigos y amenazas

## Jefe principal del primer prototipo

### Dragón

Funciones:

- Caminar.
- Volar.
- Morder.
- Golpear con alas o cola.
- Lanzar aliento de fuego.
- Derribar edificios.
- Agarrarse a estructuras.
- Reaccionar al ejército y al jugador.

## Ejército

- Soldados.
- Jeeps.
- Tanques.
- Helicópteros.
- Cazas.
- Artillería.

El ejército puede atacar al dragón, al Gigante o a ambos según el contexto narrativo.

## Futuras criaturas

- Robot gigante enemigo.
- Monstruo marino.
- Insecto colosal.
- Ser de piedra.
- Platillo alienígena.
- Máquina militar experimental.


## V6 · Comportamiento de Personajes

El reparto de Rockwell incluye tres civiles y dos patrullas. StreetPopulation configura las personalidades. StreetSense recibe avisos por StreetSignals.Raised, conserva el último punto conocido y limita el muestreo de visión. StreetMotor comprueba obstáculos en carriles. No hay navegación general por NavMesh.

| Agente | Percepciones Push | Percepciones Pull | Acciones |
| --- | --- | --- | --- |
| CivilianRoutine | Daño, explosión, derrumbe, disparo, modo bélico, testigo | Vista de 155°, distancia al Gigante, obstáculo y llegada | Visitar, observar, investigar, avisar, huir, refugiarse y regresar |
| MilitaryPatrol | Daño, incidente y alerta compartida | Vista de 125°, alcance, bloqueo, distancia al último contacto, daño y espera | Investigar, informar, perseguir, reposicionarse, combatir o retirarse |

Los valores de referencia de StreetSense son 22 unidades de visión, 26 de audición y 7 segundos de memoria. El muestreo visual se escalona cada 0,25 o 0,19 segundos. Un rumor no sustituye al contacto directo. La personalidad curiosa permite investigar durante 3 segundos sin acercarse a menos de 5 unidades.

    Civil: Visit → Browse → Observe → Investigate → Return → Visit
           peligro → Alert → Flee → Shelter → Return
    Patrulla: Patrol → Suspicious → Investigate → Alert → Pursue
              Pursue ↔ Reposition ↔ Engage → Retreat
              baja → Disabled

La patrulla pondera distancia, bloqueo y daño. La FSM elige el estado y la utilidad selecciona la maniobra. No se ha añadido un árbol de comportamiento. Los Gizmos de selección se activan con debugView. ComicThought usa una bombilla para la curiosidad y señales temporales para las demás reacciones. Evidencias en [Play.log](Evidence/V6/Play.log) y capturas 09 y 10.
