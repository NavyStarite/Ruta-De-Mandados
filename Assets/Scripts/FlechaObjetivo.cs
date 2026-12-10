using UnityEngine;

public class FlechaObjetivo : MonoBehaviour
{
    public Transform auto;
    public GestorObjetivos objetivos;
    public GameManager juego;

    [Header("Posición respecto al auto (unidades de MundoRaiz)")]
    public float radioOrbita = 9f;
    public float altura = 4f;
    public float oscilacion = 0.4f;

    [Header("Movimiento")]
    public float suavizadoGiro = 10f;

    Renderer[] renderers;
    Vector3 direccion = Vector3.forward;
    bool visible = true;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    void Start()
    {
        if (objetivos == null) objetivos = GestorObjetivos.Instancia;
        if (juego == null) juego = GameManager.Instancia;
        if (auto == null)
        {
            var go = GameObject.FindWithTag("Player");
            if (go != null) auto = go.transform;
        }
    }

    void LateUpdate()
    {
        if (auto == null || objetivos == null) return;

        bool jugando = juego == null || juego.Estado == EstadoJuego.Jugando;
        ZonaObjetivo meta = jugando ? objetivos.ObjetivoMasCercano(auto.position) : null;

        Mostrar(meta != null);
        if (meta == null) return;

        float escala = transform.parent != null ? Mathf.Max(0.0001f, transform.parent.lossyScale.x) : 1f;

        Vector3 hacia = meta.PuntoMeta - auto.position;
        hacia.y = 0f;
        if (hacia.sqrMagnitude > 0.01f)
        {
            hacia.Normalize();
            direccion = Vector3.Slerp(direccion, hacia, 1f - Mathf.Exp(-suavizadoGiro * Time.deltaTime));
            if (direccion.sqrMagnitude < 0.0001f) direccion = hacia;
            direccion.Normalize();
        }

        float subeBaja = Mathf.Sin(Time.time * 3f) * oscilacion * escala;
        Vector3 pos = auto.position + direccion * (radioOrbita * escala) + Vector3.up * (altura * escala + subeBaja);
        transform.SetPositionAndRotation(pos, Quaternion.LookRotation(direccion, Vector3.up));
    }

    void Mostrar(bool si)
    {
        if (si == visible) return;
        visible = si;
        foreach (var r in renderers)
            if (r != null) r.enabled = si;
    }
}
