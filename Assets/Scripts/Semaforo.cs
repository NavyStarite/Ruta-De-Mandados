using System;
using UnityEngine;

public enum EstadoLuz { Rojo = 0, Amarillo = 1, Verde = 2 }

public enum EjeVial { NorteSur, EsteOeste }

public class Semaforo : MonoBehaviour
{
    [Serializable]
    public class JuegoMateriales
    {
        public Material[] materiales;
    }

    public EjeVial eje;

    public Renderer rend;

    public JuegoMateriales[] porEstado = new JuegoMateriales[3];

    public EstadoLuz Estado { get; private set; } = EstadoLuz.Rojo;

    bool inicializado;

    void Awake()
    {
        if (rend == null) rend = GetComponent<Renderer>();
    }

    public void Poner(EstadoLuz nuevo)
    {
        if (inicializado && nuevo == Estado) return;
        inicializado = true;
        Estado = nuevo;

        if (rend == null || porEstado == null) return;
        int i = (int)nuevo;
        if (i < 0 || i >= porEstado.Length || porEstado[i] == null || porEstado[i].materiales == null) return;
        rend.sharedMaterials = porEstado[i].materiales;
    }
}
