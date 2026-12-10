using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum EstadoJuego { Jugando, GameOver, Terminado }

public class GameManager : MonoBehaviour
{
    public static GameManager Instancia { get; private set; }

    public CarController auto;
    public GestorObjetivos objetivos;

    public EstadoJuego Estado { get; private set; } = EstadoJuego.Jugando;
    public float TiempoPartida { get; private set; }

    public event Action<EstadoJuego> AlCambiarEstado;

    void Awake()
    {
        Instancia = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (auto == null)
        {
            var go = GameObject.FindWithTag("Player");
            if (go != null) auto = go.GetComponent<CarController>();
        }
        if (objetivos == null) objetivos = GestorObjetivos.Instancia;
    }

    void OnEnable()
    {
        ColisionEdificios.AlChocarEdificio += AlChocar;
        GestorObjetivos.AlTerminarRecorrido += AlTerminar;
    }

    void OnDisable()
    {
        ColisionEdificios.AlChocarEdificio -= AlChocar;
        GestorObjetivos.AlTerminarRecorrido -= AlTerminar;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    void Update()
    {
        if (Estado == EstadoJuego.Jugando) TiempoPartida += Time.deltaTime;

        if (PidioReiniciar()) Reiniciar();
    }

    static bool PidioReiniciar()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    void AlChocar() { Terminar(EstadoJuego.GameOver); }
    void AlTerminar() { Terminar(EstadoJuego.Terminado); }

    void Terminar(EstadoJuego nuevo)
    {
        if (Estado != EstadoJuego.Jugando) return;
        Estado = nuevo;

        if (auto != null) auto.Detener();
        if (objetivos != null) objetivos.Congelar();

        Debug.Log("[Juego] Estado: " + nuevo + " | Tiempo: " + TiempoPartida.ToString("0.0") + " s");
        if (AlCambiarEstado != null) AlCambiarEstado(nuevo);
    }

    public void Reiniciar()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
