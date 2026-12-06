using System;
using System.Reflection;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Oculus.Interaction;

public sealed class ApresentacaoRVTests
{
    private const BindingFlags Interno = BindingFlags.NonPublic | BindingFlags.Instance;
    private const BindingFlags Estatico = BindingFlags.NonPublic | BindingFlags.Static;

    [Test]
    public void WindowsSemInicializacaoAutomaticaMantemLoaderOpenXR()
    {
        var xr = UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget
            .XRGeneralSettingsForBuildTarget(UnityEditor.BuildTargetGroup.Standalone);
        Assert.That(xr.InitManagerOnStart, Is.False);
        Assert.That(xr.Manager.activeLoaders,
            Has.Some.InstanceOf<UnityEngine.XR.OpenXR.OpenXRLoader>());
    }

    [Test]
    public void MicrofoneLinkSoEPreferidoEmRVQuandoIdentificavel()
    {
        const string link = "Headset Microphone (Oculus Virtual Audio Device)";
        var selecionar = typeof(SpeakingUI).GetMethod("SelecionarMicrofoneLink", Estatico);
        string Escolher(bool rv, params string[] nomes) =>
            (string)selecionar.Invoke(null, new object[] { nomes, rv });
        Assert.That(Escolher(false, "USB Microphone", link), Is.Null);
        Assert.That(Escolher(true, "USB Microphone", link), Is.EqualTo(link));
        Assert.That(Escolher(true, "USB Microphone"), Is.Null);
        Assert.That(Escolher(true, link, "Microphone (Meta Quest)"), Is.Null);
    }

    [Test]
    public void HistoricoAdministrativoUsaFundoESeparaTextoDosBotoes()
    {
        const string cidade = "Assets/Versatile Studio Assets/Demo City By Versatile Studio/Scenes/demo_city_night.unity";
        var anterior = UnityEditor.SceneManagement.EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var cena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(cidade);
            var editor = Array.Find(cena.GetRootGameObjects(), raiz =>
                    raiz.GetComponentInChildren<ModalGerenciarExercicios>(true) != null)
                .GetComponentInChildren<ModalGerenciarExercicios>(true);
            var painel = (GameObject)typeof(ModalGerenciarExercicios).Assembly.GetType("VinculosModaisTcc")
                .GetMethod("Painel", Estatico).Invoke(null, new object[] { editor.gameObject, "ModalErroAviso" });
            painel = UnityEngine.Object.Instantiate(painel, painel.transform.parent, false);
            for (Transform atual = painel.transform; atual != null; atual = atual.parent)
                atual.gameObject.SetActive(true);
            var ok = painel.GetComponentInChildren<Button>(true);
            var extras = new[] { UnityEngine.Object.Instantiate(ok), UnityEngine.Object.Instantiate(ok) };
            var msg = Array.Find(painel.GetComponentsInChildren<TMPro.TMP_Text>(true), t => t.name == "MsgErroAviso");
            msg.text = new System.Text.StringBuilder().Insert(0, "Versão publicada · Revisão do roteiro\n", 24).ToString();
            typeof(ModalGerenciarExercicios).GetMethod("OrganizarAviso", Interno)
                .Invoke(editor, new object[] { painel, ok, null, extras, true });
            Assert.That(painel.GetComponent<Image>().maskable, Is.False);
            Assert.That(painel.GetComponent<Image>().color.a, Is.EqualTo(1f));
            Assert.That(msg.GetComponentInParent<ScrollRect>(), Is.Not.Null);
            foreach (var extra in extras)
            {
                Assert.That(extra.transform.parent, Is.SameAs(ok.transform.parent));
                Assert.That(extra.GetComponent<LayoutElement>().flexibleWidth, Is.EqualTo(1f));
            }
        }
        finally
        {
            if (anterior.Length > 0 && Array.TrueForAll(anterior, cena => !string.IsNullOrEmpty(cena.path)))
                UnityEditor.SceneManagement.EditorSceneManager.RestoreSceneManagerSetup(anterior);
            else
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        }
    }

    [Test]
    public void FormularioRealDeFalaPreservaAlvoNaSoltura()
    {
        const string cidade = "Assets/Versatile Studio Assets/Demo City By Versatile Studio/Scenes/demo_city_night.unity";
        var anterior = UnityEditor.SceneManagement.EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var cena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(cidade);
            RectTransform formulario = null;
            foreach (var raiz in cena.GetRootGameObjects())
            {
                formulario = Array.Find(raiz.GetComponentsInChildren<RectTransform>(true),
                    rect => rect.name == "ModalFormFalaNPC");
                if (formulario != null) break;
            }
            Assert.That(formulario, Is.Not.Null);
            for (Transform atual = formulario; atual != null; atual = atual.parent)
                atual.gameObject.SetActive(true);
            if (!formulario.TryGetComponent<Canvas>(out var canvas))
                canvas = formulario.gameObject.AddComponent<Canvas>();
            var resolver = typeof(RaycasterModalVR).GetMethod("TentarSolturaDeBotaoAdministrativo", Estatico);
            var botoes = formulario.GetComponentsInChildren<Button>(true);
            foreach (string nome in new[] { "BtnVoltar", "BtnSalvar", "Limpar" })
            {
                var botao = Array.Find(botoes, b => b.name == nome
                    || b.GetComponentInChildren<TMPro.TMP_Text>(true)?.text == nome);
                Assert.That(botao, Is.Not.Null, nome);
                var alvo = botao.targetGraphic.gameObject;
                var evento = new PointerEventData(EventSystem.current)
                {
                    pointerPress = botao.gameObject,
                    eligibleForClick = true,
                    pointerPressRaycast = new RaycastResult { gameObject = alvo },
                    pointerCurrentRaycast = new RaycastResult { gameObject = formulario.gameObject }
                };
                object[] args = { evento, formulario, canvas.rootCanvas, default(RaycastResult) };
                Assert.That(resolver.Invoke(null, args), Is.True, nome);
                Assert.That(ExecuteEvents.GetEventHandler<IPointerClickHandler>(((RaycastResult)args[3]).gameObject),
                    Is.SameAs(botao.gameObject), nome);
                evento.eligibleForClick = false;
                Assert.That(resolver.Invoke(null, args), Is.False, nome);
            }
        }
        finally
        {
            if (anterior.Length > 0 && Array.TrueForAll(anterior, cena => !string.IsNullOrEmpty(cena.path)))
                UnityEditor.SceneManagement.EditorSceneManager.RestoreSceneManagerSetup(anterior);
            else
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        }
    }

    [UnityTest]
    public IEnumerator EventosMetaChegamAosBotoesAposTrocasDePainel()
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(
            UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();

        var entrada = new GameObject("EventSystem", typeof(EventSystem), typeof(PointableCanvasModule));
        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RaycasterModalVR)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        ((RectTransform)canvas.transform).sizeDelta = new Vector2(600, 400);
        canvas.transform.localScale = Vector3.one * 0.002f;
        var modulo = entrada.GetComponent<PointableCanvasModule>();
        yield return null;
        modulo.ActivateModule();
        yield return TestarCliquesMeta(entrada, canvas, modulo);
        yield return new ExitPlayMode();
    }

    private static IEnumerator TestarCliquesMeta(GameObject entrada, Canvas canvas, PointableCanvasModule modulo)
    {
        var superficie = new RenderTexture(640, 480, 16);
        entrada.GetComponent<Camera>().targetTexture = superficie;
        var ponteiro = new PonteiroSimulado(canvas);
        string rastro = "";
        void Observar(PointableCanvasModule.Pointer p) => p.WhenUpdated += e =>
            rastro += $" alvo={e.pointerCurrentRaycast.gameObject?.name} press={e.pointerPress?.name} pos={e.position};";
        PointableCanvasModule.WhenPointerStarted += Observar;
        PointableCanvasModule.RegisterPointableCanvas(ponteiro);
        try
        {
            var disponiveis = new GameObject("Opções", typeof(RectTransform)).transform;
            var montagem = new GameObject("Resposta", typeof(RectTransform)).transform;
            disponiveis.SetParent(canvas.transform, false);
            montagem.SetParent(canvas.transform, false);
            int id = 100;
            for (int ciclo = 0; ciclo < 3; ciclo++)
            {
                foreach (string nome in new[] { "Bloco", "Confirmar", "Speaking", "Voltar", "Salvar exercício" })
                {
                    var botao = new GameObject(nome, typeof(Image), typeof(Button)).GetComponent<Button>();
                    var rect = (RectTransform)botao.transform;
                    rect.SetParent(canvas.transform, false);
                    rect.sizeDelta = new Vector2(240, 80);
                    botao.targetGraphic = botao.GetComponent<Image>();
                    if (nome == "Bloco")
                    {
                        rect.SetParent(disponiveis, false);
                        botao.gameObject.AddComponent<BlocoItem>().Setup(disponiveis, montagem);
                    }
                    int cliques = 0;
                    botao.onClick.AddListener(() => cliques++);
                    yield return null;
                    Canvas.ForceUpdateCanvases();

                    id++;
                    rastro = "";
                    foreach (var evento in new[] { PointerEventType.Hover, PointerEventType.Select,
                        PointerEventType.Unselect, PointerEventType.Unhover })
                    {
                        ponteiro.ProcessPointerEvent(new PointerEvent(id, evento, new Pose(rect.position, Quaternion.identity)));
                        modulo.Process();
                    }

                    Assert.That(cliques, Is.EqualTo(1), nome + rastro);
                    if (nome == "Bloco")
                        Assert.That(rect.parent, Is.SameAs(montagem), "O clique deve mover o bloco para a resposta.");
                    botao.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(botao.gameObject);
                }
            }
        }
        finally
        {
            PointableCanvasModule.WhenPointerStarted -= Observar;
            PointableCanvasModule.UnregisterPointableCanvas(ponteiro);
            UnityEngine.Object.Destroy(superficie);
            UnityEngine.Object.Destroy(canvas.gameObject);
            UnityEngine.Object.Destroy(entrada);
        }
    }

    private sealed class PonteiroSimulado : IPointableCanvas
    {
        public Canvas Canvas { get; }
        public event Action<PointerEvent> WhenPointerEventRaised;
        public PonteiroSimulado(Canvas canvas) => Canvas = canvas;
        public void ProcessPointerEvent(PointerEvent evento) => WhenPointerEventRaised?.Invoke(evento);
    }

    [Test]
    public void DiagnosticarCollidersDoMarketNaCena()
    {
        const string cidade = "Assets/Versatile Studio Assets/Demo City By Versatile Studio/Scenes/demo_city_night.unity";
        var anterior = UnityEditor.SceneManagement.EditorSceneManager.GetSceneManagerSetup();
        var gerenteAnterior = ProdutoManager.Instance;
        var sessao = IniciarMarketB1();
        try
        {
            var cena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(cidade);
            var produtos = Array.Find(cena.GetRootGameObjects(), raiz => raiz.GetComponentInChildren<ProdutoManager>(true) != null)
                .GetComponentInChildren<ProdutoManager>(true);
            ProdutoManager.Instance = produtos;
            var emissor = new GameObject("Sonda Market").AddComponent<RaioCentralInteracao>();
            var mirar = typeof(RaioCentralInteracao).GetMethod("MirarAmbienteRV", Interno);
            var volume = (Collider)typeof(ProdutoManager).GetField("volumeExpositorHortifruti", Interno).GetValue(produtos);
            Assert.That(volume, Is.Not.Null);
            foreach (var grupo in new[] { produtos.grupoFrutas, produtos.grupoLeites,
                produtos.grupoCereais, produtos.grupoSalgadinhos })
                foreach (var item in grupo.GetComponentsInChildren<ProdutoInterativo>(true))
                    if (item.TryGetComponent<Collider>(out var colisor)) colisor.enabled = false;
            foreach (var grupo in new[] { produtos.grupoLegumes, produtos.grupoRefrigerantes })
            {
                var itens = grupo.GetComponentsInChildren<ProdutoInterativo>(true);
                Assert.That(itens, Is.Not.Empty);
                foreach (var item in itens)
                {
                    item.podePegar = true;
                    if (item.TryGetComponent<Collider>(out var colisor)) colisor.enabled = true;
                }

                Physics.SyncTransforms();
                var direcoes = new[] { volume.transform.right, -volume.transform.right,
                    volume.transform.forward, -volume.transform.forward };
                for (int i = 0; i < direcoes.Length; i++)
                {
                    var impactos = new System.Collections.Generic.Dictionary<string, int>();
                    int identificados = 0;
                    int identificadosAgora = 0;
                    int volumeIgnorado = 0;
                    foreach (var item in itens)
                    {
                        if (!item.TryGetComponent<Collider>(out var colisor)) continue;
                        Vector3 centro = colisor.bounds.center;
                        Vector3 desvio = 1.3f * direcoes[i] + Vector3.up * 0.35f;
                        var raio = new Ray(centro + desvio, -desvio);
                        object[] args = { raio, desvio.magnitude + 0.1f, null,
                            new Func<Collider, bool>(c => c.GetComponentInParent<ProdutoInterativo>() is { } p
                                && p.podePegar && p.transform.IsChildOf(grupo)), default(RaycastHit) };
                        if ((bool)mirar.Invoke(emissor, args)) ++identificadosAgora;
                        var hits = Physics.RaycastAll(raio, desvio.magnitude + 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
                        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                        bool passouExpositor = false;
                        foreach (var hit in hits)
                        {
                            if (hit.collider == volume)
                            {
                                ++volumeIgnorado;
                                passouExpositor = true;
                                continue;
                            }
                            if (hit.collider.GetComponentInParent<ProdutoInterativo>() is { } produto
                                && produto.transform.IsChildOf(grupo))
                            {
                                ++identificados;
                                break;
                            }
                            if (hit.collider.isTrigger) continue;
                            var nome = hit.collider.name;
                            if (grupo == produtos.grupoLegumes)
                                nome += $" (pai={hit.collider.transform.parent?.name}, frutas=" +
                                    $"{hit.collider.transform.IsChildOf(produtos.grupoFrutas)}, " +
                                    $"passouExpositor={passouExpositor}, dentro={volume.bounds.Contains(hit.point)}, " +
                                    $"produto={hit.collider.GetComponentInParent<ProdutoInterativo>() != null})";
                            impactos.TryGetValue(nome, out int total);
                            impactos[nome] = total + 1;
                            break;
                        }
                    }
                    Debug.Log($"[RV/Market cena] {grupo.name} direção={direcoes[i]} alvos={identificados}/{itens.Length} " +
                        $"após={identificadosAgora} expositor={volumeIgnorado} bloqueios={string.Join(", ", impactos)}");
                    Assert.That(identificadosAgora, Is.EqualTo(grupo == produtos.grupoLegumes ? itens.Length : identificados));
                }
            }
        }
        finally
        {
            EncerrarMarket(sessao);
            ProdutoManager.Instance = gerenteAnterior;
            if (anterior.Length > 0 && Array.TrueForAll(anterior, cena => !string.IsNullOrEmpty(cena.path)))
                UnityEditor.SceneManagement.EditorSceneManager.RestoreSceneManagerSetup(anterior);
            else
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        }
    }

    [UnityTest]
    public IEnumerator RaioMarketB1IdentificaEColetaLegumeERefrigerante()
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(
            UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        yield return new EnterPlayMode();
        TestarColetaMarket();
        yield return new ExitPlayMode();
    }

    private static void TestarColetaMarket()
    {
        var raiz = new GameObject("Market simulado");
        var produtos = raiz.AddComponent<ProdutoManager>();
        var emissor = raiz.AddComponent<RaioCentralInteracao>();
        raiz.AddComponent<MissionManager>();
        var sessao = IniciarMarketB1();
        try
        {
            var volume = GameObject.CreatePrimitive(PrimitiveType.Cube);
            volume.transform.SetParent(raiz.transform);
            volume.transform.position = new Vector3(0, 0, 2);
            volume.transform.localScale = new Vector3(1, 1, 2);
            typeof(ProdutoManager).GetField("volumeExpositorHortifruti", Interno)
                .SetValue(produtos, volume.GetComponent<Collider>());
            var frutas = new GameObject("GrupoFrutas");
            frutas.transform.SetParent(raiz.transform);
            produtos.grupoFrutas = frutas.transform;
            var decoracao = GameObject.CreatePrimitive(PrimitiveType.Cube);
            decoracao.transform.SetParent(frutas.transform);
            decoracao.transform.position = new Vector3(0, 0, 2);
            var legume = CriarProduto(TipoProdutoMercado.Vegetable, 0);
            var refri = CriarProduto(TipoProdutoMercado.Soda, 3);
            produtos.grupoLegumes = legume.transform.parent;
            produtos.grupoRefrigerantes = refri.transform.parent;
            produtos.LiberarProdutos("B1");
            Physics.SyncTransforms();
            var tipoRaio = typeof(RaioCentralInteracao);
            var disponivel = tipoRaio.GetMethod("AlvoDisponivelRV", Interno);
            var mirar = tipoRaio.GetMethod("MirarAmbienteRV", Interno);
            foreach (var produto in new[] { legume, refri })
            {
                object[] args = { new Ray(new Vector3(produto.transform.position.x, 0, 0), Vector3.forward),
                    5f, null, new Func<Collider, bool>(c => (bool)disponivel.Invoke(emissor, new object[] { c, null, null, null })),
                    default(RaycastHit) };
                Assert.That(mirar.Invoke(emissor, args), Is.True, produto.tipo.ToString());
                var alvo = ((RaycastHit)args[4]).collider;
                Assert.That(alvo.GetComponentInParent<ProdutoInterativo>(), Is.SameAs(produto));
                tipoRaio.GetField("objetoAtual", Interno).SetValue(emissor, alvo.gameObject);
                tipoRaio.GetMethod("PegarObjetoAtual", Interno).Invoke(emissor, null);
                Assert.That(produto.gameObject.activeSelf, Is.False);
            }
            Assert.That(produtos.MissaoProdutosConcluida(), Is.True);
        }
        finally
        {
            EncerrarMarket(sessao);
            UnityEngine.Object.Destroy(raiz);
        }
        ProdutoInterativo CriarProduto(TipoProdutoMercado tipo, float x)
        {
            var grupo = new GameObject(tipo.ToString());
            grupo.transform.SetParent(raiz.transform);
            var objeto = GameObject.CreatePrimitive(PrimitiveType.Cube);
            objeto.transform.SetParent(grupo.transform);
            objeto.transform.position = new Vector3(x, 0, 3.5f);
            objeto.AddComponent<DestacarObjeto>();
            var produto = objeto.AddComponent<ProdutoInterativo>();
            produto.tipo = tipo;
            return produto;
        }
    }

    private static object IniciarMarketB1()
    {
        var sessaoTipo = typeof(ProdutoManager).Assembly.GetType("SessaoCenario", true);
        var sessao = sessaoTipo.GetField("Atual", Estatico).GetValue(null);
        var visita = sessaoTipo.GetMethod("Preparar", Interno).Invoke(sessao, new object[] { "Market", "B1" });
        Assert.That(sessaoTipo.GetMethod("Iniciar", Interno).Invoke(sessao, new[] { visita }), Is.True);
        return sessao;
    }

    private static void EncerrarMarket(object sessao) =>
        sessao.GetType().GetMethod("Encerrar", Interno).Invoke(sessao, null);

    [TestCase(false, false, false, true, true)]
    [TestCase(true, false, false, true, false)]
    [TestCase(false, true, false, true, false)]
    [TestCase(false, false, true, true, false)]
    [TestCase(false, false, false, false, false)]
    public void LocomocaoRespeitaBloqueios(bool entrada, bool autenticacao, bool atividade, bool controle, bool esperado)
    {
        var calcular = typeof(ModoJogoManager).GetMethod("PodeLocomoverRV", Estatico);
        Assert.That(calcular.Invoke(null, new object[] { entrada, autenticacao, atividade, controle }), Is.EqualTo(esperado));
    }

    [TestCase(true, true, false, true)]
    [TestCase(false, true, false, false)]
    [TestCase(true, false, false, false)]
    [TestCase(true, true, true, false)]
    public void ToqueSoOcorreComTecladoMaoValidaESemControle(bool ativo, bool mao, bool controle, bool esperado)
    {
        var calcular = typeof(ModoJogoManager).GetMethod("PodeUsarToqueTecladoRV", Estatico);
        Assert.That(calcular.Invoke(null, new object[] { ativo, mao, controle }), Is.EqualTo(esperado));
    }

    [Test]
    public void InterfaceIgnoraOscilacoesECongelaDuranteInteracao()
    {
        var seguir = NovoSeguidor();
        Assert.That(seguir.Mover(Vector3.zero, Quaternion.identity), Is.True);
        Assert.That(seguir.Mover(new Vector3(0.015f, 0, 0), Yaw(3f)), Is.False);
        Assert.That(seguir.Mover(new Vector3(0.025f, 0, 0), Yaw(-5f)), Is.False);
        Assert.That(seguir.Mover(new Vector3(0.22f, 0, 0), Yaw(25f), congelar: true), Is.False);
        Assert.That(seguir.Posicao, Is.EqualTo(Vector3.zero));
    }

    [Test]
    public void InterfaceSegueSuavementeERealinhaEmTransporte()
    {
        var seguir = NovoSeguidor();
        seguir.Mover(Vector3.zero, Quaternion.identity);
        var destino = new Vector3(0.3f, 0f, 0f);
        Assert.That(seguir.Mover(destino, Yaw(20f)), Is.True);
        Assert.That(seguir.Posicao.x, Is.InRange(0.001f, 0.299f));
        for (int i = 0; i < 120; i++) seguir.Mover(destino, Yaw(20f));
        Assert.That(seguir.Posicao.x, Is.EqualTo(destino.x).Within(0.002f));
        destino = new Vector3(20f, 0f, 0f);
        seguir.Mover(destino, Quaternion.identity);
        Assert.That(seguir.Posicao, Is.EqualTo(destino));
    }

    [Test]
    public void RaioDoAmbienteRespeitaPrimeiroObstaculoSolido()
    {
        var raiz = new GameObject("Teste raio");
        var painel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var alvo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            painel.transform.position = new Vector3(1000f, 1000f, 1001f);
            alvo.transform.position = new Vector3(1000f, 1000f, 1003f);
            var obstaculo = painel.GetComponent<Collider>();
            var destino = alvo.GetComponent<Collider>();
            var emissor = raiz.AddComponent<RaioCentralInteracao>();
            var metodo = typeof(RaioCentralInteracao).GetMethod("MirarAmbienteRV", Interno);
            object[] args = { new Ray(new Vector3(1000f, 1000f, 1000f), Vector3.forward), 5f, raiz.transform,
                new Func<Collider, bool>(colisor => colisor == destino), default(RaycastHit) };
            Physics.SyncTransforms();
            Assert.That(metodo.Invoke(emissor, args), Is.False);

            obstaculo.isTrigger = true;
            Physics.SyncTransforms();
            Assert.That(metodo.Invoke(emissor, args), Is.True);
            Assert.That(((RaycastHit)args[4]).collider, Is.SameAs(destino));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(alvo);
            UnityEngine.Object.DestroyImmediate(painel);
            UnityEngine.Object.DestroyImmediate(raiz);
        }
    }

    [Test]
    public void ConfirmacaoProtegidaEmAberturasAlternadasDeBlocosESpeaking()
    {
        var raiz = new GameObject("Teste UI RV");
        var blocos = new GameObject("Ordering", typeof(RectTransform));
        var speaking = new GameObject("Speaking", typeof(RectTransform));
        blocos.transform.SetParent(raiz.transform, false);
        speaking.transform.SetParent(raiz.transform, false);
        try
        {
            var manager = raiz.AddComponent<ModoJogoManager>();
            var tipo = typeof(ModoJogoManager);
            var painelAtivo = tipo.GetField("painelExercicioRV", Interno);
            var protege = tipo.GetMethod("EstabilizarCliqueRV", Interno);
            var encerrar = tipo.GetMethod("RetirarExercicioSobreMesaRV", Interno);
            foreach (var painel in new[] { blocos, speaking })
            {
                var confirmar = new GameObject("Confirmar", typeof(RectTransform), typeof(UnityEngine.UI.Button));
                confirmar.transform.SetParent(painel.transform, false);
            }
            for (int ciclo = 0; ciclo < 3; ciclo++)
                foreach (var painel in new[] { blocos, speaking })
                {
                    var retangulo = (RectTransform)painel.transform;
                    var argumento = new object[] { retangulo, painel.transform.GetChild(0) };
                    painelAtivo.SetValue(manager, retangulo);
                    Assert.That(protege.Invoke(manager, argumento), Is.True);
                    encerrar.Invoke(manager, new object[] { retangulo });
                    Assert.That(protege.Invoke(manager, argumento), Is.False);
                }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(raiz);
        }
    }

    private static Quaternion Yaw(float graus)
    {
        float metade = graus * Mathf.Deg2Rad * 0.5f;
        return new Quaternion(0f, Mathf.Sin(metade), 0f, Mathf.Cos(metade));
    }

    private static (Func<Vector3, Quaternion, bool, bool> Atualizar, Func<Vector3> LerPosicao) Criar()
    {
        var assembly = typeof(ModoJogoManager).Assembly;
        var tipo = assembly.GetType("PoseConfortavelRV", true);
        var perfil = Activator.CreateInstance(assembly.GetType("PerfilConfortoRV", true),
            11f, 4f, 0.14f, 0.05f, 5f);
        var seguidor = Activator.CreateInstance(tipo, true);
        var atualizar = tipo.GetMethod("Atualizar", Interno);
        var posicao = tipo.GetProperty("Posicao", Interno);
        return ((p, r, b) => (bool)atualizar.Invoke(seguidor, new[] { (object)p, r, perfil, b, 0.02f }),
            () => (Vector3)posicao.GetValue(seguidor));
    }

    private sealed class Seguidor
    {
        private readonly (Func<Vector3, Quaternion, bool, bool> Atualizar, Func<Vector3> LerPosicao) estado = Criar();
        internal Vector3 Posicao => estado.LerPosicao();
        internal bool Mover(Vector3 posicao, Quaternion rotacao, bool congelar = false) =>
            estado.Atualizar(posicao, rotacao, congelar);
    }

    private static Seguidor NovoSeguidor() => new();
}
