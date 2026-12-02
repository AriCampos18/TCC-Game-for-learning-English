using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Newtonsoft.Json.Linq;

// State for a single isolated format-2 visit. A new visit gets a new instance.
internal sealed class AvaliacaoRoteiroDinamico
{
    internal enum Resultado { Pendente, Correto, Incorreto, Pulado }

    private const int LimiteTentativas = 3;
    private sealed class Estado
    {
        internal int Tentativas, Erros, TentativasRevisao;
        internal Resultado Resultado;
        internal bool RevisaoEncerrada, Recuperado;
        internal string Contexto;
    }

    private readonly RoteiroDinamico roteiro;
    private readonly Dictionary<string, Estado> estados;
    private readonly HashSet<Guid> tentativasRegistradas = new();
    private readonly List<string> ordemRevisao = new();

    internal AvaliacaoRoteiroDinamico(RoteiroDinamico roteiro)
    {
        this.roteiro = roteiro;
        estados = roteiro.PlanoAvaliavel.ToDictionary(id => id, _ => new Estado(), StringComparer.Ordinal);
    }

    internal static AvaliacaoRoteiroDinamico RestaurarEmTeste(RoteiroDinamico roteiro, JObject recuperado)
    {
        if (recuperado?["snapshot"] is not JObject snapshot || recuperado["attempts"] is not JArray tentativas
            || snapshot["results"] is not JObject resultados || snapshot["review"] is not JArray fila
            || snapshot["review_done"] is not JArray revisados || snapshot["recovered"] is not JArray recuperados)
            throw new InvalidDataException("O checkpoint dinamico esta incompleto.");

        var avaliacao = new AvaliacaoRoteiroDinamico(roteiro);
        bool AssociacaoCompleta(string id, string fase)
        {
            return roteiro.ObterExercicio(id).Modelo is ExercicioAssociacao associacao
                && snapshot["matched_pairs"]?[fase + ":" + id] is JObject pares
                && pares.Count == associacao.associacaoCorreta.Count
                && associacao.associacaoCorreta.All(par => (string)pares[par.palavraPortugues] == par.palavraIngles);
        }

        foreach (var id in roteiro.PlanoAvaliavel)
        {
            foreach (var t in tentativas.Where(t => (string)t["step_id"] == id && (string)t["phase"] == "normal")
                         .OrderBy(t => (int)t["attempt_number"]))
            {
                if (!avaliacao.RegistrarTentativa(id, (Guid)t["attempt_id"], (bool)t["correct"],
                        (string)(snapshot["review_context"] as JObject)?[id]))
                    throw new InvalidDataException("Tentativa normal incompativel com o roteiro.");
            }
            if ((string)resultados[id] == "skipped" && !avaliacao.PularSpeaking(id))
                throw new InvalidDataException("Exercicio pulado incompativel com o roteiro.");
            if ((string)resultados[id] == "correct" && AssociacaoCompleta(id, "normal"))
                avaliacao.RegistrarResultadoApresentado(id, true, false, null);
        }
        foreach (var id in fila.Values<string>())
        {
            foreach (var t in tentativas.Where(t => (string)t["step_id"] == id && (string)t["phase"] == "review")
                         .OrderBy(t => (int)t["attempt_number"]))
            {
                if (!avaliacao.RegistrarTentativaRevisao(id, (Guid)t["attempt_id"], (bool)t["correct"]))
                    throw new InvalidDataException("Tentativa de revisao incompativel com o roteiro.");
            }
            if (recuperados.Values<string>().Contains(id) && AssociacaoCompleta(id, "review"))
                avaliacao.RegistrarResultadoApresentado(id, true, true, null);
        }

        string Salvo(Resultado resultado) => resultado switch
        {
            Resultado.Correto => "correct", Resultado.Incorreto => "failed", Resultado.Pulado => "skipped", _ => null
        };
        if ((int?)snapshot["planned"] != avaliacao.Planejados
            || (int?)snapshot["correct"] != avaliacao.Corretos + avaliacao.Recuperados
            || resultados.Count != avaliacao.Respondidos + avaliacao.Pulados
            || avaliacao.estados.Any(pair => (string)resultados[pair.Key] != Salvo(pair.Value.Resultado))
            || !fila.Values<string>().SequenceEqual(avaliacao.ordemRevisao)
            || !revisados.Values<string>().SequenceEqual(avaliacao.ordemRevisao.Where(id => avaliacao.estados[id].RevisaoEncerrada))
            || !recuperados.Values<string>().SequenceEqual(avaliacao.ordemRevisao.Where(id => avaliacao.estados[id].Recuperado))
            || tentativas.Count != avaliacao.tentativasRegistradas.Count)
            throw new InvalidDataException("Os resultados recuperados divergem das tentativas.");
        return avaliacao;
    }

    internal int Planejados => estados.Count;
    internal int Respondidos => Corretos + Incorretos;
    internal int Corretos => estados.Values.Count(e => e.Resultado == Resultado.Correto);
    internal int Incorretos => estados.Values.Count(e => e.Resultado == Resultado.Incorreto);
    internal int Pulados => estados.Values.Count(e => e.Resultado == Resultado.Pulado);
    internal int Recuperados => estados.Values.Count(e => e.Recuperado);
    internal bool TodosEncerrados => estados.Values.All(e => e.Resultado != Resultado.Pendente);
    internal bool RevisaoConcluida => ordemRevisao.All(id => estados[id].RevisaoEncerrada);

    internal (Resultado Resultado, int Tentativas, int Erros, int TentativasRevisao, bool Recuperado) ObterResultado(string id)
    {
        var estado = estados[id];
        return (estado.Resultado, estado.Tentativas, estado.Erros, estado.TentativasRevisao, estado.Recuperado);
    }

    internal bool RegistrarTentativa(string id, Guid tentativa, bool correto, string contexto = null)
    {
        if (!estados.TryGetValue(id, out var estado) || estado.Resultado != Resultado.Pendente
            || tentativa == Guid.Empty || !tentativasRegistradas.Add(tentativa))
            return false;

        estado.Tentativas++;
        if (correto)
            estado.Resultado = Resultado.Correto;
        else if (++estado.Erros == LimiteTentativas)
        {
            estado.Resultado = Resultado.Incorreto;
            estado.Contexto = contexto;
            ordemRevisao.Add(id);
        }
        return true;
    }

    internal bool PularSpeaking(string id)
    {
        if (!estados.TryGetValue(id, out var estado) || estado.Resultado != Resultado.Pendente
            || roteiro.ObterExercicio(id).Tipo != TipoExercicio.Speaking)
            return false;
        estado.Resultado = Resultado.Pulado;
        return true;
    }

    internal IEnumerable<(string StepId, TipoExercicio Tipo, ExercicioBase Modelo, string Contexto)> FilaRevisao()
    {
        foreach (var id in ordemRevisao)
        {
            if (estados[id].RevisaoEncerrada) continue;
            var ex = roteiro.ObterExercicio(id);
            yield return (id, ex.Tipo, ex.Modelo, estados[id].Contexto);
        }
    }

    internal bool RegistrarTentativaRevisao(string id, Guid tentativa, bool correto)
    {
        if (!TodosEncerrados || !estados.TryGetValue(id, out var estado) || estado.Resultado != Resultado.Incorreto
            || estado.RevisaoEncerrada || tentativa == Guid.Empty || !tentativasRegistradas.Add(tentativa))
            return false;
        estado.TentativasRevisao++;
        estado.Recuperado = correto;
        estado.RevisaoEncerrada = correto || estado.TentativasRevisao == LimiteTentativas;
        return true;
    }

    // Existing modals report the definitive result, not each intermediate answer.
    internal bool RegistrarResultadoApresentado(string id, bool? correto, bool revisao, string contexto)
    {
        if (!correto.HasValue) return !revisao && PularSpeaking(id);
        if (!estados.TryGetValue(id, out var estado)) return false;
        if (revisao)
        {
            if (!TodosEncerrados || estado.Resultado != Resultado.Incorreto || estado.RevisaoEncerrada)
                return false;
            estado.RevisaoEncerrada = true;
            estado.Recuperado = correto.Value;
            return true;
        }
        if (estado.Resultado != Resultado.Pendente) return false;
        estado.Resultado = correto.Value ? Resultado.Correto : Resultado.Incorreto;
        if (!correto.Value)
        {
            estado.Contexto = contexto;
            ordemRevisao.Add(id);
        }
        return true;
    }

    internal float PercentualVisita => GerenciadorProgressao.Fracao(Corretos + Recuperados, Planejados) * 100f;

    internal float Aproveitamento(string nivel, bool extra, float somaFracoesAnteriores) =>
        GerenciadorProgressao.CalcularAproveitamento(GerenciadorProgressao.QuantidadeInicial(nivel), extra,
            somaFracoesAnteriores, GerenciadorProgressao.Fracao(Corretos + Recuperados, Planejados));

    internal GerenciadorProgressao.DecisaoDesempenho Decisao(string nivel, bool extra, int visitasAnteriores,
        float somaFracoesAnteriores)
    {
        if (!TodosEncerrados || !RevisaoConcluida || Respondidos == 0
            || (!extra && visitasAnteriores + 1 < GerenciadorProgressao.QuantidadeInicial(nivel)))
            return GerenciadorProgressao.DecisaoDesempenho.Nenhuma;
        return GerenciadorProgressao.DecidirDesempenho(nivel, extra, Aproveitamento(nivel, extra, somaFracoesAnteriores));
    }
}
