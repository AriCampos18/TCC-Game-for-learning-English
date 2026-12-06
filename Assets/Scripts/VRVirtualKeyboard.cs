using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR;

public sealed class VRVirtualKeyboard : MonoBehaviour
{
    private const string KeyPrefix = "Key_";
    private const string CapsKey = "CAPS LOCK";
    private static readonly Color32 CorCapsAtivo = new Color32(38, 126, 88, 255);
    private const string BackspaceKey = "BACKSPACE";
    private const string SpaceKey = "SPACE";
    private const string SymbolsKey = "SYMBOLS";
    private const string LettersKey = "LETTERS";
    private const string ClearKey = "CLEAR";
    private const string DoneKey = "DONE";

    [SerializeField] private GameObject keyboardPanel;
    [SerializeField] private TMP_InputField[] allowedFields = new TMP_InputField[0];

    [Header("Keyboard pose in VR")]
    [Tooltip("Horizontal distance in meters from the headset to the keyboard center.")]
    [SerializeField, Min(0.25f)] private float distanciaRV = 0.54f;
    [Tooltip("Vertical offset in meters relative to the headset. Negative values lower the keyboard.")]
    [SerializeField] private float deslocamentoVerticalRV = -0.27f;
    [Tooltip("Upward tilt of the key face in degrees from vertical.")]
    [SerializeField, Range(0f, 75f)] private float inclinacaoRV = 26f;
    [SerializeField, Range(2f, 6f)] private float espacoEntreTeclas = 4f;

    [SerializeField] private Vector2 dimensoesRV = new(440f, 250f);
    [SerializeField, Min(0.0001f)] private float escalaRV = 0.00105f;

    private RectTransform paginaLetras, paginaSimbolos;
    private readonly HashSet<TMP_InputField> allowedFieldSet = new HashSet<TMP_InputField>();
    private readonly Dictionary<TMP_InputField, UnityAction<string>> fieldHandlers =
        new Dictionary<TMP_InputField, UnityAction<string>>();
    private readonly Dictionary<Button, UnityAction> buttonHandlers =
        new Dictionary<Button, UnityAction>();

    private TMP_InputField focusedField;
    private GameObject ultimaSelecao;
    private bool capsAtivo;
    private int cursor;
    private int cursorDoRaio;
    private TMP_InputField campoDoRaio;
    private RectTransform botaoCadastro, botaoRecuperacao;
    private Vector2 posicaoCadastro, posicaoRecuperacao;
    private Color corCapsOriginal;
    private Rect areaDasTeclas;
    private Func<bool> isVrActive = () => XRSettings.isDeviceActive;
    private Transform paiOriginal;
    private int indiceOriginal;
    private Vector2 ancoraMinOriginal, ancoraMaxOriginal, pivoOriginal, tamanhoOriginal;
    private Vector3 posicaoOriginal, escalaOriginal;
    private Quaternion rotacaoOriginal;
    private bool posicionado;
    private float seguirDepoisDe;
    private const float AnguloInferiorConfortavel = 35f;
    private readonly Vector3[] cantosAutenticacaoRV = new Vector3[4];
    private RectTransform painelAutenticacaoAjustado;
    private Selectable[] controlesAutenticacao;
    private Vector3 deslocamentoAutenticacaoLocal;

    internal GameObject Painel => keyboardPanel;
    internal bool EditaCampo(TMP_InputField campo) => focusedField == campo && keyboardPanel != null
        && keyboardPanel.activeInHierarchy;

    internal GameObject PainelPara(Transform origem) =>
        focusedField != null && focusedField.transform.IsChildOf(origem) ? keyboardPanel : null;

    private void Awake()
    {
        if (keyboardPanel == gameObject && transform is RectTransform rect)
        {
            paiOriginal = rect.parent;
            indiceOriginal = rect.GetSiblingIndex();
            ancoraMinOriginal = rect.anchorMin;
            ancoraMaxOriginal = rect.anchorMax;
            pivoOriginal = rect.pivot;
            tamanhoOriginal = rect.sizeDelta;
            posicaoOriginal = rect.anchoredPosition3D;
            escalaOriginal = rect.localScale;
            rotacaoOriginal = rect.localRotation;
        }
        SetAllowedFields(allowedFields);
        if (keyboardPanel == gameObject && keyboardPanel.GetComponentsInChildren<Button>(true).Length == 0)
            CriarTeclas();
        BindKeyboardButtons();
        AtualizarCaseDasTeclas();
        if (keyboardPanel != null && keyboardPanel.TryGetComponent<Image>(out var fundo))
            fundo.raycastTarget = false;
    }

    internal void ObservarSelecao(Camera camera)
    {
        var selecao = EventSystem.current?.currentSelectedGameObject;
        if (selecao == ultimaSelecao) return;
        ultimaSelecao = selecao;
        if (focusedField != null && VisibilidadeSenha.EhBotaoDoCampo(selecao, focusedField)) return;
        var campo = selecao != null ? selecao.GetComponentInParent<TMP_InputField>() : null;
        if (campo != null && campo.isActiveAndEnabled && campo.IsInteractable() && !campo.readOnly)
        {
            if (focusedField != campo) AbrirCampo(campo);
            if (!posicionado) Posicionar(camera);
        }
        else if (selecao != null && keyboardPanel != null && !selecao.transform.IsChildOf(keyboardPanel.transform))
        {
            HideKeyboard();
        }
    }

    private void OnDestroy()
    {
        foreach (KeyValuePair<TMP_InputField, UnityAction<string>> pair in fieldHandlers)
        {
            if (pair.Key != null)
            {
                pair.Key.onSelect.RemoveListener(pair.Value);
            }
        }

        foreach (KeyValuePair<Button, UnityAction> pair in buttonHandlers)
        {
            if (pair.Key != null)
            {
                pair.Key.onClick.RemoveListener(pair.Value);
            }
        }
    }

    public void SetAllowedFields(params TMP_InputField[] fields)
    {
        foreach (KeyValuePair<TMP_InputField, UnityAction<string>> pair in fieldHandlers)
        {
            if (pair.Key != null)
            {
                pair.Key.onSelect.RemoveListener(pair.Value);
            }
        }

        fieldHandlers.Clear();
        allowedFieldSet.Clear();
        allowedFields = fields ?? new TMP_InputField[0];

        foreach (TMP_InputField field in allowedFields)
        {
            if (field == null || !allowedFieldSet.Add(field))
            {
                continue;
            }

            TMP_InputField capturedField = field;
            UnityAction<string> handler = value => FocusField(capturedField);
            field.onSelect.AddListener(handler);
            fieldHandlers.Add(field, handler);
        }

        if (focusedField != null && !allowedFieldSet.Contains(focusedField))
        {
            focusedField = null;
            HideKeyboard();
        }
    }

    public bool FocusField(TMP_InputField field)
    {
        if (!isVrActive())
        {
            HideKeyboard();
            return false;
        }

        if (!CampoDisponivel(field) || !allowedFieldSet.Contains(field))
        {
            return false;
        }

        AbrirCampo(field);
        return true;
    }

    private void AbrirCampo(TMP_InputField campo)
    {
        if (!CampoDisponivel(campo))
            return;
        if (focusedField == campo && keyboardPanel != null && keyboardPanel.activeSelf)
            return;
        var modo = ModoJogoManager.Instance;
        if (modo != null) modo.CancelarEntradaTecladoRV();
        focusedField = campo;
        cursor = Mathf.Clamp(campo.stringPosition, 0, campo.text.Length);
        AjustarAcoesLogin(campo);
        if (keyboardPanel == gameObject)
            Posicionar(modo != null ? modo.CameraDaInterfaceRV : Camera.main);
        if (keyboardPanel != null) keyboardPanel.SetActive(true);
        MedirAreaDasTeclas();
        if (posicionado && modo != null && modo.CameraDaInterfaceRV != null && transform is RectTransform rect)
            AjustarFolgaAutenticacao(modo.CameraDaInterfaceRV.transform, rect);
    }

    private void Posicionar(Camera camera)
    {
        if (posicionado || camera == null || keyboardPanel != gameObject || transform is not RectTransform rect
            || !TryGetComponent<Canvas>(out var canvas) || canvas == null)
            return;

        rect.SetParent(null, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
        rect.sizeDelta = dimensoesRV;
        rect.localScale = Vector3.one * escalaRV;
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        seguimento.Reiniciar();
        seguimento.Atualizar(camera.transform.position, RotacaoHorizontal(camera.transform), default, false, 0f);
        ObterPose(seguimento.Posicao, seguimento.Rotacao, rect, out var posicao, out var rotacao);
        rect.SetPositionAndRotation(posicao, rotacao);
        AjustarFolgaAutenticacao(camera.transform, rect);
        seguirDepoisDe = Time.unscaledTime;
        posicionado = true;
    }

    private void ObterPose(Vector3 origem, Quaternion direcao, RectTransform teclado, out Vector3 posicao, out Quaternion rotacao)
    {
        rotacao = direcao * Quaternion.Euler(inclinacaoRV, 0f, 0f);
        posicao = origem + direcao * Vector3.forward * distanciaRV + Vector3.up * deslocamentoVerticalRV;

        float limiteInferior = Mathf.Tan(AnguloInferiorConfortavel * Mathf.Deg2Rad);
        var escala = teclado.lossyScale;
        float elevar = 0f;
        for (int i = 0; i < 2; i++)
        {
            float y = i == 0 ? teclado.rect.yMin : teclado.rect.yMax;
            var borda = Quaternion.Inverse(direcao) * (posicao - origem
                + rotacao * new Vector3(0f, y * escala.y, 0f));
            elevar = Mathf.Max(elevar, -borda.y - borda.z * limiteInferior);
        }
        posicao += Vector3.up * elevar;
    }

    private static Quaternion RotacaoHorizontal(Transform vista)
    {
        Vector3 frente = Vector3.ProjectOnPlane(vista.forward, Vector3.up);
        if (frente.sqrMagnitude < 0.01f)
            frente = Vector3.Cross(vista.right, Vector3.up);
        return Quaternion.LookRotation(frente, Vector3.up);
    }

    private void AjustarFolgaAutenticacao(Transform vista, RectTransform teclado)
    {
        var modo = ModoJogoManager.Instance;
        var painel = modo != null && focusedField != null ? modo.PainelAutenticacaoDoCampoRV(focusedField.transform) : null;
        if (painel != painelAutenticacaoAjustado)
        {
            RestaurarFolgaAutenticacao();
            painelAutenticacaoAjustado = painel;
            controlesAutenticacao = painel != null ? painel.GetComponentsInChildren<Selectable>(true) : null;
        }
        if (painel == null || painel.parent == null) return;

        // Use the level-head view so looking down never drives the keyboard away.
        var inversa = Quaternion.Inverse(RotacaoHorizontal(vista));
        teclado.GetWorldCorners(cantosAutenticacaoRV);
        float topoTeclado = float.NegativeInfinity;
        foreach (var canto in cantosAutenticacaoRV)
        {
            var local = inversa * (canto - vista.position);
            if (local.z > 0f) topoTeclado = Mathf.Max(topoTeclado, local.y / local.z);
        }

        Vector3 elevacaoAnterior = vista.InverseTransformVector(painel.parent.TransformVector(deslocamentoAutenticacaoLocal));
        float elevar = 0f;
        foreach (var controle in controlesAutenticacao)
        {
            if (controle == null || !controle.isActiveAndEnabled || controle.transform is not RectTransform area) continue;
            area.GetWorldCorners(cantosAutenticacaoRV);
            foreach (var canto in cantosAutenticacaoRV)
            {
                var local = vista.InverseTransformPoint(canto) - elevacaoAnterior;
                if (local.z > 0f) elevar = Mathf.Max(elevar, (topoTeclado + 0.04f) * local.z - local.y);
            }
        }

        // The head-locked login can move up to clear the keyboard, with a reversible local offset.
        var deslocamento = painel.parent.InverseTransformVector(vista.up * elevar);
        painel.localPosition += deslocamento - deslocamentoAutenticacaoLocal;
        deslocamentoAutenticacaoLocal = deslocamento;
    }

    private void RestaurarFolgaAutenticacao()
    {
        if (painelAutenticacaoAjustado != null)
            painelAutenticacaoAjustado.localPosition -= deslocamentoAutenticacaoLocal;
        painelAutenticacaoAjustado = null;
        controlesAutenticacao = null;
        deslocamentoAutenticacaoLocal = Vector3.zero;
    }

    internal Rect AreaDasTeclas(Rect areaPadrao) => areaDasTeclas.width > 0f ? areaDasTeclas : areaPadrao;

    private void MedirAreaDasTeclas()
    {
        if (keyboardPanel == null || keyboardPanel.transform is not RectTransform painel) return;
        var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        var cantos = new Vector3[4];
        foreach (var botao in buttonHandlers.Keys)
        {
            if (botao == null || !botao.gameObject.activeInHierarchy) continue;
            ((RectTransform)botao.transform).GetWorldCorners(cantos);
            foreach (var canto in cantos)
            {
                Vector2 local = painel.InverseTransformPoint(canto);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
        }
        if (min.x < max.x && min.y < max.y)
            areaDasTeclas = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private void AjustarAcoesLogin(TMP_InputField campo)
    {
        RestaurarAcoesLogin();
        var painel = campo.GetComponentInParent<AuthenticationUIController>();
        if (painel == null) return;
        painel.ObterAcoesSecundariasDoLogin(campo, out var cadastro, out var recuperacao);
        if (cadastro == null || recuperacao == null || cadastro.parent != recuperacao.parent
            || cadastro.anchorMin != recuperacao.anchorMin || cadastro.anchorMax != recuperacao.anchorMax) return;

        botaoCadastro = cadastro;
        botaoRecuperacao = recuperacao;
        posicaoCadastro = botaoCadastro.anchoredPosition;
        posicaoRecuperacao = botaoRecuperacao.anchoredPosition;
        const float intervalo = 24f;
        float centro = posicaoRecuperacao.x;
        float y = posicaoRecuperacao.y + 8f;
        botaoCadastro.anchoredPosition = new Vector2(centro + (botaoRecuperacao.rect.width + intervalo) / 2f, y);
        botaoRecuperacao.anchoredPosition = new Vector2(centro - (botaoCadastro.rect.width + intervalo) / 2f, y);
    }

    private void RestaurarAcoesLogin()
    {
        if (botaoCadastro != null) botaoCadastro.anchoredPosition = posicaoCadastro;
        if (botaoRecuperacao != null) botaoRecuperacao.anchoredPosition = posicaoRecuperacao;
        botaoCadastro = botaoRecuperacao = null;
    }

    internal void RegistrarCursorDoRaio(Transform alvo, Vector2 tela, Camera camera)
    {
        var campo = alvo.GetComponentInParent<TMP_InputField>();
        if (!CampoDisponivel(campo) || campo.textComponent == null || camera == null
            || VisibilidadeSenha.EhBotaoDoCampo(alvo.gameObject, campo)) return;
        var texto = campo.textComponent;
        int indice = 0;
        if (texto.textInfo.characterCount > 0 && campo.text.Length > 0)
        {
            int caractere = TMP_TextUtilities.GetCursorIndexFromPosition(texto, tela, camera, out var lado);
            if (caractere >= 0 && caractere < texto.textInfo.characterCount)
            {
                var info = texto.textInfo.characterInfo[caractere];
                indice = info.index + (lado == CaretPosition.Right ? info.stringLength : 0);
            }
        }
        campoDoRaio = campo;
        cursorDoRaio = Mathf.Clamp(indice, 0, campo.text.Length);
    }

    internal void AplicarCursorDoRaio()
    {
        if (campoDoRaio == null) return;
        if (CampoDisponivel(campoDoRaio)
            && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == campoDoRaio.gameObject)
        {
            if (focusedField != campoDoRaio) AbrirCampo(campoDoRaio);
            cursor = cursorDoRaio;
            focusedField.stringPosition = cursor;
            if (!focusedField.isFocused) return;
        }
        campoDoRaio = null;
    }

    private readonly PoseConfortavelRV seguimento = new();

    private void LateUpdate()
    {
        var modo = ModoJogoManager.Instance;
        if (!posicionado || !isVrActive() || modo == null || modo.CameraDaInterfaceRV == null
            || !CampoDisponivel(focusedField) || transform is not RectTransform rect)
            return;
        if (modo.TecladoEmUsoRV(rect))
        {
            seguirDepoisDe = Time.unscaledTime + 0.22f;
            return;
        }
        if (Time.unscaledTime < seguirDepoisDe) return;

        var vista = modo.CameraDaInterfaceRV.transform;
        if (!seguimento.Atualizar(vista.position, RotacaoHorizontal(vista), modo.ConfortoTeclado, false, Time.unscaledDeltaTime))
            return;
        ObterPose(seguimento.Posicao, seguimento.Rotacao, rect, out var posicao, out var rotacao);
        rect.SetPositionAndRotation(posicao, rotacao);
        AjustarFolgaAutenticacao(vista, rect);
    }

    private void Update()
    {
        if (keyboardPanel != null && keyboardPanel.activeSelf
            && (!isVrActive() || !CampoDisponivel(focusedField)))
            HideKeyboard();
        else if (focusedField != null && focusedField.isFocused && campoDoRaio == null)
            cursor = focusedField.stringPosition;
    }

    private static bool CampoDisponivel(TMP_InputField campo) =>
        campo != null && campo.isActiveAndEnabled && campo.IsInteractable() && !campo.readOnly
        && ModoJogoManager.PermitePonteiro(campo.transform);

    public void PressKey(string key)
    {
        if (!CampoDisponivel(focusedField) || string.IsNullOrEmpty(key))
        {
            return;
        }

        switch (key)
        {
            case CapsKey:
            case "SHIFT":
                capsAtivo = !capsAtivo;
                AtualizarCaseDasTeclas();
                return;
            case SymbolsKey:
            case LettersKey:
                MostrarPagina(teclaDeSimbolos: key == SymbolsKey);
                return;
            case BackspaceKey:
                DeletePreviousCharacter();
                return;
            case SpaceKey:
                InsertText(" ");
                return;
            case "ENTER":
                if (focusedField.lineType == TMP_InputField.LineType.MultiLineNewline)
                    InsertText("\n");
                return;
            case ClearKey:
                focusedField.text = string.Empty;
                AtualizarCursor(0);
                return;
            case DoneKey:
                focusedField = null;
                HideKeyboard();
                return;
            default:
                InsertText(FormatarTecla(key));
                return;
        }
    }

    public void HideKeyboard()
    {
        var modo = ModoJogoManager.Instance;
        if (modo != null && keyboardPanel != null && keyboardPanel.activeSelf)
            modo.CancelarEntradaTecladoRV();
        if (keyboardPanel != null && keyboardPanel.activeSelf)
        {
            keyboardPanel.SetActive(false);
        }

        focusedField = null;
        campoDoRaio = null;
        capsAtivo = false;
        MostrarPagina(false);
        AtualizarCaseDasTeclas();
        RestaurarAcoesLogin();
        RestaurarFolgaAutenticacao();
        if (posicionado && transform is RectTransform rect && paiOriginal != null)
        {
            rect.SetParent(paiOriginal, false);
            rect.SetSiblingIndex(indiceOriginal);
            rect.anchorMin = ancoraMinOriginal;
            rect.anchorMax = ancoraMaxOriginal;
            rect.pivot = pivoOriginal;
            rect.sizeDelta = tamanhoOriginal;
            rect.anchoredPosition3D = posicaoOriginal;
            rect.localScale = escalaOriginal;
            rect.localRotation = rotacaoOriginal;
        }
        posicionado = false;
    }

    private void BindKeyboardButtons()
    {
        if (keyboardPanel == null)
        {
            return;
        }

        Button[] buttons = keyboardPanel.GetComponentsInChildren<Button>(true);
        foreach (Button button in buttons)
        {
            if (!button.name.StartsWith(KeyPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            string key = button.name.Substring(KeyPrefix.Length);
            if ((key == CapsKey || key == "SHIFT") && button.targetGraphic != null)
                corCapsOriginal = button.targetGraphic.color;
            UnityAction handler = () => PressKey(key);
            button.onClick.AddListener(handler);
            buttonHandlers.Add(button, handler);
        }
    }

    private string FormatarTecla(string tecla) => capsAtivo ? tecla.ToUpperInvariant() : tecla.ToLowerInvariant();

    private void AtualizarCaseDasTeclas()
    {
        foreach (var botao in buttonHandlers.Keys)
        {
            if (botao == null) continue;
            string tecla = botao.name.Substring(KeyPrefix.Length);
            var legenda = botao.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tecla == CapsKey || tecla == "SHIFT")
            {
                if (legenda != null) legenda.text = capsAtivo ? "SHIFT ON" : "Shift";
                if (botao.targetGraphic != null)
                    botao.targetGraphic.color = capsAtivo ? CorCapsAtivo : corCapsOriginal;
            }
            else if (tecla.Length == 1 && char.IsLetter(tecla[0]) && legenda != null)
                legenda.text = FormatarTecla(tecla);
        }
    }

    private void CriarTeclas()
    {
        paginaLetras = CriarPagina("Letras", new[]
        {
            new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" },
            new[] { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P" },
            new[] { "A", "S", "D", "F", "G", "H", "J", "K", "L" },
            new[] { "SHIFT", "Z", "X", "C", "V", "B", "N", "M", BackspaceKey },
            new[] { SymbolsKey, ",", SpaceKey, ".", "ENTER", DoneKey }
        });
        paginaSimbolos = CriarPagina("Símbolos", new[]
        {
            new[] { "@", "#", "$", "%", "&", "*", "-", "_", "+", "=" },
            new[] { "Á", "É", "Í", "Ó", "Ú", "À", "(", ")", "[", "]" },
            new[] { "Ç", "Ã", "Õ", "Ê", "Ô", "Â", "Ü", "{", "}" },
            new[] { "SHIFT", "?", "!", "'", "/", ":", ";", "^", "~", BackspaceKey },
            new[] { LettersKey, ClearKey, SpaceKey, ".", "ENTER", DoneKey }
        });
        MostrarPagina(false);
        if (TryGetComponent<Image>(out var fundo))
            fundo.color = new Color32(23, 29, 41, 255);
    }

    private void MostrarPagina(bool teclaDeSimbolos)
    {
        if (paginaLetras == null || paginaSimbolos == null) return;
        paginaLetras.gameObject.SetActive(!teclaDeSimbolos);
        paginaSimbolos.gameObject.SetActive(teclaDeSimbolos);
        MedirAreaDasTeclas();
    }

    private RectTransform CriarPagina(string nome, string[][] linhas)
    {
        var pagina = (RectTransform)new GameObject(nome, typeof(RectTransform)).transform;
        pagina.SetParent(transform, false);
        pagina.anchorMin = Vector2.zero;
        pagina.anchorMax = Vector2.one;
        pagina.offsetMin = pagina.offsetMax = Vector2.zero;
        // The home row is slightly inset. Both pages share the same outer bounds.
        float larguraUtil = Mathf.Max(100f, dimensoesRV.x - 20f);
        float alturaLinha = Mathf.Max(12f, (dimensoesRV.y - 20f) / linhas.Length);
        for (int linha = 0; linha < linhas.Length; linha++)
        {
            var teclas = linhas[linha];
            float pesoTotal = 0f;
            foreach (var tecla in teclas) pesoTotal += PesoDaTecla(tecla);
            float larguraLinha = linha == 2 ? larguraUtil * 0.93f : larguraUtil;
            float x = -larguraLinha * 0.5f;
            foreach (var tecla in teclas)
            {
                var objeto = new GameObject(KeyPrefix + tecla, typeof(RectTransform), typeof(Image), typeof(Button));
                var rect = (RectTransform)objeto.transform;
                rect.SetParent(pagina, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                float largura = larguraLinha * PesoDaTecla(tecla) / pesoTotal;
                rect.sizeDelta = new Vector2(largura - espacoEntreTeclas, alturaLinha - espacoEntreTeclas);
                rect.anchoredPosition = new Vector2(x + largura * 0.5f, -10f - (linha + 0.5f) * alturaLinha);
                x += largura;
                var imagem = objeto.GetComponent<Image>();
                imagem.color = tecla == DoneKey ? new Color32(38, 99, 172, 255)
                    : tecla.Length > 1 && tecla != SpaceKey ? new Color32(42, 53, 70, 255)
                    : new Color32(56, 70, 91, 255);

                var texto = new GameObject("Legenda", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                texto.rectTransform.SetParent(rect, false);
                texto.rectTransform.anchorMin = Vector2.zero;
                texto.rectTransform.anchorMax = Vector2.one;
                texto.rectTransform.offsetMin = Vector2.one * 2f;
                texto.rectTransform.offsetMax = -Vector2.one * 2f;
                texto.text = tecla switch
                {
                    SymbolsKey => "123+", LettersKey => "ABC", BackspaceKey => "Del",
                    SpaceKey => "Space", DoneKey => "Done", ClearKey => "Clear", "ENTER" => "Enter", _ => tecla
                };
                texto.fontSize = 18f;
                texto.enableAutoSizing = true;
                texto.fontSizeMin = 11f;
                texto.fontSizeMax = 18f;
                texto.alignment = TextAlignmentOptions.Center;
                texto.raycastTarget = false;
            }
        }
        return pagina;
    }

    private static float PesoDaTecla(string tecla) => tecla switch
    {
        SpaceKey => 4.4f,
        SymbolsKey or LettersKey or DoneKey or "ENTER" => 1.55f,
        "SHIFT" or BackspaceKey or ClearKey => 1.45f,
        _ => 1f
    };

    private (int Inicio, int Fim) SelecaoDoCampo(int tamanho)
    {
        if (focusedField == campoDoRaio) return (Mathf.Clamp(cursor, 0, tamanho), Mathf.Clamp(cursor, 0, tamanho));
        int a = Mathf.Clamp(focusedField.selectionStringAnchorPosition, 0, tamanho);
        int b = Mathf.Clamp(focusedField.selectionStringFocusPosition, 0, tamanho);
        return a <= b ? (a, b) : (b, a);
    }

    private void InsertText(string value)
    {
        string currentText = focusedField.text ?? string.Empty;
        var (caret, fim) = SelecaoDoCampo(currentText.Length);
        if (focusedField.characterLimit > 0 && currentText.Length - (fim - caret) + value.Length > focusedField.characterLimit)
            return;
        if (focusedField.characterValidation == TMP_InputField.CharacterValidation.Digit
            || focusedField.characterValidation == TMP_InputField.CharacterValidation.Integer)
        {
            if (value.Length != 1 || value[0] < '0' || value[0] > '9') return;
        }
        if (focusedField.onValidateInput != null)
        {
            char validado = focusedField.onValidateInput(currentText, caret, value[0]);
            if (validado == '\0') return;
            value = validado.ToString();
        }
        focusedField.text = currentText.Remove(caret, fim - caret).Insert(caret, value);
        AtualizarCursor(caret + value.Length);
    }

    private void DeletePreviousCharacter()
    {
        string currentText = focusedField.text ?? string.Empty;
        var (caret, fim) = SelecaoDoCampo(currentText.Length);
        if (fim > caret)
        {
            focusedField.text = currentText.Remove(caret, fim - caret);
            AtualizarCursor(caret);
            return;
        }
        if (caret == 0) return;

        int inicio = caret - 1;
        if (inicio > 0 && char.IsSurrogatePair(currentText, inicio - 1)) inicio--;
        focusedField.text = currentText.Remove(inicio, caret - inicio);
        AtualizarCursor(inicio);
    }

    internal void ManterFocoAoAlternarSenha(TMP_InputField campo)
    {
        if (EditaCampo(campo)) AtualizarCursor(cursor);
    }

    private void AtualizarCursor(int indice)
    {
        cursor = Mathf.Clamp(indice, 0, focusedField.text.Length);
        focusedField.stringPosition = cursor;

        var eventos = EventSystem.current;
        if (eventos != null && eventos.currentSelectedGameObject != focusedField.gameObject)
        {
            campoDoRaio = focusedField;
            cursorDoRaio = cursor;
            eventos.SetSelectedGameObject(focusedField.gameObject);
            focusedField.ActivateInputField();
        }
    }
}
