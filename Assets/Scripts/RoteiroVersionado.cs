using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

internal sealed class RoteiroVersionado
{
    internal long Id { get; }
    internal string Digest { get; }
    internal JArray Missoes { get; }
    private readonly JObject[] etapas;
    private readonly Dictionary<(string Npc, string Ponto, int Ordem), ExerciseApiDTO> exercicios = new();
    internal IEnumerable<(string Npc, string Ponto, int Ordem)> Plano => exercicios.Keys;

    internal RoteiroVersionado(JObject resposta, string cenario, string nivel, long? esperado = null,
        string digestEsperado = null)
    {
        Id = (long?)resposta?["version_id"] ?? 0;
        Digest = (string)resposta?["digest"];
        var m = resposta?["manifest"] as JObject;
        if (Id <= 0 || (esperado.HasValue && Id != esperado) || Digest == null
            || !System.Text.RegularExpressions.Regex.IsMatch(Digest, @"\A[0-9a-f]{64}\z")
            || (digestEsperado != null && Digest != digestEsperado)
            || (int?)m?["execution_format"] != 1 || (int?)m["scenario_id"] != SessaoCenario.Id(cenario)
            || (string)m["level"] != nivel || m["steps"] is not JArray passos || m["missions"] is not JArray missoes)
            throw new InvalidDataException("Manifesto executavel invalido ou fora da visita.");
        Missoes = (JArray)missoes.DeepClone();
        // Each adapter explicitly declares the handlers it can execute.
        var handlers = (cenario, nivel) switch
        {
            ("Visitor Center", "A1") => new[] { "action.conversation.finished", "visitor.city_park",
                "visitor.arrival_association", "visitor.review" },
            _ => throw new InvalidDataException("Recorte sem adaptador executavel.")
        };
        if (m["handlers"] is not JArray declarados || !declarados.Values<string>().SequenceEqual(handlers))
            throw new InvalidDataException("Manifesto tem handlers ausentes ou incompatíveis.");

        etapas = passos.Cast<JObject>().ToArray();
        if (etapas.Any(e => !System.Text.RegularExpressions.Regex.IsMatch((string)e["id"] ?? "", @"\A[A-Za-z0-9][A-Za-z0-9_.:-]{0,127}\z")
            || SessaoCenario.CenarioDoNpc((string)e["npc"]) != cenario)
            || etapas.Select(e => (string)e["id"]).Distinct().Count() != etapas.Length)
            throw new InvalidDataException("Etapas com identidade ou ator invalido.");
        foreach (var etapa in etapas.Where(e => (string)e["kind"] == "exercise"))
        {
            string ponto = (string)etapa["point"];
            int ordem = (int?)etapa["order"] ?? 0;
            var dto = etapa["exercise"]?.ToObject<ExerciseApiDTO>();
            if (dto == null || dto.id <= 0 || dto.idCenario != SessaoCenario.Id(cenario) || dto.nivel != nivel
                || dto.pointKey != ponto || dto.ordem != ordem || ordem <= 0
                || !exercicios.TryAdd(((string)etapa["npc"], ponto, ordem), dto))
                throw new InvalidDataException("Exercicio invalido no manifesto executavel.");
            dto.ConvertToExecutable(out _);
        }
        if (exercicios.Count != 5)
            throw new InvalidDataException("Plano avaliavel do piloto incompleto.");
        var linha = LinhaDoTempoExercicios.Criar(cenario, nivel);
        var referencias = linha.Etapas.Where(e => e.Tipo is TipoEtapaRoteiro.Fala or TipoEtapaRoteiro.Exercicio
            || (e.Tipo == TipoEtapaRoteiro.Marco && e.Chave != null && !e.Chave.EndsWith(".annotation", StringComparison.Ordinal)))
            .ToArray();
        if (linha.Incompleta || referencias.Length != etapas.Length)
            throw new InvalidDataException("Nao ha paridade entre o manifesto e os handlers do recorte.");
        for (int i = 0; i < referencias.Length; ++i)
        {
            var original = referencias[i];
            var passo = etapas[i];
            string tipo = original.Tipo == TipoEtapaRoteiro.Fala ? "line"
                : original.Tipo == TipoEtapaRoteiro.Exercicio ? "exercise" : "action";
            if (original.Chave != (string)passo["source_key"] || original.Npc != (string)passo["npc"]
                || tipo != (string)passo["kind"] || (tipo == "line" && string.IsNullOrWhiteSpace((string)passo["text"])))
                throw new InvalidDataException("Ordem ou vinculo protegido divergente no manifesto.");
            if (original.Tipo != TipoEtapaRoteiro.Exercicio) continue;
            if ((string)passo["kind"] != "exercise" || (string)passo["point"] != original.Ponto
                || (int?)passo["order"] != original.Ordem)
                throw new InvalidDataException("Identidade de exercicio divergente.");
            exercicios[(original.Npc, original.Ponto, original.Ordem)].ConvertToExecutable(out var exercicio);
            if (original.ModeloEsperado != exercicio.GetType() ||
                (original.SpeakingLivre.HasValue && (exercicio as ExercicioSpeaking)?.modoLivre != original.SpeakingLivre))
                throw new InvalidDataException("Tipo de exercicio incompativel com o roteiro.");
        }

    }

    internal JObject[] EtapasDoNpc(string npc) =>
        etapas.Where(e => (string)e["npc"] == npc).ToArray();

    internal ExerciseLoadResult Catalogo(string npc, string ponto)
    {
        var itens = new Dictionary<string, List<ExerciseCatalogItem>>();
        foreach (var entry in exercicios.Where(e => e.Key.Npc == npc && (ponto == null || e.Key.Ponto == ponto))
                     .OrderBy(e => e.Key.Ordem))
        {
            var tipo = entry.Value.ConvertToExecutable(out var ex);
            if (!itens.TryGetValue(entry.Key.Ponto, out var lista))
                itens.Add(entry.Key.Ponto, lista = new List<ExerciseCatalogItem>());
            lista.Add(new ExerciseCatalogItem(tipo, ex));
        }
        return ExerciseLoadResult.Loaded(itens);
    }
}
