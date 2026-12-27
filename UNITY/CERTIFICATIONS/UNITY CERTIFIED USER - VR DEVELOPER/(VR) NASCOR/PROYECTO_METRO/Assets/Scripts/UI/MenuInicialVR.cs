using UnityEngine;

public class MenuInicialVR : MonoBehaviour
{
    [Header("Paneles")]
    [SerializeField] private GameObject panelJugar;
    [SerializeField] private GameObject panelControles;
    [SerializeField] private GameObject panelObjetivos;
    [SerializeField] private GameObject panelFondo;

    [Header("Proveedores de locomocion")]
    [SerializeField] private GameObject movimiento;
    [SerializeField] private GameObject giro;
    [SerializeField] private GameObject grabMove;
    [SerializeField] private GameObject teleportacion;
    [SerializeField] private GameObject escalada;
    [SerializeField] private GameObject salto;

    [SerializeField] string githubUrl, youtubePlaylistUrl;
    public void AbrirGithub()=>OpenLink(githubUrl);
    public void AbrirYoutube()=>OpenLink(youtubePlaylistUrl);
    static void OpenLink(string url){
        if(System.Uri.TryCreate(url,System.UriKind.Absolute,out var link)&&link.Scheme=="https")
            Application.OpenURL(link.AbsoluteUri);
    }

    public bool Started {get; private set;}
    private void Start()
    {
        MostrarInicio();
    }

    private void PermitirMovimiento(bool permitir)
    {
        if (movimiento != null) movimiento.SetActive(permitir);
        if (giro != null) giro.SetActive(permitir);
        if (grabMove != null) grabMove.SetActive(permitir);
        if (teleportacion != null) teleportacion.SetActive(permitir);
        if (escalada != null) escalada.SetActive(permitir);
        if (salto != null)
        {
            var gravity=salto.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>(true);
            var provider=gravity ? gravity.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity.GravityProvider>(true) : null;
            salto.SetActive(permitir && provider && provider.isActiveAndEnabled);
        }
    }

    public void MostrarInicio()
    {
        if (panelFondo != null)
            panelFondo.SetActive(true);

        if (panelJugar != null) panelJugar.SetActive(true);
        if (panelControles != null) panelControles.SetActive(false);
        if (panelObjetivos != null) panelObjetivos.SetActive(false);

        Started=false;
        PermitirMovimiento(false);
    }

    public void MostrarControles()
    {
        if (panelJugar != null) panelJugar.SetActive(false);
        if (panelControles != null) panelControles.SetActive(true);
        if (panelObjetivos != null) panelObjetivos.SetActive(false);
    }

    public void MostrarObjetivos()
    {
        if (panelJugar != null) panelJugar.SetActive(false);
        if (panelControles != null) panelControles.SetActive(false);
        if (panelObjetivos != null) panelObjetivos.SetActive(true);
    }

    public void ComenzarExperiencia()
    {
        if (panelJugar != null) panelJugar.SetActive(false);
        if (panelControles != null) panelControles.SetActive(false);
        if (panelObjetivos != null) panelObjetivos.SetActive(false);

        if (panelFondo != null)
            panelFondo.SetActive(false);

        Started=true;
        PermitirMovimiento(true);

        Debug.Log("Experiencia NASCOR VR iniciada");
    }
}


