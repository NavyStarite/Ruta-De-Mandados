using System;
using UnityEngine;

public class DetectorSemaforoRojo : MonoBehaviour
{
    public static DetectorSemaforoRojo Instancia { get; private set; }

    public ControladorSemaforos controlador;

    [Header("Regla")]
    public bool exigirRojoAlEntrar = true;
    public float segundosMaximosParaCruzar = 15f;

    [Header("Aviso")]
    public string textoAviso = "¡Te pasaste el alto!";
    public float duracionAviso = 2.5f;

    public int Infracciones { get; private set; }

    public static event Action<EjeVial> AlPasarseAlto;

    class Acceso
    {
        public bool dentro;
        public EstadoLuz colorAlEntrar;
        public float momento;
    }

    readonly Acceso[] accesos = { new Acceso(), new Acceso(), new Acceso(), new Acceso() };

    void Awake()
    {
        Instancia = this;
        FineManager.Asegurar();
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    public static Vector3 Direccion(SentidoCruce s)
    {
        switch (s)
        {
            case SentidoCruce.MasX: return Vector3.right;
            case SentidoCruce.MenosX: return Vector3.left;
            case SentidoCruce.MasZ: return Vector3.forward;
            default: return Vector3.back;
        }
    }

    public static EjeVial EjeDe(SentidoCruce s)
    {
        return (s == SentidoCruce.MasZ || s == SentidoCruce.MenosZ) ? EjeVial.NorteSur : EjeVial.EsteOeste;
    }

    public void AlTocar(ZonaAlto zona, CarController auto)
    {
        if (zona == null || auto == null) return;

        var juego = GameManager.Instancia;
        if (juego != null && juego.Estado != EstadoJuego.Jugando) return;

        if (controlador == null) controlador = ControladorSemaforos.Instancia;
        if (controlador == null) return;

        Vector3 dir = Direccion(zona.sentido);
        Vector3 frente = transform.InverseTransformDirection(auto.transform.forward);
        frente.y = 0f;
        if (frente.sqrMagnitude < 0.0001f) return;
        frente.Normalize();
        if (Vector3.Dot(frente, dir) < 0.5f || auto.VelocidadAdelanteKmh < 0.5f) return;

        EjeVial eje = EjeDe(zona.sentido);
        EstadoLuz color = controlador.EstadoDeEje(eje);
        Acceso a = accesos[(int)zona.sentido];

        if (zona.rol == RolZonaAlto.Entrada)
        {
            a.dentro = true;
            a.colorAlEntrar = color;
            a.momento = Time.time;
            return;
        }

        bool vigente = a.dentro && Time.time - a.momento <= segundosMaximosParaCruzar;
        a.dentro = false;
        if (!vigente) return;

        bool rojoAlSalir = color == EstadoLuz.Rojo;
        bool rojoAlEntrar = a.colorAlEntrar == EstadoLuz.Rojo;
        if (rojoAlSalir && (!exigirRojoAlEntrar || rojoAlEntrar))
            RegistrarInfraccion(eje);
    }

    void RegistrarInfraccion(EjeVial eje)
    {
        Infracciones++;
        Debug.Log("[Semáforo] Te pasaste el alto (eje " + eje + "). Infracciones: " + Infracciones);

        if (!FineManager.Existe) AvisoConductor.Instancia.Mostrar(textoAviso, NivelAviso.Peligro, duracionAviso);
        if (AlPasarseAlto != null) AlPasarseAlto(eje);
    }
}
