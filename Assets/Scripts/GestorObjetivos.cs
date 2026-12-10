using System;
using System.Collections.Generic;
using UnityEngine;

public class GestorObjetivos : MonoBehaviour
{
    public static GestorObjetivos Instancia { get; private set; }

    public static event Action<ZonaObjetivo> AlCompletarObjetivo;
    public static event Action AlDesbloquearCasa;
    public static event Action AlTerminarRecorrido;

    public readonly List<ZonaObjetivo> Zonas = new List<ZonaObjetivo>();

    readonly List<ZonaObjetivo> tiendas = new List<ZonaObjetivo>();

    public ZonaObjetivo Casa { get; private set; }
    public int TiendasCompletadas { get; private set; }
    public int TotalTiendas { get { return tiendas.Count; } }

    public bool TodasLasTiendasCompletas
    {
        get { return tiendas.Count > 0 && TiendasCompletadas >= tiendas.Count; }
    }

    void Awake()
    {
        Instancia = this;

        foreach (var z in GetComponentsInChildren<ZonaObjetivo>(true))
        {
            if (z.esCasa) Casa = z;
            else tiendas.Add(z);
        }

        Zonas.AddRange(tiendas);
        if (Casa != null) Zonas.Add(Casa);

        foreach (var z in Zonas) z.AlCompletar += ManejarCompletado;
    }

    void Start()
    {
        foreach (var t in tiendas) t.Establecer(EstadoObjetivo.Pendiente);
        if (Casa != null) Casa.Establecer(EstadoObjetivo.Bloqueado);
    }

    void OnDestroy()
    {
        foreach (var z in Zonas)
            if (z != null) z.AlCompletar -= ManejarCompletado;
        if (Instancia == this) Instancia = null;
    }

    void ManejarCompletado(ZonaObjetivo zona)
    {
        if (zona.esCasa)
        {
            Debug.Log("[Juego] ¡Llegaste a casa! Recorrido terminado.");
            if (AlTerminarRecorrido != null) AlTerminarRecorrido();
            return;
        }

        TiendasCompletadas++;
        Debug.Log("[Juego] Completado: " + zona.nombre + " (" + TiendasCompletadas + "/" + TotalTiendas + ")");
        if (AlCompletarObjetivo != null) AlCompletarObjetivo(zona);

        if (!TodasLasTiendasCompletas) return;

        if (Casa != null)
        {
            Casa.Establecer(EstadoObjetivo.Pendiente);
            if (AlDesbloquearCasa != null) AlDesbloquearCasa();
        }
        else if (AlTerminarRecorrido != null)
        {
            AlTerminarRecorrido();
        }
    }

    public ZonaObjetivo ObjetivoMasCercano(Vector3 desde)
    {
        ZonaObjetivo mejor = null;
        float mejorDist = float.MaxValue;

        foreach (var z in Zonas)
        {
            if (z == null || z.Estado != EstadoObjetivo.Pendiente) continue;

            Vector3 d = z.PuntoMeta - desde;
            d.y = 0f;
            float dist = d.sqrMagnitude;
            if (dist < mejorDist)
            {
                mejorDist = dist;
                mejor = z;
            }
        }
        return mejor;
    }

    public void Congelar()
    {
        foreach (var z in Zonas) z.enabled = false;
    }
}
