
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;

public class PlanetSelectionController : MonoBehaviour
{
    [Header("Coeficientes da equação")]
    [SerializeField] private TMP_Text number1Text;
    [SerializeField] private TMP_Text number2Text;
    [SerializeField] private TMP_Text number3Text;

    [Header("Planetas")]
    [SerializeField] private Transform earthlikePlanet;
    [SerializeField] private Transform o2likePlanet;
    [SerializeField] private Transform h2likePlanet;
    [SerializeField] private Transform h2olikePlanet;
    [SerializeField] private Transform wipPlanet;

    [Header("Animação")]
    [SerializeField, Min(0.1f)]
    private float transitionDuration = 1.5f;

    [Header("Diálogos")]
    [SerializeField]
    private DialogueFlowController dialogueFlowController;

    private struct PlanetPose
    {
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 scale;

        public PlanetPose(Transform target)
        {
            position = target.localPosition;
            rotation = target.localRotation;
            scale = target.localScale;
        }
    }

    private class FadeMaterial
    {
        public Material material;
        public string colorProperty;
        public Color originalColor;
    }

    private readonly Dictionary<Transform, PlanetPose> homePoses =
        new Dictionary<Transform, PlanetPose>();

    private readonly Dictionary<Transform, float> originalDimensions =
        new Dictionary<Transform, float>();

    private readonly Dictionary<Transform, List<FadeMaterial>> fadeMaterials =
        new Dictionary<Transform, List<FadeMaterial>>();

    private readonly List<Material> runtimeMaterials =
        new List<Material>();

    private PlanetPose displayPose;

    // Dimensão visual original do WIP_Planet.
    private float displayDimension;

    private Transform currentDisplayedPlanet;

    private bool isReady;
    private bool isTransitioning;

    // ============================================================
    // INICIALIZAÇÃO
    // ============================================================

    private void Awake()
    {
        if (!ValidateReferences())
            return;

        Transform commonParent = wipPlanet.parent;

        if (earthlikePlanet.parent != commonParent ||
            o2likePlanet.parent != commonParent ||
            h2likePlanet.parent != commonParent ||
            h2olikePlanet.parent != commonParent)
        {
            Debug.LogError(
                "Os cinco planetas precisam ter o mesmo objeto-pai.",
                gameObject);
            return;
        }

        // Registra a posição, rotação e escala originais.
        RegisterPlanet(earthlikePlanet);
        RegisterPlanet(o2likePlanet);
        RegisterPlanet(h2likePlanet);
        RegisterPlanet(h2olikePlanet);
        RegisterPlanet(wipPlanet);

        // O WIP define a posição, rotação e dimensão do suporte.
        displayPose = homePoses[wipPlanet];

        displayDimension = originalDimensions[wipPlanet];

        currentDisplayedPlanet = wipPlanet;

        // Prepara os materiais para a animação de transparência.
        PreparePlanetFade(earthlikePlanet);
        PreparePlanetFade(o2likePlanet);
        PreparePlanetFade(h2likePlanet);
        PreparePlanetFade(h2olikePlanet);
        PreparePlanetFade(wipPlanet);

        isReady = true;

        Debug.Log(
            "[PlanetScale] Tamanho original do suporte: " +
            displayDimension.ToString("F4"),
            gameObject);
    }

    private void RegisterPlanet(Transform planet)
    {
        homePoses[planet] = new PlanetPose(planet);

        float dimension = MeasureVisualDimension(planet);

        if (dimension <= 0.0001f)
        {
            Debug.LogError(
                "Não foi possível medir as dimensões do planeta: " +
                planet.name,
                planet);
            return;
        }

        originalDimensions[planet] = dimension;

        Debug.Log(
            "[PlanetScale] " + planet.name +
            " | Local Scale: " + planet.localScale +
            " | Dimensão visual original: " +
            dimension.ToString("F4"),
            planet);
    }

    // Mede a maior dimensão visual do planeta em coordenadas de mundo.
    private float MeasureVisualDimension(Transform planet)
    {
        Renderer[] renderers =
            planet.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
            return 0f;

        Bounds combinedBounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            combinedBounds.Encapsulate(renderer.bounds);
        }

        Vector3 size = combinedBounds.size;

        return Mathf.Max(size.x, size.y, size.z);
    }

    // ============================================================
    // SELEÇÃO DO PLANETA
    // ============================================================

    public void ConfirmEquation()
    {
        if (!isReady || isTransitioning)
            return;

        if (!TryReadCoefficients(
            out int h2, out int o2, out int h2o))
            return;

        Transform selectedPlanet = DeterminePlanet(h2, o2, h2o);

        string resultDialogueId =
            DetermineDialogueId(h2, o2, h2o);

        if (selectedPlanet == null || resultDialogueId == null)
        {
            Debug.Log(
                "Empate entre coeficientes. " +
                "O planeta atual será mantido.");
            return;
        }

        if (selectedPlanet == currentDisplayedPlanet)
        {
            if (dialogueFlowController != null)
            {
                dialogueFlowController.ShowResultDialogue(
                    resultDialogueId);
            }

            return;
        }

        StartCoroutine(
            SwapPlanet(selectedPlanet, resultDialogueId));
    }

    private Transform DeterminePlanet(int h2, int o2, int h2o)
    {
        if (h2 == 2 && o2 == 1 && h2o == 2)
            return earthlikePlanet;

        if (h2 > o2 && h2 > h2o)
            return h2likePlanet;

        if (o2 > h2 && o2 > h2o)
            return o2likePlanet;

        if (h2o > h2 && h2o > o2)
            return h2olikePlanet;

        return null;
    }

    private string DetermineDialogueId(int h2, int o2, int h2o)
    {
        if (h2 == 2 && o2 == 1 && h2o == 2)
            return "success";

        if (o2 > h2 && o2 > h2o)
            return "excess_o2";

        if (h2 > o2 && h2 > h2o)
            return "excess_h2";

        if (h2o > h2 && h2o > o2)
            return "excess_h2o";

        return null;
    }

    private bool TryReadCoefficients(
        out int h2, out int o2, out int h2o)
    {
        h2 = 0;
        o2 = 0;
        h2o = 0;

        if (number1Text == null ||
            number2Text == null ||
            number3Text == null)
        {
            Debug.LogError(
                "Preencha as três referências dos coeficientes.",
                gameObject);
            return false;
        }

        bool valid =
            int.TryParse(number1Text.text.Trim(), out h2) &&
            int.TryParse(number2Text.text.Trim(), out o2) &&
            int.TryParse(number3Text.text.Trim(), out h2o);

        if (!valid)
            Debug.LogError("Não foi possível ler os coeficientes.");

        return valid;
    }

    // ============================================================
    // CÁLCULO DAS ESCALAS
    // ============================================================

    private Vector3 CalculateScaleForDimension(
        Transform planet,
        float desiredDimension)
    {
        float originalDimension = originalDimensions[planet];

        if (originalDimension <= 0.0001f)
        {
            Debug.LogError(
                "Dimensão original inválida: " + planet.name,
                planet);

            return homePoses[planet].scale;
        }

        // Multiplicador necessário para alcançar o tamanho desejado.
        float scaleMultiplier =
            desiredDimension / originalDimension;

        // Parte sempre da escala original, nunca da escala atual.
        Vector3 originalScale = homePoses[planet].scale;

        return originalScale * scaleMultiplier;
    }

    // Posiciona e orienta sem alterar a escala.
    private void ApplyLocation(
        Transform target,
        PlanetPose destination)
    {
        target.localPosition = destination.position;
        target.localRotation = destination.rotation;
    }

    // ============================================================
    // PREPARAÇÃO DOS MATERIAIS PARA O FADE
    // ============================================================

    private void PreparePlanetFade(Transform planet)
    {
        List<FadeMaterial> planetMaterials =
            new List<FadeMaterial>();

        Renderer[] renderers =
            planet.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.materials;
            renderer.materials = materials;

            foreach (Material material in materials)
            {
                if (material == null)
                    continue;

                runtimeMaterials.Add(material);

                string property = null;

                if (material.HasProperty("_BaseColor"))
                    property = "_BaseColor";
                else if (material.HasProperty("_Color"))
                    property = "_Color";

                if (property == null)
                {
                    Debug.LogWarning(
                        "Material sem propriedade de cor com Alpha: " +
                        material.name,
                        renderer);
                    continue;
                }

                ConfigureTransparency(material);

                FadeMaterial fadeMaterial = new FadeMaterial
                {
                    material = material,
                    colorProperty = property,
                    originalColor = material.GetColor(property)
                };

                planetMaterials.Add(fadeMaterial);
            }
        }

        fadeMaterials[planet] = planetMaterials;
    }

    private void ConfigureTransparency(Material material)
    {
        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);

            if (material.HasProperty("_Blend"))
                material.SetFloat("_Blend", 0f);

            material.SetFloat(
                "_SrcBlend", (float)BlendMode.SrcAlpha);

            material.SetFloat(
                "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

            material.SetFloat("_ZWrite", 0f);

            material.SetOverrideTag("RenderType", "Transparent");

            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.DisableKeyword("_ALPHAMODULATE_ON");

            material.renderQueue =
                (int)RenderQueue.Transparent;
        }
        else if (material.HasProperty("_Mode"))
        {
            material.SetFloat("_Mode", 2f);

            material.SetInt(
                "_SrcBlend", (int)BlendMode.SrcAlpha);

            material.SetInt(
                "_DstBlend", (int)BlendMode.OneMinusSrcAlpha);

            material.SetInt("_ZWrite", 0);

            material.SetOverrideTag("RenderType", "Transparent");

            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");

            material.renderQueue =
                (int)RenderQueue.Transparent;
        }
        else
        {
            Debug.LogWarning(
                "O material " + material.name +
                " não possui configuração de transparência conhecida.",
                gameObject);
        }
    }

    private void SetPlanetAlpha(Transform planet, float alpha)
    {
        if (!fadeMaterials.TryGetValue(
            planet, out List<FadeMaterial> materials))
            return;

        foreach (FadeMaterial entry in materials)
        {
            if (entry.material == null)
                continue;

            Color color = entry.originalColor;
            color.a = entry.originalColor.a * alpha;

            entry.material.SetColor(entry.colorProperty, color);
        }
    }

    private IEnumerator FadePlanets(
        List<Transform> planets,
        float from,
        float to,
        float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            float alpha = Mathf.Lerp(from, to, smoothT);

            foreach (Transform planet in planets)
            {
                SetPlanetAlpha(planet, alpha);
            }

            yield return null;
        }

        foreach (Transform planet in planets)
        {
            SetPlanetAlpha(planet, to);
        }
    }

    // ============================================================
    // TROCA DOS PLANETAS POR TELETRANSPORTE
    // ============================================================

    private IEnumerator SwapPlanet(
        Transform newPlanet,
        string resultDialogueId)
    {
        isTransitioning = true;

        Transform previousPlanet = currentDisplayedPlanet;

        List<Transform> affectedPlanets =
            new List<Transform> { wipPlanet, newPlanet };

        if (previousPlanet != wipPlanet)
            affectedPlanets.Add(previousPlanet);

        float halfDuration =
            Mathf.Max(0.05f, transitionDuration * 0.5f);

        // 1. Desaparecimento.
        yield return FadePlanets(
            affectedPlanets, 1f, 0f, halfDuration);

        // 2. Teletransporte e adequação das dimensões.

        // O WIP vai para o lugar original do planeta escolhido.
        PlanetPose wipDestination = homePoses[newPlanet];

        ApplyLocation(wipPlanet, wipDestination);

        wipPlanet.localScale =
            CalculateScaleForDimension(
                wipPlanet,
                originalDimensions[newPlanet]);

        // O planeta escolhido vai para o suporte.
        ApplyLocation(newPlanet, displayPose);

        newPlanet.localScale =
            CalculateScaleForDimension(
                newPlanet,
                displayDimension);

        // O planeta anteriormente destacado retorna à mesa.
        if (previousPlanet != wipPlanet)
        {
            PlanetPose previousDestination =
                homePoses[previousPlanet];

            ApplyLocation(previousPlanet, previousDestination);

            previousPlanet.localScale =
                previousDestination.scale;
        }

        // 3. Reaparecimento.
        yield return FadePlanets(
            affectedPlanets, 0f, 1f, halfDuration);

        currentDisplayedPlanet = newPlanet;
        isTransitioning = false;

        if (dialogueFlowController != null)
        {
            dialogueFlowController.ShowResultDialogue(
                resultDialogueId);
        }
        else
        {
            Debug.LogError(
                "DialogueFlowController não foi atribuído!",
                gameObject);
        }
    }

    // ============================================================
    // VALIDAÇÃO E LIMPEZA
    // ============================================================

    private bool ValidateReferences()
    {
        if (number1Text == null ||
            number2Text == null ||
            number3Text == null ||
            earthlikePlanet == null ||
            o2likePlanet == null ||
            h2likePlanet == null ||
            h2olikePlanet == null ||
            wipPlanet == null)
        {
            Debug.LogError(
                "PlanetSelectionController: existem referências vazias.",
                gameObject);

            return false;
        }

        return true;
    }

    private void OnDestroy()
    {
        foreach (Material material in runtimeMaterials)
        {
            if (material != null)
                Destroy(material);
        }
    }
}
