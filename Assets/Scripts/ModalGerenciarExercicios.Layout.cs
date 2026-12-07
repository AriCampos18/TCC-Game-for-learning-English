using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ModalGerenciarExercicios
{
    private const string RolagemPares = "RolagemParesAdministrativa";
    private const string RolagemReferencias = "RolagemReferenciasAdministrativa";
    private const string RolagemMensagem = "RolagemMensagemAdministrativa";
    private GameObject painelAvisoAdministrativo;
    private bool avisoAnteriorEraHistoricoRV;

    private static void CentralizarPainel(RectTransform painel, float largura, float altura)
    {
        var pai = (RectTransform)painel.parent;
        var proporcao = new Vector2(
            Mathf.Min(0.92f, largura / Mathf.Max(1f, pai.rect.width)),
            Mathf.Min(0.92f, altura / Mathf.Max(1f, pai.rect.height)));
        painel.anchorMin = (Vector2.one - proporcao) * 0.5f;
        painel.anchorMax = (Vector2.one + proporcao) * 0.5f;
        painel.pivot = Vector2.one * 0.5f;
        painel.offsetMin = painel.offsetMax = Vector2.zero;
    }

    private static VerticalLayoutGroup Pilha(RectTransform rect, RectOffset margem, float espaco = 6f)
    {
        if (!rect.TryGetComponent<VerticalLayoutGroup>(out var grupo))
            grupo = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        ConfigurarGrupoVertical(grupo, margem, espaco);
        return grupo;
    }

    private static RectTransform CriarArea(string nome, Transform pai)
    {
        var rect = (RectTransform)new GameObject(nome, typeof(RectTransform)).transform;
        rect.gameObject.layer = pai.gameObject.layer;
        rect.SetParent(pai, false);
        return rect;
    }

    private ScrollRect CriarRolagem(RectTransform pai, string nome, RectTransform conteudo = null)
    {
        var existente = pai.Find(nome);
        if (existente != null) return existente.GetComponent<ScrollRect>();

        var area = CriarArea(nome, pai);
        var scroll = area.gameObject.AddComponent<ScrollRect>();
        var viewport = CriarArea("Viewport", area);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = new Vector2(-14f, 0f);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        bool conteudoNovo = conteudo == null;
        if (conteudoNovo) conteudo = CriarArea("Conteúdo", viewport);
        conteudo.SetParent(viewport, false);
        conteudo.anchorMin = new Vector2(0f, 1f);
        conteudo.anchorMax = new Vector2(1f, 1f);
        conteudo.pivot = new Vector2(0.5f, 1f);
        conteudo.anchoredPosition = conteudo.sizeDelta = Vector2.zero;
        if (conteudoNovo || nome == RolagemPares)
            Pilha(conteudo, new RectOffset(0, 0, 0, 4));
        if (!conteudo.TryGetComponent<ContentSizeFitter>(out var ajuste))
            ajuste = conteudo.gameObject.AddComponent<ContentSizeFitter>();
        ajuste.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        ajuste.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = conteudo;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 28f;
        if (rolagem.verticalScrollbar != null)
        {
            var barra = Instantiate(rolagem.verticalScrollbar, area, false);
            barra.onValueChanged = new Scrollbar.ScrollEvent();
            barra.gameObject.SetActive(true);
            var rect = (RectTransform)barra.transform;
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = rect.pivot = Vector2.one;
            rect.offsetMin = new Vector2(-10f, 0f);
            rect.offsetMax = Vector2.zero;
            scroll.verticalScrollbar = barra;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }
        else viewport.offsetMax = Vector2.zero;
        return scroll;
    }

    private static void AjustarRotuloBotao(Button botao)
    {
        var texto = botao.GetComponentInChildren<TMP_Text>(true);
        if (texto == null) return;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 11f;
        texto.fontSizeMax = 20f;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.alignment = TextAlignmentOptions.Center;
        texto.margin = new Vector4(5f, 0f, 5f, 0f);
    }

    private static void AjustarLinhaHorizontal(HorizontalLayoutGroup grupo, float alturaCampo = 32f)
    {
        grupo.padding = new RectOffset();
        grupo.childAlignment = TextAnchor.MiddleCenter;
        grupo.spacing = 8f;
        grupo.childControlWidth = grupo.childControlHeight = true;
        grupo.childForceExpandWidth = grupo.childForceExpandHeight = false;
        foreach (Transform item in grupo.transform)
        {
            if (item is not RectTransform filho) continue;
            var elemento = ElementoLayout(filho);
            bool controlePequeno = filho.TryGetComponent<Toggle>(out _)
                || filho.name == "BtnExcluir";
            elemento.minWidth = controlePequeno ? 30f : 0f;
            elemento.preferredWidth = controlePequeno ? 36f : 0f;
            elemento.flexibleWidth = controlePequeno ? 0f : 1f;
            elemento.minHeight = 32f;
            elemento.preferredHeight = filho.TryGetComponent<TMP_InputField>(out _) ? alturaCampo : 32f;
            if (filho.TryGetComponent<Button>(out var botao)) AjustarRotuloBotao(botao);
        }
    }

    private static void AjustarCampo(RectTransform rect, bool espacoso = false)
    {
        if (rect.TryGetComponent<TMP_InputField>(out var entrada))
        {
            bool longo = entrada.lineType != TMP_InputField.LineType.SingleLine;
            AlturaFlexivel(rect, longo ? 34f : 28f, longo ? (espacoso ? 64f : 50f) : (espacoso ? 42f : 32f));
            return;
        }
        if (rect.TryGetComponent<TMP_Dropdown>(out _))
        {
            DimensionarFaixa(rect, 32f);
            return;
        }
        if (rect.TryGetComponent<TMP_Text>(out var texto))
        {
            texto.enableAutoSizing = false;
            texto.fontSize = Mathf.Clamp(texto.fontSize, 14f, 20f);
            texto.textWrappingMode = TextWrappingModes.Normal;
            texto.overflowMode = TextOverflowModes.Overflow;
            texto.alignment = TextAlignmentOptions.TopLeft;
            return;
        }
        if (rect.TryGetComponent<Button>(out var botao))
        {
            AlturaFlexivel(rect, 28f, 34f);
            AjustarRotuloBotao(botao);
            return;
        }
        if (rect.TryGetComponent<HorizontalLayoutGroup>(out var linha))
        {
            bool opcao = rect.name.StartsWith("Opcao", System.StringComparison.Ordinal);
            if (opcao)
            {
                var selecao = Filho<Toggle>(rect.gameObject, "Toggle");
                if (selecao != null) selecao.transform.SetAsLastSibling();
            }
            if (rect.name == "Dropdwons")
            {
                foreach (Transform item in rect)
                {
                    if (item is not RectTransform coluna) continue;
                    Pilha(coluna, new RectOffset(), 2f);
                    foreach (Transform filho in coluna)
                        if (filho is RectTransform campo) AjustarCampo(campo);
                }
            }
            AjustarLinhaHorizontal(linha, espacoso && opcao ? 42f : 32f);
            AlturaFlexivel(rect, rect.name == "Dropdwons" ? 56f : 32f,
                rect.name == "Dropdwons" ? 66f : espacoso && opcao ? 48f : 38f);
            if (rect.name == "Dropdwons")
                foreach (Transform item in rect)
                    if (item is RectTransform coluna) AlturaFlexivel(coluna, 56f, 66f);
            if (rect.name == "ColunasPares")
                linha.padding.right = 58;
            return;
        }
        if (rect.name == "Fundo")
        {
            Pilha(rect, new RectOffset(10, 10, 14, 8));
            foreach (Transform item in rect)
                if (item is RectTransform filho) AjustarCampo(filho);
        }
        else if (rect.TryGetComponent<ToggleGroup>(out _))
            ElementoLayout(rect).ignoreLayout = true;
    }

    private static void AlturaFlexivel(Component componente, float minima, float preferida)
    {
        var elemento = ElementoLayout(componente);
        elemento.minHeight = minima;
        elemento.preferredHeight = preferida;
        elemento.flexibleHeight = 0f;
    }

    private void OrganizarFormulario(GameObject painel, float largura, float altura, Button voltar,
        TMP_InputField extra = null, TMP_InputField enunciadoAssociacao = null, bool seletor = false,
        bool espacoso = false)
    {
        var raiz = (RectTransform)painel.transform;
        raiz.localScale = Vector3.one;
        CentralizarPainel(raiz, largura, altura);
        Pilha(raiz, new RectOffset(16, 16, 12, 12), seletor ? 8f : espacoso ? 6f : 4f);
        ScrollRect referencias = null;
        var titulo = Filho<TMP_Text>(painel, "Titulo");
        if (titulo != null)
        {
            titulo.transform.SetAsFirstSibling();
            DimensionarFaixa(titulo, 30f);
            titulo.alignment = TextAlignmentOptions.Center;
            titulo.enableAutoSizing = true;
            titulo.fontSizeMin = 14f;
            titulo.fontSizeMax = 24f;
            titulo.textWrappingMode = TextWrappingModes.NoWrap;
        }
        var rodape = seletor ? (RectTransform)voltar.transform : (RectTransform)voltar.transform.parent;
        rodape.SetAsLastSibling();
        if (!seletor) voltar.transform.SetAsFirstSibling();
        if (enunciadoAssociacao != null)
        {
            var pares = Filho<VerticalLayoutGroup>(painel, "ListaPares");
            if (pares != null)
            {
                var lista = CriarRolagem(raiz, RolagemPares, (RectTransform)pares.transform);
                var colunas = Filho<HorizontalLayoutGroup>(painel, "ColunasPares");
                enunciadoAssociacao.transform.SetSiblingIndex(2);
                lista.transform.SetSiblingIndex(colunas != null ? colunas.transform.GetSiblingIndex() + 1 : 3);
                PrepararAreaRolavel(lista, 64f, 220f);
            }
        }
        else if (raiz.Find(RolagemReferencias) != null || raiz.Find("Fundo") is RectTransform)
        {
            var fundo = raiz.Find("Fundo") as RectTransform;
            int indice = fundo != null ? fundo.GetSiblingIndex() : 0;
            referencias = CriarRolagem(raiz, RolagemReferencias, fundo);
            if (fundo != null) referencias.transform.SetSiblingIndex(indice);
            AjustarCampo(referencias.content);
            PrepararAreaRolavel(referencias, 60f, 124f);
        }

        var gerar = Filho<Button>(painel, "GerarDistratores");
        if (gerar != null)
        {
            if (extra != null)
            {
                var rotulo = Filho<TMP_Text>(painel, "TxtBlocosDistratores");
                if (rotulo != null)
                {
                    VinculosModaisTcc.Texto(rotulo, "Blocos e distratores");
                    rotulo.transform.SetAsLastSibling();
                }
                extra.transform.SetAsLastSibling();
            }
            gerar.transform.SetParent(raiz, false);
            gerar.transform.SetAsLastSibling();
        }
        rodape.SetAsLastSibling();
        foreach (Transform item in raiz)
        {
            if (item is not RectTransform filho) continue;
            if ((titulo == null || filho != titulo.rectTransform) && !filho.TryGetComponent<ScrollRect>(out _))
                AjustarCampo(filho, espacoso);
        }
        AjustarAlturaAoConteudo(raiz, largura, altura);
        if (referencias != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(referencias.content);
            referencias.StopMovement();
            referencias.verticalNormalizedPosition = 1f;
        }
    }

    private static void PrepararAreaRolavel(ScrollRect scroll, float minima, float preferida)
    {
        AlturaFlexivel(scroll, minima, preferida);
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
    }

    private static void AjustarAlturaAoConteudo(RectTransform raiz, float largura, float alturaMaxima)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(raiz);
        float altura = LayoutUtility.GetPreferredHeight(raiz);
        CentralizarPainel(raiz, largura, Mathf.Min(altura, alturaMaxima));
        float minima = LayoutUtility.GetMinHeight(raiz);
        if (minima > raiz.rect.height && raiz.rect.height > 0f)
        {
            float escala = raiz.rect.height / minima;
            raiz.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, minima);
            raiz.localScale = Vector3.one * escala;
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(raiz);
    }

    private static void OrganizarGabarito(TMP_Text titulo, TMP_InputField[] opcoes, int indiceCorreta)
    {
        titulo.text = "Resposta correta";
        var distratores = titulo.transform.parent.Find("TituloDistratores");
        if (distratores == null)
        {
            var rotulo = Instantiate(titulo, titulo.transform.parent, false);
            rotulo.name = "TituloDistratores";
            rotulo.text = "Distratores";
            distratores = rotulo.transform;
        }
        // Reorganiza só a apresentação, preservando a ordem e o índice gravados.
        foreach (var opcao in opcoes)
            opcao.transform.parent.SetAsLastSibling();
        distratores.SetAsLastSibling();
        var correta = opcoes[indiceCorreta].transform.parent;
        correta.SetSiblingIndex(titulo.transform.GetSiblingIndex() + 1);
        distratores.SetSiblingIndex(correta.GetSiblingIndex() + 1);
        var gerar = Filho<Button>(titulo.transform.parent.gameObject, "GerarDistratores");
        if (gerar != null) gerar.transform.SetAsLastSibling();
    }

    private void OrganizarAviso(GameObject painel, Button confirmar, Button cancelar,
        System.Collections.Generic.IReadOnlyList<Button> adicionais, bool historicoRV)
    {
        var raiz = (RectTransform)painel.transform;
        raiz.localScale = Vector3.one;
        if (painel.TryGetComponent<Image>(out var fundo))
        {
            fundo.maskable = !historicoRV;
            if (historicoRV) fundo.enabled = true;
        }
        Pilha(raiz, new RectOffset(18, 18, 12, 12), 8f);
        var titulo = Filho<TMP_Text>(painel, "Titulo");
        titulo.alignment = TextAlignmentOptions.Center;
        titulo.enableAutoSizing = true;
        titulo.fontSizeMin = 13f;
        titulo.fontSizeMax = 22f;
        titulo.textWrappingMode = TextWrappingModes.Normal;
        DimensionarFaixa(titulo, 32f);
        var mensagem = Filho<TMP_Text>(painel, "MsgErroAviso");
        if (avisoAnteriorEraHistoricoRV && !historicoRV && mensagem.TryGetComponent<LayoutElement>(out var faixa))
            faixa.minHeight = faixa.preferredHeight = -1f;
        avisoAnteriorEraHistoricoRV = historicoRV;
        AjustarCampo(mensagem.rectTransform);
        mensagem.alignment = TextAlignmentOptions.Top;
        mensagem.margin = Vector4.zero;
        var acoes = raiz.Find("Ações administrativas") as RectTransform;
        if (acoes == null) acoes = CriarArea("Ações administrativas", raiz);
        if (!acoes.TryGetComponent<HorizontalLayoutGroup>(out var linha))
            linha = acoes.gameObject.AddComponent<HorizontalLayoutGroup>();
        if (cancelar != null) cancelar.transform.SetParent(acoes, false);
        foreach (var botao in adicionais)
            botao.transform.SetParent(acoes, false);
        confirmar.transform.SetParent(acoes, false);
        confirmar.transform.SetAsLastSibling();
        AjustarLinhaHorizontal(linha);
        DimensionarFaixa(acoes, 36f);
        var pai = (RectTransform)raiz.parent;
        float largura = Mathf.Min(historicoRV ? 620f : 480f, pai.rect.width * 0.92f);
        float alturaMaxima = pai.rect.height * 0.92f;
        float alturaTexto = mensagem.GetPreferredValues(mensagem.text, Mathf.Max(1f, largura - 36f), 0f).y;
        const float folgaTextoHistorico = 12f;
        const float alturaFixa = 108f; // Título, ações, margens e espaçamento.
        var scroll = raiz.Find(RolagemMensagem)?.GetComponent<ScrollRect>();
        if (alturaTexto + alturaFixa + (historicoRV ? folgaTextoHistorico : 0f) > alturaMaxima)
        {
            if (scroll == null) scroll = CriarRolagem(raiz, RolagemMensagem);
            scroll.gameObject.SetActive(true);
            mensagem.transform.SetParent(scroll.content, false);
            if (historicoRV)
            {
                float larguraTexto = largura - 36f + scroll.viewport.offsetMax.x;
                alturaTexto = mensagem.GetPreferredValues(mensagem.text, Mathf.Max(1f, larguraTexto), 0f).y;
                DimensionarFaixa(mensagem, alturaTexto + folgaTextoHistorico);
            }
            scroll.transform.SetSiblingIndex(1);
            PrepararAreaRolavel(scroll, 0f, Mathf.Max(0f, alturaMaxima - alturaFixa));
        }
        else
        {
            mensagem.transform.SetParent(raiz, false);
            if (historicoRV) DimensionarFaixa(mensagem, alturaTexto + folgaTextoHistorico);
            mensagem.transform.SetSiblingIndex(1);
            if (scroll != null) scroll.gameObject.SetActive(false);
        }
        acoes.SetAsLastSibling();
        CentralizarPainel(raiz, largura, alturaMaxima);
        AjustarAlturaAoConteudo(raiz, largura, alturaMaxima);
    }
}
