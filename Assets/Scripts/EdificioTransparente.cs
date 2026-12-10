using UnityEngine;

public class EdificioTransparente : MonoBehaviour
{
    [System.Serializable]
    public class ParRenderer
    {
        public Renderer renderer;
        public Material[] originales;
        public Material[] fantasmas;
    }

    public ParRenderer[] pares;

    [Range(0.05f, 1f)] public float alphaMinimo = 0.25f;
    public float velocidad = 4f;

    static MaterialPropertyBlock bloque;
    static readonly int IdBaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int IdColor = Shader.PropertyToID("_Color");

    Color[][] coloresBase;
    int[][] idsColor;
    int ultimoMarcado = -10;
    float alpha = 1f;
    bool fantasma;

    void Awake()
    {
        if (bloque == null) bloque = new MaterialPropertyBlock();
        if (pares == null) pares = new ParRenderer[0];

        coloresBase = new Color[pares.Length][];
        idsColor = new int[pares.Length][];
        for (int i = 0; i < pares.Length; i++)
        {
            var f = pares[i].fantasmas;
            coloresBase[i] = new Color[f.Length];
            idsColor[i] = new int[f.Length];
            for (int j = 0; j < f.Length; j++)
            {
                if (f[j] == null) continue;
                int id = f[j].HasProperty(IdBaseColor) ? IdBaseColor : IdColor;
                idsColor[i][j] = id;
                coloresBase[i][j] = f[j].HasProperty(id) ? f[j].GetColor(id) : Color.white;
            }
        }

        enabled = false;
    }

    public void Marcar()
    {
        ultimoMarcado = Time.frameCount;
        if (!enabled) enabled = true;
    }

    void Update()
    {
        bool marcado = Time.frameCount - ultimoMarcado <= 1;
        float meta = marcado ? alphaMinimo : 1f;
        alpha = Mathf.MoveTowards(alpha, meta, velocidad * Time.deltaTime);

        if (alpha < 0.999f)
        {
            if (!fantasma) CambiarMateriales(true);
            AplicarAlpha();
        }
        else
        {
            if (fantasma) CambiarMateriales(false);
            if (!marcado) enabled = false;
        }
    }

    void CambiarMateriales(bool aFantasma)
    {
        fantasma = aFantasma;
        foreach (var par in pares)
        {
            if (par.renderer == null) continue;
            par.renderer.sharedMaterials = aFantasma ? par.fantasmas : par.originales;
            if (!aFantasma)
                for (int j = 0; j < par.originales.Length; j++) par.renderer.SetPropertyBlock(null, j);
        }
    }

    void AplicarAlpha()
    {
        for (int i = 0; i < pares.Length; i++)
        {
            var r = pares[i].renderer;
            if (r == null) continue;

            for (int j = 0; j < pares[i].fantasmas.Length; j++)
            {
                if (pares[i].fantasmas[j] == null) continue;

                Color c = coloresBase[i][j];
                c.a *= alpha;
                bloque.Clear();
                bloque.SetColor(idsColor[i][j], c);
                r.SetPropertyBlock(bloque, j);
            }
        }
    }
}
