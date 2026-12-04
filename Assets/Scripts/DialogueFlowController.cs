
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class DialogueFlowController : MonoBehaviour
{
    private enum DialogueState
    {
        Hello,
        Intro,
        Gameplay,
        Result
    }

    private static bool startAtIntroAfterReset;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        startAtIntroAfterReset = false;
    }

    [Header("Controlador de diálogos")]
    [SerializeField] private DialogueController dialogueController;

    [Header("Interface do monitor")]
    [SerializeField] private Canvas dialogueCanvas;

    [Header("Botões do monitor")]
    [SerializeField] private Button okButton;
    [SerializeField] private Button introOkButton;
    [SerializeField] private Button resetButton;
    [SerializeField] private Button exitButton;

    [Header("Visibilidade da interface da equação")]
    [SerializeField] private GameplayBoardVisibility boardVisibility;

    [Header("Configurações")]
    [SerializeField] private string menuSceneName = "Menu";

    private DialogueState currentState;

    private void Awake()
    {
        if (dialogueController == null ||
            dialogueCanvas == null ||
            okButton == null ||
            introOkButton == null ||
            resetButton == null ||
            exitButton == null ||
            boardVisibility == null)
        {
            Debug.LogError(
                "DialogueFlowController: faltam referências no Inspector.",
                this);

            enabled = false;
            return;
        }

        okButton.onClick.AddListener(OnDialogueOk);
        introOkButton.onClick.AddListener(OnDialogueOk);

        resetButton.onClick.AddListener(ResetGameToIntro);
        exitButton.onClick.AddListener(ExitToMenu);
    }

    private void Start()
    {
        if (startAtIntroAfterReset)
        {
            startAtIntroAfterReset = false;
            ShowIntro();
        }
        else
        {
            ShowHello();
        }
    }

    private void ShowHello()
    {
        boardVisibility.SetBoardVisible(false);

        dialogueCanvas.gameObject.SetActive(true);

        currentState = DialogueState.Hello;
        dialogueController.ShowDialogue("hello");

        okButton.gameObject.SetActive(true);
        introOkButton.gameObject.SetActive(false);
        resetButton.gameObject.SetActive(false);
        exitButton.gameObject.SetActive(false);
    }

    private void ShowIntro()
    {
        boardVisibility.SetBoardVisible(false);

        dialogueCanvas.gameObject.SetActive(true);

        currentState = DialogueState.Intro;
        dialogueController.ShowDialogue("intro");

        okButton.gameObject.SetActive(false);
        introOkButton.gameObject.SetActive(true);
        resetButton.gameObject.SetActive(false);
        exitButton.gameObject.SetActive(false);
    }

    private void BeginGameplay()
    {
        currentState = DialogueState.Gameplay;

        dialogueCanvas.gameObject.SetActive(false);

        boardVisibility.SetBoardVisible(true);
    }

    public void ShowResultDialogue(string dialogueId)
    {
        if (dialogueId != "success" &&
            dialogueId != "excess_o2" &&
            dialogueId != "excess_h2" &&
            dialogueId != "excess_h2o")
        {
            Debug.LogWarning(
                "Identificador de resultado inválido: " + dialogueId);

            return;
        }

        boardVisibility.SetBoardVisible(true);
        dialogueCanvas.gameObject.SetActive(true);

        currentState = DialogueState.Result;
        dialogueController.ShowDialogue(dialogueId);

        okButton.gameObject.SetActive(false);
        introOkButton.gameObject.SetActive(false);
        resetButton.gameObject.SetActive(true);
        exitButton.gameObject.SetActive(true);
    }

    private void OnDialogueOk()
    {
        switch (currentState)
        {
            case DialogueState.Hello:
                ShowIntro();
                break;

            case DialogueState.Intro:
                BeginGameplay();
                break;
        }
    }

    public void ResetGameToIntro()
    {
        startAtIntroAfterReset = true;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name);
    }

    public void ExitToMenu()
    {
        startAtIntroAfterReset = false;

        SceneManager.LoadScene(menuSceneName);
    }

    private void OnDestroy()
    {
        if (okButton != null)
            okButton.onClick.RemoveListener(OnDialogueOk);

        if (introOkButton != null)
            introOkButton.onClick.RemoveListener(OnDialogueOk);

        if (resetButton != null)
            resetButton.onClick.RemoveListener(ResetGameToIntro);

        if (exitButton != null)
            exitButton.onClick.RemoveListener(ExitToMenu);
    }
}
