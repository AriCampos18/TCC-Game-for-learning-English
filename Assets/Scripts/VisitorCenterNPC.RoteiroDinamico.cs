using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public partial class VisitorCenterNPC
{
    private bool roteiroDinamicoEmTeste, chegouAoParqueEmTeste, parqueConcluidoEmTeste;
    private int ultimaVisitaDinamicaEmTeste;

    internal async Task ExecutarPilotoComDiagnostico()
    {
        var checkpoint = CheckpointDinamicoEditor.Ativo;
        if (checkpoint == null || roteiroDinamicoEmTeste || ultimaVisitaDinamicaEmTeste == SessaoCenario.Atual.Versao)
            return;
        // Reserve the input before the first network await.
        int visita = SessaoCenario.Atual.Versao;
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(checkpoint.Token, destroyCancellationToken);
        try
        {
            if (!reservandoPiloto)
            {
                reservandoPiloto = true;
                try { await ExecutarDinamicoEmTeste(null, linked.Token, checkpoint); }
                finally { reservandoPiloto = false; }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception erro)
        {
            if (this != null && SessaoCenario.Atual.Corresponde(visita))
                CheckpointJogo.DiagnosticarFalha("Visitor Center dynamic pilot", erro, this);
        }
    }

    private bool reservandoPiloto;

    internal async Task<AvaliacaoRoteiroDinamico> ExecutarDinamicoPersistenteEmTeste(
        string backend, SessionManager sessao, Guid visita, long versao, string digest,
        CancellationToken cancelamento = default)
    {
        if (!SessaoCenario.Atual.Permite(Cenario, SessaoCenario.Atual.Versao))
            throw new InvalidOperationException("Inicialize o Visitor Center no fixture antes de abrir o checkpoint.");
        var checkpoint = await CheckpointDinamicoEditor.Abrir(backend, sessao, visita, versao, digest, cancelamento);
        return await ExecutarDinamicoEmTeste(null, cancelamento, checkpoint);
    }

    internal static void RestaurarPoseDinamicaEmTeste(ModalSelecaoCenario selecao, JObject snapshot,
        Action<string> diagnostico)
    {
        if (CheckpointJogo.Instance != null || selecao == null || snapshot == null)
            throw new InvalidOperationException("A pose dinamica exige uma retomada isolada.");

        string cursor = (string)snapshot["cursor"];
        if (cursor is not ("visitor.park.arrive" or "visitor.park.dwell" or "visitor.arrival_association" or "visitor.review"))
            throw new InvalidOperationException("A pose livre nao se aplica a este marco.");

        var pose = snapshot["pose"] as JObject;
        if ((string)pose?["anchor_key"] != "visitor_center.free")
            pose = null;
        bool noParque = cursor is "visitor.park.dwell" or "visitor.arrival_association" or "visitor.review";
        CheckpointJogo.AplicarPoseDaRetomada(selecao, pose, "Visitor Center", noParque, diagnostico);
    }

    // Explicit fixture entry point. The login, NPC interaction and checkpoint flows never call it.
    internal async Task<AvaliacaoRoteiroDinamico> ExecutarDinamicoEmTeste(JObject manifesto,
        CancellationToken cancelamento = default, CheckpointDinamicoEditor checkpoint = null)
    {
        var sessao = SessaoCenario.Atual;
        int visita = sessao.Versao;
        if (CheckpointJogo.Instance != null || !sessao.Permite(Cenario, visita)
            || sessao.Roteiro != null || roteiroDinamicoEmTeste || ultimaVisitaDinamicaEmTeste == visita)
            throw new InvalidOperationException("O roteiro dinamico exige uma nova visita isolada do Visitor Center.");

        string nivel = sessao.Nivel;
        if (checkpoint != null && checkpoint.Estado == null)
        {
            var inicio = new JObject { ["kind"] = "start" };
            if (nivel != "A1") inicio["greeting"] = cumprimento;
            await checkpoint.Registrar(inicio, cancelamento, aguardarServidor: !checkpoint.TemManifesto);
        }
        var recuperado = checkpoint?.Estado;
        var snapshot = recuperado?["snapshot"] as JObject;
        string cursor = (string)snapshot?["cursor"];
        var marcos = snapshot?["missions"] as JObject;
        bool conversaConcluida = (bool?)marcos?["conversation"] == true;
        var roteiro = RoteiroDinamico.ParaTesteVisitorA1((recuperado?["manifest"] as JObject) ?? manifesto,
            (string)recuperado?["script_digest"]);
        var avaliacao = recuperado == null ? roteiro.CriarAvaliacaoEmTeste()
            : AvaliacaoRoteiroDinamico.RestaurarEmTeste(roteiro, recuperado);
        var missoes = MissionManager.Instance;
        var revisao = RevisaoManager.Instance;
        var final = GerenciadorProgressao.Instance != null ? GerenciadorProgressao.Instance.modalFinalManager : null;
        if (recuperado != null && (cursor == null || CheckpointDinamicoEditor.RevisaoProntaParaFinalizar(snapshot)))
        {
            if (final == null) throw new InvalidOperationException("Modal final indisponivel.");
            checkpoint.Ativar();
            await checkpoint.ContinuarTrilha(cancelamento);
            ultimaVisitaDinamicaEmTeste = visita;
            return avaliacao;
        }
        string chegada = MissoesVisitorCenter.ChaveChegada(nivel);
        string primeiraMissao = MissoesVisitorCenter.Criar(nivel).Definicoes[0].mission_key;
        var eventos = MissoesVisitorCenter.EventosDoRoteiro(nivel).ToArray();
        string saudacao = (string)snapshot?["greeting"] ?? cumprimento;
        if (missoes == null || !missoes.UsaCatalogoVisitorCenter
            || (!missoes.MissaoAtiva(primeiraMissao) && !missoes.MissaoConcluida(primeiraMissao))
            || revisao == null || final == null || pontoChegadaCityPark == null || marcadorCityPark == null
            || movimentoPlayer == null || modalExercicio == null || modalLegenda == null
            || backendManager == null || audioSource == null)
            throw new InvalidOperationException("A cena de teste precisa de uma visita inicializada e dos apresentadores reais.");

        void ValidarTeste()
        {
            cancelamento.ThrowIfCancellationRequested();
            ValidarVisita(visita);
            if (CheckpointJogo.Instance != null)
                throw new OperationCanceledException("A visita isolada foi substituida por uma sessao com checkpoint.");
        }

        void Barra()
        {
            if (this == null || cancelamento.IsCancellationRequested || CheckpointJogo.Instance != null
                || !sessao.Permite(Cenario, visita)) return;
            ProgressoNivelManager.Instance?.AtualizarVisual(checkpoint?.Aproveitamento(avaliacao)
                ?? avaliacao.Aproveitamento(nivel, false, 0f));
        }

        async Task Aguardar(Func<bool> condicao)
        {
            while (!condicao())
            {
                ValidarTeste();
                await Awaitable.NextFrameAsync();
            }
            ValidarTeste();
        }

        var acoes = new Dictionary<string, Func<Task>>
        {
            ["action.conversation.finished"] = () =>
            {
                ValidarTeste();
                Emitir("conversa_encerrada", NpcKey);
                if (!missoes.MissaoAtiva(chegada) && !missoes.MissaoConcluida(chegada))
                    throw new InvalidOperationException("As dependencias da missao do parque nao foram satisfeitas.");
                if (checkpoint == null) conversaConcluida = true;
                return Task.CompletedTask;
            },
            ["visitor.park.release"] = () =>
            {
                ValidarTeste();
                LiberarChegadaCityPark();
                if (!aguardandoChegadaCityPark) throw new InvalidOperationException("O trajeto nao foi liberado.");
                if (checkpoint == null)
                {
                    GameProgress.EstaEmDialogo = false;
                    LiberarControlePlayer();
                }
                return Task.CompletedTask;
            },
            ["visitor.park.arrive"] = () => Aguardar(() => chegouAoParqueEmTeste),
            ["visitor.park.dwell"] = async () =>
            {
                await Aguardar(() => parqueConcluidoEmTeste && missoes.MissaoConcluida(chegada));
                GameProgress.EstaEmDialogo = true;
                TravarControlePlayer();
            },
            ["visitor.review"] = async () =>
            {
                ValidarTeste();
                if (!avaliacao.TodosEncerrados) throw new InvalidOperationException("Ainda ha exercicios pendentes.");
                await revisao.ApresentarRevisaoDinamicaEmTeste(this, modalExercicio, modalLegenda,
                    avaliacao, Barra, cancelamento, checkpoint);
                ValidarTeste();
                if (!avaliacao.RevisaoConcluida)
                    throw new InvalidOperationException("A revisao precisa terminar antes do resultado.");
                GameProgress.EstaEmDialogo = false;
                if (checkpoint == null) final.MostrarResultadoDinamicoEmTeste(visita);
            }
        };

        foreach (var evento in eventos)
            acoes.Add(evento.Id, () =>
            {
                ValidarTeste();
                Emitir(evento.Tipo, evento.Alvo);
                return Task.CompletedTask;
            });

        ValidarTeste();
        using var vidaRoteiro = checkpoint == null ? null :
            CancellationTokenSource.CreateLinkedTokenSource(cancelamento, checkpoint.Token);
        if (vidaRoteiro != null)
        {
            cancelamento = vidaRoteiro.Token;
            checkpoint.Ativar();
        }
        await ExecutarRoteiroRetomado(visita, async () =>
        {
            roteiroDinamicoEmTeste = true;
            chegouAoParqueEmTeste = parqueConcluidoEmTeste = false;
            try
            {
                nivelAtual = nivel;
                AoIniciarInteracao();
                foreach (var evento in eventos)
                    if ((bool?)marcos?[evento.Id] == true)
                        await acoes[evento.Id]();
                bool emTrajeto = (bool?)marcos?["park_released"] == true;
                if (conversaConcluida) await acoes["action.conversation.finished"]();
                if (emTrajeto && (bool?)marcos?["park_completed"] != true)
                    await acoes["visitor.park.release"]();
                if ((bool?)marcos?["park_completed"] == true)
                    Emitir("permanencia_confirmada", MissoesVisitorCenter.CityPark);
                GameProgress.EstaEmDialogo = !emTrajeto || (bool?)marcos?["park_completed"] == true;
                if (GameProgress.EstaEmDialogo) TravarControlePlayer();
                else LiberarControlePlayer();
                var selecao = FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include);
                if (emTrajeto)
                    RestaurarPoseDinamicaEmTeste(selecao, snapshot, null);
                if (!emTrajeto && snapshot != null && selecao != null)
                    selecao.PosicionarJuntoAoNpcCheckpoint(this);
                if (!emTrajeto && EnquadrarAoIniciarInteracao)
                {
                    if (!ModoVR) FocarNPCNoDesktop();
                    await VirarParaPlayer();
                }
                ValidarTeste();
                revisao.IniciarCenario(Cenario);
                Barra();

                await roteiro.ExecutarEmTeste((_, texto) => { ValidarTeste(); return ApresentarTexto(texto.Replace("{{greeting}}", saudacao ?? "")); },
                    async (id, tipo, modelo) =>
                    {
                        ValidarTeste();
                        bool registrado = false;
                        await ApresentarExercicioVisitor(tipo, modelo, correto =>
                        {
                            if (!avaliacao.RegistrarResultadoApresentado(id, correto, false, ultimaFraseDita)) return;
                            registrado = true;
                            Barra();
                        }, cancelamento, checkpoint == null ? null :
                            painel => painel.ConfigurarCheckpointDinamico(checkpoint, id, "normal", cancelamento));
                        if (!registrado) throw new InvalidOperationException("O exercicio terminou sem resultado: " + id);
                    }, acoes, cancelamento, cursor, checkpoint == null ? null : async id =>
                    {
                        if (id == "visitor.review")
                        {
                            await checkpoint.ContinuarTrilha(cancelamento);
                            return;
                        }
                        if ((string)checkpoint.Estado?["snapshot"]?["cursor"] == id)
                            await checkpoint.Registrar(new JObject { ["kind"] = "advance", ["step_id"] = id }, cancelamento);
                        if (id == "action.conversation.finished") conversaConcluida = true;
                        if (id == "visitor.park.release")
                        {
                            GameProgress.EstaEmDialogo = false;
                            LiberarControlePlayer();
                        }
                        if (id is "visitor.park.release" or "visitor.park.arrive" or "visitor.park.dwell"
                            or "visitor.arrival_association")
                            await checkpoint.SalvarManual(cancelamento, reprocessarPendente: false);
                    });
            }
            finally
            {
                roteiroDinamicoEmTeste = false;
                if (this != null && sessao.Corresponde(visita))
                {
                    aguardandoChegadaCityPark = false;
                    FecharAvisoCityPark();
                    if (marcadorCityPark != null) marcadorCityPark.SetActive(false);
                    if (modalLegenda != null) modalLegenda.SetActive(false);
                    if (textoPularDialogo != null) textoPularDialogo.gameObject.SetActive(false);
                    if (sessao.EmJogo)
                    {
                        if (modalExercicio != null) modalExercicio.Fechar();
                        GameProgress.EstaEmDialogo = false;
                        LiberarControlePlayer();
                    }
                }
            }
        }, atendimentoConcluido: () => conversaConcluida);
        ultimaVisitaDinamicaEmTeste = visita;
        return avaliacao;
    }
}

// An explicit Editor fixture. The normal login/save path never opens it.
internal sealed class CheckpointDinamicoEditor
{
    internal static CheckpointDinamicoEditor Ativo { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void LimparSessaoEditor()
    {
        Ativo?.vida.Cancel();
        Ativo = null;
    }
    private readonly SessionManager sessao;
    private readonly CancellationTokenSource vida = new();
    private readonly CheckpointApi api;
    private readonly CheckpointLocal arquivo;
    private readonly CheckpointDispositivo local;
    private readonly string visita, digest, escritor, baseLegada;
    private readonly long versao;
    private bool publicado;
    private string admissao;
    private readonly SemaphoreSlim fila = new(1, 1);
    private bool encerrando;
    private readonly SemaphoreSlim envioRemoto = new(1, 1);
    private JObject manifesto;
    private JObject progressoInicial;
    private Task envioEmSegundoPlano;
    private bool sincronizacaoBloqueada;
    private JObject tentativaRemotaEmAberto;
    internal Task AguardarRenovacaoDoAtendimento(CancellationToken cancelamento) =>
        sessao.AguardarRenovacaoEmAndamento(cancelamento);

    internal bool CorrespondeAoAtendimentoAtual()
    {
        var atual = SessaoCenario.Atual;
        var autenticacao = AuthenticationUIController.Instance;
        return Ativo == this && !vida.IsCancellationRequested && !encerrando
            && autenticacao != null && autenticacao.Session == sessao && sessao.AuthenticatedUserId == local.Conta
            && atual.EmJogo && !atual.Bloqueada
            && (int?)manifesto?["scenario_id"] == SessaoCenario.Id(atual.Nome)
            && (string)manifesto?["level"] == atual.Nivel;
    }

    internal string Status { get; private set; } = "Ainda não há ponto seguro para salvar";
    internal bool TemManifesto => manifesto != null;
    private bool TemFila => local.EventosDinamicos?.Count > 0;

    internal JObject Estado => ProjetarEstado();
    internal JObject Manifesto => manifesto;
    internal bool Hotel => (int?)manifesto?["scenario_id"] == 4;
    internal bool Loja => (int?)manifesto?["scenario_id"] == 3;
    internal bool Restaurant => (int?)manifesto?["scenario_id"] == 7;
    internal bool Market => (int?)manifesto?["scenario_id"] == 1;
    internal bool Home => (int?)manifesto?["scenario_id"] == 5;
    internal bool Airport => (int?)manifesto?["scenario_id"] == 2;
    internal bool College => (int?)manifesto?["scenario_id"] == 8;
    private JToken baseDoCursor, eventoDoCursor, manifestoDoCursor;
    private string atorDoCursor;
    internal string AtorMultiplosNpcs
    {
        get
        {
            var confirmado = local.Pendente != null ? local.MarcoAnterior : local.Atual;
            var ultimo = local.EventosDinamicos.LastOrDefault();
            if (!ReferenceEquals(confirmado, baseDoCursor) || !ReferenceEquals(ultimo, eventoDoCursor)
                || !ReferenceEquals(manifesto, manifestoDoCursor))
            {
                var estado = Estado;
                string cursor = (string)estado?["snapshot"]?["cursor"];
                atorDoCursor = estado == null ? (string)((JArray)manifesto["steps"])[0]["npc"]
                    : (string)((JArray)manifesto["steps"]).FirstOrDefault(p => (string)p["step_id"] == cursor)?["npc"];
                baseDoCursor = confirmado;
                eventoDoCursor = ultimo;
                manifestoDoCursor = manifesto;
            }
            return atorDoCursor;
        }
    }
    internal string EtapaRevisao => RevisaoDoCenario((int?)manifesto?["scenario_id"] ?? 6);

    private static string RevisaoDoCenario(int cenario) => cenario switch
    {
        1 => "market.review", 2 => "airport.review", 3 => "clothing.review", 4 => "hotel.review",
        5 => "home.review", 7 => "restaurant.review", 8 => "college.review", _ => "visitor.review"
    };

    internal static Func<string, string> ContextoHotel(JObject estado)
    {
        string saudacao = (string)estado["greeting"];
        string data = (string)estado["checkout_date"];
        var (periodo, ingles) = saudacao switch
        {
            "Good morning!" => ("de manhã", "this morning"),
            "Good afternoon!" => ("a tarde", "this afternoon"),
            "Good evening!" => ("a noite", "tonight"),
            _ => throw new InvalidDataException("Saudação da visita inválida.")
        };
        if (string.IsNullOrWhiteSpace(data))
            throw new InvalidDataException("Data de checkout ausente.");
        return texto => texto?.Replace("{{greeting}}", saudacao).Replace("{{checkout_date}}", data)
            .Replace("{{periodo}}", periodo).Replace("{{periodo_ing}}", ingles);
    }
    internal bool Pendente => local.Pendente != null || TemFila;
    internal CancellationToken Token => vida.Token;

    internal float Aproveitamento(AvaliacaoRoteiroDinamico avaliacao)
    {
        var anteriores = progressoInicial?["evaluation"]?["completed"] as JArray;
        float soma = anteriores?.Sum(v => GerenciadorProgressao.Fracao((int)v["correct"], (int)v["graded"])) ?? 0f;
        if (anteriores == null && (progressoInicial?["completed_visit_ids"] as JArray)?.Count == 1
            && progressoInicial["cycle_totals"] is JObject totais)
            soma = GerenciadorProgressao.Fracao((int)totais["correct"], (int)totais["graded"]);
        bool extra = (bool?)progressoInicial?["extra_pending"] == true
            || (bool?)progressoInicial?["free_mode_unlocked"] == true;
        return avaliacao.Aproveitamento((string)manifesto?["level"] ?? "A1", extra, soma);
    }

    internal async Task ContinuarTrilha(CancellationToken ct)
    {
        var autenticacao = AuthenticationUIController.Instance;
        if (autenticacao == null)
            throw new InvalidOperationException("Sessao de autenticacao indisponivel.");
        var painel = VinculosModaisTcc.Painel(autenticacao.gameObject, "ModalErroAviso");
        long revisaoConfirmada;
        try
        {
            // The ordered queue can already be draining in the background.
            // Acquiring its semaphore is not a network request or a save failure.
            revisaoConfirmada = await SincronizarConclusao(ct);
        }
        catch (Exception erro) when (!ct.IsCancellationRequested)
        {
            CheckpointJogo.DiagnosticarFalha("dynamic result sync", erro, autenticacao);
            string mensagem = erro is CheckpointApiException apiErro && apiErro.Status == 401
                ? "Sign in again to sync the result."
                : "Result not confirmed.\nLocal progress was preserved.";
            AvisoCompacto.AbrirNoPainel(painel, mensagem, inferior: true);
            throw;
        }
        var resultado = await CheckpointJogo.Conectar(autenticacao,
            (escritor, revisaoConfirmada, local.Geracao, local.Vinculo));
        if (resultado != CheckpointJogo.ResultadoConexao.Sucesso)
            throw new IOException("Resultado salvo. Entre novamente para continuar a trilha.");
        Ativo = null;
        if (CheckpointJogo.Instance.RetomadaInterna)
            await CheckpointJogo.Instance.ContinuarMarcoDepoisDoLogin();
        else
            ModoJogoManager.Instance?.DefinirModoUI(true);
        vida.Cancel();
    }

    private async Task<long> SincronizarConclusao(CancellationToken ct)
    {
        var snapshot = Estado?["snapshot"] as JObject;
        if (Hotel || Loja || College || Airport || Home || Market || Restaurant ? RevisaoDeCenarioPronta(snapshot) : RevisaoProntaParaFinalizar(snapshot))
            await Registrar(new JObject { ["kind"] = "advance", ["step_id"] = EtapaRevisao }, ct);
        Debug.Log("[Roteiro dinamico] Sincronizando a conclusão da revisão.");
        await Sincronizar(ct);
        var recibo = await api.SalvarDinamicoEmTeste(visita, new JObject
        {
            ["event"] = new JObject { ["kind"] = "progression_handoff" },
            ["visit_id"] = visita, ["version"] = versao, ["base_revision"] = local.Revisao,
            ["save_id"] = Guid.NewGuid().ToString(), ["writer_id"] = escritor,
            ["writer_epoch"] = local.Geracao, ["checkpoint_binding"] = local.Vinculo
        }, ct, publicado);
        Debug.Log("[Roteiro dinamico] Resultado confirmado. Abrindo a progressão.");
        return (long?)recibo["revision"] ?? throw new InvalidDataException("Recibo de conclusão sem revisão.");
    }

    internal bool RevisaoDeCenarioPronta(JObject snapshot) =>
        (string)snapshot?["cursor"] == EtapaRevisao
        && snapshot["results"] is JObject resultados && resultados.Count == (int?)snapshot["planned"]
        && snapshot["review"] is JArray fila && JToken.DeepEquals(fila, snapshot["review_done"])
        && (!Market || ((bool?)snapshot["missions"]?["market.basket"] == true
            && (bool?)snapshot["missions"]?["market.bag"] == true))
        && (!Airport || ((bool?)snapshot["missions"]?["airport.gate.reached"] == true
            && (!(manifesto["steps"] as JArray).Any(e => (string)e["step_id"] == "airport.card.available")
                || (bool?)snapshot["missions"]?["airport.card.read"] == true)))
        && (!College || !(manifesto["steps"] as JArray).Any(e => (string)e["step_id"] == "college.document.offer")
            || (bool?)snapshot["missions"]?["college.document.read"] == true)
        && (!Loja || (bool?)snapshot["missions"]?["clothing.fitting.complete"] == true)
        && (manifesto["steps"] as JArray).Where(e => (string)e["kind"] == "action"
                && (string)e["step_id"] != EtapaRevisao && (string)e["step_id"] != "market.shop")
            .All(e => (bool?)snapshot["missions"]?[(string)e["step_id"]] == true);

    internal static bool RevisaoProntaParaFinalizar(JObject snapshot)
    {
        return (string)snapshot?["cursor"] == "visitor.review"
            && snapshot["results"] is JObject resultados && resultados.Count == (int?)snapshot["planned"]
            && snapshot["review"] is JArray fila && snapshot["review_done"] is JArray concluida
            && JToken.DeepEquals(fila, concluida)
            && snapshot["missions"] is JObject missoes
            && new[] { "conversation", "park_released", "park_arrived", "park_completed" }
                .All(marco => (bool?)missoes[marco] == true);
    }

    internal void Ativar()
    {
        if (Ativo != null && Ativo != this)
            throw new InvalidOperationException("Outra visita de teste possui o checkpoint.");
        Ativo = this;
        AtualizarStatus();
        if (TemFila) SolicitarSincronizacao();
    }

    internal async Task SalvarManual(CancellationToken ct, bool reprocessarPendente)
    {
        await fila.WaitAsync(ct);
        try { if (local.Atual != null) await Gravar(); }
        finally { fila.Release(); }
        var snapshot = Estado?["snapshot"] as JObject;
        string cursor = (string)snapshot?["cursor"];
        if (cursor is "visitor.park.arrive" or "visitor.park.dwell" or "visitor.arrival_association" or "visitor.review"
            or "college.secretary.start" or "college.document.wait" or "college.review"
            or "airport.checkin.start" or "airport.gate.wait" or "airport.review"
            || Home && FamiliaManager.PassoComPoseLivre(cursor, (string)manifesto["level"])
            || Market && RoteiroMarketDinamico.PassoComPoseLivre(cursor)
            || Restaurant && RestaurantWaiterNPC.PassoLivreRestaurant(cursor))
        {
            var selecao = UnityEngine.Object.FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include);
            var pose = CheckpointJogo.PoseLivre(selecao, Restaurant ? "Restaurant" : Market ? "Market" : Home ? "Home" : Airport ? "Airport" : College ? "College" : "Visitor Center");
            if (pose != null && !JToken.DeepEquals(pose, snapshot["pose"]))
                await Registrar(new JObject { ["kind"] = "pose", ["step_id"] = cursor, ["pose"] = pose }, ct);
        }
        if (reprocessarPendente) await Sincronizar(ct);
    }

    internal async Task SalvarOuSair(bool sair)
    {
        if (encerrando) return;
        encerrando = sair;
        try
        {
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            try { await SalvarManual(limite.Token, reprocessarPendente: sair); }
            catch (Exception e) when (sair && (e is System.Net.Http.HttpRequestException
                || e is OperationCanceledException || e is CheckpointApiException))
            {
                await Gravar();
            }
            if (!sair) return;
            vida.Cancel();
            using var prazoLogout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var resultado = await sessao.LogoutCheckpointAsync(prazoLogout.Token);
            if (!resultado.IsSuccess && resultado.Error?.Type == AuthenticationFailureType.Storage)
                throw new IOException("Falha ao limpar o login.");
            Ativo = null;
            SessaoCenario.Atual.Encerrar();
            DadosJogador.nivelUsuario = null;
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
        catch (Exception erro) { CheckpointJogo.DiagnosticarFalha("dynamic checkpoint save/logout", erro, null); }
        finally { encerrando = false; }
    }

    internal async Task<bool> Tentar(string step, string fase, JToken resposta, CancellationToken ct, Action<string> mostrarFeedback = null)
    {
        if (resposta is JObject audio && (string)audio["wav_base64"] is string wav && wav.Length > 1_400_000)
            throw new InvalidDataException("A gravacao excede o limite de envio.");
        var passo = (manifesto?["steps"] as JArray)?.OfType<JObject>().FirstOrDefault(item => (string)item["step_id"] == step);
        var exercicio = passo?["exercise"] as JObject ?? throw new InvalidDataException("Exercicio fora do manifesto.");
        if (Hotel)
            exercicio = RoteiroDinamico.AplicarContexto(exercicio, ContextoHotel((JObject)Estado["snapshot"]));
        else if (Market)
        {
            var snapshot = (JObject)Estado["snapshot"];
            exercicio = RoteiroDinamico.AplicarContexto(exercicio, texto => RoteiroMarketDinamico.Contextualizar(texto, snapshot));
        }
        else if (Restaurant)
        {
            var saudacao = (string)Estado["snapshot"]["greeting"];
            exercicio = RoteiroDinamico.AplicarContexto(exercicio, texto => texto.Replace("{{greeting}}", saudacao));
        }
        bool? localmente = AvaliarObjetivo(exercicio, resposta);
        var evento = new JObject
        {
            ["kind"] = "attempt", ["attempt_id"] = Guid.NewGuid().ToString(), ["step_id"] = step,
            ["phase"] = fase, ["answer"] = resposta.DeepClone()
        };
        if (!localmente.HasValue)
        {
            if (tentativaRemotaEmAberto != null)
            {
                evento["attempt_id"] = tentativaRemotaEmAberto["attempt_id"].DeepClone();
                if (!JToken.DeepEquals(tentativaRemotaEmAberto, evento))
                    throw new InvalidOperationException("Confirme a resposta original antes de enviar outra.");
            }
            tentativaRemotaEmAberto = evento;
        }
        var tempoSpeaking = resposta is JObject gravacao && gravacao["wav_base64"] != null
            ? System.Diagnostics.Stopwatch.StartNew() : null;
        JObject confirmado;
        try
        {
            confirmado = await Registrar(evento, ct, correto: localmente, aguardarServidor: !localmente.HasValue);
        }
        finally
        {
            if (tempoSpeaking != null)
                Debug.Log($"[Piloto Speaking] fase={fase}; etapa={step}; fila, envio e recibo_ms={tempoSpeaking.ElapsedMilliseconds}.");
        }
        if (localmente.HasValue) return localmente.Value;
        var confirmada = ObterTentativaConfirmada(confirmado, (string)evento["attempt_id"]);
        if (confirmada == null)
            throw new InvalidDataException("Tentativa sem confirmacao no checkpoint.");
        tentativaRemotaEmAberto = null;
        if (ultimoFeedbackTentativa.Id == (string)evento["attempt_id"])
        {
            mostrarFeedback?.Invoke(ultimoFeedbackTentativa.Texto);
            ultimoFeedbackTentativa = default;
        }
        return (bool)confirmada["correct"];
    }

    private static JToken ObterTentativaConfirmada(JObject estado, string id)
    {
        var ultima = estado?["last_attempt"];
        if (ultima is JObject && (string)ultima["attempt_id"] == id) return ultima;
        return (estado?["attempts"] as JArray)?.FirstOrDefault(t => (string)t["attempt_id"] == id);
    }

    internal int TentativasRestantes(string step, string fase)
    {
        int usadas = 0;
        if (Estado?["attempts"] is JArray tentativas)
            foreach (var tentativa in tentativas)
                if ((string)tentativa["phase"] == fase && (string)tentativa["step_id"] == step)
                    usadas++;
        return 3 - usadas;
    }

    private CheckpointDinamicoEditor(CheckpointApi api, CheckpointLocal arquivo, CheckpointDispositivo local,
        string visita, long versao, string digest, string escritor, string baseLegada, SessionManager sessao)
    {
        this.api = api;
        this.arquivo = arquivo;
        this.local = local;
        this.visita = visita;
        this.versao = versao;
        this.digest = digest;
        this.escritor = escritor;
        this.baseLegada = baseLegada;
        this.sessao = sessao;
    }

    internal static async Task<CheckpointDinamicoEditor> Abrir(string backend, SessionManager sessao,
        Guid visitaId, long versao, string digest, CancellationToken ct, JObject manifesto = null, JObject inicial = null,
        bool publicado = false, CheckpointJogo anterior = null)
    {
        if ((CheckpointJogo.Instance != null && CheckpointJogo.Instance != anterior)
            || !Uri.TryCreate(backend, UriKind.Absolute, out var url)
            || (!publicado && !url.IsLoopback) || url.Scheme is not ("http" or "https")
            || sessao.AuthenticatedUserId is not int conta || visitaId == Guid.Empty)
            throw new InvalidOperationException("O checkpoint dinamico exige um ambiente de teste local.");

        string visita = visitaId.ToString();
        var api = new CheckpointApi(backend, sessao, conta);
        var resposta = inicial ?? await api.LerDinamicoEmTeste(visita, ct, publicado);
        var remoto = (inicial?["game"] as JObject) ?? await api.Estado(ct);
        var estado = resposta["state"] as JObject;
        long revisao = (long)remoto["revision"];
        long geracao = (long)remoto["writer_epoch"];
        string vinculo = (string)remoto["checkpoint_binding"];
        if (estado != null)
        {
            if ((long)estado["revision"] != revisao)
                throw new InvalidDataException("A revisao do checkpoint mudou durante a leitura.");
            versao = (long)estado["script_version_id"];
            digest = (string)estado["script_digest"];
        }

        var arquivo = new CheckpointLocal(Application.persistentDataPath, conta, api.Ambiente);
        var local = await Task.Run(arquivo.Ler, ct);
        var pendente = local?.Pendente;
        var eventos = local?.EventosDinamicos;
        bool recuperouFila = eventos?.Count > 0;
        if (recuperouFila)
        {
            long confirmados = revisao - local.Revisao;
            if (local.Vinculo != vinculo || local.Geracao != geracao || pendente != null
                || eventos.Any(item => (string)item["visit_id"] != visita || (long?)item["version"] != versao
                    || (string)item["digest"] != digest)
                || confirmados < 0 || confirmados > eventos.Count
                || (confirmados > 0 && (string)estado?["last_save_id"] != (string)eventos[(int)confirmados - 1]["save_id"]))
                throw new InvalidDataException("Fila dinamica conflitante. Arquivo local preservado.");
            if (confirmados > 0)
            {
                bool divergente = ResultadoDivergente(eventos[(int)confirmados - 1], estado);
                for (int i = 0; i < confirmados; i++) eventos.RemoveAt(0);
                if (divergente) ArquivarPrevisoes(local);
            }
        }
        if (estado == null && pendente != null && (string)pendente.Estado["visit_id"] == visita)
        {
            versao = (long?)pendente.Estado["version"] ?? versao;
            digest = (string)pendente.Estado["digest"] ?? digest;
        }
        if (local?.Alterado == true && pendente == null)
            throw new InvalidDataException("Ha progresso local anterior aguardando sincronizacao.");
        if (pendente != null && (local.Vinculo != vinculo || local.Geracao != geracao
            || (string)pendente.Estado["visit_id"] != visita || (long?)pendente.Estado["version"] != versao
            || (string)pendente.Estado["digest"] != digest || revisao < pendente.Base || revisao > pendente.Base + 1
            || (revisao == pendente.Base + 1 && (string)estado?["last_save_id"] != pendente.Id)))
            throw new InvalidDataException("Envio local pendente em conflito. O backup foi preservado.");
        if (estado == null && (remoto["checkpoint"] as JObject)?["visit"] is JObject visitaRemota
            && visitaRemota["dynamic"]?["cursor"]?.Type != JTokenType.Null)
            throw new InvalidDataException("Outra visita esta ativa.");

        string escritor = anterior != null
            ? anterior.EscritorParaDinamico(revisao, geracao, vinculo) : Guid.NewGuid().ToString();
        if (anterior == null)
        {
            var posse = await api.Assumir(escritor, Guid.NewGuid().ToString(), geracao, ct);
            if ((long)posse["revision"] != revisao)
                throw new InvalidDataException("A revisao mudou antes da posse.");
            geracao = (long)posse["writer_epoch"];
        }

        local ??= new CheckpointDispositivo { Conta = conta, Ambiente = api.Ambiente };
        local.Vinculo = vinculo;
        local.Geracao = geracao;
        if (pendente == null)
        {
            local.Revisao = revisao;
            local.Atual = estado;
            local.MarcoAnterior = null;
            local.Alterado = false;
        }
        var sessaoEditor = new CheckpointDinamicoEditor(api, arquivo, local, visita, versao, digest, escritor,
            (string)remoto["legacy_base"], sessao);
        sessaoEditor.publicado = publicado;
        sessaoEditor.admissao = (string)inicial?["admission"];
        sessaoEditor.manifesto = (estado?["manifest"] as JObject) ?? manifesto;
        sessaoEditor.progressoInicial = (remoto["checkpoint"] as JObject)?["progression"] as JObject;
        if (pendente != null)
            await sessaoEditor.ReenviarFormatoAnterior(ct);
        if (recuperouFila)
            await sessaoEditor.Gravar();
        if (sessaoEditor.TemFila)
            await sessaoEditor.Sincronizar(ct);
        sessaoEditor.AtualizarStatus();
        return sessaoEditor;
    }

    private Task Gravar()
    {
        long sequencia = CheckpointLocal.ProximaSequencia();
        string conteudo = JsonConvert.SerializeObject(local);
        return Task.Run(() =>
        {
            if (!arquivo.Gravar(conteudo, sequencia))
                throw new CheckpointLocalObsoletoException();
        });
    }

    private void AtualizarStatus()
    {
        Status = Pendente ? "Salvo localmente • sincronização pendente"
            : local.Atual == null ? "Ainda não há ponto seguro para salvar" : "Sincronizado com o servidor";
    }

    private JObject ProjetarEstado() => ProjetarEventos(
        manifesto, digest, local.Pendente != null ? local.MarcoAnterior : local.Atual, local.EventosDinamicos);

    internal static JObject ProjetarEventos(JObject manifesto, string digest, JObject confirmado, JArray eventos)
    {
        var estado = (JObject)confirmado?.DeepClone();
        if (eventos?.Count is not > 0 || manifesto?["steps"] is not JArray etapas) return estado;
        int cenario = (int)manifesto["scenario_id"];
        bool Market = cenario == 1, Airport = cenario == 2, Loja = cenario == 3, Hotel = cenario == 4,
            Home = cenario == 5, Restaurant = cenario == 7, College = cenario == 8;
        string EtapaRevisao = RevisaoDoCenario(cenario);
        bool inicio = estado == null;
        estado ??= new JObject
        {
            ["manifest"] = manifesto.DeepClone(),
            ["script_digest"] = digest,
            ["attempts"] = new JArray(),
            ["snapshot"] = new JObject
            {
                ["cursor"] = etapas[0]["step_id"].DeepClone(),
                ["planned"] = etapas.Count(e => (string)e["kind"] == "exercise"),
                ["correct"] = 0, ["results"] = new JObject(), ["review"] = new JArray(),
                ["review_done"] = new JArray(), ["recovered"] = new JArray(), ["review_context"] = new JObject(),
                ["matched_pairs"] = new JObject(), ["missions"] = new JObject(), ["pose"] = JValue.CreateNull()
            }
        };
        var snapshot = (JObject)estado["snapshot"];
        var tentativas = (JArray)estado["attempts"];
        if (inicio)
        {
            var missoes = (JObject)snapshot["missions"];
            if (cenario == 6)
            {
                foreach (string id in new[] { "conversation", "park_released", "park_arrived", "park_completed" })
                    missoes[id] = false;
                foreach (var evento in MissoesVisitorCenter.EventosDoRoteiro((string)manifesto["level"]))
                    missoes[evento.Id] = false;
            }
            else
            {
                foreach (var etapa in etapas.Where(e => (string)e["kind"] == "action"))
                {
                    string id = (string)etapa["step_id"];
                    if (id != EtapaRevisao && id != "market.shop") missoes[id] = false;
                }
                if (Market)
                {
                    missoes["market.basket"] = missoes["market.bag"] = false;
                    snapshot["market_inventory"] = 0;
                    snapshot["market_basket"] = JValue.CreateNull();
                }
                if (Airport)
                {
                    missoes["airport.gate.reached"] = false;
                    if (missoes.ContainsKey("airport.card.available")) missoes["airport.card.read"] = false;
                }
                if (Loja) missoes["clothing.fitting.complete"] = false;
                if (College && missoes.ContainsKey("college.document.offer")) missoes["college.document.read"] = false;
                if (Restaurant)
                {
                    snapshot["restaurant_at_counter"] = false;
                    snapshot["restaurant_consumed"] = false;
                }
            }
        }
        foreach (var item in eventos)
        {
            var evento = item["event"];
            string id = (string)evento["step_id"];
            string fase = (string)evento["phase"];
            int indice = etapas.IndexOf(etapas.FirstOrDefault(e => (string)e["step_id"] == id));
            bool avancar = false;
            switch ((string)evento["kind"])
            {
                case "start":
                    if ((string)evento["greeting"] is string saudacao)
                        snapshot["greeting"] = saudacao;
                    if (Restaurant) snapshot["restaurant_table"] = evento["table"].DeepClone();
                    if (Market) snapshot["total"] = RoteiroMarketDinamico.Total((string)manifesto["level"]);
                    if (Hotel) snapshot["checkout_date"] = evento["checkout_date"].DeepClone();
                    break;
                case "restaurant_meal_counter":
                    snapshot["restaurant_at_counter"] = true;
                    break;
                case "restaurant_consumed":
                    snapshot["restaurant_consumed"] = true;
                    break;
                case "market_basket":
                    snapshot["market_basket"] = evento["basket"].DeepClone();
                    snapshot["missions"]["market.basket"] = true;
                    break;
                case "market_product":
                    snapshot["market_inventory"] = ((int?)snapshot["market_inventory"] ?? 0) | (1 << (int)evento["product"]);
                    break;
                case "market_select":
                    snapshot["cursor"] = RoteiroMarketDinamico.Inicio((string)evento["npc"]);
                    snapshot["pose"] = JValue.CreateNull();
                    break;
                case "market_bag":
                    snapshot["missions"]["market.bag"] = true;
                    break;
                case "boarding_pass_read":
                    snapshot["missions"]["airport.card.read"] = true;
                    break;
                case "gate_reached":
                    snapshot["missions"]["airport.gate.reached"] = true;
                    break;
                case "document_read":
                    snapshot["missions"]["college.document.read"] = true;
                    break;
                case "fitting_complete":
                    snapshot["missions"]["clothing.fitting.complete"] = true;
                    break;
                case "advance":
                    avancar = true;
                    string marco = id switch
                    {
                        "action.conversation.finished" => "conversation", "visitor.park.release" => "park_released",
                        "visitor.park.arrive" => "park_arrived", "visitor.park.dwell" => "park_completed", _ => null
                    };
                    if ((Hotel || Loja || College || Airport || Home || Market || Restaurant) && id != EtapaRevisao && indice >= 0 && (string)etapas[indice]["kind"] == "action")
                        marco = id;
                    if (!Hotel && !Loja && !College && !Airport && !Home && !Market && !Restaurant && marco == null && MissoesVisitorCenter.EventosDoRoteiro((string)manifesto["level"]).Any(e => e.Id == id))
                        marco = id;
                    if (marco != null) snapshot["missions"][marco] = true;
                    if (Restaurant && id == "restaurant.table.return") snapshot["pose"] = JValue.CreateNull();
                    if ((College && id == "college.secretary.start") || (Airport && id == "airport.checkin.start")) snapshot["pose"] = JValue.CreateNull();
                    break;
                case "skip":
                    snapshot["results"][id] = "skipped";
                    avancar = true;
                    break;
                case "pose":
                    snapshot["pose"] = evento["pose"].DeepClone();
                    break;
                case "review_start":
                    snapshot["review_started"] = true;
                    break;
                case "attempt" when (bool?)item["expected_correct"] is bool correto:
                    bool revisao = fase == "review";
                    var exercicio = etapas[indice]["exercise"];
                    bool associacao = (string)exercicio["tipo"]["nome"] == "Association";
                    bool terminouCorreto = correto;
                    int usadas = tentativas.Count(t => (string)t["step_id"] == id && (string)t["phase"] == fase);
                    if (associacao)
                    {
                        var pares = (JObject)snapshot["matched_pairs"];
                        string chave = fase + ":" + id;
                        var associados = pares[chave] as JObject;
                        if (associados == null) pares[chave] = associados = new JObject();
                        if (correto)
                        {
                            var par = ((JObject)evento["answer"]).Properties().Single();
                            associados[par.Name] = par.Value.DeepClone();
                        }
                        terminouCorreto = associados.Count == ((JArray)exercicio["association_pairs"]).Count;
                    }
                    else tentativas.Add(new JObject
                    {
                        ["attempt_id"] = evento["attempt_id"].DeepClone(),
                        ["attempt_number"] = ++usadas, ["step_id"] = id, ["phase"] = fase, ["correct"] = correto
                    });
                    if (!terminouCorreto && usadas < 3) break;
                    if (revisao)
                    {
                        ((JArray)snapshot["review_done"]).Add(id);
                        if (terminouCorreto) ((JArray)snapshot["recovered"]).Add(id);
                    }
                    else
                    {
                        snapshot["results"][id] = terminouCorreto ? "correct" : "failed";
                        if (!terminouCorreto)
                        {
                            ((JArray)snapshot["review"]).Add(id);
                            string fala = (string)etapas.Take(indice).Reverse()
                                .FirstOrDefault(e => (string)e["kind"] == "line" && (string)e["npc"] == (string)etapas[indice]["npc"])?["text"];
                            string contexto = Hotel ? ContextoHotel(snapshot)(fala)
                                : Market || Restaurant ? RoteiroMarketDinamico.Contextualizar(fala, snapshot)
                                : fala?.Replace("{{greeting}}", (string)snapshot["greeting"] ?? "");
                            snapshot["review_context"][id] = contexto == null ? JValue.CreateNull() : new JValue(contexto);
                        }
                        avancar = true;
                    }
                    break;
            }
            if (avancar && indice >= 0)
                snapshot["cursor"] = Market && id is ("market.bakery.finished" or "market.shelf.finished")
                    ? new JValue("market.shop") : indice + 1 < etapas.Count ? etapas[indice + 1]["step_id"].DeepClone() : JValue.CreateNull();
        }
        snapshot["correct"] = ((JObject)snapshot["results"]).Properties().Count(p => (string)p.Value == "correct")
            + ((JArray)snapshot["recovered"]).Count;
        return estado;
    }

    private static bool? AvaliarObjetivo(JObject exercicio, JToken resposta)
    {
        static string Normalizar(string texto) => ComparacaoRespostaDinamica.Normalizar(texto);
        static string Blocos(string texto) => Normalizar(Regex.Replace(texto ?? "", @"[.?!,]", ""));
        var esperadas = (exercicio["expected_answers"] as JArray)?.Select(x => (string)x["resposta"])
            ?? Enumerable.Empty<string>();
        switch ((string)exercicio["tipo"]["nome"])
        {
            case "Alternatives":
                return ((JArray)exercicio["alternatives"]).Any(a => (bool?)a["correta"] == true
                    && Normalizar((string)a["description"]) == Normalizar((string)resposta));
            case "Association":
                var par = ((JObject)resposta).Properties().Single();
                return ((JArray)exercicio["association_pairs"]).Any(a => (string)a["portugues"] == par.Name
                    && (string)a["ingles"] == (string)par.Value);
            case "CreateSentences":
                if (!esperadas.Any())
                    esperadas = new[] { string.Join(" ", ((JArray)exercicio["word_blocks"])
                        .OrderBy(x => (int)x["ordem"]).Select(x => (string)x["texto"])) };
                return esperadas.Any(x => Blocos(x) == Blocos(string.Join(" ", resposta.Values<string>())));
            case "PhraseCompletion":
                var frase = exercicio["phrase_completion"] as JObject;
                var lacunas = frase?["respostas_corretas"] as JArray;
                var gabarito = lacunas?.Count > 0 ? lacunas.Values<string>()
                    : frase != null ? new[] { (string)frase["resposta_correta"] } : esperadas.Take(1);
                return gabarito.Select(Normalizar).SequenceEqual(resposta.Values<string>().Select(Normalizar));
            default:
                return null;
        }
    }

    internal async Task<JObject> Registrar(JObject evento, CancellationToken ct,
        bool? correto = null, bool aguardarServidor = false)
    {
        await fila.WaitAsync(ct);
        try
        {
            if (sincronizacaoBloqueada)
                throw new InvalidDataException("Sincronizacao interrompida. A fila local foi preservada.");
            if (aguardarServidor && evento["attempt_id"] != null
                && ObterTentativaConfirmada(local.Atual, (string)evento["attempt_id"]) != null)
                return Estado;
            local.EventosDinamicos ??= new JArray();
            if (!aguardarServidor || !JToken.DeepEquals(local.EventosDinamicos.LastOrDefault()?["event"], evento))
            {
                var item = new JObject
                {
                    ["visit_id"] = visita, ["version"] = versao, ["digest"] = digest,
                    ["save_id"] = Guid.NewGuid().ToString(), ["event"] = evento.DeepClone()
                };
                if (publicado && (string)evento["kind"] == "start") item["admission"] = admissao;
                if (correto.HasValue) item["expected_correct"] = correto.Value;
                if (local.Revisao == 0 && !TemFila && baseLegada != null) item["legacy_base"] = baseLegada;
                local.EventosDinamicos.Add(item);
                try { await Gravar(); }
                catch
                {
                    item.Remove();
                    Status = "Falha ao salvar no dispositivo";
                    throw;
                }
            }
            AtualizarStatus();
        }
        finally { fila.Release(); }
        if (aguardarServidor) await Sincronizar(ct);
        else SolicitarSincronizacao();
        return Estado;
    }

    private void SolicitarSincronizacao()
    {
        if (envioEmSegundoPlano == null || envioEmSegundoPlano.IsCompleted)
            envioEmSegundoPlano = SincronizarEmSegundoPlano();
    }

    private async Task SincronizarEmSegundoPlano()
    {
        while (TemFila && !vida.IsCancellationRequested)
        {
            try { await Sincronizar(vida.Token); }
            catch (Exception erro) when (!vida.IsCancellationRequested &&
                (erro is System.Net.Http.HttpRequestException || erro is OperationCanceledException
                 || erro is CheckpointApiException apiErro && (apiErro.Status >= 500 || apiErro.Status == 408)))
            {
                AtualizarStatus();
                try { await Task.Delay(2500, vida.Token); }
                catch (OperationCanceledException) { return; }
            }
            catch (OperationCanceledException) when (vida.IsCancellationRequested) { return; }
            catch (Exception erro)
            {
                sincronizacaoBloqueada = true;
                Status = "Salvo localmente • sincronização interrompida";
                CheckpointJogo.DiagnosticarFalha("dynamic checkpoint sync", erro, null);
                return;
            }
        }
    }

    private (string Id, string Texto) ultimoFeedbackTentativa;

    internal async Task Sincronizar(CancellationToken ct)
    {
        await envioRemoto.WaitAsync(ct);
        try
        {
            while (TemFila)
            {
                var proximo = (JObject)local.EventosDinamicos[0];
                var corpo = (JObject)proximo.DeepClone();
                corpo.Remove("expected_correct");
                corpo["base_revision"] = local.Revisao;
                corpo["checkpoint_binding"] = local.Vinculo;
                corpo["writer_id"] = escritor;
                corpo["writer_epoch"] = local.Geracao;
                var estado = await api.SalvarDinamicoEmTeste(visita, corpo, ct, publicado);
                if ((string)estado["last_save_id"] != (string)proximo["save_id"]
                    || (long?)estado["revision"] != local.Revisao + 1 || estado["snapshot"] is not JObject)
                    throw new InvalidDataException("Recibo dinamico divergente. A fila foi preservada.");
                string feedback = (string)estado["answer_feedback"];
                estado.Remove("answer_feedback");
                bool divergente = ResultadoDivergente(proximo, estado);
                await fila.WaitAsync(ct);
                try
                {
                    var anterior = local.Atual;
                    var filaAnterior = local.EventosDinamicos;
                    var arquivoAnterior = local.EventosParaReconciliar;
                    if (divergente) local.EventosDinamicos = (JArray)filaAnterior.DeepClone();
                    local.EventosDinamicos.RemoveAt(0);
                    if (divergente) ArquivarPrevisoes(local);
                    local.Atual = estado;
                    local.Revisao++;
                    try { await Gravar(); }
                    catch
                    {
                        if (divergente)
                        {
                            local.EventosDinamicos = filaAnterior;
                            local.EventosParaReconciliar = arquivoAnterior;
                        }
                        else local.EventosDinamicos.Insert(0, proximo);
                        local.Atual = anterior;
                        local.Revisao--;
                        throw;
                    }
                    if (feedback != null)
                        ultimoFeedbackTentativa = ((string)proximo["event"]?["attempt_id"], feedback);
                    manifesto ??= estado["manifest"] as JObject;
                    AtualizarStatus();
                }
                finally { fila.Release(); }
                if (divergente && Ativo == this)
                {
                    Ativo = null;
                    vida.Cancel();
                    var autenticacao = AuthenticationUIController.Instance;
                    if (autenticacao != null) _ = autenticacao.RestaurarDinamicoReconciliado();
                    throw new OperationCanceledException("O resultado confirmado substituiu a previsão local.");
                }
            }
        }
        finally { envioRemoto.Release(); }
    }

    private static bool ResultadoDivergente(JToken envio, JObject estado) =>
        (bool?)envio["expected_correct"] is bool esperado
        && (bool?)estado?["last_attempt"]?["correct"] != esperado;

    private static void ArquivarPrevisoes(CheckpointDispositivo dispositivo)
    {
        var arquivoAnterior = dispositivo.EventosParaReconciliar == null
            ? new JArray() : (JArray)dispositivo.EventosParaReconciliar.DeepClone();
        foreach (var item in dispositivo.EventosDinamicos)
            arquivoAnterior.Add(item.DeepClone());
        dispositivo.EventosParaReconciliar = arquivoAnterior;
        dispositivo.EventosDinamicos.Clear();
    }

    private async Task ReenviarFormatoAnterior(CancellationToken ct)
    {
        var pendente = local.Pendente;
        await Gravar();
        var envio = (JObject)pendente.Estado.DeepClone();
        envio["base_revision"] = pendente.Base;
        envio["save_id"] = pendente.Id;
        envio["checkpoint_binding"] = local.Vinculo;
        envio["writer_id"] = escritor;
        envio["writer_epoch"] = local.Geracao;
        var recibo = await api.SalvarDinamicoEmTeste(visita, envio, ct, publicado);
        if ((string)recibo["last_save_id"] != pendente.Id)
            throw new InvalidDataException("Recibo dinamico divergente. O envio foi preservado.");
        recibo.Remove("answer_feedback");
        var estado = recibo;
        if ((string)estado?["last_save_id"] != pendente.Id || (long?)estado?["revision"] != pendente.Base + 1)
            throw new InvalidDataException("O estado remoto mudou antes da confirmacao.");
        var anterior = local.MarcoAnterior;
        CheckpointSincronizacao.Confirmar(local, pendente, (long)estado["revision"]);
        local.Atual = estado;
        manifesto ??= estado["manifest"] as JObject;
        local.MarcoAnterior = null;
        local.Alterado = false;
        try { await Gravar(); }
        catch
        {
            local.Revisao = pendente.Base;
            local.Atual = pendente.Estado;
            local.MarcoAnterior = anterior;
            local.Alterado = true;
            local.Pendente = pendente;
            throw;
        }
    }
}
