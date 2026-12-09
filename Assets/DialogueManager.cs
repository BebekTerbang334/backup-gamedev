using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;

    [Header("UI")]
    public GameObject dialogPanel;    // kotak dialog
    public TMP_Text nameText;         // nama yang bicara
    public TMP_Text dialogText;       // isi percakapan

    [Header("Efek ketik")]
    public float typingSpeed = 0.03f; // detik per huruf

    public bool IsOpen { get; private set; }

    private string[] lines;
    private int index;
    private bool typing;
    private Coroutine typeRoutine;
    private Action onFinish;

    void Awake()
    {
        Instance = this;
        dialogPanel.SetActive(false);
    }

    public void StartDialogue(string speaker, string[] newLines, Action finished)
    {
        if (newLines == null || newLines.Length == 0) return;

        lines = newLines;
        index = 0;
        onFinish = finished;
        IsOpen = true;

        nameText.text = speaker;
        dialogPanel.SetActive(true);
        ShowLine();
    }

    void Update()
    {
        if (!IsOpen) return;

        // Spasi, Enter, atau klik kiri untuk lanjut
        bool next =
            (Keyboard.current != null &&
             (Keyboard.current.spaceKey.wasPressedThisFrame ||
              Keyboard.current.enterKey.wasPressedThisFrame)) ||
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        if (!next) return;

        if (typing)
        {
            StopCoroutine(typeRoutine);   // tampilkan kalimat penuh
            dialogText.text = lines[index];
            typing = false;
        }
        else
        {
            index++;
            if (index < lines.Length) ShowLine();
            else EndDialogue();
        }
    }

    void ShowLine()
    {
        typeRoutine = StartCoroutine(TypeLine(lines[index]));
    }

    IEnumerator TypeLine(string line)
    {
        typing = true;
        dialogText.text = "";
        foreach (char c in line)
        {
            dialogText.text += c;
            yield return new WaitForSeconds(typingSpeed);
        }
        typing = false;
    }

    void EndDialogue()
    {
        dialogPanel.SetActive(false);
        IsOpen = false;
        onFinish?.Invoke();
    }
}
