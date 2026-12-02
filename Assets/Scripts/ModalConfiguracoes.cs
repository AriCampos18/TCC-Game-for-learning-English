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

    [SerializeField] private GameObject areaTurn;
    [SerializeField] private SnapTurnProvider snapTurn;
    [SerializeField] private ContinuousTurnProvider smoothTurn;

    private TMP_Text statusSave;
    private readonly System.Collections.Generic.Dictionary<RectTransform, (Vector2 min, Vector2 max,
        Vector2 tamanho, Vector2 posicao)> posicoesOriginais = new();
    private bool layoutDesktop;
    private GameObject rotuloTurn;
    private bool rotuloTurnOriginal;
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
        if (botaoSmooth != null) botaoSmooth.onClick.AddListener(MudarModoTurn);
        if (botaoSnap != null && botaoSnap != botaoSmooth) botaoSnap.onClick.AddListener(MudarModoTurn);
    }

    private void OnEnable()
    {
        if (modalGerenciarExs == null)
            modalGerenciarExs = VinculosModaisTcc.Painel(gameObject, "ModalGerenciarExercicios");
        AtualizarBotoes();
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

    public void AbrirGerenciarExs()
    {
        if (modalGerenciarExs == null)
            modalGerenciarExs = VinculosModaisTcc.Painel(gameObject, "ModalGerenciarExercicios");
        if (!ModalGerenciarExercicios.TemAcesso)
            return;
        if (modalGerenciarExs != null && modalGerenciarExs.TryGetComponent<ModalGerenciarExercicios>(out var gerenciar)
            && gerenciar.Abrir(this))
            gameObject.SetActive(false);
    }

    private void Update() => AtualizarBotoes();

    private void AtualizarBotoes()
    {
        var checkpoint = CheckpointJogo.Instance;
        if (botaoSave != null) botaoSave.interactable = checkpoint?.PodeSalvarManual == true;
        if (botaoLogout != null) botaoLogout.interactable = checkpoint != null;
#if UNITY_EDITOR
        if (checkpoint == null && CheckpointDinamicoEditor.Ativo != null)
        {
            if (botaoSave != null) botaoSave.interactable = true;
            if (botaoLogout != null) botaoLogout.interactable = true;
        }
#endif
        if (botaoGerenciarExs != null) {
            bool admin = ModalGerenciarExercicios.TemAcesso;
            if (botaoGerenciarExs.gameObject.activeSelf != admin)
                botaoGerenciarExs.gameObject.SetActive(admin);
            botaoGerenciarExs.interactable = admin && modalGerenciarExs != null
                && modalGerenciarExs.GetComponent<ModalGerenciarExercicios>() != null;
        }
        if (statusSave != null)
        {
            string texto = checkpoint?.Status ?? "Checkpoint indisponível";
#if UNITY_EDITOR
            if (checkpoint == null && CheckpointDinamicoEditor.Ativo is { } piloto)
                texto = piloto.Status;
#endif
            if (checkpoint != null && SessaoCenario.Atual.EmJogo && CheckpointJogo.PodeAvancar)
                texto += checkpoint.TemMarcoInterno ? " • marco interno do cenário" : " • retomada na entrada";
            if (statusSave.text != texto)
                statusSave.text = texto;
        }

        bool vr = XRSettings.isDeviceActive;
        AplicarLayoutDesktop(!vr);
        if (statusSave != null && botaoSave != null && botaoSave.transform is RectTransform salvar)
        {
            var status = statusSave.rectTransform;
            status.anchorMin = salvar.anchorMin;
            status.anchorMax = salvar.anchorMax;
            status.sizeDelta = new Vector2(Mathf.Max(278f, salvar.rect.width), 30f);
            status.anchoredPosition = salvar.anchoredPosition + Vector2.down * (salvar.rect.height / 2f + 17f);
        }
        if (areaTurn != null && areaTurn.activeSelf != vr)
            areaTurn.SetActive(vr);

        bool smooth = checkpoint?.ModoGiro == "smooth";
        bool disponivel = vr && checkpoint?.PodeAlterarGiro == true
            && snapTurn != null && smoothTurn != null;
        AtualizarBotaoTurn(botaoSnap, vr && (!smooth || botaoSmooth == null), disponivel);
        if (botaoSmooth != botaoSnap)
            AtualizarBotaoTurn(botaoSmooth, vr && (smooth || botaoSnap == null), disponivel);
    }

    private void AplicarLayoutDesktop(bool desktop)
    {
        if (layoutDesktop == desktop) return;
        layoutDesktop = desktop;
        if (!desktop)
        {
            foreach (var item in posicoesOriginais)
            {
                if (item.Key == null) continue;
                item.Key.anchorMin = item.Value.min;
                item.Key.anchorMax = item.Value.max;
                item.Key.sizeDelta = item.Value.tamanho;
                item.Key.anchoredPosition = item.Value.posicao;
            }
            posicoesOriginais.Clear();
            if (rotuloTurn != null) rotuloTurn.SetActive(rotuloTurnOriginal);
            return;
        }

        rotuloTurn = transform.Find("TurnType")?.gameObject;
        if (rotuloTurn != null)
        {
            rotuloTurnOriginal = rotuloTurn.activeSelf;
            rotuloTurn.SetActive(false);
        }

        Posicionar(botaoFecharConfig, new Vector2(195f, -42f), 44f);
        Posicionar(botaoInstrucoes, new Vector2(0f, -105f), 320f);
        Posicionar(botaoGerenciarExs, new Vector2(0f, -164f), 320f);
        Posicionar(botaoSave, new Vector2(0f, -247f), 320f);
        Posicionar(botaoLogout, new Vector2(-84f, -380f), 152f);
        Posicionar(botaoSairJogo, new Vector2(84f, -380f), 152f);
    }

    private void Posicionar(Button botao, Vector2 posicao, float largura)
    {
        if (botao == null || botao.transform is not RectTransform rect || rect.parent != transform) return;
        posicoesOriginais.Add(rect, (rect.anchorMin, rect.anchorMax, rect.sizeDelta, rect.anchoredPosition));
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(largura, 44f);
        rect.anchoredPosition = posicao;
    }

    private static void AtualizarBotaoTurn(Button botao, bool visivel, bool habilitado)
    {
        if (botao == null)
            return;
        if (botao.gameObject.activeSelf != visivel)
            botao.gameObject.SetActive(visivel);
        if (botao.interactable != habilitado)
            botao.interactable = habilitado;
    }

    public void Logout()
    {
        if (CheckpointJogo.Instance != null)
            _ = CheckpointJogo.Instance.Logout();
#if UNITY_EDITOR
        else if (CheckpointDinamicoEditor.Ativo is { } dinamico)
            _ = dinamico.SalvarOuSair(true);
#endif
    }

    public void Save()
    {
        if (CheckpointJogo.Instance != null)
            _ = CheckpointJogo.Instance.SalvarManual();
#if UNITY_EDITOR
        else if (CheckpointDinamicoEditor.Ativo is { } dinamico)
            _ = dinamico.SalvarOuSair(false);
#endif
    }

    public void SairJogo()
    {
        if (CheckpointJogo.Instance != null)
            _ = CheckpointJogo.Instance.Sair();
        else
            Application.Quit();
    }

    public void MudarModoTurn()
    {
        var checkpoint = CheckpointJogo.Instance;
        if (!XRSettings.isDeviceActive || checkpoint == null || snapTurn == null || smoothTurn == null)
            return;
        string modo = checkpoint.ModoGiro == "snap" ? "smooth" : "snap";
        checkpoint.AlterarModoGiro(modo);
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
