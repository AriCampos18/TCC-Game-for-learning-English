using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BlocosUI : MonoBehaviour
{
    public GeradorDeBlocos gerador;
    public TextMeshProUGUI textoFeedback;

    private ExercicioBlocos exAtual;
    private int tentativasRestantes = 3;
    private string feedbackAtualString = "";

    private ScrollRect rolagemPalavras;
    private ScrollRect rolagemMontagem;
    private RectTransform[] separadores;

    public void InicializarExercicio(ExercicioBlocos exercicio, RectTransform enunciado = null,
        RectTransform confirmar = null)
    {
        if (exercicio != null)
        {
            exAtual = exercicio;
            tentativasRestantes = 3;
            feedbackAtualString = "";

            AtualizarFeedback(string.Empty, CoresFeedbackExercicio.Neutro);

            string[] palavrasEmbaralhadas = exercicio.blocosPalavras.ToArray();
            gerador.CriarBlocosDasPalavras(palavrasEmbaralhadas);
            Canvas.ForceUpdateCanvases();
            PrepararLayout(enunciado, confirmar);
            Canvas.ForceUpdateCanvases();
            ReiniciarRolagem(rolagemPalavras);
            ReiniciarRolagem(rolagemMontagem);

            LiberarBlocos();
        }
    }

    private void PrepararLayout(RectTransform enunciado, RectTransform confirmar)
    {
        if (transform is not RectTransform painel || painel.parent is not RectTransform moldura)
            return;

        if (rolagemPalavras == null)
        {
            var elementosCentrais = new List<RectTransform>();
            foreach (Transform filho in painel)
            {
                if (filho is RectTransform elemento && filho != gerador.containerPalavras
                    && filho != gerador.containerMontagem && filho != enunciado
                    && filho != confirmar && filho != textoFeedback?.rectTransform)
                    elementosCentrais.Add(elemento);
            }
            separadores = elementosCentrais.ToArray();
            rolagemPalavras = CriarArea(painel, (RectTransform)gerador.containerPalavras, "Available words");
            rolagemMontagem = CriarArea(painel, (RectTransform)gerador.containerMontagem, "Answer");
        }

        float limiteSuperior = enunciado != null ? Borda(enunciado, moldura, false) - 12f
            : moldura.rect.yMax - 120f;
        float limiteInferior = confirmar != null ? Borda(confirmar, moldura, true) + 12f
            : moldura.rect.yMin + 80f;
        if (textoFeedback != null)
            limiteInferior = Mathf.Max(limiteInferior, Borda(textoFeedback.rectTransform, moldura, true) + 12f);

        painel.anchorMin = Vector2.zero;
        painel.anchorMax = Vector2.one;
        painel.offsetMin = new Vector2(30f, limiteInferior - moldura.rect.yMin);
        painel.offsetMax = new Vector2(-30f, limiteSuperior - moldura.rect.yMax);

        float topo = painel.rect.yMax;
        float baseArea = painel.rect.yMin;
        float centro = (topo + baseArea) / 2f;
        float topoSeparadores = float.NegativeInfinity;
        float baseSeparadores = float.PositiveInfinity;
        foreach (var elemento in separadores)
        {
            topoSeparadores = Mathf.Max(topoSeparadores, Borda(elemento, painel, true));
            baseSeparadores = Mathf.Min(baseSeparadores, Borda(elemento, painel, false));
        }

        float meiaFaixa = 6f;
        if (separadores.Length > 0)
        {
            float deslocamento = centro - (topoSeparadores + baseSeparadores) / 2f;
            foreach (var elemento in separadores)
                elemento.anchoredPosition += Vector2.up * deslocamento;
            meiaFaixa += (topoSeparadores - baseSeparadores) / 2f;
        }

        PosicionarArea(rolagemPalavras.viewport, painel, centro + meiaFaixa, topo);
        PosicionarArea(rolagemMontagem.viewport, painel, baseArea, centro - meiaFaixa);
    }

    private static float Borda(RectTransform elemento, RectTransform painel, bool superior)
    {
        var cantos = new Vector3[4];
        elemento.GetWorldCorners(cantos);
        return painel.InverseTransformPoint(cantos[superior ? 1 : 0]).y;
    }

    private static void PosicionarArea(RectTransform area, RectTransform painel, float baseArea, float topo)
    {
        area.anchorMin = new Vector2(0f, 1f);
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(0f, baseArea - painel.rect.yMax);
        area.offsetMax = new Vector2(0f, Mathf.Max(baseArea, topo) - painel.rect.yMax);
    }

    private static ScrollRect CriarArea(RectTransform painel, RectTransform conteudo, string nome)
    {
        var objeto = new GameObject(nome, typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        var area = (RectTransform)objeto.transform;
        area.SetParent(painel, false);
        objeto.GetComponent<Image>().color = Color.clear;

        conteudo.SetParent(area, false);
        conteudo.anchorMin = new Vector2(0f, 1f);
        conteudo.anchorMax = Vector2.one;
        conteudo.pivot = new Vector2(0.5f, 1f);
        conteudo.sizeDelta = Vector2.zero;
        conteudo.anchoredPosition3D = Vector3.zero;

        foreach (var layout in conteudo.GetComponents<LayoutGroup>())
            if (layout is not FlowLayoutGroup) layout.enabled = false;

        var fluxo = conteudo.GetComponent<FlowLayoutGroup>();
        if (fluxo == null) fluxo = conteudo.gameObject.AddComponent<FlowLayoutGroup>();
        fluxo.centralizarLinhas = true;
        fluxo.preservarLarguraDosItens = true;
        fluxo.padding = new RectOffset(10, 10, 6, 6);
        fluxo.spacingX = fluxo.spacingY = 8f;

        var ajuste = conteudo.GetComponent<ContentSizeFitter>();
        if (ajuste == null) ajuste = conteudo.gameObject.AddComponent<ContentSizeFitter>();
        ajuste.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        ajuste.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ajuste.enabled = true;

        var rolagem = objeto.GetComponent<ScrollRect>();
        rolagem.viewport = area;
        rolagem.content = conteudo;
        rolagem.horizontal = false;
        rolagem.movementType = ScrollRect.MovementType.Clamped;
        rolagem.scrollSensitivity = 30f;
        return rolagem;
    }

    private static void ReiniciarRolagem(ScrollRect rolagem)
    {
        if (rolagem == null) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(rolagem.content);
        rolagem.StopMovement();
        rolagem.verticalNormalizedPosition = 1f;
    }

    public string ObterTextoFeedback()
    {
        return feedbackAtualString;
    }

    public int ObterTentativasRestantes()
    {
        return tentativasRestantes;
    }

    public bool VerificarResposta()
    {
        if (exAtual == null || gerador == null || gerador.containerMontagem == null)
            return false;

        List<string> palavrasEscolhidas = ObterPalavrasEscolhidas();

        if (palavrasEscolhidas.Count == 0)
        {
            feedbackAtualString = "Choose at least one word!";
            AtualizarFeedback(feedbackAtualString, Color.yellow);
            return false;
        }

        List<string> respostaCorreta = SepararPalavras(exAtual.respostaCorreta);

        List<string> selecionadas = SepararPalavras(string.Join(" ", palavrasEscolhidas));
        float porcentagem = CalcularPorcentagemAcerto(selecionadas, respostaCorreta);
        bool acertou = selecionadas.Count == respostaCorreta.Count && porcentagem >= 100f;
        if (!acertou && exAtual.respostasEsperadas != null)
        {
            foreach (string esperada in exAtual.respostasEsperadas)
            {
                var palavrasEsperadas = SepararPalavras(esperada);
                if (selecionadas.Count == palavrasEsperadas.Count &&
                    CalcularPorcentagemAcerto(selecionadas, palavrasEsperadas) >= 100f)
                {
                    acertou = true;
                    break;
                }
            }
        }

        if (acertou)
        {
            feedbackAtualString =
                $"Great job. You are right!\n";

            AtualizarFeedback(feedbackAtualString, CoresFeedbackExercicio.Correto);
            return true;
        }

        tentativasRestantes--;

        string detalhes = MontarDetalhesBlocos(palavrasEscolhidas, respostaCorreta);
        bool ultimaTentativa = tentativasRestantes <= 0;

        if (porcentagem <= 70f)
        {
            feedbackAtualString = ultimaTentativa
                ? $"Incorrect answer.{detalhes}"
                : $"Incorrect answer, try again.{detalhes}";
        }
        else
        {
            feedbackAtualString = ultimaTentativa
                ? $"Almost there.{detalhes}"
                : $"Almost there. Try again.{detalhes}";
        }

        AtualizarFeedback(feedbackAtualString, CoresFeedbackExercicio.Incorreto);
        return false;
    }

    private List<string> ObterPalavrasEscolhidas()
    {
        List<string> palavras = new List<string>();

        foreach (Transform filho in gerador.containerMontagem)
        {
            BlocoItem bloco = filho.GetComponent<BlocoItem>();

            if (bloco != null)
            {
                palavras.Add(bloco.ObterPalavra());
            }
        }

        return palavras;
    }

    internal static List<string> SepararPalavras(string frase)
    {
        string fraseLimpa = NormalizarFrase(frase);
        string[] partes = fraseLimpa.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);

        List<string> palavras = new List<string>();

        foreach (string p in partes)
        {
            if (!string.IsNullOrWhiteSpace(p))
                palavras.Add(p.Trim());
        }

        return palavras;
    }

    private static string NormalizarFrase(string frase)
    {
        return (frase ?? string.Empty)
            .Trim()
            .ToLowerInvariant()
            .Replace(".", "")
            .Replace("?", "")
            .Replace("!", "")
            .Replace(",", "");
    }

    private float CalcularPorcentagemAcerto(List<string> jogador, List<string> correta)
    {
        if (correta.Count == 0) return 0f;

        int acertos = 0;
        int total = correta.Count;

        for (int i = 0; i < total; i++)
        {
            if (i < jogador.Count)
            {
                string palavraJogador = NormalizarFrase(jogador[i]);
                string palavraCorreta = NormalizarFrase(correta[i]);

                if (palavraJogador == palavraCorreta)
                {
                    acertos++;
                }
            }
        }

        return (acertos / (float)total) * 100f;
    }

    private string MontarDetalhesBlocos(List<string> jogador, List<string> correta)
    {
        List<string> certos = new List<string>();
        List<string> faltando = new List<string>();

        List<string> jogadorNormalizado = new List<string>();

        foreach (string palavra in jogador)
        {
            jogadorNormalizado.Add(NormalizarFrase(palavra));
        }

        foreach (string palavraCorreta in correta)
        {
            string normalCorreta = NormalizarFrase(palavraCorreta);

            if (jogadorNormalizado.Contains(normalCorreta))
            {
                certos.Add(palavraCorreta);
                jogadorNormalizado.Remove(normalCorreta);
            }
            else
            {
                faltando.Add(palavraCorreta);
            }
        }

        string texto = "";

        if (certos.Count > 0)
            texto += "\nCorrect blocks: " + string.Join(", ", certos);

        if (faltando.Count > 0)
            texto += "\nMissing blocks: " + string.Join(", ", faltando);

        return texto;
    }

    public void BloquearBlocos()
    {
        BloquearContainer(gerador.containerMontagem);
        BloquearContainer(gerador.containerPalavras);
    }

    public void LiberarBlocos()
    {
        LiberarContainer(gerador.containerMontagem);
        LiberarContainer(gerador.containerPalavras);
    }

    private void BloquearContainer(Transform container)
    {
        foreach (Transform filho in container)
        {
            CanvasGroup cg = filho.GetComponent<CanvasGroup>();

            if (cg == null)
                cg = filho.gameObject.AddComponent<CanvasGroup>();

            cg.interactable = false;
            cg.blocksRaycasts = false;

            BlocoItem bloco = filho.GetComponent<BlocoItem>();
            if (bloco != null)
                bloco.enabled = false;
        }
    }

    private void LiberarContainer(Transform container)
    {
        foreach (Transform filho in container)
        {
            CanvasGroup cg = filho.GetComponent<CanvasGroup>();

            if (cg == null)
                cg = filho.gameObject.AddComponent<CanvasGroup>();

            cg.interactable = true;
            cg.blocksRaycasts = true;

            BlocoItem bloco = filho.GetComponent<BlocoItem>();
            if (bloco != null)
                bloco.enabled = true;
        }
    }

    private void AtualizarFeedback(string texto, Color cor)
    {
        if (textoFeedback != null)
        {
            textoFeedback.color = cor;
            textoFeedback.text = texto;
        }
    }
}
