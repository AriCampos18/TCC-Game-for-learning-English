using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ModalGerenciarExercicios
{
    private const string RolagemFormulario = "RolagemFormularioAdministrativo";
    private const string RolagemPares = "RolagemParesAdministrativa";
    private GameObject painelAvisoAdministrativo;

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
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = new Vector2(-14f, 0f);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        if (conteudo == null) conteudo = CriarArea("Conteúdo", viewport);
        conteudo.SetParent(viewport, false);
        conteudo.anchorMin = new Vector2(0f, 1f);
        conteudo.anchorMax = conteudo.pivot = new Vector2(1f, 1f);
        conteudo.anchoredPosition = conteudo.sizeDelta = Vector2.zero;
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

    private static void AjustarLinhaHorizontal(HorizontalLayoutGroup grupo)
    {
        grupo.padding = new RectOffset();
        grupo.childAlignment = TextAnchor.MiddleCenter;
        grupo.spacing = 8f;
        grupo.childControlWidth = grupo.childControlHeight = true;
        grupo.childForceExpandWidth = grupo.childForceExpandHeight = false;
        foreach (RectTransform filho in grupo.transform)
        {
            var elemento = ElementoLayout(filho);
            bool controlePequeno = filho.TryGetComponent<Toggle>(out _)
                || filho.name == "BtnExcluir";
            elemento.minWidth = controlePequeno ? 30f : 0f;
            elemento.preferredWidth = controlePequeno ? 36f : 0f;
            elemento.flexibleWidth = controlePequeno ? 0f : 1f;
            elemento.minHeight = elemento.preferredHeight = 32f;
            if (filho.TryGetComponent<Button>(out var botao)) AjustarRotuloBotao(botao);
        }
    }

    private static void AjustarCampo(RectTransform rect)
    {
        if (rect.TryGetComponent<TMP_InputField>(out var entrada))
        {
            DimensionarFaixa(rect, entrada.lineType == TMP_InputField.LineType.SingleLine ? 36f : 64f);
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
            DimensionarFaixa(rect, 34f);
            AjustarRotuloBotao(botao);
            return;
        }
        if (rect.TryGetComponent<HorizontalLayoutGroup>(out var linha))
        {
            if (rect.name.StartsWith("Opcao", System.StringComparison.Ordinal))
            {
                var selecao = Filho<Toggle>(rect.gameObject, "Toggle");
                if (selecao != null) selecao.transform.SetAsLastSibling();
            }
            if (rect.name == "Dropdwons")
            {
                foreach (RectTransform coluna in rect)
                {
                    Pilha(coluna, new RectOffset(), 2f);
                    foreach (RectTransform filho in coluna) AjustarCampo(filho);
                }
            }
            AjustarLinhaHorizontal(linha);
            DimensionarFaixa(rect, rect.name == "Dropdwons" ? 70f : 38f);
            if (rect.name == "Dropdwons")
                foreach (RectTransform coluna in rect) DimensionarFaixa(coluna, 70f);
            if (rect.name == "ColunasPares")
                linha.padding.right = 58;
            return;
        }
        if (rect.name == "Fundo")
        {
            Pilha(rect, new RectOffset(10, 10, 8, 8));
            foreach (RectTransform filho in rect) AjustarCampo(filho);
        }
        else if (rect.TryGetComponent<ToggleGroup>(out _))
            ElementoLayout(rect).ignoreLayout = true;
    }

    private void OrganizarFormulario(GameObject painel, float largura, float altura, Button voltar,
        TMP_InputField extra = null, TMP_InputField enunciadoAssociacao = null, bool seletor = false)
    {
        var raiz = (RectTransform)painel.transform;
        CentralizarPainel(raiz, largura, altura);
        Pilha(raiz, new RectOffset(16, 16, 12, 12), 7f);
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
        AjustarCampo(rodape);
        if (enunciadoAssociacao != null)
        {
            var pares = Filho<VerticalLayoutGroup>(painel, "ListaPares");
            if (pares == null) return;
            var lista = CriarRolagem(raiz, RolagemPares, (RectTransform)pares.transform);
            var colunas = Filho<HorizontalLayoutGroup>(painel, "ColunasPares");
            enunciadoAssociacao.transform.SetSiblingIndex(2);
            lista.transform.SetSiblingIndex(colunas != null ? colunas.transform.GetSiblingIndex() + 1 : 3);
            DimensionarFaixa(lista, 48f, 1f);
            foreach (RectTransform filho in raiz)
                if (filho != lista.transform && (titulo == null || filho != titulo.rectTransform) && filho != rodape)
                    AjustarCampo(filho);
            lista.StopMovement();
            lista.content.anchoredPosition = Vector2.zero;
            return;
        }

        var scroll = CriarRolagem(raiz, RolagemFormulario);
        scroll.transform.SetSiblingIndex(1);
        DimensionarFaixa(scroll, 0f, 1f);
        foreach (var filho in raiz.Cast<RectTransform>().ToArray())
        {
            if (filho == scroll.transform || filho == rodape || (titulo != null && filho == titulo.rectTransform)) continue;
            filho.SetParent(scroll.content, false);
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
            gerar.transform.SetParent(scroll.content, false);
            gerar.transform.SetAsLastSibling();
        }
        foreach (RectTransform filho in scroll.content) AjustarCampo(filho);
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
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

    private void OrganizarAviso(GameObject painel, Button confirmar, Button cancelar)
    {
        var raiz = (RectTransform)painel.transform;
        Pilha(raiz, new RectOffset(18, 18, 12, 12), 8f);
        var titulo = Filho<TMP_Text>(painel, "Titulo");
        titulo.alignment = TextAlignmentOptions.Center;
        titulo.enableAutoSizing = true;
        titulo.fontSizeMin = 13f;
        titulo.fontSizeMax = 22f;
        titulo.textWrappingMode = TextWrappingModes.Normal;
        DimensionarFaixa(titulo, 32f);
        var mensagem = Filho<TMP_Text>(painel, "MsgErroAviso");
        var scroll = CriarRolagem(raiz, RolagemFormulario);
        mensagem.transform.SetParent(scroll.content, false);
        AjustarCampo(mensagem.rectTransform);
        mensagem.alignment = TextAlignmentOptions.Top;
        mensagem.margin = Vector4.zero;
        scroll.transform.SetSiblingIndex(1);
        DimensionarFaixa(scroll, 0f, 1f);
        var acoes = raiz.Find("Ações administrativas") as RectTransform;
        if (acoes == null) acoes = CriarArea("Ações administrativas", raiz);
        if (!acoes.TryGetComponent<HorizontalLayoutGroup>(out var linha))
            linha = acoes.gameObject.AddComponent<HorizontalLayoutGroup>();
        if (cancelar != null) cancelar.transform.SetParent(acoes, false);
        confirmar.transform.SetParent(acoes, false);
        confirmar.transform.SetAsLastSibling();
        AjustarLinhaHorizontal(linha);
        DimensionarFaixa(acoes, 36f);
        var largura = Mathf.Min(480f, ((RectTransform)raiz.parent).rect.width * 0.92f);
        var texto = mensagem.GetPreferredValues(mensagem.text, Mathf.Max(1f, largura - 50f), 0f).y;
        CentralizarPainel(raiz, largura, Mathf.Clamp(texto + 120f, 160f, 440f));
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
    }
}
