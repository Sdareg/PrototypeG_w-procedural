using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// // Trying to immitate movement of white knuckles + ultrakill
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class UltrakillMovement : MonoBehaviour
{
    
    public const float GROUND_SPEED = 210f;
    public const float AIR_SPEED = 190f;
    public const float FRICTION = 8f;
    public const float AIR_CONTROL = 0.35f;
    public const float GRAVITY = 45f;
    public const float JUMP_FORCE = 30f;
    public const float COYOTE_TIME = 0.12f;
    public const float JUMP_BUFFER = 0.1f;
    public const float MAX_SLOPE_ANGLE = 47f;
    public const float WALL_RUN_SPEED = 220f;
    public const float DASH_FORCE = 350f;
    public const float SLIDE_SPEED = 270f;
    
    [Header("References")]
    public CharacterController controller;
    public Camera playerCamera;
    
    [Header("State")]
    public Vector3 velocity;
    public bool isGrounded;
    public bool isSliding;
    public bool isWallRunning;
    public float coyoteTimer;
    public float jumpBufferTimer;
    
    private PlayerInput _input;
    private InputAction _moveAction;
    private InputAction _jumpAction;
    private InputAction _dashAction;
    private InputAction _slideAction;
    
    void Awake()
    {
        controller = GetComponent<CharacterController>();
        _input = GetComponent<PlayerInput>();
        
        _moveAction = _input.actions["Move"];
        _jumpAction = _input.actions["Jump"];
        _dashAction = _input.actions["Dash"];
        _slideAction = _input.actions["Slide"];
        
        Physics.gravity = Vector3.zero;
        controller.slopeLimit = MAX_SLOPE_ANGLE;
        controller.skinWidth = 0.08f;
        controller.minMoveDistance = 0f;
    }
    
    void Update()
    {

        UpdateTimers();
        CheckGrounded();
        ApplyGravity();
        ProcessMovementInput();
        ApplyFriction();
        ProcessJump();
        ProcessSlide();
        ProcessDash();
        
        controller.Move(velocity * Time.deltaTime);
    }
    
    void UpdateTimers()
    {
        coyoteTimer -= Time.deltaTime;
        jumpBufferTimer -= Time.deltaTime;
        
        if (_jumpAction.WasPressedThisFrame())
            jumpBufferTimer = JUMP_BUFFER;
    }
    
    void CheckGrounded()
    {
        bool wasGrounded = isGrounded;
        isGrounded = controller.isGrounded;
        
        if (isGrounded && !wasGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
            coyoteTimer = COYOTE_TIME;
        }
        
        if (!isGrounded && wasGrounded)
            coyoteTimer = COYOTE_TIME;
    }
    
    void ApplyGravity()
    {
        if (!isGrounded)
            velocity.y -= GRAVITY * Time.deltaTime;
    }
    
    void ProcessMovementInput()
    {
        Vector2 input = _moveAction.ReadValue<Vector2>();
        Vector3 camForward = playerCamera.transform.forward;
        Vector3 camRight = playerCamera.transform.right;
        
        camForward.y = 0;
        camRight.y = 0;
        camForward.Normalize();
        camRight.Normalize();
        
        Vector3 moveDir = (camForward * input.y + camRight * input.x).normalized;
        
        if (moveDir.magnitude > 0.1f)
        {
            float maxSpeed = isGrounded ? GROUND_SPEED : AIR_SPEED;
            float acceleration = isGrounded ? 1f : AIR_CONTROL;
            
            velocity += moveDir * maxSpeed * acceleration * 10f * Time.deltaTime;
            
            Vector3 horizontalVel = new Vector3(velocity.x, 0, velocity.z);
            if (horizontalVel.magnitude > maxSpeed)
            {
                horizontalVel = horizontalVel.normalized * maxSpeed;
                velocity.x = horizontalVel.x;
                velocity.z = horizontalVel.z;
            }
        }
    }
    
    void ApplyFriction()
    {
        if (isGrounded && !isSliding)
        {
            velocity.x = Mathf.Lerp(velocity.x, 0, FRICTION * Time.deltaTime);
            velocity.z = Mathf.Lerp(velocity.z, 0, FRICTION * Time.deltaTime);
        }
    }
    
    void ProcessJump()
    {
        if (jumpBufferTimer > 0 && (isGrounded || coyoteTimer > 0))
        {
            velocity.y = JUMP_FORCE;
            jumpBufferTimer = 0;
            coyoteTimer = 0;
        }
    }
    
    void ProcessSlide()
    {
        if (_slideAction.IsPressed() && isGrounded)
        {
            isSliding = true;
            Vector3 horizontalVel = new Vector3(velocity.x, 0, velocity.z);
            
            if (horizontalVel.magnitude > 50f)
                velocity = horizontalVel.normalized * SLIDE_SPEED + Vector3.up * velocity.y;
        }
        else
        {
            isSliding = false;
        }
    }
    
    void ProcessDash()
    {
        if (_dashAction.WasPressedThisFrame())
        {
            Vector2 input = _moveAction.ReadValue<Vector2>();
            Vector3 camForward = playerCamera.transform.forward;
            Vector3 camRight = playerCamera.transform.right;
            
            camForward.y = 0;
            camRight.y = 0;
            camForward.Normalize();
            camRight.Normalize();
            
            Vector3 dashDir = (camForward * input.y + camRight * input.x).normalized;
            
            if (dashDir.magnitude < 0.1f)
                dashDir = transform.forward;
            
            velocity = dashDir * DASH_FORCE;
        }
    }
}