using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

internal sealed class RoteiroDinamico
{
    private const string NpcVisitor = "visitor_center_npc";
    private const string Direcoes = "visitor.directions";
    private const string EncerrarAtendimento = "action.conversation.finished";
    private const string AssociacaoChegada = "visitor.arrival_association";
    private const string TextoDirecoes = "Turn right. Go straight. Turn left. At the end of the block, turn right.";
    private static readonly string[] EtapasProtegidas =
    {
        Direcoes, EncerrarAtendimento, "visitor.park.release", "visitor.park.arrive",
        "visitor.park.dwell", AssociacaoChegada, "visitor.review"
    };
    private static readonly HashSet<string> TiposExercicio = new(StringComparer.Ordinal)
    {
        "Speaking", "Writing", "Alternatives", "PhraseCompletion", "CreateSentences", "Association"
    };
    private static readonly Regex Chave = new(@"\A[A-Za-z0-9][A-Za-z0-9_.:-]{0,127}\z");

    private sealed class Etapa
    {
        internal readonly string Id, Tipo, Texto;
        internal readonly ExerciseApiDTO Exercicio;

        internal Etapa(string id, string tipo, string texto, ExerciseApiDTO exercicio)
        {
            Id = id;
            Tipo = tipo;
            Texto = texto;
            Exercicio = exercicio;
        }
    }

    private readonly Etapa[] etapas;

    private readonly Dictionary<string, ExerciseApiDTO> exercicios;

    private RoteiroDinamico(Etapa[] etapas)
    {
        this.etapas = etapas;
        exercicios = etapas.Where(e => e.Exercicio != null).ToDictionary(e => e.Id, e => e.Exercicio, StringComparer.Ordinal);
    }

    internal IEnumerable<string> PlanoAvaliavel => etapas.Where(e => e.Exercicio != null).Select(e => e.Id);

    internal (TipoExercicio Tipo, ExercicioBase Modelo) ObterExercicio(string stepId)
    {
        if (!exercicios.TryGetValue(stepId, out var dto))
            throw new ArgumentException("Etapa avaliavel fora do manifesto fixado.", nameof(stepId));
        var tipo = dto.ConvertToExecutable(out var modelo);
        return (tipo, modelo);
    }

    internal AvaliacaoRoteiroDinamico CriarAvaliacaoEmTeste() => new(this);

    internal static RoteiroDinamico ParaTesteVisitorA1(JObject manifesto, string digestExistente = null)
    {
        if (manifesto == null || (!Campos(manifesto, "execution_format", "scenario_id", "level", "steps")
            && !(Campos(manifesto, "execution_format", "scenario_id", "level", "steps", "missions")
                && manifesto["missions"] is JArray missoes && missoes.Count == 3))
            || !Inteiro(manifesto["execution_format"], 2) || !Inteiro(manifesto["scenario_id"], 6)
            || Texto(manifesto["level"]) != "A1" || manifesto["steps"] is not JArray passos
            || passos.Count < EtapasProtegidas.Length || passos.Count > 512)
            throw new InvalidDataException("Manifesto de teste fora do formato 2 do Visitor Center A1.");

        var etapas = new List<Etapa>(passos.Count);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        int protecao = 0;
        foreach (var passo in passos)
        {
            if (passo is not JObject etapa)
                throw new InvalidDataException("Etapa invalida.");

            string id = Texto(etapa["step_id"]);
            string tipo = Texto(etapa["kind"]);
            if (!Chave.IsMatch(id) || !ids.Add(id) || Texto(etapa["npc"]) != NpcVisitor)
                throw new InvalidDataException($"Identidade duplicada ou ator invalido: {id}.");

            bool protegida = Array.IndexOf(EtapasProtegidas, id) >= 0;
            if (protegida)
            {
                string esperado = id == Direcoes ? "line" : id == AssociacaoChegada ? "exercise" : "action";
                if (protecao >= EtapasProtegidas.Length || id != EtapasProtegidas[protecao] || tipo != esperado)
                    throw new InvalidDataException($"Ordem ou tipo de etapa protegida invalido: {id}.");
                protecao++;
            }
            else if (protecao >= 2 || tipo is not ("line" or "exercise"))
                throw new InvalidDataException($"Etapa pedagogica fora do atendimento: {id}.");

            switch (tipo)
            {
                case "line":
                    string fala = Texto(etapa["text"]);
                    if (!Campos(etapa, "step_id", "kind", "npc", "text")
                        || string.IsNullOrWhiteSpace(fala) || (id == Direcoes && fala != TextoDirecoes))
                        throw new InvalidDataException($"Fala invalida: {id}.");
                    etapas.Add(new Etapa(id, tipo, fala, null));
                    break;
                case "exercise":
                    if (!Campos(etapa, "step_id", "kind", "npc", "exercise") || etapa["exercise"] is not JObject dados)
                        throw new InvalidDataException($"Exercicio ausente: {id}.");
                    bool excecao45 = id == "test.a1.thank_guide" && digestExistente ==
                        "c79764098766c9c4e030cccd59ca466c370192117212f27be175a5dc21090fd6";
                    var dto = ValidarExercicio(dados, id == AssociacaoChegada, excecao45);
                    etapas.Add(new Etapa(id, tipo, null, dto));
                    break;
                case "action":
                    if (!Campos(etapa, "step_id", "kind", "npc"))
                        throw new InvalidDataException($"Acao protegida com argumentos inesperados: {id}.");
                    etapas.Add(new Etapa(id, tipo, null, null));
                    break;
            }
        }
        if (protecao != EtapasProtegidas.Length)
            throw new InvalidDataException("Faltam etapas protegidas no roteiro.");
        return new RoteiroDinamico(etapas.ToArray());
    }

    private static ExerciseApiDTO ValidarExercicio(JObject dados, bool chegada, bool excecao45)
    {
        string ponto = Texto(dados["point_key"]);
        string tipo = Texto((dados["tipo"] as JObject)?["nome"]);
        if ((dados.ContainsKey("id") && !Positivo(dados["id"])) || !Positivo(dados["ordem"]) || !Chave.IsMatch(ponto)
            || !Inteiro(dados["id_cenario"], 6) || Texto(dados["nivel"]) != "A1"
            || string.IsNullOrWhiteSpace(Texto(dados["enunciado"])) || !TiposExercicio.Contains(tipo)
            || (chegada ? ponto != "arrival_vocabulary" || !Inteiro(dados["ordem"], 1) || tipo != "Association"
                : ponto == "arrival_vocabulary"))
            throw new InvalidDataException("Identidade, tipo ou enunciado de exercicio invalido.");

        if (tipo == "Association" && (dados["association_pairs"] is not JArray pares || pares.Count == 0
            || pares.Any(p => p is not JObject par || string.IsNullOrWhiteSpace(Texto(par["portugues"]))
                || string.IsNullOrWhiteSpace(Texto(par["ingles"])))))
            throw new InvalidDataException("Associacao sem pares validos.");
        if (tipo == "Alternatives" && (dados["alternatives"] is not JArray alternativas
            || alternativas.Count != (excecao45 ? 3 : 4)
            || alternativas.Any(a => a is not JObject || a["correta"]?.Type != JTokenType.Boolean
                || string.IsNullOrWhiteSpace(Texto(a["description"])))
            || alternativas.Count(a => (bool)a["correta"]) != 1))
            throw new InvalidDataException("Informe quatro alternativas e uma unica resposta correta.");

        try
        {
            var dto = dados.ToObject<ExerciseApiDTO>();
            dto.ConvertToExecutable(out _);
            return dto;
        }
        catch (Exception erro) when (erro is JsonException or InvalidOperationException or ArgumentException
            or NullReferenceException or OverflowException)
        {
            throw new InvalidDataException("Exercicio nao pode ser convertido pelo apresentador existente.", erro);
        }
    }

    private static bool Campos(JObject objeto, params string[] nomes) =>
        objeto.Count == nomes.Length && nomes.All(objeto.ContainsKey);

    private static string Texto(JToken token) => token?.Type == JTokenType.String ? (string)token : "";

    private static bool Inteiro(JToken token, int valor) =>
        token?.Type == JTokenType.Integer && token.ToString(Formatting.None) == valor.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static bool Positivo(JToken token) => token?.Type == JTokenType.Integer
        && int.TryParse(token.ToString(Formatting.None), out int valor) && valor > 0;

    // This executor has no gameplay entry point until scoring, review and checkpoints support this format.
    internal async Task ExecutarEmTeste(Func<string, string, Task> falar,
        Func<string, TipoExercicio, ExercicioBase, Task> exercicio,
        IReadOnlyDictionary<string, Func<Task>> acoes, CancellationToken cancelamento = default,
        string cursor = null, Func<string, Task> depoisDaEtapa = null)
    {
        if (falar == null || exercicio == null || acoes == null
            || etapas.Where(e => e.Tipo == "action").Any(e => !acoes.TryGetValue(e.Id, out var acao) || acao == null))
            throw new InvalidOperationException("Apresentadores ou handlers protegidos ausentes.");

        if (cursor != null && !etapas.Any(etapa => etapa.Id == cursor))
            throw new InvalidDataException("O cursor nao pertence ao manifesto fixado.");
        bool iniciar = cursor == null;
        foreach (var etapa in etapas)
        {
            iniciar |= etapa.Id == cursor;
            if (!iniciar) continue;
            cancelamento.ThrowIfCancellationRequested();
            switch (etapa.Tipo)
            {
                case "line":
                    await falar(etapa.Id, etapa.Texto);
                    break;
                case "exercise":
                    var item = ObterExercicio(etapa.Id);
                    await exercicio(etapa.Id, item.Tipo, item.Modelo);
                    break;
                case "action":
                    await acoes[etapa.Id]();
                    break;
            }
            cancelamento.ThrowIfCancellationRequested();
            if (depoisDaEtapa != null) await depoisDaEtapa(etapa.Id);
        }
    }
}
