
using System;
using UnityEngine;

[CreateAssetMenu(fileName = "NuevaTarea", menuName = "NASCOR VR/Tarea")]
public class TareaSO : ScriptableObject
{
    [Header("Datos de la tarea")]
    public int idTarea;

    [TextArea(2, 5)]
    public string descripcion;

    [Header("Estado")]
    public bool estaCompletada;

    // Evento que notifica a los componentes suscritos.
    public event Action<TareaSO> OnTareaCompletada;

    private void OnEnable()
    {
        estaCompletada = false;
    }

    public void CompletarTarea()
    {
        if (estaCompletada)
            return;

        estaCompletada = true;

        Debug.Log(
            $"[CHECKLIST] Tarea '{descripcion}' completada."
        );

        OnTareaCompletada?.Invoke(this);
    }
}
