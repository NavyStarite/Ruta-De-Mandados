using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ZonaSentido : MonoBehaviour
{
    public SentidoCruce sentidoPermitido;

    public static readonly List<ZonaSentido> Todas = new List<ZonaSentido>();

    BoxCollider caja;

    public EjeVial Eje { get { return DetectorSemaforoRojo.EjeDe(sentidoPermitido); } }

    void OnEnable()
    {
        caja = GetComponent<BoxCollider>();
        if (!Todas.Contains(this)) Todas.Add(this);
    }

    void OnDisable()
    {
        Todas.Remove(this);
    }

    public bool Contiene(Vector3 puntoMundo)
    {
        if (caja == null) caja = GetComponent<BoxCollider>();
        Vector3 l = transform.InverseTransformPoint(puntoMundo) - caja.center;
        Vector3 m = caja.size * 0.5f;
        return Mathf.Abs(l.x) <= m.x && Mathf.Abs(l.y) <= m.y && Mathf.Abs(l.z) <= m.z;
    }

    void OnDrawGizmos()
    {
        var c = GetComponent<BoxCollider>();
        if (c == null) return;

        Color color = new Color(0.2f, 0.9f, 0.3f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Vector3 centro = new Vector3(c.center.x, 0f, c.center.z);
        Vector3 tam = new Vector3(c.size.x, 0.2f, c.size.z);
        Gizmos.color = new Color(color.r, color.g, color.b, 0.12f);
        Gizmos.DrawCube(centro, tam);
        Gizmos.color = color;
        Gizmos.DrawWireCube(centro, tam);

        Vector3 dir = DetectorSemaforoRojo.Direccion(sentidoPermitido);
        Vector3 lado = new Vector3(dir.z, 0f, -dir.x);
        float largo = Mathf.Max(Mathf.Abs(dir.x) * tam.x, Mathf.Abs(dir.z) * tam.z) * 0.4f;
        Vector3 punta = centro + dir * largo;
        Gizmos.DrawLine(centro - dir * largo, punta);
        Gizmos.DrawLine(punta, punta - dir * 3f + lado * 2f);
        Gizmos.DrawLine(punta, punta - dir * 3f - lado * 2f);
    }
}
