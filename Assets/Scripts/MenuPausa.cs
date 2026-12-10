using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MenuPausa : MonoBehaviour
{
    public const string NombreEscenaMenu = "MenuPrincipal";

    public static bool EnPausa { get; private set; }

    public GameManager juego;

    enum Confirmar { Nada, Reiniciar, Menu }
    Confirmar pendiente = Confirmar.Nada;

    void Start()
    {
        EnPausa = false;
        if (juego == null) juego = GameManager.Instancia;
    }

    void OnDisable()
    {
        Soltar();
    }

    void OnDestroy()
    {
        Soltar();
    }

    void Soltar()
    {
        if (!EnPausa) return;
        EnPausa = false;
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (PidioPausa()) Alternar();
    }

    static bool PidioPausa()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
#endif
    }

    public void Alternar()
    {
        if (EnPausa)
        {
            if (pendiente != Confirmar.Nada) pendiente = Confirmar.Nada;
            else Reanudar();
        }
        else Pausar();
    }

    public void Pausar()
    {
        if (EnPausa) return;
        if (EstadoAR.Colocando) return;
        if (juego == null) juego = GameManager.Instancia;
        if (juego == null || juego.Estado != EstadoJuego.Jugando) return;

        EnPausa = true;
        pendiente = Confirmar.Nada;
        Time.timeScale = 0f;
    }

    public void Reanudar()
    {
        if (!EnPausa) return;
        EnPausa = false;
        pendiente = Confirmar.Nada;
        Time.timeScale = 1f;
    }

    public static void IrAlMenuPrincipal()
    {
        Time.timeScale = 1f;
        EnPausa = false;
        SceneManager.LoadScene(NombreEscenaMenu);
    }

    void OnGUI()
    {
        if (juego == null) return;

        EstiloMenu.Iniciar();
        GUI.depth = -1000;
        float W = EstiloMenu.W, H = EstiloMenu.H;

        if (!EnPausa)
        {
            if (juego.Estado == EstadoJuego.Jugando && !EstadoAR.Colocando &&
                EstiloMenu.BotonGrande(new Rect(W * 0.5f + 120f, 8f, 44f, 44f), "II"))
                Pausar();
            return;
        }

        EstiloMenu.Caja(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.7f));

        float ancho = 460f;
        var panel = new Rect(W * 0.5f - ancho * 0.5f, H * 0.5f - 210f, ancho, 420f);
        EstiloMenu.Caja(panel, new Color(0.08f, 0.1f, 0.14f, 0.95f));

        GUI.Label(new Rect(panel.x, panel.y + 20f, ancho, 70f), "Pausa", EstiloMenu.Titulo);

        if (pendiente != Confirmar.Nada)
        {
            string que = pendiente == Confirmar.Reiniciar ? "¿Reiniciar la partida?" : "¿Volver al menú principal?";
            GUI.Label(new Rect(panel.x + 30f, panel.y + 120f, ancho - 60f, 40f), que, EstiloMenu.TextoCentro);
            GUI.Label(new Rect(panel.x + 30f, panel.y + 160f, ancho - 60f, 60f), "Se perderá el avance de esta partida.", EstiloMenu.TextoCentro);

            if (EstiloMenu.BotonGrande(new Rect(panel.x + 30f, panel.y + 270f, 190f, 64f), "Sí"))
            {
                var accion = pendiente;
                pendiente = Confirmar.Nada;
                if (accion == Confirmar.Reiniciar) juego.Reiniciar();
                else IrAlMenuPrincipal();
            }
            if (EstiloMenu.BotonGrande(new Rect(panel.x + ancho - 220f, panel.y + 270f, 190f, 64f), "No"))
                pendiente = Confirmar.Nada;
            return;
        }

        float x = panel.x + 40f, w = ancho - 80f;
        if (EstiloMenu.BotonGrande(new Rect(x, panel.y + 120f, w, 64f), "Continuar")) Reanudar();
        if (EstiloMenu.BotonGrande(new Rect(x, panel.y + 200f, w, 64f), "Reiniciar")) pendiente = Confirmar.Reiniciar;
        if (EstiloMenu.BotonGrande(new Rect(x, panel.y + 280f, w, 64f), "Menú principal")) pendiente = Confirmar.Menu;

        GUI.Label(new Rect(panel.x, panel.y + 360f, ancho, 40f), "Esc o P para continuar", EstiloMenu.TextoCentro);
    }
}
