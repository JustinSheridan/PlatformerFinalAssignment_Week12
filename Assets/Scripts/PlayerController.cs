using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    #region Variables & Config

    public enum FacingDirection
    {
        left, right
    }

    public enum CharacterState
    {
        idle, walking, jumping, falling, dead, dashing
    }

    public Rigidbody2D body2D;

    #region Walking & Dash
    public float maxSpeed = 5f;
    public float accelerationTime = 0.25f;
    public float decelerationTime = 0.15f;

    private float acceleration;
    private float deceleration;

    public InputActionReference dashActionReference;
    public float dashSpeed = 12f;
    public float dashDuration = 0.2f;
    private bool isDashing = false;
    private float dashTimer = 0f;
    #endregion

    #region Jumping
    public float apexHeight = 3f;
    public float apexTime = 0.5f;

    private float gravity;
    private float jumpVelocity;
    private float terminalVelocity;

    private bool isJumping = false;
    private float jumpHoldTime;
    private bool isJumpHeld = false;
    private const float initialJumpFraction = 0.5f;

    // Double Jump Bool
    private bool doubleJumpUsed = false;
    #endregion

    #region General
    public Vector2 groundCheckOffset = new(0f, -0.65f);
    public Vector2 groundCheckSize = new(0.5f, 0.1f);
    public LayerMask groundCheckMask;
    public LayerMask platformMask; // From planned moving platform moving player with

    public Action OnStateChanged;

    private Vector2 velocity;
    private bool isGrounded = false;

    private FacingDirection facingDirection = FacingDirection.right;
    public CharacterState CurrentState { get; private set; }

    private Keyboard keyboard;
    #endregion

    #endregion

    void Start()
    {
        body2D.gravityScale = 0;

        acceleration = maxSpeed / accelerationTime;
        deceleration = maxSpeed / decelerationTime;

        gravity = -2 * apexHeight / Mathf.Pow(apexTime, 2);
        jumpVelocity = 2 * apexHeight / apexTime;
        terminalVelocity = gravity;

        keyboard = Keyboard.current;

        if (dashActionReference != null)
        {
            dashActionReference.action.started += OnDashPressed;
            dashActionReference.action.Enable();
        }

        ChangeState(CharacterState.idle);
    }

    void Update()
    {
        CheckForGround();

        if (CurrentState == CharacterState.dead) return;

        Vector2 playerInput = new();

        if (keyboard.aKey.isPressed)
        {
            playerInput.x += -1;
            facingDirection = FacingDirection.left;
        }

        if (keyboard.dKey.isPressed)
        {
            playerInput.x += 1;
            facingDirection = FacingDirection.right;
        }

        // Handle jump input (including double jump)
        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            if (isGrounded)
            {
                isJumping = true;
                isJumpHeld = true;
                jumpHoldTime = 0f;
                // Reset double jump bool
                doubleJumpUsed = false;
            }
            else if (!doubleJumpUsed)
            {
                isJumping = true;
                isJumpHeld = true;
                jumpHoldTime = 0f; // reset jump hold time
                doubleJumpUsed = true; // consume double jump (can't jump second time)
            }
        }

        MovementUpdate(playerInput);
        UpdateCharacterState();
    }

    void FixedUpdate()
    {
        // Apply gravity and jump state
        if (!isGrounded)
        {
            velocity.y += gravity * Time.fixedDeltaTime;
            velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);

            if (velocity.y > 0)
                ChangeState(CharacterState.jumping);
            else if (velocity.y < 0)
                ChangeState(CharacterState.falling);
        }
        else
        {
            velocity.y = 0;
        }

        // Initial impulse on jump
        if (isJumping)
        {
            velocity.y = jumpVelocity * initialJumpFraction;
            isJumping = false;
        }

        // Variable-height jump using a sine curve while space is held
        if (isJumpHeld && keyboard.spaceKey.isPressed && velocity.y > 0)
        {
            jumpHoldTime += Time.fixedDeltaTime;

            float t = Mathf.Clamp(jumpHoldTime, 0f, apexTime);
            float target = jumpVelocity * Mathf.Sin(Mathf.PI * t / apexTime);

            if (target > velocity.y)
                velocity.y = Mathf.Min(target, jumpVelocity);

            if (jumpHoldTime >= apexTime)
                isJumpHeld = false;
        }
        else if (!keyboard.spaceKey.isPressed)
        {
            isJumpHeld = false;
        }

        if (velocity.y <= 0)
            isJumpHeld = false;

        // Dash timer
        if (isDashing)
        {
            dashTimer -= Time.fixedDeltaTime;
            if (dashTimer <= 0f)
            {
                isDashing = false;
                if (Mathf.Abs(velocity.x) > 0.1f) ChangeState(CharacterState.walking);
                else ChangeState(CharacterState.idle);
            }
        }

        // Calculate and apply velocity from jump, walk and dash to player.
        Vector2 finalVelocity = velocity;

        // Apply the final velocity to the Rigidbody2D
        body2D.linearVelocity = finalVelocity;
    }

    #region Horizontal Movement (Walking & Dash)

    private void MovementUpdate(Vector2 playerInput)
    {
        if (isDashing) return;

        if (playerInput.x != 0)
        {
            velocity.x += acceleration * playerInput.x * Time.deltaTime;
            velocity.x = Mathf.Clamp(velocity.x, -maxSpeed, maxSpeed);
        }
        else
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0, deceleration * Time.deltaTime);
        }
    }

    private void OnDashPressed(InputAction.CallbackContext context)
    {
        if (CurrentState != CharacterState.walking) return;

        if (velocity.y < 0)
            velocity.y = 0; // Set velocity Y to 0 when dashing

        float dir = 0f;
        if (velocity.x > 0f)
            dir = 1f; // If going right, dash right
        else if (velocity.x < 0f)
            dir = -1f; // Elif if going left, dash left
        else
            dir = (facingDirection == FacingDirection.right) ? 1f : -1f; // If standing still, dash in direction facing

        velocity.x += dashSpeed * dir;

        isDashing = true;
        dashTimer = dashDuration;
        ChangeState(CharacterState.dashing);
    }

    #endregion

    #region Vertical Movement (Jumping & Gravity)

    private void CheckForGround()
    {
        var groundHit = Physics2D.OverlapBox(
            transform.position + (Vector3)groundCheckOffset,
            groundCheckSize,
            0,
            groundCheckMask);

        isGrounded = groundHit != null;

        if (isGrounded)
        {
            var platformHit = Physics2D.OverlapBox(
                transform.position + (Vector3)groundCheckOffset,
                groundCheckSize,
                0,
                platformMask);

            // Removed platform body assignment
        }
        else
        {
            // No platform handling needed
        }

        // Reset double jump flag when grounded (I believe this is the second one in the code)
        if (isGrounded)
        {
            doubleJumpUsed = false;
        }
    }

    #endregion

    #region General & State Management

    private void UpdateCharacterState()
    {
        if (!isJumping && isGrounded)
        {
            if (Mathf.Abs(velocity.x) > 0.1f) ChangeState(CharacterState.walking);
            else ChangeState(CharacterState.idle);
        }
    }
    // Animation States
    public bool IsWalking() 
    {
        return CurrentState == CharacterState.walking;
    }

    public bool IsGrounded()
    {
        return isGrounded;
    }

    public FacingDirection GetFacingDirection()
    {
        return facingDirection;
    }

    private void ChangeState(CharacterState state)
    {
        if (CurrentState == state) return;

        CurrentState = state;
        OnStateChanged?.Invoke();
    }

    public void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position + (Vector3)groundCheckOffset, groundCheckSize);
    }

    #endregion
}