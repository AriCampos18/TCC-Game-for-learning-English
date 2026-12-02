using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MissaoItemUI : MonoBehaviour, ILayoutElement
{
    public TextMeshProUGUI textoMissao;
    public HoverTooltipScript tooltip;

    private Missao missao;

    private float alturaPreferida = -1f;

    public float minWidth => -1f;
    public float preferredWidth => -1f;
    public float maxWidth => -1f;
    public float flexibleWidth => -1f;
    public float minHeight => -1f;
    public float preferredHeight => alturaPreferida;
    public float maxHeight => -1f;
    public float flexibleHeight => -1f;
    public int layoutPriority => 2;

    public void CalculateLayoutInputHorizontal() { }

    public void CalculateLayoutInputVertical()
    {
        // O grupo ja atribuiu a largura quando o Unity calcula a altura.
        float largura = textoMissao != null ? textoMissao.rectTransform.rect.width : 0f;
        alturaPreferida = -1f;
        if (largura <= 0f)
            return;

        float alturaTexto = textoMissao.GetPreferredValues(textoMissao.text, largura, Mathf.Infinity).y;
        float alturaOriginal = GetComponent<LayoutElement>().preferredHeight;
        alturaPreferida = Mathf.Max(alturaOriginal, Mathf.Ceil(alturaTexto) + 2f);
    }

    public void Configurar(Missao m)
    {
        missao = m;
        textoMissao.textWrappingMode = TextWrappingModes.Normal;
        tooltip = GetComponentInChildren<HoverTooltipScript>();
        Debug.Log("Tooltip encontrado: " + (tooltip != null)); 

        AtualizarVisual();

        if (tooltip != null)
        {
            tooltip.translation = m.traducao;
        }
    }

    public void AtualizarVisual()
    {
        string status = missao.concluida ? "[X] " : "[ ] ";
        textoMissao.text = status + missao.texto;
    }
}