# Escalas observadas en Unity

[Muestras de renderizadores](Evidence/V8/Scale.tsv) en unidades de escena, con raíz, nombre, tamaño AABB y escala global. Las repeticiones corresponden a varias ejecuciones. Cylinder_008 medía 4,55 × 3,85 × 2,57 en una pose. La cápsula del Gigante mide 2,88 con escala 1. La de Hogarth mide 2,11 con escala 0,71, aproximadamente 1,50 en el mundo. No confundir cápsula con altura visual.

Antes de V8, el bosque ajustaba la altura visual a 6,4. La figura de la costa se normaliza a 18 sobre los límites de la malla en reposo, con casco del barco de 2,6 × 1,45 × 5,6. La linterna está a 4,95 sobre el mar. Estas escalas cinematográficas son provisionales. Queda medir la palma, vehículos completos, armadura, edificios y variantes en una escena de referencia antes de cambiar controladores, cámaras y colisiones.


## Actualización de la persecución

El dato de 6,4 corresponde al estado inicial del bosque. La altura anterior de ForestChapter era 26 frente a 1,65 de Hogarth.

## Rockwell y formas del Gigante

GiantAppearance comparte la altura de referencia de 19,5 m y el material IronGiantCartoon entre los modelos normales y de armadura. La costa y el bosque leen el mismo perfil. El visor de Dean mantiene su encuadre propio. La altura del controlador no mide la silueta de cada pose.

El terreno Valley ocupa 625 × 795 m frente a los 500 × 530 anteriores. El origen urbano está a (494, 30, 397.5) de la esquina del terreno. En la vista con +X arriba y +Z a la izquierda, la central está al suroeste visual, en (−386, 13.7, 301) respecto al pueblo. La plataforma tiene cota 9. El acceso del lago termina en (−22, 4, 142) antes de la arboleda. La ruta de la central sale por Street84. El terreno anterior sigue en RockwellWest.

La animación CannonShot dura 152 fotogramas a 60 fps. El evento visual de plasma sigue el tiempo normalizado del clip y se libera al cruzar 58/152. La prueba de movimiento está en Evidence/Forms/Motion.txt.

El perfil pasó de 26 a 19,5 m (reducción del 25 %). La bola de plasma se alinea con la pieza Cylinder.006 de la mano izquierda. La animación sigue siendo CannonShot.fbx. La trayectoria conserva el eje de salida al liberarse la bola.

ValleyLinks completa el trazado con las tres calles principales, la conexión sur, la subida a la nieve y el acceso a la playa frente al faro. El faro permanece mar adentro. Los tramos comparten los materiales Valley asphalt y Gravel shoulders de la carretera de Dean.
