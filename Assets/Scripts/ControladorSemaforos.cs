using System;
using UnityEngine;

public class ControladorSemaforos : MonoBehaviour
{
    public static ControladorSemaforos Instancia { get; private set; }

    public Semaforo[] semaforos;
    public GameManager juego;

    [Header("Tiempos (segundos)")]
    public float verde = 10f;
    public float amarillo = 3f;
    public float todoRojo = 1.5f;

    [Header("Ciclo")]
    public EjeVial ejeInicial = EjeVial.NorteSur;
    public bool soloMientrasJuega = true;

    public static event Action<EjeVial, EstadoLuz> AlCambiarLuz;

    int fase;
    float reloj;
    readonly EstadoLuz[] ultimo = new EstadoLuz[2];
    bool aplicado;

    void Awake()
    {
        Instancia = this;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    void Start()
    {
        if (juego == null) juego = GameManager.Instancia;
        Aplicar();
    }

    void Update()
    {
        if (semaforos == null || semaforos.Length == 0) return;
        if (soloMientrasJuega && juego != null && juego.Estado != EstadoJuego.Jugando) return;

        reloj += Time.deltaTime;

        bool cambio = false;
        int seguridad = 0;
        while (reloj >= Duracion(fase) && seguridad++ < 6)
        {
            reloj -= Duracion(fase);
            fase = (fase + 1) % 6;
            cambio = true;
        }

        if (cambio) Aplicar();
    }

    public EstadoLuz EstadoDeEje(EjeVial eje)
    {
        bool esA = eje == ejeInicial;
        int verdeFase = esA ? 0 : 3;
        int amarilloFase = esA ? 1 : 4;

        if (fase == verdeFase) return EstadoLuz.Verde;
        if (fase == amarilloFase) return EstadoLuz.Amarillo;
        return EstadoLuz.Rojo;
    }

    public float SegundosHastaCambio
    {
        get { return Mathf.Max(0f, Duracion(fase) - reloj); }
    }

    float Duracion(int f)
    {
        switch (f)
        {
            case 0:
            case 3: return Mathf.Max(0.1f, verde);
            case 1:
            case 4: return Mathf.Max(0.1f, amarillo);
            default: return Mathf.Max(0.1f, todoRojo);
        }
    }

    void Aplicar()
    {
        if (semaforos != null)
            foreach (var s in semaforos)
                if (s != null) s.Poner(EstadoDeEje(s.eje));

        for (int i = 0; i < 2; i++)
        {
            var eje = (EjeVial)i;
            var nuevo = EstadoDeEje(eje);
            if (!aplicado || nuevo != ultimo[i])
            {
                ultimo[i] = nuevo;
                if (AlCambiarLuz != null) AlCambiarLuz(eje, nuevo);
            }
        }
        aplicado = true;
    }
}
