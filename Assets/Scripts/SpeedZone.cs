using System.Collections.Generic;
using UnityEngine;

public enum TipoZonaVelocidad { Calle, Avenida, Escolar }

[RequireComponent(typeof(BoxCollider))]
public class SpeedZone : MonoBehaviour
{
    public TipoZonaVelocidad tipo = TipoZonaVelocidad.Calle;

    public float limiteKmh = 40f;

    public int prioridad = 0;

    public static readonly List<SpeedZone> Todas = new List<SpeedZone>();

    BoxCollider caja;

    public string Nombre
    {
        get
        {
            switch (tipo)
            {
                case TipoZonaVelocidad.Avenida: return "Avenida";
                case TipoZonaVelocidad.Escolar: return "Zona escolar";
                default: return "Calle";
            }
        }
    }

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

        Color color;
        switch (tipo)
        {
            case TipoZonaVelocidad.Avenida: color = new Color(1f, 0.6f, 0.1f); break;
            case TipoZonaVelocidad.Escolar: color = new Color(1f, 0.25f, 0.25f); break;
            default: color = new Color(0.3f, 0.7f, 1f); break;
        }

        Gizmos.matrix = transform.localToWorldMatrix;
        Vector3 centro = new Vector3(c.center.x, 0f, c.center.z);
        Vector3 tam = new Vector3(c.size.x, 0.2f, c.size.z);
        Gizmos.color = new Color(color.r, color.g, color.b, 0.12f);
        Gizmos.DrawCube(centro, tam);
        Gizmos.color = color;
        Gizmos.DrawWireCube(centro, tam);
    }
}
