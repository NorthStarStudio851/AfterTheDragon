using UnityEngine;
using UnityEngine.InputSystem;

public class TPPCamera : MonoBehaviour {

public Transform target;
public float distance = 5f;
public float height   = 1.7f;
public float sensivity= 0.12f;
public float aimDistance = 2.5f;
public float aimShoulder = 0.8f;
public float aimFov = 40f;
public float normalFov = 60f;
public float aimSensivity = 0.05f;
public float zoomSpeed = 10f;

private float yaw;
private float pitch;
private Camera cam;
private float currentDistance;
private float currentShoulder;

void Start() 
{
Cursor.lockState = CursorLockMode.Locked;
cam = GetComponent<Camera>();
currentDistance = distance;
}

void LateUpdate()
{

    // Aim mode
bool aiming = Mouse.current.rightButton.isPressed;

    // When ALT is not pressed, the camera took the prewious position
if (Keyboard.current.leftAltKey.wasReleasedThisFrame)
{
yaw = target.eulerAngles.y;
}

    // Diffrent sensivity on aim mode
float sens =aiming ? aimSensivity : sensivity;

    //Mouse Rotation
Vector2 delta = Mouse.current.delta.ReadValue();
yaw += delta.x * sens;
pitch -= delta.y * sens;
pitch = Mathf.Clamp(pitch, -35f, 60f);

    //The Targets
float targetDistance = aiming ? aimDistance : distance;
float targetShoulder = aiming ? aimShoulder : 0f;
float targetFov      = aiming ? aimFov : normalFov;

       //Current Value of Running to targets
currentDistance = Mathf.Lerp(currentDistance, targetDistance, zoomSpeed * Time.deltaTime);
currentShoulder = Mathf.Lerp(currentShoulder, targetShoulder, zoomSpeed * Time.deltaTime);
cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, zoomSpeed * Time.deltaTime);

    //Camera Position
Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
Vector3 pivot = target.position + Vector3.up * height + rot * Vector3.right * currentShoulder;

transform.position = pivot - rot * Vector3.forward * currentDistance;
transform.rotation = rot;
    
    }
}