using UnityEngine;

public class NPCPatrol : MonoBehaviour
{
    public Transform[] waypoints;     // titik-titik tujuan
    public float speed = 1.5f;        // kecepatan jalan (meter/detik)
    public float turnSpeed = 5f;      // kecepatan berbelok
    public float waitTime = 1f;       // berhenti sebentar di tiap titik

    private int index = 0;
    private float waitTimer = 0f;
    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        Vector3 tujuan = waypoints[index].position;
        tujuan.y = transform.position.y;            // abaikan beda tinggi
        Vector3 arah = tujuan - transform.position;

        if (arah.magnitude < 0.1f)                  // sudah sampai
        {
            SetWalking(false);
            waitTimer += Time.deltaTime;
            if (waitTimer >= waitTime)
            {
                waitTimer = 0f;
                index = (index + 1) % waypoints.Length;
            }
            return;
        }

        Quaternion rot = Quaternion.LookRotation(arah);
        transform.rotation = Quaternion.Slerp(transform.rotation, rot, turnSpeed * Time.deltaTime);

        transform.position = Vector3.MoveTowards(transform.position, tujuan, speed * Time.deltaTime);
        SetWalking(true);
    }

    void SetWalking(bool jalan)
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetBool("isWalking", jalan);
    }
}
