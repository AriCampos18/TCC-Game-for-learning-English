using System;
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Newtonsoft.Json.Linq;
#endif
using UnityEngine;
using System.Threading.Tasks;

public class FamiliaManager : MonoBehaviour
{
    [Header("NPCs da família")]
    [SerializeField] private motherNPC mae;
    [SerializeField] private fatherNPC pai;
    [SerializeField] private brotherNPC irmao;

    [SerializeField] private InteracaoHome interacaoHome;

    private bool visitaEmAndamento = false;
    private int visitaComAssociacaoAposSaida;

    public async Task IniciarVisita()
    {
#if UNITY_EDITOR
        if (CheckpointDinamicoEditor.Ativo is { Home: true } piloto)
        {
            try { await ExecutarPilotoHome(piloto, piloto.Estado != null); }
            catch (Exception erro) when (erro is not OperationCanceledException)
            {
                CheckpointJogo.DiagnosticarFalha("Home dynamic pilot", erro, this);
                throw new OperationCanceledException("Atendimento interrompido.", erro);
            }
            return;
        }
#endif
        int visita = SessaoCenario.Atual.Versao;
        if (!SessaoCenario.Atual.Permite("Home") || visitaEmAndamento || visitaComAssociacaoAposSaida == visita)
            return;

        visitaEmAndamento = true;

        try
        {
            try
            {
                GameProgress.EstaEmDialogo = true;
                string nivel = DadosJogador.nivelUsuario;
                await Task.WhenAll(
                    mae.PrepararParaFamilia(nivel),
                    pai.PrepararParaFamilia(nivel),
                    irmao.PrepararParaFamilia(nivel));

                await CriarRoteiro(nivel, visita, mae, pai, irmao, this).Executar();

                if (nivel != "B1")
                {
                    Emitir("marco_fluxo", "dialogos_concluidos");
                    CheckpointJogo.Instance?.CapturarCaminhoHome();
                    await ConcluirSaidaEAbrirAssociacao(nivel, visita);
                }
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"Home: {e.Message}", this);
                return;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                GameProgress.EstaEmDialogo = false;
                mae.FinalizarInteracaoFamilia();
            }

            if (RevisaoManager.Instance != null)
                await RevisaoManager.Instance.ExecutarRevisaoEExibirModalFinal(mae);
            else
                Debug.LogError("RevisaoManager não está disponível para finalizar Home.");
        }
        finally
        {
            visitaEmAndamento = false;
        }
    }

#if UNITY_EDITOR
    internal bool VisitaDinamicaEmAndamento => visitaEmAndamento;

    internal static bool PassoComPoseLivre(string id, string nivel)
    {
        if (id == null) return false;
        int ordemAssociacao = nivel switch
        {
            "A1" => 9, "A1-A2" or "A2-B1" => 13, "A2" or "B1" => 10, _ => 0
        };
        return id.StartsWith("home.explore.", StringComparison.Ordinal) ||
            id is "home.dinner.table" or "home.dinner.fade" or "home.exit" or "home.review" ||
            id == $"exercise.mother_npc.farewell.{ordemAssociacao}";
    }

    internal async Task RetomarPilotoHome()
    {
        if (CheckpointDinamicoEditor.Ativo is not { Home: true } piloto) return;
        try { await ExecutarPilotoHome(piloto, true); }
        catch (OperationCanceledException) { }
        catch (Exception erro) { CheckpointJogo.DiagnosticarFalha("Home dynamic pilot", erro, this); }
    }

    private static (string tipo, string alvo) EventoPilotoHome(string id)
    {
        const string prefixo = "home.event.";
        if (id.StartsWith(prefixo, StringComparison.Ordinal))
        {
            var evento = id.Substring(prefixo.Length).Split('.', 2);
            return (evento[0], evento[0] == "exercicio_encerrado" ? evento[1].Replace('.', '/') : evento[1]);
        }
        if (id.StartsWith("home.explore.", StringComparison.Ordinal))
            return ("permanencia_confirmada", id.Substring("home.explore.".Length));
        return id switch
        {
            "home.dinner.fade" => ("marco_fluxo", "jantar_concluido"),
            "home.dialogue.finished" => ("marco_fluxo", "dialogos_concluidos"),
            "home.exit" => ("marco_fluxo", "saida_home"),
            _ => (null, null)
        };
    }

    private static void EmitirEventoPilotoHome(string id)
    {
        var (tipo, alvo) = EventoPilotoHome(id);
        if (tipo != null) Emitir(tipo, alvo);
    }

    private async Task ExecutarPilotoHome(CheckpointDinamicoEditor piloto, bool retomada)
    {
        int visita = SessaoCenario.Atual.Versao;
        if (visitaEmAndamento || !SessaoCenario.Atual.Permite("Home", visita))
            return;
        if (mae == null || pai == null || irmao == null)
            throw new InvalidOperationException("Os familiares do Home precisam estar vinculados ao FamiliaManager.");

        using var vida = CancellationTokenSource.CreateLinkedTokenSource(piloto.Token, destroyCancellationToken);
        var token = vida.Token;
        var atores = new Dictionary<string, ApresentadorDinamico>
        {
            ["mother_npc"] = mae.ApresentadorHome(),
            ["father_npc"] = pai.ApresentadorHome(),
            ["brother_npc"] = irmao.ApresentadorHome()
        };
        visitaEmAndamento = true;
        void Validar()
        {
            token.ThrowIfCancellationRequested();
            if (!SessaoCenario.Atual.Permite("Home", visita)) throw new OperationCanceledException();
        }

        async Task AguardarPiloto(Func<Task> aguardar)
        {
            mae.LiberarControlePlayer();
            try { await aguardar(); }
            finally
            {
                if (mae != null && SessaoCenario.Atual.Permite("Home", visita))
                    mae.TravarControlePlayer();
            }
            Validar();
        }

        try
        {
            if (piloto.Estado == null)
                await piloto.Registrar(new JObject { ["kind"] = "start" }, token,
                    aguardarServidor: !piloto.TemManifesto);

            var estado = piloto.Estado;
            var snapshot = (JObject)estado["snapshot"];
            string cursor = (string)snapshot["cursor"];
            if (cursor == null || piloto.RevisaoDeCenarioPronta(snapshot))
            {
                await piloto.ContinuarTrilha(token);
                return;
            }

            var roteiro = RoteiroDinamico.ValidarManifesto(piloto.Manifesto, (string)estado["script_digest"]);
            var passos = (JArray)piloto.Manifesto["steps"];
            var avaliacao = AvaliacaoRoteiroDinamico.RestaurarEmTeste(roteiro, estado);
            var revisao = RevisaoManager.Instance;
            if (revisao == null) throw new InvalidOperationException("Revisão do Home indisponível.");
            var contexto = new Dictionary<string, string>();
            foreach (var passo in passos.TakeWhile(p => (string)p["step_id"] != cursor))
                if ((string)passo["kind"] == "line")
                    contexto[(string)passo["npc"]] = (string)passo["text"];
            foreach (var par in atores)
                par.Value.Npc.ultimaFraseDita = contexto.GetValueOrDefault(par.Key) ?? "";

            GameProgress.EstaEmDialogo = true;
            mae.TravarControlePlayer();
            if (retomada)
            {
                foreach (var passo in passos)
                {
                    string id = (string)passo["step_id"];
                    if ((bool?)snapshot["missions"]?[id] == true)
                        EmitirEventoPilotoHome(id);
                }

                var selecao = FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include);
                if (selecao != null)
                {
                    if (PassoComPoseLivre(cursor, SessaoCenario.Atual.Nivel))
                        CheckpointJogo.AplicarPoseDaRetomada(selecao, snapshot["pose"] as JObject, "Home", false, null);
                    else
                    {
                        var ator = atores[roteiro.NpcDaEtapa(cursor)];
                        selecao.PosicionarJuntoAoNpcCheckpoint(ator.Npc);
                        await ator.Enquadrar();
                    }
                }
            }
            Validar();

            void Barra() => ProgressoNivelManager.Instance?.AtualizarVisual(piloto.Aproveitamento(avaliacao));
            var acoes = new Dictionary<string, Func<Task>>();
            foreach (var passo in passos.Where(p => (string)p["kind"] == "action"))
            {
                string id = (string)passo["step_id"];
                acoes[id] = async () =>
                {
                    Validar();
                    if (id.StartsWith("home.explore.", StringComparison.Ordinal))
                        await AguardarPiloto(() => ObterInteracaoHome().AguardarPermanencia(EventoPilotoHome(id).alvo));
                    else if (id == "home.dinner.table")
                        await AguardarPiloto(ObterInteracaoHome().AguardarMesa);
                    else if (id == "home.dinner.fade")
                        await ObterInteracaoHome().SimularJantar();
                    else if (id == "home.exit")
                        await AguardarPiloto(ObterInteracaoHome().AguardarTravessiaDaSaida);
                    Validar();
                    EmitirEventoPilotoHome(id);
                    if (id == "home.exit" && MissionManager.Instance?.MissaoConcluida(
                            MissoesHome.UltimaMissao(SessaoCenario.Atual.Nivel)) != true)
                        throw new InvalidOperationException("A despedida é obrigatória antes da associação.");
                };
            }
            acoes["home.review"] = () => revisao.ApresentarRevisaoDinamicaEmTeste(mae, atores["mother_npc"].Modal,
                atores["mother_npc"].Legenda, avaliacao, Barra, token, piloto, id => atores[roteiro.NpcDaEtapa(id)]);

            revisao.IniciarCenario("Home");
            Barra();
            await roteiro.ExecutarTrecho(async (id, fala) =>
            {
                Validar();
                string npc = roteiro.NpcDaEtapa(id);
                contexto[npc] = fala;
                await atores[npc].Falar(fala, false);
            }, async (id, tipo, modelo) =>
            {
                Validar();
                string npc = roteiro.NpcDaEtapa(id);
                bool registrado = false;
                await atores[npc].Exercicio(tipo, modelo, correto =>
                {
                    registrado = avaliacao.RegistrarResultadoApresentado(id, correto, false, contexto.GetValueOrDefault(npc));
                    if (registrado) Barra();
                }, token, painel => painel.ConfigurarCheckpointDinamico(piloto, id, "normal", token));
                if (!registrado) throw new InvalidOperationException("Exercício terminou sem resultado: " + id);
            }, acoes, token, cursor, async id =>
            {
                Validar();
                if (id == "home.review")
                {
                    await piloto.ContinuarTrilha(token);
                    return;
                }
                if (id == "home.exit" || id == "home.dinner.table")
                    await piloto.SalvarManual(token, reprocessarPendente: false);
                if ((string)piloto.Estado?["snapshot"]?["cursor"] == id)
                    await piloto.Registrar(new JObject { ["kind"] = "advance", ["step_id"] = id }, token);
            });
        }
        finally
        {
            visitaEmAndamento = false;
            if (mae != null && SessaoCenario.Atual.Permite("Home", visita) && CheckpointJogo.Instance == null)
            {
                foreach (var ator in atores.Values)
                    ator.Limpar();
                GameProgress.EstaEmDialogo = false;
                mae.FinalizarInteracaoFamilia();
            }
        }
    }
#endif

    internal async Task RetomarSaidaCheckpoint(int visita)
    {
        if (!SessaoCenario.Atual.Permite("Home", visita) || visitaEmAndamento)
            return;
        visitaEmAndamento = true;
        GameProgress.EstaEmDialogo = true;
        try
        {
            string nivel = SessaoCenario.Atual.Nivel;
            mae.AtualizarVisita();
            await mae.PrepararParaFamilia(nivel);
            if (!SessaoCenario.Atual.Permite("Home", visita))
                return;
            await ConcluirSaidaEAbrirAssociacao(nivel, visita);
        }
        finally
        {
            visitaEmAndamento = false;
            if (SessaoCenario.Atual.Permite("Home", visita))
            {
                GameProgress.EstaEmDialogo = false;
                mae.FinalizarInteracaoFamilia();
            }
        }
        if (SessaoCenario.Atual.Permite("Home", visita))
            await RevisaoManager.Instance.ExecutarRevisaoEExibirModalFinal(mae);
    }

    private async Task ConcluirSaidaEAbrirAssociacao(string nivel, int visita)
    {
        await AguardarComMovimento(ObterInteracaoHome().AguardarTravessiaDaSaida);
        if (!SessaoCenario.Atual.Permite("Home", visita))
            throw new OperationCanceledException();
        Emitir("marco_fluxo", "saida_home");
        string despedida = MissoesHome.UltimaMissao(nivel);
        if (MissionManager.Instance?.MissaoConcluida(despedida) != true)
            throw new InvalidOperationException("A missão de despedida precisa estar concluída antes da Associação.");

        visitaComAssociacaoAposSaida = visita;
        int ordem = nivel == "A1" ? 9 : nivel == "A2" ? 10 : 13;
        CheckpointJogo.Instance?.CapturarAssociacaoFinal(mae, "farewell", ordem);
        await mae.ExecutarExercicio("farewell", ordem, mae.exerciciosAssociacao[0]);
    }

    private static void Emitir(string tipo, string alvo)
    {
        MissionManager.Instance?.RegistrarEventoHome(tipo, alvo);
    }

    private InteracaoHome ObterInteracaoHome()
    {
        if (interacaoHome == null || !interacaoHome.isActiveAndEnabled)
            throw new InvalidOperationException("Vincule um componente InteracaoHome ativo ao FamiliaManager.");

        return interacaoHome;
    }

    private async Task AguardarComMovimento(Func<Task> aguardar)
    {
        mae.LiberarControlePlayer();
        try
        {
            await aguardar();
        }
        finally
        {
            mae.TravarControlePlayer();
        }
    }

    private async Task Visitar(string comodo)
    {
        int visita = SessaoCenario.Atual.Versao;
        InteracaoHome interacao = ObterInteracaoHome();
        await AguardarComMovimento(() => interacao.AguardarPermanencia(comodo));
        mae.ValidarRoteiroCheckpoint(visita);
        Emitir("permanencia_confirmada", comodo);
    }

    private async Task Jantar()
    {
        int visita = SessaoCenario.Atual.Versao;
        InteracaoHome interacao = ObterInteracaoHome();
        await AguardarComMovimento(interacao.AguardarMesa);
        await interacao.SimularJantar();
        mae.ValidarRoteiroCheckpoint(visita);
        Emitir("marco_fluxo", "jantar_concluido");
    }

    internal async Task<Func<Task>> PrepararRetomadaRoteiro(Newtonsoft.Json.Linq.JObject visita,
        int versao, System.Threading.CancellationToken token)
    {
        string nivel = SessaoCenario.Atual.Nivel;
        if (visitaEmAndamento || mae == null || pai == null || irmao == null)
            throw new System.IO.InvalidDataException("A família não está disponível para retomar Home.");
        mae.AtualizarVisita();
        pai.AtualizarVisita();
        irmao.AtualizarVisita();
        await Task.WhenAll(mae.PrepararParaFamilia(nivel), pai.PrepararParaFamilia(nivel), irmao.PrepararParaFamilia(nivel));
        token.ThrowIfCancellationRequested();
        mae.ValidarRoteiroCheckpoint(versao);
        var roteiro = CriarRoteiro(nivel, versao, mae, pai, irmao, this);
        var cursor = nivel == "A1-A2"
            ? roteiro.ValidarComRoteiroAnterior(visita,
                () => CriarRoteiro(nivel, versao, mae, pai, irmao, this, formatoAnterior: true),
                "action.event.marco_fluxo.pai_fala_1", DestinosA1A2Anterior)
            : roteiro.Validar(visita);
        if (cursor.Situacao.Length != 0)
            throw new System.IO.InvalidDataException("Estado inesperado no roteiro da família.");

        return async () =>
        {
            mae.ValidarRoteiroCheckpoint(versao);
            visitaEmAndamento = true;
            GameProgress.EstaEmDialogo = true;
            mae.TravarControlePlayer();
            try
            {
                await roteiro.Executar(cursor.Indice);
                if (nivel != "B1")
                {
                    Emitir("marco_fluxo", "dialogos_concluidos");
                    CheckpointJogo.Instance?.CapturarCaminhoHome();
                    await ConcluirSaidaEAbrirAssociacao(nivel, versao);
                }
            }
            finally
            {
                visitaEmAndamento = false;
                if (SessaoCenario.Atual.Permite("Home", versao))
                {
                    GameProgress.EstaEmDialogo = false;
                    mae.FinalizarInteracaoFamilia();
                }
            }
            if (SessaoCenario.Atual.Permite("Home", versao) && RevisaoManager.Instance != null)
                await RevisaoManager.Instance.ExecutarRevisaoEExibirModalFinal(mae);
        };
    }

    internal static RoteiroNpcCheckpoint DescreverRoteiro(string nivel, motherNPC mae, fatherNPC pai, brotherNPC irmao) =>
        CriarRoteiro(nivel, 0, mae, pai, irmao, null);

    private static readonly int[] DestinosA1A2Anterior =
        { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 15, 15, 18, 19, 19, 21, 21, 23, 24, 25, 26, 27, 28, 29 };

    private static RoteiroNpcCheckpoint CriarRoteiro(string nivel, int visita, motherNPC mae, fatherNPC pai,
        brotherNPC irmao, FamiliaManager origem, bool formatoAnterior = false)
    {
        var roteiro = new RoteiroNpcCheckpoint(mae, visita);
        var maeDescricao = origem == null ? mae.DescreverConteudo(nivel) : null;
        var paiDescricao = origem == null ? pai.DescreverConteudo(nivel) : null;
        var irmaoDescricao = origem == null ? irmao.DescreverConteudo(nivel) : null;
        void Evento(string tipo, string alvo) => roteiro.Acao("event." + tipo + "." + alvo.Replace('/', '.'), () =>
        {
            Emitir(tipo, alvo);
            return Task.CompletedTask;
        });
        void FalaMae(int indice) => roteiro.Fala(maeDescricao?.Falas[indice] ?? mae.TextoFalaCheckpoint(indice), () => mae.ExecutarFala(indice), mae);
        void FalaPai(int indice) => roteiro.Fala(paiDescricao?.Falas[indice] ?? pai.TextoFalaCheckpoint(indice), () => pai.ExecutarFala(indice), pai);
        void FalaIrmao(int indice) => roteiro.Fala(irmaoDescricao?.Falas[indice] ?? irmao.TextoFalaCheckpoint(indice), () => irmao.ExecutarFala(indice), irmao);
        void ExercicioMae(string ponto, int ordem, ExercicioBase ex) =>
            roteiro.Exercicio(ponto, ordem, () => mae.ExecutarExercicio(ponto, ordem, ex), mae, modelo: ex);
        void ExercicioPai(string ponto, int ordem, ExercicioBase ex) =>
            roteiro.Exercicio(ponto, ordem, () => pai.ExecutarExercicio(ponto, ordem, ex), pai, modelo: ex);
        void ExercicioIrmao(string ponto, int ordem, ExercicioBase ex) =>
            roteiro.Exercicio(ponto, ordem, () => irmao.ExecutarExercicio(ponto, ordem, ex), irmao, modelo: ex);
        void Explorar(string comodo) => roteiro.Acao("explore." + comodo, () => origem.Visitar(comodo));
        void Mesa() => roteiro.Acao("dinner", () => origem.Jantar());

        switch (nivel)
        {
            case "A1":
                FalaPai(0);
                FalaIrmao(0);
                FalaMae(0);
                ExercicioMae("greeting", 1, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[0]);
                Evento("exercicio_encerrado", "mother_npc/greeting/1");
                FalaMae(1);
                ExercicioMae("day_conversation", 2, (maeDescricao?.exerciciosAlternativas ?? mae.exerciciosAlternativas)[0]);
                Evento("exercicio_encerrado", "mother_npc/day_conversation/2");
                FalaMae(2);
                Explorar("banheiro");
                ExercicioMae("home_changes", 3, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[1]);
                FalaMae(3);
                ExercicioMae("work_conversation", 4, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[2]);
                Evento("exercicio_encerrado", "mother_npc/work_conversation/4");
                ExercicioIrmao("school_and_dog", 5, (irmaoDescricao?.exerciciosSpeaking ?? irmao.exerciciosSpeaking)[0]);
                FalaIrmao(1);
                ExercicioIrmao("school_and_dog", 6, (irmaoDescricao?.exerciciosCompletarFrase ?? irmao.exerciciosCompletarFrase)[0]);
                FalaIrmao(2);
                ExercicioIrmao("school_and_dog", 7, (irmaoDescricao?.exerciciosAlternativas ?? irmao.exerciciosAlternativas)[0]);
                Evento("conversa_encerrada", "brother_npc");
                FalaMae(4);
                Mesa();
                FalaPai(1);
                ExercicioMae("farewell", 8, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[3]);
                break;
            case "A1-A2":
                FalaPai(0);
                FalaIrmao(0);
                FalaMae(0);
                ExercicioMae("greeting", 1, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[0]);
                Evento("exercicio_encerrado", "mother_npc/greeting/1");
                FalaMae(1);
                ExercicioMae("day_conversation", 2, (maeDescricao?.exerciciosWriting ?? mae.exerciciosWriting)[0]);
                Evento("exercicio_encerrado", "mother_npc/day_conversation/2");
                FalaMae(2);
                Explorar("banheiro");
                ExercicioMae("home_changes", 3, (maeDescricao?.exerciciosAlternativas ?? mae.exerciciosAlternativas)[0]);
                ExercicioMae("home_changes", 4, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[1]);
                ExercicioMae("work_conversation", 5, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[2]);
                FalaMae(3);
                Evento("marco_fluxo", "mae_fala_3");
                if (formatoAnterior)
                {
                    FalaPai(1);
                    Evento("marco_fluxo", "pai_fala_1");
                }
                ExercicioPai("work_conversation", 7, (paiDescricao?.exerciciosSpeaking ?? pai.exerciciosSpeaking)[0]);
                if (!formatoAnterior)
                {
                    FalaPai(1);
                    Evento("marco_fluxo", "pai_fala_1");
                }
                ExercicioIrmao("school_and_dog", 8, (irmaoDescricao?.exerciciosSpeaking ?? irmao.exerciciosSpeaking)[0]);
                if (formatoAnterior) FalaIrmao(1);
                ExercicioIrmao("school_and_dog", 9, (irmaoDescricao?.exerciciosSpeaking ?? irmao.exerciciosSpeaking)[1]);
                FalaIrmao(formatoAnterior ? 2 : 1);
                ExercicioIrmao("school_and_dog", 10, (irmaoDescricao?.exerciciosSpeaking ?? irmao.exerciciosSpeaking)[2]);
                if (!formatoAnterior) FalaIrmao(2);
                ExercicioIrmao("school_and_dog", 11, (irmaoDescricao?.exerciciosAlternativas ?? irmao.exerciciosAlternativas)[0]);
                Evento("conversa_encerrada", "brother_npc");
                FalaMae(4);
                Mesa();
                FalaPai(2);
                ExercicioPai("farewell", 12, (paiDescricao?.exerciciosSpeaking ?? pai.exerciciosSpeaking)[1]);
                break;
            case "A2":
                FalaIrmao(0);
                FalaMae(0);
                ExercicioMae("greeting", 1, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[0]);
                Evento("exercicio_encerrado", "mother_npc/greeting/1");
                FalaMae(1);
                ExercicioMae("day_conversation", 2, (maeDescricao?.exerciciosWriting ?? mae.exerciciosWriting)[0]);
                Evento("exercicio_encerrado", "mother_npc/day_conversation/2");
                FalaMae(2);
                Explorar("quarto");
                ExercicioMae("home_changes", 3, (maeDescricao?.exerciciosAlternativas ?? mae.exerciciosAlternativas)[0]);
                ExercicioMae("home_changes", 4, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[1]);
                ExercicioPai("work_conversation", 5, (paiDescricao?.exerciciosSpeaking ?? pai.exerciciosSpeaking)[0]);
                FalaPai(0);
                Evento("marco_fluxo", "pai_fala_0");
                ExercicioIrmao("school_and_dog", 6, (irmaoDescricao?.exerciciosSpeaking ?? irmao.exerciciosSpeaking)[0]);
                FalaIrmao(1);
                ExercicioIrmao("school_and_dog", 7, (irmaoDescricao?.exerciciosSpeaking ?? irmao.exerciciosSpeaking)[1]);
                FalaIrmao(2);
                Evento("marco_fluxo", "irmao_fala_2");
                ExercicioIrmao("pets", 8, (irmaoDescricao?.exerciciosSpeaking ?? irmao.exerciciosSpeaking)[2]);
                Evento("exercicio_encerrado", "brother_npc/pets/8");
                FalaMae(3);
                Mesa();
                FalaPai(1);
                ExercicioMae("farewell", 9, (maeDescricao?.exerciciosCriarFrases ?? mae.exerciciosCriarFrases)[0]);
                break;
            case "A2-B1":
                FalaIrmao(0);
                FalaPai(0);
                ExercicioPai("greeting", 1, (paiDescricao?.exerciciosSpeaking ?? pai.exerciciosSpeaking)[0]);
                FalaMae(0);
                ExercicioMae("routine", 3, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[0]);
                Evento("exercicio_encerrado", "mother_npc/routine/3");
                ExercicioPai("greeting", 2, (paiDescricao?.exerciciosCompletarFrase ?? pai.exerciciosCompletarFrase)[0]);
                Evento("exercicio_encerrado", "father_npc/greeting/2");
                FalaMae(1);
                Explorar("banheiro");
                ExercicioMae("home_changes", 4, (maeDescricao?.exerciciosWriting ?? mae.exerciciosWriting)[0]);
                ExercicioMae("home_changes", 5, (maeDescricao?.exerciciosCriarFrases ?? mae.exerciciosCriarFrases)[0]);
                Evento("exercicio_encerrado", "mother_npc/home_changes/5");
                ExercicioPai("work_conversation", 6, (paiDescricao?.exerciciosSpeaking ?? pai.exerciciosSpeaking)[1]);
                FalaPai(1);
                Evento("marco_fluxo", "pai_fala_1");
                ExercicioMae("work_conversation", 7, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[1]);
                Evento("exercicio_encerrado", "mother_npc/work_conversation/7");
                FalaMae(2);
                ExercicioIrmao("school_and_dog", 8, (irmaoDescricao?.exerciciosCriarFrases ?? irmao.exerciciosCriarFrases)[0]);
                FalaIrmao(1);
                ExercicioIrmao("school_and_dog", 9, (irmaoDescricao?.exerciciosSpeaking ?? irmao.exerciciosSpeaking)[0]);
                FalaIrmao(2);
                ExercicioIrmao("pets", 10, (irmaoDescricao?.exerciciosWriting ?? irmao.exerciciosWriting)[0]);
                Evento("exercicio_encerrado", "brother_npc/pets/10");
                ExercicioIrmao("pets", 11, (irmaoDescricao?.exerciciosSpeaking ?? irmao.exerciciosSpeaking)[1]);
                Evento("conversa_encerrada", "brother_npc");
                FalaMae(3);
                Mesa();
                FalaPai(2);
                ExercicioPai("dinner_plans", 12, (paiDescricao?.exerciciosSpeaking ?? pai.exerciciosSpeaking)[2]);
                FalaMae(4);
                break;
            case "B1":
                FalaIrmao(0);
                FalaMae(0);
                FalaPai(0);
                ExercicioPai("greeting", 1, (paiDescricao?.exerciciosSpeaking ?? pai.exerciciosSpeaking)[0]);
                Evento("exercicio_encerrado", "father_npc/greeting/1");
                ExercicioPai("routine", 2, (paiDescricao?.exerciciosSpeaking ?? pai.exerciciosSpeaking)[1]);
                FalaPai(1);
                Evento("marco_fluxo", "pai_fala_1");
                FalaMae(1);
                Explorar("cozinha");
                ExercicioMae("home_changes", 3, (maeDescricao?.exerciciosWriting ?? mae.exerciciosWriting)[0]);
                ExercicioMae("work_conversation", 4, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[0]);
                Evento("exercicio_encerrado", "mother_npc/work_conversation/4");
                FalaMae(2);
                ExercicioIrmao("school_and_dog", 5, (irmaoDescricao?.exerciciosCriarFrases ?? irmao.exerciciosCriarFrases)[0]);
                FalaIrmao(1);
                ExercicioIrmao("school_and_dog", 6, (irmaoDescricao?.exerciciosSpeaking ?? irmao.exerciciosSpeaking)[0]);
                FalaIrmao(2);
                Evento("marco_fluxo", "irmao_fala_2");
                ExercicioIrmao("pets", 7, (irmaoDescricao?.exerciciosWriting ?? irmao.exerciciosWriting)[0]);
                Evento("exercicio_encerrado", "brother_npc/pets/7");
                FalaMae(3);
                Mesa();
                FalaPai(2);
                ExercicioPai("dinner_plans", 8, (paiDescricao?.exerciciosCompletarFrase ?? pai.exerciciosCompletarFrase)[0]);
                Evento("exercicio_encerrado", "father_npc/dinner_plans/8");
                FalaMae(4);
                ExercicioMae("farewell", 9, (maeDescricao?.exerciciosSpeaking ?? mae.exerciciosSpeaking)[1]);
                Evento("exercicio_encerrado", "mother_npc/farewell/9");
                roteiro.Acao("association.ready", () => { CheckpointJogo.Instance?.CapturarAssociacaoFinal(mae, "farewell", 10); return Task.CompletedTask; });
                ExercicioMae("farewell", 10, (maeDescricao?.exerciciosAssociacao ?? mae.exerciciosAssociacao)[0]);
                break;
        }
        return roteiro;
    }
}
