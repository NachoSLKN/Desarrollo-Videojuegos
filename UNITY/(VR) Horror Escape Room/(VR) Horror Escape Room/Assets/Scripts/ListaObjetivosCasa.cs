
using System;
using UnityEngine;
using TMPro;

public class ListaObjetivosCasa : MonoBehaviour
{
    [SerializeField] private TMP_Text textoObjetivos;
    [SerializeField] private TMP_Text contador;
    [SerializeField] private RectTransform barraProgreso;

    private readonly bool[] completados = new bool[5];

    private readonly string[] objetivos =
    {
        "Abrir el baúl",
        "Activar la puerta",
        "Liberar la mariposa",
        "Abrir la ventana",
        "Descubrir al fantasma"
    };

    public bool ChestCompleted => completados[0];
    public bool DoorCompleted => completados[1];
    public int CompletedCount { get; private set; }
    public bool AllCompleted => CompletedCount == objetivos.Length;
    public event Action AllObjectivesCompleted;
    public event Action ProgressChanged;
    public int CompletedMask
    {
        get
        {
            int mask = 0;
            for (int i = 0; i < completados.Length; i++)
                if (completados[i]) mask |= 1 << i;
            return mask;
        }
    }

    public void RestoreMask(int mask)
    {
        for (int i = 0; i < completados.Length; i++)
            if ((mask & (1 << i)) != 0) Completar(i);
    }

    private void Start()
    {
        ActualizarLista();
    }

    public void CompletarBaul() => Completar(0);
    public void CompletarPuerta() => Completar(1);
    public void CompletarMariposa() => Completar(2);
    public void CompletarVentana() => Completar(3);
    public void CompletarFantasma() => Completar(4);

    private void Completar(int indice)
    {
        if (completados[indice]) return;

        completados[indice] = true;
        CompletedCount++;
        ActualizarLista();
        ProgressChanged?.Invoke();
        if (AllCompleted) AllObjectivesCompleted?.Invoke();
    }

    private void ActualizarLista()
    {
        if (textoObjetivos == null) return;

        string contenido = "";

        for (int i = 0; i < objetivos.Length; i++)
        {
            if (completados[i])
            {
                contenido += "<color=#C8A475>[X] <s>"
                    + objetivos[i] + "</s></color>\n";
            }
            else
            {
                contenido += "<color=#AE8768>[ ]</color> " + objetivos[i] + "\n";
            }
        }

        textoObjetivos.text = contador ? contenido.TrimEnd() :
            $"OBJETIVOS ({CompletedCount}/{objetivos.Length})\n\n" + contenido;
        if (contador) contador.text = $"{CompletedCount} / {objetivos.Length}";
        if (barraProgreso)
            barraProgreso.anchorMax = new Vector2((float)CompletedCount / objetivos.Length, 1f);
    }
}
