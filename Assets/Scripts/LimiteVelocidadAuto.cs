using System;
using UnityEngine;

public enum EstadoVelocidad { Normal, Cerca, Exceso }

public class LimiteVelocidadAuto : MonoBehaviour
{
    public CarController auto;

    [Range(0.5f, 0.99f)]
    public float fraccionAdvertencia = 0.9f;

    [Header("Avisos en pantalla")]
    public bool avisarEnPantalla = true;
    public string textoCerca = "Cerca del límite de velocidad";
    public string textoAlcanzado = "Límite de velocidad alcanzado";
    public string textoSuperado = "¡Límite de velocidad superado!";

    public SpeedZone ZonaActual { get; private set; }

    public bool HayLimite { get { return ZonaActual != null; } }

    public float LimiteKmh { get { return ZonaActual != null ? ZonaActual.limiteKmh : 0f; } }

    public EstadoVelocidad Estado { get; private set; }

    public event Action<SpeedZone> AlCambiarZona;

    void Awake()
    {
        if (auto == null) auto = GetComponent<CarController>();

        if (GetComponent<VelocimetroHud>() == null) gameObject.AddComponent<VelocimetroHud>();
        FineManager.Asegurar();
        if (GetComponent<DetectorBanqueta>() == null) gameObject.AddComponent<DetectorBanqueta>();
    }

    void Update()
    {
        SpeedZone nueva = BuscarZona(transform.position);
        if (nueva != ZonaActual)
        {
            ZonaActual = nueva;
            if (AlCambiarZona != null) AlCambiarZona(ZonaActual);
        }

        Estado = CalcularEstado();
        ActualizarAviso();
    }

    void ActualizarAviso()
    {
        if (!avisarEnPantalla) return;

        string quiero = null;
        NivelAviso nivel = NivelAviso.Advertencia;

        if (ZonaActual != null && auto != null)
        {
            int vel = Mathf.RoundToInt(auto.VelocidadKmh);
            int lim = Mathf.RoundToInt(ZonaActual.limiteKmh);

            if (vel > lim) { quiero = textoSuperado; nivel = NivelAviso.Peligro; }
            else if (vel == lim) quiero = textoAlcanzado;
            else if (Estado == EstadoVelocidad.Cerca) quiero = textoCerca;
        }

        var aviso = AvisoConductor.Instancia;
        if (textoCerca != quiero) aviso.Ocultar(textoCerca);
        if (textoAlcanzado != quiero) aviso.Ocultar(textoAlcanzado);
        if (textoSuperado != quiero) aviso.Ocultar(textoSuperado);
        if (quiero != null) aviso.Mostrar(quiero, nivel, 0.25f);
    }

    static SpeedZone BuscarZona(Vector3 posicion)
    {
        SpeedZone mejor = null;
        var todas = SpeedZone.Todas;
        for (int i = 0; i < todas.Count; i++)
        {
            var z = todas[i];
            if (!z.Contiene(posicion)) continue;
            if (mejor == null || z.prioridad > mejor.prioridad ||
                (z.prioridad == mejor.prioridad && z.limiteKmh < mejor.limiteKmh))
                mejor = z;
        }
        return mejor;
    }

    EstadoVelocidad CalcularEstado()
    {
        if (ZonaActual == null || auto == null) return EstadoVelocidad.Normal;

        int vel = Mathf.RoundToInt(auto.VelocidadKmh);
        int limite = Mathf.RoundToInt(ZonaActual.limiteKmh);
        int aviso = Mathf.CeilToInt(ZonaActual.limiteKmh * fraccionAdvertencia);

        if (vel > limite) return EstadoVelocidad.Exceso;
        if (vel >= aviso) return EstadoVelocidad.Cerca;
        return EstadoVelocidad.Normal;
    }
}
