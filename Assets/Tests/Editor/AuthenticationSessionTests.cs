using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class CheckpointReadRetryTests
{
    [TestCase("normal", 1)]
    [TestCase("retry", 2)]
    [TestCase("exhausted", 2)]
    [TestCase("cancelled", 1)]
    public async Task LeituraRemotaRespeitaLimiteEToken(string caso, int chamadasEsperadas)
    {
        var api = typeof(GerenciadorProgressao).Assembly.GetType("CheckpointApi");
        var executar = api.GetMethod("LerEstadoComTentativas", BindingFlags.Static | BindingFlags.NonPublic);
        using var cancelamento = new CancellationTokenSource();
        int chamadas = 0;
        var resposta = new JObject();
        async Task<JObject> Ler(CancellationToken token)
        {
            chamadas++;
            if (caso == "normal" || (caso == "retry" && chamadas == 2))
                return resposta;
            if (caso == "cancelled") cancelamento.Cancel();
            await Task.Delay(Timeout.Infinite, token);
            return resposta;
        }
        var leitura = (Task<JObject>)executar.Invoke(null, new object[]
        {
            (Func<CancellationToken, Task<JObject>>)Ler, (Func<bool>)(() => true),
            TimeSpan.FromMilliseconds(20), cancelamento.Token, null
        });
        if (caso == "exhausted")
            Assert.ThrowsAsync<HttpRequestException>(async () => { await leitura; });
        else if (caso == "cancelled")
            Assert.CatchAsync<OperationCanceledException>(async () => { await leitura; });
        else
            Assert.That(await leitura, Is.SameAs(resposta));
        Assert.That(chamadas, Is.EqualTo(chamadasEsperadas));
    }
}

public sealed class ProgressaoRegressionTests
{
    private const BindingFlags Interno = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
    private static readonly System.Type Gerenciador = typeof(GerenciadorProgressao);

    [TestCase(0f, "Keep practicing! You can improve your performance.")]
    [TestCase(49.99f, "Keep practicing! You can improve your performance.")]
    [TestCase(50f, "Good effort! Keep practicing.")]
    [TestCase(74.99f, "Good effort! Keep practicing.")]
    [TestCase(75f, "Excellent performance!")]
    [TestCase(100f, "Excellent performance!")]
    public void ResultadoModoLivreUsaFaixasDeDesempenho(float percentual, string esperado)
    {
        var mensagem = typeof(ModalFinalManager).GetMethod("MensagemDesempenhoModoLivre", Interno);
        Assert.That(mensagem.Invoke(null, new object[] { percentual }), Is.EqualTo(esperado));
    }

    [TestCase("A1", 0, false, false)]
    [TestCase("A1", 1, false, true)]
    [TestCase("A1-A2", 0, false, true)]
    [TestCase("A2", 0, false, false)]
    [TestCase("A2", 1, false, true)]
    [TestCase("A2-B1", 0, false, true)]
    [TestCase("B1", 0, false, false)]
    [TestCase("B1", 1, false, true)]
    [TestCase("A1", 0, true, true)]
    public void ExibeDecisaoApenasQuandoAVisitaFechaAAvaliacao(string nivel, int concluidos, bool extra, bool direto)
    {
        var objeto = new GameObject("Resultado de teste");
        var tipoSessao = Gerenciador.Assembly.GetType("SessaoCenario");
        var sessao = tipoSessao.GetField("Atual", Interno).GetValue(null);
        try
        {
            objeto.SetActive(false);
            var progressao = objeto.AddComponent<GerenciadorProgressao>();
            int visita = (int)tipoSessao.GetMethod("Preparar", Interno).Invoke(sessao, new object[] { "Market", nivel });
            tipoSessao.GetMethod("Iniciar", Interno).Invoke(sessao, new object[] { visita });
            void Definir(string campo, object valor) => Gerenciador.GetField(campo, Interno).SetValue(progressao, valor);
            Definir("visitaCenario", visita);
            Definir("totalExercicios", 1);
            Definir("totalAvaliavel", 1);
            Definir("quantidadeCenariosIniciais", Gerenciador.GetMethod("QuantidadeInicial", Interno).Invoke(null, new object[] { nivel }));
            Definir("cenariosConcluidos", concluidos);
            Definir("cenarioExtraSolicitado", extra);
            bool ExibeDireto() => (bool)Gerenciador.GetProperty("DeveExibirDecisaoDiretamente", Interno).GetValue(progressao);
            Assert.That(ExibeDireto(), Is.False);
            tipoSessao.GetMethod("MostrarResultado", Interno).Invoke(sessao, new object[] { visita });
            Assert.That(ExibeDireto(), Is.EqualTo(direto));
            Definir("cenarioFinalizado", true);
            Assert.That(ExibeDireto(), Is.False);
        }
        finally
        {
            tipoSessao.GetMethod("Encerrar", Interno).Invoke(sessao, null);
            UnityEngine.Object.DestroyImmediate(objeto);
        }
    }

    [TestCase("A1", 2, 50f)]
    [TestCase("A1-A2", 1, 100f)]
    [TestCase("A2", 2, 50f)]
    [TestCase("A2-B1", 1, 100f)]
    [TestCase("B1", 2, 50f)]
    public void PesoDeCadaCenarioERecuperacao(string nivel, int quantidade, float peso)
    {
        Assert.That(Gerenciador.GetMethod("QuantidadeInicial", Interno).Invoke(null, new object[] { nivel }), Is.EqualTo(quantidade));
        float Calcular(bool extra, float anteriores, float atual) =>
            (float)Gerenciador.GetMethod("CalcularAproveitamento", Interno)
                .Invoke(null, new object[] { quantidade, extra, anteriores, atual });

        Assert.That(Calcular(false, 0f, 1f), Is.EqualTo(peso));
        Assert.That(Calcular(false, quantidade - 1, 1f), Is.EqualTo(100f));
        Assert.That(Calcular(false, 0f, 0.75f), Is.EqualTo(peso * 0.75f));
        Assert.That(Calcular(true, 1f, 0f), Is.Zero);
        Assert.That(Calcular(true, 0f, 1f), Is.EqualTo(100f));
    }

    [Test]
    public void PreenchimentoPreservaFracaoAoRedimensionarFaixa()
    {
        var faixa = new GameObject("Faixa de teste", typeof(RectTransform));
        var fill = new GameObject("Preenchimento de teste", typeof(RectTransform));
        try
        {
            faixa.SetActive(false);
            var barra = faixa.AddComponent<ProgressoNivelManager>();
            var rect = (RectTransform)faixa.transform;
            barra.fillBarra = (RectTransform)fill.transform;
            barra.fillBarra.SetParent(rect, false);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 346f);
            typeof(ProgressoNivelManager).GetMethod("AtualizarVisual", Interno).Invoke(barra, new object[] { 50f });
            Assert.That(barra.fillBarra.rect.width, Is.EqualTo(173f).Within(0.01f));
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 500f);
            Assert.That(barra.fillBarra.rect.width, Is.EqualTo(250f).Within(0.01f));
            typeof(ProgressoNivelManager).GetMethod("AtualizarVisual", Interno).Invoke(barra, new object[] { 100f });
            Assert.That(barra.fillBarra.rect.width, Is.EqualTo(500f).Within(0.01f));
        }
        finally { UnityEngine.Object.DestroyImmediate(faixa); }
    }

    [Test]
    public void CheckpointReconheceSomenteAssociacaoRespondidaComMarcoEChaveCorrespondente()
    {
        var checkpoint = Gerenciador.Assembly.GetType("CheckpointJogo");
        var ler = checkpoint.GetMethod("AssociacaoRespondidaNoMarco", Interno);
        var visita = JObject.Parse(@"{
            ""milestones"": [""exercise.association_answered""],
            ""exercises"": [{""key"": {""npc_key"": ""cashier_npc"", ""point_key"": ""checkout_vocabulary"", ""ordem"": 1},
                             ""outcome"": ""correct""}]}");
        bool Confere(int ordem) => (bool)ler.Invoke(null, new object[]
            { visita, "cashier_npc", "checkout_vocabulary", ordem });
        Assert.That(Confere(1), Is.True);
        Assert.That(Confere(2), Is.False);
        visita["milestones"] = new JArray();
        Assert.That(Confere(1), Is.False);
    }

    [TestCase("A2-B1", "scenario_active", 7, "null", false, false,
        TestName = "CheckpointRevisao195_VisitaAtivaComDecisaoJsonNull")]
    [TestCase("A1-A2", "scenario_selection", 0, "null", false, false,
        TestName = "CheckpointRevisao141_SelecaoComDecisaoJsonNull")]
    [TestCase("B1", "scenario_selection", 0, null, false, false)]
    [TestCase("B1", "progression_result", 0, "{\"kind\":\"maintain\"}", false, false)]
    [TestCase("B1", "progression_result", 0, "{\"kind\":\"complete\"}", false, true)]
    [TestCase("A2", "progression_result", 0, "{\"kind\":\"complete\"}", false, false)]
    [TestCase("A1", "scenario_selection", 0, "null", true, true)]
    public void CheckpointRestauraModoLivre(string nivel, string fase, int planejados,
        string decisaoJson, bool desbloqueioSalvo, bool desbloqueioEsperado)
    {
        var objeto = new GameObject("Restauracao do modo livre");
        string nivelAnterior = DadosJogador.nivelUsuario;
        try
        {
            objeto.SetActive(false);
            DadosJogador.nivelUsuario = nivel;
            var gerenciador = objeto.AddComponent<GerenciadorProgressao>();
            var progresso = JObject.Parse(@"{
                ""cycle_id"": ""ciclo-teste"", ""completed_visit_ids"": [],
                ""cycle_totals"": {""graded"": 0, ""correct"": 0},
                ""visit_totals"": {""graded"": 0, ""correct"": 0},
                ""extra_pending"": false, ""recent_scenario_ids"": [], ""bar_correct_keys"": [],
                ""evaluation"": {""completed"": [], ""recovered"": []}}");
            progresso["initial_scenario_count"] = nivel.Contains("-") ? 1 : 2;
            progresso["evaluation"]["planned"] = planejados;
            if (decisaoJson != null)
                progresso["decision"] = JToken.Parse(decisaoJson);
            if (desbloqueioSalvo)
                progresso["free_mode_unlocked"] = true;
            var visita = fase == "scenario_selection" ? null : new JObject
            {
                ["scenario_id"] = 6,
                ["level"] = nivel
            };

            Gerenciador.GetMethod("RestaurarCheckpoint", Interno).Invoke(gerenciador, new object[]
                { progresso, new JArray(), fase != "scenario_active", visita });
            Assert.That(Gerenciador.GetProperty("ModoLivre", Interno).GetValue(gerenciador),
                Is.EqualTo(desbloqueioEsperado));

            var salvo = (JObject)Gerenciador.GetMethod("CapturarProgressaoCheckpoint", Interno)
                .Invoke(gerenciador, new object[] { true, null, new JArray() });
            Assert.That((bool?)salvo["free_mode_unlocked"], Is.EqualTo(desbloqueioEsperado ? (bool?)true : null));
            Assert.That((int)salvo["evaluation"]["planned"], Is.EqualTo(planejados));
        }
        finally
        {
            DadosJogador.nivelUsuario = nivelAnterior;
            UnityEngine.Object.DestroyImmediate(objeto);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void CheckpointMantemResultadoDaVisitaAoAbrirCicloExtra(bool avaliacaoSalva)
    {
        var objeto = new GameObject("Progressão de teste");
        string nivelAnterior = DadosJogador.nivelUsuario;
        try
        {
            objeto.SetActive(false);
            DadosJogador.nivelUsuario = "A1";
            var progressao = objeto.AddComponent<GerenciadorProgressao>();
            var progresso = JObject.Parse(@"{
              ""cycle_id"": ""ciclo-anterior"", ""completed_visit_ids"": [""primeira-visita""],
              ""initial_scenario_count"": 2, ""cycle_totals"": {""graded"": 10,""correct"": 6},
              ""visit_totals"": {""graded"": 10,""correct"": 6}, ""extra_pending"": false,
              ""recent_scenario_ids"": [], ""bar_correct_keys"": []}");
            if (avaliacaoSalva)
                progresso["evaluation"] = JObject.Parse(@"{
                    ""completed"": [{""visit_id"": ""primeira-visita"", ""graded"": 10, ""correct"": 7}],
                    ""planned"": 12, ""recovered"": []}");
            Gerenciador.GetMethod("RestaurarCheckpoint", Interno).Invoke(progressao, new object[]
                { progresso, new JArray(), true, null });
            Assert.That(progressao.CalcularAcuracia(), Is.EqualTo(avaliacaoSalva ? 35f : 30f).Within(0.01f));

            Gerenciador.GetMethod("ReiniciarCiclo", Interno).Invoke(progressao, new object[] { true });
            var extra = (JObject)Gerenciador.GetMethod("CapturarProgressaoCheckpoint", Interno)
                .Invoke(progressao, new object[] { true, null, new JArray() });
            Assert.That(progressao.CalcularAcuracia(), Is.Zero);
            Assert.That((bool)extra["extra_pending"], Is.True);
            Assert.That((string)extra["cycle_id"], Is.Not.EqualTo((string)progresso["cycle_id"]));
            Assert.That(((JArray)extra["completed_visit_ids"]).Count, Is.Zero);
            Assert.That(((JArray)extra["evaluation"]["completed"]).Count, Is.Zero);
            Assert.That((int)extra["visit_totals"]["correct"], Is.EqualTo(6));
        }
        finally
        {
            DadosJogador.nivelUsuario = nivelAnterior;
            UnityEngine.Object.DestroyImmediate(objeto);
        }
    }
}

public sealed class CheckpointMissionRegressionTests
{
    private const BindingFlags Interno = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
    private static readonly Assembly Jogo = typeof(MissionManager).Assembly;

    [Test]
    public void EditingDialogueLeavesTheCheckpointSignatureStable()
    {
        var classe = Jogo.GetType("RoteiroNpcCheckpoint");
        object Criar(string fala, string acao)
        {
            object roteiro = Activator.CreateInstance(classe, Interno, null, new object[] { "npc_teste" }, null);
            classe.GetMethod("Fala", Interno).Invoke(roteiro, new object[] { fala, null, null, null });
            classe.GetMethod("Acao", Interno).Invoke(roteiro, new object[] { acao, null });
            return classe.GetProperty("Assinatura", Interno).GetValue(roteiro);
        }

        object original = Criar("Old dialogue", "checkpoint.action");
        Assert.That(Criar("Updated dialogue", "checkpoint.action"), Is.EqualTo(original));
        Assert.That(Criar("Old dialogue", "changed.action"), Is.Not.EqualTo(original));
    }

    [Test]
    public void MarketBasketCanResumeAsActiveBeforeAnyNpc()
    {
        var catalogo = CriarCatalogo("Market", "A1");
        var concluidas = new System.Collections.Generic.List<string>();
        Registrar(catalogo, "cenario_iniciado", "Market", concluidas.Add);
        Registrar(catalogo, "marco_fluxo", "cesta_coletada", concluidas.Add);
        Assert.That(concluidas, Does.Contain("pegar_cesta"));

        var missoes = JArray.Parse(@"[
            {""mission_key"":""pegar_cesta"",""status"":""completed"",""satisfied_events"":[]},
            {""mission_key"":""falar_atendente"",""status"":""active"",""satisfied_events"":[]},
            {""mission_key"":""falar_padaria"",""status"":""active"",""satisfied_events"":[]}]");
        VerificarRestauracao(catalogo, CriarCatalogo("Market", "A1"), missoes, "pegar_cesta");
        var estado = new JObject
        {
            ["phase"] = "scenario_active",
            ["pose"] = new JObject { ["anchor_key"] = "market.entrance" },
            ["visit"] = new JObject { ["step_key"] = "scenario.started", ["missions"] = missoes, ["exercises"] = new JArray() }
        };
        var entrada = Jogo.GetType("CheckpointJogo").GetMethod("TemEntradaAtiva", Interno);
        Assert.That(entrada.Invoke(null, new object[] { estado, "market" }), Is.True);
        estado["phase"] = "scenario_intro";
        estado["visit"]["step_key"] = "scenario.intro";
        Assert.That(entrada.Invoke(null, new object[] { estado, "market" }), Is.True);
        estado["visit"]["missions"] = new JArray();
        Assert.That(entrada.Invoke(null, new object[] { estado, "market" }), Is.False);
    }

    [Test]
    public void ShelfA1AcceptsOnlyVerifiedHistoricalTerminalCursor()
    {
        var objeto = new GameObject("Shelf checkpoint regression");
        objeto.SetActive(false);
        try
        {
            var npc = objeto.AddComponent<ShelfNPC>();
            var roteiro = typeof(ShelfNPC).GetMethod("DescreverRoteiro", Interno).Invoke(npc, new object[] { "A1" });
            var validar = roteiro.GetType().GetMethod("Validar", Interno);
            var visita = JObject.Parse(@"{
                ""npc_key"":""shelf_npc"", ""level"":""A1"",
                ""safe_steps"":[""script.1DB99ECF96F13AD9450E7969768D937E73C6B6CA4D36839172CF08F3E4E003CF"",
                    ""action.route.finished"",""route.2"",""stops.2""],
                ""exercises"":[
                    {""key"":{""npc_key"":""shelf_npc"",""point_key"":""product_location"",""ordem"":1}},
                    {""key"":{""npc_key"":""shelf_npc"",""point_key"":""additional_product"",""ordem"":1}},
                    {""key"":{""npc_key"":""shelf_npc"",""point_key"":""additional_product"",""ordem"":2}},
                    {""key"":{""npc_key"":""shelf_npc"",""point_key"":""shopping_complete"",""ordem"":1}}]
            }");
            Assert.DoesNotThrow(() => validar.Invoke(roteiro, new object[] { visita }));
            ((JArray)visita["exercises"]).RemoveAt(3);
            var erro = Assert.Throws<TargetInvocationException>(() => validar.Invoke(roteiro, new object[] { visita }));
            Assert.That(erro.InnerException, Is.TypeOf<InvalidDataException>());
        }
        finally { UnityEngine.Object.DestroyImmediate(objeto); }
    }

    [Test]
    public void VisitorParkRestoresTwoCompletedMissionsAndFinishesPendingOne()
    {
        var classe = Jogo.GetType("MissoesVisitorCenter");
        object Novo() => classe.GetMethod("Criar", Interno).Invoke(null, new object[] { "A1" });
        var origem = Novo();
        Registrar(origem, "cenario_iniciado", "Visitor Center", _ => { });
        Registrar(origem, "npc_interagido", "visitor_center_npc", _ => { });
        Registrar(origem, "conversa_encerrada", "visitor_center_npc", _ => { });
        var destino = Novo();
        VerificarRestauracao(origem, destino, JArray.Parse(@"[
            {""mission_key"":""visitor_center_a1_conversa"",""status"":""completed"",""satisfied_events"":[]},
            {""mission_key"":""visitor_center_a1_atracoes"",""status"":""completed"",""satisfied_events"":[]},
            {""mission_key"":""visitor_center_a1_city_park"",""status"":""active"",""satisfied_events"":[]}]"),
            "visitor_center_a1_conversa", "visitor_center_a1_atracoes");
        var concluidas = new System.Collections.Generic.List<string>();
        Registrar(destino, "permanencia_confirmada", "city_park", concluidas.Add);
        Assert.That(concluidas, Is.EqualTo(new[] { "visitor_center_a1_city_park" }));
    }

    [Test]
    public void AirportLocalCatalogsCoverAllLevelsAndPreservePartialConditions()
    {
        foreach (var nivel in new[] { "A1", "A1-A2", "A2", "A2-B1", "B1" })
            foreach (var cenario in new[] { "Market", "Airport" })
                Assert.That(CriarCatalogo(cenario, nivel), Is.Not.Null);

        var origem = CriarCatalogo("Airport", "A1-A2");
        Registrar(origem, "cenario_iniciado", "Airport", _ => { });
        Registrar(origem, "npc_interagido", "airport_info_npc", _ => { });
        Registrar(origem, "conversa_encerrada", "airport_info_npc", _ => { });
        Registrar(origem, "npc_interagido", "checkin_npc", _ => { });
        Registrar(origem, "marco_fluxo", "documentos_solicitados", _ => { });
        Registrar(origem, "exercicio_encerrado", "checkin_npc/travel_documents/1", _ => { });
        Registrar(origem, "cartao_embarque_consultado", "cartao_embarque", _ => { });
        var eventos = (JArray)origem.GetType().GetMethod("CapturarEventosCheckpoint", Interno)
            .Invoke(origem, new object[] { "aeroporto_a1a2_5" });
        Assert.That(eventos.Count, Is.EqualTo(1));
        var missoes = new JArray();
        for (int i = 1; i <= 5; i++)
            missoes.Add(new JObject { ["mission_key"] = "aeroporto_a1a2_" + i,
                ["status"] = i == 5 ? "active" : "completed", ["satisfied_events"] = i == 5 ? eventos : new JArray() });
        var destino = CriarCatalogo("Airport", "A1-A2");
        VerificarRestauracao(origem, destino, missoes,
            "aeroporto_a1a2_1", "aeroporto_a1a2_2", "aeroporto_a1a2_3", "aeroporto_a1a2_4");
        var concluidas = new System.Collections.Generic.List<string>();
        Registrar(destino, "permanencia_confirmada", "portao_18", concluidas.Add);
        Assert.That(concluidas, Is.EqualTo(new[] { "aeroporto_a1a2_5" }));
    }

    private static object CriarCatalogo(string cenario, string nivel) =>
        Jogo.GetType("MissoesLocaisMarketAirport").GetMethod("Criar", Interno).Invoke(null, new object[] { cenario, nivel });

    private static void Ignorar<T>(T _) { }

    private static Delegate InicioIgnorado(MethodInfo metodo, int indice)
    {
        var tipo = metodo.GetParameters()[indice].ParameterType;
        var ignorar = typeof(CheckpointMissionRegressionTests).GetMethod(nameof(Ignorar), Interno);
        return ignorar.MakeGenericMethod(tipo.GetGenericArguments()[0]).CreateDelegate(tipo);
    }

    private static void Registrar(object catalogo, string tipo, string alvo, Action<string> concluir)
    {
        var metodo = catalogo.GetType().GetMethod("Registrar");
        metodo.Invoke(catalogo, new object[] { tipo, alvo, InicioIgnorado(metodo, 2), concluir });
    }

    private static void VerificarRestauracao(object origem, object destino, JArray missoes, params string[] esperadas)
    {
        var inicios = origem.GetType().GetMethod("CapturarIniciosCheckpoint", Interno).Invoke(origem, null);
        var concluidas = new System.Collections.Generic.List<string>();
        var metodo = destino.GetType().GetMethod("RestaurarRoteiro", Interno);
        Assert.That(metodo.Invoke(destino, new object[] { missoes, inicios,
            InicioIgnorado(metodo, 2), (Action<string>)concluidas.Add, null }), Is.True);
        Assert.That(concluidas, Is.EqualTo(esperadas));
    }
}

public sealed class ScenarioIntroTests
{
    [Test]
    public void FirstAwakeKeepsThePanelOpen()
    {
        var panel = new GameObject("ModalFinal", typeof(RectTransform));
        try
        {
            panel.SetActive(false);
            var manager = panel.AddComponent<ModalFinalManager>();
            manager.modalFinal = panel;
            var buttonObject = new GameObject("Start Scenario", typeof(RectTransform), typeof(Button));
            buttonObject.transform.SetParent(panel.transform, false);
            manager.botaoContinuar = buttonObject.GetComponent<Button>();

            panel.SetActive(true);
            // Edit Mode does not invoke the runtime Awake for this component.
            typeof(ModalFinalManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(manager, null);

            Assert.That(panel.activeSelf, Is.True);
            Assert.That(panel.activeInHierarchy, Is.True);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(panel);
        }
    }
}

public sealed class AuthenticationManagerTests
{
    [Test]
    public async Task LoginReturnsTokensAndUsesConfiguredBackendUrl()
    {
        string capturedUri = null;
        HttpMethod capturedMethod = null;
        string capturedBody = null;
        var handler = new StubHttpMessageHandler(async (request, cancellationToken) =>
        {
            capturedUri = request.RequestUri.AbsoluteUri;
            capturedMethod = request.Method;
            capturedBody = await request.Content.ReadAsStringAsync();
            return JsonResponse(HttpStatusCode.OK, TokenResponse("access-1", "refresh-1", 900));
        });

        using (var manager = new AuthenticationManager("https://example.invalid/custom/", handler))
        {
            AuthenticationResult<AuthenticationTokens> result =
                await manager.LoginAsync("test-user", "test-password");

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.AccessToken, Is.EqualTo("access-1"));
            Assert.That(result.Value.RefreshToken, Is.EqualTo("refresh-1"));
            Assert.That(result.Value.ExpiresIn, Is.EqualTo(900));
            Assert.That(result.Value.User.Id, Is.EqualTo(42));
            Assert.That(capturedMethod, Is.EqualTo(HttpMethod.Post));
            Assert.That(capturedUri,
                Is.EqualTo("https://example.invalid/custom/api/auth/login"));

            JObject requestBody = JObject.Parse(capturedBody);
            Assert.That(requestBody.Value<string>("email_or_username"), Is.EqualTo("test-user"));
            Assert.That(requestBody.Value<string>("password"), Is.EqualTo("test-password"));
        }
    }

    [Test]
    public async Task CurrentUserUsesBearerTokenAndParsesBackendUserId()
    {
        string capturedPath = null;
        HttpMethod capturedMethod = null;
        string capturedAuthorization = null;
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
        {
            capturedPath = request.RequestUri.AbsolutePath;
            capturedMethod = request.Method;
            capturedAuthorization = request.Headers.Authorization == null
                ? null
                : request.Headers.Authorization.ToString();
            return Task.FromResult(JsonResponse(HttpStatusCode.OK, CurrentUserResponse(73)));
        });

        using (var manager = new AuthenticationManager("https://example.invalid", handler))
        {
            AuthenticationResult<AuthenticatedUser> result =
                await manager.GetCurrentUserAsync("opaque-token-containing-no-user-id");

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Id, Is.EqualTo(73));
            Assert.That(capturedPath, Is.EqualTo("/api/users/me"));
            Assert.That(capturedMethod, Is.EqualTo(HttpMethod.Get));
            Assert.That(capturedAuthorization, Is.EqualTo("Bearer opaque-token-containing-no-user-id"));
        }
    }

    [Test]
    public async Task LoginRequiresBackendUserAndDoesNotInferIdFromToken()
    {
        const string response =
            "{\"data\":{\"access_token\":\"user-id-999-token\",\"refresh_token\":\"refresh-1\",\"expires_in\":900}}";
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, response)));

        using (var manager = new AuthenticationManager("https://example.invalid", handler))
        {
            AuthenticationResult<AuthenticationTokens> result =
                await manager.LoginAsync("test-user", "test-password");

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error.Type, Is.EqualTo(AuthenticationFailureType.UnexpectedResponse));
        }
    }

    public sealed class VirtualKeyboardTests
    {
        private GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null)
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void KeyboardEditsOnlyConfiguredAuthenticationFields()
        {
            root = new GameObject("AuthenticationKeyboardTest", typeof(RectTransform));
            GameObject panel = new GameObject("VirtualKeyboardPanel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            panel.SetActive(false);

            TMP_InputField allowedField = CreateInputField("AllowedField");
            allowedField.transform.SetParent(root.transform, false);

            TMP_InputField unrelatedField = CreateInputField("ExerciseField");
            unrelatedField.transform.SetParent(root.transform, false);
            unrelatedField.text = "exercise";

            VRVirtualKeyboard keyboard = root.AddComponent<VRVirtualKeyboard>();
            var serializedKeyboard = new SerializedObject(keyboard);
            serializedKeyboard.FindProperty("keyboardPanel").objectReferenceValue = panel;
            serializedKeyboard.ApplyModifiedPropertiesWithoutUndo();
            keyboard.SetAllowedFields(allowedField);

            bool vr = false;
            typeof(VRVirtualKeyboard).GetField("isVrActive", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(keyboard, (Func<bool>)(() => vr));
            allowedField.onSelect.Invoke(string.Empty);
            Assert.That(panel.activeSelf, Is.False);
            Assert.That(keyboard.FocusField(allowedField), Is.False);

            vr = true;
            Assert.That(keyboard.FocusField(unrelatedField), Is.False);
            allowedField.onSelect.Invoke(string.Empty);
            Assert.That(panel.activeSelf, Is.True);

            keyboard.PressKey("b");
            Assert.That(allowedField.text, Is.EqualTo("b"));

            keyboard.PressKey("SHIFT");
            keyboard.PressKey("z");
            Assert.That(allowedField.text, Is.EqualTo("Zb"));

            keyboard.PressKey("SPACE");
            Assert.That(allowedField.text, Is.EqualTo(" Zb"));

            keyboard.PressKey("CLEAR");
            Assert.That(allowedField.text, Is.Empty);

            keyboard.PressKey("DONE");
            Assert.That(panel.activeSelf, Is.False);
            Assert.That(keyboard.FocusField(unrelatedField), Is.False);
            keyboard.PressKey("x");
            Assert.That(unrelatedField.text, Is.EqualTo("exercise"));

            allowedField.onSelect.Invoke(string.Empty);
            vr = false;
            typeof(VRVirtualKeyboard).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(keyboard, null);
            Assert.That(panel.activeSelf, Is.False);
        }

        private static TMP_InputField CreateInputField(string name)
        {
            GameObject inputObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(TMP_InputField));
            TMP_InputField input = inputObject.GetComponent<TMP_InputField>();
            input.targetGraphic = inputObject.GetComponent<Image>();

            GameObject textObject = new GameObject(
                "Text",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            textObject.transform.SetParent(inputObject.transform, false);
            input.textViewport = (RectTransform)inputObject.transform;
            input.textComponent = textObject.GetComponent<TextMeshProUGUI>();
            input.lineType = TMP_InputField.LineType.SingleLine;
            return input;
        }
    }

    [Test]
    public async Task RegisterPostsAccountAndRevokesTemporaryRegistrationSession()
    {
        int requestIndex = 0;
        string registrationBody = null;
        string logoutBody = null;
        var handler = new StubHttpMessageHandler(async (request, cancellationToken) =>
        {
            requestIndex++;
            if (requestIndex == 1)
            {
                Assert.That(request.RequestUri.AbsolutePath, Is.EqualTo("/api/auth/register"));
                registrationBody = await request.Content.ReadAsStringAsync();
                return JsonResponse(HttpStatusCode.Created, TokenResponse("registration-access", "registration-refresh", 900));
            }

            Assert.That(request.RequestUri.AbsolutePath, Is.EqualTo("/api/auth/logout"));
            logoutBody = await request.Content.ReadAsStringAsync();
            return JsonResponse(HttpStatusCode.OK, "{\"data\":{\"message\":\"Sessão encerrada.\"}}");
        });

        using (var manager = new AuthenticationManager("https://example.invalid", handler))
        {
            AuthenticationResult<bool> result =
                await manager.RegisterAsync("new@example.invalid", "new-user", "dummy-password");

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(requestIndex, Is.EqualTo(2));

            JObject createBody = JObject.Parse(registrationBody);
            Assert.That(createBody.Value<string>("email"), Is.EqualTo("new@example.invalid"));
            Assert.That(createBody.Value<string>("username"), Is.EqualTo("new-user"));
            Assert.That(createBody.Value<string>("password"), Is.EqualTo("dummy-password"));

            JObject revokeBody = JObject.Parse(logoutBody);
            Assert.That(revokeBody.Count, Is.EqualTo(1));
            Assert.That(revokeBody.Value<string>("refresh_token"), Is.EqualTo("registration-refresh"));
        }
    }

    [Test]
    public async Task LoginControllerDelegatesAndHonorsRememberMe()
    {
        var store = new ControllerRefreshTokenStore();
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, TokenResponse("access-1", "refresh-1", 900))));

        using (var authentication = new AuthenticationManager("https://example.invalid", handler))
        {
            var session = new SessionManager(authentication, store);
            var controller = new LoginController(session);
            AuthenticationControllerResult result =
                await controller.LoginAsync("  test-user  ", "dummy-password", true);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.IsWarning, Is.False);
            Assert.That(session.AccessToken, Is.EqualTo("access-1"));
            Assert.That(session.AuthenticatedUserId, Is.EqualTo(42));
            Assert.That(session.RememberMe, Is.True);
            Assert.That(store.Token, Is.EqualTo("refresh-1"));
        }
    }

    [Test]
    public async Task LoginControllerValidatesRequiredFieldsBeforeCallingBackend()
    {
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            throw new AssertionException("Backend must not be called for empty fields."));

        using (var authentication = new AuthenticationManager("https://example.invalid", handler))
        {
            var session = new SessionManager(
                authentication,
                new ControllerRefreshTokenStore());
            var controller = new LoginController(session);

            AuthenticationControllerResult missingEmail =
                await controller.LoginAsync(" ", "dummy-password", false);
            AuthenticationControllerResult missingPassword =
                await controller.LoginAsync("test-user", "", false);

            Assert.That(missingEmail.IsSuccess, Is.False);
            Assert.That(missingEmail.Error.Type, Is.EqualTo(AuthenticationFailureType.Validation));
            Assert.That(missingPassword.IsSuccess, Is.False);
            Assert.That(missingPassword.Error.Type, Is.EqualTo(AuthenticationFailureType.Validation));
            Assert.That(handler.RequestCount, Is.EqualTo(0));
        }
    }

    [Test]
    public async Task RegisterControllerValidatesFieldsWithoutCallingBackend()
    {
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            throw new AssertionException("Backend must not be called for invalid registration fields."));

        using (var authentication = new AuthenticationManager("https://example.invalid", handler))
        {
            var controller = new RegisterController(authentication);
            AuthenticationControllerResult missingEmail =
                await controller.RegisterAsync("", "test-user", "dummy-password");
            AuthenticationControllerResult malformedEmail =
                await controller.RegisterAsync("not-an-email", "test-user", "dummy-password");
            AuthenticationControllerResult shortPassword =
                await controller.RegisterAsync("test@example.invalid", "test-user", "short");

            Assert.That(missingEmail.Error.Type, Is.EqualTo(AuthenticationFailureType.Validation));
            Assert.That(malformedEmail.Error.Type, Is.EqualTo(AuthenticationFailureType.Validation));
            Assert.That(shortPassword.Error.Type, Is.EqualTo(AuthenticationFailureType.Validation));
            Assert.That(handler.RequestCount, Is.EqualTo(0));
        }
    }

    [Test]
    public async Task RegisterControllerReportsSuccessWithoutStartingSession()
    {
        int requestIndex = 0;
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
        {
            requestIndex++;
            return Task.FromResult(requestIndex == 1
                ? JsonResponse(HttpStatusCode.Created, TokenResponse("registration-access", "registration-refresh", 900))
                : JsonResponse(HttpStatusCode.OK, "{\"data\":{\"message\":\"Sessão encerrada.\"}}"));
        });

        using (var authentication = new AuthenticationManager("https://example.invalid", handler))
        {
            var controller = new RegisterController(authentication);
            AuthenticationControllerResult result =
                await controller.RegisterAsync("new@example.invalid", "new-user", "dummy-password");

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.IsWarning, Is.False);
            Assert.That(result.Message, Does.Contain("Você já pode entrar"));
            Assert.That(handler.RequestCount, Is.EqualTo(2));
        }
    }

    [Test]
    public async Task RegisterControllerWarnsWhenTemporarySessionCleanupFails()
    {
        int requestIndex = 0;
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
        {
            requestIndex++;
            return Task.FromResult(requestIndex == 1
                ? JsonResponse(HttpStatusCode.Created, TokenResponse("registration-access", "registration-refresh", 900))
                : JsonResponse(HttpStatusCode.ServiceUnavailable, "{\"error\":{\"code\":\"unavailable\",\"message\":\"Indisponível.\"}}"));
        });

        using (var authentication = new AuthenticationManager("https://example.invalid", handler))
        {
            var controller = new RegisterController(authentication);
            AuthenticationControllerResult result =
                await controller.RegisterAsync("new@example.invalid", "new-user", "dummy-password");

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.IsWarning, Is.True);
            Assert.That(result.Error.Type, Is.EqualTo(AuthenticationFailureType.RegistrationCleanup));
            Assert.That(result.Message, Does.Contain("Não envie o cadastro novamente"));
        }
    }

    [Test]
    public void AuthenticationUIRejectsMismatchedPasswordsBeforeCallingBackend()
    {
        const string prefabPath = "Assets/Prefabs/Authentication/AuthenticationUI.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Assert.That(prefab, Is.Not.Null);

        GameObject uiObject = UnityEngine.Object.Instantiate(prefab);
        var errorModal = new GameObject("AuthenticationErrorModal");
        var portugueseErrorText = new GameObject("PortugueseErrorText").AddComponent<TextMeshProUGUI>();
        var englishErrorText = new GameObject("EnglishErrorText").AddComponent<TextMeshProUGUI>();
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            throw new AssertionException("Backend must not be called when passwords do not match."));

        try
        {
            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var store = new ControllerRefreshTokenStore();
                var session = new SessionManager(authentication, store);
                var ui = uiObject.GetComponent<AuthenticationUIController>();
                Assert.That(ui, Is.Not.Null);

                ui.SetErrorModal(errorModal, portugueseErrorText, englishErrorText);
                ui.Initialize(
                    new LoginController(session),
                    new RegisterController(authentication),
                    session,
                    null);

                TMP_InputField password = FindInputField(uiObject, "RegisterPasswordInput");
                TMP_InputField confirmation = FindInputField(uiObject, "RegisterConfirmPasswordInput");
                password.text = "dummy-password";
                confirmation.text = "different-password";

                FindButton(uiObject, "RegisterButton").onClick.Invoke();

                Assert.That(errorModal.activeSelf, Is.False);
                Assert.That(
                    FindText(uiObject, "RegisterStatusText").text,
                    Is.EqualTo("As senhas informadas não coincidem."));
                Assert.That(handler.RequestCount, Is.EqualTo(0));
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(uiObject);
            UnityEngine.Object.DestroyImmediate(errorModal);
            UnityEngine.Object.DestroyImmediate(portugueseErrorText.gameObject);
            UnityEngine.Object.DestroyImmediate(englishErrorText.gameObject);
        }
    }

    [Test]
    public void OpeningAuthenticationPanelsResetsTheirTransientControls()
    {
        const string prefabPath = "Assets/Prefabs/Authentication/AuthenticationUI.prefab";
        var root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
        var mode = new GameObject("UI mode for test");
        try
        {
            using var auth = new AuthenticationManager("https://example.invalid");
            var session = new SessionManager(auth, new ControllerRefreshTokenStore());
            var ui = root.GetComponent<AuthenticationUIController>();
            ui.Initialize(new LoginController(session), new RegisterController(auth), session,
                mode.AddComponent<ModoJogoManager>());

            var loginLoading = ReadPrivateField<GameObject>(ui, "loginLoading");
            var registerLoading = ReadPrivateField<GameObject>(ui, "registerLoading");
            var remember = ReadPrivateField<Toggle>(ui, "rememberMeToggle");
            loginLoading.SetActive(true);
            registerLoading.SetActive(true);
            remember.SetIsOnWithoutNotify(true);
            ui.OpenLogin();
            Assert.That(loginLoading.activeSelf, Is.False);
            Assert.That(registerLoading.activeSelf, Is.False);
            Assert.That(remember.isOn, Is.False);

            registerLoading.SetActive(true);
            ui.OpenRegister();
            Assert.That(registerLoading.activeSelf, Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(mode);
        }
    }

    [Test]
    public void AuthenticationUIInitializesDependenciesOnlyOnceAcrossActivationChanges()
    {
        const string prefabPath = "Assets/Prefabs/Authentication/AuthenticationUI.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Assert.That(prefab, Is.Not.Null);

        GameObject uiObject = UnityEngine.Object.Instantiate(prefab);
        try
        {
            AuthenticationUIController ui = uiObject.GetComponent<AuthenticationUIController>();
            Assert.That(ui, Is.Not.Null);
            Assert.That(
                ReadPrivateField<string>(ui, "backendBaseUrl"),
                Is.EqualTo("http://localhost:5000/"));

            InvokePrivateMethod(ui, "InitializeOwnedDependencies");
            AuthenticationManager authentication =
                ReadPrivateField<AuthenticationManager>(ui, "ownedAuthenticationManager");
            SessionManager session = ReadPrivateField<SessionManager>(ui, "sessionManager");
            LoginController login = ReadPrivateField<LoginController>(ui, "loginController");
            RegisterController register = ReadPrivateField<RegisterController>(ui, "registerController");

            Assert.That(authentication, Is.Not.Null);
            Assert.That(session, Is.Not.Null);
            Assert.That(login, Is.Not.Null);
            Assert.That(register, Is.Not.Null);

            uiObject.SetActive(false);
            uiObject.SetActive(true);
            InvokePrivateMethod(ui, "InitializeOwnedDependencies");

            Assert.That(
                ReadPrivateField<AuthenticationManager>(ui, "ownedAuthenticationManager"),
                Is.SameAs(authentication));
            Assert.That(ReadPrivateField<SessionManager>(ui, "sessionManager"), Is.SameAs(session));
            Assert.That(ReadPrivateField<LoginController>(ui, "loginController"), Is.SameAs(login));
            Assert.That(ReadPrivateField<RegisterController>(ui, "registerController"), Is.SameAs(register));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(uiObject);
        }
    }

    public sealed class SessionManagerTests
    {
        [Test]
        public async Task RememberedLoginPersistsOnlyRefreshToken()
        {
            var store = new MemoryRefreshTokenStore { Token = "previous-token" };
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
                Task.FromResult(JsonResponse(HttpStatusCode.OK, TokenResponse("access-1", "refresh-1", 900))));

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, store);
                AuthenticationResult<bool> result =
                    await session.LoginAsync("test-user", "test-password", true);

                Assert.That(result.IsSuccess, Is.True);
                Assert.That(session.AccessToken, Is.EqualTo("access-1"));
                Assert.That(session.AuthenticatedUserId, Is.EqualTo(42));
                Assert.That(session.RememberMe, Is.True);
                Assert.That(store.Token, Is.EqualTo("refresh-1"));
                Assert.That(store.SaveCount, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task LoginWithoutRememberDoesNotPersistRefreshToken()
        {
            var store = new MemoryRefreshTokenStore { Token = "previous-token" };
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
                Task.FromResult(JsonResponse(HttpStatusCode.OK, TokenResponse("access-1", "refresh-1", 900))));

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, store);
                AuthenticationResult<bool> result =
                    await session.LoginAsync("test-user", "test-password", false);

                Assert.That(result.IsSuccess, Is.True);
                Assert.That(session.AccessToken, Is.EqualTo("access-1"));
                Assert.That(session.AuthenticatedUserId, Is.EqualTo(42));
                Assert.That(session.RememberMe, Is.False);
                Assert.That(store.Token, Is.Null);
                Assert.That(store.SaveCount, Is.EqualTo(0));
                Assert.That(store.ClearCount, Is.GreaterThan(0));
            }
        }

        [Test]
        public async Task RestoreSessionRotatesAndPersistsRefreshToken()
        {
            var store = new MemoryRefreshTokenStore { Token = "saved-refresh" };
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            {
                if (request.RequestUri.AbsolutePath == "/api/auth/refresh")
                {
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, TokenResponse("access-new", "refresh-new", 900)));
                }

                Assert.That(request.RequestUri.AbsolutePath, Is.EqualTo("/api/users/me"));
                Assert.That(request.Headers.Authorization.ToString(), Is.EqualTo("Bearer access-new"));
                return Task.FromResult(JsonResponse(HttpStatusCode.OK, CurrentUserResponse(73)));
            });

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, store);
                AuthenticationResult<bool> result = await session.RestoreSessionAsync();

                Assert.That(result.IsSuccess, Is.True);
                Assert.That(result.Value, Is.True);
                Assert.That(session.AccessToken, Is.EqualTo("access-new"));
                Assert.That(session.AuthenticatedUserId, Is.EqualTo(73));
                Assert.That(session.RememberMe, Is.True);
                Assert.That(store.Token, Is.EqualTo("refresh-new"));
                Assert.That(store.SaveCount, Is.EqualTo(1));
                Assert.That(handler.RequestCount, Is.EqualTo(2));
            }
        }

        [Test]
        public async Task TemporaryCurrentUserFailureClearsIdentityButKeepsRefreshedSession()
        {
            var store = new MemoryRefreshTokenStore { Token = "saved-refresh" };
            int requestIndex = 0;
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            {
                requestIndex++;
                if (requestIndex == 1)
                {
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, TokenResponse("access-old", "refresh-old", 900, 12)));
                }

                if (requestIndex == 2)
                {
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, TokenResponse("access-new", "refresh-new", 900, 99)));
                }

                throw new HttpRequestException("temporary network failure");
            });

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, store);
                AuthenticationResult<bool> loginResult =
                    await session.LoginAsync("test-user", "test-password", true);
                Assert.That(loginResult.IsSuccess, Is.True);
                Assert.That(session.AuthenticatedUserId, Is.EqualTo(12));

                AuthenticationResult<bool> restoreResult = await session.RestoreSessionAsync();

                Assert.That(restoreResult.IsSuccess, Is.False);
                Assert.That(restoreResult.Error.Type, Is.EqualTo(AuthenticationFailureType.Connection));
                Assert.That(session.AuthenticatedUserId, Is.Null);
                Assert.That(session.AccessToken, Is.EqualTo("access-new"));
                Assert.That(store.Token, Is.EqualTo("refresh-new"));
            }
        }

        [Test]
        public async Task RejectedCurrentUserClearsIdentityAndInvalidatesLocalSession()
        {
            var store = new MemoryRefreshTokenStore();
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            {
                if (request.RequestUri.AbsolutePath == "/api/auth/login")
                {
                    return Task.FromResult(JsonResponse(
                        HttpStatusCode.OK,
                        TokenResponse("access-login", "refresh-login", 900, 12)));
                }

                if (request.RequestUri.AbsolutePath == "/api/auth/refresh")
                {
                    return Task.FromResult(JsonResponse(
                        HttpStatusCode.OK,
                        TokenResponse("access-renewed", "refresh-renewed", 900, 12)));
                }

                return Task.FromResult(JsonResponse(
                    HttpStatusCode.Unauthorized,
                    "{\"error\":{\"code\":\"unauthorized\",\"message\":\"Sessão inválida.\"}}"));
            });

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, store);
                await session.LoginAsync("test-user", "test-password", true);
                Assert.That(session.AuthenticatedUserId, Is.EqualTo(12));

                AuthenticationResult<bool> restoreResult = await session.RestoreSessionAsync();

                Assert.That(restoreResult.IsSuccess, Is.False);
                Assert.That(restoreResult.Error.Type, Is.EqualTo(AuthenticationFailureType.InvalidSession));
                Assert.That(session.AuthenticatedUserId, Is.Null);
                Assert.That(session.AccessToken, Is.Null);
                Assert.That(store.Token, Is.Null);
                Assert.That(handler.RequestCount, Is.EqualTo(3));
            }
        }

        [Test]
        public async Task LoginSwitchesIdentityAndFailedLoginDoesNotKeepPreviousIdentity()
        {
            int loginCount = 0;
            var store = new MemoryRefreshTokenStore();
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            {
                loginCount++;
                return Task.FromResult(loginCount == 1
                    ? JsonResponse(HttpStatusCode.OK, TokenResponse("access-first", "refresh-first", 900, 12))
                    : JsonResponse(
                        HttpStatusCode.Unauthorized,
                        "{\"error\":{\"code\":\"unauthorized\",\"message\":\"Credenciais inválidas.\"}}"));
            });

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, store);
                AuthenticationResult<bool> firstLogin =
                    await session.LoginAsync("first-user", "test-password", false);
                Assert.That(firstLogin.IsSuccess, Is.True);
                Assert.That(session.AuthenticatedUserId, Is.EqualTo(12));

                AuthenticationResult<bool> failedLogin =
                    await session.LoginAsync("second-user", "wrong-password", false);

                Assert.That(failedLogin.IsSuccess, Is.False);
                Assert.That(session.AuthenticatedUserId, Is.Null);
                Assert.That(session.AccessToken, Is.Null);
            }
        }

        [Test]
        public async Task SuccessfulAccountSwitchReplacesUserId()
        {
            int loginCount = 0;
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            {
                loginCount++;
                return Task.FromResult(JsonResponse(
                    HttpStatusCode.OK,
                    TokenResponse(
                        "access-" + loginCount,
                        "refresh-" + loginCount,
                        900,
                        loginCount == 1 ? 12 : 73)));
            });

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, new MemoryRefreshTokenStore());
                await session.LoginAsync("first-user", "test-password", false);
                await session.LoginAsync("second-user", "test-password", false);

                Assert.That(session.AuthenticatedUserId, Is.EqualTo(73));
                Assert.That(session.AccessToken, Is.EqualTo("access-2"));
            }
        }

        [Test]
        public async Task RefreshReconfirmsIdentityFromCurrentUserEndpoint()
        {
            int requestIndex = 0;
            var renovacaoRemota = new TaskCompletionSource<HttpResponseMessage>();
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            {
                requestIndex++;
                if (request.RequestUri.AbsolutePath == "/api/auth/login")
                {
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, TokenResponse("access-1", "refresh-1", 900, 12)));
                }

                if (request.RequestUri.AbsolutePath == "/api/auth/refresh")
                {
                    return renovacaoRemota.Task;
                }

                Assert.That(request.RequestUri.AbsolutePath, Is.EqualTo("/api/users/me"));
                return Task.FromResult(JsonResponse(HttpStatusCode.OK, CurrentUserResponse(73)));
            });

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, new MemoryRefreshTokenStore());
                await session.LoginAsync("test-user", "test-password", false);
                var propriedadeRenovacao = typeof(SessionManager).GetProperty("RenovacaoEmAndamento",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var pendente = session.RefreshAsync();
                bool renovando = (bool)propriedadeRenovacao.GetValue(session);
                bool autenticadoDuranteRenovacao = session.IsAuthenticated;
                renovacaoRemota.SetResult(JsonResponse(HttpStatusCode.OK, TokenResponse("access-2", "refresh-2", 900, 99)));
                AuthenticationResult<bool> refreshResult = await pendente;

                Assert.That(renovando, Is.True);
                Assert.That(autenticadoDuranteRenovacao, Is.False);
                Assert.That(propriedadeRenovacao.GetValue(session), Is.False);
                Assert.That(refreshResult.IsSuccess, Is.True);
                Assert.That(session.AuthenticatedUserId, Is.EqualTo(73));
                Assert.That(session.AccessToken, Is.EqualTo("access-2"));
                Assert.That(handler.RequestCount, Is.EqualTo(3));
            }
        }

        [Test]
        public async Task ExpiredRefreshTokenIsClearedAndNotReused()
        {
            var store = new MemoryRefreshTokenStore { Token = "expired-refresh" };
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
                Task.FromResult(JsonResponse(
                    HttpStatusCode.Unauthorized,
                    "{\"error\":{\"code\":\"unauthorized\",\"message\":\"Refresh token inválido ou expirado.\"}}")));

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, store);
                AuthenticationResult<bool> restoreResult = await session.RestoreSessionAsync();

                Assert.That(restoreResult.IsSuccess, Is.False);
                Assert.That(restoreResult.Error.Type, Is.EqualTo(AuthenticationFailureType.InvalidSession));
                Assert.That(session.AccessToken, Is.Null);
                Assert.That(store.Token, Is.Null);

                AuthenticationResult<bool> retryResult = await session.RefreshAsync();
                Assert.That(retryResult.IsSuccess, Is.False);
                Assert.That(retryResult.Error.Type, Is.EqualTo(AuthenticationFailureType.InvalidSession));
                Assert.That(handler.RequestCount, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task ConnectionFailureDuringRenewalDoesNotReuseSavedToken()
        {
            var store = new MemoryRefreshTokenStore { Token = "possibly-rotated-refresh" };
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
                throw new HttpRequestException("connection interrupted"));

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, store);
                AuthenticationResult<bool> restoreResult = await session.RestoreSessionAsync();

                Assert.That(restoreResult.IsSuccess, Is.False);
                Assert.That(restoreResult.Error.Type, Is.EqualTo(AuthenticationFailureType.Connection));
                Assert.That(store.Token, Is.Null);
                Assert.That(session.AccessToken, Is.Null);
                Assert.That(handler.RequestCount, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task FailedPersistenceOfRotatedTokenClearsSessionAndRevokesIt()
        {
            var store = new MemoryRefreshTokenStore { Token = "saved-refresh", FailSave = true };
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            {
                if (request.RequestUri.AbsolutePath == "/api/auth/refresh")
                {
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, TokenResponse("access-new", "refresh-new", 900)));
                }

                return Task.FromResult(JsonResponse(HttpStatusCode.OK, "{\"data\":{\"message\":\"Sessão encerrada.\"}}"));
            });

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, store);
                AuthenticationResult<bool> result = await session.RestoreSessionAsync();

                Assert.That(result.IsSuccess, Is.False);
                Assert.That(result.Error.Type, Is.EqualTo(AuthenticationFailureType.Storage));
                Assert.That(session.AccessToken, Is.Null);
                Assert.That(store.Token, Is.Null);
                Assert.That(handler.RequestCount, Is.EqualTo(2));
            }
        }

        [Test]
        public async Task LogoutClearsMemoryAndStoredRefreshToken()
        {
            var store = new MemoryRefreshTokenStore();
            var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            {
                if (request.RequestUri.AbsolutePath == "/api/auth/login")
                {
                    return Task.FromResult(JsonResponse(HttpStatusCode.OK, TokenResponse("access-1", "refresh-1", 900)));
                }

                return Task.FromResult(JsonResponse(HttpStatusCode.OK, "{\"data\":{\"message\":\"Sessão encerrada.\"}}"));
            });

            using (var authentication = new AuthenticationManager("https://example.invalid", handler))
            {
                var session = new SessionManager(authentication, store);
                await session.LoginAsync("test-user", "test-password", true);

                AuthenticationResult<bool> logoutResult = await session.LogoutAsync();

                Assert.That(logoutResult.IsSuccess, Is.True);
                Assert.That(session.AccessToken, Is.Null);
                Assert.That(session.AuthenticatedUserId, Is.Null);
                Assert.That(session.IsAuthenticated, Is.False);
                Assert.That(store.Token, Is.Null);
            }
        }

        [Test]
        public void WindowsDpapiStoreProtectsAndRemovesTestToken()
        {
            if (Application.platform != RuntimePlatform.WindowsEditor &&
                Application.platform != RuntimePlatform.WindowsPlayer)
            {
                Assert.Ignore("DPAPI é testado somente no Windows.");
            }

            string directory = Path.Combine(Path.GetTempPath(), "unity-auth-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "refresh.dpapi");
            string token = "dummy-refresh-token-" + Guid.NewGuid().ToString("N");
            try
            {
                var store = new WindowsDpapiRefreshTokenStore(path);
                store.Save(token);

                Assert.That(store.Load(), Is.EqualTo(token));
                Assert.That(File.Exists(path), Is.True);
                Assert.That(Encoding.UTF8.GetString(File.ReadAllBytes(path)), Does.Not.Contain(token));

                store.Clear();
                Assert.That(File.Exists(path), Is.False);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private static string TokenResponse(
            string accessToken,
            string refreshToken,
            int expiresIn,
            int userId = 42)
        {
            return "{\"data\":{\"user\":{\"id\":" + userId +
                   "},\"access_token\":\"" + accessToken +
                   "\",\"refresh_token\":\"" + refreshToken +
                   "\",\"expires_in\":" + expiresIn + "}}";
        }

        private static string CurrentUserResponse(int userId)
        {
            return "{\"data\":{\"id\":" + userId +
                   ",\"email\":\"test@example.invalid\",\"username\":\"test-user\",\"status\":true}}";
        }

        private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json)
        {
            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }

        private sealed class MemoryRefreshTokenStore : IRefreshTokenStore
        {
            public string Token { get; set; }
            public bool FailSave { get; set; }
            public int SaveCount { get; private set; }
            public int ClearCount { get; private set; }

            public string Load()
            {
                return Token;
            }

            public void Save(string refreshToken)
            {
                if (FailSave)
                {
                    throw new RefreshTokenStoreException("simulated storage failure");
                }

                Token = refreshToken;
                SaveCount++;
            }

            public void Clear()
            {
                Token = null;
                ClearCount++;
            }
        }

        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responseFactory;

            public int RequestCount { get; private set; }

            public StubHttpMessageHandler(
                Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responseFactory)
            {
                this.responseFactory = responseFactory;
            }

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                RequestCount++;
                return responseFactory(request, cancellationToken);
            }
        }
    }

    [Test]
    public async Task LoginReportsInvalidCredentials()
    {
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            Task.FromResult(JsonResponse(
                HttpStatusCode.Unauthorized,
                "{\"error\":{\"code\":\"unauthorized\",\"message\":\"Credenciais inválidas.\"}}")));

        using (var manager = new AuthenticationManager("https://example.invalid", handler))
        {
            AuthenticationResult<AuthenticationTokens> result =
                await manager.LoginAsync("test-user", "wrong-password");

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error.Type, Is.EqualTo(AuthenticationFailureType.InvalidCredentials));
            Assert.That(result.Error.Code, Is.EqualTo("unauthorized"));
        }
    }

    [Test]
    public async Task RefreshParsesRotatedTokens()
    {
        string capturedPath = null;
        string capturedBody = null;
        var handler = new StubHttpMessageHandler(async (request, cancellationToken) =>
        {
            capturedPath = request.RequestUri.AbsolutePath;
            capturedBody = await request.Content.ReadAsStringAsync();
            return JsonResponse(HttpStatusCode.OK, TokenResponse("access-2", "refresh-2", 900));
        });

        using (var manager = new AuthenticationManager("https://example.invalid", handler))
        {
            AuthenticationResult<AuthenticationTokens> result =
                await manager.RefreshAsync("refresh-1");

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.AccessToken, Is.EqualTo("access-2"));
            Assert.That(result.Value.RefreshToken, Is.EqualTo("refresh-2"));
            Assert.That(capturedPath, Is.EqualTo("/api/auth/refresh"));
            JObject requestBody = JObject.Parse(capturedBody);
            Assert.That(requestBody.Count, Is.EqualTo(1));
            Assert.That(requestBody.Value<string>("refresh_token"), Is.EqualTo("refresh-1"));
        }
    }

    [Test]
    public async Task LogoutPostsOnlyRefreshToken()
    {
        string capturedPath = null;
        string capturedBody = null;
        var handler = new StubHttpMessageHandler(async (request, cancellationToken) =>
        {
            capturedPath = request.RequestUri.AbsolutePath;
            capturedBody = await request.Content.ReadAsStringAsync();
            return JsonResponse(HttpStatusCode.OK, "{\"data\":{\"message\":\"Sessão encerrada.\"}}");
        });

        using (var manager = new AuthenticationManager("https://example.invalid", handler))
        {
            AuthenticationResult<bool> result = await manager.LogoutAsync("refresh-1");

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(capturedPath, Is.EqualTo("/api/auth/logout"));
            JObject requestBody = JObject.Parse(capturedBody);
            Assert.That(requestBody.Count, Is.EqualTo(1));
            Assert.That(requestBody.Value<string>("refresh_token"), Is.EqualTo("refresh-1"));
        }
    }

    [Test]
    public async Task ConnectionFailureIsReported()
    {
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            throw new HttpRequestException("offline"));

        using (var manager = new AuthenticationManager("https://example.invalid", handler))
        {
            AuthenticationResult<AuthenticationTokens> result =
                await manager.LoginAsync("test-user", "test-password");

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error.Type, Is.EqualTo(AuthenticationFailureType.Connection));
        }
    }

    [Test]
    public async Task MalformedSuccessResponseIsReported()
    {
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, "{\"data\":{\"access_token\":\"access-only\"}}")));

        using (var manager = new AuthenticationManager("https://example.invalid", handler))
        {
            AuthenticationResult<AuthenticationTokens> result =
                await manager.LoginAsync("test-user", "test-password");

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error.Type, Is.EqualTo(AuthenticationFailureType.UnexpectedResponse));
        }
    }

    private static string TokenResponse(
        string accessToken,
        string refreshToken,
        int expiresIn,
        int userId = 42)
    {
        return "{\"data\":{\"user\":{\"id\":" + userId +
               "},\"access_token\":\"" + accessToken +
               "\",\"refresh_token\":\"" + refreshToken +
               "\",\"expires_in\":" + expiresIn + "}}";
    }

    private static string CurrentUserResponse(int userId)
    {
        return "{\"data\":{\"id\":" + userId +
               ",\"email\":\"test@example.invalid\",\"username\":\"test-user\",\"status\":true}}";
    }

    private static TMP_InputField FindInputField(GameObject root, string objectName)
    {
        return FindComponent<TMP_InputField>(root, objectName);
    }

    private static Button FindButton(GameObject root, string objectName)
    {
        return FindComponent<Button>(root, objectName);
    }

    private static TMP_Text FindText(GameObject root, string objectName)
    {
        return FindComponent<TMP_Text>(root, objectName);
    }

    private static T FindComponent<T>(GameObject root, string objectName)
        where T : Component
    {
        T[] components = root.GetComponentsInChildren<T>(true);
        foreach (T component in components)
        {
            if (component != null &&
                string.Equals(component.gameObject.name, objectName, StringComparison.Ordinal))
            {
                return component;
            }
        }

        Assert.Fail("Não foi encontrado " + objectName + " no prefab de autenticação.");
        return null;
    }

    private static T ReadPrivateField<T>(object instance, string fieldName)
    {
        FieldInfo field = instance.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, "Campo privado não encontrado: " + fieldName);
        return (T)field.GetValue(instance);
    }

    private static void InvokePrivateMethod(object instance, string methodName)
    {
        MethodInfo method = instance.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, "Método privado não encontrado: " + methodName);
        method.Invoke(instance, null);
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json)
    {
        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responseFactory;

        public int RequestCount { get; private set; }

        public StubHttpMessageHandler(
            Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responseFactory)
        {
            this.responseFactory = responseFactory;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            return responseFactory(request, cancellationToken);
        }
    }

    private sealed class ControllerRefreshTokenStore : IRefreshTokenStore
    {
        public string Token { get; private set; }

        public string Load()
        {
            return Token;
        }

        public void Save(string refreshToken)
        {
            Token = refreshToken;
        }

        public void Clear()
        {
            Token = null;
        }
    }
}
