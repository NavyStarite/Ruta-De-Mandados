using System;
using UnityEngine;

public class DetectorSentidoContrario : MonoBehaviour
{
    public static DetectorSentidoContrario Instancia { get; private set; }

    public CarController auto;

    [Header("Regla")]
    [Range(0.1f, 0.95f)] public float cosenoMinimo = 0.5f;
    public float distanciaParaMultar = 8f;
    public float segundosParaRearmar = 3f;
    public float velocidadMinimaKmh = 1f;

    public int Infracciones { get; private set; }

    public bool EnContra { get; private set; }

    public static event Action<EjeVial> AlCircularEnContra;

    float acumulado;
    float segundosSinContra;
    bool multado;
    Vector3 posAnterior;
    bool hayPosAnterior;

    void Awake()
    {
        Instancia = this;
        FineManager.Asegurar();
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    void Start()
    {
        BuscarAuto();
    }

    void BuscarAuto()
    {
        if (auto != null) return;
#if UNITY_2023_1_OR_NEWER
        auto = FindAnyObjectByType<CarController>();
#else
        auto = FindObjectOfType<CarController>();
#endif
    }

    void Update()
    {
        var juego = GameManager.Instancia;
        if (juego != null && juego.Estado != EstadoJuego.Jugando) return;
        if (auto == null) { BuscarAuto(); return; }

        Vector3 pos = auto.transform.position;
        Vector3 delta = hayPosAnterior ? pos - posAnterior : Vector3.zero;
        posAnterior = pos;
        hayPosAnterior = true;

        bool contra = false;
        ZonaSentido zona = ZonaActual(pos);
        if (zona != null && auto.VelocidadAdelanteKmh >= velocidadMinimaKmh)
        {
            Vector3 dir = DetectorSemaforoRojo.Direccion(zona.sentidoPermitido);

            Vector3 frente = transform.InverseTransformDirection(auto.transform.forward);
            frente.y = 0f;
            if (frente.sqrMagnitude > 0.0001f)
            {
                frente.Normalize();
                if (Vector3.Dot(frente, dir) < -cosenoMinimo)
                {
                    contra = true;

                    Vector3 d = transform.InverseTransformVector(delta);
                    d.y = 0f;
                    acumulado += Mathf.Max(0f, -Vector3.Dot(d, dir));

                    if (!multado && acumulado >= distanciaParaMultar)
                    {
                        multado = true;
                        RegistrarInfraccion(zona.Eje);
                    }
                }
            }
        }

        EnContra = contra;
        if (contra)
        {
            segundosSinContra = 0f;
        }
        else
        {
            acumulado = 0f;
            segundosSinContra += Time.deltaTime;
            if (segundosSinContra >= segundosParaRearmar) multado = false;
        }
    }

    static ZonaSentido ZonaActual(Vector3 puntoMundo)
    {
        for (int i = 0; i < ZonaSentido.Todas.Count; i++)
        {
            var z = ZonaSentido.Todas[i];
            if (z != null && z.Contiene(puntoMundo)) return z;
        }
        return null;
    }

    void RegistrarInfraccion(EjeVial eje)
    {
        Infracciones++;
        Debug.Log("[Sentido] Circulaste en sentido contrario (avenida " + eje + "). Infracciones: " + Infracciones);

        if (!FineManager.Existe) AvisoConductor.Instancia.Mostrar("¡Sentido contrario!", NivelAviso.Peligro, 2.5f);
        if (AlCircularEnContra != null) AlCircularEnContra(eje);
    }
}
