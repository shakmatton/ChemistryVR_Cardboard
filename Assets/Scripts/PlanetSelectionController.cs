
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

    private readonly Dictionary<Transform, List<FadeMaterial>> fadeMaterials =
        new Dictionary<Transform, List<FadeMaterial>>();

    private readonly List<Material> runtimeMaterials =
        new List<Material>();

    private PlanetPose displayPose;
    private Transform currentDisplayedPlanet;

    private bool isReady;
    private bool isTransitioning;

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

        // Guarda as posições e escalas originais dos planetas da mesa.
        homePoses[earthlikePlanet] = new PlanetPose(earthlikePlanet);
        homePoses[o2likePlanet] = new PlanetPose(o2likePlanet);
        homePoses[h2likePlanet] = new PlanetPose(h2likePlanet);
        homePoses[h2olikePlanet] = new PlanetPose(h2olikePlanet);

        // O WIP define a posição e a escala do suporte planetário.
        displayPose = new PlanetPose(wipPlanet);

        currentDisplayedPlanet = wipPlanet;

        // Prepara os materiais para permitir o fade.
        PreparePlanetFade(earthlikePlanet);
        PreparePlanetFade(o2likePlanet);
        PreparePlanetFade(h2likePlanet);
        PreparePlanetFade(h2olikePlanet);
        PreparePlanetFade(wipPlanet);

        isReady = true;
    }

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
                "A regra de desempate ainda não foi implementada.");
            return;
        }

        // Se o planeta já estiver no suporte, não precisa animar novamente.
        if (selectedPlanet == currentDisplayedPlanet)
        {
            if (dialogueFlowController != null)
                dialogueFlowController.ShowResultDialogue(resultDialogueId);

            return;
        }

        StartCoroutine(
            SwapPlanet(selectedPlanet, resultDialogueId));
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

    private Transform DeterminePlanet(int h2, int o2, int h2o)
    {
        // A equação correta sempre produz o planeta Terra.
        if (h2 == 2 && o2 == 1 && h2o == 2)
            return earthlikePlanet;

        if (h2 > o2 && h2 > h2o)
            return h2likePlanet;

        if (o2 > h2 && o2 > h2o)
            return o2likePlanet;

        if (h2o > h2 && h2o > o2)
            return h2olikePlanet;

        // Outros empates serão tratados futuramente.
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
    // PREPARAÇÃO DOS MATERIAIS PARA O FADE
    // ============================================================

    private void PreparePlanetFade(Transform planet)
    {
        List<FadeMaterial> planetMaterials = new List<FadeMaterial>();

        Renderer[] renderers =
            planet.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in renderers)
        {
            // Cria instâncias próprias dos materiais.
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
        // Materiais URP/Lit.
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

            material.renderQueue = (int)RenderQueue.Transparent;
        }
        // Materiais do shader Standard.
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

            material.renderQueue = (int)RenderQueue.Transparent;
        }
        else
        {
            Debug.LogWarning(
                "O material " + material.name +
                " não possui configuração de transparência conhecida. " +
                "Verifique se o Shader já suporta Alpha.");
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
    // TROCA POR TELETRANSPORTE
    // ============================================================

    private IEnumerator SwapPlanet(Transform newPlanet, string resultDialogueId)
    {
        isTransitioning = true;

        Transform previousPlanet = currentDisplayedPlanet;

        // Os planetas envolvidos na transição.
        List<Transform> affectedPlanets = new List<Transform>
        {
            wipPlanet,
            newPlanet
        };

        if (previousPlanet != wipPlanet)
            affectedPlanets.Add(previousPlanet);

        float halfDuration =
            Mathf.Max(0.05f, transitionDuration * 0.5f);

        // 1. Todos desaparecem nos lugares onde estão.
        yield return FadePlanets(
            affectedPlanets, 1f, 0f, halfDuration);

        // 2. Teletransporte: alteração instantânea das poses.
        // O WIP ocupa o antigo lugar do planeta escolhido.
        PlanetPose wipTarget = homePoses[newPlanet];

        ApplyPose(wipPlanet, wipTarget);

        // O novo planeta escolhido ocupa o suporte.
        ApplyPose(newPlanet, displayPose);

        // O planeta anteriormente destacado retorna à mesa.
        if (previousPlanet != wipPlanet)
        {
            ApplyPose(
                previousPlanet,
                homePoses[previousPlanet]);
        }

        // 3. Todos reaparecem nos novos lugares.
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

    private void ApplyPose(Transform target, PlanetPose pose)
    {
        target.localPosition = pose.position;
        target.localRotation = pose.rotation;
        target.localScale = pose.scale;
    }

    // ============================================================
    // VALIDAÇÃO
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
        // Libera as instâncias de materiais criadas em runtime.
        foreach (Material material in runtimeMaterials)
        {
            if (material != null)
                Destroy(material);
        }
    }
}
