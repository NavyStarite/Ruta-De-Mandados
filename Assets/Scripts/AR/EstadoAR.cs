using UnityEngine;

public static class EstadoAR
{
    public static bool Colocando { get; set; }

    public static bool EsAR { get; set; }

    public static void Reiniciar()
    {
        Colocando = false;
        EsAR = false;
    }

    public static T Buscar<T>() where T : Object
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindFirstObjectByType<T>();
#else
        return Object.FindObjectOfType<T>();
#endif
    }
}
