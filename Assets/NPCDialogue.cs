using UnityEngine;

public class NPCDialogue : MonoBehaviour
{
    public string npcName = "Made";
    [TextArea(2, 4)] public string[] lines;   // satu kotak per kalimat
    public float talkDistance = 2f;           // jarak mulai mengobrol (meter)
    public bool onlyOnce = false;             // true = hanya mengobrol sekali

    private Transform player;
    private NPCPatrol patrol;
    private Animator animator;
    private bool playerNear, talking, done;

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        else Debug.LogWarning("Belum ada objek dengan Tag 'Player'!");

        patrol = GetComponent<NPCPatrol>();
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (player == null || talking) return;

        float jarak = Vector3.Distance(transform.position, player.position);

        if (jarak <= talkDistance && !playerNear)
        {
            playerNear = true;
            if (!(onlyOnce && done)) StartTalk();
        }
        else if (jarak > talkDistance + 0.5f)
        {
            playerNear = false;   // MC harus menjauh dulu sebelum bisa ngobrol lagi
        }
    }

    void StartTalk()
    {
        talking = true;

        if (patrol != null) patrol.enabled = false;           // NPC berhenti
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetBool("isWalking", false);

        Vector3 arah = player.position - transform.position;  // menghadap MC
        arah.y = 0;
        if (arah != Vector3.zero) transform.rotation = Quaternion.LookRotation(arah);

        DialogueManager.Instance.StartDialogue(npcName, lines, EndTalk);
    }

    void EndTalk()
    {
        talking = false;
        done = true;
        if (patrol != null) patrol.enabled = true;            // lanjut berjalan
    }
}
