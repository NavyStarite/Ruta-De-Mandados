using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public static class Toques
{
    static readonly List<Vector2> lista = new List<Vector2>(10);
    static int cuadro = -1;

    public static IReadOnlyList<Vector2> Actuales
    {
        get
        {
            if (cuadro != Time.frameCount)
            {
                Leer();
                cuadro = Time.frameCount;
            }
            return lista;
        }
    }

    static void Leer()
    {
        lista.Clear();
#if ENABLE_INPUT_SYSTEM
        var pantalla = Touchscreen.current;
        if (pantalla != null)
        {
            var toques = pantalla.touches;
            for (int i = 0; i < toques.Count; i++)
                if (toques[i].isInProgress) lista.Add(toques[i].position.ReadValue());
        }
        if (lista.Count == 0 && Application.isEditor)
        {
            var raton = Mouse.current;
            if (raton != null && raton.leftButton.isPressed) lista.Add(raton.position.ReadValue());
        }
#else
        for (int i = 0; i < Input.touchCount; i++) lista.Add(Input.GetTouch(i).position);
        if (lista.Count == 0 && Application.isEditor && Input.GetMouseButton(0)) lista.Add(Input.mousePosition);
#endif
    }
}
