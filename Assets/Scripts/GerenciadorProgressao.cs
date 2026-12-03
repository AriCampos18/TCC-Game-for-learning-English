using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class GerenciadorProgressao : MonoBehaviour
{
    public static GerenciadorProgressao Instance;
    public ModalFinalManager modalFinalManager;

    public ModalBoasVindasGerenciador modalBoasVindasGerenciador;
    public GameObject modalSelecaoCenario;
    private List<string> ultimosCenarios = new List<string>();

    private int totalExercicios;
    private int exerciciosAcertados;
    private string nivelAtual;

    private int cenariosConcluidos;
    private int quantidadeCenariosIniciais;
    private bool cenarioExtraSolicitado;
    private bool cicloInicializado;

    private int totalExerciciosCiclo;
    private int exerciciosAcertadosCiclo;
    private int totalAvaliavel;
    private const int PlanoMarketA2B1Anterior = 25;
    private const int PlanoMarketA2B1Atual = 23;

    internal bool MarketA2B1ComCaixaAnterior =>
        SessaoCenario.Atual.Nome == "Market" && SessaoCenario.Atual.Nivel == "A2-B1"
        && totalAvaliavel == PlanoMarketA2B1Anterior;

    internal void PreservarPlanoCaixaMarketAnterior()
    {
        if (SessaoCenario.Atual.Nome != "Market" || SessaoCenario.Atual.Nivel != "A2-B1"
            || (totalAvaliavel != PlanoMarketA2B1Atual && totalAvaliavel != PlanoMarketA2B1Anterior))
            return;

        planoVisita.Add(("cashier_npc", "payment_method", 1));
        planoVisita.Add(("cashier_npc", "receipt_choice", 1));
        if (totalAvaliavel == PlanoMarketA2B1Atual)
        {
            totalAvaliavel = PlanoMarketA2B1Anterior;
            AtualizarBarra();
        }
    }
    private HashSet<(string Npc, string Ponto, int Ordem)> planoVisita = new();
    private readonly JArray cenariosAvaliados = new JArray();
    private JArray acertosBarraLegada = new JArray();
    private readonly Dictionary<string, JObject> recuperados = new Dictionary<string, JObject>();

    internal float Aproveitamento => CalcularAproveitamento(
        quantidadeCenariosIniciais, cenarioExtraSolicitado || ModoLivre,
        cenariosAvaliados.Sum(t => Fracao((int)t["correct"], (int)t["graded"])),
        cenarioFinalizado ? 0f
            : Fracao(exerciciosAcertados + recuperados.Count, totalAvaliavel));

    internal static float CalcularAproveitamento(int quantidade, bool extra, float anteriores, float atual) =>
        extra ? 100f * atual : (100f / Math.Max(1, quantidade)) * (anteriores + atual);

    internal static float Fracao(int acertos, int total) =>
        total > 0 ? Math.Clamp(acertos / (float)total, 0f, 1f) : 0f;

    internal static int QuantidadeInicial(string nivel) => nivel is "A1" or "A2" or "B1" ? 2 : 1;

    internal enum DecisaoDesempenho { Nenhuma, Avancar, Extra, Regredir, Manter }

    internal static DecisaoDesempenho DecidirDesempenho(string nivel, bool extra, float acuracia)
    {
        if (extra) return acuracia >= 75f ? DecisaoDesempenho.Avancar : DecisaoDesempenho.Manter;
        if (nivel is not ("A1" or "A1-A2" or "A2" or "A2-B1" or "B1"))
            return DecisaoDesempenho.Nenhuma;
        if (acuracia >= 75f) return DecisaoDesempenho.Avancar;
        return nivel == "A1" || acuracia >= 50f ? DecisaoDesempenho.Extra : DecisaoDesempenho.Regredir;
    }

    private static (string Npc, string Ponto, int Ordem) EtapaDaChave(JObject chave) =>
        ((string)chave["npc_key"], (string)chave["point_key"], (int)chave["ordem"]);

    private void AtualizarBarra() => ProgressoNivelManager.Instance?.AtualizarVisual(Aproveitamento);

    internal bool ModoLivre { get; private set; }

    internal bool EscolherNivelLivre(string nivel)
    {
        if (!ModoLivre || !NivelValido(nivel) || SessaoCenario.Atual.EmJogo
            || !CheckpointJogo.PodeAvancar || DadosJogador.nivelUsuario == nivel)
            return false;
        AtualizarNivelGlobal(nivel);
        LimparAvaliacaoDaVisita();
        IniciarCiclo();
        CheckpointJogo.Instance?.Selecionando();
        return true;
    }

    private bool cenarioFinalizado;
    private int visitaCenario;
    private string checkpointCiclo;
    private readonly List<string> visitasContabilizadas = new List<string>();
    private readonly JArray resultadosCheckpoint = new JArray();

    internal JObject CapturarProgressaoCheckpoint(bool incluirVisita, JObject decisao, JArray processadas)
    {
        if (!cicloInicializado)
            IniciarCiclo();
        var estado = new JObject
        {
            ["cycle_id"] = checkpointCiclo,
            ["completed_visit_ids"] = new JArray(visitasContabilizadas),
            ["initial_scenario_count"] = quantidadeCenariosIniciais,
            ["cycle_totals"] = Totais(totalExerciciosCiclo, exerciciosAcertadosCiclo),
            ["visit_totals"] = incluirVisita ? Totais(totalExercicios, exerciciosAcertados) : Totais(0, 0),
            ["extra_pending"] = cenarioExtraSolicitado,
            ["recent_scenario_ids"] = new JArray(ultimosCenarios.Select(SessaoCenario.Id)),
            ["bar_correct_keys"] = acertosBarraLegada.DeepClone(),
            ["evaluation"] = new JObject
            {
                ["completed"] = cenariosAvaliados.DeepClone(),
                ["planned"] = incluirVisita ? totalAvaliavel : 0,
                ["recovered"] = incluirVisita ? new JArray(recuperados.Values.Select(c => c.DeepClone())) : new JArray()
            },
            ["decision"] = decisao == null ? JValue.CreateNull() : (JToken)decisao.DeepClone(),
            ["processed_decision_ids"] = processadas.DeepClone()
        };
        if (ModoLivre) estado["free_mode_unlocked"] = true;
        return estado;
    }

    private static JObject Totais(int total, int acertos) => new JObject { ["graded"] = total, ["correct"] = acertos };

    internal JArray ResultadosCheckpoint() => (JArray)resultadosCheckpoint.DeepClone();

    internal bool TemResultadoTerminal(string npc, string ponto, int ordem) =>
        SessaoCenario.Atual.Corresponde(visitaCenario) && resultadosCheckpoint.Any(r =>
            (string)r["key"]?["npc_key"] == npc && (string)r["key"]?["point_key"] == ponto
            && (int?)r["key"]?["ordem"] == ordem);

    internal bool? ResultadoRegistrado(ExercicioBase exercicio, InteracaoNPC origem)
    {
        var chave = CheckpointJogo.ChaveExercicio(exercicio, origem, incluirCenario: false);
        if (chave == null || !SessaoCenario.Atual.Corresponde(visitaCenario))
            return null;
        string identidade = CheckpointJogo.IdentidadeExercicio(chave);
        var resultado = resultadosCheckpoint.FirstOrDefault(r =>
            CheckpointJogo.IdentidadeExercicio((JObject)r["key"]) == identidade);
        return (string)resultado?["outcome"] switch { "correct" => true, "failed" => false, _ => null };
    }

    internal void RestaurarCheckpoint(JObject progresso, JArray resultados, bool jaFinalizado, JObject visita)
    {
        ModoLivre = (bool?)progresso["free_mode_unlocked"] == true
            || (progresso["decision"] is JObject decisaoSalva
                && (string)decisaoSalva["kind"] == "complete" && DadosJogador.nivelUsuario == "B1");
        nivelAtual = DadosJogador.nivelUsuario;
        cicloInicializado = true;
        checkpointCiclo = (string)progresso["cycle_id"];
        visitasContabilizadas.Clear();
        visitasContabilizadas.AddRange(progresso["completed_visit_ids"].Values<string>());
        cenariosConcluidos = visitasContabilizadas.Count;
        quantidadeCenariosIniciais = QuantidadeInicial(nivelAtual);
        if ((int?)progresso["initial_scenario_count"] != quantidadeCenariosIniciais)
            Debug.LogWarning($"Progressão: peso do checkpoint ajustado ao nível {nivelAtual}.", this);
        totalExerciciosCiclo = (int)progresso["cycle_totals"]["graded"];
        exerciciosAcertadosCiclo = (int)progresso["cycle_totals"]["correct"];
        cenarioExtraSolicitado = (bool)progresso["extra_pending"];
        totalExercicios = (int)progresso["visit_totals"]["graded"];
        exerciciosAcertados = (int)progresso["visit_totals"]["correct"];
        ultimosCenarios.Clear();
        ultimosCenarios.AddRange(progresso["recent_scenario_ids"].Values<int>().Select(CheckpointJogo.NomeCenario));
        visitaCenario = SessaoCenario.Atual.EmResultado || SessaoCenario.Atual.EmJogo ? SessaoCenario.Atual.Versao : 0;
        cenarioFinalizado = jaFinalizado;
        resultadosCheckpoint.RemoveAll();
        foreach (var resultado in resultados)
            resultadosCheckpoint.Add(resultado.DeepClone());
        cenariosAvaliados.RemoveAll();
        recuperados.Clear();
        acertosBarraLegada = (JArray)progresso["bar_correct_keys"].DeepClone();
        var avaliacao = progresso["evaluation"];
        if (avaliacao != null)
        {
            foreach (var item in avaliacao["completed"])
                if (visitasContabilizadas.Contains((string)item["visit_id"]))
                    cenariosAvaliados.Add(item.DeepClone());
            foreach (JObject chave in avaliacao["recovered"])
                recuperados.TryAdd(CheckpointJogo.IdentidadeExercicio(chave), (JObject)chave.DeepClone());
        }
        else if (visitasContabilizadas.Count == 1)
        {
            var anterior = Totais(totalExerciciosCiclo, exerciciosAcertadosCiclo);
            anterior["visit_id"] = visitasContabilizadas[0];
            cenariosAvaliados.Add(anterior);
        }
        planoVisita.Clear();
        totalAvaliavel = (int?)avaliacao?["planned"] ?? 0;
        if (visita != null && !jaFinalizado)
        {
            string cenario = CheckpointJogo.NomeCenario((int)visita["scenario_id"]);
            string nivelVisita = (string)visita["level"];
            if ((int?)visita["script_format"] != 2)
                planoVisita = SessaoCenario.Atual.Roteiro?.Plano.ToHashSet()
                    ?? LinhaDoTempoExercicios.PlanejarExercicios(cenario, nivelVisita);
            planoVisita.UnionWith(resultados.Select(r => EtapaDaChave((JObject)r["key"])));
            if (MarketA2B1ComCaixaAnterior)
                PreservarPlanoCaixaMarketAnterior();
            if (totalAvaliavel == 0 && (visitaCenario != 0 || resultados.Count > 0))
            {
                totalAvaliavel = planoVisita.Count;
                Debug.Log($"Progressão: checkpoint legado em {cenario}/{nivelVisita}, plano reconstruído com {totalAvaliavel} exercícios.", this);
            }
            else if (totalAvaliavel > 0 && totalAvaliavel != planoVisita.Count)
                Debug.LogWarning($"Progressão: {cenario}/{nivelVisita} tem {planoVisita.Count} exercícios no roteiro atual. Visita retomada com o denominador salvo de {totalAvaliavel}.", this);
        }
        ProgressoNivelManager.Instance?.InicializarBarra();
        AtualizarBarra();
    }

    private void Awake()
    {
        Debug.Log(
            $"[Progressao] Awake | Objeto: {gameObject.name} | " +
            $"Instance antes: {(Instance != null ? Instance.gameObject.name : "NULL")}"
        );

        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                $"[Progressao] Duplicado destruído: {gameObject.name} | " +
                $"Instância mantida: {Instance.gameObject.name}"
            );

            Destroy(gameObject);
            return;
        }

        Instance = this;

        Debug.Log($"[Progressao] Instância definida: {gameObject.name}");
    }

    private void OnDestroy()
    {
        Debug.Log($"[Progressao] OnDestroy: {gameObject.name}");

        if (Instance == this)
            Instance = null;
    }

    // Inicia um novo ciclo de avaliação.
    public void IniciarCiclo() => ReiniciarCiclo(false);

    private void ReiniciarCiclo(bool extra)
    {
        checkpointCiclo = Guid.NewGuid().ToString();
        visitasContabilizadas.Clear();
        cenariosAvaliados.RemoveAll();
        cenariosConcluidos = 0;
        totalExerciciosCiclo = 0;
        exerciciosAcertadosCiclo = 0;
        cenarioExtraSolicitado = extra;
        acertosBarraLegada.RemoveAll();

        nivelAtual = DadosJogador.nivelUsuario;

        if (!NivelValido(nivelAtual))
        {
            Debug.LogError("Nível inválido: " + nivelAtual);
            cicloInicializado = false;
            return;
        }

        quantidadeCenariosIniciais = QuantidadeInicial(nivelAtual);

        cicloInicializado = true;
        ProgressoNivelManager.Instance?.InicializarBarra();

        Debug.Log(
            $"Novo ciclo: nível {nivelAtual} | " +
            $"Cenários iniciais: {quantidadeCenariosIniciais}"
        );
    }

    

    // Chamado quando um cenário começa.
    public void IniciarCenario()
    {
        if (!SessaoCenario.Atual.EmJogo || SessaoCenario.Atual.Corresponde(visitaCenario))
            return;
        LimparAvaliacaoDaVisita();
        if (!cicloInicializado)
            IniciarCiclo();

        if (!cicloInicializado)
            return;

        visitaCenario = SessaoCenario.Atual.Versao;
        cenarioFinalizado = false;
        nivelAtual = SessaoCenario.Atual.Nivel;
        planoVisita = SessaoCenario.Atual.Roteiro?.Plano.ToHashSet()
            ?? LinhaDoTempoExercicios.PlanejarExercicios(SessaoCenario.Atual.Nome, nivelAtual);
        totalAvaliavel = planoVisita.Count;
        AtualizarBarra();
    }

    private void LimparAvaliacaoDaVisita()
    {
        visitaCenario = 0;
        totalExercicios = 0;
        exerciciosAcertados = 0;
        totalAvaliavel = 0;
        planoVisita.Clear();
        resultadosCheckpoint.RemoveAll();
        recuperados.Clear();
    }

    public void RegistrarResultado(
        ExercicioBase exercicio,
        bool acertou,
        InteracaoNPC origem = null)
    {
        if (!SessaoCenario.Atual.EmJogo || !SessaoCenario.Atual.Corresponde(visitaCenario)
            || cenarioFinalizado || exercicio == null || origem == null || origem.Cenario != SessaoCenario.Atual.Nome)
            return;

        var chave = CheckpointJogo.ChaveExercicio(exercicio, origem, incluirCenario: false);
        if (chave == null)
        {
            Debug.LogError("Exerc?cio avali?vel sem chave de roteiro. O resultado n?o pode ser persistido.", this);
            return;
        }
        string identidade = CheckpointJogo.IdentidadeExercicio(chave);
        if (resultadosCheckpoint.Any(r => CheckpointJogo.IdentidadeExercicio((JObject)r["key"]) == identidade))
            return;

        if (!planoVisita.Contains(EtapaDaChave(chave)))
            Debug.LogWarning($"Progressão: exercício executado fora do plano da visita ({identidade}). O resultado será registrado com o denominador de {totalAvaliavel}.", this);

        totalExercicios++;
        var resultado = new JObject { ["key"] = chave, ["outcome"] = acertou ? "correct" : "failed" };
        if (!acertou)
            resultado["incorrect_attempts"] = 3;
        resultadosCheckpoint.Add(resultado);
        if (acertou)
            exerciciosAcertados++;
        AtualizarBarra();

        Debug.Log(
            $"Exercícios do cenário: {totalExercicios} | " +
            $"Acertos: {exerciciosAcertados}"
        );
    }

    internal void RegistrarExercicioPulado(ExercicioBase exercicio, InteracaoNPC origem)
    {
        if (!SessaoCenario.Atual.EmJogo || !SessaoCenario.Atual.Corresponde(visitaCenario)
            || cenarioFinalizado || origem == null || origem.Cenario != SessaoCenario.Atual.Nome)
            return;
        var chave = CheckpointJogo.ChaveExercicio(exercicio, origem, incluirCenario: false);
        if (chave == null || TemResultadoTerminal((string)chave["npc_key"], (string)chave["point_key"], (int)chave["ordem"]))
            return;
        resultadosCheckpoint.Add(new JObject { ["key"] = chave, ["outcome"] = "skipped" });
    }

    internal void RecuperarAcerto(ExercicioBase exercicio, InteracaoNPC origem)
    {
        if (!SessaoCenario.Atual.EmJogo || !SessaoCenario.Atual.Corresponde(visitaCenario)
            || cenarioFinalizado || origem == null || origem.Cenario != SessaoCenario.Atual.Nome)
            return;

        var chave = CheckpointJogo.ChaveExercicio(exercicio, origem, incluirCenario: false);
        if (chave == null) return;
        string identidade = CheckpointJogo.IdentidadeExercicio(chave);
        if (!resultadosCheckpoint.Any(r => (string)r["outcome"] == "failed"
            && CheckpointJogo.IdentidadeExercicio((JObject)r["key"]) == identidade))
            return;
        if (recuperados.TryAdd(identidade, chave))
            AtualizarBarra();
    }

    public float CalcularAcuracia() => Aproveitamento;

    internal bool DeveExibirDecisaoDiretamente =>
        !ModoLivre && PodeFinalizarVisita && totalExercicios > 0 && totalAvaliavel > 0
        && (cenarioExtraSolicitado || cenariosConcluidos + 1 >= quantidadeCenariosIniciais);

    private bool PodeFinalizarVisita =>
        SessaoCenario.Atual.EmResultado && SessaoCenario.Atual.Corresponde(visitaCenario) && !cenarioFinalizado;

    public string FinalizarCenario()
    {
        if (!PodeFinalizarVisita)
            return "CenarioJaFinalizado";

        if (ModoLivre)
        {
            float desempenho = Aproveitamento;
            cenarioFinalizado = true;
            modalFinalManager.MostrarResultadoModoLivre(visitaCenario, desempenho);
            return "ModoLivre";
        }

        float aproveitamentoExtra = cenarioExtraSolicitado ? Aproveitamento : 0f;
        cenarioFinalizado = true;

        if (totalExercicios == 0 || totalAvaliavel == 0)
        {
            Debug.LogWarning(
                "Cenário sem exercícios registrados. " +
                "A avaliação não será realizada."
            );

            AbrirSelecaoCenario();
            return "SemExercicios";
        }

        // O cenário extra é avaliado separadamente.
        if (cenarioExtraSolicitado)
        {
            float acuraciaExtra = aproveitamentoExtra;

            Debug.Log(
                $"Acurácia do cenário extra: {acuraciaExtra:F1}%"
            );

            if (DecidirDesempenho(nivelAtual, true, acuraciaExtra) == DecisaoDesempenho.Avancar)
            {
                AvancarOuConcluir();
            }
            else
            {
                // Não atingiu 75% no cenário extra.
                // Permanece no nível atual e reinicia o ciclo.
                MostrarResultado(
                    "Manter",
                    nivelAtual,
                    nivelAtual
                );
            }

            return "AvaliacaoExtraFinalizada";
        }

        // Acumula os resultados dos cenários iniciais.
        totalExerciciosCiclo += totalExercicios;
        exerciciosAcertadosCiclo += exerciciosAcertados;
        cenariosConcluidos++;
        string visitaId = CheckpointJogo.Instance?.VisitaId;
        var registro = Totais(totalAvaliavel, exerciciosAcertados + recuperados.Count);
        registro["visit_id"] = visitaId;
        cenariosAvaliados.Add(registro);
        if (visitaId != null)
            visitasContabilizadas.Add(visitaId);
        AtualizarBarra();

        Debug.Log(
            $"Cenários iniciais concluídos: {cenariosConcluidos} | " +
            $"Acurácia inicial: {Aproveitamento:F1}%"
        );

        // Ainda faltam cenários iniciais.
        if (cenariosConcluidos < quantidadeCenariosIniciais)
        {
            AbrirSelecaoCenario();

            return "ContinuarCenarios";
        }

        // Todos os cenários iniciais foram concluídos.
        AvaliarCiclo();

        return "AvaliacaoProcessada";
    }

    // Avalia a acurácia dos cenários iniciais.
    private void AvaliarCiclo()
    {
        float acuracia = Aproveitamento;

        nivelAtual = DadosJogador.nivelUsuario;

        Debug.Log(
            $"Acurácia inicial do nível {nivelAtual}: " +
            $"{acuracia:F1}%"
        );

        switch (DecidirDesempenho(nivelAtual, false, acuracia))
        {
            case DecisaoDesempenho.Avancar:
                AvancarOuConcluir();
                break;
            case DecisaoDesempenho.Extra:
                SolicitarCenarioExtra();
                break;
            case DecisaoDesempenho.Regredir:
                RegredirNivel();
                break;
        }
    }

    // Solicita um cenário extra e separa suas métricas.
    private void SolicitarCenarioExtra()
    {
        ReiniciarCiclo(true);

        Debug.Log(
            "Será necessário concluir um cenário extra. " +
            "A avaliação será feita separadamente."
        );

        MostrarResultadoNoModal("CenarioExtra", nivelAtual, nivelAtual);
    }

    private void AvancarOuConcluir()
    {
        string nivelAnterior = nivelAtual;

        if (nivelAtual == "A1")
        {
            AtualizarNivelGlobal("A1-A2");
        }
        else if (nivelAtual == "A1-A2")
        {
            AtualizarNivelGlobal("A2");
        }
        else if (nivelAtual == "A2")
        {
            AtualizarNivelGlobal("A2-B1");
        }
        else if (nivelAtual == "A2-B1")
        {
            AtualizarNivelGlobal("B1");
        }
        else if (nivelAtual == "B1")
        {
            ModoLivre = true;
            // O usuário concluiu o nível final.
            MostrarResultado(
                "Concluido",
                nivelAnterior,
                nivelAnterior
            );

            return;
        }

        MostrarResultado(
            "Avancar",
            nivelAnterior,
            DadosJogador.nivelUsuario
        );
    }

    private void RegredirNivel()
    {
        string nivelAnterior = nivelAtual;
        string nivelNovo;

        if (nivelAtual == "B1")
            nivelNovo = "A2-B1";
        else if (nivelAtual == "A2-B1")
            nivelNovo = "A2";
        else if (nivelAtual == "A2")
            nivelNovo = "A1-A2";
        else if (nivelAtual == "A1-A2")
            nivelNovo = "A1";
        else
        {
            MostrarResultado(
                "Manter",
                nivelAtual,
                nivelAtual
            );

            return;
        }

        AtualizarNivelGlobal(nivelNovo);

        MostrarResultado(
            "Regredir",
            nivelAnterior,
            nivelNovo
        );
    }

    private void AtualizarNivelGlobal(string novoNivel)
    {
        nivelAtual = novoNivel;
        DadosJogador.nivelUsuario = novoNivel;
    }

    private void MostrarResultado(string resultado, string nivelAnterior, string nivelNovo)
    {
        IniciarCiclo();

        MostrarResultadoNoModal(
            resultado,
            nivelAnterior,
            nivelNovo
        );
    }

    public void AbrirSelecaoCenario()
    {
        if (SessaoCenario.Atual.EmJogo)
            return;

        SessaoCenario.Atual.Encerrar();
        LimparAvaliacaoDaVisita();
        AtualizarBarra();
        MissionManager.Instance?.EncerrarCenario();
        modalFinalManager?.LimparVisita();
        GameProgress.EstaEmDialogo = false;
        if (modalSelecaoCenario != null)
        {
            modalSelecaoCenario.SetActive(true);
        }
        else
        {
            Debug.LogError(
                "Modal de seleção de cenário não foi associado."
            );
        }
    }

    private void AbrirModalAvisoProximoNivel(
        string resultado,
        string nivelAnterior,
        string nivelNovo)
    {
        if (modalBoasVindasGerenciador != null)
        {
            modalBoasVindasGerenciador.AbrirModal(
                ModalBoasVindasGerenciador.TipoModal.AvisoProgressao,
                resultado,
                nivelAnterior,
                nivelNovo
            );
        }
        else
        {
            Debug.LogError(
                "ModalBoasVindasGerenciador não foi associado."
            );
        }
    }

    // Registra o cenário escolhido e mantém apenas os dois últimos cenários do histórico.
    public void RegistrarCenarioEscolhido(string cenario)
    {
        if (!PodeSelecionarCenario(cenario))
        {
            Debug.LogWarning(
                "Esse cenário está bloqueado: " + cenario
            );
            return;
        }

        ultimosCenarios.Add(cenario);

        if (ultimosCenarios.Count > 2)
        {
            ultimosCenarios.RemoveAt(0);
        }

        Debug.Log(
            "Últimos cenários: " +
            string.Join(", ", ultimosCenarios)
        );
    }

    public void MostrarResultadoNoModal(
        string resultado,
        string nivelAnterior,
        string nivelNovo)
    {
        if (modalFinalManager != null)
        {
            modalFinalManager.MostrarResultado(
                resultado,
                nivelAnterior,
                nivelNovo
            );
        }
        else
        {
            Debug.LogError(
                "ModalFinalManager não foi associado."
            );
        }
    }

    public void ContinuarParaSelecao()
    {
        AbrirSelecaoCenario();
    }

    private bool NivelValido(string nivel)
    {
        return nivel == "A1" ||
               nivel == "A2" ||
               nivel == "B1" ||
               nivel == "A1-A2" ||
               nivel == "A2-B1";
    }

    public bool PodeSelecionarCenario(string cenario)
    {
        return SessaoCenario.Conhecido(cenario) && !ultimosCenarios.Contains(cenario);
    }

    // Mantém compatibilidade com chamadas antigas.
    public string AvaliarProgressao()
    {
        return FinalizarCenario();
    }
}
