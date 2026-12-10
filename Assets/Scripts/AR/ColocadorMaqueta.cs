#if RUTA_AR
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DefaultExecutionOrder(100)]
public class ColocadorMaqueta : MonoBehaviour
{
    public static ColocadorMaqueta Instancia { get; private set; }

    [Header("Referencias (las pone la Fase 9c)")]
    public XROrigin origen;
    public ARRaycastManager raycast;
    public ARPlaneManager planos;
    public Transform mundo;
    public Camera camara;

    [Header("Tamaño de la maqueta")]
    public float anchoMundoUnidades = 200f;
    public float tamanoInicialMetros = 1f;
    public float tamanoMinimoMetros = 0.3f;
    public float tamanoMaximoMetros = 3f;

    [Header("Cámara (metros reales; el código los multiplica por la escala del XR Origin)")]
    public float cercaReal = 0.03f;
    public float lejosReal = 30f;

    public enum Fase { Buscando, Colocando, Jugando, SinSoporte }
    public Fase FaseActual { get; private set; } = Fase.Buscando;

    readonly List<ARRaycastHit> impactos = new List<ARRaycastHit>();
    readonly Vector3 posicionOculta = new Vector3(0f, 50000f, 0f);

    float tamano;
    float escalaAplicada = -1f;
    float yaw;
    Vector3 puntoSesion;
    bool hayImpacto;
    bool impactoAproximado;

    bool teniaDosDedos;
    float distanciaPrevia;
    float anguloPrevio;

    Transform ancla;
    float yawRelativoAncla;

    CarController auto;
    Vector3 autoPosLocal;
    Quaternion autoRotLocal = Quaternion.identity;
    bool autoGuardado;

    float AnchoMundo { get { return anchoMundoUnidades * Mathf.Max(0.0001f, mundo.lossyScale.x); } }
    float EscalaRig { get { return AnchoMundo / Mathf.Max(0.01f, tamano); } }

    void Awake()
    {
        Instancia = this;
    }

    void Start()
    {
        if (origen == null) origen = EstadoAR.Buscar<XROrigin>();
        if (origen != null)
        {
            if (camara == null) camara = origen.Camera;
            if (raycast == null) raycast = origen.GetComponent<ARRaycastManager>();
            if (planos == null) planos = origen.GetComponent<ARPlaneManager>();
        }
        if (mundo == null)
        {
            var go = GameObject.Find("MundoRaiz");
            if (go != null) mundo = go.transform;
        }
        if (origen == null || mundo == null)
        {
            Debug.LogError("[AR] Falta el XR Origin o MundoRaiz. Ejecuta Tools > Setup > Ruta de Mandados > Fase 9c - Crear escena AR.");
            enabled = false;
            return;
        }

        EstadoAR.EsAR = true;
        EstadoAR.Colocando = true;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (planos != null) planos.requestedDetectionMode = PlaneDetectionMode.Horizontal;

        tamano = Mathf.Clamp(tamanoInicialMetros, tamanoMinimoMetros, tamanoMaximoMetros);
        AplicarEscala();

        auto = EstadoAR.Buscar<CarController>();
        if (auto != null)
        {
            autoPosLocal = mundo.InverseTransformPoint(auto.transform.position);
            autoRotLocal = Quaternion.Inverse(mundo.rotation) * auto.transform.rotation;
            autoGuardado = true;
        }

        mundo.position = posicionOculta;
        Time.timeScale = 0f;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
        if (FaseActual != Fase.Jugando) Time.timeScale = 1f;
        EstadoAR.Reiniciar();
    }

    void LateUpdate()
    {
        if (origen == null || mundo == null) return;

        if (FaseActual == Fase.Jugando)
        {
            SeguirAncla();
            VigilarAuto();
            AplicarClip();
            return;
        }
        if (FaseActual == Fase.SinSoporte) return;

        if (ARSession.state == ARSessionState.Unsupported)
        {
            FaseActual = Fase.SinSoporte;
            return;
        }

        if (PidioAtras())
        {
            MenuPausa.IrAlMenuPrincipal();
            return;
        }

        BuscarSuperficie();

        if (hayImpacto && FaseActual == Fase.Buscando)
        {
            FaseActual = Fase.Colocando;
            if (camara != null) yaw = camara.transform.eulerAngles.y;
        }

        if (FaseActual == Fase.Colocando)
        {
            Gestos();
            AplicarEscala();
            mundo.SetPositionAndRotation(origen.TrackablesParent.TransformPoint(puntoSesion), Quaternion.Euler(0f, yaw, 0f));
        }
    }

    void BuscarSuperficie()
    {
        hayImpacto = false;
        if (raycast == null) return;

        var centro = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        impactos.Clear();
        impactoAproximado = false;
        if (raycast.Raycast(centro, impactos, TrackableType.PlaneWithinPolygon))
        {
            for (int i = 0; i < impactos.Count; i++)
            {
                var plano = impactos[i].trackable as ARPlane;
                if (plano != null && plano.alignment != PlaneAlignment.HorizontalUp) continue;
                puntoSesion = impactos[i].sessionRelativePose.position;
                hayImpacto = true;
                return;
            }
        }

        impactos.Clear();
        if (raycast.Raycast(centro, impactos, TrackableType.PlaneEstimated | TrackableType.FeaturePoint) && impactos.Count > 0)
        {
            puntoSesion = impactos[0].sessionRelativePose.position;
            hayImpacto = true;
            impactoAproximado = true;
        }
    }

    void Gestos()
    {
        var dedos = Toques.Actuales;
        if (dedos.Count != 2)
        {
            teniaDosDedos = false;
            return;
        }

        Vector2 v = dedos[1] - dedos[0];
        float distancia = v.magnitude;
        float angulo = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;

        if (teniaDosDedos && distanciaPrevia > 10f && distancia > 10f)
        {
            tamano = Mathf.Clamp(tamano * (distancia / distanciaPrevia), tamanoMinimoMetros, tamanoMaximoMetros);

            yaw -= Mathf.DeltaAngle(anguloPrevio, angulo);
        }
        teniaDosDedos = true;
        distanciaPrevia = distancia;
        anguloPrevio = angulo;
    }

    void AplicarClip()
    {
        if (camara == null) return;
        float s = Mathf.Max(0.01f, origen.transform.lossyScale.x);
        float cerca = cercaReal * s, lejos = lejosReal * s;
        if (!Mathf.Approximately(camara.nearClipPlane, cerca)) camara.nearClipPlane = cerca;
        if (!Mathf.Approximately(camara.farClipPlane, lejos)) camara.farClipPlane = lejos;
    }

    void AplicarEscala()
    {
        float s = EscalaRig;
        if (!Mathf.Approximately(s, escalaAplicada))
        {
            escalaAplicada = s;
            origen.transform.localScale = Vector3.one * s;
        }

        AplicarClip();
    }

    public void Confirmar()
    {
        if (FaseActual != Fase.Colocando || !hayImpacto) return;

        var padre = origen.TrackablesParent;
        mundo.SetPositionAndRotation(padre.TransformPoint(puntoSesion), Quaternion.Euler(0f, yaw, 0f));

        var go = new GameObject("AnclaMaqueta");
        go.transform.SetParent(padre, false);
        go.transform.localPosition = puntoSesion;
        go.transform.localRotation = Quaternion.identity;
        ancla = go.transform;
        yawRelativoAncla = Mathf.DeltaAngle(ancla.eulerAngles.y, yaw);
        go.AddComponent<ARAnchor>();

        if (planos != null)
        {
            planos.SetTrackablesActive(false);
            planos.enabled = false;
        }

        Physics.SyncTransforms();
        PonerAutoEnInicio();
        FaseActual = Fase.Jugando;
        EstadoAR.Colocando = false;
        Time.timeScale = 1f;
    }

    void PonerAutoEnInicio()
    {
        if (auto == null || !autoGuardado) return;
        Vector3 p = mundo.TransformPoint(autoPosLocal);
        Quaternion r = mundo.rotation * autoRotLocal;
        var rb = auto.GetComponent<Rigidbody>();
        auto.Detener();
        auto.transform.SetPositionAndRotation(p, r);
        if (rb != null) { rb.position = p; rb.rotation = r; }
        Physics.SyncTransforms();
        auto.Reanudar();
    }

    void VigilarAuto()
    {
        if (auto == null || !autoGuardado) return;
        if (GameManager.Instancia != null && GameManager.Instancia.Estado != EstadoJuego.Jugando) return;

        Vector3 loc = mundo.InverseTransformPoint(auto.transform.position);
        if (loc.y < -30f || loc.sqrMagnitude > 400f * 400f) PonerAutoEnInicio();
    }

    void SeguirAncla()
    {
        if (ancla == null) return;

        float umbral = 0.0005f * EscalaRig;
        Vector3 p = ancla.position;
        if ((p - mundo.position).sqrMagnitude > umbral * umbral) mundo.position = p;

        float y = ancla.eulerAngles.y + yawRelativoAncla;
        if (Mathf.Abs(Mathf.DeltaAngle(mundo.eulerAngles.y, y)) > 0.1f) mundo.rotation = Quaternion.Euler(0f, y, 0f);
    }

    static bool PidioAtras()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    void OnGUI()
    {
        if (origen == null) return;

        EstiloMenu.Iniciar();
        GUI.depth = -500;
        float W = EstiloMenu.W, H = EstiloMenu.H;

        if (FaseActual == Fase.Jugando)
        {
            if (auto != null && camara != null)
            {
                Vector3 vpA = camara.WorldToViewportPoint(auto.transform.position);
                Vector3 loc = mundo.InverseTransformPoint(auto.transform.position);
                string da = "auto: local (" + loc.x.ToString("0") + ", " + loc.y.ToString("0.0") + ", " + loc.z.ToString("0") + ")" +
                            "  |  pantalla (" + vpA.x.ToString("0.00") + ", " + vpA.y.ToString("0.00") + ")  z " + vpA.z.ToString("0") +
                            "  |  suelo: " + (auto.EnSuelo ? "sí" : "NO");
                var banq = auto.GetComponent<DetectorBanqueta>();
                if (banq != null)
                    da += "  |  banqueta: " + (banq.EnBanqueta ? "SÍ" : "no") + " (" + banq.Metodo + ": alt " + banq.AlturaSobreCalle.ToString("0.00") + ", calle " + banq.NivelCalle.ToString("0.00") + ", banq " + banq.NivelBanqueta.ToString("0.00") + ")";
                GUI.Label(new Rect(W * 0.5f - 400f, H - 40f, 800f, 26f), da, EstiloMenu.TextoCentro);
            }
            if (ARSession.state != ARSessionState.SessionTracking)
            {
                EstiloMenu.Caja(new Rect(W * 0.5f - 250f, 100f, 500f, 40f), new Color(0.8f, 0.1f, 0.1f, 0.85f));
                GUI.Label(new Rect(W * 0.5f - 250f, 100f, 500f, 40f), "Seguimiento perdido: mueve el teléfono despacio", EstiloMenu.TextoCentro);
            }
            return;
        }

        if (FaseActual == Fase.SinSoporte)
        {
            EstiloMenu.Caja(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.85f));
            GUI.Label(new Rect(60f, H * 0.3f, W - 120f, 140f),
                      "Este dispositivo no es compatible con AR (ARCore), o falta instalar los Servicios de Google Play para AR.",
                      EstiloMenu.TextoCentro);
            if (EstiloMenu.BotonGrande(new Rect(W * 0.5f - 160f, H * 0.3f + 160f, 320f, 64f), "Menú principal"))
                MenuPausa.IrAlMenuPrincipal();
            return;
        }

        if (FaseActual == Fase.Colocando)
        {
            Color c = hayImpacto ? new Color(0.3f, 1f, 0.4f, 0.95f) : new Color(1f, 0.35f, 0.3f, 0.95f);
            float cx = W * 0.5f, cy = H * 0.5f;
            EstiloMenu.Caja(new Rect(cx - 22f, cy - 2f, 44f, 4f), c);
            EstiloMenu.Caja(new Rect(cx - 2f, cy - 22f, 4f, 44f), c);
        }

        var panel = new Rect(W * 0.5f - 340f, H - 206f, 680f, 190f);
        EstiloMenu.Caja(panel, new Color(0.05f, 0.07f, 0.1f, 0.85f));

        string texto;
        if (FaseActual == Fase.Buscando)
        {
            texto = ARSession.state == ARSessionState.SessionTracking
                ? "Apunta a una mesa o al piso y mueve el teléfono despacio para detectar la superficie."
                : "Iniciando AR... mueve el teléfono despacio.";
        }
        else
        {
            texto = "Pellizca con dos dedos para cambiar el tamaño y gira los dedos para rotar la ciudad.\n" +
                    "Tamaño: " + tamano.ToString("0.0") + " m";
        }
        GUI.Label(new Rect(panel.x + 20f, panel.y + 10f, panel.width - 40f, 100f), texto, EstiloMenu.TextoCentro);

        int numPlanos = planos != null && planos.enabled ? planos.trackables.count : 0;
        string diag = "AR: " + ARSession.state + "  |  planos: " + numPlanos +
                      (hayImpacto ? (impactoAproximado ? "  |  superficie aproximada" : "  |  superficie OK") : "  |  sin superficie");
        GUI.Label(new Rect(panel.x, panel.y - 28f, panel.width, 26f), diag, EstiloMenu.TextoCentro);

        if (camara != null)
        {
            float distMundo = Vector3.Distance(camara.transform.position, mundo.position);
            float escala = origen.transform.lossyScale.x;
            Vector3 vp = camara.WorldToViewportPoint(mundo.position);
            string d2 = "escala rig: " + escala.ToString("0.0") + "  |  dist ciudad: " + distMundo.ToString("0.0") + " u (" +
                        (distMundo / Mathf.Max(0.01f, escala)).ToString("0.00") + " m)  |  near/far: " +
                        camara.nearClipPlane.ToString("0.###") + "/" + camara.farClipPlane.ToString("0.#") +
                        "  |  vista z: " + vp.z.ToString("0.0");
            GUI.Label(new Rect(panel.x - 100f, panel.y - 56f, panel.width + 200f, 26f), d2, EstiloMenu.TextoCentro);
        }

        bool previo = GUI.enabled;
        GUI.enabled = FaseActual == Fase.Colocando && hayImpacto;
        if (EstiloMenu.BotonGrande(new Rect(panel.x + 150f, panel.y + 112f, 380f, 64f), "Colocar y jugar")) Confirmar();
        GUI.enabled = previo;
    }
}
#endif
