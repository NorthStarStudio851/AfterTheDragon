using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public Transform cameraTransform;
    public float walkSpeed = 4f;
    public float sprintSpeed = 7f;
    public float jumpHeight = 1.2f;
    public float gravity = -9.81f;

    private CharacterController controller;
    private float verticalVelocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
    }

    // Update is called once per frame
    void Update()
    {
        
    Keyboard kb = Keyboard.current;
    
    float x = 0f;
    float z = 0f;
    if (kb.wKey.isPressed) z = 1f;
    if (kb.sKey.isPressed) z = -1f;
    if (kb.dKey.isPressed) x = 1f;
    if (kb.aKey.isPressed) x = -1f;

    Vector3 camForward =  cameraTransform.forward;
    camForward.y = 0f;
    camForward.Normalize();
    Vector3 camRight = cameraTransform.right;
    camRight.y = 0f;
    camRight.Normalize();

    Vector3 direction = (camForward * z + camRight * x).normalized;

    if(direction.magnitude > 0f)
    {
            transform.rotation = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f);
    }
float speed =kb.leftShiftKey.isPressed ? sprintSpeed : walkSpeed;

if(controller.isGrounded)
{
    verticalVelocity = -2f;
    if (kb.spaceKey.wasPressedThisFrame)
     verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
}
        else 
        {
            verticalVelocity += gravity * Time.deltaTime;                
        }

        Vector3 motion = direction * speed;
        motion.y = verticalVelocity;
        controller.Move(motion * Time.deltaTime);
    }
}
