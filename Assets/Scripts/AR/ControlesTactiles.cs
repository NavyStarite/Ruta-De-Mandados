using System.Collections.Generic;
using UnityEngine;

public class ControlesTactiles : MonoBehaviour
{
    public bool mostrarEnEditor = true;

    [Header("General (unidades de 720 px de alto, igual que el resto de la interfaz)")]
    public float margen = 28f;
    public float separacion = 24f;
    public float tolerancia = 8f;
    [Range(0f, 1f)] public float opacidad = 0.5f;

    [Header("Freno (botón redondo con un cuadrado)")]
    public float tamanoFreno = 130f;

    [Header("Palanca de acelerador (arriba = adelante, abajo = reversa, centro = 0)")]
    public float anchoPalanca = 96f;
    public float altoPalanca = 290f;
    public float tamanoPerilla = 92f;
    public float retornoPalanca = 5f;
    [Range(0f, 0.4f)] public float zonaMuertaPalanca = 0.08f;
    public float agarrePalanca = 28f;

    [Header("Volante")]
    public float tamanoVolante = 230f;
    public float giroMaximoGrados = 120f;
    public float retornoGradosPorSeg = 450f;
    [Range(0.05f, 0.5f)] public float zonaMuerta = 0.25f;

    EntradaAuto entrada;
    bool freno;
    GUIStyle estilo;

    float palanca;
    bool palancaAgarrada;
    Vector2 ultimoToquePalanca;

    float angulo;
    bool agarrado;
    bool anguloValido;
    float ultimoAngulo;
    Vector2 ultimoToque;

    Texture2D texVolante, texFondo, texCapsula;

    void Start()
    {
        entrada = EstadoAR.Buscar<EntradaAuto>();
    }

    void OnDestroy()
    {
        if (texVolante != null) Destroy(texVolante);
        if (texFondo != null) Destroy(texFondo);
        if (texCapsula != null) Destroy(texCapsula);
    }

    bool Activo()
    {
        if (!(Application.isMobilePlatform || (Application.isEditor && mostrarEnEditor))) return false;
        var gm = GameManager.Instancia;
        return gm != null && gm.Estado == EstadoJuego.Jugando
               && !EstadoAR.Colocando && !MenuPausa.EnPausa && Time.timeScale > 0f;
    }

    void Disposicion(float W, float H, out Vector2 centroVolante, out Vector2 centroFreno, out Rect rPalanca)
    {
        float radio = tamanoVolante * 0.5f;
        centroVolante = new Vector2(margen + radio, H - margen - radio);

        rPalanca = new Rect(W - margen - anchoPalanca, H - margen - altoPalanca, anchoPalanca, altoPalanca);

        float rf = tamanoFreno * 0.5f;
        centroFreno = new Vector2(rPalanca.xMin - separacion - rf, H - margen - rf);
    }

    bool Dentro(Rect r, Vector2 p)
    {
        r.xMin -= tolerancia; r.yMin -= tolerancia; r.xMax += tolerancia; r.yMax += tolerancia;
        return r.Contains(p);
    }

    static Vector2 AImgui(Vector2 toque, float s)
    {
        return new Vector2(toque.x / s, (Screen.height - toque.y) / s);
    }

    void Update()
    {
        if (entrada == null)
        {
            entrada = EstadoAR.Buscar<EntradaAuto>();
            if (entrada == null) return;
        }

        freno = false;

        if (Activo())
        {
            float s = Mathf.Max(0.5f, Screen.height / 720f);
            float W = Screen.width / s, H = Screen.height / s;
            Vector2 centro, centroFreno;
            Rect rPalanca;
            Disposicion(W, H, out centro, out centroFreno, out rPalanca);

            var toques = Toques.Actuales;
            float rf = tamanoFreno * 0.5f + tolerancia;
            for (int i = 0; i < toques.Count; i++)
            {
                var q = AImgui(toques[i], s);
                if ((q - centroFreno).magnitude <= rf) freno = true;
            }
            ActualizarVolante(toques, s, centro);
            ActualizarPalanca(toques, s, rPalanca, centroFreno);
        }
        else
        {
            agarrado = false;
            palancaAgarrada = false;
        }

        if (!agarrado)
            angulo = Mathf.MoveTowards(angulo, 0f, retornoGradosPorSeg * Time.unscaledDeltaTime);
        if (!palancaAgarrada)
            palanca = Mathf.MoveTowards(palanca, 0f, retornoPalanca * Time.unscaledDeltaTime);

        float direccion = Mathf.Clamp(angulo / Mathf.Max(1f, giroMaximoGrados), -1f, 1f);
        entrada.PonerDireccion(direccion);
        entrada.PonerAcelerador(ValorPalanca());
        entrada.PonerFreno(freno ? 1f : 0f);
    }

    float ValorPalanca()
    {
        float m = Mathf.Abs(palanca);
        if (m <= zonaMuertaPalanca) return 0f;
        return Mathf.Sign(palanca) * Mathf.Clamp01((m - zonaMuertaPalanca) / (1f - zonaMuertaPalanca));
    }

    void ActualizarPalanca(IReadOnlyList<Vector2> toques, float s, Rect pista, Vector2 centroFreno)
    {
        float rf = tamanoFreno * 0.5f + tolerancia;
        float mitadRecorrido = Mathf.Max(1f, (pista.height - tamanoPerilla) * 0.5f);
        float yCentro = pista.center.y;

        Rect agarre = pista;
        agarre.xMin -= agarrePalanca; agarre.xMax += agarrePalanca;
        agarre.yMin -= tamanoPerilla * 0.5f; agarre.yMax += tamanoPerilla * 0.5f;

        bool encontrado = false;
        Vector2 elegido = Vector2.zero;
        float mejor = float.MaxValue;
        for (int i = 0; i < toques.Count; i++)
        {
            var q = AImgui(toques[i], s);
            if ((q - centroFreno).magnitude <= rf) continue;

            float d;
            if (palancaAgarrada)
            {
                d = (q - ultimoToquePalanca).magnitude;
                if (d > 140f) continue;
            }
            else
            {
                if (!agarre.Contains(q)) continue;
                d = Mathf.Abs(q.y - yCentro);
            }
            if (d < mejor) { mejor = d; elegido = q; encontrado = true; }
        }

        if (!encontrado)
        {
            palancaAgarrada = false;
            return;
        }

        palancaAgarrada = true;
        ultimoToquePalanca = elegido;

        palanca = Mathf.Clamp((yCentro - elegido.y) / mitadRecorrido, -1f, 1f);
    }

    void ActualizarVolante(IReadOnlyList<Vector2> toques, float s, Vector2 centro)
    {
        float radio = tamanoVolante * 0.5f;

        bool encontrado = false;
        Vector2 elegido = Vector2.zero;
        float mejor = float.MaxValue;
        for (int i = 0; i < toques.Count; i++)
        {
            var q = AImgui(toques[i], s);
            float d = agarrado ? (q - ultimoToque).magnitude : (q - centro).magnitude;
            float limite = agarrado ? radio * 1.5f : radio * 1.15f;
            if (d <= limite && d < mejor)
            {
                mejor = d;
                elegido = q;
                encontrado = true;
            }
        }

        if (!encontrado)
        {
            agarrado = false;
            return;
        }

        if (!agarrado)
        {
            agarrado = true;
            anguloValido = false;
        }

        Vector2 v = elegido - centro;
        if (v.magnitude >= radio * zonaMuerta)
        {
            float ang = Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg;
            if (anguloValido)
            {
                float delta = Mathf.DeltaAngle(ultimoAngulo, ang);
                angulo = Mathf.Clamp(angulo + delta, -giroMaximoGrados, giroMaximoGrados);
            }
            ultimoAngulo = ang;
            anguloValido = true;
        }
        else
        {
            anguloValido = false;
        }
        ultimoToque = elegido;
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (!Activo()) return;

        EstiloMenu.Iniciar();
        GUI.depth = -100;
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label)
            { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        }
        if (texVolante == null) CrearTexturas();

        Vector2 centro, centroFreno;
        Rect rPalanca;
        Disposicion(EstiloMenu.W, EstiloMenu.H, out centro, out centroFreno, out rPalanca);

        DibujarVolante(centro);
        DibujarFreno(centroFreno);
        DibujarPalanca(rPalanca);
    }

    void DibujarFreno(Vector2 centro)
    {
        float d = tamanoFreno;
        var r = new Rect(centro.x - d * 0.5f, centro.y - d * 0.5f, d, d);
        Color previo = GUI.color;

        Color fondo = freno ? new Color(EstiloMenu.Dorado.r, EstiloMenu.Dorado.g, EstiloMenu.Dorado.b, 0.85f)
                            : new Color(0.05f, 0.05f, 0.08f, opacidad + 0.15f);
        GUI.color = fondo;
        GUI.DrawTexture(r, texFondo);

        float lado = d * 0.36f;
        var cuadro = new Rect(centro.x - lado * 0.5f, centro.y - lado * 0.5f, lado, lado);
        EstiloMenu.Caja(cuadro, freno ? Color.black : new Color(1f, 1f, 1f, 0.9f));

        GUI.color = previo;
    }

    void DibujarPalanca(Rect pista)
    {
        Color previo = GUI.color;

        GUI.color = new Color(0.05f, 0.05f, 0.08f, opacidad * (palancaAgarrada ? 0.9f : 0.7f) + 0.1f);
        GUI.DrawTexture(pista, texCapsula, ScaleMode.StretchToFill, true);

        float yCentro = pista.center.y;
        float mitadRecorrido = (pista.height - tamanoPerilla) * 0.5f;

        EstiloMenu.Caja(new Rect(pista.xMin + 14f, yCentro - 1.5f, pista.width - 28f, 3f), new Color(1f, 1f, 1f, 0.45f));

        estilo.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
        GUI.Label(new Rect(pista.xMin, pista.yMin + 6f, pista.width, 22f), "+", estilo);
        GUI.Label(new Rect(pista.xMin, pista.yMax - 28f, pista.width, 22f), "REV", estilo);

        float py = yCentro - palanca * mitadRecorrido;
        var perilla = new Rect(pista.center.x - tamanoPerilla * 0.5f, py - tamanoPerilla * 0.5f, tamanoPerilla, tamanoPerilla);
        GUI.color = palancaAgarrada ? new Color(1f, 0.95f, 0.75f, 0.95f)
                                    : new Color(1f, 1f, 1f, 0.4f + opacidad * 0.5f);
        GUI.DrawTexture(perilla, texFondo);

        float v = ValorPalanca();
        if (Mathf.Abs(v) > 0.001f)
        {
            GUI.color = v > 0f ? new Color(EstiloMenu.Dorado.r, EstiloMenu.Dorado.g, EstiloMenu.Dorado.b, 0.95f)
                               : new Color(1f, 0.45f, 0.35f, 0.95f);
            float lado = tamanoPerilla * 0.38f;
            GUI.DrawTexture(new Rect(perilla.center.x - lado * 0.5f, perilla.center.y - lado * 0.5f, lado, lado), texFondo);
        }

        GUI.color = previo;
    }

    void DibujarVolante(Vector2 centro)
    {
        float lado = tamanoVolante;
        var r = new Rect(centro.x - lado * 0.5f, centro.y - lado * 0.5f, lado, lado);
        Color previo = GUI.color;
        Matrix4x4 matriz = GUI.matrix;

        GUI.color = new Color(0.05f, 0.05f, 0.08f, opacidad * (agarrado ? 0.9f : 0.7f));
        GUI.DrawTexture(r, texFondo);

        GUI.matrix = matriz
                     * Matrix4x4.TRS(new Vector3(centro.x, centro.y, 0f), Quaternion.Euler(0f, 0f, angulo), Vector3.one)
                     * Matrix4x4.TRS(new Vector3(-centro.x, -centro.y, 0f), Quaternion.identity, Vector3.one);
        GUI.color = agarrado ? new Color(1f, 0.95f, 0.75f, 0.95f) : new Color(1f, 1f, 1f, 0.4f + opacidad * 0.5f);
        GUI.DrawTexture(r, texVolante);

        GUI.matrix = matriz;
        GUI.color = previo;
    }

    void CrearTexturas()
    {
        texVolante = CrearVolante(256);
        texFondo = CrearDisco(128);
        texCapsula = CrearCapsula(64, 192);
    }

    static Texture2D CrearCapsula(int ancho, int alto)
    {
        var tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        var px = new Color32[ancho * alto];
        float r = ancho * 0.5f - 1.5f;
        float cx = (ancho - 1) * 0.5f;
        float yMin = ancho * 0.5f, yMax = alto - ancho * 0.5f;
        for (int y = 0; y < alto; y++)
            for (int x = 0; x < ancho; x++)
            {
                float cy = Mathf.Clamp(y, yMin, yMax);
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                byte a = (byte)(255f * Mathf.Clamp01(r - d));
                px[y * ancho + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    static Texture2D CrearDisco(int n)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color32[n * n];
        float c = (n - 1) * 0.5f, R = n * 0.5f - 1.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                byte a = (byte)(255f * Mathf.Clamp01(R - d));
                px[y * n + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    static Texture2D CrearVolante(int n)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color32[n * n];
        float c = (n - 1) * 0.5f, R = n * 0.5f - 2f;
        float aro = 0.18f * R;
        float radioCubo = 0.24f * R;
        float mitadRayo = 0.075f * R;
        float[] rayos = { 90f, 270f, 180f };

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = x - c, dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 0f;

                float aAro = Mathf.Clamp01(R - d) * Mathf.Clamp01(d - (R - aro));
                a = Mathf.Max(a, aAro);

                a = Mathf.Max(a, Mathf.Clamp01(radioCubo - d));

                for (int k = 0; k < rayos.Length; k++)
                {
                    float t = rayos[k] * Mathf.Deg2Rad;
                    float sx = Mathf.Sin(t), sy = Mathf.Cos(t);
                    float along = dx * sx + dy * sy;
                    float perp = Mathf.Abs(dx * sy - dy * sx);
                    if (along > 0f && along < R - aro * 0.5f)
                        a = Mathf.Max(a, Mathf.Clamp01(mitadRayo - perp));
                }

                bool marca = false;
                if (d > R - aro && d <= R)
                {
                    float angDeg = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                    marca = Mathf.Abs(angDeg) < 7f;
                }

                Color32 col = marca ? new Color32(255, 200, 40, 255) : new Color32(255, 255, 255, 255);
                col.a = (byte)(255f * Mathf.Clamp01(a));
                px[y * n + x] = col;
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }
}
