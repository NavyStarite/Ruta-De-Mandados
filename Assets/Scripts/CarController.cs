using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Velocidad (km/h del juego)")]
    public float velocidadMaxKmh = 80f;
    public float reversaMaxKmh = 15f;
    public float aceleracionKmhPorSeg = 25f;
    public float frenoKmhPorSeg = 70f;
    public float inerciaKmhPorSeg = 8f;

    [Header("Dirección")]
    public float radioGiroMin = 14f;
    public float radioGiroMax = 45f;
    public float agudezaGiro = 1.25f;
    public float giroMinimoKmh = 6f;
    public float agarreLateral = 8f;

    [Header("Calibración")]
    public float kEscalaKmh = 0.5f;

    [Header("Suelo")]
    public float distanciaRayo = 4f;
    public float alturaSobreSuelo = 0.02f;
    public float firmezaSuelo = 15f;

    [Header("Ruedas (solo visual)")]
    public Transform[] ruedasDelanteras;
    public Transform[] ruedasTraseras;
    public float radioRueda = 0.62f;
    public float anguloMaxRuedaDelantera = 30f;

    [Header("Depuración")]
    public bool mostrarVelocimetro = true;

    public float VelocidadKmh { get; private set; }

    public float VelocidadAdelanteKmh { get; private set; }

    public bool EnSuelo { get; private set; }

    Rigidbody rb;
    EntradaAuto entrada;
    int mascaraSuelo;
    bool detenido;
    bool avisoSinSuelo;

    float giroRuedas;
    float anguloVisual;
    Quaternion[] rotDelanteras;
    Quaternion[] rotTraseras;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        entrada = GetComponent<EntradaAuto>();
        mascaraSuelo = 1 << LayerMask.NameToLayer("Suelo");

        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        rb.maxAngularVelocity = 0f;
        rb.angularVelocity = Vector3.zero;

        rotDelanteras = GuardarRotaciones(ruedasDelanteras);
        rotTraseras = GuardarRotaciones(ruedasTraseras);
    }

    static Quaternion[] GuardarRotaciones(Transform[] ruedas)
    {
        if (ruedas == null) return new Quaternion[0];
        var r = new Quaternion[ruedas.Length];
        for (int i = 0; i < ruedas.Length; i++)
            r[i] = ruedas[i] != null ? ruedas[i].localRotation : Quaternion.identity;
        return r;
    }

    void FixedUpdate()
    {
        if (detenido) return;

        float dt = Time.fixedDeltaTime;
        float escala = Mathf.Max(0.0001f, transform.lossyScale.x);
        float aU = escala / (3.6f * kEscalaKmh);

        rb.angularVelocity = Vector3.zero;

        Vector3 vel = LeerVelocidad();
        Vector3 adelante = Plano(transform.forward);
        Vector3 derecha = Plano(transform.right);
        float vA = Vector3.Dot(vel, adelante);
        float vD = Vector3.Dot(vel, derecha);
        float vY = vel.y;

        RaycastHit hit;
        Vector3 origenRayo = rb.position + Vector3.up * escala;
        EnSuelo = Physics.Raycast(origenRayo, Vector3.down, out hit, distanciaRayo * escala,
                                  mascaraSuelo, QueryTriggerInteraction.Ignore);
        if (EnSuelo)
        {
            float objetivoY = hit.point.y + alturaSobreSuelo * escala;
            float tope = 40f * escala;
            vY = Mathf.Clamp((objetivoY - rb.position.y) * firmezaSuelo, -tope, tope);
            rb.useGravity = false;
        }
        else
        {
            rb.useGravity = true;
            if (!avisoSinSuelo && rb.position.y < -50f)
            {
                avisoSinSuelo = true;
                Debug.LogWarning("[Auto] No hay suelo debajo. ¿Streets tiene su MeshCollider en la capa Suelo?");
            }
        }

        float acel = entrada != null ? entrada.Acelerador : 0f;
        float freno = entrada != null ? entrada.Freno : 0f;
        float dir = entrada != null ? entrada.Direccion : 0f;

        float maxAdelante = velocidadMaxKmh * aU;
        float maxReversa = reversaMaxKmh * aU;

        if (EnSuelo)
        {
            float a = aceleracionKmhPorSeg * aU * dt;
            float f = frenoKmhPorSeg * aU * dt;
            float inercia = inerciaKmhPorSeg * aU * dt;

            if (freno > 0.01f)
            {
                vA = Mathf.MoveTowards(vA, 0f, f * freno);
            }
            else if (Mathf.Abs(acel) > 0.01f)
            {
                bool enContra = vA * acel < -0.05f * aU;
                if (enContra) vA = Mathf.MoveTowards(vA, 0f, f * Mathf.Abs(acel));
                else vA = Mathf.Clamp(vA + acel * a, -maxReversa, maxAdelante);
            }
            else
            {
                vA = Mathf.MoveTowards(vA, 0f, inercia);
            }

            vD = Mathf.Lerp(vD, 0f, 1f - Mathf.Exp(-agarreLateral * dt));

            float fraccion = Mathf.Clamp01(Mathf.Abs(vA) / Mathf.Max(0.01f, maxAdelante));
            float radio = Mathf.Lerp(radioGiroMin, radioGiroMax, fraccion) * escala / Mathf.Max(0.1f, agudezaGiro);

            float vGiro = vA;
            if (Mathf.Abs(acel) > 0.01f)
            {
                float minimo = giroMinimoKmh * aU;
                if (Mathf.Abs(vGiro) < minimo) vGiro = Mathf.Sign(acel) * minimo;
            }
            float gradosPorSeg = (vGiro / radio) * dir * Mathf.Rad2Deg;
            rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, gradosPorSeg * dt, 0f));
        }

        SetVelocidad(adelante * vA + derecha * vD + Vector3.up * vY);

        VelocidadAdelanteKmh = vA / aU;
        VelocidadKmh = Mathf.Sqrt(vA * vA + vD * vD) / aU;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float escala = Mathf.Max(0.0001f, transform.lossyScale.x);
        float aU = escala / (3.6f * kEscalaKmh);
        float vLocal = (VelocidadAdelanteKmh * aU) / escala;

        giroRuedas += (vLocal / radioRueda) * Mathf.Rad2Deg * dt;
        giroRuedas = Mathf.Repeat(giroRuedas, 360f);

        float dir = entrada != null ? entrada.Direccion : 0f;
        anguloVisual = Mathf.MoveTowards(anguloVisual, dir * anguloMaxRuedaDelantera, 240f * dt);

        AplicarRuedas(ruedasDelanteras, rotDelanteras, anguloVisual);
        AplicarRuedas(ruedasTraseras, rotTraseras, 0f);
    }

    void AplicarRuedas(Transform[] ruedas, Quaternion[] iniciales, float yaw)
    {
        if (ruedas == null) return;
        for (int i = 0; i < ruedas.Length && i < iniciales.Length; i++)
        {
            if (ruedas[i] == null) continue;

            ruedas[i].localRotation = Quaternion.Euler(0f, yaw, 0f) * iniciales[i] * Quaternion.Euler(giroRuedas, 0f, 0f);
        }
    }

    public void Detener()
    {
        detenido = true;
        SetVelocidad(Vector3.zero);
        VelocidadKmh = 0f;
        VelocidadAdelanteKmh = 0f;
    }

    public void Reanudar()
    {
        detenido = false;
    }

    static Vector3 Plano(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
    }

    Vector3 LeerVelocidad()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    void SetVelocidad(Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}
