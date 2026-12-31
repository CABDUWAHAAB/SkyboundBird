using UnityEngine;

// Moves a surface's texture along with the obstacles, so the bird appears to fly forward.
[RequireComponent(typeof(Renderer))]
public sealed class ScrollingSurface : MonoBehaviour
{
    static readonly int BaseMapTransform = Shader.PropertyToID("_BaseMap_ST");

    [SerializeField] Vector2 tiling = Vector2.one;
    [SerializeField, Tooltip("Texture offset that shifts the image one metre along world +Z.")] Vector2 offsetPerMeter;
    [SerializeField] ObstacleSpawner spawner;

    GameManager game;
    Renderer surface;
    MaterialPropertyBlock block;
    float distance;

    void Awake()
    {
        game = FindAnyObjectByType<GameManager>();
        surface = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        Apply();
    }

    void Update()
    {
        if (!game.IsPlaying) return;
        distance += spawner.Speed * Time.deltaTime;
        Apply();
    }

    void Apply()
    {
        Vector2 offset = -distance * offsetPerMeter;
        block.SetVector(BaseMapTransform, new Vector4(tiling.x, tiling.y, Mathf.Repeat(offset.x, 1f), Mathf.Repeat(offset.y, 1f)));
        surface.SetPropertyBlock(block);
    }
}
