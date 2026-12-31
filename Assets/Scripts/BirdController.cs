using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(PlayerInput))]
public sealed class BirdController : MonoBehaviour
{
    [SerializeField] float verticalForce = 6.5f;
    [SerializeField, Tooltip("Sideways speed in m/s while A or D is held.")] float steerSpeed = 6f;
    [SerializeField, Tooltip("How quickly the bird reaches or loses its sideways speed.")] float steerResponse = 6f;
    [SerializeField] Transform landingIndicator;
    [SerializeField] Animator animator;
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip flapClip;

    Rigidbody body;
    Camera viewCamera;
    GameManager game;
    float steering;
    bool dead;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        viewCamera = Camera.main;
        game = FindAnyObjectByType<GameManager>();
        body.useGravity = false;
    }

    void Update()
    {
        if (game.IsWaiting && Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            game.BeginPlay();

        landingIndicator.position = new Vector3(transform.position.x, 0.035f, transform.position.z);
    }

    void FixedUpdate()
    {
        if (!game.IsPlaying) return;
        float missingSpeed = steering * steerSpeed - body.linearVelocity.x;
        body.AddForce(Vector3.right * (missingSpeed * steerResponse), ForceMode.Acceleration);
        KeepInsideCamera();
    }

    public void OnVertical(InputValue value)
    {
        if (!value.isPressed || dead) return;
        game.BeginPlay();

        // Cancel the fall first, so every flap gives the same lift.
        Vector3 velocity = body.linearVelocity;
        body.linearVelocity = new Vector3(velocity.x, Mathf.Max(0f, velocity.y), velocity.z);
        body.AddForce(Vector3.up * verticalForce, ForceMode.Impulse);
        audioSource.PlayOneShot(flapClip);
    }

    public void OnHorizontal(InputValue value) => steering = value.Get<float>();

    void KeepInsideCamera()
    {
        Vector3 viewport = viewCamera.WorldToViewportPoint(body.position);
        var limited = new Vector3(Mathf.Clamp(viewport.x, 0.08f, 0.92f), Mathf.Clamp(viewport.y, 0.12f, 0.92f), viewport.z);
        if (limited == viewport) return;

        Vector3 inside = viewCamera.ViewportToWorldPoint(limited);
        Vector3 velocity = body.linearVelocity;
        if (limited.x != viewport.x) velocity.x = 0f;
        if (limited.y != viewport.y) velocity.y = Mathf.Min(0f, velocity.y);
        body.position = new Vector3(inside.x, inside.y, body.position.z);
        body.linearVelocity = velocity;
    }

    void OnCollisionEnter(Collision collision) => game.GameOver();

    public void EnableGravity() => body.useGravity = true;

    public void Die()
    {
        dead = true;
        animator.SetBool("Dead", true);
    }
}
