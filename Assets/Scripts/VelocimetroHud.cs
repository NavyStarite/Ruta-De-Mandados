using UnityEngine;

public class VelocimetroHud : MonoBehaviour
{
    public CarController auto;
    public LimiteVelocidadAuto limite;

    [Header("Tamaño")]
    public float radioBase = 100f;
    public float margenBase = 16f;

    [Header("Colores")]
    public Color colorHexagono = new Color(1f, 0.82f, 0.05f);
    public Color colorCuadro = new Color(0.0f, 0.27f, 0.62f);
    public Color colorLimite = Color.black;
    public Color colorNormal = Color.white;
    public Color colorCerca = new Color(1f, 0.85f, 0.1f);
    public Color colorExceso = new Color(1f, 0.3f, 0.25f);

    static readonly Color Rotulo = new Color(0.8f, 0.88f, 1f);
    const float Raiz3 = 1.7320508f;

    Texture2D texturaHexagono;
    GUIStyle estiloTexto;

    void Awake()
    {
        if (auto == null) auto = GetComponent<CarController>();
        if (limite == null) limite = GetComponent<LimiteVelocidadAuto>();
    }

    void OnDestroy()
    {
        if (texturaHexagono != null) Destroy(texturaHexagono);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (auto == null || !auto.mostrarVelocimetro) return;

        if (texturaHexagono == null) texturaHexagono = CrearHexagono(512);
        if (estiloTexto == null)
        {
            estiloTexto = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0)
            };
        }

        float k = Screen.height / 720f;
        float R = radioBase * k;
        float anchoHex = 2f * R;
        float altoHex = Raiz3 * R;
        float m = margenBase * k;
        var hex = new Rect(m, m, anchoHex, altoHex);

        float S = 1.0f * R;
        var cuadro = new Rect(hex.x + (anchoHex - S) * 0.5f, hex.y + altoHex - 0.07f * R - S, S, S);

        GUI.DrawTexture(hex, texturaHexagono, ScaleMode.StretchToFill, true, 0f, colorHexagono, 0f, 0f);
        GUI.DrawTexture(cuadro, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0f, colorCuadro, 0f, 0f);

        bool hayLimite = limite != null && limite.HayLimite;
        string textoLimite = hayLimite ? Mathf.RoundToInt(limite.LimiteKmh).ToString() : "--";

        Color colorVel = colorNormal;
        if (hayLimite)
        {
            if (limite.Estado == EstadoVelocidad.Exceso) colorVel = colorExceso;
            else if (limite.Estado == EstadoVelocidad.Cerca) colorVel = colorCerca;
        }
        string textoVel = Mathf.RoundToInt(auto.VelocidadKmh).ToString();

        Texto(new Rect(hex.x, hex.y + 0.04f * R, anchoHex, 0.18f * R), "LÍMITE", 0.14f * R, colorLimite, k, false);
        Texto(new Rect(hex.x, hex.y + 0.20f * R, anchoHex, 0.46f * R), textoLimite, 0.42f * R, colorLimite, k, false);

        float x = cuadro.x, y = cuadro.y;
        Texto(new Rect(x, y + 0.08f * S, S, 0.62f * S), textoVel, 0.46f * S, colorVel, k, true);
        Texto(new Rect(x, y + 0.71f * S, S, 0.22f * S), "km/h", 0.16f * S, Rotulo, k, true);
    }

    void Texto(Rect r, string texto, float tamano, Color color, float k, bool conSombra)
    {
        estiloTexto.fontSize = Mathf.Max(8, Mathf.RoundToInt(tamano));

        if (conSombra)
        {
            float sombra = Mathf.Max(1f, 1.5f * k);
            estiloTexto.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + sombra, r.y + sombra, r.width, r.height), texto, estiloTexto);
        }
        estiloTexto.normal.textColor = color;
        GUI.Label(r, texto, estiloTexto);
    }

    static Texture2D CrearHexagono(int ancho)
    {
        float R = ancho * 0.5f;
        int alto = Mathf.CeilToInt(Raiz3 * R);
        float apotema = Raiz3 * 0.5f * R;
        float grosorBorde = ancho * 0.035f;

        var tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        var normales = new Vector2[6];
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.Deg2Rad * (30f + 60f * i);
            normales[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        var pix = new Color32[ancho * alto];
        for (int py = 0; py < alto; py++)
        {
            for (int px = 0; px < ancho; px++)
            {
                Vector2 p = new Vector2(px + 0.5f - R, py + 0.5f - alto * 0.5f);
                float d = float.NegativeInfinity;
                for (int i = 0; i < 6; i++) d = Mathf.Max(d, Vector2.Dot(p, normales[i]));

                float dentro = apotema - d;
                float alfa = Mathf.Clamp01(dentro + 0.5f);
                float t = Mathf.Clamp01((dentro - grosorBorde + 1f) * 0.5f);
                float g = Mathf.Lerp(0.72f, 1f, t);
                pix[py * ancho + px] = new Color(g, g, g, alfa);
            }
        }

        tex.SetPixels32(pix);
        tex.Apply(false, true);
        return tex;
    }
}
