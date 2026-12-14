# Procedencia de Shader Graph

Se localizaron Water, Snow y Moss en UnityShaderGraphCreateProceduralShaders&DynamicFX/Assets/Shaders. Se copiaron a Assets/CourseV8 junto con cuatro subgrafos y Snow Deformation Render Texture, conservando sus metadatos tras comprobar colisiones. El Editor importó las tres gráficas URP. El encuentro utiliza Water sobre Atlantic water. La central y el terreno de la ciudad conservan sus posiciones.


## Prueba del norte de Rockwell

RockwellCoastalScenery.BuildNorthRidge genera una franja de relieve superpuesta alrededor de (-141, 186) respecto al pueblo. Sigue FloorHeight y reutiliza la colisión del terreno. Los pinos se agrupan en una malla. Los materiales Resources/RockwellSnow y Resources/RockwellMoss apuntan a los grafos originales copiados. El musgo se restringe a piedras del lago. Los objetos son decorativos. Verificar bordes y penetraciones desde la superficie antes de cerrar arte.
