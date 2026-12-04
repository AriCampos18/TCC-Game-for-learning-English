using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal static class ModalCreditosUI
{
    internal static Button EncontrarBotao(GameObject painel, string rotulo)
    {
        if (painel == null) return null;
        var candidatos = painel.GetComponentsInChildren<Button>(true)
            .Where(botao => Chave(botao.name) == Chave(rotulo)
                || Chave(botao.name) == Chave("Botao" + rotulo)
                || Chave(botao.GetComponentInChildren<TMP_Text>(true)?.text) == Chave(rotulo))
            .Take(2).ToArray();
        return candidatos.Length == 1 ? candidatos[0] : null;
    }

    private static string Chave(string texto) => (texto ?? "").Trim().Replace(" ", "")
        .Replace('é', 'e').Replace('É', 'E').Replace('ã', 'a').ToLowerInvariant();

    internal static bool Ligar(Button botao, UnityAction acao)
    {
        if (botao == null) return false;
        for (int i = 0; i < botao.onClick.GetPersistentEventCount(); i++)
        {
            if (botao.onClick.GetPersistentListenerState(i) == UnityEventCallState.Off
                || botao.onClick.GetPersistentTarget(i) == null) continue;
            if (botao.onClick.GetPersistentTarget(i) == acao.Target as UnityEngine.Object
                && botao.onClick.GetPersistentMethodName(i) == acao.Method.Name) return true;
            Debug.LogWarning($"Revise o OnClick de '{botao.name}' para conectar a navegação de Créditos.", botao);
            return false;
        }
        botao.onClick.RemoveListener(acao);
        botao.onClick.AddListener(acao);
        return true;
    }

    internal static void Preparar(ScrollRect scroll, RectTransform painel, Button voltar, TMP_Text modelo)
    {
        var grupo = painel.GetComponent<LayoutGroup>();
        if (grupo != null) grupo.enabled = false;
        var area = (RectTransform)scroll.transform;
        area.SetParent(painel, false);
        Posicionar(area, .07f, .93f, .17f, .76f);
        var viewport = scroll.viewport;
        if (viewport == null)
        {
            viewport = new GameObject("Viewport", typeof(RectTransform)).GetComponent<RectTransform>();
            viewport.SetParent(area, false);
            Posicionar(viewport, 0f, 1f, 0f, 1f);
            scroll.viewport = viewport;
        }
        var alvo = viewport.GetComponent<Graphic>();
        if (alvo == null)
        {
            var transparente = viewport.gameObject.AddComponent<Image>();
            transparente.color = Color.clear;
            alvo = transparente;
        }
        alvo.raycastTarget = true;
        if (viewport.GetComponent<RectMask2D>() == null && viewport.GetComponent<Mask>() == null)
            viewport.gameObject.AddComponent<RectMask2D>();

        if (scroll.horizontalScrollbar != null)
        {
            scroll.horizontalScrollbar.gameObject.SetActive(false);
            scroll.horizontalScrollbar = null;
        }
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.inertia = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 36f;

        var conteudo = scroll.content;
        if (conteudo == null || conteudo == viewport || conteudo == area)
        {
            conteudo = new GameObject("Lista de créditos", typeof(RectTransform))
                .GetComponent<RectTransform>();
            conteudo.SetParent(viewport, false);
            scroll.content = conteudo;
        }

        var placeholder = conteudo.Find("Creditos");
        if (placeholder != null && placeholder.TryGetComponent<TMP_Text>(out _))
            placeholder.gameObject.SetActive(false);
        conteudo.anchorMin = new Vector2(0f, 1f);
        conteudo.anchorMax = Vector2.one;
        conteudo.pivot = new Vector2(.5f, 1f);
        conteudo.anchoredPosition = Vector2.zero;
        conteudo.sizeDelta = Vector2.zero;
        if (!conteudo.TryGetComponent<VerticalLayoutGroup>(out var layout))
            layout = conteudo.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 8, 18);
        layout.spacing = 6f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        if (!conteudo.TryGetComponent<ContentSizeFitter>(out var ajuste))
            ajuste = conteudo.gameObject.AddComponent<ContentSizeFitter>();
        ajuste.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var titulo = Cabecalho(painel, modelo, "Créditos", 33, .89f, .98f);
        titulo.fontStyle = FontStyles.Bold;
        Cabecalho(painel, modelo, "Assets e recursos utilizados no desenvolvimento dos ambientes virtuais",
            18, .77f, .89f);
        voltar.transform.SetParent(painel, false);
        var rotuloVoltar = voltar.GetComponentInChildren<TMP_Text>(true);
        if (rotuloVoltar != null)
        {
            rotuloVoltar.alignment = TextAlignmentOptions.Center;
            rotuloVoltar.enableAutoSizing = true;
            rotuloVoltar.fontSizeMin = 12f;
            rotuloVoltar.fontSizeMax = 22f;
        }
        Posicionar((RectTransform)voltar.transform, .31f, .69f, .025f, .135f);

        // Botões de página também atendem aos ponteiros de RV que só enviam cliques.
        var anterior = CriarBotao(painel, modelo, "▲");
        var proximo = CriarBotao(painel, modelo, "▼");
        Posicionar((RectTransform)anterior.transform, .09f, .23f, .025f, .135f);
        Posicionar((RectTransform)proximo.transform, .77f, .91f, .025f, .135f);
        anterior.onClick.AddListener(() => Paginar(scroll, 1f));
        proximo.onClick.AddListener(() => Paginar(scroll, -1f));

        string grupoAtual = null;
        foreach (var item in CatalogoCreditos.Assets)
        {
            if (item.grupo != grupoAtual)
            {
                grupoAtual = item.grupo;
                Divisor(conteudo, modelo.color);
                var categoria = Texto(conteudo, modelo, grupoAtual, 24);
                categoria.fontStyle = FontStyles.Bold;
            }
            var nome = Texto(conteudo, modelo, item.nome, 20);
            nome.fontStyle = FontStyles.Bold;
            Texto(conteudo, modelo, $"{item.descricao}\n{item.autor} · {item.plataforma}", 17);
            if (!string.IsNullOrEmpty(item.url))
                Link(conteudo, modelo, item.url, item.url);
            else
                Texto(conteudo, modelo, "Link original não confirmado", 16);
            Link(conteudo, modelo, CatalogoCreditos.Licenca, CatalogoCreditos.UrlLicenca);
            Divisor(conteudo, modelo.color);
        }
    }

    internal static void IrAoInicio(ScrollRect scroll)
    {
        scroll.StopMovement();
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        scroll.verticalNormalizedPosition = 1f;
    }

    private static void Paginar(ScrollRect scroll, float direcao)
    {
        float altura = scroll.viewport.rect.height;
        float excedente = scroll.content.rect.height - altura;
        if (excedente <= 0) return;
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition
            + direcao * altura * .85f / excedente);
    }

    private static TMP_Text Cabecalho(RectTransform painel, TMP_Text modelo, string titulo,
        float tamanho, float baixo, float alto)
    {
        var texto = painel.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t =>
            t.transform.parent == painel && t.text.Trim() == titulo);
        if (texto == null) texto = Texto(painel, modelo, titulo, tamanho);
        texto.alignment = TextAlignmentOptions.Center;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = tamanho * .65f;
        texto.fontSizeMax = tamanho;
        Posicionar(texto.rectTransform, .07f, .93f, baixo, alto);
        return texto;
    }

    internal static Button CriarBotao(Transform pai, TMP_Text modelo, string rotulo)
    {
        var objeto = new GameObject(rotulo, typeof(RectTransform), typeof(Image), typeof(Button));
        objeto.transform.SetParent(pai, false);
        var fundo = objeto.GetComponent<Image>();
        var referencia = modelo.GetComponentInParent<Button>(true);
        if (referencia != null && referencia.targetGraphic is Image imagem)
        {
            fundo.sprite = imagem.sprite;
            fundo.type = imagem.type;
            fundo.color = imagem.color;
        }
        else
            fundo.color = new Color(.14f, .23f, .34f);
        var texto = Texto(objeto.transform, modelo, rotulo, 20f);
        if (referencia == null) texto.color = Color.white;
        texto.alignment = TextAlignmentOptions.Center;
        Posicionar(texto.rectTransform, 0f, 1f, 0f, 1f);
        return objeto.GetComponent<Button>();
    }

    private static void Link(Transform pai, TMP_Text modelo, string rotulo, string url)
    {
        var botao = new GameObject("Link", typeof(RectTransform), typeof(Image), typeof(Button))
            .GetComponent<Button>();
        botao.transform.SetParent(pai, false);
        botao.GetComponent<Image>().color = Color.clear;
        var layout = botao.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(2, 2, 4, 4);
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var texto = Texto(botao.transform, modelo, rotulo, 16f);
        texto.fontStyle = FontStyles.Underline;
        botao.onClick.AddListener(() => Application.OpenURL(url));
    }

    private static void Divisor(Transform pai, Color cor)
    {
        var divisor = new GameObject("Separador", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        divisor.transform.SetParent(pai, false);
        var imagem = divisor.GetComponent<Image>();
        cor.a = .2f;
        imagem.color = cor;
        imagem.raycastTarget = false;
        divisor.GetComponent<LayoutElement>().preferredHeight = 2f;
    }

    private static TMP_Text Texto(Transform pai, TMP_Text modelo, string valor, float tamanho)
    {
        var texto = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        texto.transform.SetParent(pai, false);
        texto.font = modelo.font;
        texto.color = modelo.color;
        texto.fontSize = tamanho;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.richText = false;
        texto.raycastTarget = false;
        texto.text = valor;
        return texto;
    }

    internal static void Posicionar(RectTransform rect, float esquerda, float direita, float baixo, float alto)
    {
        rect.anchorMin = new Vector2(esquerda, baixo);
        rect.anchorMax = new Vector2(direita, alto);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}

