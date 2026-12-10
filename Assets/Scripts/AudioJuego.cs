using UnityEngine;

[CreateAssetMenu(fileName = "AudioJuego", menuName = "Ruta de Mandados/Audio del juego")]
public class AudioJuego : ScriptableObject
{
    [Header("Efectos (los llena la herramienta con los archivos de Assets/SFX)")]
    public AudioClip motorIdle;
    public AudioClip aceleracion;
    public AudioClip choque;
    public AudioClip multa;
    public AudioClip objetivo;
    public AudioClip victoria;
    public AudioClip advertencia;

    [Header("Música")]
    public AudioClip musicaJuego;
    public AudioClip musicaMenu;

    [Header("Volúmenes (0 a 1)")]
    [Range(0f, 1f)] public float volumenEfectos = 0.65f;
    [Range(0f, 1f)] public float volumenMotor = 0.45f;
    [Range(0f, 1f)] public float volumenMusica = 0.55f;

    [Header("Motor")]
    public float inicioAceleracionSeg = 3f;
    public float fundidoMotor = 0.25f;
    public float pitchAceleracionMin = 0.9f;
    public float pitchAceleracionMax = 1.25f;
    public float pitchRalentiExtra = 0.2f;

    [Header("Música")]
    public float fundidoMusica = 0.8f;
    [Range(0f, 1f)] public float musicaAlTerminar = 0.35f;
    [Range(0f, 1f)] public float musicaEnPausa = 0.5f;

    [Header("Avisos")]
    public float esperaAdvertencia = 1f;
}
