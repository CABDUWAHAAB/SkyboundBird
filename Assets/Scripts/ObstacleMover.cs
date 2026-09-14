using UnityEngine;

public sealed class ObstacleMover : MonoBehaviour
{
    float speed;
    GameManager game;

    public void Configure(float moveSpeed, GameManager manager, Color color)
    {
        speed = moveSpeed;
        game = manager;
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        foreach (Renderer item in GetComponentsInChildren<Renderer>()) item.SetPropertyBlock(block);
    }

    void Update()
    {
        if (game == null || !game.IsPlaying) return;
        transform.Translate(Vector3.back * (speed * Time.deltaTime), Space.World);
        if (transform.position.z < -15f) Destroy(gameObject);
    }
}
