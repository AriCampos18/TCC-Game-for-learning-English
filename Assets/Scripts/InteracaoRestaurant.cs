using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public sealed partial class InteracaoRestaurant : MonoBehaviour
{
    internal enum Etapa { Levantar, Retornar, Comer }
    internal enum EstadoRefeicao { Oculta, Servida, Restante, Embalada }

    [SerializeField] private RestaurantWaiterNPC garcom;
    [SerializeField] private Collider mesa;
    [SerializeField] private Transform[] cadeiras;
    [SerializeField] private string checkpointKey;
    [SerializeField] private Collider prato;
    [SerializeField] private GameObject refeicao;
    [SerializeField] private Transform jogador;
    [SerializeField] private Transform assento;
    [SerializeField, Range(.8f, 2f)] private float alturaOlhosNoAssentoRV = 1.65f;
    internal float TopoDaMesaRV => mesa != null && mesa.enabled ? mesa.bounds.max.y : float.NaN;
    [SerializeField] private Transform posicaoEmPe;
    [SerializeField] private CanvasGroup telaPreta;
    [SerializeField, Min(0f)] private float duracaoFade = 0.35f;
    [SerializeField, Min(0f)] private float duracaoRefeicao = 2.5f;
    [SerializeField] private Behaviour[] suspenderDuranteFade;
    [SerializeField] private Behaviour[] suspenderEnquantoSentado;

    private readonly List<Behaviour> suspensosNoAssento = new List<Behaviour>();

    internal static InteracaoRestaurant Pendente { get; private set; }
    private Etapa etapa;
    private Collider alvo;
    private bool confirmado;
    private bool sentado;
    private Transform cameraDoAssento;
    private Vector3 posicaoCameraAntesDoAssento;
    private int quadroLiberado;
    private int visitaEtapa;
    private Transform inteiro, parcial, fritas, uva, laranja, limao, pratoVisual, caixaViagem;
    private bool avisouCaixaAusente;
    private readonly Dictionary<Transform, Vector3> posicoesLocaisRefeicao = new();
    private readonly List<Collider> alvosRefeicao = new();
    internal DestacarObjeto DestaqueRefeicao { get; private set; }
    internal DestacarObjeto DestaqueMesa { get; private set; }
    private readonly List<DestacarObjeto> destaquesCadeiras = new();
    private readonly List<Collider> colisoresCadeiras = new();
    private static readonly Dictionary<Collider, InteracaoRestaurant> mesasPorCadeira = new();
    private Canvas canvasFadeGerado;
    private CanvasGroup grupoFadeGerado;
    private static InteracaoRestaurant transicao;
    internal static bool EmTransicaoRefeicao => transicao != null;

    private static InteracaoRestaurant mesaDiagnosticada;
    private float proximaAmostra;
    private int amostrasRestantes;
    private int chamadasRegistradas;
    private bool falhaDiagnosticoRegistrada;
    private string etapaDiagnostico;
    private bool executouOlhar;
    private Vector2 entradaOlhar;
    private int visitaDiagnosticada;
    private int quadroOlhar = -1;
    private Vector3 cameraAposOlhar;
    private Quaternion rotacaoAposOlhar;
    private float deslocamentoEntreUpdates;
    private float anguloEntreUpdates;

    internal void DiagnosticarEtapaRefeicao(string acao)
    {
        if (!SessaoCenario.Atual.Permite("Restaurant") || SessaoCenario.Atual.Nivel is not ("A2" or "A1-A2"))
            return;
        if (mesaDiagnosticada != this || visitaDiagnosticada != SessaoCenario.Atual.Versao)
        {
            chamadasRegistradas = 0;
            falhaDiagnosticoRegistrada = false;
            quadroOlhar = -1;
            deslocamentoEntreUpdates = 0f;
            anguloEntreUpdates = 0f;
        }
        mesaDiagnosticada = this;
        visitaDiagnosticada = SessaoCenario.Atual.Versao;
        etapaDiagnostico = acao;
        proximaAmostra = 0f;
        amostrasRestantes = 4;
        RegistrarEstadoRefeicao(acao);
    }

    internal static bool DiagnosticoCameraAtivo => mesaDiagnosticada != null
        && SessaoCenario.Atual.Permite("Restaurant", mesaDiagnosticada.visitaDiagnosticada);

    internal static void DiagnosticarChamadaCamera(string chamada, UnityEngine.Object origem = null)
    {
        var mesa = mesaDiagnosticada;
        if (!DiagnosticoCameraAtivo)
            return;
        try
        {
            if (!mesa.isActiveAndEnabled || mesa.chamadasRegistradas >= 36)
                return;
            mesa.chamadasRegistradas++;
            var chamador = new System.Diagnostics.StackFrame(2).GetMethod();
            string nomeOrigem = origem != null ? origem.name : "ausente";
            mesa.RegistrarEstadoRefeicao($"{chamada}; origem={nomeOrigem}; chamador={chamador?.DeclaringType?.Name}.{chamador?.Name}");
        }
        catch (Exception erro) { mesa.RegistrarFalhaDiagnostico(erro); }
    }

    internal static void DiagnosticarOlhar(FirstPlayerController controle, bool executou, Vector2 entrada,
        float sensibilidade = 0f)
    {
        var mesa = mesaDiagnosticada;
        if (!DiagnosticoCameraAtivo || controle == null)
            return;
        try
        {
            if (controle.transform != mesa.jogador || controle.playerCamera == null
                || (mesa.quadroOlhar == Time.frameCount && !executou))
                return;

            if (!executou && !UnityEngine.XR.XRSettings.isDeviceActive)
                entrada = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * sensibilidade;

            var camera = controle.playerCamera;
            if (mesa.quadroOlhar >= 0 && mesa.quadroOlhar != Time.frameCount)
            {
                mesa.deslocamentoEntreUpdates = Vector3.Distance(camera.position, mesa.cameraAposOlhar);
                mesa.anguloEntreUpdates = Quaternion.Angle(camera.rotation, mesa.rotacaoAposOlhar);
            }
            mesa.quadroOlhar = Time.frameCount;
            mesa.executouOlhar = executou;
            mesa.entradaOlhar = entrada;
            mesa.cameraAposOlhar = camera.position;
            mesa.rotacaoAposOlhar = camera.rotation;
        }
        catch (Exception erro) { mesa.RegistrarFalhaDiagnostico(erro); }
    }

    private void LateUpdate()
    {
        if (mesaDiagnosticada != this || !DiagnosticoCameraAtivo)
            return;
        if (Time.unscaledTime < proximaAmostra)
            return;
        if (amostrasRestantes > 0)
            amostrasRestantes--;
        else if (Pendente != this || etapa != Etapa.Comer)
            return;
        proximaAmostra = Time.unscaledTime + (amostrasRestantes > 0 ? 0.75f : 5f);
        RegistrarEstadoRefeicao($"amostra LateUpdate; fase={etapaDiagnostico}");
    }

    private void RegistrarFalhaDiagnostico(Exception erro)
    {
        if (falhaDiagnosticoRegistrada) return;
        falhaDiagnosticoRegistrada = true;
        try { Debug.LogWarning($"[Restaurant/Eat] amostra descartada: {erro.GetType().Name}: {erro.Message}", this); }
        catch (Exception) { /* Diagnostics must stay isolated even when a log handler fails. */ }
    }

    private void RegistrarEstadoRefeicao(string acao)
    {
        try { ColetarEstadoRefeicao(acao); }
        catch (Exception erro) { RegistrarFalhaDiagnostico(erro); }
    }

    private void ColetarEstadoRefeicao(string acao)
    {
        string Nome(UnityEngine.Object objeto) => objeto != null ? objeto.name : "ausente";
        string Pose(Transform alvo) => alvo == null ? "ausente"
            : $"{alvo.name}:p={alvo.position.ToString("F4")},r={alvo.eulerAngles.ToString("F2")}";
        FirstPlayerController controle = jogador != null ? jogador.GetComponent<FirstPlayerController>() : null;
        Transform camera = controle != null ? controle.playerCamera : null;
        Camera principal = Camera.main;
        Transform cameraRender = principal != null ? principal.transform : null;
        Transform comida = refeicao != null ? refeicao.transform : null;
        string localCamera = camera == null ? "ausente" :
            $"pai={Nome(camera.parent)},local={camera.localPosition.ToString("F4")}/{camera.localEulerAngles.ToString("F2")},"
            + $"assento={(assento == null ? "ausente" : assento.InverseTransformPoint(camera.position).ToString("F4"))}";
        string modelos = comida == null ? "ausente" :
            $"{Pose(comida)},pai={Nome(comida.parent)},ativo={refeicao.activeInHierarchy},"
            + $"escala={comida.localScale.ToString("F4")}/{comida.lossyScale.ToString("F4")},"
            + $"distCamera={(camera == null ? -1f : Vector3.Distance(camera.position, comida.position)):F4}";
        int ativos = 0;
        float distanciaColisor = float.PositiveInfinity;
        foreach (var colisor in alvosRefeicao)
        {
            if (colisor == null || !colisor.enabled || !colisor.gameObject.activeInHierarchy) continue;
            ativos++;
            if (cameraRender != null)
                distanciaColisor = Mathf.Min(distanciaColisor,
                    Vector3.Distance(cameraRender.position, colisor.bounds.ClosestPoint(cameraRender.position)));
        }
        string delta = camera == null || quadroOlhar != Time.frameCount ? "sem Update neste quadro"
            : $"deltaDepoisDoUpdate={Vector3.Distance(camera.position, cameraAposOlhar):F4}m/"
              + $"{Quaternion.Angle(camera.rotation, rotacaoAposOlhar):F3}graus";
        var modo = ModoJogoManager.Instance;
        Debug.Log($"[Restaurant/Eat] nivel={SessaoCenario.Atual.Nivel}; visita={SessaoCenario.Atual.Versao}; quadro={Time.frameCount}; {acao}; "
            + $"jogador={Pose(jogador)}; assento={Pose(assento)}; cameraControlada={Pose(camera)}; Camera.main={Pose(cameraRender)}; {localCamera}; "
            + $"refeicao={modelos}; sentado={sentado}; controllerAtivo={(controle != null ? (bool?)controle.isActiveAndEnabled : null)}; deslocamento={(controle != null ? (bool?)controle.ControleAtivo : null)}; "
            + $"olharSemMover={(controle != null ? (bool?)controle.OlharSemMoverDiagnostico : null)}; uiMode={(modo != null ? (bool?)modo.uiMode : null)}; login={(modo != null ? (bool?)modo.EnquadramentoLoginAtivo : null)}; "
            + $"RV={UnityEngine.XR.XRSettings.isDeviceActive}; cursor={Cursor.lockState}/{Cursor.visible}; foco={Application.isFocused}; "
            + $"dialogo={GameProgress.EstaEmDialogo}; fade={EmTransicaoRefeicao}; suspensaoConfig={BotaoConfiguracoes.DialogoSuspenso}; "
            + $"Eat={Pendente == this && etapa == Etapa.Comer}; confirmado={confirmado}; colisores={ativos}/{alvosRefeicao.Count}; "
            + $"distBoundsColisorAteCameraPrincipal={distanciaColisor:F4}; "
            + $"prato={(prato != null ? prato.enabled.ToString() : "ausente")}; UpdateQuadro={quadroOlhar}; olharExecutado={executouOlhar}; "
            + $"inputOlhar={entradaOlhar.ToString("F4")}; {delta}; "
            + $"deltaEntreUpdates={deslocamentoEntreUpdates:F4}m/{anguloEntreUpdates:F3}graus", this);
    }

    private void RegistrarComponentesCamera()
    {
        try
        {
            var controle = jogador != null ? jogador.GetComponent<FirstPlayerController>() : null;
            var camera = controle != null ? controle.playerCamera : null;
            if (camera == null) return;

            var componentes = new List<string>();
            foreach (var componente in camera.GetComponentsInParent<Behaviour>(true))
                if (componente != null)
                    componentes.Add($"{componente.gameObject.name}/{componente.GetType().Name}={componente.isActiveAndEnabled}");
            Debug.Log($"[Restaurant/Eat] nivel={SessaoCenario.Atual.Nivel}; componentes da camera e dos pais: "
                + string.Join(", ", componentes), this);
        }
        catch (Exception erro) { RegistrarFalhaDiagnostico(erro); }
    }

    private void Awake()
    {
        if (mesa == null) TryGetComponent(out mesa);
        if (mesa == null && TryGetComponent<MeshFilter>(out var filtro) && filtro.sharedMesh != null)
        {
            var colisorMesa = gameObject.AddComponent<MeshCollider>();
            colisorMesa.sharedMesh = filtro.sharedMesh;
            mesa = colisorMesa;
        }
        int camada = LayerMask.NameToLayer("Interativo");
        if (mesa != null && camada >= 0)
            mesa.gameObject.layer = camada;
        if (mesa != null)
        {
            DestaqueMesa = mesa.GetComponentInParent<DestacarObjeto>();
            if (DestaqueMesa != null && DestaqueMesa.GetComponentInChildren<Outline>(true) == null
                && mesa.TryGetComponent<MeshRenderer>(out _))
            {
                mesa.gameObject.AddComponent<Outline>().enabled = false;
                DestaqueMesa.RecarregarContornos();
            }
        }
        if (cadeiras != null)
            foreach (var cadeira in cadeiras)
                PrepararCadeira(cadeira, camada);
        ColorirDestaque(DestaqueMesa);
        foreach (var cadeira in destaquesCadeiras)
            ColorirDestaque(cadeira);
        if (prato != null && prato != mesa)
            prato.enabled = false;
        if (refeicao == null) return;

        inteiro = refeicao.transform.Find("hamburger");
        parcial = refeicao.transform.Find("umamusume_half_eaten_burger");
        fritas = refeicao.transform.Find("french_fries_from_poly_by_google");
        uva = refeicao.transform.Find("glass_of_tea");
        laranja = refeicao.transform.Find("Orange Juice");
        if (laranja == null) laranja = refeicao.transform.Find("Orange juice");
        limao = refeicao.transform.Find("drink");
        pratoVisual = refeicao.transform.Find("plate");
        caixaViagem = refeicao.transform.Find("TakeawayBox");
        foreach (var item in new[] { inteiro, parcial, fritas, uva, laranja, limao, pratoVisual, caixaViagem })
            if (item != null) posicoesLocaisRefeicao[item] = item.localPosition;
        Ativar(caixaViagem, false);
        DestaqueRefeicao = refeicao.GetComponent<DestacarObjeto>();
        if (camada >= 0)
        {
            refeicao.layer = camada;
            foreach (var modelo in refeicao.GetComponentsInChildren<Renderer>(true))
            {
                if (modelo is not MeshRenderer && modelo is not SkinnedMeshRenderer) continue;
                if (caixaViagem != null && (modelo.transform == caixaViagem || modelo.transform.IsChildOf(caixaViagem)))
                    continue;
                var objeto = modelo.gameObject;
                objeto.layer = camada;
                if (!objeto.TryGetComponent<Collider>(out var colisor))
                {
                    var caixa = objeto.AddComponent<BoxCollider>();
                    caixa.center = modelo.localBounds.center;
                    caixa.size = Vector3.Max(modelo.localBounds.size, Vector3.one * 0.001f);
                    colisor = caixa;
                }
                colisor.isTrigger = true;
                colisor.enabled = false;
                alvosRefeicao.Add(colisor);
                if (DestaqueRefeicao != null && !objeto.TryGetComponent<Outline>(out _))
                    objeto.AddComponent<Outline>().enabled = false;
            }
        }
        ColorirDestaque(DestaqueRefeicao);
        refeicao.SetActive(false);
    }

    private static void ColorirDestaque(DestacarObjeto destaque)
    {
        if (destaque == null) return;
        foreach (var contorno in destaque.GetComponentsInChildren<Outline>(true))
            contorno.OutlineColor = Color.yellow;
        destaque.RecarregarContornos();
    }

    private void PrepararCadeira(Transform cadeira, int camada)
    {
        if (cadeira == null) return;
        var modelo = cadeira.GetComponentInChildren<MeshRenderer>();
        if (modelo == null) return;
        var destaque = cadeira.GetComponent<DestacarObjeto>();
        if (destaque == null) destaque = cadeira.gameObject.AddComponent<DestacarObjeto>();
        if (cadeira.GetComponentInChildren<Outline>(true) == null)
            cadeira.gameObject.AddComponent<Outline>().enabled = false;
        destaque.RecarregarContornos();
        destaquesCadeiras.Add(destaque);

        var colisores = cadeira.GetComponentsInChildren<Collider>();
        if (colisores.Length == 0)
        {
            var caixa = modelo.gameObject.AddComponent<BoxCollider>();
            caixa.center = modelo.localBounds.center;
            caixa.size = modelo.localBounds.size;
            caixa.isTrigger = true;
            colisores = new Collider[] { caixa };
        }
        foreach (var colisor in colisores)
        {
            if (camada >= 0) colisor.gameObject.layer = camada;
            mesasPorCadeira[colisor] = this;
            colisoresCadeiras.Add(colisor);
        }
    }

    internal static InteracaoRestaurant MesaDoAlvo(Collider colisor)
    {
        if (colisor == null) return null;
        return mesasPorCadeira.TryGetValue(colisor, out var mesa) ? mesa
            : colisor.GetComponentInParent<InteracaoRestaurant>();
    }

    internal void DestacarConjunto(bool destacar)
    {
        if (DestaqueMesa != null) DestaqueMesa.SetHighlight(destacar);
        foreach (var cadeira in destaquesCadeiras)
            if (cadeira != null) cadeira.SetHighlight(destacar);
    }

    internal void ApresentarRefeicao(EstadoRefeicao estado)
    {
        if (refeicao == null) return;
        if (DestaqueRefeicao != null) DestaqueRefeicao.SetHighlight(false);
        HabilitarColisoresRefeicao(false);
        bool servida = estado == EstadoRefeicao.Servida;
        bool restante = estado == EstadoRefeicao.Restante;
        bool embalada = estado == EstadoRefeicao.Embalada;
        string nivel = SessaoCenario.Atual.Nivel;
        Ativar(inteiro, servida || (restante && parcial == null));
        Ativar(parcial, restante);
        Ativar(fritas, servida && nivel == "A2-B1");
        Ativar(uva, servida && nivel == "A1");
        Ativar(laranja, servida && (nivel == "A1-A2" || nivel == "A2"));
        Ativar(limao, servida && nivel == "B1");
        Ativar(pratoVisual, servida || restante);
        Ativar(caixaViagem, embalada);
        if (embalada && caixaViagem == null && !avisouCaixaAusente)
        {
            avisouCaixaAusente = true;
            Debug.LogWarning("Restaurant: adicione TakeawayBox como filho de RestaurantMeal na refeição vinculada à mesa.", this);
        }
        refeicao.SetActive(servida || restante || (embalada && caixaViagem != null));
        if (refeicao.activeInHierarchy) ApoiarRefeicaoNaMesa(embalada);
        if (mesaDiagnosticada == this && servida)
            DiagnosticarEtapaRefeicao("ApresentarRefeicao.Servida concluido");
    }

    private void ApoiarRefeicaoNaMesa(bool embalada)
    {
        if (mesa == null || !mesa.enabled) return;
        foreach (var item in posicoesLocaisRefeicao)
            if (item.Key != null) item.Key.localPosition = item.Value;
        float tampo = mesa.bounds.max.y;
        if (embalada)
        {
            ApoiarNaSuperficie(caixaViagem, tampo);
            return;
        }

        float deltaPrato = ApoiarNaSuperficie(pratoVisual, tampo);
        if (pratoVisual != null && pratoVisual.gameObject.activeInHierarchy)
        {
            foreach (var burger in new[] { inteiro, parcial })
                if (burger != null && burger.gameObject.activeInHierarchy)
                    burger.position += Vector3.up * deltaPrato;
        }
        else
        {
            ApoiarNaSuperficie(inteiro, tampo);
            ApoiarNaSuperficie(parcial, tampo);
        }
        ApoiarNaSuperficie(fritas, tampo);
        ApoiarNaSuperficie(uva, tampo);
        ApoiarNaSuperficie(laranja, tampo);
        ApoiarNaSuperficie(limao, tampo);
    }

    private static float ApoiarNaSuperficie(Transform item, float topo)
    {
        if (item == null || !item.gameObject.activeInHierarchy) return 0f;
        float baseModelo = float.PositiveInfinity;
        foreach (var renderer in item.GetComponentsInChildren<Renderer>())
            if (renderer is MeshRenderer or SkinnedMeshRenderer && renderer.enabled)
                baseModelo = Mathf.Min(baseModelo, renderer.bounds.min.y);
        if (float.IsInfinity(baseModelo)) return 0f;
        float delta = topo - baseModelo;
        item.position += Vector3.up * delta;
        return delta;
    }

    private static void Ativar(Transform item, bool ativo)
    {
        if (item != null) item.gameObject.SetActive(ativo);
    }

    private void HabilitarColisoresRefeicao(bool habilitar)
    {
        foreach (var colisor in alvosRefeicao)
            if (colisor != null)
                colisor.enabled = habilitar && colisor.gameObject.activeInHierarchy;
    }

    internal bool PertenceAoGarcom(RestaurantWaiterNPC candidato) => garcom == candidato;

    internal string ChaveCheckpoint => !string.IsNullOrEmpty(checkpointKey)
        && System.Text.RegularExpressions.Regex.IsMatch(checkpointKey, @"\A[a-zA-Z0-9_-]{1,64}\z")
        ? checkpointKey : null;

    internal bool Sentado => sentado;

    internal void RetomarPosicao(bool estavaSentado)
    {
        if (estavaSentado)
            Sentar();
        else
        {
            Encerrar();
            MoverJogador(posicaoEmPe);
        }
    }

    internal bool PodeSentar(Collider colisor) => mesa != null && colisor != null
        && (colisor == mesa || colisoresCadeiras.Contains(colisor));
    internal bool PodeMirarConjuntoNaEtapa(Collider colisor) =>
        Pendente == this && etapa != Etapa.Comer && PodeSentar(colisor);
    internal bool AtendimentoDisponivel => garcom != null && garcom.PodeIniciarAtendimento();

    internal void TentarSentar()
    {
        if (garcom != null && garcom.PodeIniciarAtendimento())
            garcom.IniciarAtendimento(this);
    }

    internal void Sentar()
    {
        if (mesa == null || (prato == null && alvosRefeicao.Count == 0) || mesa == prato)
            throw new InvalidOperationException("Configure a mesa e a refeição do Restaurant.");

        MoverJogador(assento, orientar: true);
        var modo = ModoJogoManager.Instance;
        if (modo != null) modo.AjustarRigParaAssentoRV(this, alturaOlhosNoAssentoRV);
        CentralizarVistaDesktopNoAssento();
        sentado = true;
        if (jogador.TryGetComponent<FirstPlayerController>(out var controle))
            controle.DesativarControle();
        Suspender(suspenderEnquantoSentado, suspensosNoAssento);
        DefinirOlharSentado(true);
    }

    internal void DefinirOlharSentado(bool livre)
    {
        if (jogador == null || !jogador.TryGetComponent<FirstPlayerController>(out var controle)) return;
        controle.PermitirOlharSemMover(sentado && livre);
        DiagnosticarChamadaCamera($"DefinirOlharSentado({livre})");
        if (sentado && livre && !UnityEngine.XR.XRSettings.isDeviceActive)
        {
            var modo = ModoJogoManager.Instance;
            if (modo != null) modo.DefinirModoUI(false);
        }
    }

    internal async Task Aguardar(Etapa proxima)
    {
        bool deveEstarSentado = proxima != Etapa.Retornar;
        Collider colisor = proxima == Etapa.Comer ? prato : mesa;
        bool refeicaoComModelos = proxima == Etapa.Comer && alvosRefeicao.Count != 0;
        if (!isActiveAndEnabled || Pendente != null || sentado != deveEstarSentado
            || (!refeicaoComModelos && (colisor == null || (proxima != Etapa.Comer && !colisor.enabled)
                || !colisor.gameObject.activeInHierarchy))
            || (refeicaoComModelos && !alvosRefeicao.Exists(c => c != null && c.gameObject.activeInHierarchy)))
            throw new InvalidOperationException($"Interação do Restaurant indisponível: {proxima}.");

        etapa = proxima;
        alvo = colisor;
        if (refeicaoComModelos)
            HabilitarColisoresRefeicao(true);
        else if (proxima == Etapa.Comer)
            colisor.enabled = true;
        confirmado = false;
        quadroLiberado = Time.frameCount;
        visitaEtapa = SessaoCenario.Atual.Versao;
        Pendente = this;
        if (proxima == Etapa.Comer && mesaDiagnosticada == this)
        {
            DiagnosticarEtapaRefeicao("Eat aguardando input");
            RegistrarComponentesCamera();
        }
        try
        {
            while (!confirmado)
            {
                await ProximoFrame();
                if (!refeicaoComModelos && (alvo == null || !alvo.enabled || !alvo.gameObject.activeInHierarchy))
                    throw new InvalidOperationException($"Collider indisponível durante a etapa {etapa}.");
            }
        }
        finally
        {
#if UNITY_EDITOR
            if (proxima == Etapa.Comer) EncerrarDiagnosticoRenderEat();
#endif
            if (proxima == Etapa.Comer && mesaDiagnosticada == this)
            {
                RegistrarEstadoRefeicao("Eat encerrado");
                mesaDiagnosticada = null;
            }
            if (Pendente == this)
                Pendente = null;
            alvo = null;
            if (refeicaoComModelos) HabilitarColisoresRefeicao(false);
            if (proxima == Etapa.Comer && colisor != null)
                colisor.enabled = false;
        }

        if (proxima == Etapa.Levantar)
        {
            RestaurarVistaDesktopDoAssento();
            MoverJogador(posicaoEmPe);
            sentado = false;
            DefinirOlharSentado(false);
            Restaurar(suspensosNoAssento);
        }
        else if (proxima == Etapa.Retornar)
        {
            Sentar();
        }
    }

    internal bool AlvoDaRefeicao(Collider colisor) => Pendente == this && etapa == Etapa.Comer
        && !confirmado && colisor != null && (colisor == alvo || alvosRefeicao.Contains(colisor));

    internal bool MirarRefeicao(Ray raio, float alcance, LayerMask mascara, out RaycastHit acerto)
    {
        acerto = default;
        bool encontrou = false;
        if (Pendente != this || etapa != Etapa.Comer || confirmado) return false;
        foreach (var colisor in alvosRefeicao)
            if (colisor != null && colisor.enabled && colisor.gameObject.activeInHierarchy
                && (mascara.value & (1 << colisor.gameObject.layer)) != 0
                && colisor.Raycast(raio, out var hit, alcance))
            {
                acerto = hit;
                alcance = hit.distance;
                encontrou = true;
            }
        return encontrou;
    }

    internal void TentarConfirmar(Collider colisor)
    {
        if (SessaoCenario.Atual.Permite("Restaurant", visitaEtapa) && Pendente == this && !confirmado
            && (colisor == alvo || AlvoDaRefeicao(colisor) || PodeMirarConjuntoNaEtapa(colisor))
            && Time.frameCount > quadroLiberado)
            confirmado = true;
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        EncerrarDiagnosticoRenderEat();
#endif
        if (mesaDiagnosticada == this)
            mesaDiagnosticada = null;
        RestaurarVistaDesktopDoAssento();
    }

    private void CentralizarVistaDesktopNoAssento()
    {
        if (UnityEngine.XR.XRSettings.isDeviceActive || cameraDoAssento != null
            || !jogador.TryGetComponent<FirstPlayerController>(out var controle)
            || controle.playerCamera == null || controle.playerCamera.parent != jogador)
            return;

        cameraDoAssento = controle.playerCamera;
        posicaoCameraAntesDoAssento = cameraDoAssento.localPosition;
        // Keep the authored seat elevation and the desktop eye height. Center the eyes
        // over the anchor so yaw cannot sweep the camera forward into the table.
        cameraDoAssento.localPosition = Vector3.up * posicaoCameraAntesDoAssento.y;
        DiagnosticarChamadaCamera("CentralizarVistaDesktopNoAssento");
    }

    private void RestaurarVistaDesktopDoAssento()
    {
        var modo = ModoJogoManager.Instance;
        if (modo != null) modo.RestaurarRigDoAssentoRV();
        if (cameraDoAssento != null && cameraDoAssento.parent == jogador &&
            !UnityEngine.XR.XRSettings.isDeviceActive)
            cameraDoAssento.localPosition = posicaoCameraAntesDoAssento;
        cameraDoAssento = null;
        DiagnosticarChamadaCamera("RestaurarVistaDesktopDoAssento");
    }

    internal void Encerrar()
    {
#if UNITY_EDITOR
        EncerrarDiagnosticoRenderEat();
#endif
        RestaurarVistaDesktopDoAssento();
        sentado = false;
        DefinirOlharSentado(false);
        ApresentarRefeicao(EstadoRefeicao.Oculta);
        Restaurar(suspensosNoAssento);
    }

    private CanvasGroup PrepararTelaPreta()
    {
        bool vr = UnityEngine.XR.XRSettings.isDeviceActive;
        if (!vr && telaPreta != null) return telaPreta;

        if (grupoFadeGerado == null)
        {
            var tela = new GameObject("Fade da refeição", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup),
                typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.GraphicRaycaster));
            tela.transform.SetParent(transform, false);
            canvasFadeGerado = tela.GetComponent<Canvas>();
            grupoFadeGerado = tela.GetComponent<CanvasGroup>();
            grupoFadeGerado.alpha = 0f;
            grupoFadeGerado.blocksRaycasts = false;
            tela.GetComponent<UnityEngine.UI.Image>().color = Color.black;
        }
        canvasFadeGerado.sortingLayerName = "ConfiguracoesFrente";
        canvasFadeGerado.sortingOrder = short.MaxValue;
        if (vr)
        {
            var modo = ModoJogoManager.Instance;
            var camera = modo != null ? modo.CameraDaInterfaceRV : null;
            if (camera == null)
                throw new InvalidOperationException("A câmera rastreada do Restaurant está indisponível.");
            canvasFadeGerado.renderMode = RenderMode.WorldSpace;
            canvasFadeGerado.worldCamera = camera;
            var area = (RectTransform)canvasFadeGerado.transform;
            area.SetParent(camera.transform, false);
            float distancia = camera.nearClipPlane + 0.02f;
            area.SetLocalPositionAndRotation(Vector3.forward * distancia, Quaternion.identity);
            area.localScale = Vector3.one * 0.001f;
            area.sizeDelta = TamanhoDoFadeStereo(camera, distancia) / area.localScale.x;
        }
        else
        {
            canvasFadeGerado.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasFadeGerado.transform.SetParent(null, false);
        }
        return grupoFadeGerado;
    }

    private static Vector2 TamanhoDoFadeStereo(Camera camera, float distancia)
    {
        var vista = camera.transform;
        var plano = new Plane(vista.forward, vista.TransformPoint(Vector3.forward * distancia));
        var metade = Vector2.one * Mathf.Max(0.5f, distancia * 2f);
        void Medir(Camera.MonoOrStereoscopicEye olho)
        {
            for (int x = 0; x <= 1; x++)
                for (int y = 0; y <= 1; y++)
                {
                    var raio = camera.ViewportPointToRay(new Vector3(x, y), olho);
                    if (!plano.Raycast(raio, out float alcance)) continue;
                    var canto = vista.InverseTransformPoint(raio.GetPoint(alcance));
                    metade = Vector2.Max(metade, new Vector2(Mathf.Abs(canto.x), Mathf.Abs(canto.y)));
                }
        }
        if (camera.stereoEnabled)
        {
            Medir(Camera.MonoOrStereoscopicEye.Left);
            Medir(Camera.MonoOrStereoscopicEye.Right);
        }
        else
            Medir(Camera.MonoOrStereoscopicEye.Mono);
        return metade * 2.2f;
    }

    private void OnDestroy()
    {
        foreach (var colisor in colisoresCadeiras)
            mesasPorCadeira.Remove(colisor);
        if (transicao == this) transicao = null;
        if (canvasFadeGerado != null) Destroy(canvasFadeGerado.gameObject);
    }

    private void Suspender(Behaviour[] componentes, List<Behaviour> suspensos)
    {
        if (componentes == null)
            return;

        foreach (Behaviour item in componentes)
        {
            if (item == null || !item.enabled || item == this || item == telaPreta)
                continue;

            suspensos.Add(item);
            item.enabled = false;
        }
    }

    private static void Restaurar(List<Behaviour> suspensos)
    {
        foreach (Behaviour item in suspensos)
            if (item != null)
                item.enabled = true;

        suspensos.Clear();
    }

    private void MoverJogador(Transform destino, bool orientar = false)
    {
        DiagnosticarChamadaCamera($"MoverJogador orientar={orientar}", destino);
        if (jogador == null || destino == null)
            throw new InvalidOperationException("Configure o jogador, o assento e a posição em pé no Restaurant.");

        CharacterController controlador = jogador.GetComponent<CharacterController>();
        bool habilitado = controlador != null && controlador.enabled;
        if (habilitado)
            controlador.enabled = false;
        try
        {
            jogador.position = destino.position;
            if (orientar)
            {
                jogador.rotation = Quaternion.Euler(0f, destino.eulerAngles.y, 0f);
                if (!UnityEngine.XR.XRSettings.isDeviceActive &&
                    jogador.TryGetComponent<FirstPlayerController>(out var controle) && controle.playerCamera != null)
                {
                    controle.playerCamera.localRotation = Quaternion.identity;
                    controle.SincronizarRotacaoInterna();
                }
            }
        }
        finally
        {
            if (habilitado)
                controlador.enabled = true;
        }
    }

    internal async Task SimularRefeicao(EstadoRefeicao estadoFinal, Action confirmarConsumo)
    {
        if (EmTransicaoRefeicao)
            throw new InvalidOperationException("Já existe uma refeição em transição.");
        var tela = PrepararTelaPreta();
        if (tela == null || !tela.gameObject.activeInHierarchy)
            throw new InvalidOperationException("A tela preta do Restaurant precisa estar ativa.");

        int visita = SessaoCenario.Atual.Versao;
        float alphaAnterior = tela.alpha;
        bool bloqueava = tela.blocksRaycasts;
        var suspensos = new List<Behaviour>();
        transicao = this;
        try
        {
            tela.blocksRaycasts = true;
            if (!UnityEngine.XR.XRSettings.isDeviceActive)
                Suspender(suspenderDuranteFade, suspensos);

            await Fade(tela, 0f, 1f, visita);
            await ProximoFrame(visita);
            ApresentarRefeicao(estadoFinal);
            float fim = Time.unscaledTime + duracaoRefeicao;
            while (Time.unscaledTime < fim)
                await ProximoFrame(visita);
            confirmarConsumo();
            await Fade(tela, 1f, 0f, visita);
        }
        finally
        {
            if (transicao == this) transicao = null;
            if (tela != null)
            {
                tela.alpha = alphaAnterior;
                tela.blocksRaycasts = bloqueava;
            }
            Restaurar(suspensos);
        }
    }

    private async Task Fade(CanvasGroup tela, float inicio, float fim, int visita)
    {
        float comecou = Time.unscaledTime;
        while (Time.unscaledTime - comecou < duracaoFade)
        {
            float t = (Time.unscaledTime - comecou) / duracaoFade;
            tela.alpha = Mathf.SmoothStep(inicio, fim, t);
            await ProximoFrame(visita);
            if (tela == null || !tela.gameObject.activeInHierarchy)
                throw new OperationCanceledException();
        }

        tela.alpha = fim;
    }

    private async Task ProximoFrame(int? versao = null)
    {
        int visita = versao ?? SessaoCenario.Atual.Versao;
        int quadro = Time.frameCount;
        do
        {
            await Task.Yield();
            if (!SessaoCenario.Atual.Permite("Restaurant", visita) || this == null || !isActiveAndEnabled || MissionManager.Instance?.UsaCatalogoRestaurant != true)
                throw new OperationCanceledException();
        }
        while (Time.frameCount == quadro);
    }
}
