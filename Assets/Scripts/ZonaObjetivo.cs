using System;
using UnityEngine;

public enum EstadoObjetivo { Bloqueado, Pendiente, Completado }

public class ZonaObjetivo : MonoBehaviour
{
    [Header("Datos")]
    public string nombre = "Objetivo";
    public bool esCasa;
    public float segundosRequeridos = 5f;

    [Header("Visual")]
    public GameObject luz;

    public EstadoObjetivo Estado { get; private set; } = EstadoObjetivo.Pendiente;
    public bool AutoDentro { get; private set; }
    public float SegundosDentro { get; private set; }

    public float SegundosRestantes
    {
        get { return Mathf.Max(0f, segundosRequeridos - SegundosDentro); }
    }

    public float Progreso
    {
        get { return segundosRequeridos <= 0.01f ? 1f : Mathf.Clamp01(SegundosDentro / segundosRequeridos); }
    }

    public Vector3 PuntoMeta
    {
        get { return luz != null ? luz.transform.position : transform.position; }
    }

    public event Action<ZonaObjetivo> AlCompletar;

    Collider colliderAuto;

    public void Establecer(EstadoObjetivo nuevo)
    {
        Estado = nuevo;
        SegundosDentro = 0f;
        AutoDentro = false;
        if (luz != null) luz.SetActive(nuevo == EstadoObjetivo.Pendiente);
    }

    void Start()
    {
        var go = GameObject.FindWithTag("Player");
        if (go != null) colliderAuto = go.GetComponent<Collider>();
    }

    void Update()
    {
        if (Estado != EstadoObjetivo.Pendiente) return;

        AutoDentro = AutoTocaCilindro();
        if (!AutoDentro)
        {
            SegundosDentro = 0f;
            return;
        }

        SegundosDentro += Time.deltaTime;
        if (SegundosDentro >= segundosRequeridos)
        {
            Establecer(EstadoObjetivo.Completado);
            if (AlCompletar != null) AlCompletar(this);
        }
    }

    bool AutoTocaCilindro()
    {
        if (colliderAuto == null) return false;

        Vector3 centro = PuntoMeta;
        float radio = luz != null
            ? luz.transform.lossyScale.x * 0.5f
            : 3f * Mathf.Max(0.0001f, transform.lossyScale.x);

        Vector3 referencia = new Vector3(centro.x, colliderAuto.bounds.center.y, centro.z);
        Vector3 cercano = colliderAuto.ClosestPoint(referencia);

        float dx = cercano.x - centro.x;
        float dz = cercano.z - centro.z;
        return dx * dx + dz * dz <= radio * radio;
    }
}
