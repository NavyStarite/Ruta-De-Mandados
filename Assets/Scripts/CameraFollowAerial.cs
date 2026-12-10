using UnityEngine;

public class CameraFollowAerial : MonoBehaviour
{
    public Transform objetivo;
    public float altura = 55f;
    public float distanciaAtras = 35f;
    public float suavizado = 0.15f;

    Vector3 velocidad;

    void Start()
    {
        if (objetivo != null)
        {
            transform.position = PosicionDeseada();
            transform.rotation = RotacionFija();
        }
    }

    void LateUpdate()
    {
        if (objetivo == null) return;

        transform.position = Vector3.SmoothDamp(transform.position, PosicionDeseada(), ref velocidad, suavizado);
        transform.rotation = RotacionFija();
    }

    Vector3 PosicionDeseada()
    {
        return objetivo.position + new Vector3(0f, altura, -distanciaAtras);
    }

    Quaternion RotacionFija()
    {
        float inclinacion = Mathf.Atan2(altura, distanciaAtras) * Mathf.Rad2Deg;
        return Quaternion.Euler(inclinacion, 0f, 0f);
    }
}
