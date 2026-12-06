using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System.Threading;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class ExercicioRevisao
{
    public TipoExercicio tipo;
    public ExercicioBase exercicio;
    public string contextoNpc;
    public string cenario;
    public InteracaoNPC npcOrigem;
    public bool aguardandoAssociacao;
}

public class RevisaoManager : MonoBehaviour
{
    public static RevisaoManager Instance;

    private readonly List<ExercicioRevisao> exerciciosErrados =
        new List<ExercicioRevisao>();

    private readonly JArray revisadosCheckpoint = new JArray();
    internal JArray CapturarRevisadosCheckpoint() => (JArray)revisadosCheckpoint.DeepClone();

    private string cenarioAtual;
    private int visitaAtual;
    private bool finalizacaoEmAndamento;
    private bool cenarioFinalizado;
    private AvisoCompacto avisoFalhaRevisao;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        avisoFalhaRevisao?.Dispose();
        if (Instance == this)
            Instance = null;
    }

    public void IniciarCenario(string cenario)
    {
        if (string.IsNullOrWhiteSpace(cenario))
        {
            Debug.LogError("Não é possível iniciar a revisão sem identificar o cenário.");
            return;
        }

        if (!SessaoCenario.Atual.Permite(cenario))
            return;

        avisoFalhaRevisao?.Dispose();
        avisoFalhaRevisao = null;
        cenarioAtual = cenario;
        visitaAtual = SessaoCenario.Atual.Versao;
        finalizacaoEmAndamento = false;
        cenarioFinalizado = false;
        AvisoConfirmado = false;
        exerciciosErrados.Clear();
        revisadosCheckpoint.RemoveAll();
    }

    internal bool AvisoConfirmado { get; private set; }
    internal void RestaurarEstadoDoAviso(bool confirmado) => AvisoConfirmado = confirmado;

    public bool DeveAdiarAssociacoes
    {
        get { return cenarioAtual == "Market"; }
    }

    public void RegistrarErro(
        TipoExercicio tipo,
        ExercicioBase exercicio,
        string contextoNpc,
        InteracaoNPC npcOrigem)
    {
        if (!ValidarContextoRegistro(exercicio, npcOrigem))
            return;

        bool jaRegistrado = exerciciosErrados.Exists(item =>
            item.cenario == cenarioAtual
            && ReferenceEquals(item.exercicio, exercicio)
            && !item.aguardandoAssociacao);

        if (jaRegistrado)
            return;

        exerciciosErrados.Add(new ExercicioRevisao()
        {
            tipo = tipo,
            exercicio = exercicio,
            contextoNpc = contextoNpc,
            cenario = cenarioAtual,
            npcOrigem = npcOrigem,
            aguardandoAssociacao = false
        });
    }

    public void RegistrarAssociacao(
        ExercicioAssociacao exercicio,
        InteracaoNPC npcOrigem)
    {
        if (!ValidarContextoRegistro(exercicio, npcOrigem))
            return;

        bool jaRegistrado = exerciciosErrados.Exists(item =>
            item.cenario == cenarioAtual
            && item.aguardandoAssociacao
            && ReferenceEquals(item.exercicio, exercicio));

        if (jaRegistrado)
            return;

        exerciciosErrados.Add(new ExercicioRevisao()
        {
            tipo = TipoExercicio.Associacao,
            exercicio = exercicio,
            cenario = cenarioAtual,
            npcOrigem = npcOrigem,
            aguardandoAssociacao = true
        });
    }

    public List<ExercicioRevisao> GetAssociacoesPendentes(string cenario)
    {
        return exerciciosErrados.FindAll(item =>
            item.cenario == cenario && item.aguardandoAssociacao);
    }

    public void ConcluirAssociacao(ExercicioBase exercicio)
    {
        exerciciosErrados.RemoveAll(item =>
            item.cenario == cenarioAtual
            && item.aguardandoAssociacao
            && ReferenceEquals(item.exercicio, exercicio));
    }

    public List<ExercicioRevisao> GetExerciciosErrados(string cenario)
    {
        return exerciciosErrados.FindAll(item =>
            item.cenario == cenario && !item.aguardandoAssociacao);
    }

    internal void RegistrarAssociacaoRevisada(ExercicioBase exercicio, InteracaoNPC npc)
    {
        if (!ValidarContextoRegistro(exercicio, npc))
            return;
        var chave = CheckpointJogo.ChaveExercicio(exercicio, npc, false);
        if (chave == null)
            return;
        var item = exerciciosErrados.Find(e => !e.aguardandoAssociacao && e.cenario == cenarioAtual
            && ReferenceEquals(e.exercicio, exercicio) && e.npcOrigem == npc);
        if (item == null)
            return;

        FinalizarRevisao(item, chave);
        CheckpointJogo.Instance?.CapturarRevisao(cenarioAtual, visitaAtual);
    }

    private void FinalizarRevisao(ExercicioRevisao item, JObject chave)
    {
        if (exerciciosErrados.Remove(item) && chave != null)
            revisadosCheckpoint.Add(chave);
    }

    internal JArray CapturarFilaCheckpoint(string cenario)
    {
        var fila = new JArray();
        foreach (var item in GetExerciciosErrados(cenario))
        {
            var ex = item.exercicio;
            var chave = CheckpointJogo.ChaveExercicio(ex, item.npcOrigem, false);
            if (chave == null || ex.idExercise <= 0 || ex.nivelBanco != SessaoCenario.Atual.Nivel
                || item.contextoNpc?.Length > 2048 || item.contextoNpc?.Contains("\0") == true)
                return null;
            var dados = new JObject();
            if (item.contextoNpc != null) dados["npc_line"] = item.contextoNpc;
            if (ex.reviewGreeting != null) dados["greeting"] = ex.reviewGreeting;
            if (ex.reviewTotal != null) dados["total"] = ex.reviewTotal;
            if (ex.reviewPeriod != null) dados["period"] = ex.reviewPeriod;
            if (dados.HasValues) chave["context"] = dados;
            fila.Add(chave);
        }
        return fila;
    }

    internal async Task<bool> RestaurarFilaCheckpoint(string cenario, int visita, JArray fila, JArray revisados,
        CancellationToken token, bool agruparPorNpc = false)
    {
        var itens = new List<ExercicioRevisao>();
        var chaves = new HashSet<string>();
        var catalogos = new Dictionary<string, ExerciseLoadResult>();
        var npcsComVariosPontos = agruparPorNpc
            ? fila.GroupBy(chave => (string)chave["npc_key"])
                .Where(grupo => grupo.Select(chave => (string)chave["point_key"]).Distinct().Skip(1).Any())
                .Select(grupo => grupo.Key).ToHashSet()
            : new HashSet<string>();
        CheckpointJogo.Instance?.DiagnosticarEtapa($"review queue: {fila.Count} pending, {revisados.Count} completed");
        foreach (var chave in fila)
        {
            if (!SessaoCenario.Atual.Permite(cenario, visita) || token.IsCancellationRequested)
                return false;
            string npcKey = (string)chave["npc_key"];
            string ponto = (string)chave["point_key"];
            string nivel = SessaoCenario.Atual.Nivel;
            int ordem = (int)chave["ordem"];
            if (!chaves.Add($"{npcKey}/{ponto}/{ordem}") || ExerciseManager.Instance == null)
                return false;
            var npc = FindObjectsByType<InteracaoNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(n => n.Cenario == cenario && n.CheckpointNpcKey == npcKey);
            if (npc == null)
                return false;

            string itemDiagnostico = cenario == "Restaurant" && nivel == "A2" && npcKey == "restaurant_waiter_npc"
                && ponto == "bill_request" && ordem == 1 ? "Restaurant A2 bill_request/1" : $"item {itens.Count + 1}";
            ExerciseLoadResult catalogo = null;
            if (npcsComVariosPontos.Contains(npcKey))
            {
                if (!catalogos.TryGetValue(npcKey, out catalogo))
                {
                    CheckpointJogo.Instance?.DiagnosticarEtapa($"review queue: load NPC catalog for {npcKey}");
                    catalogo = await ExerciseManager.Instance.LoadForNpcAsync(npcKey, nivel, token);
                    catalogos.Add(npcKey, catalogo);
                }
            }
            if (catalogo == null || !catalogo.Success || !catalogo.ByPoint.ContainsKey(ponto))
            {
                CheckpointJogo.Instance?.DiagnosticarEtapa($"review queue: load catalog for {itemDiagnostico}");
                catalogo = await ExerciseManager.Instance.LoadForPointAsync(npcKey, ponto, nivel, token);
            }
            CheckpointJogo.Instance?.DiagnosticarEtapa($"review queue: validate {itemDiagnostico}, catalog success={catalogo.Success}");
            if (!SessaoCenario.Atual.Permite(cenario, visita) || token.IsCancellationRequested
                || !catalogo.Success || !catalogo.ByPoint.TryGetValue(ponto, out var exercicios))
                return false;
            int? id = (int?)chave["exercise_id"];
            var item = exercicios.SingleOrDefault(e => e.Exercise.ordemBanco == ordem
                && e.Exercise.nivelBanco == nivel && (!id.HasValue || e.Exercise.idExercise == id.Value));
            if (item == null)
            {
                CheckpointJogo.Instance?.DiagnosticarEtapa($"review queue: no matching key, level, order and ID for {itemDiagnostico}");
                return false;
            }
            CheckpointJogo.Instance?.DiagnosticarEtapa($"review queue: reconstruct {itemDiagnostico}");

            var ex = item.Exercise.CopiarParaRevisaoCheckpoint();
            var dados = chave["context"];
            if (ex is ExercicioSpeaking speaking && npc is CashierNPC)
            {
                string saudacao = (string)dados?["greeting"];
                string total = (string)dados?["total"];
                if (saudacao != null && (ponto != "greeting" || ordem != 1
                    || (nivel != "A1-A2" && nivel != "A2" && nivel != "B1")
                    || (saudacao != "Good morning!" && saudacao != "Good afternoon!" && saudacao != "Good evening!")))
                    return false;
                if (total != null && (ponto != "purchase_total" || ordem != 2 || (nivel != "A2" && nivel != "B1")
                    || !System.Text.RegularExpressions.Regex.IsMatch(total, @"\A[0-9]{1,8}(?:[.,][0-9]{1,2})?\z")))
                    return false;
                speaking = CashierNPC.PreencherSpeaking(speaking, saudacao, total);
                bool TemMarcador(string texto) => texto?.Contains("{{total}}") == true || texto?.Contains("{{greeting}}") == true;
                if (TemMarcador(speaking.enunciado) || speaking.opcoesFala?.Any(TemMarcador) == true)
                    return false;
                ex = speaking;
            }
            if (ex is ExercicioBlocos blocos && npc is RecepcionistHotelNPC
                && ponto == "reservation" && nivel == "A2" && ordem == 1)
            {
                string periodo = (string)dados?["period"];
                if (periodo != "morning" && periodo != "afternoon" && periodo != "night")
                    return false;
                ex = RecepcionistHotelNPC.PreencherPeriodo(blocos, periodo);
            }
            if (ex is ExercicioWriting writing)
                writing.respostaJogador = null;

            itens.Add(new ExercicioRevisao { tipo = item.Tipo, exercicio = ex, contextoNpc = (string)dados?["npc_line"],
                cenario = cenario, npcOrigem = npc });
        }

        if (!SessaoCenario.Atual.Permite(cenario, visita) || token.IsCancellationRequested || visitaAtual != visita)
            return false;
        exerciciosErrados.AddRange(itens);
        foreach (var chave in revisados)
            revisadosCheckpoint.Add(chave.DeepClone());
        CheckpointJogo.Instance?.DiagnosticarEtapa("review queue rebuilt");
        return true;
    }

    public bool TemRevisao(string cenario)
    {
        return exerciciosErrados.Exists(item =>
            item.cenario == cenario && !item.aguardandoAssociacao);
    }

    public async Task<bool> FazerRevisao(
        InteracaoNPC npcApresentador,
        ModalExercicio modalOverride = null,
        GameObject avisoRevisaoOverride = null,
        GameObject legendaOverride = null)
    {
        int visita = visitaAtual;
        string cenario = cenarioAtual;
        if (!SessaoCenario.Atual.Permite(cenario, visita))
        {
            Debug.LogError("Não é possível executar a revisão sem identificar o cenário atual.");
            return false;
        }

        if (npcApresentador == null || npcApresentador.Cenario != cenarioAtual)
        {
            Debug.LogError("Não é possível executar a revisão sem um NPC apresentador.");
            return false;
        }

        VincularApresentacao(npcApresentador, ref modalOverride, ref legendaOverride);
        List<ExercicioRevisao> associacoes =
            GetAssociacoesPendentes(cenarioAtual);

        foreach (ExercicioRevisao item in associacoes)
        {
            ModalExercicio modalExercicio = ObterModalExercicio(modalOverride);
            if (modalExercicio == null)
                return false;

            GameObject modalLegenda = ObterModalLegenda(legendaOverride);
            InteracaoNPC npcDoExercicio = ObterNpcDoExercicio(
                item,
                npcApresentador
            );
            if (npcDoExercicio == null)
                return false;

            if (!await AbrirExercicioRevisao(
                    modalExercicio,
                    npcDoExercicio,
                    modalLegenda,
                    TipoExercicio.Associacao,
                    item.exercicio,
                    false,
                    true))
            {
                return false;
            }

            exerciciosErrados.Remove(item);
        }

        CheckpointJogo.Instance?.CapturarRevisao(cenario, visita);
        List<ExercicioRevisao> revisoes =
            GetExerciciosErrados(cenarioAtual);

        if (revisoes.Count > 0)
        {
            CheckpointJogo.Instance?.DiagnosticarEtapa("review modal: resolve exercise panel and review notice");
            ModalExercicio modalExercicio = ObterModalExercicio(modalOverride);
            if (modalExercicio == null)
                return false;

            GameObject modalLegenda = ObterModalLegenda(legendaOverride);
            GameObject modalAvisoRevisao =
                ObterModalAvisoRevisao(avisoRevisaoOverride);

            if (!AvisoConfirmado)
            {
                if (!await ApresentarAvisoRevisao(modalAvisoRevisao, npcApresentador, cenario, visita))
                    return false;
                AvisoConfirmado = true;
                CheckpointJogo.Instance?.CapturarRevisao(cenario, visita);
            }

            foreach (ExercicioRevisao item in revisoes)
            {
                string enunciadoOriginal = item.exercicio.enunciado;
                InteracaoNPC npcDoExercicio = ObterNpcDoExercicio(
                    item,
                    npcApresentador
                );
                if (npcDoExercicio == null)
                    return false;

                bool speakingLivre = item.tipo == TipoExercicio.Speaking
                    && item.exercicio is ExercicioSpeaking speaking && speaking.modoLivre;
                bool contextoVisual = item.tipo == TipoExercicio.Alternativas
                    || item.tipo == TipoExercicio.Writing
                    || (item.tipo == TipoExercicio.Speaking && !speakingLivre);
                if (speakingLivre)
                {
                    item.exercicio.enunciado =
                        "Context: " + item.contextoNpc + "\n\n" + enunciadoOriginal;
                }

                try
                {
                    if (!await AbrirExercicioRevisao(
                            modalExercicio,
                            npcDoExercicio,
                            modalLegenda,
                            item.tipo,
                            item.exercicio,
                            contextoVisual: contextoVisual ? item.contextoNpc : null))
                    {
                        return false;
                    }

                    FinalizarRevisao(item, CheckpointJogo.ChaveExercicio(item.exercicio, item.npcOrigem, false));
                }
                finally
                {
                    item.exercicio.enunciado = enunciadoOriginal;
                }

                CheckpointJogo.Instance?.CapturarRevisao(cenario, visita);
            }
        }

        Limpar(cenarioAtual);
        return true;
    }

    public async Task<bool> ExecutarRevisaoEExibirModalFinal(
        InteracaoNPC npcApresentador,
        ModalExercicio modalOverride = null,
        GameObject avisoRevisaoOverride = null,
        GameObject legendaOverride = null)
    {
        int visita = visitaAtual;
        if (!SessaoCenario.Atual.Permite(cenarioAtual, visita) || finalizacaoEmAndamento || cenarioFinalizado)
            return false;

        if (npcApresentador == null || npcApresentador.Cenario != cenarioAtual)
        {
            Debug.LogError("Não é possível finalizar o cenário sem um NPC apresentador.");
            return false;
        }

        GerenciadorProgressao gerenciador =
            GerenciadorProgressao.Instance;
        if (gerenciador == null || gerenciador.modalFinalManager == null)
        {
            Debug.LogError("GerenciadorProgressao ou ModalFinalManager não está configurado.");
            return false;
        }

        FirstPlayerController jogador = npcApresentador.movimentoPlayer;
        if (jogador == null)
            jogador = FindObjectOfType<FirstPlayerController>();

        if (jogador == null)
        {
            Debug.LogError("FirstPlayerController não está disponível para bloquear o jogador.");
            return false;
        }

        finalizacaoEmAndamento = true;
        GameProgress.EstaEmDialogo = true;
        jogador.DesativarControle();

        bool revisaoConcluida = false;
        try
        {
            avisoFalhaRevisao?.Dispose();
            avisoFalhaRevisao = null;
            VincularApresentacao(npcApresentador, ref modalOverride, ref legendaOverride);
            revisaoConcluida = await FazerRevisao(npcApresentador, modalOverride, avisoRevisaoOverride, legendaOverride);
        }
        catch (System.Exception erro)
        {
            CheckpointJogo.DiagnosticarFalha("review finalization", erro, this);
        }
        finally
        {
            if (SessaoCenario.Atual.Permite(cenarioAtual, visita) && !cenarioFinalizado)
            {
                finalizacaoEmAndamento = false;
                if (revisaoConcluida)
                {
                    GameProgress.EstaEmDialogo = false;
                    jogador.AtivarControle();
                    if (npcApresentador.crosshair != null)
                        npcApresentador.crosshair.SetActive(true);
                }
                else
                {
                    ExibirFalhaRevisao(npcApresentador, modalOverride, visita);
                }
            }
        }

        if (!revisaoConcluida || !SessaoCenario.Atual.Permite(cenarioAtual, visita))
            return false;

        cenarioFinalizado = true;
        gerenciador.modalFinalManager.MostrarResultadoDaVisita(
            visita, "ContinuarCenarios",
            DadosJogador.nivelUsuario,
            DadosJogador.nivelUsuario
        );

        return true;
    }

    public void Limpar(string cenario)
    {
        exerciciosErrados.RemoveAll(item => item.cenario == cenario);
    }

    private bool ValidarContextoRegistro(
        ExercicioBase exercicio,
        InteracaoNPC npcOrigem)
    {
        if (!SessaoCenario.Atual.Permite(cenarioAtual, visitaAtual))
        {
            Debug.LogError("Não é possível registrar exercício sem identificar o cenário atual.");
            return false;
        }

        if (exercicio == null)
        {
            Debug.LogError("Não é possível registrar um exercício nulo para revisão.");
            return false;
        }

        if (npcOrigem == null || npcOrigem.Cenario != cenarioAtual)
        {
            Debug.LogError("Não é possível registrar exercício sem identificar o NPC de origem.");
            return false;
        }

        return true;
    }

    private static void VincularApresentacao(InteracaoNPC npc, ref ModalExercicio modal, ref GameObject legenda)
    {
        (ModalExercicio exercicio, GameObject texto) referencias = npc switch
        {
            VisitorCenterNPC origem => (origem.modalExercicio, origem.modalLegenda),
            checkinNPC origem => (origem.modalExercicio, origem.modalLegenda),
            ClothingSellerNPC origem => (origem.modalExercicio, origem.modalLegenda),
            RecepcionistHotelNPC origem => (origem.modalExercicio, origem.modalLegenda),
            motherNPC origem => (origem.modalExercicio, origem.modalLegenda),
            RestaurantWaiterNPC origem => (origem.modalExercicio, origem.modalLegenda),
            SecretaryCollegeNPC origem => (origem.modalExercicio, origem.modalLegenda),
            CashierNPC origem => (origem.modalExercicio, origem.modalLegenda),
            _ => (null, null)
        };
        if (modal == null) modal = referencias.exercicio;
        if (legenda == null) legenda = referencias.texto;
    }

    private void ExibirFalhaRevisao(InteracaoNPC npc, ModalExercicio modal, int visita)
    {
        if (modal != null && modal.panel != null && modal.panel.activeSelf) modal.Fechar();
        if (npc.crosshair != null) npc.crosshair.SetActive(false);
        npc.movimentoPlayer?.DesativarControle();
        GameProgress.EstaEmDialogo = true;
        ModoJogoManager.Instance?.DefinirModoUI(true);
        var painel = VinculosModaisTcc.Painel(npc.gameObject, "ModalErroAviso");
        avisoFalhaRevisao = AvisoCompacto.AbrirNoPainel(painel,
            "Revisão indisponível.\nRetome pelo checkpoint.", inferior: false);
        Debug.LogError($"Revisão interrompida em {cenarioAtual}. A visita e as pendências foram mantidas.", this);
        if (avisoFalhaRevisao != null)
            CheckpointJogo.Instance?.ConfirmarAberturaRevisao(visita);
    }

    private ModalExercicio ObterModalExercicio(ModalExercicio modalOverride)
    {
        ModalExercicio modal = modalOverride;
        if (modal == null)
            modal = FindAnyObjectByType<ModalExercicio>(FindObjectsInactive.Include);

        if (modal == null || modal.panel == null)
        {
            Debug.LogError("ModalExercicio ou painel não está configurado para a revisão.");
            return null;
        }

        return modal;
    }

    private GameObject ObterModalAvisoRevisao(GameObject modalOverride)
    {
        if (modalOverride != null)
            return modalOverride;

        var gerenciadorBoasVindas = GerenciadorProgressao.Instance?.modalBoasVindasGerenciador;
        if (gerenciadorBoasVindas == null)
            gerenciadorBoasVindas = FindAnyObjectByType<ModalBoasVindasGerenciador>(FindObjectsInactive.Include);

        if (gerenciadorBoasVindas == null)
            return null;

        return gerenciadorBoasVindas.modalAvisoRevisao;
    }

    private GameObject ObterModalLegenda(GameObject legendaOverride)
    {
        if (legendaOverride != null)
            return legendaOverride;

        ModalLegenda legenda = FindAnyObjectByType<ModalLegenda>(FindObjectsInactive.Include);
        return legenda != null ? legenda.gameObject : null;
    }

    private InteracaoNPC ObterNpcDoExercicio(
        ExercicioRevisao exercicio,
        InteracaoNPC npcApresentador)
    {
        if (cenarioAtual == "Market")
            return npcApresentador;

        if (exercicio.npcOrigem == null)
        {
            Debug.LogError(
                "O exercício de revisão não tem NPC de origem associado."
            );
            return null;
        }

        return exercicio.npcOrigem;
    }

    private async Task<bool> ApresentarAvisoRevisao(GameObject aviso, InteracaoNPC npc, string cenario, int visita,
        CancellationToken token = default)
    {
        if (aviso == null)
            throw new System.InvalidOperationException("O aviso de revisão não está configurado.");

        var jogador = npc != null ? npc.movimentoPlayer : null;
        if (jogador == null) jogador = FindAnyObjectByType<FirstPlayerController>();
        bool desktop = !UnityEngine.XR.XRSettings.isDeviceActive;
        var cursorAnterior = Cursor.lockState;
        bool visivelAnterior = Cursor.visible;
        bool olharAnterior = jogador != null && jogador.OlharSemMoverDiagnostico;
        try
        {
            if (jogador != null)
            {
                jogador.PermitirOlharSemMover(false);
                jogador.DesativarControle();
            }
            aviso.SetActive(true);
            if (!aviso.activeInHierarchy)
                throw new System.InvalidOperationException("O aviso de revisão está sob um objeto inativo.");
            if (desktop)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            while (aviso != null && aviso.activeSelf && SessaoCenario.Atual.Permite(cenario, visita))
            {
                token.ThrowIfCancellationRequested();
                await Task.Yield();
            }
            token.ThrowIfCancellationRequested();
            return SessaoCenario.Atual.Permite(cenario, visita);
        }
        finally
        {
            if (visitaAtual == visita && aviso != null) aviso.SetActive(false);
            if (SessaoCenario.Atual.Permite(cenario, visita))
            {
                if (jogador != null) jogador.PermitirOlharSemMover(olharAnterior);
                if (desktop)
                {
                    Cursor.lockState = cursorAnterior;
                    Cursor.visible = visivelAnterior;
                }
            }
        }
    }

    internal async Task ApresentarRevisaoDinamicaEmTeste(InteracaoNPC npc, ModalExercicio modal,
        GameObject legenda, AvaliacaoRoteiroDinamico avaliacao, System.Action atualizarBarra, CancellationToken token,
        CheckpointDinamicoEditor checkpoint = null,
        System.Func<string, ApresentadorDinamico> resolverApresentador = null)
    {
        string cenario = npc.Cenario;
        bool checkpointValido = checkpoint != null
            ? checkpoint.CorrespondeAoAtendimentoAtual()
            : CheckpointDinamicoEditor.Ativo == null && CheckpointJogo.Instance == null;
        if (!checkpointValido || !SessaoCenario.Atual.Permite(cenario, visitaAtual))
            throw new System.InvalidOperationException("Revisao dinamica fora da visita ativa.");
        var fila = avaliacao.FilaRevisao().ToArray();
        if (fila.Length == 0) return;

        if ((bool?)checkpoint?.Estado?["snapshot"]?["review_started"] != true)
        {
            if (!await ApresentarAvisoRevisao(ObterModalAvisoRevisao(null), npc, cenario, visitaAtual, token))
                throw new System.OperationCanceledException("A visita da revisão foi encerrada.");
            if (checkpoint != null)
                await checkpoint.Registrar(new Newtonsoft.Json.Linq.JObject
                    { ["kind"] = "review_start", ["step_id"] = checkpoint.EtapaRevisao }, token);
        }

        foreach (var item in fila)
        {
            token.ThrowIfCancellationRequested();
            bool speakingLivre = item.Modelo is ExercicioSpeaking speaking && speaking.modoLivre;
            if (speakingLivre)
                item.Modelo.enunciado = "Context: " + item.Contexto + "\n\n" + item.Modelo.enunciado;
            string contextoVisual = !speakingLivre && item.Tipo is
                (TipoExercicio.Speaking or TipoExercicio.Alternativas or TipoExercicio.Writing) ? item.Contexto : null;
            bool registrado = false;
            var apresentador = resolverApresentador?.Invoke(item.StepId);
            if (resolverApresentador != null && (apresentador?.Npc == null || apresentador.Modal == null))
                throw new System.InvalidOperationException("NPC da revisão indisponível: " + item.StepId);
            if (checkpoint != null)
                await checkpoint.AguardarRenovacaoDoAtendimento(token);
            bool abriu = await AbrirExercicioRevisao(apresentador?.Modal ?? modal, apresentador?.Npc ?? npc,
                apresentador?.Legenda ?? legenda, item.Tipo, item.Modelo,
                contextoVisual: contextoVisual, resultadoEmTeste: correto =>
                {
                    if (!avaliacao.RegistrarResultadoApresentado(item.StepId, correto, true, item.Contexto)) return;
                    registrado = true;
                    atualizarBarra();
                }, cancelamento: token, configurar: checkpoint == null ? null :
                    painel => painel.ConfigurarCheckpointDinamico(checkpoint, item.StepId, "review", token));
            if (!abriu || !registrado)
                throw new System.InvalidOperationException("A revisao terminou sem resultado.");
        }
    }

    private async Task<bool> AbrirExercicioRevisao(
        ModalExercicio modalExercicio,
        InteracaoNPC npcApresentador,
        GameObject modalLegenda,
        TipoExercicio tipo,
        ExercicioBase exercicio,
        bool revisao = true,
        bool faseAssociacao = false,
        string contextoVisual = null,
        System.Action<bool?> resultadoEmTeste = null,
        CancellationToken cancelamento = default,
        System.Action<ModalExercicio> configurar = null)
    {
        string itemDiagnostico = npcApresentador is RestaurantWaiterNPC && SessaoCenario.Atual.Nivel == "A2"
            && exercicio?.pointKey == "bill_request" && exercicio.ordemBanco == 1
            ? "Restaurant A2 bill_request/1" : tipo.ToString();
        CheckpointJogo.Instance?.DiagnosticarEtapa($"review modal: prepare {itemDiagnostico}");
        if (modalLegenda != null)
            modalLegenda.SetActive(false);

        int visita = SessaoCenario.Atual.Versao;
        RectTransform rect = modalExercicio.panel.GetComponent<RectTransform>();
        if (rect != null && tipo != TipoExercicio.Associacao)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        int abertura = 0;
        try
        {
            if (!SessaoCenario.Atual.Permite(npcApresentador.Cenario, visita))
                return false;
            CheckpointJogo.Instance?.DiagnosticarEtapa($"review modal: open {itemDiagnostico}");
            modalExercicio.Abrir(tipo, exercicio, npcApresentador, revisao, faseAssociacao, contextoVisual,
                resultadoEmTeste);
            configurar?.Invoke(modalExercicio);
            abertura = modalExercicio.VersaoAbertura;
            if (modalExercicio.panel == null || !modalExercicio.panel.activeInHierarchy || modalExercicio.exercicioFinalizado)
                throw new System.InvalidOperationException($"O painel de revisao nao ficou ativo para {itemDiagnostico}.");

            CheckpointJogo.Instance?.DiagnosticarEtapa($"review modal: opened {itemDiagnostico}; await completion");
            CheckpointJogo.Instance?.ConfirmarAberturaRevisao(visita);
            return await AguardarExercicioRevisao(modalExercicio, cancelamento);
        }
        catch (System.Exception erro)
        {
            CheckpointJogo.DiagnosticarFalha($"review modal: {itemDiagnostico}", erro, this);
            throw;
        }
        finally
        {
            if (abertura != 0 && contextoVisual != null && modalExercicio != null)
                modalExercicio.RestaurarEnunciadoExibido(abertura);
        }
    }

    private async Task<bool> AguardarExercicioRevisao(ModalExercicio modalExercicio, CancellationToken cancelamento)
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        int visita = visitaAtual;
        while (modalExercicio != null && !modalExercicio.exercicioFinalizado && SessaoCenario.Atual.Permite(cenarioAtual, visita))
        {
            if (modalExercicio.panel == null || !modalExercicio.panel.activeInHierarchy)
                throw new System.InvalidOperationException("O painel de revisao foi ocultado antes da conclusao.");
            cancelamento.ThrowIfCancellationRequested();
            await Task.Yield();
        }

        if (modalExercicio == null || !SessaoCenario.Atual.Permite(cenarioAtual, visita))
            return false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        return true;
    }
}
