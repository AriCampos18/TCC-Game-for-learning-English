using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class VisibilidadeSenha : MonoBehaviour
{
    private static Sprite olhoAberto;
    private static Sprite olhoFechado;

    private TMP_InputField campo;
    private Button botao;
    private Image icone;
    private bool visivel;
    private bool restaurarCursorDesktop;
    private int ancora, foco;

    internal static void Configurar(TMP_InputField campo)
    {
        if (campo == null || campo.TryGetComponent<VisibilidadeSenha>(out _)) return;
        campo.gameObject.AddComponent<VisibilidadeSenha>().Inicializar(campo);
    }

    internal static bool EhBotaoDoCampo(GameObject alvo, TMP_InputField campo) =>
        alvo != null && campo != null && campo.TryGetComponent<VisibilidadeSenha>(out var controle)
        && controle.botao != null && alvo.transform.IsChildOf(controle.botao.transform);

    private void Inicializar(TMP_InputField campoSenha)
    {
        campo = campoSenha;
        campo.contentType = TMP_InputField.ContentType.Password;
        var fonte = campo.textComponent;
        var area = campo.textViewport;
        float tamanho = Mathf.Clamp((fonte != null ? fonte.fontSize : 22f) * 1.3f, 22f, 40f);
        if (area != null && area != campo.transform)
            area.offsetMax -= Vector2.right * tamanho;
        else
        {
            if (fonte != null)
                fonte.margin += new Vector4(0f, 0f, tamanho, 0f);
            if (campo.placeholder is TMP_Text dica)
                dica.margin += new Vector4(0f, 0f, tamanho, 0f);
        }

        var objeto = new GameObject("Mostrar ou ocultar senha", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(campo.transform, false);
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-tamanho - 4f, 0f);
        rect.offsetMax = new Vector2(-4f, 0f);

        var areaDoClique = objeto.GetComponent<Image>();
        areaDoClique.color = Color.clear;
        var desenho = new GameObject("Olho", typeof(RectTransform), typeof(Image));
        icone = desenho.GetComponent<Image>();
        icone.rectTransform.SetParent(rect, false);
        icone.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        icone.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        icone.rectTransform.sizeDelta = Vector2.one * (tamanho * 0.68f);
        if (fonte != null) icone.color = fonte.color;
        icone.raycastTarget = false;

        if (olhoAberto == null) olhoAberto = CriarIcone(false);
        if (olhoFechado == null) olhoFechado = CriarIcone(true);

        botao = objeto.GetComponent<Button>();
        botao.targetGraphic = icone;
        botao.navigation = new Navigation { mode = Navigation.Mode.None };
        botao.onClick.AddListener(Alternar);
        Ocultar();
    }

    private void Alternar()
    {
        if (!campo.IsInteractable()) return;
        ancora = campo.selectionStringAnchorPosition;
        foco = campo.selectionStringFocusPosition;
        DefinirVisibilidade(!visivel);
        RestaurarCursor();

        var modo = ModoJogoManager.Instance;
        if (modo != null && modo.ModoVR)
        {
            modo.ManterFocoDoTecladoRV(campo);
        }
        else if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(campo.gameObject);
            campo.ActivateInputField();
            restaurarCursorDesktop = true;
        }
    }

    private void LateUpdate()
    {
        if (botao == null) return;
        botao.interactable = campo.IsInteractable();
        if (!restaurarCursorDesktop) return;
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != campo.gameObject)
        {
            restaurarCursorDesktop = false;
            return;
        }
        if (!campo.isFocused) return;
        RestaurarCursor();
        restaurarCursorDesktop = false;
    }

    private void RestaurarCursor()
    {
        campo.stringPosition = Mathf.Clamp(foco, 0, campo.text.Length);
        campo.selectionStringAnchorPosition = Mathf.Clamp(ancora, 0, campo.text.Length);
    }

    private void DefinirVisibilidade(bool mostrar)
    {
        visivel = mostrar;
        campo.inputType = mostrar ? TMP_InputField.InputType.Standard : TMP_InputField.InputType.Password;
        icone.sprite = mostrar ? olhoAberto : olhoFechado;
        campo.ForceLabelUpdate();
    }

    internal static void RestaurarOcultacao(TMP_InputField campo)
    {
        if (campo != null && campo.TryGetComponent<VisibilidadeSenha>(out var controle)) controle.Ocultar();
    }

    private void Ocultar()
    {
        restaurarCursorDesktop = false;
        if (campo != null && icone != null) DefinirVisibilidade(false);
    }

    private void OnEnable() => Ocultar();
    private void OnDisable() => Ocultar();

    private static Sprite CriarIcone(bool fechado)
    {
        const int tamanho = 64;
        var textura = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false);
        var pixels = new Color32[tamanho * tamanho];
        for (int y = 0; y < tamanho; y++)
        {
            for (int x = 0; x < tamanho; x++)
            {
                float dx = x - 31.5f;
                float dy = y - 31.5f;
                float arco = 15f * (1f - (dx / 27f) * (dx / 27f));
                float contorno = Mathf.Abs(Mathf.Abs(dy) - arco);
                float pupila = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Abs(dx) <= 27f
                    ? Mathf.Max(Mathf.Clamp01(2.2f - contorno), Mathf.Clamp01(6.5f - pupila)) : 0f;
                if (fechado && Mathf.Abs(dx) <= 24f)
                {
                    float distancia = Mathf.Abs(dy + dx * 0.85f);
                    alpha *= Mathf.Clamp01(distancia - 3.5f);
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(2.5f - distancia));
                }
                pixels[y * tamanho + x] = new Color32(255, 255, 255, (byte)(255f * alpha));
            }
        }
        textura.SetPixels32(pixels);
        textura.Apply(false, true);
        return Sprite.Create(textura, new Rect(0f, 0f, tamanho, tamanho), Vector2.one * 0.5f);
    }
}
