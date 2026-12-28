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


## Rockwell y sus vecinos

- El capitán lleva el timón durante la tormenta. Tras el choque, mira al Gigante desde el agua.
- La bahía tiene un faro en el acantilado, tres muelles y seis barcos de pesca.
- Los vecinos recorren distintas zonas. Si están libres, Hogarth puede hablar con ellos con **E**. La conversación muestra el retrato y un bocadillo blanco.
- En la cabina de teléfono, **E** sirve para entrar y salir. Los tornillos se indican a corta distancia.
- El Gigante repara las vías con las mejoras que lleva puestas. El mecánico lo señala y llega el ejército.

## Arte de personajes

### Kent Mansley

![Kent Mansley en pose T desde varios ángulos](References/Turnarounds/Kent.png)

### Dean McCoppin

![Dean McCoppin en pose T desde varios ángulos](References/Turnarounds/Dean.png)

### Annie Hughes

![Annie Hughes en pose T desde varios ángulos](References/Turnarounds/Annie.png)

### General Rogard

![General Rogard en pose T](References/Turnarounds/Rogard.png)

### Operador de radio

![Operador de radio en pose T](References/Turnarounds/RadioOperator.png)

[Personajes seleccionados y disponibles](References/Rockwell-Casting.html)

### Trabajadores de Rockwell

![Trabajador con tirantes y trabajador con bigote, vistas y expresiones](References/Turnarounds/Workers.png)

### Vecinos, escolares y personal militar

![Habitantes de Rockwell, soldado y figurantes](References/Turnarounds/RockwellCitizens.png)

### Población de fondo

Variar las siluetas, la ropa y los complementos a partir de modelos compartidos.

![Multitud en pose T, perfiles y variantes](References/Turnarounds/Crowd.png)

## Retratos para los diálogos

| Hogarth | Gigante de Hierro | Gigante del libro |
| :---: | :---: | :---: |
| ![Hogarth](../Assets/Resources\HUD\Portraits/Hogarth.png) | ![Gigante de Hierro](../Assets/Resources\HUD\Portraits/IronGiant.png) | ![Gigante del libro](../Assets/Resources\HUD\Portraits/BookGiant.png) |

| Annie | Dean | Kent |
| :---: | :---: | :---: |
| ![Annie](../Assets/Resources\HUD\Portraits/Annie.png) | ![Dean](../Assets/Resources\HUD\Portraits/Dean.png) | ![Kent](../Assets/Resources\HUD\Portraits/Kent.png) |

| General Rogard | Operador de radio | Soldado |
| :---: | :---: | :---: |
| ![General Rogard](../Assets/Resources\HUD\Portraits/Rogard.png) | ![Operador de radio](../Assets/Resources\HUD\Portraits/RadioOperator.png) | ![Soldado](../Assets/Resources\HUD\Portraits/Soldier.png) |

| Niña | Vecino de granate | Dependiente |
| :---: | :---: | :---: |
| ![Niña](../Assets/Resources\HUD\Portraits/Blonde.png) | ![Vecino de granate](../Assets/Resources\HUD\Portraits/Burgundy.png) | ![Dependiente](../Assets/Resources\HUD\Portraits/Clerk.png) |

| Detective | Vecino con gafas | Leñador |
| :---: | :---: | :---: |
| ![Detective](../Assets/Resources\HUD\Portraits/Detective.png) | ![Vecino con gafas](../Assets/Resources\HUD\Portraits/Glasses.png) | ![Leñador](../Assets/Resources\HUD\Portraits/Lumberjack.png) |

| Mecánico | Trabajador con bigote | Policía |
| :---: | :---: | :---: |
| ![Mecánico](../Assets/Resources\HUD\Portraits/Mechanic.png) | ![Trabajador con bigote](../Assets/Resources\HUD\Portraits/Mustache.png) | ![Policía](../Assets/Resources\HUD\Portraits/Officer.png) |

| Impermeable | Gorra roja | Periodista |
| :---: | :---: | :---: |
| ![Impermeable](../Assets/Resources\HUD\Portraits/Raincoat.png) | ![Gorra roja](../Assets/Resources\HUD\Portraits/RedHat.png) | ![Periodista](../Assets/Resources\HUD\Portraits/Reporter.png) |

| Escolar | Trabajador con tirantes | Profesora |
| :---: | :---: | :---: |
| ![Escolar](../Assets/Resources\HUD\Portraits/Schoolboy.png) | ![Trabajador con tirantes](../Assets/Resources\HUD\Portraits/Suspenders.png) | ![Profesora](../Assets/Resources\HUD\Portraits/Teacher.png) |

| Adolescente | Veterano | Camarera |
| :---: | :---: | :---: |
| ![Adolescente](../Assets/Resources\HUD\Portraits/Teen.png) | ![Veterano](../Assets/Resources\HUD\Portraits/Veteran.png) | ![Camarera](../Assets/Resources\HUD\Portraits/Waitress.png) |

## Variantes de Hogarth

| Hogarth | Explorador | Linterna | Rifle de juguete |
| :---: | :---: | :---: | :---: |
| ![Hogarth](../Assets/Art\CharacterSheets\Variants/Hogarth.png) | ![Explorador](../Assets/Art\CharacterSheets\Variants/Explorer.png) | ![Linterna](../Assets/Art\CharacterSheets\Variants/Lantern.png) | ![Rifle de juguete](../Assets/Art\CharacterSheets\Variants/ToyRifle.png) |

## Variantes del Gigante

| Gigante | Capa | Gigante del libro |
| :---: | :---: | :---: |
| ![Gigante](../Assets/Art\CharacterSheets\Variants/Giant.png) | ![Capa](../Assets/Art\CharacterSheets\Variants/Cape.png) | ![Gigante del libro](../Assets/Art\CharacterSheets\Variants/BookGiant.png) |

| Brazo izquierdo | Brazo derecho | Ambos brazos |
| :---: | :---: | :---: |
| ![Brazo izquierdo](../Assets/Art\CharacterSheets\Variants/LeftArm.png) | ![Brazo derecho](../Assets/Art\CharacterSheets\Variants/RightArm.png) | ![Ambos brazos](../Assets/Art\CharacterSheets\Variants/BothArms.png) |

| Piernas | Brazo izquierdo y piernas | Brazo derecho y piernas |
| :---: | :---: | :---: |
| ![Piernas](../Assets/Art\CharacterSheets\Variants/Legs.png) | ![Brazo izquierdo y piernas](../Assets/Art\CharacterSheets\Variants/LeftArmLegs.png) | ![Brazo derecho y piernas](../Assets/Art\CharacterSheets\Variants/RightArmLegs.png) |

| Armadura completa |
| :---: |
| ![Armadura completa](../Assets/Art\CharacterSheets\Variants/FullArmor.png) |

## Arte de vehículos militares

### Jeep con torreta

![Jeep militar, vistas de la carrocería, montaje de la torreta y paleta](References/Turnarounds/MilitaryJeep.png)
