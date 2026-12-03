using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoverTooltipScript : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string translation;
    public Color corDoFundo = new Color(0f, 0f, 0f, 0.85f);
    public Color corDoTexto = Color.white;
    public bool usarTooltipGrande = false;

    private TextMeshProUGUI textoLocal;
    private BackendManager backend;
    private string textoObservado;
    private string traducaoEmCache;
    private int versao;
    private TooltipScript tooltipAtivo;

    private void Awake()
    {
        textoLocal = GetComponent<TextMeshProUGUI>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        tooltipAtivo = TooltipScript.instance;
        if (tooltipAtivo == null)
            return;

        tooltipAtivo.Reservar(this);
        AtualizarTooltip();
    }

    private void LateUpdate()
    {
        if (tooltipAtivo != null && tooltipAtivo.PertenceA(this) && TextoVisivel() != textoObservado)
            AtualizarTooltip();
    }

    private string TextoVisivel() =>
        textoLocal != null && textoLocal.isActiveAndEnabled
        && textoLocal.canvas != null && textoLocal.canvas.isActiveAndEnabled
        && textoLocal.canvasRenderer.GetInheritedAlpha() > 0f ? textoLocal.text : null;

    private async void AtualizarTooltip()
    {
        var tooltip = tooltipAtivo;
        string texto = TextoVisivel();
        int requisicao = ++versao;
        if (texto != textoObservado)
            traducaoEmCache = null;
        textoObservado = texto;
        tooltip.OcultarDe(this);

        if (textoLocal != null && texto == null)
            return;

        string traducao = translation;
        if (string.IsNullOrWhiteSpace(traducao))
        {
            if (string.IsNullOrWhiteSpace(texto))
                return;
            if (traducaoEmCache == null)
            {
                backend ??= new BackendManager();
                traducao = await backend.TraduzirTextoDeepL(texto);
                if (this == null || !isActiveAndEnabled || requisicao != versao
                    || tooltip == null || !tooltip.PertenceA(this) || TextoVisivel() != texto)
                    return;
                traducaoEmCache = traducao;
            }
            else
                traducao = traducaoEmCache;
        }

        if (!string.IsNullOrWhiteSpace(traducao))
            tooltip.MostrarDe(this, traducao, corDoFundo, corDoTexto, usarTooltipGrande);
    }

    public void OnPointerExit(PointerEventData eventData) => LiberarTooltip();

    private void OnDisable()
    {
        LiberarTooltip();
        textoObservado = null;
        traducaoEmCache = null;
    }

    private void LiberarTooltip()
    {
        versao++;
        if (tooltipAtivo != null)
            tooltipAtivo.Liberar(this);
        tooltipAtivo = null;
    }
}
