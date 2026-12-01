using UnityEngine;
using UnityEngine.UI;

public class FlowLayoutGroup : LayoutGroup
{
    public float spacingX = 6f;
    public float spacingY = 6f;
    public bool centralizarLinhas;
    public bool preservarLarguraDosItens;

    internal static RectTransform CriarConteudo(Transform pai, string nome, bool preservarLargura, float espacamentoVertical)
    {
        // LayoutGroup prohibits adding a second group to an existing GameObject.
        var objeto = new GameObject(nome, typeof(RectTransform), typeof(FlowLayoutGroup));
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(pai, false);
        var fluxo = objeto.GetComponent<FlowLayoutGroup>();
        fluxo.centralizarLinhas = true;
        fluxo.preservarLarguraDosItens = preservarLargura;
        fluxo.spacingX = 8f;
        fluxo.spacingY = espacamentoVertical;
        return rect;
    }

    private float LarguraDoItem(RectTransform item, float disponivel)
    {
        float largura = Mathf.Max(1f, LayoutUtility.GetPreferredWidth(item));
        return preservarLarguraDosItens ? largura : Mathf.Min(largura, disponivel);
    }

    public override void CalculateLayoutInputHorizontal()
    {
        base.CalculateLayoutInputHorizontal();
        if (!centralizarLinhas) Organizar();
    }

    public override void CalculateLayoutInputVertical()
    {
        if (centralizarLinhas)
        {
            float altura = OrganizarLinhasCentralizadas();
            SetLayoutInputForAxis(altura, altura, altura, 0f, 1);
        }
        else Organizar();
    }

    public override void SetLayoutHorizontal()
    {
        if (centralizarLinhas) OrganizarLinhasCentralizadas(eixo: 0);
        else Organizar();
    }

    public override void SetLayoutVertical()
    {
        if (centralizarLinhas) OrganizarLinhasCentralizadas(eixo: 1);
        else Organizar();
    }

    private void Organizar()
    {
        float larguraDisponivel = rectTransform.rect.width - padding.left - padding.right;

        float x = padding.left;
        float y = padding.top;
        float alturaLinha = 0f;

        foreach (RectTransform child in rectChildren)
        {
            if (!child.gameObject.activeSelf)
                continue;

            float largura = LayoutUtility.GetPreferredWidth(child);
            float altura = LayoutUtility.GetPreferredHeight(child);

            if (x + largura > larguraDisponivel && x > padding.left)
            {
                x = padding.left;
                y += alturaLinha + spacingY;
                alturaLinha = 0f;
            }

            SetChildAlongAxis(child, 0, x, largura);
            SetChildAlongAxis(child, 1, y, altura);

            x += largura + spacingX;
            alturaLinha = Mathf.Max(alturaLinha, altura);
        }
    }

    private float OrganizarLinhasCentralizadas(int eixo = -1)
    {
        float disponivel = Mathf.Max(1f, rectTransform.rect.width - padding.horizontal);
        float y = padding.top;
        int inicio = 0;
        while (inicio < rectChildren.Count)
        {
            float larguraLinha = 0f;
            float alturaLinha = 0f;
            int fim = inicio;
            for (; fim < rectChildren.Count; fim++)
            {
                var filho = rectChildren[fim];
                float largura = LarguraDoItem(filho, disponivel);
                float proposta = larguraLinha + (fim == inicio ? 0f : spacingX) + largura;
                if (fim > inicio && proposta > disponivel) break;
                larguraLinha = proposta;
                alturaLinha = Mathf.Max(alturaLinha, LayoutUtility.GetPreferredHeight(filho));
            }

            float x = padding.left + (disponivel - larguraLinha) / 2f;
            if (eixo >= 0)
                for (int i = inicio; i < fim; i++)
                {
                    var filho = rectChildren[i];
                    if (eixo == 0)
                    {
                        float largura = LarguraDoItem(filho, disponivel);
                        SetChildAlongAxis(filho, 0, x, largura);
                        x += largura + spacingX;
                    }
                    else
                    {
                        float altura = LayoutUtility.GetPreferredHeight(filho);
                        SetChildAlongAxis(filho, 1, y + (alturaLinha - altura) / 2f, altura);
                    }
                }
            y += alturaLinha + (fim < rectChildren.Count ? spacingY : 0f);
            inicio = fim;
        }
        return y + padding.bottom;
    }
}
