using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

internal interface IRoteiroNpcCheckpoint
{
    Task<Func<Task>> PrepararRetomada(JObject visita, int versao, System.Threading.CancellationToken token);
}

internal sealed partial class RoteiroNpcCheckpoint
{
    internal const string Passo = "npc.script";
    private const string Fim = "action.route.finished";
    internal static bool CursorFinal(JObject estado) => (string)estado["safe_steps"]?.ElementAtOrDefault(1) == Fim;
    private readonly System.Collections.Generic.List<Etapa> etapas = new();
    private readonly InteracaoNPC npc;
    private readonly string npcDescricao;

    internal RoteiroNpcCheckpoint(string npcDescricao) => this.npcDescricao = npcDescricao;
    private readonly int visita;
    private readonly Func<string[]> situacao;
    private int indiceEmExecucao = -1;
    internal int QuantidadeEtapas => etapas.Count;
    internal Action<int> PrepararEtapa { private get; set; }
    internal Func<int, Task> AntesDaEtapa { private get; set; }
    private sealed class Etapa
    {
        internal readonly string Chave, Ponto;
        internal string Fala;
        internal string ChaveCheckpoint;
        internal readonly int Ordem;
        internal readonly InteracaoNPC Ator;
        internal ExercicioBase Modelo;
        internal string Anotacao;
        internal Func<Task> Executar;

        internal Etapa(string chave, Func<Task> executar, string fala, string ponto, int ordem, InteracaoNPC ator)
        {
            Chave = chave;
            ChaveCheckpoint = chave;
            Executar = executar;
            Fala = fala;
            Ponto = ponto;
            Ordem = ordem;
            Ator = ator;
        }
    }

    internal RoteiroNpcCheckpoint(InteracaoNPC npc, int visita, Func<string[]> situacao = null)
    {
        this.npc = npc;
        this.visita = visita;
        this.situacao = situacao;
    }

    internal static async Task ExigirCatalogo(InteracaoNPC npc, int versao, System.Threading.CancellationToken token)
    {
        var catalogo = await ExerciseManager.Instance.LoadForNpcAsync(npc.CheckpointNpcKey, SessaoCenario.Atual.Nivel, token);
        token.ThrowIfCancellationRequested();
        npc.ValidarRoteiroCheckpoint(versao);
        if (!catalogo.Success)
            throw new InvalidDataException("O catálogo do NPC está indisponível para retomar o roteiro.");
    }

    internal static string ChaveSaudacao(string texto) => texto switch
    {
        "Good morning!" => "greeting.morning",
        "Good afternoon!" => "greeting.afternoon",
        "Good evening!" => "greeting.evening",
        _ => null
    };

    internal static string SaudacaoSalva(JObject estado)
    {
        var dados = estado["safe_steps"] as JArray;
        return (dados?.Count > 2 ? (string)dados[2] : null) switch
        {
            "greeting.morning" => "Good morning!",
            "greeting.afternoon" => "Good afternoon!",
            "greeting.evening" => "Good evening!",
            _ => throw new InvalidDataException("Saudação do roteiro ausente ou inválida.")
        };
    }

    internal static string Hash(string valor)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(valor))).Replace("-", "");
    }

    internal void Fala(string texto, Func<Task> executar, InteracaoNPC ator = null, string anotacao = null, string textoIdentidade = null)
    {
        ator ??= npc;
        string prefixo = "line." + Hash((ator?.CheckpointNpcKey ?? npcDescricao) + "|" + (textoIdentidade ?? texto)) + ".";
        string chave = prefixo + (etapas.Count(e => e.Chave.StartsWith(prefixo, StringComparison.Ordinal)) + 1);
        string prefixoCheckpoint = "line." + (ator?.CheckpointNpcKey ?? npcDescricao) + ".";
        int indiceFala = etapas.Count(e => e.Fala != null
            && e.ChaveCheckpoint.StartsWith(prefixoCheckpoint, StringComparison.Ordinal)) + 1;
        etapas.Add(new Etapa(chave, executar, texto, null, 0, ator)
        {
            Anotacao = anotacao,
            ChaveCheckpoint = prefixoCheckpoint + indiceFala
        });
    }

    internal void Exercicio(string ponto, int ordem, Func<Task> executar, InteracaoNPC ator = null, ExercicioBase modelo = null)
    {
        ator ??= npc;
        etapas.Add(new Etapa($"exercise.{ator?.CheckpointNpcKey ?? npcDescricao}.{ponto}.{ordem}", executar, null, ponto, ordem, ator) { Modelo = modelo });
    }

    internal void Acao(string chave, Func<Task> executar) =>
        etapas.Add(new Etapa("action." + chave, executar, null, null, 0, npc));

    private long? versaoManifesto;

    internal void VincularVersao(RoteiroVersionado versao, Func<string, Task> falar, params string[] externos)
    {
        versaoManifesto = versao.Id;
        var passos = versao.EtapasDoNpc(npc.CheckpointNpcKey);
        if (passos.Length != etapas.Count + externos.Length)
            throw new InvalidDataException("Topologia do manifesto diverge do adaptador.");
        for (int i = 0; i < etapas.Count; i++)
        {
            var passo = passos[i];
            var etapa = etapas[i];
            string tipo = etapa.Fala != null ? "line" : etapa.Ponto != null ? "exercise" : "action";
            if ((string)passo["source_key"] != etapa.Chave || (string)passo["kind"] != tipo)
                throw new InvalidDataException("Ordem ou handler protegido diverge: " + etapa.Chave);
            etapa.ChaveCheckpoint = (string)passo["id"];
            if (tipo == "line")
            {
                string texto = (string)passo["text"];
                if (string.IsNullOrWhiteSpace(texto))
                    throw new InvalidDataException("Fala ausente no manifesto.");
                etapa.Fala = texto;
                etapa.Executar = () => falar(texto);
            }
        }
        if (!passos.Skip(etapas.Count).Select(p => (string)p["source_key"]).SequenceEqual(externos))
            throw new InvalidDataException("Etapas externas divergem do manifesto.");
    }

    internal string Identidade => AssinaturaLegada;

    private string AssinaturaLegada => "script." + Hash(string.Join("|", etapas.Select(e => e.Chave)));
    private string Assinatura => (versaoManifesto.HasValue ? $"script.version.{versaoManifesto}." : "script.v2.")
        + Hash(string.Join("|", etapas.Select(e => e.ChaveCheckpoint)));

    internal bool CorrespondeAssinatura(JObject estado)
    {
        string assinatura = (string)(estado["safe_steps"] as JArray)?.First;
        return assinatura == Assinatura || (!versaoManifesto.HasValue && assinatura == AssinaturaLegada);
    }

    internal (int Indice, string[] Situacao) ValidarComRoteiroAnterior(JObject estado,
        Func<RoteiroNpcCheckpoint> criarAnterior, params int[] destinos) =>
        ValidarComRoteiroAnterior(estado, criarAnterior, null, destinos);

    internal (int Indice, string[] Situacao) ValidarComRoteiroAnterior(JObject estado,
        Func<RoteiroNpcCheckpoint> criarAnterior, string acaoReposicionada, params int[] destinos)
    {
        if (CorrespondeAssinatura(estado))
            return Validar(estado);

        var anterior = criarAnterior();
        var cursor = anterior.Validar(estado);
        if (destinos.Length != anterior.QuantidadeEtapas + 1)
            throw new InvalidDataException("Mapa de retomada incompleto.");
        int destino = destinos[cursor.Indice];
        if (destino < 0 || destino > QuantidadeEtapas)
            throw new InvalidDataException("Destino de retomada fora do roteiro.");
        // A ação reposicionada tem seu próprio estado persistido e é verificada pelo roteiro que a moveu.
        bool EtapaObrigatoria(Etapa e) => e.Fala == null && e.Chave != acaoReposicionada;
        var etapasConcluidas = anterior.etapas.Take(cursor.Indice).Where(EtapaObrigatoria).Select(e => e.Chave);
        var etapasNoDestino = etapas.Take(destino).Where(EtapaObrigatoria).Select(e => e.Chave);
        if (!etapasConcluidas.SequenceEqual(etapasNoDestino))
            throw new InvalidDataException("O destino de retomada diverge das ações ou dos exercícios concluídos.");
        return (destino, cursor.Situacao);
    }

    internal (int Indice, string[] Situacao) Validar(JObject estado)
    {
        var dados = (estado["safe_steps"] as JArray)?.Values<string>().ToArray();
        bool legado = !versaoManifesto.HasValue && dados?.Length >= 2 && dados[0] == AssinaturaLegada;
        bool shelfA1Historico = dados?.Length == 4 && dados[1] == Fim
            && dados[2] == "route.2" && dados[3] == "stops.2"
            && (string)estado["npc_key"] == "shelf_npc" && (string)estado["level"] == "A1"
            && dados[0] == "script.1DB99ECF96F13AD9450E7969768D937E73C6B6CA4D36839172CF08F3E4E003CF"
            && Assinatura == "script.v2.DE971456E11C7D75BA97D7C73A24AD557142F9AF2307DC51622D9646EE00D429";
        int indice = dados?.Length >= 2 && (dados[0] == Assinatura || legado || shelfA1Historico)
            ? dados[1] == Fim ? etapas.Count
                : etapas.FindIndex(e => (legado ? e.Chave : e.ChaveCheckpoint) == dados[1]) : -1;
        if (indice < 0)
            throw new InvalidDataException("O roteiro salvo não corresponde ao roteiro atual.");

        var etapa = indice == etapas.Count ? new Etapa(Fim, null, null, null, 0, npc) : etapas[indice];
        var proximo = estado["next_exercise"] as JObject;
        bool associacaoRespondida = etapa.Modelo is ExercicioAssociacao
            && CheckpointJogo.AssociacaoRespondidaNoMarco(estado, etapa.Ator.CheckpointNpcKey, etapa.Ponto, etapa.Ordem);
        if ((string)estado["line_key"] != (etapa.Fala == null ? null : legado ? etapa.Chave : etapa.ChaveCheckpoint)
            || (etapa.Ponto == null || associacaoRespondida ? proximo != null
                : proximo == null || (string)proximo["npc_key"] != etapa.Ator.CheckpointNpcKey
                    || (string)proximo["point_key"] != etapa.Ponto || (int?)proximo["ordem"] != etapa.Ordem))
            throw new InvalidDataException("A etapa do roteiro diverge da fala ou exercício salvo.");

        var exercicios = etapas.Where(e => e.Ponto != null)
            .Select(e => (e.Ator.CheckpointNpcKey, e.Ponto, e.Ordem)).ToHashSet();
        var esperados = etapas.Take(indice + (associacaoRespondida ? 1 : 0)).Where(e => e.Ponto != null)
            .Select(e => (e.Ator.CheckpointNpcKey, e.Ponto, e.Ordem)).ToHashSet();
        var concluidos = ((JArray)estado["exercises"])
            .Select(e => ((string)e["key"]["npc_key"], (string)e["key"]["point_key"], (int)e["key"]["ordem"]))
            .Where(exercicios.Contains);
        if (!esperados.SetEquals(concluidos))
        {
            // Only the known historical Visitor Center A1 snapshot can rewind across recorded results.
            bool visitorA1Historico = !versaoManifesto.HasValue && estado["script_version_id"] == null
                && (string)estado["npc_key"] == "visitor_center_npc" && (string)estado["level"] == "A1"
                && dados[0] == "script.v2.3A67D041F644053D43EE65691E413E181877885EDE5CC277A20E50F20F73524F"
                && dados[1] == "line.visitor_center_npc.4" && estado["exercises"] is JArray historicos
                && historicos.Count == 1 && (string)historicos[0]["outcome"] == "correct"
                && (int?)historicos[0]["key"]?["exercise_id"] == 177
                && concluidos.SequenceEqual(new[] { ("visitor_center_npc", "destination_choice", 1) });
            if (visitorA1Historico)
            {
                int primeiro = etapas.FindIndex(e => e.Ponto == "city_information" && e.Ordem == 1);
                if (primeiro >= 0)
                {
                    Debug.LogWarning("Checkpoint: Visitor Center A1 historical cursor recovered; existing result preserved.");
                    return (primeiro, dados.Skip(2).ToArray());
                }
            }
            throw new InvalidDataException("Os exercícios concluídos divergem da etapa do roteiro.");
        }
        if (shelfA1Historico)
            Debug.Log("Checkpoint diagnóstico: cursor final histórico do Shelf A1 aceito.");
        return (indice, dados.Skip(2).ToArray());
    }

    internal JArray CursorDaAcao(string acao, string[] marcos)
    {
        string chave = "action." + acao;
        if (!etapas.Any(e => e.Chave == chave))
            throw new InvalidDataException("A transição salva não existe no roteiro.");
        var cursor = new JArray(Assinatura, chave);
        foreach (string marco in marcos)
            cursor.Add(marco);
        return cursor;
    }

    internal void AtualizarCursor() => CapturarCursor(indiceEmExecucao);

    internal void RegistrarProximaEtapa()
    {
        if (indiceEmExecucao >= 0 && indiceEmExecucao < etapas.Count)
            CapturarCursor(indiceEmExecucao + 1);
    }

    private void CapturarCursor(int indice, JArray cursorAnteriorAssociacao = null)
    {
        if (indice < 0)
            return;
        npc.ValidarRoteiroCheckpoint(visita);
        var etapa = indice == etapas.Count
            ? new Etapa(Fim, null, null, null, 0, npc) : etapas[indice];
        var progresso = GerenciadorProgressao.Instance;
        if (progresso != null)
        {
            var faltante = etapas.Take(indice).FirstOrDefault(e => e.Ponto != null
                && !progresso.TemResultadoTerminal(e.Ator.CheckpointNpcKey, e.Ponto, e.Ordem));
            if (faltante != null)
            {
                Debug.LogWarning($"[Checkpoint] cursor not captured: missing terminal result for {faltante.Chave}; next={etapa.ChaveCheckpoint}.");
                return;
            }

            // A cursor may not precede an already recorded result. Association keeps its
            // existing answered marker while it awaits the Continue button.
            var adiantado = etapas.Skip(indice).FirstOrDefault(e => e.Ponto != null
                && !(e == etapa && e.Modelo is ExercicioAssociacao)
                && progresso.TemResultadoTerminal(e.Ator.CheckpointNpcKey, e.Ponto, e.Ordem));
            if (adiantado != null)
            {
                Debug.LogWarning($"[Checkpoint] cursor not captured: result ahead of cursor for {adiantado.Chave}; next={etapa.ChaveCheckpoint}.");
                return;
            }
        }
        var dados = new JArray(Assinatura, etapa.ChaveCheckpoint);
        var marcos = situacao == null ? Array.Empty<string>() : situacao();
        if (marcos == null)
            return;
        foreach (var marco in marcos)
            dados.Add(marco);
        CheckpointJogo.Instance?.CapturarEtapaNpc(npc, visita, dados, etapa.Fala != null ? etapa.ChaveCheckpoint : null,
            etapa.Ponto, etapa.Ordem, etapa.Ator.CheckpointNpcKey,
            etapa.Modelo is ExercicioAssociacao ? cursorAnteriorAssociacao : null);
    }

    internal async Task Executar(int inicio = 0, bool recuperarVisitorA1 = false, JArray cursorAnteriorAssociacao = null)
    {
        if (visita == 0)
            throw new InvalidOperationException("Uma descrição administrativa não pode executar o roteiro.");
        if (etapas.Select(e => e.Chave).Distinct().Count() != etapas.Count)
            throw new InvalidOperationException("O roteiro contém chaves de etapa duplicadas.");
        if (inicio > 0)
        {
            foreach (var ator in etapas.Select(e => e.Ator).Distinct())
                ator.ultimaFraseDita = etapas.Take(inicio).LastOrDefault(e => e.Ator == ator && e.Fala != null)?.Fala ?? "";
        }
        try
        {
            for (int indice = inicio; indice < etapas.Count; indice++)
            {
                indiceEmExecucao = indice;
                PrepararEtapa?.Invoke(indice);
                CapturarCursor(indice, indice == inicio ? cursorAnteriorAssociacao : null);
                if (AntesDaEtapa != null)
                    await AntesDaEtapa(indice);
                var etapa = etapas[indice];
                CheckpointJogo.Instance?.PosicionarPrimeiraFalaRetomada(visita, etapa.Fala != null ? etapa.Ator : null);
                if (etapa.Ponto != null)
                    CheckpointJogo.IdentificarFallback(etapa.Modelo, etapa.Ponto, etapa.Ordem, SessaoCenario.Atual.Nivel);
                if (!recuperarVisitorA1 || etapa.Ponto == null
                    || GerenciadorProgressao.Instance?.TemResultadoTerminal(etapa.Ator.CheckpointNpcKey, etapa.Ponto, etapa.Ordem) != true)
                    await etapa.Executar();
                npc.ValidarRoteiroCheckpoint(visita);
            }
            indiceEmExecucao = etapas.Count;
            PrepararEtapa?.Invoke(indiceEmExecucao);
            AtualizarCursor();
            if (AntesDaEtapa != null)
                await AntesDaEtapa(indiceEmExecucao);
        }
        finally { indiceEmExecucao = -1; }
    }
}

internal sealed partial class CheckpointJogo
{
    private static readonly string[] Cenarios = {
        "Market", "Airport", "Clothing Store", "Hotel", "Home", "Visitor Center", "Restaurant", "College"
    };
    internal const string InicioEfetivo = "scenario.started";
    private const string MarcoAssociacaoRespondida = "exercise.association_answered";

    private static bool ChaveCorresponde(JToken chave, string npc, string ponto, int ordem) =>
        chave != null && (string)chave["npc_key"] == npc && (string)chave["point_key"] == ponto
        && (int?)chave["ordem"] == ordem;

    internal static bool AssociacaoRespondidaNoMarco(JObject visita, string npc, string ponto, int ordem) =>
        visita?["milestones"] is JArray marcos && marcos.Values<string>().Contains(MarcoAssociacaoRespondida)
        && visita["exercises"] is JArray resultados && resultados.Any(r => ChaveCorresponde(r["key"], npc, ponto, ordem)
            && (string)r["outcome"] is "correct" or "failed");

    internal void CapturarRespostaDaAssociacao(ExercicioBase exercicio, InteracaoNPC npc)
    {
        var atual = dispositivo?.Atual;
        var sessao = SessaoCenario.Atual;
        if ((string)atual?["phase"] != "scenario_active" || atual["visit"] is not JObject visita
            || (string)visita["visit_id"] != VisitaId || !sessao.Permite(npc.Cenario)
            || !ChaveCorresponde(visita["next_exercise"], npc.CheckpointNpcKey, exercicio.pointKey, exercicio.ordemBanco))
            return;

        var gerenciador = GerenciadorProgressao.Instance;
        var revisao = RevisaoManager.Instance;
        if (gerenciador == null || revisao == null)
            return;
        var fila = revisao.CapturarFilaCheckpoint(sessao.Nome);
        if (fila == null)
            return;

        var resultados = gerenciador.ResultadosCheckpoint();
        if (!resultados.Any(r => ChaveCorresponde(r["key"], npc.CheckpointNpcKey, exercicio.pointKey, exercicio.ordemBanco)))
            return;
        var respondida = (JObject)visita.DeepClone();
        respondida["exercises"] = resultados;
        respondida["review"]["queue"] = fila;
        respondida["review"]["completed"] = revisao.CapturarRevisadosCheckpoint();
        respondida.Remove("next_exercise");
        ((JArray)respondida["milestones"]).Add(MarcoAssociacaoRespondida);
        Capturar("scenario_active", respondida, atual["pose"] as JObject);
    }
    internal const string HotelCartao = "hotel.room_card";
    internal const string HotelAssociacao = "hotel.association";
    internal const string HotelRevisao = "hotel.review";
    internal const string CollegeRevisao = "college.review";
    private static (string Prefixo, string Npc, string Marco) PerfilRevisao(string cenario) => cenario switch
    {
        "Market" => ("market", "cashier_npc", "market.exit"),
        "Airport" => ("airport", "checkin_npc", "airport.gate_reached"),
        "Clothing Store" => ("clothing", "clothing_seller_npc", "clothing.conversation_finished"),
        "Hotel" => ("hotel", "recepcionist_hotel_npc", "hotel.conversation_finished"),
        "Home" => ("home", "mother_npc", "home.family_finished"),
        "Visitor Center" => ("visitor_center", "visitor_center_npc", "visitor_center.park_reached"),
        "Restaurant" => ("restaurant", "restaurant_waiter_npc", "restaurant.service_finished"),
        "College" => ("college", "secretary_college_npc", "college.secretary_finished"),
        _ => default
    };
    private const string CollegeAguardandoSecretaria = "college.walk_to_secretary";
    private const string CollegeAguardandoDocumento = "college.read_document";
    private const string HomeAguardandoSaida = "home.walk_to_exit";
    private const string AirportAguardandoPortao = "airport.walk_to_gate";

    internal const string VisitorAguardandoParque = "visitor_center.walk_to_park";

    internal static (string Ponto, int Ordem) AssociacaoFinal(string cenario, string nivel) => cenario switch
    {
        "Market" => ("checkout_vocabulary", 1),
        "Clothing Store" => ("clothing_vocabulary", 1),
        "Home" => ("farewell", nivel == "A1" ? 9 : nivel == "A2" || nivel == "B1" ? 10 : 13),
        "Visitor Center" => ("arrival_vocabulary", 1),
        "Restaurant" => ("restaurant_vocabulary", 1),
        _ => default
    };

    private System.Func<Task> continuarMarco;
    private int visitaFalaRetomada;

    internal void PosicionarPrimeiraFalaRetomada(int visita, InteracaoNPC ator)
    {
        if (visitaFalaRetomada != visita || ator == null) return;
        visitaFalaRetomada = 0;
        // O roteiro do Restaurant já restaura a cadeira ou o ponto em pé da mesa.
        if (ator == null || ator.Cenario == "Restaurant") return;
        var selecao = FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include);
        bool posicionou = selecao != null && selecao.PosicionarJuntoAoNpcCheckpoint(ator);
        if (posicionou) ator.FocarFalaRetomada();
#if UNITY_EDITOR
        if (ModoJogoManager.Instance is { ModoVR: true })
            Debug.Log($"[RV/Retomada] npc={ator.CheckpointNpcKey} versao={SessaoCenario.Atual.Roteiro?.Id} " +
                $"posicionamentoSeguro={posicionou}", ator);
#endif
    }
    internal bool RetomadaInterna => continuarMarco != null;
    internal bool TemMarcoInterno => (string)dispositivo?.Atual?["phase"] == "scenario_active"
        || (string)dispositivo?.Atual?["phase"] == "review";
    private JObject visitaConcluida;
    private JObject decisao;
    private readonly JArray processadas = new JArray();
    private string modoGiro = "snap";
    internal string ModoGiro => modoGiro;
    internal bool PodeAlterarGiro => preparado && !restaurando && !encerrando && !descarregado && !semPosse;
    internal bool PodeSalvarManual => PodeAlterarGiro && !retomadaProtegida && dispositivo?.Atual != null;

    internal bool AlterarModoGiro(string modo)
    {
        if (!PodeAlterarGiro || (modo != "snap" && modo != "smooth"))
            return false;
        modoGiro = modo;
        if (retomadaProtegida) return true;
        if (dispositivo.Atual is JObject atual && (string)atual["preferences"]?["turn_mode"] != modo)
        {
            var novo = (JObject)atual.DeepClone();
            novo["preferences"]["turn_mode"] = modo;
            dispositivo.Atual = novo;
            dispositivo.Alterado = true;
            _ = Persistir();
        }
        return true;
    }
    internal string VisitaId { get; private set; }

    internal static string NomeCenario(int id) => id >= 1 && id <= Cenarios.Length ? Cenarios[id - 1] : null;

    internal static void IdentificarFallback(ExercicioBase exercicio, string ponto, int ordem, string nivel)
    {
        if (exercicio == null || exercicio.idExercise > 0)
            return;
        exercicio.pointKey = ponto;
        exercicio.ordemBanco = ordem;
        exercicio.nivelBanco = nivel;
    }

    internal static JObject ChaveExercicio(ExercicioBase exercicio, InteracaoNPC npc, bool incluirCenario)
    {
        if (exercicio == null || npc == null || string.IsNullOrEmpty(npc.CheckpointNpcKey)
            || string.IsNullOrEmpty(exercicio.pointKey) || exercicio.ordemBanco <= 0)
            return null;
        var chave = new JObject { ["npc_key"] = npc.CheckpointNpcKey, ["point_key"] = exercicio.pointKey,
            ["ordem"] = exercicio.ordemBanco };
        if (exercicio.idExercise > 0)
            chave["exercise_id"] = exercicio.idExercise;
        if (incluirCenario)
        {
            chave["scenario_id"] = SessaoCenario.Id(npc.Cenario);
            chave["level"] = exercicio.nivelBanco;
        }
        return chave;
    }

    internal static string IdentidadeExercicio(JObject chave) =>
        $"{chave["scenario_id"]}/{chave["level"]}/{chave["npc_key"]}/{chave["point_key"]}/{chave["ordem"]}";

    internal void Selecionando()
    {
        if (restaurando || !NivelValido(DadosJogador.nivelUsuario))
            return;
        if (decisao != null)
        {
            if (processadas.Count == 512)
                processadas.RemoveAt(0);
            processadas.Add((string)decisao["decision_id"]);
            decisao = null;
        }
        VisitaId = null;
        visitaConcluida = null;
        Capturar("scenario_selection", null);
    }

    internal async Task PrepararRoteiroInicial(int visita)
    {
        var sessao = SessaoCenario.Atual;
        if (!sessao.Corresponde(visita))
            return;
        if (sessao.Nome != "Visitor Center" || sessao.Nivel != "A1")
        {
            Debug.Log($"[Checkpoint] {sessao.Nome}/{sessao.Nivel}: roteiro legado, cen?rio ou n?vel fora do piloto.", this);
            return;
        }
        JObject resposta;
        try { resposta = await api.RoteiroInicial(SessaoCenario.Id(sessao.Nome), sessao.Nivel, vida.Token); }
        catch (CheckpointApiException erro) when (erro.Status == 404)
        {
            Debug.Log("[Checkpoint] Visitor Center/A1: roteiro legado, nenhuma vers?o publicada retornada (404).", this);
            return;
        }
        ValidarConta();
        if (!sessao.Corresponde(visita)) return;
        if (resposta["runtime"] is JObject dados)
        {
            sessao.FixarRoteiro(visita, new RoteiroVersionado(dados, sessao.Nome, sessao.Nivel));
            Debug.Log($"[Checkpoint] Visitor Center/A1: script_version_id={sessao.Roteiro?.Id} vinculado ? nova visita.", this);
        }
        else
            Debug.LogWarning("[Checkpoint] Visitor Center/A1: roteiro legado, resposta sem se??o runtime.", this);
    }

    internal void Entrada(string cenario)
    {
        if (restaurando)
            return;
        VisitaId = Guid.NewGuid().ToString();
        visitaConcluida = null;
        Capturar("scenario_intro", NovaVisita(cenario, DadosJogador.nivelUsuario, "scenario.intro"));
    }

    private int? visitaMissoesPendentes;

    internal void AgendarCheckpointMissoes(int versao)
    {
        if (preparado && !restaurando && !encerrando && !semPosse && !descarregado && !retomadaProtegida)
            visitaMissoesPendentes = versao;
    }

    private void LateUpdate()
    {
        if (AtualizarCheckpointMissoes())
            _ = Persistir();
    }

    private bool AtualizarCheckpointMissoes()
    {
        if (!visitaMissoesPendentes.HasValue)
            return false;
        int versao = visitaMissoesPendentes.Value;
        visitaMissoesPendentes = null;
        var sessao = SessaoCenario.Atual;
        var atual = dispositivo?.Atual;
        string fase = (string)atual?["phase"];
        if (restaurando || encerrando || semPosse || descarregado || retomadaProtegida || !sessao.EmJogo
            || !sessao.Corresponde(versao) || (fase != "scenario_intro" && fase != "scenario_active" && fase != "review")
            || atual["visit"] is not JObject visita || VisitaId == null || (string)visita["visit_id"] != VisitaId
            || NomeCenario((int?)visita["scenario_id"] ?? 0) != sessao.Nome
            || (string)visita["level"] != sessao.Nivel)
            return false;

        var missoes = MissionManager.Instance;
        if (missoes == null || !missoes.PodeCapturarMissoes(sessao.Nome))
            return false;

        // Preserve the complete exercise/review snapshot when a mission event
        // arrives before the corresponding script step has been captured.
        var progresso = GerenciadorProgressao.Instance;
        if (progresso == null || !JToken.DeepEquals(visita["exercises"], progresso.ResultadosCheckpoint()))
        {
            visitaMissoesPendentes = versao;
            return false;
        }

        var novo = (JObject)atual.DeepClone();
        if (fase == "scenario_intro")
        {
            var pose = PoseEntrada(sessao.Nome);
            if (pose == null) return false;
            novo["phase"] = "scenario_active";
            novo["pose"] = pose;
            novo["visit"]["step_key"] = InicioEfetivo;
        }
        var estado = (JObject)novo["visit"];
        estado["missions"] = missoes.CapturarMissoesCheckpoint();
        const string inventario = "market.inventory.";
        var marcos = ((JArray)visita["milestones"]).Values<string>()
            .Where(m => !m.StartsWith("start.", StringComparison.Ordinal)
                && (sessao.Nome != "Market" || (!m.StartsWith(inventario, StringComparison.Ordinal)
                    && !m.StartsWith("market.basket.", StringComparison.Ordinal))));
        var inicios = missoes.CapturarIniciosCheckpoint();
        estado["milestones"] = new JArray(marcos.Concat(inicios.Values<string>()).Distinct());
        if (sessao.Nome == "Market" && (missoes.MissaoAtiva("interagir_produtos")
            || missoes.MissaoConcluida("interagir_produtos")) && ProdutoManager.Instance != null)
            ((JArray)estado["milestones"]).Add(inventario + ProdutoManager.Instance.CapturarInventarioCheckpoint());
        if (sessao.Nome == "Market")
            RegistrarCestaNoMarco(estado);
        if (JToken.DeepEquals(novo, atual))
            return false;

        if (pendenteRejeitado)
        {
            dispositivo.Pendente = null;
            pendenteRejeitado = false;
        }
        dispositivo.Atual = novo;
        dispositivo.Alterado = true;
        Debug.Log($"Checkpoint diagnóstico: missões capturadas em {sessao.Nome}/{sessao.Nivel}, fase {novo["phase"]}, base {dispositivo.Revisao}.", this);
        return true;
    }

    private static JArray IniciosDeMissoes(JObject visita) =>
        new JArray(((JArray)visita["milestones"]).Values<string>()
            .Where(m => m.StartsWith("start.", StringComparison.Ordinal)));

    internal void Inicio()
    {
        var sessao = SessaoCenario.Atual;
        if (!sessao.EmJogo || VisitaId == null || (string)dispositivo?.Atual?["phase"] != "scenario_intro")
            return;
        var pose = PoseEntrada(sessao.Nome);
        var missoes = MissionManager.Instance;
        if (pose == null || missoes == null) return;
        var visita = NovaVisita(sessao.Nome, sessao.Nivel, InicioEfetivo);
        visita["missions"] = missoes.CapturarMissoesCheckpoint();
        visita["milestones"] = missoes.CapturarIniciosCheckpoint();
        Capturar("scenario_active", visita, pose);
    }

    private static JObject PoseEntrada(string cenario)
    {
        var selecao = FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include);
        var ancora = selecao != null ? selecao.ObterPontoDestino(cenario) : null;
        if (ancora == null) return null;
        var p = ancora.position;
        return new JObject {
            ["anchor_key"] = PerfilRevisao(cenario).Prefixo + ".entrance",
            ["position"] = new JObject { ["x"] = p.x, ["y"] = p.y, ["z"] = p.z },
            ["yaw_deg"] = ancora.eulerAngles.y, ["camera_pitch_deg"] = 0
        };
    }

    private const string AvisoRevisaoPendente = "review.notice_pending";

    private static bool AceitaPoseLivre(string fase, string passo) =>
        fase == "review" || (fase == "scenario_active" &&
            (passo is VisitorAguardandoParque or AirportAguardandoPortao or HomeAguardandoSaida
                or CollegeAguardandoSecretaria or CollegeAguardandoDocumento));

    internal static JObject PoseLivre(ModalSelecaoCenario selecao, string cenario, Action<string> diagnostico = null)
    {
        if (selecao == null)
        {
            diagnostico?.Invoke("sele??o de cen?rio indispon?vel");
            return null;
        }
        if (!selecao.CapturarPoseSegura(out var p, out float yaw, out float pitch, diagnostico))
            return null;
        if (!PoseDentroDoCenario(selecao, cenario, p, diagnostico)) return null;
        return new JObject
        {
            ["anchor_key"] = PerfilRevisao(cenario).Prefixo + ".free",
            ["position"] = new JObject { ["x"] = p.x, ["y"] = p.y, ["z"] = p.z },
            ["yaw_deg"] = yaw, ["camera_pitch_deg"] = pitch
        };
    }

    private static bool PoseDentroDoCenario(ModalSelecaoCenario selecao, string cenario, Vector3 posicao,
        Action<string> diagnostico)
    {
        const float raioEntrada = 250f;
        const float margemTrajetoParque = 125f;
        var entrada = selecao.ObterPontoDestino(cenario);
        if (entrada == null)
        {
            diagnostico?.Invoke("entrada do cen?rio indispon?vel");
            return false;
        }

        Vector3 desdeEntrada = posicao - entrada.position;
        if (desdeEntrada.sqrMagnitude <= raioEntrada * raioEntrada) return true;

        // A caminhada at? o parque atravessa a cidade. A margem acomoda desvios pelas ruas.
        if (cenario == MissoesVisitorCenter.Cenario
            && FindAnyObjectByType<VisitorCenterNPC>() is { pontoChegadaCityPark: var parque } && parque != null)
        {
            Vector3 trajeto = parque.position - entrada.position;
            float comprimentoQuadrado = trajeto.sqrMagnitude;
            if (comprimentoQuadrado > 0f)
            {
                float proporcao = Mathf.Clamp01(Vector3.Dot(desdeEntrada, trajeto) / comprimentoQuadrado);
                float desvioQuadrado = (desdeEntrada - trajeto * proporcao).sqrMagnitude;
                if (desvioQuadrado <= margemTrajetoParque * margemTrajetoParque) return true;
                diagnostico?.Invoke($"fora da ?rea da entrada ({desdeEntrada.magnitude:F1} m) e do trajeto at? o parque ({Mathf.Sqrt(desvioQuadrado):F1} m)");
                return false;
            }
        }

        diagnostico?.Invoke($"dist?ncia da entrada acima de {raioEntrada:F0} m ({desdeEntrada.magnitude:F1} m)"
            + (cenario == MissoesVisitorCenter.Cenario ? "; refer?ncia do trajeto indispon?vel" : ""));
        return false;
    }

    private void AtualizarPoseLivreCheckpoint(string origem)
    {
        var atual = dispositivo?.Atual;
        var log = DiagnosticoPoseVisitor(origem, atual, dispositivo?.Revisao);
        if (!PodeSalvarManual || pendenteRejeitado || !SessaoCenario.Atual.EmJogo)
        {
            log?.Invoke($"recaptura bloqueada: pode salvar={PodeSalvarManual}; pendente rejeitado={pendenteRejeitado}; em jogo={SessaoCenario.Atual.EmJogo}");
            return;
        }
        var visita = atual["visit"];
        string cenario = SessaoCenario.Atual.Nome;
        if ((string)visita?["visit_id"] != VisitaId || NomeCenario((int?)visita?["scenario_id"] ?? 0) != cenario
            || !AceitaPoseLivre((string)atual["phase"], (string)visita?["step_key"]))
        {
            log?.Invoke("recaptura descartada: visita, cen?rio ou marco atual divergente");
            return;
        }
        var selecao = FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include);
        log?.Invoke($"pose anterior={ResumoPose(atual["pose"])}; vers?o vinculada={SessaoCenario.Atual.Roteiro?.Id}");
        var pose = PoseLivre(selecao, cenario, log);
        log?.Invoke($"pose escolhida={ResumoPose(pose ?? atual["pose"])}; captura aceita={pose != null}");
        if (pose == null || JToken.DeepEquals(atual["pose"], pose)) return;

        var atualizado = (JObject)atual.DeepClone();
        atualizado["pose"] = pose;
        dispositivo.Atual = atualizado;
        dispositivo.Alterado = true;
    }

    private static void RegistrarCestaNoMarco(JObject visita)
    {
        var raio = FindAnyObjectByType<RaioCentralInteracao>();
        string marco = raio != null ? raio.MarcoCestaCheckpoint() : null;
        if (marco != null && visita["milestones"] is JArray marcos
            && !marcos.Values<string>().Contains(marco))
            marcos.Add(marco);
    }

    internal void CapturarMarcoHotel(string passo) => CapturarMarcoInterno("Hotel", passo);
    internal void CapturarRevisaoCollege() => CapturarMarcoInterno("College", CollegeRevisao);

    internal void CapturarRevisao(string cenario, int visita)
    {
        var perfil = PerfilRevisao(cenario);
        if (perfil.Prefixo != null && SessaoCenario.Atual.Permite(cenario, visita))
            CapturarMarcoInterno(cenario, perfil.Prefixo + ".review");
    }

    internal void CapturarAssociacaoFinal(InteracaoNPC npc, string ponto, int ordem)
    {
        var contexto = SessaoCenario.Atual;
        string cenario = npc.Cenario;
        var perfil = PerfilRevisao(cenario);
        if (npc.CheckpointNpcKey == perfil.Npc && AssociacaoFinal(cenario, contexto.Nivel) == (ponto, ordem))
            CapturarMarcoInterno(cenario, perfil.Prefixo + ".association");
    }

    internal void CapturarCaminhoCityPark() => CapturarMarcoInterno("Visitor Center", VisitorAguardandoParque);

    internal void CapturarCaminhoCollege(bool documento)
    {
        string nivel = SessaoCenario.Atual.Nivel;
        CapturarMarcoInterno("College", documento ? CollegeAguardandoDocumento : CollegeAguardandoSecretaria,
            MissoesCollege.ChaveSegundaMissao(nivel));
    }

    internal void CapturarCaminhoHome() =>
        CapturarMarcoInterno("Home", HomeAguardandoSaida, MissoesHome.UltimaMissao(SessaoCenario.Atual.Nivel));

    internal void CapturarCaminhoAirport(string missaoAtiva) =>
        CapturarMarcoInterno("Airport", AirportAguardandoPortao, missaoAtiva);

    internal void CapturarEtapaNpc(InteracaoNPC npc, int versao, JArray cursor, string linha, string ponto, int ordem,
        string npcExercicio, JArray cursorAnteriorAssociacao = null)
    {
        if (!SessaoCenario.Atual.Permite(npc.Cenario, versao))
        {
            if (npc.Cenario == "Visitor Center")
                Debug.Log("[Checkpoint] capture discarded: NPC visit is no longer current.", this);
            return;
        }
        CapturarMarcoInterno(npc.Cenario, RoteiroNpcCheckpoint.Passo, npcRoteiro: npc.CheckpointNpcKey,
            cursor: cursor, linha: linha, ponto: ponto, ordem: ordem, npcExercicio: npcExercicio,
            cursorAnteriorAssociacao: cursorAnteriorAssociacao);
    }

    private void CapturarMarcoInterno(string cenario, string passo, string missaoAtiva = null,
        string npcRoteiro = null, JArray cursor = null, string linha = null, string ponto = null, int ordem = 0,
        string npcExercicio = null, JArray cursorAnteriorAssociacao = null)
    {
        var contexto = SessaoCenario.Atual;
        void Descarte(string motivo)
        {
            if (cenario != "Visitor Center") return;
            var id = (string)cursor?.Skip(1).FirstOrDefault();
            Debug.Log($"[Checkpoint] capture discarded: {motivo}; scenario={cenario}, level={contexto.Nivel}, "
                + $"script_version_id={contexto.Roteiro?.Id}, milestone={passo}, step_id={id}; "
                + $"last accepted: {ResumirMarco(dispositivo?.Atual)}", this);
        }
        var progresso = GerenciadorProgressao.Instance;
        var selecao = FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include);
        var perfil = PerfilRevisao(cenario);
        bool revisao = passo == perfil.Prefixo + ".review";
        var associacao = AssociacaoFinal(cenario, contexto.Nivel);
        bool associacaoFinal = associacao.Ponto != null && passo == perfil.Prefixo + ".association";
        bool caminhoCityPark = passo == VisitorAguardandoParque;
        bool caminhoAirport = passo == AirportAguardandoPortao;
        bool caminhoCollege = passo == CollegeAguardandoSecretaria || passo == CollegeAguardandoDocumento;
        bool caminhoHome = passo == HomeAguardandoSaida;
        bool preservarFila = cursor != null || revisao || associacaoFinal || caminhoCityPark || caminhoAirport || caminhoCollege || caminhoHome
            || (cenario == "Hotel" && (passo == HotelCartao || passo == HotelAssociacao));
        var ancora = selecao?.ObterPontoDestino(cenario);
        if (!preservarFila || !contexto.Permite(cenario) || VisitaId == null || progresso == null || ancora == null
            || (cenario == "Market" && MissionManager.Instance?.UsaCatalogoMarket != true)
            || (cenario == "Airport" && MissionManager.Instance?.UsaCatalogoAirport != true)
            || RevisaoManager.Instance == null
            || RevisaoManager.Instance.GetAssociacoesPendentes(cenario).Count != 0)
        {
            Descarte("milestone prerequisites or pending association");
            return;
        }

        var resultados = progresso.ResultadosCheckpoint();
        var totais = progresso.CapturarProgressaoCheckpoint(true, null, processadas)["visit_totals"];
        if (resultados.Count(r => (string)r["outcome"] != "skipped") != (int)totais["graded"]
            || resultados.Select(r => IdentidadeExercicio((JObject)r["key"])).Distinct().Count() != resultados.Count)
        {
            Descarte("exercise totals or duplicate result keys");
            return;
        }

        if (associacaoFinal && resultados.Any(r => (string)r["key"]["npc_key"] == perfil.Npc
            && (string)r["key"]["point_key"] == associacao.Ponto && (int)r["key"]["ordem"] == associacao.Ordem))
        {
            Descarte("association already answered");
            return;
        }
        var fila = RevisaoManager.Instance.CapturarFilaCheckpoint(cenario);
        var erros = resultados.Where(r => (string)r["outcome"] == "failed").Select(r => (JObject)r["key"])
            .ToDictionary(IdentidadeExercicio);
        if (fila == null || fila.Cast<JObject>().Select(IdentidadeExercicio).Distinct().Count() != fila.Count)
        {
            Descarte("unresolved or duplicate review keys");
            return;
        }
        var revisados = RevisaoManager.Instance.CapturarRevisadosCheckpoint();
        foreach (var item in fila.Concat(revisados).Cast<JObject>())
            if (!erros.Remove(IdentidadeExercicio(item)))
            {
                Descarte("review key has no matching failure");
                return;
            }
        if (erros.Count != 0)
        {
            Descarte("failed exercise missing in review state");
            return;
        }

        var missoes = MissionManager.Instance?.CapturarMissoesCheckpoint();
        var chavesMissoes = CatalogoMissoes.ChavesEsperadas(cenario, contexto.Nivel);
        if (missoes == null || (cursor != null && !chavesMissoes.IsSupersetOf(missoes.Select(m => (string)m["mission_key"])))
            || (cursor == null && (missoes.Count == 0
            || (missaoAtiva != null ? (string)missoes.Last["mission_key"] != missaoAtiva
                || !chavesMissoes.IsSupersetOf(missoes.Select(m => (string)m["mission_key"]))
                : !chavesMissoes.SetEquals(missoes.Select(m => (string)m["mission_key"])))
            || missoes.Where((m, i) => (string)m["status"] !=
                ((passo == HotelCartao && i == 1)
                    || (caminhoCityPark && (string)m["mission_key"] == MissoesVisitorCenter.ChaveChegada(contexto.Nivel))
                    || (missaoAtiva != null && (string)m["mission_key"] == missaoAtiva)
                    ? "active" : "completed")).Any())))
        {
            Descarte("mission state incompatible with milestone");
            return;
        }

        var visita = NovaVisita(contexto.Nome, contexto.Nivel, passo);
        visita["npc_key"] = npcRoteiro ?? perfil.Npc;
        visita["missions"] = missoes;
        visita["exercises"] = resultados;
        var marcos = new JArray(caminhoCityPark ? "visitor_center.conversation_finished"
            : caminhoAirport ? "airport.checkin_finished"
            : passo == CollegeAguardandoSecretaria ? "college.reception_finished"
            : caminhoHome ? "home.dialogue_finished" : perfil.Marco);
        if (revisao && !RevisaoManager.Instance.AvisoConfirmado)
            marcos.Add(AvisoRevisaoPendente);
        if (cenario == "Hotel" && passo != HotelCartao && MissoesHotel.UsaCartao(contexto.Nivel))
            marcos.Add("hotel.card_collected");
        var inicios = cursor == null ? marcos : MissionManager.Instance.CapturarIniciosCheckpoint();
        if (cursor != null && cenario == "Market" && (MissionManager.Instance.MissaoAtiva("interagir_produtos")
            || MissionManager.Instance.MissaoConcluida("interagir_produtos"))
            && ProdutoManager.Instance != null)
            inicios.Add("market.inventory." + ProdutoManager.Instance.CapturarInventarioCheckpoint());
        visita["milestones"] = inicios;
        if (cursor != null)
        {
            visita["safe_steps"] = cursor;
            if (linha != null)
                visita["line_key"] = linha;
            if (ponto != null)
            {
                var visitaAnterior = dispositivo?.Atual?["visit"] as JObject;
                bool mesmoCursor = (string)visitaAnterior?["visit_id"] == VisitaId
                    && (string)visitaAnterior?["npc_key"] == npcRoteiro
                    && visitaAnterior?["safe_steps"] is JArray etapasAnteriores
                    && (etapasAnteriores.Take(2).Values<string>().SequenceEqual(cursor.Take(2).Values<string>())
                        || (cursorAnteriorAssociacao != null && JToken.DeepEquals(etapasAnteriores, cursorAnteriorAssociacao)
                            && (string)etapasAnteriores[1] == (string)cursor[1]));
                if (mesmoCursor && AssociacaoRespondidaNoMarco(visitaAnterior, npcExercicio, ponto, ordem))
                    inicios.Add(MarcoAssociacaoRespondida);
                else
                    visita["next_exercise"] = new JObject { ["npc_key"] = npcExercicio, ["point_key"] = ponto, ["ordem"] = ordem };
            }
        }
        if (passo == HotelAssociacao)
            visita["next_exercise"] = new JObject { ["npc_key"] = MissoesHotel.Recepcao, ["point_key"] = "hotel_vocabulary", ["ordem"] = 1 };
        if (associacaoFinal)
            visita["next_exercise"] = new JObject { ["npc_key"] = perfil.Npc, ["point_key"] = associacao.Ponto,
                ["ordem"] = associacao.Ordem };
        visita["review"] = new JObject { ["phase"] = revisao ? "active" : "pending", ["queue"] = fila,
            ["completed"] = revisados };
        var p = ancora.position;
        var pose = new JObject {
            ["anchor_key"] = perfil.Prefixo + ".entrance",
            ["position"] = new JObject { ["x"] = p.x, ["y"] = p.y, ["z"] = p.z },
            ["yaw_deg"] = ancora.eulerAngles.y, ["camera_pitch_deg"] = 0
        };
        string fase = revisao ? "review" : "scenario_active";
        if (AceitaPoseLivre(fase, passo))
        {
            var anterior = dispositivo?.Atual;
            var poseAnterior = anterior?["pose"] as JObject;
            bool mesmoMarco = (string)anterior?["visit"]?["visit_id"] == VisitaId
                && (string)anterior?["visit"]?["step_key"] == passo
                && (string)poseAnterior?["anchor_key"] == perfil.Prefixo + ".free";
            var log = DiagnosticoPoseVisitor("captura de marco", fase, visita, dispositivo?.Revisao);
            pose = PoseLivre(selecao, cenario, log) ?? (mesmoMarco ? poseAnterior : pose);
            log?.Invoke($"pose escolhida={ResumoPose(pose)}; vers?o vinculada={contexto.Roteiro?.Id}");
        }
        Capturar(fase, visita, pose);
    }

    private bool retomandoRevisao;
    private TaskCompletionSource<bool> aberturaRevisao;
    private int visitaAberturaRevisao;
    private Action diagnosticoAberturaRevisao;

    internal void ConfirmarAberturaRevisao(int visita)
    {
        if (visita == visitaAberturaRevisao)
        {
            diagnosticoAberturaRevisao?.Invoke();
            aberturaRevisao?.TrySetResult(true);
        }
    }

    internal async Task ContinuarMarcoDepoisDoLogin()
    {
        int visita = SessaoCenario.Atual.Versao;
        string cenario = SessaoCenario.Atual.Nome;
        try { await ContinuarMarcoInterno(); }
        catch (OperationCanceledException) when (vida.IsCancellationRequested || !SessaoCenario.Atual.Corresponde(visita)) { }
        catch (Exception erro)
        {
            DiagnosticarFalha(EtapaDiagnostico, erro, this);
            if (!SessaoCenario.Atual.Permite(cenario, visita)) return;
            GameProgress.EstaEmDialogo = true;
            FindAnyObjectByType<FirstPlayerController>()?.DesativarControle();
            ModoJogoManager.Instance?.DefinirModoUI(true);
            AvisoCompacto.AbrirNoPainel(VinculosModaisTcc.Painel(gameObject, "ModalErroAviso"),
                "Retomada interrompida.\nO checkpoint foi preservado.", inferior: false);
        }
    }

    private async Task ContinuarMarcoInterno()
    {
        var tarefa = continuarMarco;
        continuarMarco = null;
        if (tarefa == null)
            return;

        DiagnosticarEtapa("resume restored milestone");
        if (!retomandoRevisao)
        {
            await tarefa();
            return;
        }

        visitaAberturaRevisao = SessaoCenario.Atual.Versao;
        var abertura = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        aberturaRevisao = abertura;
        try
        {
            using var cancelamento = vida.Token.Register(() => abertura.TrySetCanceled());
            var execucao = tarefa();
            if (await Task.WhenAny(abertura.Task, execucao) == abertura.Task)
            {
                await abertura.Task;
                await execucao;
                return;
            }

            await execucao;
            // An empty review can finish directly at the scenario result.
            if (!abertura.Task.IsCompletedSuccessfully && SessaoCenario.Atual.EmJogo
                && SessaoCenario.Atual.Corresponde(visitaAberturaRevisao))
                throw new InvalidDataException("A revisao restaurada terminou antes de abrir o exercicio ou exibir o resultado.");
        }
        finally
        {
            aberturaRevisao = null;
            diagnosticoAberturaRevisao = null;
        }
    }

    internal void Resultado(bool salvarResultadoVisita)
    {
        if (restaurando || VisitaId == null || GerenciadorProgressao.Instance == null)
            return;
        var gerenciador = GerenciadorProgressao.Instance;
        var sessaoCenario = SessaoCenario.Atual;
        var visita = NovaVisita(sessaoCenario.Nome, sessaoCenario.Nivel, "scenario.result");
        var resultados = gerenciador.ResultadosCheckpoint();
        var totais = gerenciador.CapturarProgressaoCheckpoint(true, null, processadas)["visit_totals"];
        if (resultados.Count(r => (string)r["outcome"] != "skipped") != (int)totais["graded"]
            || resultados.Select(r => IdentidadeExercicio((JObject)r["key"])).Distinct().Count() != resultados.Count)
        {
            Status = "Resultado sem chaves completas • entrada preservada";
            Debug.LogWarning("Checkpoint: resultado sem identidade estável para todos os exercícios.", this);
            return;
        }
        visita["missions"] = MissionManager.Instance?.CapturarMissoesCheckpoint() ?? new JArray();
        visita["exercises"] = resultados;
        visita["review"] = new JObject { ["phase"] = "completed", ["queue"] = new JArray(),
            ["completed"] = new JArray(resultados.Where(r => (string)r["outcome"] == "failed").Select(r => r["key"].DeepClone())) };
        visitaConcluida = visita;
        if (salvarResultadoVisita)
            Capturar("scenario_result", visita);
    }

    internal void ResultadoProgressao(string resultado, string anterior, string novo)
    {
        if (restaurando || visitaConcluida == null)
            return;
        string tipo = resultado switch { "Avancar" => "advance", "Regredir" => "regress", "Manter" => "maintain",
            "CenarioExtra" => "extra", "Concluido" => "complete", _ => null };
        if (tipo == null)
            return;
        decisao = new JObject { ["decision_id"] = Guid.NewGuid().ToString(), ["kind"] = tipo,
            ["previous_level"] = anterior, ["new_level"] = novo, ["visit_id"] = VisitaId,
            ["status"] = "awaiting_confirmation" };
        Capturar("progression_result", visitaConcluida);
    }

    private JObject NovaVisita(string cenario, string nivel, string passo)
    {
        var visita = new JObject {
        ["visit_id"] = VisitaId, ["scenario_id"] = SessaoCenario.Id(cenario), ["level"] = nivel,
        ["flow_version"] = 1, ["step_key"] = passo, ["missions"] = new JArray(), ["exercises"] = new JArray(),
        ["milestones"] = new JArray(),
        ["review"] = new JObject { ["phase"] = "pending", ["queue"] = new JArray(), ["completed"] = new JArray() }
        };
        if (SessaoCenario.Atual.Roteiro is RoteiroVersionado versao)
        {
            visita["script_version_id"] = versao.Id;
            visita["script_digest"] = versao.Digest;
        }
        return visita;
    }

    private void Capturar(string fase, JObject visita, JObject pose = null)
    {
        if (restaurando || encerrando || semPosse || descarregado || retomadaProtegida || dispositivo == null || GerenciadorProgressao.Instance == null)
        {
            if ((int?)visita?["scenario_id"] == SessaoCenario.Id("Visitor Center"))
                Debug.Log($"[Checkpoint] capture blocked: restoring={restaurando}, closing={encerrando}, no_writer={semPosse}, "
                    + $"unloaded={descarregado}, protected={retomadaProtegida}, storage={dispositivo != null}, "
                    + $"progression={GerenciadorProgressao.Instance != null}; {ResumirVisita(fase, visita)}", this);
            return;
        }
        if ((int?)visita?["scenario_id"] == SessaoCenario.Id("Market"))
            RegistrarCestaNoMarco(visita);
        var novo = new JObject {
            ["phase"] = fase, ["account_level"] = DadosJogador.nivelUsuario,
            ["preferences"] = new JObject { ["turn_mode"] = modoGiro },
            ["visit"] = visita == null ? JValue.CreateNull() : (JToken)visita.DeepClone(),
            ["progression"] = GerenciadorProgressao.Instance.CapturarProgressaoCheckpoint(
                fase != "scenario_selection" && fase != "scenario_intro", decisao, processadas)
        };
        if (pose != null)
            novo["pose"] = pose;
        if (JToken.DeepEquals(novo, dispositivo.Atual))
            return;
        if (pendenteRejeitado)
        {
            dispositivo.Pendente = null; // O servidor confirmou a rejeição da tentativa.
            pendenteRejeitado = false;
        }
        if ((string)visita?["step_key"] == RoteiroNpcCheckpoint.Passo)
        {
            var anterior = dispositivo.Atual;
            if ((string)anterior?["visit"]?["visit_id"] == (string)visita["visit_id"]
                && (string)anterior["visit"]["step_key"] != RoteiroNpcCheckpoint.Passo)
                dispositivo.MarcoAnterior = (JObject)anterior.DeepClone();
        }
        else
            dispositivo.MarcoAnterior = null;
        dispositivo.Atual = novo;
        dispositivo.Alterado = true;
        Debug.Log($"[Checkpoint] milestone accepted: base_revision={dispositivo.Revisao}; {ResumirMarco(novo)}", this);
        _ = Persistir();
    }

    private async Task Restaurar(JObject estado)
    {
        DiagnosticarEtapa("validate snapshot phase, version and milestone");
        continuarMarco = null;
        string fase = (string)estado["phase"];
        retomandoRevisao = fase == "review";
        string nivel = (string)estado["account_level"];
        var visita = estado["visit"] as JObject;
        var progresso = estado["progression"] as JObject;
        string passo = (string)visita?["step_key"];
        string cenarioSalvo = NomeCenario((int?)visita?["scenario_id"] ?? 0);
        var perfil = PerfilRevisao(cenarioSalvo);
        bool entradaAtiva = TemEntradaAtiva(estado, perfil.Prefixo);
        var poseSalva = estado["pose"] as JObject;
        string ancoraSalva = (string)poseSalva?["anchor_key"];
        bool permitePoseLivre = AceitaPoseLivre(fase, passo);
        bool poseLivre = permitePoseLivre && ancoraSalva == perfil.Prefixo + ".free";
        bool perfilConfere = perfil.Prefixo != null && (string)visita?["npc_key"] == perfil.Npc
            && (ancoraSalva == perfil.Prefixo + ".entrance" || poseLivre || (permitePoseLivre && poseSalva == null));
        bool hotelInterno = perfilConfere && cenarioSalvo == "Hotel" && fase == "scenario_active"
            && MissoesHotel.UsaCartao((string)visita?["level"]) && (passo == HotelCartao || passo == HotelAssociacao);
        var associacao = AssociacaoFinal(cenarioSalvo, (string)visita?["level"]);
        var proximoExercicio = visita?["next_exercise"] as JObject;
        bool associacaoFinal = perfilConfere && fase == "scenario_active" && associacao.Ponto != null
            && passo == perfil.Prefixo + ".association"
            && (ChaveCorresponde(proximoExercicio, perfil.Npc, associacao.Ponto, associacao.Ordem)
                || AssociacaoRespondidaNoMarco(visita, perfil.Npc, associacao.Ponto, associacao.Ordem));
        bool caminhoCityPark = perfilConfere && cenarioSalvo == "Visitor Center" && fase == "scenario_active"
            && passo == VisitorAguardandoParque;
        bool caminhoAirport = perfilConfere && cenarioSalvo == "Airport" && fase == "scenario_active"
            && passo == AirportAguardandoPortao;
        bool caminhoCollege = perfilConfere && cenarioSalvo == "College" && fase == "scenario_active"
            && (passo == CollegeAguardandoSecretaria || (passo == CollegeAguardandoDocumento
                && ((string)visita?["level"] == "A1-A2" || (string)visita?["level"] == "A2-B1")));
        bool caminhoHome = perfilConfere && cenarioSalvo == "Home" && fase == "scenario_active"
            && passo == HomeAguardandoSaida && (string)visita?["level"] != "B1";
        string chaveNpc = (string)visita?["npc_key"];
        bool roteiro = fase == "scenario_active" && passo == RoteiroNpcCheckpoint.Passo
            && cenarioSalvo != null && SessaoCenario.CenarioDoNpc(chaveNpc) == cenarioSalvo
            && (string)estado["pose"]?["anchor_key"] == perfil.Prefixo + ".entrance";
        bool restaurarFila = roteiro || fase == "review" || associacaoFinal || caminhoCityPark || caminhoAirport
            || caminhoCollege || caminhoHome || hotelInterno;
        bool interno = roteiro || hotelInterno || associacaoFinal || caminhoCityPark || caminhoAirport || caminhoCollege || caminhoHome || (perfilConfere && fase == "review" && passo == perfil.Prefixo + ".review");
        if (!NivelValido(nivel) || progresso == null
            || (!interno && !entradaAtiva && fase != "scenario_selection" && fase != "scenario_intro"
                && fase != "scenario_result" && fase != "progression_result")
            || ((fase == "scenario_selection") != (visita == null))
            || (visita != null && ((int?)visita["flow_version"] != 1 || NomeCenario((int)visita["scenario_id"]) == null
                || !NivelValido((string)visita["level"]) || !Guid.TryParse((string)visita["visit_id"], out _))))
            throw new InvalidDataException("A fase ou a versão do checkpoint não é retomável nesta etapa.");
        if (!(progresso["bar_correct_keys"] is JArray)
            || !(progresso["completed_visit_ids"] is JArray) || !(progresso["recent_scenario_ids"] is JArray)
            || !(progresso["cycle_totals"] is JObject) || !(progresso["visit_totals"] is JObject)
            || (visita != null && !(visita["exercises"] is JArray))
            || (fase == "progression_result" && !(progresso["decision"] is JObject)))
            throw new InvalidDataException("Checkpoint de progressão incompleto.");

        var gerenciador = GerenciadorProgressao.Instance;
        var selecao = FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include);
        var final = gerenciador != null ? gerenciador.modalFinalManager : null;
        if (gerenciador == null || selecao == null || final == null)
            throw new InvalidOperationException("Faltam referências de seleção e resultado para retomar.");

        var apresentador = interno ? FindObjectsByType<InteracaoNPC>(FindObjectsSortMode.None)
            .FirstOrDefault(npc => npc.Cenario == cenarioSalvo && npc.CheckpointNpcKey == (roteiro ? chaveNpc : perfil.Npc)) : null;
        if (interno && (apresentador == null || (roteiro && apresentador is not IRoteiroNpcCheckpoint) || !(visita["missions"] is JArray)
            || !(visita["review"]?["queue"] is JArray)
            || !(visita["review"]?["completed"] is JArray)
            || RevisaoManager.Instance == null))
            throw new InvalidDataException("O marco interno não pode reconstruir este estado.");

        var ultimaMissaoAirport = caminhoAirport ? (visita["missions"] as JArray)?.Last as JObject : null;
        if (caminhoAirport && !checkinNPC.MissaoRetomavelCheckpoint((string)visita["level"],
            (string)ultimaMissaoAirport?["mission_key"]))
            throw new InvalidDataException("A missão de embarque não corresponde ao nível salvo.");

        string missaoAtivaRoteiro = roteiro
            ? (string)((JArray)visita["missions"]).OfType<JObject>().LastOrDefault(m => (string)m["status"] == "active")?["mission_key"] : null;
        if (interno && restaurarFila)
        {
            var falhas = ((JArray)visita["exercises"]).Where(e => (string)e["outcome"] == "failed")
                .Select(e => IdentidadeExercicio((JObject)e["key"])).ToHashSet();
            var revisao = visita["review"];
            foreach (var chave in ((JArray)revisao["queue"]).Concat((JArray)revisao["completed"]))
                if (!(chave is JObject exercicio) || !falhas.Remove(IdentidadeExercicio(exercicio)))
                    throw new InvalidDataException("A revisão contém um item duplicado ou sem três erros.");
            if (falhas.Count != 0)
                throw new InvalidDataException("A revisão não cobre todos os exercícios com três erros.");
        }

        DadosJogador.nivelUsuario = nivel;
        modoGiro = (string)estado["preferences"]?["turn_mode"] ?? "snap";
        decisao = progresso["decision"] as JObject;
        processadas.RemoveAll();
        foreach (var id in (progresso["processed_decision_ids"] as JArray ?? new JArray()))
            processadas.Add(id.DeepClone());
        var contexto = SessaoCenario.Atual;
        contexto.Encerrar();
        contexto.Bloqueada = false;
        MissionManager.Instance?.EncerrarCenario();
        final.LimparVisita();
        var boasVindas = gerenciador.modalBoasVindasGerenciador
            ?? FindAnyObjectByType<ModalBoasVindasGerenciador>(FindObjectsInactive.Include);
        boasVindas?.OcultarParaCheckpoint();
        FindAnyObjectByType<FirstPlayerController>()?.DesativarControle();
        bool resultadoDinamico = EhResultadoDinamico(fase, visita);
        if (visita != null && !resultadoDinamico)
            selecao.PosicionarEntradaCheckpoint(cenarioSalvo);

        int versao = 0;
        if (visita != null)
        {
            VisitaId = (string)visita["visit_id"];
            string cenario = cenarioSalvo;
            versao = contexto.Preparar(cenario, (string)visita["level"]);
            if ((int?)visita["script_format"] != 2 && (long?)visita["script_version_id"] is long roteiroSalvo)
            {
                string assinatura = (string)visita["script_digest"];
                if (string.IsNullOrEmpty(assinatura))
                    throw new InvalidDataException("Identidade do roteiro salvo incompleta.");
                var pacote = await api.RoteiroPorVersao(roteiroSalvo, vida.Token);
                ValidarConta();
                contexto.FixarRoteiro(versao, new RoteiroVersionado(pacote, cenario, contexto.Nivel, roteiroSalvo, assinatura));
            }
            if (fase == "scenario_intro" || entradaAtiva || interno)
            {
                DiagnosticarEtapa("load mission catalog");
                await selecao.PrepararEntradaCheckpoint(cenario, versao, vida.Token);
                ValidarConta();
                DiagnosticarEtapa("restore visit and missions");
                var inicios = IniciosDeMissoes(visita);
                if (!interno && (entradaAtiva || inicios.Count > 0)
                    && MissionManager.Instance?.RestaurarMissoesRoteiro(cenario, (JArray)visita["missions"], inicios) != true)
                    throw new InvalidDataException("As missões da entrada não correspondem ao catálogo.");

                if (entradaAtiva)
                {
                    if (!contexto.Iniciar(versao))
                        throw new InvalidDataException("Não foi possível ativar a visita salva.");
                    RevisaoManager.Instance?.IniciarCenario(cenario);
                    if (cenario == "Market")
                        RestaurarMarketDuranteRoteiro(visita, versao);
                    continuarMarco = () =>
                    {
                        final.LiberarCenarioAtivo();
                        return Task.CompletedTask;
                    };
                }
                else if (interno)
                {
                    if (!contexto.Iniciar(versao)
                        || (inicios.Count > 0
                            ? MissionManager.Instance?.RestaurarMissoesRoteiro(cenario, (JArray)visita["missions"], inicios)
                            : hotelInterno ? MissionManager.Instance?.RestaurarMissoesHotel((JArray)visita["missions"], passo != HotelCartao)
                            : MissionManager.Instance?.RestaurarMissoesMarco(cenario, (JArray)visita["missions"],
                                caminhoCityPark ? MissoesVisitorCenter.ChaveChegada(contexto.Nivel)
                                    : caminhoCollege ? MissoesCollege.ChaveSegundaMissao(contexto.Nivel)
                                    : caminhoHome ? MissoesHome.UltimaMissao(contexto.Nivel)
                                    : roteiro ? missaoAtivaRoteiro : (string)ultimaMissaoAirport?["mission_key"])) != true)
                    {
                        contexto.Encerrar();
                        MissionManager.Instance?.EncerrarCenario();
                        throw new InvalidDataException("Missões salvas não correspondem ao marco interno.");
                    }
                    var revisao = RevisaoManager.Instance;
                    revisao.IniciarCenario(cenario);
                    bool avisoPendente = (visita["milestones"] as JArray)?.Values<string>()
                        .Contains(AvisoRevisaoPendente) == true;
                    revisao.RestaurarEstadoDoAviso(retomandoRevisao && !avisoPendente);
                    if (restaurarFila) DiagnosticarEtapa("rebuild review queue");
                    if (restaurarFila && !await revisao.RestaurarFilaCheckpoint(
                        cenario, versao, (JArray)visita["review"]["queue"],
                        (JArray)visita["review"]["completed"], vida.Token,
                        agruparPorNpc: (bool?)progresso["free_mode_unlocked"] == true))
                    {
                        if (contexto.Corresponde(versao))
                        {
                            contexto.Encerrar();
                            MissionManager.Instance?.EncerrarCenario();
                        }
                        throw new InvalidDataException("Não foi possível reconstruir os exercícios pendentes da revisão.");
                    }
                    ValidarConta();
                    if (associacaoFinal)
                    {
                        var banco = await ExerciseManager.Instance.LoadForPointAsync(perfil.Npc, associacao.Ponto,
                            contexto.Nivel, vida.Token);
                        ValidarConta();
                        if (!contexto.Permite(cenario, versao))
                            throw new OperationCanceledException();
                        var item = banco.Find(associacao.Ponto, contexto.Nivel, associacao.Ordem, TipoExercicio.Associacao);
                        if (item?.Exercise is not ExercicioAssociacao exercicio)
                        {
                            contexto.Encerrar();
                            MissionManager.Instance?.EncerrarCenario();
                            throw new InvalidDataException("A Associação do marco salvo não está disponível no catálogo.");
                        }
                        revisao.RegistrarAssociacao(exercicio, apresentador);
                    }
                    Func<Task> retomarRoteiro = null;
                    if (cenario == "Market" && !roteiro)
                        RestaurarCesta(visita);
                    if (roteiro)
                    {
                        if (cenario == "Market")
                            RestaurarMarketDuranteRoteiro(visita, versao);
                        DiagnosticarEtapa("validate and restore NPC script cursor");
                        retomarRoteiro = await ((IRoteiroNpcCheckpoint)apresentador).PrepararRetomada(visita, versao, vida.Token);
                        ValidarConta();
                    }
                    continuarMarco = async () =>
                    {
                        if (!SessaoCenario.Atual.Permite(cenario, versao))
                            return;
                        var log = DiagnosticoPoseVisitor("retomada", estado, dispositivo?.Revisao);
                        log?.Invoke($"antes da aplica??o: {selecao.ResumirPoseJogador()}; vers?o vinculada={contexto.Roteiro?.Id}");
                        if (permitePoseLivre)
                            AplicarPoseDaRetomada(selecao, poseLivre ? poseSalva : null, cenario, retomandoRevisao, log);
                        string depoisDaPose = log == null ? null : selecao.ResumirPoseJogador();
                        log?.Invoke($"ap?s aplica??o: {depoisDaPose}");
                        if (log != null && retomandoRevisao)
                            diagnosticoAberturaRevisao = () =>
                                RegistrarPoseAposFluxo(selecao, depoisDaPose, "abrir exerc?cio de revis?o", log);
                        if (retomarRoteiro != null)
                        {
                            bool conversaVisitorRV = ModoJogoManager.Instance is { ModoVR: true }
                                && cenario == "Visitor Center" && visita["next_exercise"] is not JObject;
                            visitaFalaRetomada = visita["line_key"]?.Type == JTokenType.String || conversaVisitorRV ? versao : 0;
                            try { await apresentador.ExecutarRoteiroRetomado(versao, retomarRoteiro); }
                            finally { if (visitaFalaRetomada == versao) visitaFalaRetomada = 0; }
                        }
                        else if (caminhoHome)
                        {
                            var familia = FindAnyObjectByType<FamiliaManager>();
                            if (familia == null)
                                throw new InvalidDataException("Família do Home indisponível.");
                            await familia.RetomarSaidaCheckpoint(versao);
                        }
                        else if (caminhoCollege && apresentador is SecretaryCollegeNPC secretaria)
                        {
                            var recepcao = FindAnyObjectByType<RecepcionistCollegeNPC>();
                            if (recepcao == null)
                                throw new InvalidDataException("Recepcionista do College indisponível.");
                            recepcao.RetomarAposAtendimentoCheckpoint(versao);
                            if (passo == CollegeAguardandoDocumento)
                                await secretaria.RetomarConsultaCheckpoint(versao);
                            else
                                recepcao.LiberarControlePlayer();
                        }
                        else if (caminhoAirport && apresentador is checkinNPC checkin)
                            checkin.RetomarCaminhoCheckpoint(versao, ultimaMissaoAirport);
                        else if (caminhoCityPark && apresentador is VisitorCenterNPC visitante)
                        {
                            await visitante.RetomarCaminhoCheckpoint(versao, vida.Token);
                            RegistrarPoseAposFluxo(selecao, depoisDaPose, "reativar trajeto", log);
                        }
                        else if (apresentador is RecepcionistHotelNPC hotel)
                            await hotel.RetomarMarcoCheckpoint(passo, versao);
                        else if (apresentador is CashierNPC caixa)
                            await caixa.RetomarRevisaoCheckpoint();
                        else
                        {
                            var execucao = revisao.ExecutarRevisaoEExibirModalFinal(apresentador);
                            RegistrarPoseAposFluxo(selecao, depoisDaPose, "iniciar revis?o", log);
                            await execucao;
                        }
                    };
                    if (final.modalMissoes != null)
                        final.modalMissoes.SetActive(true);
                    if (final.modalBarraProgressao != null)
                        final.modalBarraProgressao.SetActive(true);
                }
            }
            else
            {
                if (!contexto.Iniciar(versao) || !contexto.MostrarResultado(versao))
                    throw new InvalidOperationException("Não foi possível montar a fase de resultado.");
                visitaConcluida = (JObject)visita.DeepClone();
            }
        }

        DiagnosticarEtapa("restore evaluation, cycle, decisions and progress bar");
        gerenciador.RestaurarCheckpoint(progresso, visita?["exercises"] as JArray ?? new JArray(),
            fase == "progression_result" || visita == null, visita);
        if (visita == null)
        {
            gerenciador.AbrirSelecaoCenario();
#if UNITY_EDITOR
            if (estado["test_start_scenario_id"]?.Type == JTokenType.Integer
                && NomeCenario((int)estado["test_start_scenario_id"]) is string cenarioDeTeste)
            {
                continuarMarco = () =>
                {
                    ModoJogoManager.Instance?.DefinirModoUI(true);
                    return selecao.PrepararCenarioSelecionado(cenarioDeTeste);
                };
            }
#endif
        }
        else if (entradaAtiva)
            Debug.Log($"Checkpoint diagnóstico: retomada de entrada ativa em {cenarioSalvo}/{nivel}.", this);
        else if (fase == "scenario_intro")
        {
            if (!final.MostrarInicioCenario(cenarioSalvo))
                throw new InvalidDataException("A introdução do cenário não está ativa na hierarquia.");
        }
        else if (fase == "scenario_result"
            && (resultadoDinamico || gerenciador.ModoLivre || gerenciador.DeveExibirDecisaoDiretamente))
        {
            // O checkpoint antigo ainda não tem decisão. Finaliza após liberar a gravação.
            continuarMarco = () =>
            {
                if (contexto.Corresponde(versao)
                    && (resultadoDinamico || gerenciador.ModoLivre || gerenciador.DeveExibirDecisaoDiretamente))
                {
                    ModoJogoManager.Instance?.DefinirModoUI(true);
                    if (final.modalBarraProgressao != null)
                        final.modalBarraProgressao.SetActive(true);
                    gerenciador.FinalizarCenario();
                }
                return Task.CompletedTask;
            };
        }
        else if (!interno)
        {
            DiagnosticarEtapa("open scenario or progression result modal");
            final.RetomarResultadoCheckpoint(versao, fase, decisao);
        }
    }

    internal static bool EhResultadoDinamico(string fase, JObject visita) =>
        fase == "scenario_result" && (int?)visita?["script_format"] == 2;

    private static void RegistrarPoseAposFluxo(ModalSelecaoCenario selecao, string anterior, string etapa, Action<string> log)
    {
        if (log == null) return;
        string atual = selecao.ResumirPoseJogador();
        log($"ap?s {etapa}: {atual}; pose mudou desde a aplica??o={anterior != atual}");
    }

    private static string ResumoPose(JToken pose) =>
        pose is JObject objeto ? new JObject {
            ["anchor_key"] = objeto["anchor_key"]?.DeepClone(),
            ["position"] = objeto["position"]?.DeepClone(),
            ["yaw_deg"] = objeto["yaw_deg"]?.DeepClone(),
            ["camera_pitch_deg"] = objeto["camera_pitch_deg"]?.DeepClone()
        }.ToString(Newtonsoft.Json.Formatting.None) : "ausente";

    private Action<string> DiagnosticoPoseVisitor(string etapa, JObject estado, long? revisao) =>
        DiagnosticoPoseVisitor(etapa, (string)estado?["phase"], estado?["visit"] as JObject, revisao);

    private Action<string> DiagnosticoPoseVisitor(string etapa, string fase, JObject visita, long? revisao)
    {
        if ((int?)visita?["scenario_id"] != SessaoCenario.Id("Visitor Center")
            || (string)visita?["step_key"] is not (VisitorAguardandoParque or "visitor_center.review"))
            return null;
        string marco = ResumirVisita(fase, visita);
        return mensagem => Debug.Log($"[Checkpoint/Visitor pose] {etapa}; revision={revisao}; {marco}; {mensagem}", this);
    }

    internal static void AplicarPoseDaRetomada(ModalSelecaoCenario selecao, JObject pose, string cenario, bool revisao,
        Action<string> diagnostico)
    {
        static bool LerNumero(JToken token, float limite, out float valor)
        {
            valor = 0f;
            if (token == null || token.Type is not (JTokenType.Float or JTokenType.Integer)) return false;
            valor = (float)token;
            return Mathf.Abs(valor) <= limite;
        }
        if (pose?["position"] is JObject p
            && LerNumero(p["x"], 100000f, out float x) && LerNumero(p["y"], 100000f, out float y)
            && LerNumero(p["z"], 100000f, out float z) && LerNumero(pose["yaw_deg"], 360f, out float yaw)
            && LerNumero(pose["camera_pitch_deg"], 90f, out float pitch))
        {
            var posicao = new Vector3(x, y, z);
            if (PoseDentroDoCenario(selecao, cenario, posicao, diagnostico)
                && selecao.RestaurarPoseSegura(posicao, yaw, pitch, diagnostico))
            {
                diagnostico?.Invoke("pose livre aplicada");
                return;
            }
        }
        else
            diagnostico?.Invoke(pose == null ? "sem ?ncora livre no checkpoint" : "coordenadas ou ?ngulos inv?lidos");

        if (revisao && cenario == "Visitor Center")
        {
            var visitante = FindAnyObjectByType<VisitorCenterNPC>();
            var parque = visitante != null ? visitante.pontoChegadaCityPark : null;
            if (parque != null && selecao.RestaurarPertoDaReferencia(parque, diagnostico))
            {
                diagnostico?.Invoke("refer?ncia segura do parque aplicada");
                return;
            }
            diagnostico?.Invoke(parque == null ? "refer?ncia do parque indispon?vel" : "nenhum ponto seguro junto ao parque");
        }
        diagnostico?.Invoke("mantida a posi??o de entrada do cen?rio");
        if (pose != null)
            Debug.LogWarning("Checkpoint: posição livre indisponível ou obstruída. Usando referência segura do cenário.");
    }

    internal static bool TemEntradaAtiva(JObject estado, string prefixo)
    {
        if (prefixo == null || estado["visit"] is not JObject visita || visita["missions"] is not JArray missoes
            || visita["exercises"] is not JArray exercicios || exercicios.Count != 0 || visita["npc_key"] != null)
            return false;
        string fase = (string)estado["phase"];
        string passo = (string)visita["step_key"];
        if (fase == "scenario_active")
            return passo == InicioEfetivo && (string)estado["pose"]?["anchor_key"] == prefixo + ".entrance";
        return fase == "scenario_intro" && passo == "scenario.intro"
            && missoes.Any(m => (string)m["status"] == "completed" || (m["satisfied_events"] as JArray)?.Count > 0);
    }

    private static void RestaurarCesta(JObject visita)
    {
        if (MissionManager.Instance?.MissaoConcluida("pegar_cesta") != true) return;
        string marco = ((JArray)visita["milestones"]).Values<string>()
            .FirstOrDefault(m => m.StartsWith("market.basket.", StringComparison.Ordinal));
        FindAnyObjectByType<RaioCentralInteracao>()?.RestaurarCestaColetada(marco);
    }

    private void RestaurarMarketDuranteRoteiro(JObject visita, int versao)
    {
        var jogo = GameProgress.Instance;
        var missoes = MissionManager.Instance;
        if (jogo == null || missoes == null)
            throw new InvalidDataException("O estado de Market não está disponível.");

        jogo.ReiniciarMarket();
        RestaurarCesta(visita);
        jogo.falouAtendente = missoes.InicioRegistradoCheckpoint("conversa_encerrada", "shelf_npc");
        jogo.falouPadaria = missoes.InicioRegistradoCheckpoint("conversa_encerrada", "bakery_npc");
        if (jogo.falouAtendente)
            FindAnyObjectByType<ShelfNPC>()?.MarcarAtendimentoRestaurado(versao);
        if (jogo.falouPadaria)
            FindAnyObjectByType<BakeryNPC>()?.MarcarAtendimentoRestaurado(versao);

        bool produtosConcluidos = missoes.MissaoConcluida("interagir_produtos");
        if (!produtosConcluidos && !missoes.MissaoAtiva("interagir_produtos"))
            return;
        var inventarios = ((JArray)visita["milestones"]).Values<string>()
            .Where(m => m.StartsWith("market.inventory.", StringComparison.Ordinal)).ToArray();
        int? mascara = null;
        if (inventarios.Length == 1 && int.TryParse(inventarios[0].Substring("market.inventory.".Length), out int valor))
            mascara = valor;
        if ((!produtosConcluidos && !mascara.HasValue) || inventarios.Length > 1
            || ProdutoManager.Instance?.RestaurarInventarioCheckpoint((string)visita["level"], mascara) != true)
            throw new InvalidDataException("O inventário do corredor não corresponde ao checkpoint.");
    }

    private static bool NivelValido(string nivel) =>
        nivel == "A1" || nivel == "A1-A2" || nivel == "A2" || nivel == "A2-B1" || nivel == "B1";
}
