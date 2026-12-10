using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class EntradaAuto : MonoBehaviour
{
    public float Direccion { get; private set; }

    public float Acelerador { get; private set; }

    public float Freno { get; private set; }

    float tactilDireccion;
    float tactilAcelerador;
    float tactilFreno;

    public void PonerDireccion(float valor) { tactilDireccion = Mathf.Clamp(valor, -1f, 1f); }
    public void PonerAcelerador(float valor) { tactilAcelerador = Mathf.Clamp(valor, -1f, 1f); }
    public void PonerFreno(float valor) { tactilFreno = Mathf.Clamp01(valor); }

    void Update()
    {
        float h = 0f, v = 0f, f = 0f;

#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.leftArrowKey.isPressed || k.aKey.isPressed) h -= 1f;
            if (k.rightArrowKey.isPressed || k.dKey.isPressed) h += 1f;
            if (k.upArrowKey.isPressed || k.wKey.isPressed) v += 1f;
            if (k.downArrowKey.isPressed || k.sKey.isPressed) v -= 1f;
            if (k.spaceKey.isPressed) f = 1f;
        }
#else
        h = Input.GetAxisRaw("Horizontal");
        v = Input.GetAxisRaw("Vertical");
        f = Input.GetKey(KeyCode.Space) ? 1f : 0f;
#endif

        Direccion = Mathf.Abs(tactilDireccion) > Mathf.Abs(h) ? tactilDireccion : h;
        Acelerador = Mathf.Abs(tactilAcelerador) > Mathf.Abs(v) ? tactilAcelerador : v;
        Freno = Mathf.Max(f, tactilFreno);
    }
}
