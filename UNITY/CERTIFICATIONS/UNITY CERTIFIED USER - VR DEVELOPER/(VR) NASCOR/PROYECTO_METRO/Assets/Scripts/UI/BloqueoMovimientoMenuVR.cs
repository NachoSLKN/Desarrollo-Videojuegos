
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

[DefaultExecutionOrder(-20000)]
public class BloqueoMovimientoMenuVR : MonoBehaviour
{
    [Header("Paneles del menu")]
    [SerializeField] private GameObject panelJugar;
    [SerializeField] private GameObject panelControles;
    [SerializeField] private GameObject panelObjetivos;

    private XRInteractionSimulator simulador;

    private float velocidadX;
    private float velocidadY;
    private float velocidadZ;

    private bool velocidadesGuardadas;

    private void Update()
    {
        if (simulador == null)
        {
            simulador = XRInteractionSimulator.instance;

            if (simulador == null)
                return;

            velocidadX = simulador.translateXSpeed;
            velocidadY = simulador.translateYSpeed;
            velocidadZ = simulador.translateZSpeed;

            velocidadesGuardadas = true;
        }

        bool menuAbierto =
            (panelJugar != null && panelJugar.activeInHierarchy) ||
            (panelControles != null && panelControles.activeInHierarchy) ||
            (panelObjetivos != null && panelObjetivos.activeInHierarchy);

        
        // Horizontal walking belongs to the rig. Keep controller manipulation available.
        bool cabeza=simulador.manipulatingHMD || simulador.manipulatingFPS;
        simulador.translateXSpeed = cabeza ? 0f : velocidadX;
        simulador.translateYSpeed = cabeza && menuAbierto ? 0f : velocidadY;
        simulador.translateZSpeed = cabeza ? 0f : velocidadZ;

    }

    private void OnDisable()
    {
        RestaurarVelocidades();
    }

    private void RestaurarVelocidades()
    {
        if (!velocidadesGuardadas || simulador == null)
            return;

        simulador.translateXSpeed = velocidadX;
        simulador.translateYSpeed = velocidadY;
        simulador.translateZSpeed = velocidadZ;
    }
}

