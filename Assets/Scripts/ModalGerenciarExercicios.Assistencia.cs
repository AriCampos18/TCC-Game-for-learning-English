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

    private static string[] PassosParaIA(IEnumerable<Linha> linhas) => linhas.Where(r => !r.Excluida)
        .Select(r => LimitarIA($"{r.Etapa.Npc ?? "Marco"}: {r.Exercicio?.enunciado ?? r.FalaAtual ?? r.Etapa.Chave}", 400))
        .ToArray();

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
            botaoAnalisarRascunho = Filho<Button>(gameObject, "BtnAnalisarRascunho")
                ?? BotaoAssistencia(botaoSalvar, "BtnAnalisarRascunho", "Analisar rascunho");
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
            || roteiro == null || movendo != null || !RecorteSelecionado()
            || !revisoesRascunho.TryGetValue(filtro, out var revisao) || revisao.Base != 47)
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
        if (!revisoesRascunho.TryGetValue(selecao, out var revisao))
        {
            Avisar("Analise indisponivel", "Este recorte precisa de uma linha de base carregada.");
            return;
        }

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
            var dados = new JObject { ["base_version_id"] = revisao.Base, ["steps"] = etapas };
            var gerente = ExerciseManager.Instance ?? throw new InvalidOperationException();
            var resposta = await gerente.RequisitarAssistenciaPedagogica(
                $"api/admin/scripts/{selecao.cenario}/{Uri.EscapeDataString(selecao.nivel)}/draft/analyze", dados, token);
            if (!Vigente()) return;
            if (!JToken.DeepEquals(etapas, SerializarRascunho(linhas)))
            {
                status.text = "O rascunho mudou. Solicite uma nova analise.";
                return;
            }
            if (resposta?["data"]?["findings"] is not JArray observacoes)
            {
                status.text = "Analise indisponivel.";
                Avisar("Analise indisponivel", TextoSeguroIA((string)resposta?["error"]?["message"]
                    ?? "Tente novamente."));
                return;
            }

            status.text = $"Analise: {observacoes.Count} recomendacoes.";
            void Mostrar(int i)
            {
                if (!Vigente() || !JToken.DeepEquals(etapas, SerializarRascunho(linhas))) return;
                var item = observacoes[i];
                string id = (string)item["step_id"];
                var visiveis = linhas.Where(r => !r.Excluida).ToList();
                int posicao = visiveis.FindIndex(r => (r.IdBase ?? r.Chave) == id);
                var linha = posicao < 0 ? null : visiveis[posicao];
                string etapa = LimitarIA(linha?.Exercicio?.enunciado ?? linha?.FalaAtual ?? id, 100);
                string gravidade = (string)item["severity"] switch { "high" => "alta", "medium" => "media", _ => "baixa" };
                Avisar($"Recomendacao {i+1}/{observacoes.Count} ({gravidade})",
                    TextoSeguroIA($"Etapa {posicao+1} - {linha?.Etapa.Npc}: {etapa}\n\n{item["description"]}\n\nSugestao: {item["recommendation"]}"),
                    i + 1 < observacoes.Count ? () => Mostrar(i+1) : null);
            }
            if (observacoes.Count > 0) Mostrar(0);
            else Avisar("Analise pedagogica", "Nenhuma inconsistencia foi apontada para as alteracoes deste recorte.");
        }
        catch (Exception e) when (e is HttpRequestException or InvalidOperationException
            or Newtonsoft.Json.JsonException or OperationCanceledException)
        {
            if (Vigente()) status.text = "Nao foi possivel analisar o rascunho. Tente novamente.";
        }
        finally
        {
            if (analiseAtual == pedido) analiseAtual = null;
            if (botaoAnalisarRascunho != null) botaoAnalisarRascunho.interactable = true;
        }
    }

    private void ConfigurarDistratores(GameObject painel, Button salvar, Linha row, Linha ancora, int tipo,
        TMP_InputField enunciado, TMP_InputField frase, TMP_InputField respostas, TMP_InputField extras,
        TMP_InputField[] opcoes, Toggle[] corretas, List<GameObject> temporarios, List<Action> remover)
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
            options = opcoes.Select(o => o.text).ToArray(), marks = corretas.Select(t => t.isOn).ToArray() });

        LigarTemporario(botao, async () =>
        {
            if (!Vigente() || !botao.interactable || aviso != null || alvo == null) return;
            var estado = Estado();
            int posicao = roteiro.IndexOf(alvo);
            var indices = Enumerable.Range(0, opcoes.Length).Where(i => !corretas[i].isOn).ToArray();
            var certas = tipo == 4 ? new List<string> { frase.text.Trim() } : tipo == 5 ? Linhas(respostas.text)
                : Enumerable.Range(0, opcoes.Length).Where(i => corretas[i].isOn).Select(i => opcoes[i].text.Trim()).ToList();
            var existentes = tipo is 4 or 5 ? Linhas(extras.text) : indices.Select(i => opcoes[i].text.Trim())
                .Where(o => o.Length > 0).ToList();
            int total = indices.Length;
            if (tipo is 4 or 5 && (!int.TryParse(quantidade?.text ?? "2", out total) || total is < 1 or > 6))
                total = 0;
            if (total == 0 || posicao < 0 || string.IsNullOrWhiteSpace(enunciado.text) || certas.Count == 0
                || (tipo != 5 && certas.Count != 1) || certas.Any(string.IsNullOrWhiteSpace)
                || (tipo == 5 && (frase.text.Split(new[] { "__" }, StringSplitOptions.None).Length != certas.Count+1
                    || existentes.Concat(certas).Distinct(StringComparer.OrdinalIgnoreCase).Count()+total > 6)))
            {
                Avisar("Complete o formulario", "Informe o enunciado, a resposta correta e uma quantidade compativel de distratores.");
                return;
            }
            botao.interactable = false;
            VinculosModaisTcc.Texto(label, "Gerando...");
            try
            {
                var dados = new { id_cenario = selecao.cenario, nivel = selecao.nivel, npc = alvo.Etapa.Npc,
                    kind = tipo switch { 1 => "speaking_options", 3 => "multiple_choice", 4 => "word_order", _ => "phrase_completion" },
                    prompt = enunciado.text, template = frase?.text ?? "", correct = certas, avoid = existentes,
                    count = total, position = posicao+1, before = PassosParaIA(roteiro.Take(posicao).TakeLast(5)),
                    after = PassosParaIA(roteiro.Skip(posicao + (row == null ? 0 : 1)).Take(5)) };
                var gerente = ExerciseManager.Instance ?? throw new InvalidOperationException();
                var resposta = await gerente.RequisitarAssistenciaPedagogica("api/admin/exercises/distractors", dados, token);
                if (!Vigente() || !JToken.DeepEquals(estado, Estado())) return;
                if (resposta?["data"]?["distractors"] is not JArray sugestoes || sugestoes.Count != total)
                {
                    Avisar("Sugestoes indisponiveis", TextoSeguroIA((string)resposta?["error"]?["message"] ?? "Tente novamente."));
                    return;
                }
                string[] valores = sugestoes.Values<string>().ToArray();
                string acao = tipo is 4 or 5 ? "Aceitar e adicionar aos campos" : "Aceitar e substituir as opcoes incorretas";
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
                if (Vigente()) Avisar("Sugestoes indisponiveis", "Nao foi possivel gerar distratores. Tente novamente.");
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
