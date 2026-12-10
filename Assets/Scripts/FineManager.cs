using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public enum TipoInfraccion { ExcesoVelocidad, SemaforoRojo, Banqueta, SentidoContrario }

public class FineManager : MonoBehaviour
{
    public class Registro
    {
        public TipoInfraccion tipo;
        public float umas;
        public string detalle;
        public float tiempo;
    }

    static FineManager instancia;

    public static FineManager Instancia
    {
        get
        {
            if (instancia == null)
            {
#if UNITY_2023_1_OR_NEWER
                instancia = FindAnyObjectByType<FineManager>();
#else
                instancia = FindObjectOfType<FineManager>();
#endif
                if (instancia == null)
                    instancia = new GameObject("FineManager").AddComponent<FineManager>();
            }
            return instancia;
        }
    }

    public static bool Existe { get { return instancia != null; } }

    public static FineManager Asegurar() { return Instancia; }

    public TablaMultas tabla;
    public CarController auto;
    public LimiteVelocidadAuto limite;
    public GameManager juego;

    public int margenBajadaKmh = 1;
    public float duracionAviso = 3f;

    public static event Action<TipoInfraccion, float> AlMultar;

    readonly List<Registro> registros = new List<Registro>();
    public IList<Registro> Registros { get { return registros; } }

    public float TotalUmas { get; private set; }
    public float TotalPesos { get { return TotalUmas * tabla.valorUmaPesos; } }

    bool enInfraccion;
    int limiteInfraccion;
    int velMaxima;

    public bool InfraccionVelocidadEnCurso { get { return enInfraccion; } }

    void Awake()
    {
        if (instancia == null) instancia = this;
        if (tabla == null) tabla = ScriptableObject.CreateInstance<TablaMultas>();
    }

    void OnEnable()
    {
        DetectorSemaforoRojo.AlPasarseAlto += AlPasarseAlto;
        DetectorBanqueta.AlSubirseABanqueta += AlSubirseABanqueta;
        DetectorSentidoContrario.AlCircularEnContra += AlCircularEnContra;
    }

    void OnDisable()
    {
        DetectorSemaforoRojo.AlPasarseAlto -= AlPasarseAlto;
        DetectorBanqueta.AlSubirseABanqueta -= AlSubirseABanqueta;
        DetectorSentidoContrario.AlCircularEnContra -= AlCircularEnContra;
        if (juego != null) juego.AlCambiarEstado -= AlCambiarEstado;
    }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    void Start()
    {
        if (juego == null) juego = GameManager.Instancia;
        if (juego != null) juego.AlCambiarEstado += AlCambiarEstado;
        BuscarAuto();
    }

    void BuscarAuto()
    {
        if (limite == null)
        {
#if UNITY_2023_1_OR_NEWER
            limite = FindAnyObjectByType<LimiteVelocidadAuto>();
#else
            limite = FindObjectOfType<LimiteVelocidadAuto>();
#endif
        }
        if (auto == null && limite != null) auto = limite.auto != null ? limite.auto : limite.GetComponent<CarController>();
    }

    void Update()
    {
        if (juego != null && juego.Estado != EstadoJuego.Jugando) return;
        if (auto == null || limite == null) { BuscarAuto(); return; }

        int vel = Mathf.RoundToInt(auto.VelocidadKmh);
        bool hayLimite = limite.HayLimite;
        int lim = hayLimite ? Mathf.RoundToInt(limite.LimiteKmh) : 0;

        if (enInfraccion)
        {
            if (!hayLimite || lim != limiteInfraccion)
            {
                CobrarVelocidad();
            }
            else if (vel <= lim - margenBajadaKmh)
            {
                CobrarVelocidad();
            }
            else
            {
                if (vel > velMaxima) velMaxima = vel;
                return;
            }
        }

        if (!enInfraccion && hayLimite && vel > lim)
        {
            enInfraccion = true;
            limiteInfraccion = lim;
            velMaxima = vel;
        }
    }

    void AlCambiarEstado(EstadoJuego estado)
    {
        if (estado != EstadoJuego.Jugando && enInfraccion) CobrarVelocidad();
    }

    void CobrarVelocidad()
    {
        int exceso = velMaxima - limiteInfraccion;
        float umas = tabla.UmasPorExceso(exceso);
        string detalle = velMaxima + " km/h en zona de " + limiteInfraccion + " (+" + exceso + ")";
        enInfraccion = false;
        Registrar(TipoInfraccion.ExcesoVelocidad, umas, detalle);
    }

    void AlPasarseAlto(EjeVial eje)
    {
        Registrar(TipoInfraccion.SemaforoRojo, tabla.umasSemaforoRojo, "Semáforo en rojo (eje " + eje + ")");
    }

    void AlSubirseABanqueta()
    {
        Registrar(TipoInfraccion.Banqueta, tabla.umasBanqueta, "Circular sobre la banqueta");
    }

    void AlCircularEnContra(EjeVial eje)
    {
        string avenida = eje == EjeVial.NorteSur ? "norte-sur" : "este-oeste";
        Registrar(TipoInfraccion.SentidoContrario, tabla.umasSentidoContrario, "Sentido contrario (avenida " + avenida + ")");
    }

    public void Registrar(TipoInfraccion tipo, float umas, string detalle)
    {
        registros.Add(new Registro { tipo = tipo, umas = umas, detalle = detalle, tiempo = juego != null ? juego.TiempoPartida : 0f });
        TotalUmas += umas;
        Debug.Log("[Multa] " + NombreTipo(tipo) + ": +" + FormatoUmas(umas) + " UMA (" + detalle + "). Total: " + FormatoUmas(TotalUmas) + " UMA");

        string texto;
        switch (tipo)
        {
            case TipoInfraccion.SemaforoRojo: texto = "¡Te pasaste el alto!"; break;
            case TipoInfraccion.Banqueta: texto = "¡Vas por la banqueta!"; break;
            case TipoInfraccion.SentidoContrario: texto = "¡Sentido contrario!"; break;
            default: texto = "¡Exceso de velocidad!"; break;
        }
        AvisoConductor.Instancia.Mostrar(texto + " +" + FormatoUmas(umas) + " UMA", NivelAviso.Peligro, duracionAviso);

        if (AlMultar != null) AlMultar(tipo, umas);
    }

    public int Conteo(TipoInfraccion tipo)
    {
        int n = 0;
        for (int i = 0; i < registros.Count; i++) if (registros[i].tipo == tipo) n++;
        return n;
    }

    public float Subtotal(TipoInfraccion tipo)
    {
        float s = 0f;
        for (int i = 0; i < registros.Count; i++) if (registros[i].tipo == tipo) s += registros[i].umas;
        return s;
    }

    public static string NombreTipo(TipoInfraccion tipo)
    {
        switch (tipo)
        {
            case TipoInfraccion.SemaforoRojo: return "Semáforo en rojo";
            case TipoInfraccion.Banqueta: return "Circular sobre la banqueta";
            case TipoInfraccion.SentidoContrario: return "Circular en sentido contrario";
            default: return "Exceso de velocidad";
        }
    }

    public static string FormatoUmas(float umas)
    {
        return umas.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public static string FormatoPesos(float pesos)
    {
        return "$" + pesos.ToString("N2", CultureInfo.InvariantCulture) + " MXN";
    }
}
