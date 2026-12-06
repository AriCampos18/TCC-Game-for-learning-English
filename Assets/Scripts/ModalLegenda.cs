using UnityEngine;
using TMPro;

public class ModalLegenda : MonoBehaviour
{
    public TextMeshProUGUI textoLegenda, fonteLegenda;
    public ModalExercicio modalExercicio; 

    private RectTransform rect;
    private TextMeshProUGUI textoAvanco;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
    }

    public void MostrarLegenda(string fonte, string texto, TextMeshProUGUI avisoAvanco = null)
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        if (rect == null || fonteLegenda == null || textoLegenda == null)
        {
            Debug.LogWarning("Legenda: referências de apresentação incompletas.", this);
            return;
        }
        fonteLegenda.text = fonte;
        textoLegenda.text = texto;
        textoAvanco = avisoAvanco != null && avisoAvanco.transform.parent == transform ? avisoAvanco : null;

        // Executa a verificação de posição baseada no estado real do jogo
        AjustarPosicaoPeloEstadoDoJogo();
        AjustarAltura();

        gameObject.SetActive(true);
    }

    private void AjustarAltura()
    {
        const float margemHorizontal = 36f;
        const float margemVertical = 16f;
        const float espaco = 10f;
        float largura = Mathf.Max(1f, rect.rect.width - 2f * margemHorizontal);
        float topo = margemVertical;
        fonteLegenda.textWrappingMode = TextWrappingModes.NoWrap;
        textoLegenda.textWrappingMode = TextWrappingModes.Normal;
        PosicionarLinha(fonteLegenda, largura, ref topo);
        topo += espaco;
        PosicionarLinha(textoLegenda, largura, ref topo);
        if (textoAvanco != null)
        {
            topo += espaco;
            PosicionarLinha(textoAvanco, largura, ref topo);
        }
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, topo + margemVertical);
    }

    private static void PosicionarLinha(TextMeshProUGUI texto, float largura, ref float topo)
    {
        float altura = Mathf.Ceil(texto.GetPreferredValues(texto.text, largura, 0f).y) + 2f;
        var linha = texto.rectTransform;
        linha.anchorMin = linha.anchorMax = linha.pivot = new Vector2(0.5f, 1f);
        linha.sizeDelta = new Vector2(largura, altura);
        linha.anchoredPosition = new Vector2(0f, -topo);
        topo += altura;
    }

    public void AjustarPosicaoPeloEstadoDoJogo()
    {
        // Se o modal de exercício existe e está ativo na tela (mesmo com Time.timeScale = 0)
        if (ModoJogoManager.Instance is { ModoVR: true } modo)
        {
            if (rect == null) rect = GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, modo.MargemInferiorLegendaRV);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
        }
        else if (modalExercicio != null && modalExercicio.panel != null && modalExercicio.panel.activeSelf)
        {
            MoverParaExercicio();
        }
        else
        {
            VoltarParaCentro();
        }
    }

    public void MoverParaExercicio()
    {
        if (rect == null) rect = GetComponent<RectTransform>();

        // Alinha a âncora e o pivot à esquerda da tela
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);

        // Define a distância das bordas (X = 50 pixels da esquerda, Y = 50 pixels de baixo)
        // Mude esses números se quiser mais para o lado ou para cima
        rect.anchoredPosition = new Vector2(50f, 50f); 
    }

    public void VoltarParaCentro()
    {
        if (rect == null) rect = GetComponent<RectTransform>();

        // Alinha a âncora e o pivot exatamente no centro-baixo da tela
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);

        // No centro horizontal, o X deve ser estritamente 0! (Y = 50 pixels de baixo)
        rect.anchoredPosition = new Vector2(0f, 50f);
    }
}
