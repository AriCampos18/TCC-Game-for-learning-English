using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CompletarFraseUI : MonoBehaviour
{
    [Header("Interface")]
    [SerializeField] private TMP_Text textoEnunciado;
    [SerializeField] private Transform areaFrase;
    [SerializeField] private Transform containerOpcoes;
    [SerializeField] private Button prefabBotaoPalavra;
    [SerializeField] private TMP_Text textoFeedback;

    [Header("Configuração")]
    [SerializeField] private int tentativasIniciais = 3;
    [SerializeField] private string marcadorEspacoVazio = "________";
    [SerializeField] private Color corSelecionado = new Color(1f, 0.85f, 0.35f);
    [SerializeField] private Color corNormal = Color.white;

    private ExercicioCompletarFrase exercicioAtual;
    private readonly List<Button> botoesOpcoes = new List<Button>();
    private readonly List<Button> botoesLacunas = new List<Button>();
    private readonly List<string> respostasSelecionadas = new List<string>();
    private readonly List<Button> opcoesNasLacunas = new List<Button>();
    private readonly List<string> respostasCorretas = new List<string>();

    private string palavraSelecionada;
    private Button opcaoSelecionada;
    private int tentativasRestantes;
    private bool bloqueado;

    public bool InicializarExercicio(ExercicioCompletarFrase exercicio)
    {
        if (exercicio == null)
        {
            Debug.LogError("CompletarFraseUI recebeu um exercício nulo.");
            return false;
        }

        if (areaFrase == null || containerOpcoes == null || prefabBotaoPalavra == null)
        {
            Debug.LogError("Configure AreaFrase, ContainerOpcoes e PrefabBotaoPalavra no Inspector.");
            return false;
        }

        exercicioAtual = exercicio;
        tentativasRestantes = Mathf.Max(1, tentativasIniciais);
        palavraSelecionada = null;
        opcaoSelecionada = null;
        bloqueado = false;

        LimparFilhos(areaFrase);
        LimparFilhos(containerOpcoes);
        botoesOpcoes.Clear();
        botoesLacunas.Clear();
        respostasSelecionadas.Clear();
        opcoesNasLacunas.Clear();
        respostasCorretas.Clear();

        if (textoEnunciado != null)
            textoEnunciado.text = exercicio.enunciado;

        PrepararRespostasCorretas(exercicio);
        CriarFrase(exercicio);
        CriarOpcoes(exercicio);
        if (botoesLacunas.Count == 0)
            Debug.LogError("O exercício de Completar Frase precisa ter pelo menos uma lacuna.");

        if (botoesOpcoes.Count == 0)
            Debug.LogError("O exercício de Completar Frase precisa ter pelo menos uma opção.");

        MostrarFeedback(string.Empty, CoresFeedbackExercicio.Neutro);
        return botoesLacunas.Count > 0 && botoesOpcoes.Count > 0
            && botoesLacunas.Count == respostasSelecionadas.Count;
    }

    private void PrepararRespostasCorretas(ExercicioCompletarFrase exercicio)
    {
        // Para uma lacuna, use respostaCorreta normalmente.
        // Para várias lacunas, separe as respostas com | na mesma ordem das lacunas.
        if (exercicio.respostasCorretas != null && exercicio.respostasCorretas.Count > 0)
        {
            respostasCorretas.AddRange(exercicio.respostasCorretas);
        }
        else if (exercicio.partesFrase != null && exercicio.partesFrase.Count > 1)
        {
            respostasCorretas.AddRange(
                (exercicio.respostaCorreta ?? string.Empty)
                .Split('|')
                .Select(r => r.Trim())
            );

            int quantidadeLacunas = exercicio.partesFrase.Count - 1;

            while (respostasCorretas.Count < quantidadeLacunas)
                respostasCorretas.Add(string.Empty);

            if (respostasCorretas.Count > quantidadeLacunas)
                respostasCorretas.RemoveRange(quantidadeLacunas, respostasCorretas.Count - quantidadeLacunas);
        }
        else
        {
            respostasCorretas.Add((exercicio.respostaCorreta ?? string.Empty).Trim());
        }

        for (int i = 0; i < respostasCorretas.Count; i++)
        {
            respostasSelecionadas.Add(string.Empty);
            opcoesNasLacunas.Add(null);
        }
    }

    private void CriarFrase(ExercicioCompletarFrase exercicio)
    {
        // Com partesFrase, cada item representa um trecho fixo.
        // Ex.: ["She ", " to work and ", " lunch."] cria duas lacunas.
        if (exercicio.partesFrase != null && exercicio.partesFrase.Count > 1)
        {
            for (int i = 0; i < exercicio.partesFrase.Count; i++)
            {
                CriarTrechoTexto(exercicio.partesFrase[i]);

                if (i < exercicio.partesFrase.Count - 1)
                    CriarBotaoLacuna(i);
            }
        }
        else
        {
            CriarTrechoTexto(exercicio.fraseAntes);
            CriarBotaoLacuna(0);
            CriarTrechoTexto(exercicio.fraseDepois);
        }
    }

    private void CriarTrechoTexto(string trecho)
    {
        foreach (string palavra in (trecho ?? string.Empty).Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries))
            CriarPalavra(palavra);
    }

    private void CriarPalavra(string palavra)
    {
        GameObject objetoTexto = new GameObject("TrechoFrase", typeof(RectTransform), typeof(TextMeshProUGUI));
        objetoTexto.transform.SetParent(areaFrase, false);

        TextMeshProUGUI texto = objetoTexto.GetComponent<TextMeshProUGUI>();
        texto.text = palavra;
        texto.fontSize = 28;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        float larguraNatural = texto.GetPreferredValues(palavra, Mathf.Infinity, Mathf.Infinity).x;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 14;
        texto.fontSizeMax = 28;
        texto.color = Color.black;
        texto.alignment = TextAlignmentOptions.Midline;
        texto.raycastTarget = false;

        LayoutElement layout = objetoTexto.AddComponent<LayoutElement>();
        layout.preferredWidth = Mathf.Ceil(larguraNatural) + 4f;
        layout.preferredHeight = 40f;
        layout.flexibleWidth = 0;
    }

    private void CriarBotaoLacuna(int indice)
    {
        Button botao = Instantiate(prefabBotaoPalavra, areaFrase);
        botao.name = $"CampoResposta_{indice + 1}";
        botao.gameObject.SetActive(true);

        TMP_Text texto = botao.GetComponentInChildren<TMP_Text>();
        if (texto != null)
            texto.text = marcadorEspacoVazio;
        DimensionarBotao(botao, texto, 140f);

        int indiceCapturado = indice;
        botao.onClick.RemoveAllListeners();
        botao.onClick.AddListener(() => ClicarNaLacuna(indiceCapturado));

        botoesLacunas.Add(botao);
    }

    private void CriarOpcoes(ExercicioCompletarFrase exercicio)
    {
        if (exercicio.opcoes == null)
        {
            Debug.LogWarning("O exercício não possui opções cadastradas.");
            return;
        }

        foreach (string opcao in exercicio.opcoes)
        {
            Button botao = Instantiate(prefabBotaoPalavra, containerOpcoes);
            botao.gameObject.SetActive(true);
            botao.name = $"Opcao_{opcao}";

            TMP_Text texto = botao.GetComponentInChildren<TMP_Text>();
            if (texto != null)
                texto.text = opcao;
            DimensionarBotao(botao, texto, 90f);

            string opcaoCapturada = opcao;
            botao.onClick.RemoveAllListeners();
            botao.onClick.AddListener(() => SelecionarPalavra(opcaoCapturada, botao));

            botoesOpcoes.Add(botao);
        }
    }

    private static void DimensionarBotao(Button botao, TMP_Text rotulo, float minimo)
    {
        var layout = botao.GetComponent<LayoutElement>();
        if (layout == null) layout = botao.gameObject.AddComponent<LayoutElement>();
        if (rotulo != null && !rotulo.enableAutoSizing)
        {
            rotulo.fontSizeMax = rotulo.fontSize;
            rotulo.fontSizeMin = 14f;
            rotulo.enableAutoSizing = true;
        }
        layout.preferredWidth = Mathf.Max(minimo, (rotulo != null ? rotulo.GetPreferredValues(rotulo.text, 0f, 0f).x : 0f) + 28f);
        layout.preferredHeight = 46f;
    }

    private void SelecionarPalavra(string palavra, Button botao)
    {
        if (bloqueado)
            return;

        palavraSelecionada = palavra;
        opcaoSelecionada = botao;

        foreach (Button opcao in botoesOpcoes)
        {
            Image imagem = opcao.GetComponent<Image>();
            if (imagem != null)
                imagem.color = opcao == botao ? corSelecionado : corNormal;
        }

        MostrarFeedback($"Selected: {palavra}. Now choose a blank.", CoresFeedbackExercicio.Neutro);
    }

    private void ClicarNaLacuna(int indice)
    {
        if (bloqueado)
            return;

        var opcaoAnterior = opcoesNasLacunas[indice];
        if (opcaoAnterior != null)
        {
            opcoesNasLacunas[indice] = null;
            respostasSelecionadas[indice] = string.Empty;
            opcaoAnterior.gameObject.SetActive(true);
            AtualizarVisualLacuna(indice);
            return;
        }

        if (opcaoSelecionada == null || string.IsNullOrEmpty(palavraSelecionada))
            return;

        opcoesNasLacunas[indice] = opcaoSelecionada;
        respostasSelecionadas[indice] = palavraSelecionada;
        opcaoSelecionada.gameObject.SetActive(false);
        AtualizarVisualLacuna(indice);
        palavraSelecionada = null;
        opcaoSelecionada = null;

        foreach (Button opcao in botoesOpcoes)
        {
            Image imagem = opcao.GetComponent<Image>();
            if (imagem != null)
                imagem.color = corNormal;
        }

        MostrarFeedback(string.Empty, CoresFeedbackExercicio.Neutro);
    }

    private void AtualizarVisualLacuna(int indice)
    {
        TMP_Text texto = botoesLacunas[indice].GetComponentInChildren<TMP_Text>();
        if (texto != null)
            texto.text = string.IsNullOrEmpty(respostasSelecionadas[indice])
                ? marcadorEspacoVazio
                : respostasSelecionadas[indice];
        DimensionarBotao(botoesLacunas[indice], texto, 140f);
    }

    public bool Respondeu()
    {
        return respostasSelecionadas.Count > 0 &&
               respostasSelecionadas.All(r => !string.IsNullOrWhiteSpace(r));
    }

    internal string[] ObterRespostasSelecionadas() => respostasSelecionadas.ToArray();

    public bool EstaCorreto()
    {
        if (!Respondeu() || respostasCorretas.Count != respostasSelecionadas.Count)
            return false;

        for (int i = 0; i < respostasSelecionadas.Count; i++)
        {
            if (!string.Equals(
                NormalizarResposta(respostasSelecionadas[i]),
                NormalizarResposta(respostasCorretas[i]),
                System.StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

    private static string NormalizarResposta(string resposta)
    {
        return string.Join(" ", (resposta ?? string.Empty)
            .Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries));
    }

    public void ReduzirTentativa()
    {
        if (!bloqueado && tentativasRestantes > 0)
            tentativasRestantes--;
    }

    public int ObterTentativasRestantes()
    {
        return tentativasRestantes;
    }

    public void MostrarFeedback(string mensagem, Color cor)
    {
        if (textoFeedback == null)
            return;

        textoFeedback.text = mensagem;
        textoFeedback.color = cor;
    }

    public void BloquearOpcoes()
    {
        bloqueado = true;

        foreach (Button botao in botoesOpcoes)
            botao.interactable = false;

        foreach (Button botao in botoesLacunas)
            botao.interactable = false;
    }

    private void LimparFilhos(Transform pai)
    {
        for (int i = pai.childCount - 1; i >= 0; i--)
        {
            var filho = pai.GetChild(i).gameObject;
            filho.SetActive(false);
            Destroy(filho);
        }
    }
}
