using UnityEngine;

public class PlayerVisuals : MonoBehaviour
{
    public Animator animator;
    public SpriteRenderer bodyRenderer;
    public PlayerController playerController;

    private readonly int idleStateHash = Animator.StringToHash("Idle");
    private readonly int walkingStateHash = Animator.StringToHash("Walking");
    private readonly int jumpingStateHash = Animator.StringToHash("Jumping");
    private readonly int fallingStateHash = Animator.StringToHash("Falling");
    private readonly int deathStateHash = Animator.StringToHash("Death");
    private readonly int dashingStateHash = Animator.StringToHash("Dash");

    private void OnEnable()
    {
        playerController.OnStateChanged += UpdateAnimatorState;
    }

    void Update()
    {
        switch (playerController.GetFacingDirection())
        {
            case PlayerController.FacingDirection.left:
                bodyRenderer.flipX = true;
                break;
            case PlayerController.FacingDirection.right:
                bodyRenderer.flipX = false;
                break;
        }
    }

    private void UpdateAnimatorState()
    {
        switch (playerController.CurrentState)
        {
            case PlayerController.CharacterState.dashing:
                animator.Play(dashingStateHash);
                break;
            case PlayerController.CharacterState.idle:
                animator.Play(idleStateHash);
                break;
            case PlayerController.CharacterState.walking:
                animator.Play(walkingStateHash);
                break;
            case PlayerController.CharacterState.jumping:
                animator.Play(jumpingStateHash);
                break;
            case PlayerController.CharacterState.falling:
                animator.Play(fallingStateHash);
                break;
            case PlayerController.CharacterState.dead:
                animator.Play(deathStateHash);
                break;
        }
    }

    private void OnDisable()
    {
        playerController.OnStateChanged -= UpdateAnimatorState;
    }
}