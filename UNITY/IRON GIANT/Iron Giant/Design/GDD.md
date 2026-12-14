# El Gigante de Hierro — GDD inicial

## Concepto

Juego de acción 3D en tercera persona inspirado en los combates de monstruos gigantes de *War of the Monsters*. El jugador controla al Gigante de Hierro en una ciudad estilizada y viva, enfrentándose a criaturas gigantes —comenzando por un dragón— mientras civiles, tráfico, ejército y servicios de emergencia reaccionan al combate.

## Pilares

1. **Sentirse enorme**  
   La escala debe notarse mediante edificios, vehículos, civiles, cámara, sonido y destrucción.

2. **Combate arcade legible**  
   Golpes simples, contundentes y fáciles de entender: ataque ligero, fuerte, agarre, lanzamiento, salto, esquiva y ataque especial.

3. **Ciudad reactiva**  
   Civiles huyendo, coches frenando o chocando, helicópteros, ejército, sirenas, humo, incendios y daños visibles.

4. **Estética cartoon coherente**  
   Formas claras, colores controlados, materiales sencillos y efectos estilizados. Evitar mezclar assets hiperrealistas con modelos low-poly o cartoon incompatibles.

## Bucle principal

Explorar la ciudad → aparece una amenaza → combatir → proteger o destruir zonas → reaccionan civiles y ejército → derrotar al enemigo → resultado y puntuación.

## Alcance del primer vertical slice

- Menú principal funcional.
- Gigante controlable.
- Idle, caminar, correr, salto y dos ataques.
- Cámara en tercera persona.
- Una zona pequeña de ciudad.
- Un dragón provisional.
- Civiles básicos que huyen.
- Un vehículo y un helicóptero.
- Un edificio o prop destruible.
- Vida del jugador y del jefe.
- Pantalla de victoria o derrota.

## Plataforma inicial

PC — Windows.

## Motor

Unity 6.3 LTS con URP.

## Estado

Preproducción / prototipo temprano.


## V8 · Apertura y continuidad

[Costa](CinematicPrologue.md) → [Bosque](ForestEncounter.md) → Rockwell libre. Una sola escena 3D sirve para las dos visitas. El primer objeto luminoso es el propio Gigante. La cámara del bosque se queda con Hogarth y los pies del Gigante. El menú conserva los ajustes y añade [fotos](PhotoCollectibles.md) y [repeticiones](CinematicGallery.md).
