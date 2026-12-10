using UnityEngine;

[CreateAssetMenu(fileName = "TablaMultas", menuName = "Ruta de Mandados/Tabla de multas")]
public class TablaMultas : ScriptableObject
{
    [Header("Exceso de velocidad (UMAs, según cuánto se pasó del límite)")]
    public float umasExcesoHasta20 = 10f;
    public float umasExceso21a40 = 15f;
    public float umasExcesoMasDe40 = 20f;

    [Header("Semáforo en rojo (UMAs)")]
    public float umasSemaforoRojo = 10f;

    [Header("Circular sobre la banqueta (UMAs)")]
    public float umasBanqueta = 10f;

    [Header("Circular en sentido contrario (UMAs)")]
    public float umasSentidoContrario = 10f;

    [Header("Valor de la UMA")]
    public float valorUmaPesos = 117.31f;

    public float UmasPorExceso(int excesoKmh)
    {
        if (excesoKmh <= 20) return umasExcesoHasta20;
        if (excesoKmh <= 40) return umasExceso21a40;
        return umasExcesoMasDe40;
    }
}
