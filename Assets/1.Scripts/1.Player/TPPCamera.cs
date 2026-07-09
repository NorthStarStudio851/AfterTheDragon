using UnityEngine;
using UnityEngine.InputSystem;

public class TPPCamera : MonoBehaviour {

public Transform target;
public float distance = 5f;
public float height   = 1.7f;
public float sensivity= 0.12f;

private float yaw;
private float pitch;

void Start() 
{
Cursor.lockState = CursorLockMode.Locked;
}

void LateUpdate()
{
Vector2 delta = Mouse.current.delta.ReadValue();
yaw += delta.x * sensivity;
pitch -= delta.y * sensivity;
pitch = Mathf.Clamp(pitch, -35f, 60f);


Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
Vector3 pivot = target.position + Vector3.up * height;
transform.position = pivot - rot * Vector3.forward * distance;
transform.rotation = rot;
    
    }
}