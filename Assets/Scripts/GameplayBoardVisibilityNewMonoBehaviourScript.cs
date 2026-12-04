
using System.Collections.Generic;
using UnityEngine;

public class GameplayBoardVisibility : MonoBehaviour
{
    [Header("Painel da equação")]
    [SerializeField] private CanvasGroup equationCanvasGroup;

    [Header("Elementos 3D da equação")]
    [SerializeField] private Transform representativeMoleculesRoot;
    [SerializeField] private Transform plusMinusButtonsRoot;
    [SerializeField] private Transform panelDecorationsRoot;

    [Header("Botão OK da equação")]
    [SerializeField] private GameObject equationOkButton;

    private struct RendererState
    {
        public Renderer component;
        public bool wasEnabled;
    }

    private struct ColliderState
    {
        public Collider component;
        public bool wasEnabled;
    }

    private readonly List<RendererState> rendererStates =
        new List<RendererState>();

    private readonly List<ColliderState> colliderStates =
        new List<ColliderState>();

    private bool originalCanvasInteractable;
    private bool originalCanvasBlocksRaycasts;
    private float originalCanvasAlpha;
    private bool originalOkActive;

    private bool initialized;

    private void Awake()
    {
        if (equationCanvasGroup != null)
        {
            originalCanvasAlpha = equationCanvasGroup.alpha;
            originalCanvasInteractable =
                equationCanvasGroup.interactable;
            originalCanvasBlocksRaycasts =
                equationCanvasGroup.blocksRaycasts;
        }

        if (equationOkButton != null)
            originalOkActive = equationOkButton.activeSelf;

        CacheElements(representativeMoleculesRoot);
        CacheElements(plusMinusButtonsRoot);
        CacheElements(panelDecorationsRoot);

        initialized = true;
    }

    private void CacheElements(Transform root)
    {
        if (root == null)
            return;

        Renderer[] renderers =
            root.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer item in renderers)
        {
            rendererStates.Add(new RendererState
            {
                component = item,
                wasEnabled = item.enabled
            });
        }

        Collider[] colliders =
            root.GetComponentsInChildren<Collider>(true);

        foreach (Collider item in colliders)
        {
            colliderStates.Add(new ColliderState
            {
                component = item,
                wasEnabled = item.enabled
            });
        }
    }

    public void SetBoardVisible(bool visible)
    {
        if (!initialized)
            return;

        // Oculta ou apresenta a interface da equação.
        if (equationCanvasGroup != null)
        {
            equationCanvasGroup.alpha =
                visible ? originalCanvasAlpha : 0f;

            equationCanvasGroup.interactable =
                visible && originalCanvasInteractable;

            equationCanvasGroup.blocksRaycasts =
                visible && originalCanvasBlocksRaycasts;
        }

        // Controla os elementos 3D sem desativar seus scripts.
        foreach (RendererState state in rendererStates)
        {
            if (state.component != null)
            {
                state.component.enabled =
                    visible && state.wasEnabled;
            }
        }

        // Impede que os botões invisíveis sejam atingidos pelo Raycast.
        foreach (ColliderState state in colliderStates)
        {
            if (state.component != null)
            {
                state.component.enabled =
                    visible && state.wasEnabled;
            }
        }

        // Controla separadamente o OK da equação.
        if (equationOkButton != null)
        {
            equationOkButton.SetActive(
                visible && originalOkActive);
        }
    }
}
