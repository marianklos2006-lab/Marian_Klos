using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Керування персонажем Pixel Adventure.
/// Підтримує класичний платформерний режим і top-down режим для процедурного підземелля.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Рух персонажа")]
    [SerializeField] private float moveSpeed = 6.5f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private bool topDownMode;

    [Header("Перевірка землі (платформерний режим)")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.16f;
    [SerializeField] private LayerMask groundLayer = 1;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private float horizontalInput;
    private float verticalInput;
    private bool jumpRequested;
    private bool isGrounded;

    public float MoveSpeed => moveSpeed;
    public bool IsTopDownMode => topDownMode;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (topDownMode)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }
    }

    /// <summary>Оновлює характеристики після застосування ScriptableObject-покращень.</summary>
    public void SetMovementStats(float newMoveSpeed, float newJumpForce)
    {
        moveSpeed = Mathf.Max(0.1f, newMoveSpeed);
        jumpForce = Mathf.Max(0.1f, newJumpForce);
    }

    /// <summary>Вмикає вільний рух по двох осях для процедурного підземелля.</summary>
    public void SetTopDownMode(bool enabled)
    {
        topDownMode = enabled;
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();
        if (topDownMode && rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        ReadMovementInput();

        if (topDownMode)
        {
            Vector2 move = new Vector2(horizontalInput, verticalInput);
            if (move.sqrMagnitude > 1f)
                move.Normalize();

            if (move.x < -0.01f)
                spriteRenderer.flipX = true;
            else if (move.x > 0.01f)
                spriteRenderer.flipX = false;

            animator.SetBool("IsRunning", move.sqrMagnitude > 0.01f);
            animator.SetBool("IsJumping", false);
            return;
        }

        bool jumpPressed = ReadJumpInput();
        isGrounded = groundCheck != null &&
                     Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer) != null;

        if (jumpPressed && isGrounded)
            jumpRequested = true;

        if (horizontalInput < -0.01f)
            spriteRenderer.flipX = true;
        else if (horizontalInput > 0.01f)
            spriteRenderer.flipX = false;

        animator.SetBool("IsRunning", Mathf.Abs(horizontalInput) > 0.01f && isGrounded);
        animator.SetBool("IsJumping", !isGrounded);
    }

    private void ReadMovementInput()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        horizontalInput = 0f;
        verticalInput = 0f;

        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontalInput -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontalInput += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) verticalInput -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) verticalInput += 1f;
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            Vector2 stick = gamepad.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.04f)
            {
                horizontalInput = stick.x;
                verticalInput = stick.y;
            }
        }
#else
        horizontalInput = Input.GetAxisRaw("Horizontal");
        verticalInput = Input.GetAxisRaw("Vertical");
#endif
    }

    private bool ReadJumpInput()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        bool pressed = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
            pressed |= gamepad.buttonSouth.wasPressedThisFrame;
        return pressed;
#else
        return Input.GetButtonDown("Jump");
#endif
    }

    private void FixedUpdate()
    {
        if (topDownMode)
        {
            Vector2 direction = new Vector2(horizontalInput, verticalInput);
            if (direction.sqrMagnitude > 1f)
                direction.Normalize();
            rb.linearVelocity = direction * moveSpeed;
            return;
        }

        Vector2 velocity = rb.linearVelocity;
        velocity.x = horizontalInput * moveSpeed;

        if (jumpRequested && isGrounded)
        {
            velocity.y = jumpForce;
            jumpRequested = false;
        }

        rb.linearVelocity = velocity;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null || topDownMode)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
