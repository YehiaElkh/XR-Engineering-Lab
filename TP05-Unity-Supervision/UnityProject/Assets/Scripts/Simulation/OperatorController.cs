using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// ============================================================
// OperatorController.cs
// Rôle : déplacer l'opérateur (la caméra + l'AudioListener) dans l'arène
// pour pouvoir vérifier que le son 3D dépend de sa position.
//   W / S : avancer / reculer      A / D : se déplacer à gauche / droite
//   Q / E : tourner à gauche / droite
// Le script fonctionne avec le nouveau Input System ET l'ancien.
// ============================================================
public class OperatorController : MonoBehaviour
{
    public float moveSpeed = 4f;
    public float turnSpeedDegPerSec = 90f;
    public float arenaLimit = 9f;

    private float yaw;
    private float pitch;
    private float height;

    private void Start()
    {
        yaw = transform.eulerAngles.y;
        pitch = transform.eulerAngles.x;
        height = transform.position.y;
    }

    private void Update()
    {
        float forwardInput = 0f;
        float sideInput = 0f;
        float turnInput = 0f;

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.wKey.isPressed) forwardInput += 1f;
        if (keyboard.sKey.isPressed) forwardInput -= 1f;
        if (keyboard.dKey.isPressed) sideInput += 1f;
        if (keyboard.aKey.isPressed) sideInput -= 1f;
        if (keyboard.eKey.isPressed) turnInput += 1f;
        if (keyboard.qKey.isPressed) turnInput -= 1f;
#else
        if (Input.GetKey(KeyCode.W)) forwardInput += 1f;
        if (Input.GetKey(KeyCode.S)) forwardInput -= 1f;
        if (Input.GetKey(KeyCode.D)) sideInput += 1f;
        if (Input.GetKey(KeyCode.A)) sideInput -= 1f;
        if (Input.GetKey(KeyCode.E)) turnInput += 1f;
        if (Input.GetKey(KeyCode.Q)) turnInput -= 1f;
#endif

        yaw += turnInput * turnSpeedDegPerSec * Time.deltaTime;

        Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 move = (yawRotation * Vector3.forward) * forwardInput + (yawRotation * Vector3.right) * sideInput;
        Vector3 position = transform.position + move * moveSpeed * Time.deltaTime;
        position.x = Mathf.Clamp(position.x, -arenaLimit, arenaLimit);
        position.z = Mathf.Clamp(position.z, -arenaLimit, arenaLimit);
        position.y = height;

        transform.position = position;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }
}
