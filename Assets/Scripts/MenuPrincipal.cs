using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MenuPrincipal : MonoBehaviour
{
    public string nombreEscenaJuego = "";

    [TextArea(8, 20)]
    public string textoComoJugar =
        "<b>OBJETIVO</b>\n" +
        "Sal de tu casa, visita los 5 lugares (ferretería, lavandería, supermercado, puesto de tacos y tortillería) " +
        "en el orden que quieras y regresa a casa. En cada lugar entra al cilindro de luz y espera 5 segundos.\n\n" +
        "<b>CONTROLES</b>\n" +
        "W / S o flechas arriba y abajo: acelerar y reversa.   A / D o flechas izquierda y derecha: girar.\n" +
        "Espacio: freno.   Esc o P: pausa.   R: reiniciar.\n\n" +
        "<b>REGLAS Y MULTAS</b>\n" +
        "Exceso de velocidad (calles 40 km/h, avenidas 50, zona escolar 20): 10, 15 o 20 UMA según el exceso.\n" +
        "Pasarte un semáforo en rojo: 10 UMA.   Circular sobre la banqueta: 10 UMA.\n" +
        "Circular en sentido contrario en una avenida: 10 UMA.\n" +
        "Si chocas con un edificio, la partida termina.";

    enum Pantalla { Principal, ComoJugar }
    Pantalla pantalla = Pantalla.Principal;

    string escenaAR;
    bool hayAR;

    void Start()
    {
        Time.timeScale = 1f;

        string juego = nombreEscenaJuego;
        if (string.IsNullOrEmpty(juego) && SceneManager.sceneCountInBuildSettings > 1)
            juego = System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(1));
        escenaAR = string.IsNullOrEmpty(juego) ? "" : juego + "_AR";
        hayAR = !string.IsNullOrEmpty(escenaAR) && Application.CanStreamedLevelBeLoaded(escenaAR);
    }

    void Update()
    {
        if (!PidioAtras()) return;
        if (pantalla == Pantalla.ComoJugar) pantalla = Pantalla.Principal;
    }

    static bool PidioAtras()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    void Jugar()
    {
        if (!string.IsNullOrEmpty(nombreEscenaJuego)) SceneManager.LoadScene(nombreEscenaJuego);
        else SceneManager.LoadScene(1);
    }

    static bool PuedeSalir()
    {
        return Application.platform != RuntimePlatform.IPhonePlayer && Application.platform != RuntimePlatform.WebGLPlayer;
    }

    static void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnGUI()
    {
        EstiloMenu.Iniciar();
        float W = EstiloMenu.W, H = EstiloMenu.H;

        EstiloMenu.Caja(new Rect(0f, 0f, W, H), new Color(0.08f, 0.12f, 0.18f));
        EstiloMenu.Caja(new Rect(0f, H * 0.78f, W, H * 0.22f), new Color(0.2f, 0.2f, 0.22f));
        for (float x = 20f; x < W; x += 140f)
            EstiloMenu.Caja(new Rect(x, H * 0.78f + H * 0.11f - 4f, 70f, 8f), new Color(1f, 0.85f, 0.2f));

        GUI.Label(new Rect(0f, H * 0.10f, W, 80f), "Ruta de Mandados", EstiloMenu.Titulo);
        GUI.Label(new Rect(0f, H * 0.10f + 76f, W, 40f), "Simulador de manejo CDMX", EstiloMenu.Subtitulo);

        if (pantalla == Pantalla.Principal) DibujarPrincipal(W, H);
        else DibujarComoJugar(W, H);
    }

    void DibujarPrincipal(float W, float H)
    {
        float w = 360f, h = 60f, x = W * 0.5f - w * 0.5f, y = H * 0.38f;
        if (EstiloMenu.BotonGrande(new Rect(x, y, w, h), "Jugar")) Jugar();
        y += h + 12f;
        if (hayAR)
        {
            if (EstiloMenu.BotonGrande(new Rect(x, y, w, h), "Jugar en AR")) SceneManager.LoadScene(escenaAR);
            y += h + 12f;
        }
        if (EstiloMenu.BotonGrande(new Rect(x, y, w, h), "Cómo jugar")) pantalla = Pantalla.ComoJugar;
        y += h + 12f;
        if (PuedeSalir() && EstiloMenu.BotonGrande(new Rect(x, y, w, h), "Salir")) Salir();
    }

    void DibujarComoJugar(float W, float H)
    {
        float ancho = Mathf.Min(W - 60f, 980f);
        var panel = new Rect(W * 0.5f - ancho * 0.5f, 190f, ancho, H - 190f - 84f);
        EstiloMenu.Caja(panel, new Color(0f, 0f, 0f, 0.65f));
        GUI.Label(new Rect(panel.x + 24f, panel.y + 14f, panel.width - 48f, panel.height - 28f), textoComoJugar, EstiloMenu.Texto);

        if (EstiloMenu.BotonGrande(new Rect(W * 0.5f - 130f, panel.yMax + 12f, 260f, 60f), "Volver"))
            pantalla = Pantalla.Principal;
    }
}
