using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;                          // drag NPC ke sini di Inspector

    [Header("Posisi")]
    public Vector3 offset = new Vector3(0f, 2f, -4f); // jarak kamera dari NPC
    public float smoothTime = 0.25f;                  // makin kecil = makin cepat menyusul

    [Header("Rotasi")]
    public bool lookAtTarget = true;
    public Vector3 lookOffset = new Vector3(0f, 1.5f, 0f); // titik pandang
    public bool rotateWithTarget = false;             // true = selalu di belakang punggung NPC

    private Vector3 velocity = Vector3.zero;

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = rotateWithTarget
            ? target.position + target.rotation * offset
            : target.position + offset;

        transform.position = Vector3.SmoothDamp(
            transform.position, desiredPosition, ref velocity, smoothTime);

        if (lookAtTarget)
            transform.LookAt(target.position + lookOffset);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }
}
