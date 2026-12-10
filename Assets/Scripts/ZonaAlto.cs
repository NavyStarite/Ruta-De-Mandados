using UnityEngine;

public enum SentidoCruce { MasX, MenosX, MasZ, MenosZ }
public enum RolZonaAlto { Entrada, Salida }

[RequireComponent(typeof(BoxCollider))]
public class ZonaAlto : MonoBehaviour
{
    public SentidoCruce sentido;
    public RolZonaAlto rol;
    public DetectorSemaforoRojo detector;

    void OnTriggerEnter(Collider otro)
    {
        var auto = otro.GetComponentInParent<CarController>();
        if (auto == null) return;

        if (detector == null) detector = DetectorSemaforoRojo.Instancia;
        if (detector != null) detector.AlTocar(this, auto);
    }

    void OnDrawGizmos()
    {
        var c = GetComponent<BoxCollider>();
        if (c == null) return;

        Color color = rol == RolZonaAlto.Entrada ? new Color(0.2f, 0.9f, 0.3f) : new Color(1f, 0.25f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Vector3 centro = new Vector3(c.center.x, 0f, c.center.z);
        Vector3 tam = new Vector3(c.size.x, 0.2f, c.size.z);
        Gizmos.color = new Color(color.r, color.g, color.b, 0.25f);
        Gizmos.DrawCube(centro, tam);
        Gizmos.color = color;
        Gizmos.DrawWireCube(centro, tam);
    }
}
