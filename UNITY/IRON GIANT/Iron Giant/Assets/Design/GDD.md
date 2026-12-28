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


## Rockwell y sus vecinos

- El capitán lleva el timón durante la tormenta. Tras el choque, mira al Gigante desde el agua.
- La bahía tiene un faro en el acantilado, tres muelles y seis barcos de pesca.
- Los vecinos recorren distintas zonas. Si están libres, Hogarth puede hablar con ellos con **E**. La conversación muestra el retrato y un bocadillo blanco.
- En la cabina de teléfono, **E** sirve para entrar y salir. Los tornillos se indican a corta distancia.
- El Gigante repara las vías con las mejoras que lleva puestas. El mecánico lo señala y llega el ejército.

## Arte de personajes

### Kent Mansley

![Kent Mansley en pose T desde varios ángulos](../../Design/References/Turnarounds/Kent.png)

### Dean McCoppin

![Dean McCoppin en pose T desde varios ángulos](../../Design/References/Turnarounds/Dean.png)

### Annie Hughes

![Annie Hughes en pose T desde varios ángulos](../../Design/References/Turnarounds/Annie.png)

### General Rogard

![General Rogard en pose T](../../Design/References/Turnarounds/Rogard.png)

### Operador de radio

![Operador de radio en pose T](../../Design/References/Turnarounds/RadioOperator.png)

[Personajes seleccionados y disponibles](../../Design/References/Rockwell-Casting.html)

### Trabajadores de Rockwell

![Trabajador con tirantes y trabajador con bigote, vistas y expresiones](../../Design/References/Turnarounds/Workers.png)

### Vecinos, escolares y personal militar

![Habitantes de Rockwell, soldado y figurantes](../../Design/References/Turnarounds/RockwellCitizens.png)

### Población de fondo

Variar las siluetas, la ropa y los complementos a partir de modelos compartidos.

![Multitud en pose T, perfiles y variantes](../../Design/References/Turnarounds/Crowd.png)

## Retratos para los diálogos

| Hogarth | Gigante de Hierro | Gigante del libro |
| :---: | :---: | :---: |
| ![Hogarth](../Resources\HUD\Portraits/Hogarth.png) | ![Gigante de Hierro](../Resources\HUD\Portraits/IronGiant.png) | ![Gigante del libro](../Resources\HUD\Portraits/BookGiant.png) |

| Annie | Dean | Kent |
| :---: | :---: | :---: |
| ![Annie](../Resources\HUD\Portraits/Annie.png) | ![Dean](../Resources\HUD\Portraits/Dean.png) | ![Kent](../Resources\HUD\Portraits/Kent.png) |

| General Rogard | Operador de radio | Soldado |
| :---: | :---: | :---: |
| ![General Rogard](../Resources\HUD\Portraits/Rogard.png) | ![Operador de radio](../Resources\HUD\Portraits/RadioOperator.png) | ![Soldado](../Resources\HUD\Portraits/Soldier.png) |

| Niña | Vecino de granate | Dependiente |
| :---: | :---: | :---: |
| ![Niña](../Resources\HUD\Portraits/Blonde.png) | ![Vecino de granate](../Resources\HUD\Portraits/Burgundy.png) | ![Dependiente](../Resources\HUD\Portraits/Clerk.png) |

| Detective | Vecino con gafas | Leñador |
| :---: | :---: | :---: |
| ![Detective](../Resources\HUD\Portraits/Detective.png) | ![Vecino con gafas](../Resources\HUD\Portraits/Glasses.png) | ![Leñador](../Resources\HUD\Portraits/Lumberjack.png) |

| Mecánico | Trabajador con bigote | Policía |
| :---: | :---: | :---: |
| ![Mecánico](../Resources\HUD\Portraits/Mechanic.png) | ![Trabajador con bigote](../Resources\HUD\Portraits/Mustache.png) | ![Policía](../Resources\HUD\Portraits/Officer.png) |

| Impermeable | Gorra roja | Periodista |
| :---: | :---: | :---: |
| ![Impermeable](../Resources\HUD\Portraits/Raincoat.png) | ![Gorra roja](../Resources\HUD\Portraits/RedHat.png) | ![Periodista](../Resources\HUD\Portraits/Reporter.png) |

| Escolar | Trabajador con tirantes | Profesora |
| :---: | :---: | :---: |
| ![Escolar](../Resources\HUD\Portraits/Schoolboy.png) | ![Trabajador con tirantes](../Resources\HUD\Portraits/Suspenders.png) | ![Profesora](../Resources\HUD\Portraits/Teacher.png) |

| Adolescente | Veterano | Camarera |
| :---: | :---: | :---: |
| ![Adolescente](../Resources\HUD\Portraits/Teen.png) | ![Veterano](../Resources\HUD\Portraits/Veteran.png) | ![Camarera](../Resources\HUD\Portraits/Waitress.png) |

## Variantes de Hogarth

| Hogarth | Explorador | Linterna | Rifle de juguete |
| :---: | :---: | :---: | :---: |
| ![Hogarth](../Art\CharacterSheets\Variants/Hogarth.png) | ![Explorador](../Art\CharacterSheets\Variants/Explorer.png) | ![Linterna](../Art\CharacterSheets\Variants/Lantern.png) | ![Rifle de juguete](../Art\CharacterSheets\Variants/ToyRifle.png) |

## Variantes del Gigante

| Gigante | Capa | Gigante del libro |
| :---: | :---: | :---: |
| ![Gigante](../Art\CharacterSheets\Variants/Giant.png) | ![Capa](../Art\CharacterSheets\Variants/Cape.png) | ![Gigante del libro](../Art\CharacterSheets\Variants/BookGiant.png) |

| Brazo izquierdo | Brazo derecho | Ambos brazos |
| :---: | :---: | :---: |
| ![Brazo izquierdo](../Art\CharacterSheets\Variants/LeftArm.png) | ![Brazo derecho](../Art\CharacterSheets\Variants/RightArm.png) | ![Ambos brazos](../Art\CharacterSheets\Variants/BothArms.png) |

| Piernas | Brazo izquierdo y piernas | Brazo derecho y piernas |
| :---: | :---: | :---: |
| ![Piernas](../Art\CharacterSheets\Variants/Legs.png) | ![Brazo izquierdo y piernas](../Art\CharacterSheets\Variants/LeftArmLegs.png) | ![Brazo derecho y piernas](../Art\CharacterSheets\Variants/RightArmLegs.png) |

| Armadura completa |
| :---: |
| ![Armadura completa](../Art\CharacterSheets\Variants/FullArmor.png) |

## Arte de vehículos militares

### Jeep con torreta

![Jeep militar, vistas de la carrocería, montaje de la torreta y paleta](../../Design/References/Turnarounds/MilitaryJeep.png)
