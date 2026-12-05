using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ModalGerenciarExercicios
{
    [SerializeField] private Button botaoAnalisarRascunho;
    private Button botaoValidarRascunho;
    private CancellationTokenSource analiseAtual;

    private static string LimitarIA(string valor, int tamanho) =>
        string.IsNullOrEmpty(valor) ? "" : valor.Substring(0, Math.Min(tamanho, valor.Length));

    private static string TextoSeguroIA(string valor) =>
        (valor ?? "").Replace("<", "‹").Replace(">", "›");

    private static string MensagemFalhaAssistencia(Exception erro) => erro switch
    {
        HttpRequestException => "Não foi possível conectar ao servidor. Verifique a conexão e tente novamente.",
        OperationCanceledException => "O servidor demorou para responder. Tente novamente.",
        Newtonsoft.Json.JsonException => "O servidor retornou uma resposta inválida para a assistência.",
        _ => "A assistência está indisponível nesta sessão. Confira o acesso administrativo."
    };

    private static string[] PassosParaIA(IEnumerable<Linha> linhas) => linhas.Where(r => !r.Excluida)
        .Select(r => r.Exercicio == null
            ? LimitarIA($"{(r.Etapa.Tipo == TipoEtapaRoteiro.Fala ? "NPC" : "Milestone")} ({r.Etapa.Npc}): {r.FalaAtual ?? r.Etapa.Chave}", 400)
            : DescreverExercicioParaIA(r.Exercicio))
        .ToArray();

    private static string DescreverExercicioParaIA(ExercicioBase exercicio)
    {
        var resposta = exercicio switch
        {
            ExercicioAlternativas a => a.alternativas?.ElementAtOrDefault(a.alternativaCorreta),
            ExercicioSpeaking s when !s.modoLivre => s.opcoesFala?.ElementAtOrDefault(s.respostaCorreta),
            ExercicioBlocos b => b.respostaCorreta,
            ExercicioCompletarFrase l => l.respostasCorretas?.Count > 0
                ? string.Join(" / ", l.respostasCorretas) : l.respostaCorreta,
            _ => exercicio.respostasEsperadas?.FirstOrDefault()
        };
        return LimitarIA("Learner exercise: " + LimitarIA(exercicio.enunciado, 245)
            + (string.IsNullOrWhiteSpace(resposta) ? "" : " | Expected learner answer: " + LimitarIA(resposta, 105)), 400);
    }

    private static Button BotaoAssistencia(Button modelo, string nome, string texto)
    {
        var botao = Instantiate(modelo, modelo.transform.parent, false);
        botao.gameObject.name = nome;
        botao.onClick = new Button.ButtonClickedEvent();
        VinculosModaisTcc.Texto(botao.GetComponentInChildren<TMP_Text>(true), texto);
        botao.gameObject.SetActive(true);
        return botao;
    }

    private void PrepararBotaoAnalise()
    {
        if (botaoAnalisarRascunho == null)
            botaoAnalisarRascunho = Filho<Button>(gameObject, "BtnAnalisarRascunho");
        if (botaoAnalisarRascunho == null)
            botaoAnalisarRascunho = BotaoAssistencia(botaoSalvar, "BtnAnalisarRascunho", "Analisar rascunho");
        botaoValidarRascunho = Filho<Button>(gameObject, "BtnValidarRascunho");
        if (botaoValidarRascunho != null) botaoValidarRascunho.onClick.AddListener(ValidarRascunho);
        botaoAnalisarRascunho.onClick.AddListener(ValidarOuAnalisarRascunho);
    }

    private void ValidarRascunho() => ValidarPrevia(false);

    private void ValidarOuAnalisarRascunho()
    {
        if (botaoValidarRascunho == null && filtro == (6, "A1")
            && revisoesRascunho.TryGetValue(filtro, out var revisao) && revisao.Base == 47)
            ValidarPrevia(true);
        else
            AnalisarRascunho();
    }

    private async void ValidarPrevia(bool permitirAnalise)
    {
        bool RecorteSelecionado() => filtro == (6, "A1") && seletorCenario.value == 6 && seletorNivel.value == 1;
        if (analiseAtual != null || consulta != null || !MesmaConta || submodal != null || aviso != null
            || roteiro == null || movendo != null || !RecorteSelecionado())
            return;

        var linhas = roteiro;
        var etapas = SerializarRascunho(linhas);
        var administrador = conta;
        using var pedido = new CancellationTokenSource();
        analiseAtual = pedido;
        var botao = botaoValidarRascunho ?? botaoAnalisarRascunho;
        botao.interactable = false;
        status.text = "Validando a prévia…";
        bool Vigente() => this != null && isActiveAndEnabled && MesmaConta && conta == administrador
            && roteiro == linhas && RecorteSelecionado() && !pedido.IsCancellationRequested;
        try
        {
            await salvamentoRascunhos;
            if (!Vigente()) return;
            if (!revisoesRascunho.TryGetValue(filtro, out var revisao) || revisao.Base != 47)
            {
                status.text = "Prévia indisponível.";
                Avisar("Revise o rascunho", "A linha de base do rascunho não está disponível.");
                return;
            }
            var gerente = ExerciseManager.Instance ?? throw new InvalidOperationException();
            var dados = new JObject { ["base_version_id"] = revisao.Base, ["revision"] = revisao.Revision, ["steps"] = etapas };
            var resposta = await gerente.RequisitarRascunho(6, "A1", HttpMethod.Post, dados, pedido.Token, validar: true);
            if (!Vigente()) return;
            if (!JToken.DeepEquals(etapas, SerializarRascunho(linhas)))
            {
                status.text = "O rascunho mudou. Valide novamente.";
                return;
            }
            if ((int?)resposta?["data"]?["preview"]?["exercise_count"] is not int quantidade)
            {
                status.text = "Prévia indisponível.";
                Avisar("Revise o rascunho", TextoSeguroIA((string)resposta?["error"]?["message"]
                    ?? "Não foi possível validar. Tente novamente."));
                return;
            }
            status.text = $"Prévia validada · {quantidade} exercícios avaliáveis";
            Avisar("Prévia executável", $"O roteiro tem {quantidade} exercícios avaliáveis. A versão dos aprendizes foi preservada."
                + (permitirAnalise ? "\n\nDeseja analisar com IA?" : ""),
                permitirAnalise ? AnalisarRascunho : null);
        }
        catch (Exception e) when (e is HttpRequestException || e is Newtonsoft.Json.JsonException
            || e is InvalidOperationException || e is OperationCanceledException)
        {
            if (Vigente()) status.text = "Não foi possível validar a prévia. Tente novamente.";
        }
        finally
        {
            if (analiseAtual == pedido) analiseAtual = null;
            if (botao != null) botao.interactable = true;
        }
    }

    private async void AnalisarRascunho()
    {
        if (analiseAtual != null || consulta != null || !MesmaConta || submodal != null || aviso != null
            || roteiro == null || seletorCenario.value != filtro.cenario || seletorNivel.value <= 0
            || LinhaDoTempoExercicios.Niveis[seletorNivel.value - 1] != filtro.nivel)
            return;
        var selecao = filtro;
        var administrador = conta;
        var linhas = roteiro;
        var etapas = SerializarRascunho(linhas);
        using var pedido = new CancellationTokenSource();
        var token = pedido.Token;
        bool Vigente() => this != null && isActiveAndEnabled && MesmaConta && conta == administrador
            && roteiro == linhas && filtro == selecao && !token.IsCancellationRequested;
        analiseAtual = pedido;
        botaoAnalisarRascunho.interactable = false;
        status.text = "Analisando o recorte selecionado...";
        try
        {
            await salvamentoRascunhos;
            if (!Vigente()) return;
            if (!revisoesRascunho.TryGetValue(selecao, out var revisao))
            {
                status.text = "Análise indisponível.";
                Avisar("Análise indisponível", "Este recorte precisa de uma linha de base carregada.");
                return;
            }
            var dados = new JObject { ["base_version_id"] = revisao.Base, ["revision"] = revisao.Revision, ["steps"] = etapas };
            var gerente = ExerciseManager.Instance ?? throw new InvalidOperationException();
            var resposta = await gerente.RequisitarAssistenciaPedagogica(
                $"api/admin/scripts/{selecao.cenario}/{Uri.EscapeDataString(selecao.nivel)}/draft/analyze", dados, token);
#if UNITY_EDITOR
            Debug.Log($"[Rascunho/Revisão] analisar cenário={selecao.cenario} nível={selecao.nivel}, "
                + $"enviada={revisao.Revision}, erro={resposta?["error"]?["code"]}.", this);
#endif
            if (!Vigente()) return;
            if (!JToken.DeepEquals(etapas, SerializarRascunho(linhas)))
            {
                status.text = "O rascunho mudou. Solicite uma nova análise.";
                return;
            }
            if (resposta?["data"]?["findings"] is not JArray observacoes)
            {
                status.text = "Análise indisponível.";
                Avisar("Análise indisponível", TextoSeguroIA((string)resposta?["error"]?["message"]
                    ?? "Tente novamente."));
                return;
            }

            status.text = observacoes.Count == 0 ? "Análise concluída. Nenhuma inconsistência identificada."
                : $"Análise: {observacoes.Count} recomendações.";
            void Mostrar(int i)
            {
                if (!Vigente() || !JToken.DeepEquals(etapas, SerializarRascunho(linhas))) return;
                var item = observacoes[i];
                string id = (string)item["step_id"];
                var visiveis = linhas.Where(r => !r.Excluida).ToList();
                int posicao = visiveis.FindIndex(r => (r.IdBase ?? r.Chave) == id);
                var linha = posicao < 0 ? null : visiveis[posicao];
                string etapa = LimitarIA(linha?.Exercicio?.enunciado ?? linha?.FalaAtual ?? id, 100);
                string gravidade = (string)item["severity"] switch { "high" => "alta", "medium" => "média", _ => "baixa" };
                string local = (int?)item["removed_position"] is int removida
                    ? $"Etapa removida (posição anterior {removida})"
                    : $"Etapa {posicao + 1} · {linha?.Etapa.Npc}: {etapa}";
                Avisar($"Recomendação {i+1}/{observacoes.Count} ({gravidade})",
                    TextoSeguroIA($"{local}\n\n{item["description"]}\n\nSugestão: {item["recommendation"]}"),
                    i + 1 < observacoes.Count ? () => Mostrar(i+1) : null);
            }
            if (observacoes.Count > 0) Mostrar(0);
            else Avisar("Análise pedagógica", "Análise concluída. Nenhuma inconsistência identificada.");
        }
        catch (Exception e) when (e is HttpRequestException or InvalidOperationException
            or Newtonsoft.Json.JsonException or OperationCanceledException)
        {
            if (Vigente()) status.text = "Não foi possível analisar o rascunho. Tente novamente.";
        }
        finally
        {
            if (analiseAtual == pedido) analiseAtual = null;
            if (botaoAnalisarRascunho != null) botaoAnalisarRascunho.interactable = true;
        }
    }

    private void ConfigurarDistratores(GameObject painel, Button salvar, Linha row, Linha ancora, int tipo,
        TMP_InputField enunciado, TMP_InputField frase, TMP_InputField respostas, TMP_InputField extras,
        TMP_InputField[] opcoes, int indiceCorreta, List<GameObject> temporarios, List<Action> remover)
    {
        var botao = Filho<Button>(painel, "GerarDistratores");
        if (botao == null)
        {
            botao = BotaoAssistencia(salvar, "GerarDistratores", "Sugerir distratores");
            temporarios.Add(botao.gameObject);
        }
        botao.interactable = true;
        var quantidade = Filho<TMP_InputField>(painel, "InputQuantidadeDistratores");
        if (quantidade != null)
        {
            quantidade.interactable = true;
            quantidade.SetTextWithoutNotify("2");
        }
        var label = botao.GetComponentInChildren<TMP_Text>(true);
        string titulo = label != null ? label.text : "";
        var cancelamento = new CancellationTokenSource();
        var token = cancelamento.Token;
        remover.Add(() => { cancelamento.Cancel(); cancelamento.Dispose(); });
        var selecao = filtro;
        var alvo = row ?? ancora;
        bool Vigente() => this != null && MesmaConta && submodal == painel && filtro == selecao
            && !token.IsCancellationRequested;
        JObject Estado() => JObject.FromObject(new { prompt = enunciado.text, template = frase?.text ?? "",
            answers = respostas?.text ?? "", extras = extras?.text ?? "", count = quantidade?.text ?? "",
            options = opcoes.Select(o => o.text).ToArray() });

        LigarTemporario(botao, async () =>
        {
            if (!Vigente() || !botao.interactable || aviso != null || alvo == null) return;
            var estado = Estado();
            int posicao = roteiro.IndexOf(alvo);
            var indices = Enumerable.Range(0, opcoes.Length).Where(i => i != indiceCorreta).ToArray();
            var certas = tipo == 4 ? new List<string> { frase.text.Trim() } : tipo == 5 ? Linhas(respostas.text)
                : new List<string> { opcoes[indiceCorreta].text.Trim() };
            var existentes = tipo is 4 or 5 ? Linhas(extras.text) : indices.Select(i => opcoes[i].text.Trim())
                .Where(o => o.Length > 0).ToList();
            int total = indices.Length;
            if (tipo is 4 or 5 && (!int.TryParse(quantidade?.text ?? "2", out total) || total is < 1 or > 6))
                total = 0;
            if (string.IsNullOrWhiteSpace(enunciado.text) || certas.Count == 0 || certas.Any(string.IsNullOrWhiteSpace))
            {
                Avisar("Campos obrigatórios", "Informe o enunciado e a resposta correta para sugerir distratores.");
                return;
            }
            if (tipo == 5 && frase.text.Split(new[] { "__" }, StringSplitOptions.None).Length != certas.Count + 1)
            {
                Avisar("Lacunas inválidas", "Use __ para marcar cada lacuna e informe uma resposta por linha.");
                return;
            }
            if (total == 0 || tipo == 5 && existentes.Concat(certas)
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() + total > 6)
            {
                Avisar("Quantidade inválida", "Confira a quantidade de distratores e o limite de opções do exercício.");
                return;
            }
            if (posicao < 0)
            {
                Avisar("Contexto inválido", "A posição do exercício não foi encontrada no rascunho.");
                return;
            }
            botao.interactable = false;
            VinculosModaisTcc.Texto(label, "Gerando...");
            try
            {
                var dados = new { id_cenario = selecao.cenario, nivel = selecao.nivel, npc = alvo.Etapa.Npc,
                    kind = tipo switch { 1 => "speaking_options", 3 => "multiple_choice", 4 => "word_order", _ => "phrase_completion" },
                    prompt = enunciado.text, template = frase?.text ?? "", correct = certas, avoid = existentes,
                    count = total, position = roteiro.Take(posicao).Count(r => !r.Excluida) + 1,
                    before = PassosParaIA(roteiro.Take(posicao).Where(r => !r.Excluida).TakeLast(5)),
                    after = PassosParaIA(roteiro.Skip(posicao + (row == null ? 0 : 1)).Take(5)) };
                var gerente = ExerciseManager.Instance ?? throw new InvalidOperationException();
                var resposta = await gerente.RequisitarAssistenciaPedagogica("api/admin/exercises/distractors", dados, token);
                if (!Vigente() || !JToken.DeepEquals(estado, Estado())) return;
                if (resposta?["data"]?["distractors"] is not JArray sugestoes || sugestoes.Count != total)
                {
                    Avisar("Sugestões indisponíveis", TextoSeguroIA((string)resposta?["error"]?["message"]
                        ?? "A resposta não trouxe a quantidade solicitada de distratores válidos."));
                    return;
                }
                string[] valores = sugestoes.Values<string>().ToArray();
                if (tipo is 1 or 3 && (valores.Any(string.IsNullOrWhiteSpace) || OpcoesDuplicadas(certas.Concat(valores))))
                {
                    Avisar("Sugestões incompatíveis", "A IA retornou distratores repetidos ou iguais à resposta correta. Tente novamente.");
                    return;
                }
                string acao = tipo is 4 or 5 ? "Aceitar e adicionar aos campos" : "Aceitar e substituir as opções incorretas";
                Avisar("Distratores sugeridos", TextoSeguroIA(string.Join("\n", valores)) + "\n\n" + acao + "?",
                    () =>
                    {
                        if (!Vigente() || !JToken.DeepEquals(estado, Estado())) return;
                        if (tipo is 4 or 5)
                        {
                            IEnumerable<string> baseOpcoes = existentes;
                            if (tipo == 4 && !existentes.Any()) baseOpcoes = Regex.Split(certas[0], @"\s+");
                            extras.text = string.Join("\n", baseOpcoes.Concat(valores));
                        }
                        else
                            for (int i = 0; i < indices.Length; i++)
                                opcoes[indices[i]].text = valores[i];
                    });
            }
            catch (Exception e) when (e is HttpRequestException or InvalidOperationException
                or Newtonsoft.Json.JsonException or OperationCanceledException)
            {
                if (Vigente()) Avisar("Sugestões indisponíveis", MensagemFalhaAssistencia(e));
            }
            finally
            {
                if (Vigente())
                {
                    botao.interactable = true;
                    VinculosModaisTcc.Texto(label, titulo);
                }
            }
        }, remover);
    }
}
