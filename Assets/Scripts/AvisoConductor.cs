using System.Collections.Generic;
using UnityEngine;

public enum NivelAviso { Advertencia, Peligro }

public class AvisoConductor : MonoBehaviour
{
    static AvisoConductor instancia;

    public static event System.Action<NivelAviso> AlAparecerAviso;

    public static AvisoConductor Instancia
    {
        get
        {
            if (instancia == null)
            {
#if UNITY_2023_1_OR_NEWER
                instancia = FindAnyObjectByType<AvisoConductor>();
#else
                instancia = FindObjectOfType<AvisoConductor>();
#endif
                if (instancia == null)
                    instancia = new GameObject("AvisoConductor").AddComponent<AvisoConductor>();
            }
            return instancia;
        }
    }

    [Header("Posición y tamaño (píxeles a 720 de alto; escala con la pantalla)")]
    public float posicionY = 100f;
    public float altoAviso = 46f;
    public int tamanoLetra = 24;
    public int maximoSimultaneos = 3;

    [Header("Colores")]
    public Color fondoAdvertencia = new Color(1f, 0.82f, 0.05f);
    public Color textoAdvertencia = Color.black;
    public Color fondoPeligro = new Color(0.85f, 0.14f, 0.12f);
    public Color textoPeligro = Color.white;

    class Aviso
    {
        public string texto;
        public NivelAviso nivel;
        public float vence;
        public float alfa;
    }

    readonly List<Aviso> avisos = new List<Aviso>();
    GUIStyle estiloTexto, estiloIcono;

    void Awake()
    {
        if (instancia == null) instancia = this;
    }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    public void Mostrar(string texto, NivelAviso nivel, float duracion = 2.5f)
    {
        if (string.IsNullOrEmpty(texto)) return;
        float vence = Time.unscaledTime + Mathf.Max(0.05f, duracion);

        for (int i = 0; i < avisos.Count; i++)
        {
            if (avisos[i].texto != texto) continue;
            avisos[i].nivel = nivel;
            avisos[i].vence = vence;
            return;
        }

        avisos.Add(new Aviso { texto = texto, nivel = nivel, vence = vence, alfa = 0f });
        while (avisos.Count > Mathf.Max(1, maximoSimultaneos)) avisos.RemoveAt(0);
        if (AlAparecerAviso != null) AlAparecerAviso(nivel);
    }

    public void Ocultar(string texto)
    {
        for (int i = 0; i < avisos.Count; i++)
            if (avisos[i].texto == texto) avisos[i].vence = 0f;
    }

    public void OcultarTodos()
    {
        for (int i = 0; i < avisos.Count; i++) avisos[i].vence = 0f;
    }

    void Update()
    {
        float ahora = Time.unscaledTime;
        float paso = Time.unscaledDeltaTime / 0.15f;

        for (int i = avisos.Count - 1; i >= 0; i--)
        {
            var a = avisos[i];
            bool activo = ahora < a.vence;
            a.alfa = Mathf.MoveTowards(a.alfa, activo ? 1f : 0f, paso);
            if (!activo && a.alfa <= 0f) avisos.RemoveAt(i);
        }
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (avisos.Count == 0) return;

        var juego = GameManager.Instancia;
        if (juego != null && juego.Estado != EstadoJuego.Jugando) return;

        if (estiloTexto == null)
        {
            estiloTexto = new GUIStyle(GUI.skin.label)
            { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            estiloIcono = new GUIStyle(estiloTexto);
        }
        estiloTexto.fontSize = tamanoLetra;
        estiloIcono.fontSize = Mathf.RoundToInt(tamanoLetra * 1.3f);

        Matrix4x4 matrizPrevia = GUI.matrix;
        Color colorPrevio = GUI.color;

        float s = Mathf.Max(0.5f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float W = Screen.width / s;

        float y = posicionY;
        for (int i = 0; i < avisos.Count; i++)
        {
            var a = avisos[i];
            bool peligro = a.nivel == NivelAviso.Peligro;
            Color fondo = peligro ? fondoPeligro : fondoAdvertencia;
            Color letra = peligro ? textoPeligro : textoAdvertencia;
            float pulso = peligro ? 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 10f) : 1f;

            float anchoTexto = estiloTexto.CalcSize(new GUIContent(a.texto)).x;
            float ancho = altoAviso + anchoTexto + 36f;
            var r = new Rect(W * 0.5f - ancho * 0.5f, y, ancho, altoAviso);

            Caja(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), new Color(0f, 0f, 0f, 0.75f * a.alfa));
            Caja(r, new Color(fondo.r * pulso, fondo.g * pulso, fondo.b * pulso, a.alfa));
            var icono = new Rect(r.x, r.y, altoAviso, altoAviso);
            Caja(icono, new Color(0f, 0f, 0f, 0.22f * a.alfa));

            estiloIcono.normal.textColor = new Color(letra.r, letra.g, letra.b, a.alfa);
            GUI.Label(icono, "!", estiloIcono);

            estiloTexto.normal.textColor = new Color(letra.r, letra.g, letra.b, a.alfa);
            GUI.Label(new Rect(r.x + altoAviso, r.y, r.width - altoAviso, r.height), a.texto, estiloTexto);

            y += altoAviso + 10f;
        }

        GUI.matrix = matrizPrevia;
        GUI.color = colorPrevio;
    }

    static void Caja(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
