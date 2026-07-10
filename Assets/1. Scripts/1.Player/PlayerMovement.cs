using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public Transform cameraTransform;
    public float walkSpeed = 4f;
    public float sprintSpeed = 7f;
    public float jumpHeight = 1.2f;
    public float crouchSpeed = 2f;
    public float stealthSpeed = 2.8f;
    public float gravity = -9.81f;

    private CharacterController controller;
    private float verticalVelocity;
    private bool isCrouched;
    private bool autoRun;
    private Animator animator; 

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator   = GetComponentInChildren<Animator>();
    }

    // Update is called once per frame
    void Update()
    {
        
    Keyboard kb = Keyboard.current;

            // Movement reading
    float x = 0f;
    float z = 0f;
    if (kb.wKey.isPressed) z = 1f;
    if (kb.sKey.isPressed) z = -1f;
    if (kb.dKey.isPressed) x = 1f;
    if (kb.aKey.isPressed) x = -1f;

            //Auto Run ("= Key")
    if (kb.equalsKey.wasPressedThisFrame) autoRun = !autoRun;
    if (kb.sKey.isPressed) autoRun = false;
    if (kb.wKey.isPressed) autoRun = false;
    if (kb.aKey.isPressed) autoRun = false;
    if (kb.dKey.isPressed) autoRun = false;
    if (autoRun) z = 1f;

            //Crouch Mode
    if (kb.cKey.wasPressedThisFrame) SetCrouch(!isCrouched);
    if(kb.leftShiftKey.isPressed && isCrouched) SetCrouch(false);

            //Comportament changes
    bool freeLook = kb.leftAltKey.isPressed;
    bool aiming = Mouse.current.rightButton.isPressed;

        Vector3 forward;
        Vector3 right;

        if (freeLook)
        {
forward = transform.forward;
right = transform.right;
        }
        else 
        {
            forward = cameraTransform.forward;
            right   = cameraTransform.right;
        }

    forward.y = 0f;
    forward.Normalize();
    right.y = 0f;
    right.Normalize();

    Vector3 direction = (forward * z + right * x).normalized;

    //Head Rotation
    if((direction.magnitude > 0f || aiming) && !freeLook){
transform.rotation = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f);
    }

        //Speed Scales

    float speed;
    if (isCrouched) speed = crouchSpeed;
    else if (kb.leftCtrlKey.isPressed) speed = stealthSpeed;
    else if (kb.leftShiftKey.isPressed && z > 0f) speed = sprintSpeed;
    else speed = walkSpeed;


    //Gravity + Jump

if(controller.isGrounded)
{
    //Jumping
    verticalVelocity = -2f;

    if (kb.spaceKey.wasPressedThisFrame)
{
    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
    animator.SetTrigger("Jump");

        }
}
        else 
        {
            verticalVelocity += gravity * Time.deltaTime;                
        }
            //Final Movement
        Vector3 motion = direction * speed;
        motion.y = verticalVelocity;
        controller.Move(motion * Time.deltaTime);

//Animator
        animator.SetFloat("Speed", direction.magnitude * speed);
        animator.SetBool("Crouched", isCrouched);
    
    }

void SetCrouch(bool state)
{
    isCrouched = state;
    
}

}

