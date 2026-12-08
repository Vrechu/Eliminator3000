using UnityEngine;

public class ShmupCamera : MonoBehaviour
{
    [Header("Play area (match MoveShip boundaries)")]
    public Vector2 playAreaCenter = new Vector2(0f, 8.75f);
    public Vector2 playAreaHalfSize = new Vector2(12.5f, 6.75f);

    [Header("Camera movement at the edges")]
    public Vector2 maxMove = new Vector2(2f, 1.5f);
    public float maxPitch = 6f;   // degrees, up/down
    public float maxYaw = 3f;     // degrees, left/right

    [Header("Feel")]
    public float smoothTime = 0.25f;

    MoveShip[] players = new MoveShip[0];
    float nextSearch;
    Vector2 current;
    Vector2 velocity;

    // What this script added last frame, so it can be swapped out without touching shake
    Vector3 lastPosOffset;
    Quaternion lastRotOffset = Quaternion.identity;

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

        Vector3 posOffset = new Vector3(current.x * maxMove.x, current.y * maxMove.y, 0f);
        Quaternion rotOffset = Quaternion.Euler(current.y * maxPitch, -current.x * maxYaw, 0f);

        // Swap last frame's offset for the new one, leaving JuiceEffects' shake intact
        transform.localPosition += posOffset - lastPosOffset;
        transform.localRotation = rotOffset * Quaternion.Inverse(lastRotOffset) * transform.localRotation;

        lastPosOffset = posOffset;
        lastRotOffset = rotOffset;
    }

    void OnDisable()
    {
        transform.localPosition -= lastPosOffset;
        transform.localRotation = Quaternion.Inverse(lastRotOffset) * transform.localRotation;
        lastPosOffset = Vector3.zero;
        lastRotOffset = Quaternion.identity;
    }
}