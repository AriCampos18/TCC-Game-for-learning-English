using System.Collections.Generic;
using System.Linq;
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

    public void InicializarExercicio(ExercicioBlocos exercicio, bool embaralhar = false)
    {
        if (exercicio != null)
        {
            exAtual = exercicio;
            tentativasRestantes = 3;
            feedbackAtualString = "";

            AtualizarFeedback(string.Empty, CoresFeedbackExercicio.Neutro);

            gerador.CriarBlocosDasPalavras(PrepararPalavras(exercicio, embaralhar));

            LiberarBlocos();
        }
    }

    internal static string[] PrepararPalavras(ExercicioBlocos exercicio, bool embaralhar)
    {
        var palavras = exercicio.blocosPalavras.ToArray();
        if (!embaralhar) return palavras;
        for (int i = palavras.Length - 1; i > 0; i--)
        {
            int outro = Random.Range(0, i + 1);
            (palavras[i], palavras[outro]) = (palavras[outro], palavras[i]);
        }
        if (palavras.Length > 1 && palavras.SequenceEqual(exercicio.blocosPalavras))
        {
            int outro = System.Array.FindIndex(palavras, palavra => palavra != palavras[0]);
            if (outro > 0) (palavras[0], palavras[outro]) = (palavras[outro], palavras[0]);
        }
        return palavras;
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

    internal List<string> ObterPalavrasEscolhidas()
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
