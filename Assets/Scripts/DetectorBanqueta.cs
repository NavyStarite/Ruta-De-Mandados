using System;
using System.Collections.Generic;
using UnityEngine;

public class DetectorBanqueta : MonoBehaviour
{
    public CarController auto;

    [Header("Detección")]
    public bool usarAltura = true;
    public string materialBanqueta = "Walkway";
    public float segundosParaMultar = 0.4f;
    public float segundosParaRearmar = 0.6f;
    public float velocidadMinimaKmh = 1f;
    public bool noMultarEnObjetivos = true;
    public bool mostrarDepuracion = true;

    public static event Action AlSubirseABanqueta;

    public bool EnBanqueta { get; private set; }

    public string Metodo { get; private set; } = "?";
    public float NivelCalle { get; private set; }
    public float NivelBanqueta { get; private set; }
    public float AlturaSobreCalle { get; private set; }
    bool nivelesListos;

    Transform raiz;
    MeshCollider calles;
    int[] inicioTriangulo;
    int[] finTriangulo;
    bool[] submallaEsBanqueta;
    bool calibrado;
    int mascaraSuelo;
    float tiempoArriba, tiempoAbajo;
    bool multado;
    bool dbgSeMueve, dbgEnObjetivo, dbgActivo;
    int dbgMultas;
    string dbgMotivo = "sin datos";

    void Awake()
    {
        if (auto == null) auto = GetComponent<CarController>();
        mascaraSuelo = LayerMask.GetMask("Suelo");
        FineManager.Asegurar();
    }

    void Start()
    {
        ResolverRaiz();
    }

    void Calibrar()
    {
        if (raiz == null) return;
        calibrado = true;

        foreach (var c in raiz.GetComponentsInChildren<MeshCollider>(true))
            if (c.name == "Streets") { calles = c; break; }

        if (calles == null || calles.sharedMesh == null)
        {
            Debug.LogWarning("[Banqueta] No encontré la malla Streets con MeshCollider; no se detectarán banquetas.");
            return;
        }

        Mesh malla = calles.sharedMesh;
        var rend = calles.GetComponent<Renderer>();
        Material[] mats = rend != null ? rend.sharedMaterials : new Material[0];

        int n = malla.subMeshCount;
        inicioTriangulo = new int[n];
        finTriangulo = new int[n];
        submallaEsBanqueta = new bool[n];
        int cuantas = 0;
        for (int i = 0; i < n; i++)
        {
            var sm = malla.GetSubMesh(i);
            inicioTriangulo[i] = sm.indexStart / 3;
            finTriangulo[i] = (sm.indexStart + sm.indexCount) / 3;
            if (i < mats.Length && mats[i] != null &&
                mats[i].name.StartsWith(materialBanqueta, System.StringComparison.OrdinalIgnoreCase))
            {
                submallaEsBanqueta[i] = true;
                cuantas++;
            }
        }
        if (cuantas == 0)
            Debug.LogWarning("[Banqueta] Ninguna submalla de Streets usa un material que empiece con \"" + materialBanqueta + "\".");
    }

    void MedirNiveles()
    {
        nivelesListos = false;
        if (calles == null || calles.sharedMesh == null || submallaEsBanqueta == null) return;
        Mesh malla = calles.sharedMesh;
        if (!malla.isReadable)
        {
            Debug.LogWarning("[Banqueta] La malla Streets no es legible (Read/Write): se usa el respaldo por material.");
            return;
        }

        Vector3[] verts = malla.vertices;
        var ysCalle = new List<float>();
        var ysBanq = new List<float>();
        for (int sub = 0; sub < submallaEsBanqueta.Length && sub < malla.subMeshCount; sub++)
        {
            int[] idx = malla.GetTriangles(sub);
            var destino = submallaEsBanqueta[sub] ? ysBanq : ysCalle;
            for (int i = 0; i < idx.Length; i++)
            {
                Vector3 w = calles.transform.TransformPoint(verts[idx[i]]);
                destino.Add(raiz.InverseTransformPoint(w).y);
            }
        }
        if (ysCalle.Count == 0 || ysBanq.Count == 0)
        {
            Debug.LogWarning("[Banqueta] No pude medir los niveles de calle y banqueta; se usa el respaldo por material.");
            return;
        }

        NivelCalle = Mediana(ysCalle);
        NivelBanqueta = Mediana(ysBanq);
        if (NivelBanqueta - NivelCalle < 0.05f)
        {
            Debug.LogWarning("[Banqueta] La banqueta no está más alta que la calle en la malla (calle " + NivelCalle.ToString("0.00") +
                             ", banqueta " + NivelBanqueta.ToString("0.00") + "); se usa el respaldo por material.");
            return;
        }
        nivelesListos = true;
        Debug.Log("[Banqueta] Nivel de calle " + NivelCalle.ToString("0.00") + ", de banqueta " + NivelBanqueta.ToString("0.00") + " (local de MundoRaiz).");
    }

    static float Mediana(List<float> v)
    {
        v.Sort();
        return v[v.Count / 2];
    }

    void ResolverRaiz()
    {
        if (raiz != null) return;

        var go = GameObject.Find("MundoRaiz");
        if (go != null) raiz = go.transform;

#if RUTA_AR
        if (raiz == null)
        {
            var col = EstadoAR.Buscar<ColocadorMaqueta>();
            if (col != null && col.mundo != null) raiz = col.mundo;
        }
#endif
        if (raiz == null && transform.root != transform) raiz = transform.root;

        if (raiz != null)
        {
            Calibrar();
            MedirNiveles();
            Debug.Log("[Banqueta] Raíz de la ciudad: " + raiz.name);
        }
    }

    void Update()
    {
        ResolverRaiz();
        var juego = GameManager.Instancia;
        dbgActivo = false;
        if (juego != null && juego.Estado != EstadoJuego.Jugando) { dbgMotivo = "juego no está en Jugando"; return; }
        if (auto == null) { dbgMotivo = "auto = null (falta CarController)"; return; }
        if (raiz == null) { dbgMotivo = "no encuentro la raíz de la ciudad (MundoRaiz)"; return; }
        if (!calibrado) Calibrar();
        dbgActivo = true;

        EnBanqueta = DebajoHayBanqueta();

        if (!EnBanqueta)
        {
            dbgMotivo = "en la calle (no detecta banqueta)";
            tiempoArriba = 0f;
            tiempoAbajo += Time.deltaTime;
            if (tiempoAbajo >= segundosParaRearmar) multado = false;
            return;
        }

        tiempoAbajo = 0f;
        if (multado) { dbgMotivo = "ya multado en esta subida (baja a la calle para rearmar)"; return; }

        bool seMueve = Mathf.Abs(auto.VelocidadKmh) >= velocidadMinimaKmh;
        dbgSeMueve = seMueve;
        dbgEnObjetivo = noMultarEnObjetivos && EnObjetivo();
        if (!seMueve || dbgEnObjetivo)
        {
            tiempoArriba = 0f;
            dbgMotivo = !seMueve ? "parado (velocidad < mínima)" : "dentro del cilindro de un objetivo";
            return;
        }
        dbgMotivo = "contando " + tiempoArriba.ToString("0.00") + " / " + segundosParaMultar.ToString("0.0") + " s";

        tiempoArriba += Time.deltaTime;
        if (tiempoArriba >= segundosParaMultar)
        {
            multado = true;
            dbgMultas++;
            Debug.Log("[Banqueta] MULTA lanzada (evento AlSubirseABanqueta, suscriptores: " +
                      (AlSubirseABanqueta != null ? AlSubirseABanqueta.GetInvocationList().Length.ToString() : "0") + ")");
            if (AlSubirseABanqueta != null) AlSubirseABanqueta();
        }
    }

    bool DebajoHayBanqueta()
    {
        if (calles == null) return false;

        float escala = Mathf.Max(0.0001f, raiz.lossyScale.y);
        Vector3 origen = transform.position + Vector3.up * (3f * escala);
        RaycastHit hit;
        if (!Physics.Raycast(origen, Vector3.down, out hit, 20f * escala, mascaraSuelo, QueryTriggerInteraction.Ignore))
            return false;
        if (hit.collider != calles) return false;

        if (usarAltura && nivelesListos)
        {
            Metodo = "altura";
            float y = raiz.InverseTransformPoint(hit.point).y;
            AlturaSobreCalle = y - NivelCalle;
            return y > (NivelCalle + NivelBanqueta) * 0.5f;
        }

        Metodo = "material";
        if (submallaEsBanqueta == null || hit.triangleIndex < 0) return false;

        for (int i = 0; i < submallaEsBanqueta.Length; i++)
            if (hit.triangleIndex >= inicioTriangulo[i] && hit.triangleIndex < finTriangulo[i])
                return submallaEsBanqueta[i];
        return false;
    }

    void OnGUI()
    {
        if (!mostrarDepuracion) return;
        float k = Screen.height / 720f;
        var estilo = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15f * k), wordWrap = true };
        estilo.normal.textColor = Color.white;
        string t = "BANQUETA (depuración)\n" +
                   "en banqueta: " + (EnBanqueta ? "SÍ" : "no") + "   método: " + Metodo + "\n" +
                   "alt " + AlturaSobreCalle.ToString("0.00") + "   calle " + NivelCalle.ToString("0.00") + "   banq " + NivelBanqueta.ToString("0.00") + "\n" +
                   "se mueve: " + (dbgSeMueve ? "sí" : "no") + "   en objetivo: " + (dbgEnObjetivo ? "sí" : "no") + "\n" +
                   "estado: " + (dbgActivo ? dbgMotivo : "INACTIVO: " + dbgMotivo) + "\n" +
                   "multas lanzadas: " + dbgMultas;
        var r = new Rect(10f * k, 230f * k, 360f * k, 140f * k);
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(r.x + 6f * k, r.y + 4f * k, r.width - 12f * k, r.height - 8f * k), t, estilo);
    }

    static bool EnObjetivo()
    {
        var g = GestorObjetivos.Instancia;
        if (g == null) return false;
        for (int i = 0; i < g.Zonas.Count; i++)
            if (g.Zonas[i] != null && g.Zonas[i].AutoDentro) return true;
        return false;
    }
}
