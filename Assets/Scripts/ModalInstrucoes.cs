
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

public class ModalInstrucoes : MonoBehaviour
{
    [Header("Botões")]
    public Button botaoPlay;
    public Button botaoAjuda;

    [Header("Painéis de instruções")]
    public GameObject painelInstrucoesPC;
    public GameObject painelInstrucoesVR;

    [Header("Outros modais")]
    public GameObject modalInstrucoes;
    public GameObject modalMissoes;
    public GameObject modalBarraProgressao;
    public GameObject modalSelecaoCenario;

    [Header("Elementos do jogo")]
    public GameObject crosshair;

    public bool jogoJaComecou = false;

    private ModalConfiguracoes voltarPara;
    private TMP_Text textoBotaoPlay;
    private string textoOriginal;
    private ScrollRect listaRV;
    private bool modoExibidoRV;
    private Vector2 tamanhoInstrucoesRV;

    private void Awake()
    {
        if (botaoPlay != null)
        {
            textoBotaoPlay = botaoPlay.GetComponentInChildren<TMP_Text>(true);
            textoOriginal = textoBotaoPlay?.text;
            botaoPlay.onClick.AddListener(ComecarJogo);
        }
    }

    private void Start()
    {
        if (voltarPara == null)
            FindObjectOfType<FirstPlayerController>()?.DesativarControle();
    }

    private void OnEnable()
    {
        AtualizarModoDasInstrucoes(XRSettings.isDeviceActive);
        if (textoBotaoPlay != null)
            textoBotaoPlay.text = voltarPara != null ? "Voltar" : textoOriginal;
    }

    private void LateUpdate()
    {
        bool rv = XRSettings.isDeviceActive;
        if (rv != modoExibidoRV)
            AtualizarModoDasInstrucoes(rv);
        else if (rv && painelInstrucoesVR != null
            && painelInstrucoesVR.transform is RectTransform viewport && viewport.rect.size != tamanhoInstrucoesRV)
            OrganizarInstrucoesRV();
    }

    private void AtualizarModoDasInstrucoes(bool estaEmVR)
    {
        modoExibidoRV = estaEmVR;
        if (painelInstrucoesPC != null)
            painelInstrucoesPC.SetActive(!estaEmVR);

        if (painelInstrucoesVR != null)
            painelInstrucoesVR.SetActive(estaEmVR);

        if (estaEmVR)
            OrganizarInstrucoesRV();
    }

    private void OrganizarInstrucoesRV()
    {
        if (painelInstrucoesVR == null || painelInstrucoesVR.transform is not RectTransform viewport
            || viewport.Find("ListaInstrucoesRV") is not RectTransform lista) return;
        if (viewport.TryGetComponent<LayoutElement>(out var faixa)) faixa.ignoreLayout = true;
        if (lista.TryGetComponent<LayoutGroup>(out var grupo)) grupo.enabled = false;
        ModalCreditosUI.Posicionar(viewport, .08f, .92f, .18f, .82f);
        if (listaRV == null)
        {
            listaRV = viewport.gameObject.AddComponent<ScrollRect>();
            listaRV.horizontal = false;
            listaRV.movementType = ScrollRect.MovementType.Clamped;
            listaRV.scrollSensitivity = 28f;
            listaRV.viewport = viewport;
            listaRV.content = lista;
            if (!viewport.TryGetComponent<RectMask2D>(out _)) viewport.gameObject.AddComponent<RectMask2D>();
            if (!viewport.TryGetComponent<Graphic>(out _)) viewport.gameObject.AddComponent<Image>().color = Color.clear;
        }

        Canvas.ForceUpdateCanvases();
        tamanhoInstrucoesRV = viewport.rect.size;
        lista.anchorMin = new Vector2(0f, 1f);
        lista.anchorMax = Vector2.one;
        lista.pivot = new Vector2(.5f, 1f);
        lista.anchoredPosition = Vector2.zero;
        float y = 8f;
        foreach (RectTransform linha in lista)
        {
            var texto = linha.GetComponentInChildren<TMP_Text>(true);
            var icone = linha.GetComponentInChildren<Image>(true);
            if (texto == null || icone == null) continue;
            const float fimIcone = 80f;
            float larguraTexto = Mathf.Max(100f, viewport.rect.width - fimIcone - 16f);
            texto.fontSize = Mathf.Clamp(texto.fontSize, 18f, 23f);
            texto.enableAutoSizing = false;
            texto.textWrappingMode = TextWrappingModes.Normal;
            texto.alignment = TextAlignmentOptions.MidlineLeft;
            texto.raycastTarget = false;
            icone.raycastTarget = false;
            float altura = Mathf.Max(64f, texto.GetPreferredValues(texto.text, larguraTexto, 0f).y + 16f);
            linha.anchorMin = new Vector2(0f, 1f);
            linha.anchorMax = Vector2.one;
            linha.pivot = new Vector2(.5f, 1f);
            linha.sizeDelta = new Vector2(0f, altura);
            linha.anchoredPosition = new Vector2(0f, -y);

            var imagem = icone.rectTransform;
            imagem.anchorMin = imagem.anchorMax = new Vector2(0f, .5f);
            imagem.pivot = new Vector2(.5f, .5f);
            imagem.anchoredPosition = new Vector2(40f, 0f);
            imagem.sizeDelta = new Vector2(56f, 56f);
            icone.preserveAspect = true;

            var rotulo = texto.rectTransform;
            rotulo.anchorMin = Vector2.zero;
            rotulo.anchorMax = Vector2.one;
            rotulo.offsetMin = new Vector2(fimIcone, 5f);
            rotulo.offsetMax = new Vector2(-12f, -5f);
            y += altura + 8f;
        }
        lista.sizeDelta = new Vector2(0f, y);
        listaRV.StopMovement();
        listaRV.verticalNormalizedPosition = 1f;
    }

    internal void AbrirPelasConfiguracoes(ModalConfiguracoes configuracoes)
    {
        voltarPara = configuracoes;
        modalInstrucoes.SetActive(true);
        if (textoBotaoPlay != null)
            textoBotaoPlay.text = "Voltar";
    }

    private void ComecarJogo()
    {
        if (voltarPara != null)
        {
            var configuracoes = voltarPara;
            voltarPara = null;
            modalInstrucoes.SetActive(false);
            configuracoes.gameObject.SetActive(true);
            return;
        }
        modalInstrucoes.SetActive(false);

        if (modalSelecaoCenario != null)
        {
            modalSelecaoCenario.SetActive(true);

            ModalSelecaoCenario modal =
                modalSelecaoCenario.GetComponent<ModalSelecaoCenario>();

            if (modal != null)
            {
                modal.AtualizarCards();
            }
            else
            {
                Debug.LogError(
                    "ModalSelecaoCenario não encontrado no objeto associado."
                );
            }
        }
        else
        {
            Debug.LogError(
                "Modal de seleção de cenário não foi associado!"
            );
        }
    }
}
