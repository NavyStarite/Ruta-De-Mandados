using UnityEngine;

public class ColisionEdificios : MonoBehaviour
{
    public static event System.Action AlChocarEdificio;

    int capaEdificios;
    bool yaChoco;

    void Awake()
    {
        capaEdificios = LayerMask.NameToLayer("Edificios");
    }

    void OnCollisionEnter(Collision colision)
    {
        if (yaChoco || colision.gameObject.layer != capaEdificios) return;

        yaChoco = true;
        Debug.Log("[Juego] ¡Chocaste contra un edificio! (" + colision.gameObject.name + ")");

        var auto = GetComponent<CarController>();
        if (auto != null) auto.Detener();

        if (AlChocarEdificio != null) AlChocarEdificio();
    }

    public void Reiniciar()
    {
        yaChoco = false;
    }
}
