using UnityEngine;

public class OcclusionCutout : MonoBehaviour
{
    public Transform auto;
    public LayerMask capasEdificios;

    public float alturaAuto = 2f;
    public float radioRayo = 0f;

    readonly RaycastHit[] impactos = new RaycastHit[32];

    void LateUpdate()
    {
        if (auto == null) return;

        float e = Mathf.Max(0.0001f, auto.lossyScale.x);
        Vector3 desde = auto.position + Vector3.up * (alturaAuto * e);
        Vector3 hacia = transform.position - desde;
        float distancia = hacia.magnitude;
        if (distancia < 0.001f) return;
        hacia /= distancia;

        int n;
        if (radioRayo > 0.0001f)
            n = Physics.SphereCastNonAlloc(desde, radioRayo * e, hacia, impactos, distancia, capasEdificios,
                                           QueryTriggerInteraction.Collide);
        else
            n = Physics.RaycastNonAlloc(desde, hacia, impactos, distancia, capasEdificios,
                                        QueryTriggerInteraction.Collide);

        for (int i = 0; i < n; i++)
        {
            var edificio = impactos[i].collider.GetComponentInParent<EdificioTransparente>();
            if (edificio != null) edificio.Marcar();
        }
    }

    void OnDrawGizmosSelected()
    {
        if (auto == null) return;
        float e = Mathf.Max(0.0001f, auto.lossyScale.x);
        Vector3 desde = auto.position + Vector3.up * (alturaAuto * e);
        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.8f);
        Gizmos.DrawLine(desde, transform.position);
        if (radioRayo > 0.0001f) Gizmos.DrawWireSphere(desde, radioRayo * e);
    }
}
