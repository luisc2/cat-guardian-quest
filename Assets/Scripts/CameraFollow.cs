using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Tooltip("Target transform to follow (Player).")]
    public Transform target;

    [Tooltip("Camera offset relative to target.")]
    public Vector3 offset = new Vector3(0f, 9.5f, -7.5f);

    [Header("Arena Bounds Clamping")]
    [Tooltip("Clamp camera so it never views outside the arena walls.")]
    [SerializeField] private bool clampToBounds = false;
    [SerializeField] private float minCameraX = -14.0f;
    [SerializeField] private float maxCameraX = 14.0f;
    [SerializeField] private float minCameraZ = -18.0f;
    [SerializeField] private float maxCameraZ = 10.0f;

    [Header("Smoothing")]
    [Tooltip("Smoothing speed. 0 = instant follow.")]
    [SerializeField] private float smoothSpeed = 12f;

    /// <summary>
    /// Additive screen shake offset composited after follow smoothing to preserve high-frequency shake impulse.
    /// </summary>
    public Vector3 ShakeOffset { get; set; } = Vector3.zero;

    private Vector3 _currentFollowPos;

    private void Start()
    {
        if (target == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) target = p.transform;
        }
        if (target != null)
        {
            Vector3 desiredPosition = target.position + offset;
            if (clampToBounds)
            {
                desiredPosition.x = Mathf.Clamp(desiredPosition.x, minCameraX, maxCameraX);
                desiredPosition.z = Mathf.Clamp(desiredPosition.z, minCameraZ, maxCameraZ);
            }
            _currentFollowPos = desiredPosition;
            transform.position = _currentFollowPos + ShakeOffset;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) target = p.transform;
            if (target == null) return;
        }

        Vector3 desiredPosition = target.position + offset;

        if (clampToBounds)
        {
            desiredPosition.x = Mathf.Clamp(desiredPosition.x, minCameraX, maxCameraX);
            desiredPosition.z = Mathf.Clamp(desiredPosition.z, minCameraZ, maxCameraZ);
        }

        if (smoothSpeed > 0f)
        {
            _currentFollowPos = Vector3.Lerp(_currentFollowPos, desiredPosition, Time.deltaTime * smoothSpeed);
        }
        else
        {
            _currentFollowPos = desiredPosition;
        }

        transform.position = _currentFollowPos + ShakeOffset;
    }
}
