#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public partial class VisitorCenterNPC
{
    private bool roteiroDinamicoEmTeste, chegouAoParqueEmTeste, parqueConcluidoEmTeste;
    private int ultimaVisitaDinamicaEmTeste;

    internal async Task<AvaliacaoRoteiroDinamico> ExecutarDinamicoPersistenteEmTeste(
        string backend, SessionManager sessao, Guid visita, long versao, string digest,
        CancellationToken cancelamento = default)
    {
        if (!SessaoCenario.Atual.Permite(Cenario, SessaoCenario.Atual.Versao) || SessaoCenario.Atual.Nivel != "A1")
            throw new InvalidOperationException("Inicialize o Visitor Center A1 no fixture antes de abrir o checkpoint.");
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
        if (CheckpointJogo.Instance != null || !sessao.Permite(Cenario, visita) || sessao.Nivel != "A1"
            || sessao.Roteiro != null || roteiroDinamicoEmTeste || ultimaVisitaDinamicaEmTeste == visita)
            throw new InvalidOperationException("O roteiro dinamico exige uma nova visita isolada do Visitor Center A1.");

        if (checkpoint != null && checkpoint.Estado == null)
            await checkpoint.Registrar(new JObject { ["kind"] = "start" }, cancelamento);
        var recuperado = checkpoint?.Estado;
        var snapshot = recuperado?["snapshot"] as JObject;
        string cursor = (string)snapshot?["cursor"];
        var roteiro = RoteiroDinamico.ParaTesteVisitorA1((recuperado?["manifest"] as JObject) ?? manifesto);
        var avaliacao = recuperado == null ? roteiro.CriarAvaliacaoEmTeste()
            : AvaliacaoRoteiroDinamico.RestaurarEmTeste(roteiro, recuperado);
        var missoes = MissionManager.Instance;
        var revisao = RevisaoManager.Instance;
        var final = GerenciadorProgressao.Instance != null ? GerenciadorProgressao.Instance.modalFinalManager : null;
        if (recuperado != null && cursor == null)
        {
            if (final == null) throw new InvalidOperationException("Modal final indisponivel.");
            checkpoint.Ativar();
            ultimaVisitaDinamicaEmTeste = visita;
            final.MostrarResultadoDinamicoEmTeste(visita);
            return avaliacao;
        }
        string chegada = MissoesVisitorCenter.ChaveChegada("A1");
        if (missoes == null || !missoes.UsaCatalogoVisitorCenter || !missoes.MissaoAtiva("visitor_center_a1_conversa")
            || revisao == null || final == null || pontoChegadaCityPark == null || marcadorCityPark == null
            || movimentoPlayer == null || modalExercicio == null || modalLegenda == null
            || backendManager == null || audioSource == null)
            throw new InvalidOperationException("A cena de teste precisa de uma visita A1 inicializada e dos apresentadores reais.");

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
            ProgressoNivelManager.Instance?.AtualizarVisual(avaliacao.Aproveitamento("A1", false, 0f));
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
                if (!missoes.MissaoConcluida("visitor_center_a1_atracoes") || !missoes.MissaoAtiva(chegada))
                    throw new InvalidOperationException("As dependencias da missao do parque nao foram satisfeitas.");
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

        ValidarTeste();
        using var vidaRoteiro = checkpoint == null ? null :
            CancellationTokenSource.CreateLinkedTokenSource(cancelamento, checkpoint.Token);
        if (vidaRoteiro != null)
        {
            cancelamento = vidaRoteiro.Token;
            checkpoint.Ativar();
        }
        ultimaVisitaDinamicaEmTeste = visita;
        await ExecutarRoteiroRetomado(visita, async () =>
        {
            roteiroDinamicoEmTeste = true;
            chegouAoParqueEmTeste = parqueConcluidoEmTeste = false;
            try
            {
                AtualizarVisita();
                nivelAtual = "A1";
                AoIniciarInteracao();
                if (!missoes.MissaoConcluida("visitor_center_a1_conversa") || !missoes.MissaoAtiva("visitor_center_a1_atracoes"))
                    throw new InvalidOperationException("O atendimento nao iniciou suas missoes.");
                var marcos = snapshot?["missions"] as JObject;
                bool emTrajeto = (bool?)marcos?["park_released"] == true;
                if ((bool?)marcos?["conversation"] == true) Emitir("conversa_encerrada", NpcKey);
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
                else if (EnquadrarAoIniciarInteracao)
                {
                    if (snapshot != null && selecao != null) selecao.PosicionarJuntoAoNpcCheckpoint(this);
                    if (!ModoVR) FocarNPCNoDesktop();
                    await VirarParaPlayer();
                }
                ValidarTeste();
                revisao.IniciarCenario(Cenario);
                Barra();

                await roteiro.ExecutarEmTeste((_, texto) => { ValidarTeste(); return ApresentarTexto(texto); },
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
                        if ((string)checkpoint.Estado?["snapshot"]?["cursor"] == id)
                            await checkpoint.Registrar(new JObject { ["kind"] = "advance", ["step_id"] = id }, cancelamento);
                        if (id == "visitor.park.release")
                        {
                            GameProgress.EstaEmDialogo = false;
                            LiberarControlePlayer();
                        }
                        if (id is "visitor.park.release" or "visitor.park.arrive" or "visitor.park.dwell"
                            or "visitor.arrival_association")
                            await checkpoint.SalvarManual(cancelamento, reprocessarPendente: false);
                        if (id == "visitor.review") final.MostrarResultadoDinamicoEmTeste(visita);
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
        });
        return avaliacao;
    }
}

// An explicit Editor fixture. The normal login/save path never opens it.
internal sealed class CheckpointDinamicoEditor
{
    internal static CheckpointDinamicoEditor Ativo { get; private set; }
    private readonly SessionManager sessao;
    private readonly CancellationTokenSource vida = new();
    private readonly CheckpointApi api;
    private readonly CheckpointLocal arquivo;
    private readonly CheckpointDispositivo local;
    private readonly string visita, digest, escritor, baseLegada;
    private readonly long versao;
    private readonly SemaphoreSlim fila = new(1, 1);
    private bool encerrando;

    internal JObject Estado => (JObject)(Pendente ? local.MarcoAnterior : local.Atual)?.DeepClone();
    internal bool Pendente => local.Pendente != null;
    internal CancellationToken Token => vida.Token;

    internal void Ativar()
    {
        if (Ativo != null && Ativo != this)
            throw new InvalidOperationException("Outra visita de teste possui o checkpoint.");
        Ativo = this;
    }

    internal async Task SalvarManual(CancellationToken ct, bool reprocessarPendente)
    {
        if (Pendente && !reprocessarPendente)
        {
            await Gravar();
            return;
        }
        await Sincronizar(ct);
        var snapshot = Estado?["snapshot"] as JObject;
        string cursor = (string)snapshot?["cursor"];
        if (cursor is not ("visitor.park.arrive" or "visitor.park.dwell" or "visitor.arrival_association" or "visitor.review"))
            return;
        var selecao = UnityEngine.Object.FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include);
        var pose = CheckpointJogo.PoseLivre(selecao, "Visitor Center");
        if (pose != null && !JToken.DeepEquals(pose, snapshot["pose"]))
            await Registrar(new JObject { ["kind"] = "pose", ["step_id"] = cursor, ["pose"] = pose }, ct);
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

    internal async Task<bool> Tentar(string step, string fase, JToken resposta, CancellationToken ct)
    {
        if (resposta is JObject audio && (string)audio["wav_base64"] is string wav && wav.Length > 1_400_000)
            throw new InvalidDataException("A gravacao excede o limite de envio.");
        var anterior = local.Pendente?.Estado["event"] as JObject;
        string id = (string)anterior?["attempt_id"] ?? Guid.NewGuid().ToString();
        var confirmado = await Registrar(new JObject
        {
            ["kind"] = "attempt", ["attempt_id"] = id, ["step_id"] = step,
            ["phase"] = fase, ["answer"] = resposta.DeepClone()
        }, ct);
        var confirmada = confirmado?["last_attempt"] as JObject;
        if ((string)confirmada?["attempt_id"] != id)
            throw new InvalidDataException("Tentativa sem confirmacao no checkpoint.");
        return (bool)confirmada["correct"];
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
        Guid visitaId, long versao, string digest, CancellationToken ct)
    {
        if (CheckpointJogo.Instance != null || !Uri.TryCreate(backend, UriKind.Absolute, out var url)
            || !url.IsLoopback || url.Scheme is not ("http" or "https")
            || sessao.AuthenticatedUserId is not int conta || visitaId == Guid.Empty)
            throw new InvalidOperationException("O checkpoint dinamico exige um ambiente de teste local.");

        string visita = visitaId.ToString();
        var api = new CheckpointApi(backend, sessao, conta);
        var resposta = await api.LerDinamicoEmTeste(visita, ct);
        var remoto = await api.Estado(ct);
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

        string escritor = Guid.NewGuid().ToString();
        var posse = await api.Assumir(escritor, Guid.NewGuid().ToString(), geracao, ct);
        if ((long)posse["revision"] != revisao)
            throw new InvalidDataException("A revisao mudou antes da posse.");

        local ??= new CheckpointDispositivo { Conta = conta, Ambiente = api.Ambiente };
        local.Vinculo = vinculo;
        local.Geracao = (long)posse["writer_epoch"];
        if (pendente == null)
        {
            local.Revisao = revisao;
            local.Atual = estado;
            local.MarcoAnterior = null;
            local.Alterado = false;
        }
        var sessaoEditor = new CheckpointDinamicoEditor(api, arquivo, local, visita, versao, digest, escritor,
            (string)remoto["legacy_base"], sessao);
        if (pendente != null)
            await sessaoEditor.Sincronizar(ct);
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

    internal async Task<JObject> Registrar(JObject evento, CancellationToken ct)
    {
        await fila.WaitAsync(ct);
        try
        {
            if (Pendente)
            {
                if (!JToken.DeepEquals(local.Pendente.Estado["event"], evento))
                    throw new InvalidOperationException("Confirme o envio pendente antes de continuar.");
                await EnviarPendente(ct);
                return Estado;
            }
            local.MarcoAnterior = local.Atual;
            local.Atual = new JObject
            {
                ["visit_id"] = visita, ["version"] = versao, ["digest"] = digest,
                ["event"] = evento.DeepClone()
            };
            if (local.Revisao == 0 && baseLegada != null)
                local.Atual["legacy_base"] = baseLegada;
            local.Alterado = true;
            CheckpointSincronizacao.Preparar(local);
            await EnviarPendente(ct);
            return Estado;
        }
        finally { fila.Release(); }
    }

    internal async Task Sincronizar(CancellationToken ct)
    {
        await fila.WaitAsync(ct);
        try
        {
            if (Pendente) await EnviarPendente(ct);
            else if (local.Atual != null) await Gravar();
        }
        finally { fila.Release(); }
    }

    private async Task EnviarPendente(CancellationToken ct)
    {
        var pendente = local.Pendente;
        await Gravar();
        var envio = (JObject)pendente.Estado.DeepClone();
        envio["base_revision"] = pendente.Base;
        envio["save_id"] = pendente.Id;
        envio["checkpoint_binding"] = local.Vinculo;
        envio["writer_id"] = escritor;
        envio["writer_epoch"] = local.Geracao;
        var recibo = await api.SalvarDinamicoEmTeste(visita, envio, ct);
        if ((string)recibo["last_save_id"] != pendente.Id)
            throw new InvalidDataException("Recibo dinamico divergente. O envio foi preservado.");
        var resposta = await api.LerDinamicoEmTeste(visita, ct);
        var estado = resposta["state"] as JObject;
        if ((string)estado?["last_save_id"] != pendente.Id || (long?)estado?["revision"] != pendente.Base + 1)
            throw new InvalidDataException("O estado remoto mudou antes da confirmacao.");
        var anterior = local.MarcoAnterior;
        CheckpointSincronizacao.Confirmar(local, pendente, (long)estado["revision"]);
        local.Atual = estado;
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
#endif
