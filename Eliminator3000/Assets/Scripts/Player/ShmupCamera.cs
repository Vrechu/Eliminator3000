using UnityEngine;

public class ShmupCamera : MonoBehaviour
{
    [Header("Play area (match MoveShip boundaries)")]
    public Vector2 playAreaCenter = new Vector2(0f, 8.75f);
    public Vector2 playAreaHalfSize = new Vector2(12.5f, 6.75f);

    [Header("Camera movement at the edges")]
    public Vector2 maxMove = new Vector2(2f, 1.5f);
    public float maxPitch = 4f;   // degrees, up/down
    public float maxYaw = 2f;     // degrees, left/right

    [Header("Feel")]
    public float smoothTime = 0.25f;

    MoveShip[] players = new MoveShip[0];
    float nextSearch;
    Vector3 startPos;
    Vector3 startRot;
    Vector2 current;
    Vector2 velocity;

    void Start()
    {
        startPos = transform.position;
        startRot = transform.eulerAngles;
    }

    void LateUpdate()
    {
        // Players are spawned during play, so look for them regularly
        if (Time.unscaledTime >= nextSearch)
        {
            players = FindObjectsByType<MoveShip>(FindObjectsSortMode.None);
            nextSearch = Time.unscaledTime + 0.5f;
        }

        Vector2 sum = Vector2.zero;
        int count = 0;
        foreach (MoveShip p in players)
        {
            if (p == null || !p.isActiveAndEnabled) continue;
            sum += (Vector2)p.transform.position;
            count++;
        }

        // One player: that player. Two players: the midpoint.
        Vector2 focus = count > 0 ? sum / count : playAreaCenter;

        Vector2 target = new Vector2(
            Mathf.Clamp((focus.x - playAreaCenter.x) / playAreaHalfSize.x, -1f, 1f),
            Mathf.Clamp((focus.y - playAreaCenter.y) / playAreaHalfSize.y, -1f, 1f));

        current = Vector2.SmoothDamp(current, target, ref velocity, smoothTime);

        transform.position = startPos + new Vector3(current.x * maxMove.x, current.y * maxMove.y, 0f);
        transform.rotation = Quaternion.Euler(
            startRot.x + current.y * maxPitch,
            startRot.y - current.x * maxYaw,
            startRot.z);
    }
}