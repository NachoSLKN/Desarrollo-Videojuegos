# Bosque · escala y pisadas

ForestChapter conserva el límite de 60, el disparador x=54 y la salida x=3. La versión actual prima el encuadre a altura de Hogarth. La cara queda fuera de campo. Se guarda giantRun para compatibilidad. La referencia nueva giantWalk apunta al clip cíclico de Standard Walk.fbx utilizado por IronGiant.controller. El personaje se normaliza a 26 unidades según los límites visuales. La velocidad se calibra a partir de la separación de las puntas de los pies y la longitud del clip.

En FootstepFeedback la diferencia de altura cambia el pie de apoyo con histéresis. Una oscilación amortiguada dura 0,46 segundos, con amplitud máxima configurable de 0,17 unidades. FrameCamera restaura la base cada fotograma. La captura usa la distancia al cuerpo tras descartar una prueba con la punta adelantada que terminaba la persecución demasiado pronto. Al escapar aparece «TIEMPO DESPUÉS...» antes de regresar a Rockwell. No hay un nuevo controlador de enemigos.
