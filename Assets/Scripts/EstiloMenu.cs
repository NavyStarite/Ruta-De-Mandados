using UnityEngine;

public static class EstiloMenu
{
    public static float W { get; private set; }
    public static float H { get; private set; }

    public static GUIStyle Titulo, Subtitulo, Texto, TextoCentro, Boton;
    static bool listo;

    public static readonly Color Dorado = new Color(1f, 0.85f, 0.2f);

    public static void Iniciar()
    {
        float s = Mathf.Max(0.5f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        W = Screen.width / s;
        H = Screen.height / s;

        if (listo) return;
        Titulo = new GUIStyle(GUI.skin.label)
        { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        Titulo.normal.textColor = Dorado;

        Subtitulo = new GUIStyle(GUI.skin.label)
        { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        Subtitulo.normal.textColor = Color.white;

        Texto = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true, richText = true };
        Texto.normal.textColor = Color.white;

        TextoCentro = new GUIStyle(Texto) { alignment = TextAnchor.MiddleCenter };

        Boton = new GUIStyle(GUI.skin.button) { fontSize = 28, fontStyle = FontStyle.Bold };
        listo = true;
    }

    public static void Caja(Rect r, Color c)
    {
        Color previo = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = previo;
    }

    public static bool BotonGrande(Rect r, string texto)
    {
        return GUI.Button(r, texto, Boton);
    }
}
