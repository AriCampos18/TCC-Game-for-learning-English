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
    private static readonly Dictionary<string, (string Id, string Tipo, string Texto, string Ponto, int Ordem)[]> PerfisVisitor =
        new(StringComparer.Ordinal)
        {
            ["A1-A2"] = new (string, string, string, string, int)[]
            {
                ("line.4BEC1B2E8906046AEACC4D3F3087965906840DA7A8850D63BA94B765553E7119.1", "line", "{{greeting}}. How can I help you?", null, 0),
                ("line.04FB2BC840ECE5B9BB83B483239E5DCF7C4AC1DBFEBECD58ADF4EB3177842448.1", "line", "Turn right and walk straight ahead. At the end of the block, turn left. Then turn right again. The park is next to the hotel.", null, 0),
                ("exercise.visitor_center_npc.walking_time.1", "exercise", null, "walking_time", 1),
                ("line.A6366B7083C1F60CF883761082F3359F997AFF9F315C705D7F31694735345949.1", "line", "It takes about ten minutes to get there on foot.", null, 0),
                ("action.exercise.walking_time.1.event", "action", null, null, 0),
                ("action.conversation.finished", "action", null, null, 0),
                ("visitor.park.release", "action", null, null, 0),
                ("visitor.park.arrive", "action", null, null, 0),
                ("visitor.park.dwell", "action", null, null, 0),
                ("visitor.arrival_association", "exercise", null, "arrival_vocabulary", 1),
                ("visitor.review", "action", null, null, 0),
            },
            ["A2"] = new (string, string, string, string, int)[]
            {
                ("line.4BEC1B2E8906046AEACC4D3F3087965906840DA7A8850D63BA94B765553E7119.1", "line", "{{greeting}}. How can I help you?", null, 0),
                ("exercise.visitor_center_npc.destination_choice.1", "exercise", null, "destination_choice", 1),
                ("action.exercise.destination_choice.1.event", "action", null, null, 0),
                ("exercise.visitor_center_npc.directions_request.1", "exercise", null, "directions_request", 1),
                ("line.C95CBF1BB237824FB9E9850BB5325736DD037DB417FEF307BBBB14FD9F3A9271.1", "line", "Turn right and go straight. Then, turn right. At the end of the block, turn left", null, 0),
                ("exercise.visitor_center_npc.walking_time.1", "exercise", null, "walking_time", 1),
                ("line.6574BCE1AF2688A2F51FBEB03F98C514C5DDFC3BF155259B20DE5E0981F42B76.1", "line", "No, it isn't far. It's about a ten-minute walk.", null, 0),
                ("exercise.visitor_center_npc.walking_time.2", "exercise", null, "walking_time", 2),
                ("action.exercise.walking_time.2.event", "action", null, null, 0),
                ("action.conversation.finished", "action", null, null, 0),
                ("visitor.park.release", "action", null, null, 0),
                ("visitor.park.arrive", "action", null, null, 0),
                ("visitor.park.dwell", "action", null, null, 0),
                ("visitor.arrival_association", "exercise", null, "arrival_vocabulary", 1),
                ("visitor.review", "action", null, null, 0),
            },
            ["A2-B1"] = new (string, string, string, string, int)[]
            {
                ("line.F8AFB91DC6DCDC9A29127D41F74542468AA43F4C976E6EEF4A6E337F48EC1D45.1", "line", "{{greeting}}. Welcome to the visitor center. How can I assist you today?", null, 0),
                ("exercise.visitor_center_npc.first_visit.1", "exercise", null, "first_visit", 1),
                ("action.exercise.first_visit.1.event", "action", null, null, 0),
                ("exercise.visitor_center_npc.directions_request.1", "exercise", null, "directions_request", 1),
                ("line.3D9F64A840A4B0C872730D89A536C32BD36AF90F04350B5DF3E3D2D9D47FADC0.1", "line", "To get there, take the first turn on your right and continue straight ahead. At the end of the block, turn left. Then, take another right. The park is next to the hotel.", null, 0),
                ("exercise.visitor_center_npc.directions_confirmation.1", "exercise", null, "directions_confirmation", 1),
                ("line.3D9F64A840A4B0C872730D89A536C32BD36AF90F04350B5DF3E3D2D9D47FADC0.2", "line", "To get there, take the first turn on your right and continue straight ahead. At the end of the block, turn left. Then, take another right. The park is next to the hotel.", null, 0),
                ("exercise.visitor_center_npc.directions_confirmation.2", "exercise", null, "directions_confirmation", 2),
                ("exercise.visitor_center_npc.transportation.1", "exercise", null, "transportation", 1),
                ("line.0671F0A9A6D3396932CF66680730F55B419CA9ABAAF13126C8B28315BB7546AD.1", "line", "The walk should take approximately ten minutes. If you prefer not to walk, you can take bus 42, which stops in front of the park.", null, 0),
                ("line.111D0C3915A87FEC805859BD2E1B779F8C977F1906C9A2478EF56723F6566010.1", "line", "I'd recommend visiting in the morning, as the park tends to get crowded in the afternoon.", null, 0),
                ("action.exercise.transportation.1.event", "action", null, null, 0),
                ("action.conversation.finished", "action", null, null, 0),
                ("visitor.park.release", "action", null, null, 0),
                ("visitor.park.arrive", "action", null, null, 0),
                ("visitor.park.dwell", "action", null, null, 0),
                ("visitor.arrival_association", "exercise", null, "arrival_vocabulary", 1),
                ("visitor.review", "action", null, null, 0),
            },
            ["B1"] = new (string, string, string, string, int)[]
            {
                ("line.A44A0CD0E142A8BDD8BAF38A9A5EC7043FC5AA4D6C408460DAB3DE0A174E436E.1", "line", "{{greeting}}. Welcome to the tourist information center. How can I help you today?", null, 0),
                ("exercise.visitor_center_npc.directions_request.1", "exercise", null, "directions_request", 1),
                ("line.8999855C88622183921B3E7191E5894001B3572AEFF2E172D0FF2F993AED0475.1", "line", "Take the first turn on your right and continue straight ahead. When you reach the end of the block, turn left. Then, take a right turn. It's next to the hotel.", null, 0),
                ("exercise.visitor_center_npc.directions_confirmation.1", "exercise", null, "directions_confirmation", 1),
                ("line.8999855C88622183921B3E7191E5894001B3572AEFF2E172D0FF2F993AED0475.2", "line", "Take the first turn on your right and continue straight ahead. When you reach the end of the block, turn left. Then, take a right turn. It's next to the hotel.", null, 0),
                ("line.115ED1C363EB6866488C729CCD6594A0C93EC136D9E9D4064C1EB82BFC8A7CAF.1", "line", "If you don't feel like walking, you can also take bus 42. It stops right in front of the park.", null, 0),
                ("line.4B5578731E5E90C7990615D4B1F2EB14526077E5E3346107780DF5AFF5F7CA51.1", "line", "I'd go early, though, because it gets crowded in the afternoon.", null, 0),
                ("action.line.first_visit.event", "action", null, null, 0),
                ("action.conversation.finished", "action", null, null, 0),
                ("visitor.park.release", "action", null, null, 0),
                ("visitor.park.arrive", "action", null, null, 0),
                ("visitor.park.dwell", "action", null, null, 0),
                ("visitor.arrival_association", "exercise", null, "arrival_vocabulary", 1),
                ("visitor.review", "action", null, null, 0),
            },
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
        string nivel = Texto(manifesto?["level"]);
        var perfil = nivel == "A1"
            ? EtapasProtegidas.Select(id => (Id: id,
                Tipo: id == Direcoes ? "line" : id == AssociacaoChegada ? "exercise" : "action",
                Texto: id == Direcoes ? TextoDirecoes : null, Ponto: (string)null, Ordem: 0)).ToArray()
            : PerfisVisitor.GetValueOrDefault(nivel);
        if (perfil == null || manifesto == null || (!Campos(manifesto, "execution_format", "scenario_id", "level", "steps")
            && !(Campos(manifesto, "execution_format", "scenario_id", "level", "steps", "missions")
                && manifesto["missions"] is JArray missoes && missoes.Count == MissoesVisitorCenter.ChavesEsperadas(nivel).Count))
            || !Inteiro(manifesto["execution_format"], 2) || !Inteiro(manifesto["scenario_id"], 6)
            || (nivel != "A1" && manifesto["missions"] is not JArray) || manifesto["steps"] is not JArray passos
            || passos.Count < perfil.Length || passos.Count > 512)
            throw new InvalidDataException("Manifesto de teste fora do perfil do formato 2.");

        var etapas = new List<Etapa>(passos.Count);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var protegidas = perfil.ToDictionary(p => p.Id, StringComparer.Ordinal);
        var missoesEsperadas = MissoesVisitorCenter.Criar(nivel)?.Definicoes;
        if (nivel != "A1")
        {
            var definicoes = new CatalogoMissoes(manifesto["missions"].ToObject<List<CatalogoMissoes.Definicao>>(),
                nivel, MissoesVisitorCenter.Cenario).Definicoes;
            if (!definicoes.Select(IdentidadeMissao).SequenceEqual(missoesEsperadas.Select(IdentidadeMissao)))
                throw new InvalidDataException("As regras da miss?o divergem do perfil do n?vel.");
        }
        int fimAtendimento = Array.FindIndex(perfil, p => p.Id == EncerrarAtendimento);
        int protecao = 0;
        foreach (var passo in passos)
        {
            if (passo is not JObject etapa)
                throw new InvalidDataException("Etapa invalida.");

            string id = Texto(etapa["step_id"]);
            string tipo = Texto(etapa["kind"]);
            if (!Chave.IsMatch(id) || !ids.Add(id) || Texto(etapa["npc"]) != NpcVisitor)
                throw new InvalidDataException($"Identidade duplicada ou ator invalido: {id}.");

            bool protegida = protegidas.TryGetValue(id, out var regra);
            if (protegida)
            {
                if (protecao >= perfil.Length || id != perfil[protecao].Id || tipo != regra.Tipo)
                    throw new InvalidDataException($"Ordem ou tipo de etapa protegida invalido: {id}.");
                protecao++;
            }
            else if (protecao > fimAtendimento || tipo is not ("line" or "exercise"))
                throw new InvalidDataException($"Etapa pedagogica fora do atendimento: {id}.");

            switch (tipo)
            {
                case "line":
                    string fala = Texto(etapa["text"]);
                    if (!Campos(etapa, "step_id", "kind", "npc", "text")
                        || string.IsNullOrWhiteSpace(fala) || (regra.Texto != null && fala != regra.Texto))
                        throw new InvalidDataException($"Fala invalida: {id}.");
                    etapas.Add(new Etapa(id, tipo, fala, null));
                    break;
                case "exercise":
                    if (!Campos(etapa, "step_id", "kind", "npc", "exercise") || etapa["exercise"] is not JObject dados)
                        throw new InvalidDataException($"Exercicio ausente: {id}.");
                    bool excecao45 = id == "test.a1.thank_guide" && digestExistente ==
                        "c79764098766c9c4e030cccd59ca466c370192117212f27be175a5dc21090fd6";
                    if (regra.Ponto != null && (Texto(dados["point_key"]) != regra.Ponto || !Inteiro(dados["ordem"], regra.Ordem)))
                        throw new InvalidDataException($"Ponto obrigat?rio inv?lido: {id}.");
                    var dto = ValidarExercicio(dados, id == AssociacaoChegada, excecao45, nivel);
                    etapas.Add(new Etapa(id, tipo, null, dto));
                    break;
                case "action":
                    if (!Campos(etapa, "step_id", "kind", "npc"))
                        throw new InvalidDataException($"Acao protegida com argumentos inesperados: {id}.");
                    etapas.Add(new Etapa(id, tipo, null, null));
                    break;
            }
        }
        if (protecao != perfil.Length)
            throw new InvalidDataException("Faltam etapas protegidas no roteiro.");
        return new RoteiroDinamico(etapas.ToArray());
    }

    private static string IdentidadeMissao(CatalogoMissoes.Definicao missao) =>
        new JArray(missao.mission_key, JToken.FromObject(missao.inicio), JToken.FromObject(missao.conclusao))
            .ToString(Formatting.None);

    private static ExerciseApiDTO ValidarExercicio(JObject dados, bool chegada, bool excecao45, string nivel)
    {
        string ponto = Texto(dados["point_key"]);
        string tipo = Texto((dados["tipo"] as JObject)?["nome"]);
        if ((dados.ContainsKey("id") && !Positivo(dados["id"])) || !Positivo(dados["ordem"]) || !Chave.IsMatch(ponto)
            || !Inteiro(dados["id_cenario"], 6) || Texto(dados["nivel"]) != nivel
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
