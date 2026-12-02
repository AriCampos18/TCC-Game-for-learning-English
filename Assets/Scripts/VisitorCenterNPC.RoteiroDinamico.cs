#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

public partial class VisitorCenterNPC
{
    private bool roteiroDinamicoEmTeste, chegouAoParqueEmTeste, parqueConcluidoEmTeste;
    private int ultimaVisitaDinamicaEmTeste;

    // Explicit fixture entry point. The login, NPC interaction and checkpoint flows never call it.
    internal async Task<AvaliacaoRoteiroDinamico> ExecutarDinamicoEmTeste(JObject manifesto,
        CancellationToken cancelamento = default)
    {
        var sessao = SessaoCenario.Atual;
        int visita = sessao.Versao;
        if (CheckpointJogo.Instance != null || !sessao.Permite(Cenario, visita) || sessao.Nivel != "A1"
            || sessao.Roteiro != null || roteiroDinamicoEmTeste || ultimaVisitaDinamicaEmTeste == visita)
            throw new InvalidOperationException("O roteiro dinamico exige uma nova visita isolada do Visitor Center A1.");

        var roteiro = RoteiroDinamico.ParaTesteVisitorA1(manifesto);
        var avaliacao = roteiro.CriarAvaliacaoEmTeste();
        var missoes = MissionManager.Instance;
        var revisao = RevisaoManager.Instance;
        var final = GerenciadorProgressao.Instance != null ? GerenciadorProgressao.Instance.modalFinalManager : null;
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
                GameProgress.EstaEmDialogo = false;
                LiberarControlePlayer();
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
                    avaliacao, Barra, cancelamento);
                ValidarTeste();
                if (!avaliacao.RevisaoConcluida)
                    throw new InvalidOperationException("A revisao precisa terminar antes do resultado.");
                GameProgress.EstaEmDialogo = false;
                final.MostrarResultadoDinamicoEmTeste(visita);
            }
        };

        ValidarTeste();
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
                GameProgress.EstaEmDialogo = true;
                TravarControlePlayer();
                if (EnquadrarAoIniciarInteracao)
                {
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
                        }, cancelamento);
                        if (!registrado) throw new InvalidOperationException("O exercicio terminou sem resultado: " + id);
                    }, acoes, cancelamento);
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
#endif
