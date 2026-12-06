using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

public class ModalConfiguracoes : MonoBehaviour
{
    public GameObject modalGerenciarExs, modalInstrucoes;
    public Button botaoSmooth, botaoSnap;
    public Button botaoLogout, botaoInstrucoes, botaoSave, botaoSairJogo;
    public Button botaoGerenciarExs, botaoFecharConfig;

    [SerializeField] private GameObject modalCreditos;
    [SerializeField] private Button botaoCreditos, botaoVoltarCreditos;
    [SerializeField] private ScrollRect scrollCreditos;
    [SerializeField] private GameObject areaTurn;

    internal GameObject PainelCreditos => modalCreditos;
    private bool creditosPreparados;
    private bool layoutAplicado, layoutVR, layoutAdmin;
    [SerializeField] private SnapTurnProvider snapTurn;
    [SerializeField] private ContinuousTurnProvider smoothTurn;

    private TMP_Text statusSave;
    private Button botaoModoXR;
    private TMP_Text textoModoXR;
    private BotaoConfiguracoes abertura;

    private void Awake()
    {
        var paiTurn = botaoSnap != null ? botaoSnap.transform.parent : null;
        if (areaTurn == null && paiTurn != null && paiTurn != transform && paiTurn.IsChildOf(transform)
            && botaoSmooth != null && botaoSmooth.transform.parent == paiTurn)
            areaTurn = paiTurn.gameObject;

        if (botaoLogout != null) botaoLogout.onClick.AddListener(Logout);
        if (botaoInstrucoes != null) botaoInstrucoes.onClick.AddListener(AbrirInstrcoes);
        if (botaoSave != null)
        {
            var textoSave = botaoSave.GetComponentInChildren<TMP_Text>(true);
            if (textoSave != null)
            {
                textoSave.text = "Salvar";
                statusSave = Instantiate(textoSave, transform, false);
                statusSave.name = "Status do salvamento";
                statusSave.raycastTarget = false;
                statusSave.enableAutoSizing = true;
                statusSave.fontSizeMin = 12f;
                statusSave.fontSizeMax = 17f;
                statusSave.alignment = TextAlignmentOptions.Center;
                statusSave.rectTransform.pivot = Vector2.one * 0.5f;
            }
            botaoSave.onClick.AddListener(Save);
        }
        if (botaoSairJogo != null) botaoSairJogo.onClick.AddListener(SairJogo);
        if (botaoGerenciarExs != null) botaoGerenciarExs.onClick.AddListener(AbrirGerenciarExs);
        if (botaoFecharConfig != null) botaoFecharConfig.onClick.AddListener(Fechar);
        if (botaoSmooth != null) botaoSmooth.onClick.AddListener(SelecionarSmooth);
        if (botaoSnap != null && botaoSnap != botaoSmooth) botaoSnap.onClick.AddListener(SelecionarSnap);
    }

    private void OnEnable()
    {
        if (modalGerenciarExs == null)
            modalGerenciarExs = VinculosModaisTcc.Painel(gameObject, "ModalGerenciarExercicios");
        InicializarCreditos();
        var modo = ModoJogoManager.Instance;
        if (botaoModoXR == null && modo != null && modo.PodeAlternarXR && botaoInstrucoes != null)
        {
            botaoModoXR = Instantiate(botaoInstrucoes, transform, false);
            botaoModoXR.name = "BotaoModoXR";
            botaoModoXR.onClick = new Button.ButtonClickedEvent();
            botaoModoXR.onClick.AddListener(() => ModoJogoManager.Instance?.AlternarXR());
            textoModoXR = botaoModoXR.GetComponentInChildren<TMP_Text>(true);
            layoutAplicado = false;
        }
        AtualizarBotoes();
    }

    internal void InicializarCreditos()
    {
        if (modalCreditos == null)
            modalCreditos = VinculosModaisTcc.Painel(gameObject, "ModalCr\u00e9ditos");
        if (modalCreditos == null)
            modalCreditos = VinculosModaisTcc.Painel(gameObject, "ModalCreditos");
        if (modalCreditos != null && modalCreditos != gameObject && !transform.IsChildOf(modalCreditos.transform))
            modalCreditos.SetActive(false);
        if (botaoCreditos == null)
            botaoCreditos = ModalCreditosUI.EncontrarBotao(gameObject, "Cr\u00e9ditos");
        ModalCreditosUI.Ligar(botaoCreditos, AbrirCreditos);
    }

    public void AbrirCreditos()
    {
        if (!isActiveAndEnabled || modalCreditos == null || modalCreditos == gameObject
            || transform.IsChildOf(modalCreditos.transform) || modalCreditos.transform is not RectTransform painel)
        {
            Debug.LogWarning("Configura\u00e7\u00f5es: vincule o ModalCr\u00e9ditos.", this);
            return;
        }
        if (!creditosPreparados)
        {
            if (scrollCreditos == null)
                scrollCreditos = modalCreditos.GetComponentInChildren<ScrollRect>(true);
            var modelo = botaoCreditos != null ? botaoCreditos.GetComponentInChildren<TMP_Text>(true) : null;
            if (scrollCreditos == null || !scrollCreditos.transform.IsChildOf(painel) || modelo == null)
            {
                Debug.LogWarning("Cr\u00e9ditos: vincule a ScrollView do painel e um bot\u00e3o com r\u00f3tulo TextMeshPro.", this);
                return;
            }
            if (botaoVoltarCreditos == null)
                botaoVoltarCreditos = ModalCreditosUI.EncontrarBotao(modalCreditos, "Voltar");
            if (botaoVoltarCreditos == null)
                botaoVoltarCreditos = ModalCreditosUI.CriarBotao(painel, modelo, "Voltar");
            if (!botaoVoltarCreditos.transform.IsChildOf(painel)
                || !ModalCreditosUI.Ligar(botaoVoltarCreditos, VoltarDosCreditos))
                return;
            if (painel.IsChildOf(transform))
                painel.SetParent(transform.parent, true);
            ModalCreditosUI.Preparar(scrollCreditos, painel, botaoVoltarCreditos, modelo);
            creditosPreparados = true;
        }

        gameObject.SetActive(false);
        modalCreditos.SetActive(true);
        ModalCreditosUI.IrAoInicio(scrollCreditos);
        abertura?.AtualizarNavegacao();
    }

    public void VoltarDosCreditos()
    {
        if (modalCreditos == null || !modalCreditos.activeInHierarchy) return;
        modalCreditos.SetActive(false);
        gameObject.SetActive(true);
        abertura?.AtualizarNavegacao();
    }

    private void OnDestroy()
    {
        if (botaoCreditos != null) botaoCreditos.onClick.RemoveListener(AbrirCreditos);
        if (botaoVoltarCreditos != null) botaoVoltarCreditos.onClick.RemoveListener(VoltarDosCreditos);
    }

    internal void VincularAbertura(BotaoConfiguracoes origem) => abertura = origem;

    public void AbrirInstrcoes()
    {
        var instrucoes = modalInstrucoes != null ? modalInstrucoes.GetComponent<ModalInstrucoes>() : null;
        if (instrucoes == null)
        {
            Debug.LogWarning("Configurações: associe o objeto com ModalInstrucoes.", this);
            return;
        }

        instrucoes.AbrirPelasConfiguracoes(this);
        gameObject.SetActive(false);
    }

    internal void AtualizarFocoAdministrativoRV()
    {
        if (XRSettings.isDeviceActive && abertura != null)
            abertura.AtualizarNavegacao();
    }

    public void AbrirGerenciarExs()
    {
        if (modalGerenciarExs == null)
            modalGerenciarExs = VinculosModaisTcc.Painel(gameObject, "ModalGerenciarExercicios");
        if (!ModalGerenciarExercicios.TemAcesso)
            return;
        if (modalGerenciarExs != null && modalGerenciarExs.TryGetComponent<ModalGerenciarExercicios>(out var gerenciar)
            && gerenciar.Abrir(this))
        {
            gameObject.SetActive(false);
            AtualizarFocoAdministrativoRV();
        }
    }

    private void Update() => AtualizarBotoes();

    private void AtualizarBotoes()
    {
        var checkpoint = CheckpointJogo.Instance;
        if (botaoSave != null) botaoSave.interactable = checkpoint?.PodeSalvarManual == true;
        if (botaoLogout != null) botaoLogout.interactable = checkpoint != null;

        if (checkpoint == null && CheckpointDinamicoEditor.Ativo != null)
        {
            if (botaoSave != null) botaoSave.interactable = true;
            if (botaoLogout != null) botaoLogout.interactable = true;
        }
        if (botaoGerenciarExs != null) {
            var sessao = AuthenticationUIController.Instance?.Session;
            sessao?.RenovarAcessoAdministrativoSeExpirado();
            bool admin = ModalGerenciarExercicios.TemAcesso;
            bool visivel = admin || sessao?.RenovacaoAdministrativaPendente == true;
            if (botaoGerenciarExs.gameObject.activeSelf != visivel)
                botaoGerenciarExs.gameObject.SetActive(visivel);
            botaoGerenciarExs.interactable = admin && modalGerenciarExs != null
                && modalGerenciarExs.GetComponent<ModalGerenciarExercicios>() != null;
        }
        if (statusSave != null)
        {
            string texto = checkpoint?.Status ?? "Checkpoint indisponível";

            if (checkpoint == null && CheckpointDinamicoEditor.Ativo is { } piloto)
                texto = piloto.Status;
            if (checkpoint != null && SessaoCenario.Atual.EmJogo && CheckpointJogo.PodeAvancar)
                texto += checkpoint.TemMarcoInterno ? " • marco interno do cenário" : " • retomada na entrada";
            if (statusSave.text != texto)
                statusSave.text = texto;
        }

        bool vr = XRSettings.isDeviceActive;
        var modo = ModoJogoManager.Instance;
        if (botaoModoXR != null && modo != null)
        {
            botaoModoXR.interactable = !modo.AlternandoXR;
            string rotulo = modo.AlternandoXR ? "Alternando modo…"
                : vr ? "Voltar ao desktop" : modo.EstadoDoXR ?? "Iniciar RV";
            if (textoModoXR != null && textoModoXR.text != rotulo)
                textoModoXR.text = rotulo;
        }
        AplicarLayout(vr, botaoGerenciarExs != null && botaoGerenciarExs.gameObject.activeSelf);
        if (areaTurn != null && areaTurn.activeSelf != vr)
            areaTurn.SetActive(vr);

        bool smooth = ModoGiroAtual == "smooth";
        bool disponivel = vr && PodeEscolherTurn
            && snapTurn != null && smoothTurn != null;
        AtualizarBotaoTurn(botaoSnap, vr, disponivel, smooth ? "Snap Turn" : "Snap Turn (*)");
        if (botaoSmooth != botaoSnap)
            AtualizarBotaoTurn(botaoSmooth, vr, disponivel, smooth ? "Smooth Turn (*)" : "Smooth Turn");
    }

    private void AplicarLayout(bool vr, bool admin)
    {
        if (layoutAplicado && layoutVR == vr && layoutAdmin == admin) return;
        var grupo = GetComponent<LayoutGroup>();
        if (grupo != null) grupo.enabled = false;
        layoutAplicado = true;
        layoutVR = vr;
        layoutAdmin = admin;

        var rotuloTurn = transform.Find("TurnType");
        if (rotuloTurn != null) rotuloTurn.gameObject.SetActive(vr);
        var botoes = new System.Collections.Generic.List<Button>();
        if (botaoInstrucoes != null) botoes.Add(botaoInstrucoes);
        if (admin && botaoGerenciarExs != null) botoes.Add(botaoGerenciarExs);
        if (botaoCreditos != null) botoes.Add(botaoCreditos);
        if (botaoModoXR != null) botoes.Add(botaoModoXR);

        float topo = vr ? .65f : .84f;
        if (vr)
        {
            if (rotuloTurn is RectTransform rotulo && rotulo.parent == transform)
                ModalCreditosUI.Posicionar(rotulo, .18f, .82f, .85f, .94f);
            if (areaTurn != null && areaTurn.transform is RectTransform area && area.parent == transform)
                ModalCreditosUI.Posicionar(area, .18f, .82f, .70f, .84f);
            Posicionar(botaoSnap, .18f, .82f, .70f, .83f);
            Posicionar(botaoSmooth, .18f, .82f, .70f, .83f);
            if (areaTurn != null)
            {
                if (areaTurn.TryGetComponent<LayoutGroup>(out var grupoTurn)) grupoTurn.enabled = false;
                PosicionarTurn(botaoSnap, 0f, .48f);
                PosicionarTurn(botaoSmooth, .52f, 1f);
            }
        }
        if (botaoSave != null) botoes.Add(botaoSave);
        float pitch = Mathf.Min(.125f, (topo - .29f) / Mathf.Max(1, botoes.Count));
        foreach (var botao in botoes)
        {
            Posicionar(botao, .18f, .82f, topo - pitch * .84f, topo);
            topo -= pitch;
        }
        if (statusSave != null)
            ModalCreditosUI.Posicionar(statusSave.rectTransform, .08f, .92f, .155f, .265f);
        Posicionar(botaoLogout, .18f, .485f, .035f, .145f);
        Posicionar(botaoSairJogo, .515f, .82f, .035f, .145f);
        Posicionar(botaoFecharConfig, .86f, .96f, .865f, .97f, false);
    }

    private void PosicionarTurn(Button botao, float esquerda, float direita)
    {
        if (botao == null || botao.transform is not RectTransform rect || rect.parent != areaTurn.transform)
            return;
        ModalCreditosUI.Posicionar(rect, esquerda, direita, 0f, 1f);
        var texto = botao.GetComponentInChildren<TMP_Text>(true);
        if (texto == null) return;
        ModalCreditosUI.Posicionar(texto.rectTransform, .04f, .96f, .02f, .98f);
        texto.alignment = TextAlignmentOptions.Center;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 12f;
        texto.fontSizeMax = 22f;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private void Posicionar(Button botao, float esquerda, float direita, float baixo, float alto, bool padronizar = true)
    {
        if (botao == null || botao.transform is not RectTransform rect || rect.parent != transform) return;
        ModalCreditosUI.Posicionar(rect, esquerda, direita, baixo, alto);
        if (!padronizar) return;
        if (botaoInstrucoes != null && botao != botaoInstrucoes)
        {
            botao.colors = botaoInstrucoes.colors;
            if (botao.targetGraphic != null && botaoInstrucoes.targetGraphic != null)
                botao.targetGraphic.color = botaoInstrucoes.targetGraphic.color;
        }
        var texto = botao.GetComponentInChildren<TMP_Text>(true);
        if (texto != null)
        {
            texto.alignment = TextAlignmentOptions.Center;
            texto.enableAutoSizing = true;
            texto.fontSizeMin = Mathf.Min(texto.fontSize, 12f);
            texto.fontSizeMax = Mathf.Max(texto.fontSizeMin, texto.fontSize);
        }
    }

    private static void AtualizarBotaoTurn(Button botao, bool visivel, bool habilitado, string rotulo)
    {
        if (botao == null)
            return;
        if (botao.gameObject.activeSelf != visivel)
            botao.gameObject.SetActive(visivel);
        if (botao.interactable != habilitado)
            botao.interactable = habilitado;
        var texto = botao.GetComponentInChildren<TMP_Text>(true);
        if (texto != null && texto.text != rotulo) texto.text = rotulo;
    }

    public void Logout()
    {
        if (CheckpointJogo.Instance != null)
            _ = CheckpointJogo.Instance.Logout();

        else if (CheckpointDinamicoEditor.Ativo is { } dinamico)
            _ = dinamico.SalvarOuSair(true);
    }

    public void Save()
    {
        if (CheckpointJogo.Instance != null)
            _ = CheckpointJogo.Instance.SalvarManual();

        else if (CheckpointDinamicoEditor.Ativo is { } dinamico)
            _ = dinamico.SalvarOuSair(false);
    }

    public void SairJogo()
    {
        if (CheckpointJogo.Instance != null)
            _ = CheckpointJogo.Instance.Sair();
        else
            Application.Quit();
    }

    private static string ChaveTurnDaConta()
    {
        var autenticacao = AuthenticationUIController.Instance;
        var sessao = autenticacao != null ? autenticacao.Session : null;
        return sessao?.AuthenticatedUserId is int conta
            ? $"TCC.RV.Turn.{autenticacao.BackendBaseUrl}.{conta}" : null;
    }

    private static bool PodeEscolherTurn => CheckpointJogo.Instance?.PodeAlterarGiro == true
        || CheckpointDinamicoEditor.Ativo?.CorrespondeAoAtendimentoAtual() == true && ChaveTurnDaConta() != null;

    internal static string ModoGiroAtual
    {
        get
        {
            var checkpoint = CheckpointJogo.Instance;
            if (checkpoint?.PodeAlterarGiro == true) return checkpoint.ModoGiro;
            var chave = ChaveTurnDaConta();
            return chave != null && PlayerPrefs.GetString(chave, checkpoint?.ModoGiro ?? "snap") == "smooth"
                ? "smooth" : "snap";
        }
    }

    public void MudarModoTurn() => DefinirTurn(ModoGiroAtual == "smooth" ? "snap" : "smooth");
    private void SelecionarSnap() => DefinirTurn("snap");
    private void SelecionarSmooth() => DefinirTurn("smooth");

    private void DefinirTurn(string modo)
    {
        if (!XRSettings.isDeviceActive || !PodeEscolherTurn || snapTurn == null || smoothTurn == null)
            return;
        var checkpoint = CheckpointJogo.Instance;
        if (checkpoint?.PodeAlterarGiro == true && !checkpoint.AlterarModoGiro(modo)) return;
        var chave = ChaveTurnDaConta();
        if (chave != null)
        {
            PlayerPrefs.SetString(chave, modo);
            PlayerPrefs.Save();
        }
        AtualizarBotoes();
    }

    internal void AplicarPreferenciaTurn(string modo, bool permitir)
    {
        if (snapTurn == null || smoothTurn == null)
            return;
        if (modo == "smooth")
        {
            snapTurn.enabled = false;
            smoothTurn.enabled = permitir;
        }
        else
        {
            smoothTurn.enabled = false;
            snapTurn.enabled = permitir;
        }
    }

    public void Fechar()
    {
        if (abertura != null)
            abertura.FecharConfiguracoes();
        else
            gameObject.SetActive(false);
    }
}
