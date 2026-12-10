using UnityEngine;

public class HudObjetivos : MonoBehaviour
{
    public GestorObjetivos objetivos;
    public GameManager juego;

    GUIStyle estTitulo, estFila, estCentro, estGrande, estBoton;
    bool estilosListos;

    void Start()
    {
        if (objetivos == null) objetivos = GestorObjetivos.Instancia;
        if (juego == null) juego = GameManager.Instancia;
    }

    void OnGUI()
    {
        if (objetivos == null) return;

        float s = Mathf.Max(0.5f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float W = Screen.width / s;
        float H = Screen.height / s;

        CrearEstilos();
        DibujarLista(W);
        DibujarTiempoYAviso(W);
        DibujarProgreso(W, H);
        DibujarMultas();
        DibujarFin(W, H);
    }

    void DibujarLista(float W)
    {
        var zonas = objetivos.Zonas;
        float ancho = 300f;
        float alto = 56f + zonas.Count * 32f;
        var panel = new Rect(W - ancho - 16f, 16f, ancho, alto);
        Caja(panel, new Color(0f, 0f, 0f, 0.55f));

        GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, ancho - 28f, 34f),
                  "Mandados  " + objetivos.TiendasCompletadas + "/" + objetivos.TotalTiendas, estTitulo);

        for (int i = 0; i < zonas.Count; i++)
        {
            var z = zonas[i];
            string marca;
            Color color;
            switch (z.Estado)
            {
                case EstadoObjetivo.Completado:
                    marca = "[X]"; color = new Color(0.45f, 1f, 0.5f); break;
                case EstadoObjetivo.Bloqueado:
                    marca = "[--]"; color = new Color(0.65f, 0.65f, 0.65f); break;
                default:
                    marca = "[  ]"; color = Color.white; break;
            }

            string texto = marca + " " + z.nombre;
            if (z.Estado == EstadoObjetivo.Bloqueado) texto += " (al final)";

            estFila.normal.textColor = color;
            GUI.Label(new Rect(panel.x + 14f, panel.y + 48f + i * 32f, ancho - 28f, 30f), texto, estFila);
        }
    }

    void DibujarTiempoYAviso(float W)
    {
        if (juego == null) return;

        float t = juego.TiempoPartida;
        string reloj = string.Format("{0:00}:{1:00}", Mathf.FloorToInt(t / 60f), Mathf.FloorToInt(t % 60f));
        estCentro.normal.textColor = Color.white;
        GUI.Label(new Rect(W * 0.5f - 100f, 12f, 200f, 34f), "Tiempo " + reloj, estCentro);

        if (juego.Estado == EstadoJuego.Jugando && objetivos.Casa != null &&
            objetivos.Casa.Estado == EstadoObjetivo.Pendiente)
        {
            var aviso = new Rect(W * 0.5f - 220f, 52f, 440f, 40f);
            Caja(aviso, new Color(0.1f, 0.45f, 0.15f, 0.85f));
            estCentro.normal.textColor = Color.white;
            GUI.Label(aviso, "¡Todo listo! Regresa a casa", estCentro);
        }
    }

    void DibujarProgreso(float W, float H)
    {
        if (juego != null && juego.Estado != EstadoJuego.Jugando) return;

        foreach (var z in objetivos.Zonas)
        {
            if (z.Estado != EstadoObjetivo.Pendiente || !z.AutoDentro) continue;

            float ancho = 380f;
            var fondo = new Rect(W * 0.5f - ancho * 0.5f, H - 80f, ancho, 26f);
            Caja(new Rect(fondo.x - 4f, fondo.y - 4f, fondo.width + 8f, fondo.height + 8f), new Color(0f, 0f, 0f, 0.6f));
            Caja(new Rect(fondo.x, fondo.y, fondo.width * z.Progreso, fondo.height), new Color(1f, 0.85f, 0.2f, 1f));

            estCentro.normal.textColor = Color.white;
            GUI.Label(new Rect(fondo.x, fondo.y - 40f, fondo.width, 34f),
                      z.nombre + ": quédate " + Mathf.CeilToInt(z.SegundosRestantes) + " s", estCentro);
            return;
        }
    }

    void DibujarMultas()
    {
        float total = FineManager.Existe ? FineManager.Instancia.TotalUmas : 0f;
        var r = new Rect(16f, 196f, 200f, 38f);
        Caja(r, new Color(0f, 0f, 0f, 0.55f));
        estFila.normal.textColor = total > 0f ? new Color(1f, 0.8f, 0.3f) : Color.white;
        GUI.Label(new Rect(r.x + 12f, r.y + 4f, r.width - 16f, r.height - 6f),
                  "Multas: " + FineManager.FormatoUmas(total) + " UMA", estFila);
    }

    void DibujarFin(float W, float H)
    {
        if (juego == null || juego.Estado == EstadoJuego.Jugando) return;

        Caja(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.7f));

        bool choco = juego.Estado == EstadoJuego.GameOver;
        estGrande.normal.textColor = choco ? new Color(1f, 0.4f, 0.35f) : new Color(0.5f, 1f, 0.55f);
        float y = H * 0.5f - 250f;
        GUI.Label(new Rect(0f, y, W, 70f), choco ? "¡Chocaste!" : "¡Recorrido completado!", estGrande);
        y += 72f;

        float t = juego.TiempoPartida;
        string reloj = string.Format("{0:00}:{1:00}", Mathf.FloorToInt(t / 60f), Mathf.FloorToInt(t % 60f));
        estCentro.normal.textColor = Color.white;
        GUI.Label(new Rect(0f, y, W, 34f),
                  "Mandados completados: " + objetivos.TiendasCompletadas + "/" + objetivos.TotalTiendas, estCentro);
        y += 34f;
        GUI.Label(new Rect(0f, y, W, 34f), "Tiempo: " + reloj, estCentro);
        y += 48f;

        var multas = FineManager.Existe ? FineManager.Instancia : null;
        estCentro.normal.textColor = new Color(1f, 0.85f, 0.2f);
        GUI.Label(new Rect(0f, y, W, 34f), "Multas", estCentro);
        y += 34f;

        estCentro.normal.textColor = Color.white;
        if (multas == null || multas.Registros.Count == 0)
        {
            GUI.Label(new Rect(0f, y, W, 34f),
                      choco ? "Sin multas, pero llama al mecánico... y a un médico." : "Sin multas. ¡Buen manejo!", estCentro);
            y += 34f;
        }
        else
        {
            foreach (TipoInfraccion tipo in System.Enum.GetValues(typeof(TipoInfraccion)))
            {
                int n = multas.Conteo(tipo);
                if (n == 0) continue;
                GUI.Label(new Rect(0f, y, W, 34f),
                          FineManager.NombreTipo(tipo) + ": " + n + (n == 1 ? " multa" : " multas") +
                          " = " + FineManager.FormatoUmas(multas.Subtotal(tipo)) + " UMA", estCentro);
                y += 34f;
            }
        }

        float totalUmas = multas != null ? multas.TotalUmas : 0f;
        float totalPesos = multas != null ? multas.TotalPesos : 0f;
        estCentro.normal.textColor = new Color(1f, 0.8f, 0.3f);
        GUI.Label(new Rect(0f, y + 6f, W, 34f),
                  "Total: " + FineManager.FormatoUmas(totalUmas) + " UMA  (" + FineManager.FormatoPesos(totalPesos) + ")", estCentro);
        y += 56f;

        if (choco && multas != null && multas.Registros.Count > 0)
        {
            estCentro.normal.textColor = Color.white;
            GUI.Label(new Rect(0f, y, W, 34f), "Mejor llama al mecánico... y a un médico.", estCentro);
            y += 34f;
        }

        if (GUI.Button(new Rect(W * 0.5f - 270f, y + 14f, 260f, 60f), "Reintentar", estBoton))
            juego.Reiniciar();
        if (GUI.Button(new Rect(W * 0.5f + 10f, y + 14f, 260f, 60f), "Menú principal", estBoton))
            MenuPausa.IrAlMenuPrincipal();
    }

    void CrearEstilos()
    {
        if (estilosListos) return;

        estTitulo = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = false };
        estTitulo.normal.textColor = Color.white;

        estFila = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = false };

        estCentro = new GUIStyle(GUI.skin.label)
        { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };

        estGrande = new GUIStyle(estCentro) { fontSize = 44 };

        estBoton = new GUIStyle(GUI.skin.button) { fontSize = 26 };

        estilosListos = true;
    }

    static void Caja(Rect r, Color c)
    {
        Color previo = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = previo;
    }
}
