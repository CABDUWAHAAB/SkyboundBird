using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(PlayerInput))]
public sealed class BirdController : MonoBehaviour
{
    [SerializeField] float verticalForce = 6.5f;
    [SerializeField] float horizontalForce = 3.5f;
    [SerializeField] Transform landingIndicator;
    [SerializeField] Animator animator;
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip flapClip;

    Rigidbody body;
    Camera viewCamera;
    GameManager game;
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
        if (!dead && game != null && game.IsWaiting && Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            game.BeginPlay();

        if (!dead && game != null && game.IsPlaying)
            KeepInsideCamera();

        if (landingIndicator != null)
            landingIndicator.position = new Vector3(transform.position.x, 0.035f, transform.position.z);
    }

    public void OnVertical(InputValue value)
    {
        if (!value.isPressed || dead) return;
        StartGameIfNeeded();
        body.AddForce(Vector3.up * verticalForce, ForceMode.Impulse);
        if (audioSource != null && flapClip != null) audioSource.PlayOneShot(flapClip);
    }

    public void OnHorizontal(InputValue value)
    {
        float direction = value.Get<float>();
        if (Mathf.Abs(direction) < 0.01f || dead) return;
        StartGameIfNeeded();
        body.AddForce(Vector3.right * direction * horizontalForce, ForceMode.Impulse);
    }

    void StartGameIfNeeded()
    {
        if (game != null && game.IsWaiting) game.BeginPlay();
    }

    void KeepInsideCamera()
    {
        Vector3 viewport = viewCamera.WorldToViewportPoint(transform.position);
        viewport.x = Mathf.Clamp(viewport.x, 0.08f, 0.92f);
        viewport.y = Mathf.Clamp(viewport.y, 0.12f, 0.92f);
        Vector3 clamped = viewCamera.ViewportToWorldPoint(viewport);
        transform.position = new Vector3(clamped.x, clamped.y, transform.position.z);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!dead && game != null) game.GameOver();
    }

    public void EnableGravity() => body.useGravity = true;

    public void Die()
    {
        dead = true;
        animator?.SetBool("Dead", true);
    }
}
