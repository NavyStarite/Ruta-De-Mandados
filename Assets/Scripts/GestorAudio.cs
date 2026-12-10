using UnityEngine;
using UnityEngine.SceneManagement;

public class GestorAudio : MonoBehaviour
{
    public AudioJuego datos;

    static GestorAudio instancia;

    AudioSource musica, motorIdle, motorAcel, efectos;
    AudioClip clipAceleracion;
    bool aceleracionRecortada;
    bool acelActiva;
    bool motorPausado;
    bool enMenu;
    float ultimaAdvertencia = -99f;
    float proximaBusquedaAuto;

    CarController auto;
    EntradaAuto entrada;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (instancia != null) return;
        var datos = Resources.Load<AudioJuego>("AudioJuego");
        if (datos == null)
        {
            Debug.LogWarning("[Audio] No encontré Resources/AudioJuego.asset: no habrá sonido. Ejecuta Tools > Setup > Ruta de Mandados > Fase 8 - Audio.");
            return;
        }
        var go = new GameObject("GestorAudio");
        DontDestroyOnLoad(go);
        var g = go.AddComponent<GestorAudio>();
        g.datos = datos;
        g.Iniciar();
    }

    AudioSource NuevaFuente(string nombre, bool bucle)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = bucle;
        s.spatialBlend = 0f;
        s.ignoreListenerPause = false;
        return s;
    }

    void Iniciar()
    {
        instancia = this;
        musica = NuevaFuente("Musica", true);
        motorIdle = NuevaFuente("Idle", true);
        motorAcel = NuevaFuente("Aceleracion", true);
        efectos = NuevaFuente("Efectos", false);

        motorIdle.clip = datos.motorIdle;
        PrepararAceleracion();

        EnlazarEscena();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += AlCargarEscena;
        FineManager.AlMultar += AlMultar;
        ColisionEdificios.AlChocarEdificio += AlChocar;
        GestorObjetivos.AlCompletarObjetivo += AlObjetivo;
        GestorObjetivos.AlTerminarRecorrido += AlVictoria;
        AvisoConductor.AlAparecerAviso += AlAviso;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        FineManager.AlMultar -= AlMultar;
        ColisionEdificios.AlChocarEdificio -= AlChocar;
        GestorObjetivos.AlCompletarObjetivo -= AlObjetivo;
        GestorObjetivos.AlTerminarRecorrido -= AlVictoria;
        AvisoConductor.AlAparecerAviso -= AlAviso;
    }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (datos == null) return;
        EnlazarEscena();
    }

    void EnlazarEscena()
    {
        auto = null;
        entrada = null;
        proximaBusquedaAuto = 0f;
        enMenu = SceneManager.GetActiveScene().name == MenuPausa.NombreEscenaMenu;

        acelActiva = false;
        motorAcel.Stop();
        motorIdle.Stop();
        motorIdle.volume = 0f;
        motorAcel.volume = 0f;
        motorPausado = false;

        PonerMusica(enMenu ? datos.musicaMenu : datos.musicaJuego);
    }

    void PonerMusica(AudioClip clip)
    {
        if (clip == null)
        {
            musica.Stop();
            musica.clip = null;
            return;
        }
        if (musica.clip == clip && musica.isPlaying) return;
        musica.clip = clip;
        musica.volume = 0f;
        musica.Play();
    }

    void PrepararAceleracion()
    {
        var original = datos.aceleracion;
        clipAceleracion = original;
        aceleracionRecortada = false;
        if (original == null) return;

        int inicio = Mathf.RoundToInt(Mathf.Max(0f, datos.inicioAceleracionSeg) * original.frequency);
        int restantes = original.samples - inicio;
        if (inicio <= 0 || restantes < original.frequency / 2) return;

        if (original.loadState != AudioDataLoadState.Loaded) original.LoadAudioData();
        var muestras = new float[restantes * original.channels];
        if (!original.GetData(muestras, inicio))
        {
            Debug.LogWarning("[Audio] No pude recortar \"" + original.name + "\" (¿Load Type = Decompress On Load?). Se usa completo.");
            return;
        }
        var recorte = AudioClip.Create(original.name + "_desde" + datos.inicioAceleracionSeg.ToString("0.#"), restantes, original.channels, original.frequency, false);
        recorte.SetData(muestras, 0);
        clipAceleracion = recorte;
        aceleracionRecortada = true;
    }

    void Update()
    {
        if (datos == null) return;
        BuscarAuto();
        ActualizarMotor();
        ActualizarMusica();
    }

    void BuscarAuto()
    {
        if (enMenu || auto != null || Time.unscaledTime < proximaBusquedaAuto) return;
        proximaBusquedaAuto = Time.unscaledTime + 0.5f;
        var go = GameObject.FindWithTag("Player");
        if (go == null) return;
        auto = go.GetComponent<CarController>();
        entrada = go.GetComponent<EntradaAuto>();
    }

    bool PartidaEnCurso
    {
        get
        {
            var gm = GameManager.Instancia;
            return !enMenu && gm != null && gm.Estado == EstadoJuego.Jugando;
        }
    }

    void ActualizarMotor()
    {
        bool congelado = Time.timeScale <= 0.0001f;
        if (congelado != motorPausado)
        {
            motorPausado = congelado;
            if (congelado) { motorIdle.Pause(); motorAcel.Pause(); }
            else { motorIdle.UnPause(); motorAcel.UnPause(); }
        }
        if (congelado) return;

        float dt = Time.unscaledDeltaTime;
        float paso = dt / Mathf.Max(0.02f, datos.fundidoMotor);
        bool activo = auto != null && PartidaEnCurso;

        float frac = 0f;
        bool acelerando = false;
        if (activo)
        {
            frac = Mathf.Clamp01(Mathf.Abs(auto.VelocidadKmh) / Mathf.Max(1f, auto.velocidadMaxKmh));
            float a = entrada != null ? entrada.Acelerador : 0f;

            acelerando = a > 0.1f || (a < -0.1f && auto.VelocidadAdelanteKmh <= 0.5f);
        }

        if (activo && datos.motorIdle != null)
        {
            if (!motorIdle.isPlaying) motorIdle.Play();
            float objetivo = acelerando ? 0f : datos.volumenMotor;
            motorIdle.volume = Mathf.MoveTowards(motorIdle.volume, objetivo, paso * datos.volumenMotor);
            motorIdle.pitch = 1f + frac * datos.pitchRalentiExtra;
        }
        else if (motorIdle.isPlaying)
        {
            motorIdle.volume = Mathf.MoveTowards(motorIdle.volume, 0f, paso * datos.volumenMotor);
            if (motorIdle.volume <= 0.001f) motorIdle.Stop();
        }

        if (activo && acelerando && clipAceleracion != null)
        {
            if (!acelActiva)
            {
                acelActiva = true;
                motorAcel.clip = clipAceleracion;
                motorAcel.volume = 0f;
                motorAcel.Play();
                if (!aceleracionRecortada && datos.inicioAceleracionSeg > 0f && datos.inicioAceleracionSeg < clipAceleracion.length)
                    motorAcel.time = datos.inicioAceleracionSeg;
            }
            motorAcel.volume = Mathf.MoveTowards(motorAcel.volume, datos.volumenMotor, paso * datos.volumenMotor);
        }
        else if (acelActiva)
        {
            motorAcel.volume = Mathf.MoveTowards(motorAcel.volume, 0f, paso * datos.volumenMotor);
            if (motorAcel.volume <= 0.001f) { motorAcel.Stop(); acelActiva = false; }
        }
        if (acelActiva) motorAcel.pitch = Mathf.Lerp(datos.pitchAceleracionMin, datos.pitchAceleracionMax, frac);
    }

    void ActualizarMusica()
    {
        if (musica.clip == null) return;
        float objetivo = datos.volumenMusica;
        var gm = GameManager.Instancia;
        if (!enMenu && gm != null && gm.Estado != EstadoJuego.Jugando) objetivo *= datos.musicaAlTerminar;
        if (MenuPausa.EnPausa) objetivo *= datos.musicaEnPausa;
        musica.volume = Mathf.MoveTowards(musica.volume, objetivo, Time.unscaledDeltaTime / Mathf.Max(0.05f, datos.fundidoMusica) * datos.volumenMusica);
    }

    void Efecto(AudioClip clip)
    {
        if (clip != null) efectos.PlayOneShot(clip, datos.volumenEfectos);
    }

    void AlMultar(TipoInfraccion tipo, float umas)
    {
        if (!PartidaEnCurso) return;
        Efecto(datos.multa);
    }

    void AlChocar() { Efecto(datos.choque); }
    void AlObjetivo(ZonaObjetivo zona) { Efecto(datos.objetivo); }
    void AlVictoria() { Efecto(datos.victoria); }

    void AlAviso(NivelAviso nivel)
    {
        if (nivel != NivelAviso.Advertencia) return;
        if (!PartidaEnCurso || Time.timeScale <= 0f) return;
        if (Time.unscaledTime - ultimaAdvertencia < datos.esperaAdvertencia) return;
        ultimaAdvertencia = Time.unscaledTime;
        Efecto(datos.advertencia);
    }
}
