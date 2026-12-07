// using UnityEngine;

// public class ModoJogoManager : MonoBehaviour
// {
//     public static ModoJogoManager Instance;
//     public bool uiMode;

//     void Awake()
//     {
//         if (Instance == null)
//         {
//             Instance = this;
//             uiMode = false;
//             DontDestroyOnLoad(gameObject);
//         }
//         else
//         {
//             Destroy(gameObject);
//         }
//     }

//     void Update()
//     {
//         if (Input.GetKeyDown(KeyCode.LeftAlt))
//         {
//             uiMode = !uiMode;

//             Cursor.lockState = uiMode ? CursorLockMode.None : CursorLockMode.Locked;
//             Cursor.visible = uiMode;
//         }
//     }
// }

using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.Input;
using Oculus.Interaction.Surfaces;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

[DefaultExecutionOrder(-101)]
public class ModoJogoManager : MonoBehaviour
{
    public static ModoJogoManager Instance;

    [Header("Estado da interface")]
    public bool uiMode;

    [Header("Apresentação desktop")]
    [SerializeField] private Camera cameraCompartilhada;
    [SerializeField, Min(0.5f)] private float distanciaAutenticacaoRV = 1.3f;
    [Header("Conforto visual em RV")]
    [SerializeField] private PerfilConfortoRV confortoModais = new(11f, 4f, 0.14f, 0.05f, 5f);
    [SerializeField] private PerfilConfortoRV confortoTeclado = new(15f, 6f, 0.20f, 0.07f, 4f);
    [SerializeField, Min(0.5f)] private float distanciaCanvasRV = 1.5f;
    [SerializeField, Min(0.0001f)] private float escalaCanvasRV = 0.002f;
    [SerializeField, Range(0f, 20f)] private float inclinacaoMaximaCanvasRV = 12f;
    [SerializeField] private Vector2 dimensoesHudRV = new(1500f, 940f);
    [SerializeField, Range(0.5f, 1f)] private float escalaHudRV = 0.78f;
    [SerializeField] private bool usarVinhetaLocomocaoRV;
    [SerializeField, Range(0.05f, .24f)] private float margemHorizontalHudRV = .14f;
    [SerializeField, Range(.45f, .8f)] private float limiteDireitoDadosHudRV = .54f;
    [SerializeField, Range(0.05f, .4f)] private float margemVerticalHudRV = .30f;
    [SerializeField, Range(0f, 1f)] private float compensacaoVerticalRigRV = .60f;
    private bool assentoRigRV;
    private InteracaoRestaurant assentoRestaurantRV;
    private RectTransform exercicioSentadoRV;
    private RectTransform painelExercicioRV;
    private readonly HashSet<RectTransform> exerciciosFechadosRV = new();
    private float alturaBaseExercicioRV;
    private readonly Vector3[] cantosExercicioRV = new Vector3[4];
    private const float FolgaAcimaDaMesaRV = .05f;
    private Vector3 origemRigAntesDoAssentoRV;
    [SerializeField, Min(10)] private int limiarArrasteRV = 32;
    [SerializeField] private bool diagnosticarApresentacaoRV = true;
    internal PerfilConfortoRV ConfortoTeclado => confortoTeclado;
    [SerializeField] private Transform jogador;
    [SerializeField] private Canvas[] canvasesInterface;

    [Header("Autenticação")]
    [SerializeField] private Transform loginCameraAnchor;

    private bool enquadramentoLogin, poseLoginAplicada, poseLoginVR;
    private Transform paiAntesDoLogin;
    private Vector3 posicaoAntesDoLogin;
    private Quaternion rotacaoAntesDoLogin;
    internal bool EnquadramentoLoginAtivo => enquadramentoLogin;

    private Transform paiCameraVR;
    private Vector3 posicaoCameraVR, escalaCameraVR;
    private Quaternion rotacaoCameraVR;
    private ApresentacaoCanvas[] apresentacoes;
    private bool apresentacaoDesktop;
    private RectTransform loginAjustado;
    private Vector2 posicaoLoginVR;
    private readonly System.Collections.Generic.List<Canvas> interfacesSimulador = new();
    private ModalSelecaoCenario selecaoCenario;
    private ModalConfiguracoes configuracoes;
    private BotaoConfiguracoes aberturaConfiguracoes;
    private ModalFinalManager hud;
    private FirstPlayerController controleJogador;
    private LocomotionMediator mediadorXR;
    private ContinuousMoveProvider movimentoXR;
    private Transform rigMeta;
    private Vector3 posicaoOriginalRig;
    private Quaternion rotacaoOriginalRig, rotacaoOriginalOffset;
    private Transform offsetCamera;
    private ApresentacaoCanvas[] apresentacoesRV;
    private ApresentacaoCanvas gameplayRV;
    private RectTransform quadroHudRV;
    private CanvasGroup visibilidadeIconeRV;
    private float alphaIconeAntesRV;
    private bool raioIconeAntesRV;
    private readonly Dictionary<Renderer, bool> renderizadoresVinheta = new();
    private readonly Dictionary<OVRVignette, bool> vinhetasMeta = new();
    private string ultimoEstadoHudRV;
    private readonly Vector3[] cantosDiagnosticoHudRV = new Vector3[4];
    private bool diagnosticoHudPendente;
    private bool? ultimaAutenticacaoAudioRV;
    private int ultimaVisitaVozRV = -1;
    private bool? ultimoEstadoVinhetaRV;
    private readonly Dictionary<RectTransform, float> profundidadesAutenticacaoRV = new();
    private ElementoHudRV[] elementosHudRV;
    private PointableCanvasModule moduloMeta;
    private InputSystemUIInputModule moduloDesktop;
    private bool? eventosConfiguradosRV;
    private int versaoHudAtivadaRV = -1;
    private int limiarArrasteOriginal;
    private EventSystem sistemaComLimiarRV;
    private bool navegacaoOriginal;
    private string ultimoMarcoOrigemRV;
    private float proximoLogOrigemRV;
    private readonly Dictionary<Canvas, PonteiroCanvasRaiz> ponteirosRaiz = new();
    private readonly Dictionary<int, PonteiroCanvasRaiz> raizesPorPonteiroRV = new();

    private sealed class PonteiroCanvasRaiz : IPointableCanvas
    {
        public Canvas Canvas { get; }
        public event System.Action<PointerEvent> WhenPointerEventRaised;
        public PonteiroCanvasRaiz(Canvas canvas) => Canvas = canvas;
        public void ProcessPointerEvent(PointerEvent evento) => WhenPointerEventRaised?.Invoke(evento);
    }
    private RayInteractor raioDireito, raioEsquerdo;
    private OVRCameraRig cameraRigMeta;
    internal Transform OrigemControleEsquerdoRV => cameraRigMeta != null ? cameraRigMeta.leftControllerAnchor : null;
    internal Transform OrigemDoJogador => jogador;
    [SerializeField, Range(0f, 1f)] private float margemInferiorLegendaRV = 0.26f;
    internal float MargemInferiorLegendaRV => margemInferiorLegendaRV;
    [SerializeField, Min(0.6f)] private float deslocamentoNpcExercicioRV = 1.2f;
    internal float DeslocamentoNpcExercicioRV => deslocamentoNpcExercicioRV;
#if UNITY_EDITOR
    private bool? ultimoBloqueioRV;
#endif
    [SerializeField, Min(0.01f)] private float proximidadeEstavelTecladoRV = 0.09f;
    [SerializeField, Min(0.001f)] private float folgaSolturaTecladoRV = 0.0035f;
    private ControllerSelector seletorDireito;
    private ControllerButtonUsage botoesDireito;
    private int quadroInteracaoUi = -1;
    private readonly Dictionary<int, (Transform alvo, int quadro)> alvosUiRV = new();
    private readonly Dictionary<int, Pose> cliqueBotaoRV = new();
    private readonly Dictionary<int, (int quadro, bool saiu, Pose pose)> solturasUiRV = new();
    private LineRenderer feixeDireitoRV, feixeEsquerdoRV;
    private LineRenderer pontoDireitoRV, pontoEsquerdoRV;
    private Material materialRaioUIRV;
    private int quadroImpactoAmbienteRV = -1;
    private bool impactoAmbienteDireitoRV;
    private Ray raioAmbienteRV;
    private Vector3 impactoAmbienteRV;
    private float estabilizarSelecaoAteRV;
    private UnityEngine.UI.Outline contornoCardRV;
    private readonly Dictionary<Graphic, UnityEngine.UI.Outline> contornosCardsRV = new();
    internal bool DiagnosticoUiRV => diagnosticarApresentacaoRV && ModoVR;
    private Button cardApontadoRV;
    private float proximaAmostraLocomocaoRV;
    private bool estavaAndandoRV;
    private const string NomeRaioCanvas = "ISDK_RayCanvasInteraction";
    private VRVirtualKeyboard tecladoVR;
    internal Camera CameraDaInterfaceRV => cameraCompartilhada;
    private RectTransform painelTecladoRV;
    private PokeInteractable toqueTecladoRV;
    private bool filtroToqueTecladoRV;
    private MaoTecladoRV[] maosTecladoRV;
    private int? pressionandoTecladoRV;
    private readonly Dictionary<int, int> selecoesCamposRV = new();
    private bool yPressionadoRV;
    private float proximoDiagnosticoMaosRV;
    private string ultimoDiagnosticoMaosRV;

    private sealed class FiltroTecladoRV : IGameObjectFilter
    {
        private readonly System.Func<GameObject, bool> aceita;
        internal FiltroTecladoRV(System.Func<GameObject, bool> aceita) => this.aceita = aceita;
        public bool Filter(GameObject objeto) => aceita(objeto);
    }

    private sealed class MaoTecladoRV
    {
        internal OVRHand Mao;
        internal OVRSkeleton Esqueleto;
        internal OVRInput.Hand Lado;
        internal PokeInteractor Interator;

        internal bool Rastreada => Mao != null && Mao.isActiveAndEnabled && Mao.IsTracked && Mao.IsDataValid
            && Esqueleto != null && Esqueleto.IsDataValid;

        internal Transform PontaDoIndicador()
        {
            if (Esqueleto == null || Esqueleto.Bones == null) return null;
            var tipo = Esqueleto.GetSkeletonType();
            var indicador = tipo == OVRSkeleton.SkeletonType.XRHandLeft || tipo == OVRSkeleton.SkeletonType.XRHandRight
                ? OVRSkeleton.BoneId.XRHand_IndexTip : OVRSkeleton.BoneId.Hand_IndexTip;
            foreach (var osso in Esqueleto.Bones)
                if (osso != null && osso.Id == indicador)
                    return osso.Transform;
            return null;
        }
    }
    internal void ManterFocoDoTecladoRV(TMPro.TMP_InputField campo)
    {
        if (ModoVR && tecladoVR != null) tecladoVR.ManterFocoAoAlternarSenha(campo);
    }

    internal GameObject TecladoPara(Transform painel) => tecladoVR != null ? tecladoVR.PainelPara(painel) : null;
    private bool apresentacaoXRAtiva;
    private readonly List<(PointableCanvas ponto, RectTransform painel, Canvas canvas, BoundsClipper limites,
        RenderMode modo, Camera camera)> raiosModais = new();
    private readonly List<GameObject> raiosCriados = new();

    private static readonly string[] PaineisComRaioVR =
    {
        "AuthenticationUI/ModalLogin", "AuthenticationUI/ModalRegister", "VirtualKeyboard",
        "ModalEsqueciSenha", "ModalCodigoEmail", "ModalNovaSenha", "ModalConfiguracoes",
        "ModalGerenciarExercicios", "ModalFormFalaNPC", "ModalSelecionarTipoEx", "ModalSelecionarExFala",
        "FormWriting", "FormularioSpeaking", "FormularioAlternativas", "FormularioCriarFrase",
        "FormularioCompletarFrase", "FormularioAssociacao", "ModalErroAviso",
        "AuthenticationUI/VirtualKeyboard", "ModalBoasVindas", "ModalNivelamento", "ModalRespostaNivelamento",
        "ModalExercíciosPanel", "ModalAvisoErroLoginRegister", "Configuracoes", "ModalEscolhaCenario", "ModalInstrucoes",
        "ModalAvisoCamposVazio", "ModalAvisoRevisao", "ModalErroSpeaking", "ModalFinal"
    };

    private static readonly string[] PaineisAutenticacaoRV =
    {
        "AuthenticationUI/ModalLogin", "AuthenticationUI/ModalRegister",
        "ModalEsqueciSenha", "ModalCodigoEmail", "ModalNovaSenha", "ModalAvisoErroLoginRegister"
    };

    private sealed class ElementoHudRV
    {
        private readonly RectTransform elemento;
        private readonly Transform pai;
        private readonly int indice;
        private readonly Vector3 posicao;
        private readonly Vector2 ancoraMin, ancoraMax, pivo, tamanho;

        internal ElementoHudRV(RectTransform elemento)
        {
            this.elemento = elemento;
            pai = elemento.parent;
            indice = elemento.GetSiblingIndex();
            posicao = elemento.anchoredPosition3D;
            ancoraMin = elemento.anchorMin;
            ancoraMax = elemento.anchorMax;
            pivo = elemento.pivot;
            tamanho = elemento.sizeDelta;
        }

        internal void Montar(RectTransform quadro, Vector2 ancora, Vector2 margem)
        {
            var dimensoes = elemento.rect.size;
            elemento.SetParent(quadro, false);
            elemento.anchorMin = elemento.anchorMax = elemento.pivot = ancora;
            elemento.sizeDelta = dimensoes;
            elemento.anchoredPosition3D = new Vector3(margem.x, margem.y, 0f);
        }

        internal void PosicionarHorizontalmente(RectTransform quadro, float x)
        {
            if (elemento == null || elemento.parent != quadro) return;
            var posicaoAtual = elemento.anchoredPosition3D;
            posicaoAtual.x = x - quadro.rect.xMax;
            elemento.anchoredPosition3D = posicaoAtual;
        }

        internal void Restaurar()
        {
            if (elemento == null || pai == null) return;
            elemento.SetParent(pai, false);
            elemento.SetSiblingIndex(indice);
            elemento.anchorMin = ancoraMin;
            elemento.anchorMax = ancoraMax;
            elemento.pivot = pivo;
            elemento.sizeDelta = tamanho;
            elemento.anchoredPosition3D = posicao;
        }
    }

    private sealed class ApresentacaoCanvas
    {
        private readonly Canvas canvas;
        private readonly Transform pai;
        private readonly int indice;
        private readonly UnityEngine.UI.CanvasScaler scaler;
        private readonly UnityEngine.UI.CanvasScaler.ScaleMode escalaUi;
        private readonly UnityEngine.UI.CanvasScaler.ScreenMatchMode correspondencia;
        private readonly Vector2 resolucao;
        private readonly RectTransform rect;
        private readonly RenderMode modo;
        private readonly Camera camera;
        private readonly float distancia;
        private readonly Vector3 posicao, escala;
        private readonly Quaternion rotacao;
        private readonly Vector2 ancoraMin, ancoraMax, tamanho, pivo;
        private readonly Vector2 resolucaoDesktop;
        private readonly ModalSelecaoCenario selecao;
        private readonly RectTransform instrucoes;
        private readonly Vector2 posicaoInstrucoesVR;
        private readonly List<PainelRecuperacaoDesktop> paineisRecuperacao = new();

        internal ApresentacaoCanvas(Canvas canvas)
        {
            this.canvas = canvas;
            rect = (RectTransform)canvas.transform;
            pai = rect.parent;
            indice = rect.GetSiblingIndex();
            scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (scaler != null)
            {
                escalaUi = scaler.uiScaleMode;
                correspondencia = scaler.screenMatchMode;
                resolucao = scaler.referenceResolution;
            }
            modo = canvas.renderMode;
            camera = canvas.worldCamera;
            distancia = canvas.planeDistance;
            posicao = rect.anchoredPosition3D;
            escala = rect.localScale;
            rotacao = rect.localRotation;
            ancoraMin = rect.anchorMin;
            ancoraMax = rect.anchorMax;
            tamanho = rect.sizeDelta;
            pivo = rect.pivot;
            bool canvasDaInterfaceInicial = canvas.GetComponentInChildren<AuthenticationUIController>(true) != null;
            resolucaoDesktop = canvasDaInterfaceInicial ? new Vector2(1280, 720) : new Vector2(1760, 1000);
            selecao = canvas.GetComponentInChildren<ModalSelecaoCenario>(true);
            instrucoes = canvas.GetComponentInChildren<ModalInstrucoes>(true)?.transform as RectTransform;
            if (instrucoes != null) posicaoInstrucoesVR = instrucoes.anchoredPosition;
            if (canvasDaInterfaceInicial)
            {
                AdicionarPainelRecuperacao("ModalEsqueciSenha", 416f);
                AdicionarPainelRecuperacao("ModalCodigoEmail", 448f);
                AdicionarPainelRecuperacao("ModalNovaSenha", 460f);
            }
        }

        private void AdicionarPainelRecuperacao(string nome, float altura)
        {
            if (rect.Find(nome) is RectTransform painel)
                paineisRecuperacao.Add(new PainelRecuperacaoDesktop(painel, altura));
        }

        private readonly PoseConfortavelRV seguimento = new();

        internal void DefinirVR(Camera cameraVR, float distancia, float escala, float inclinacao)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cameraVR;
            rect.SetParent(null, false);
            rect.localScale = Vector3.one * escala;
            seguimento.Reiniciar();
            AtualizarPoseVR(cameraVR, default, false, 0f, distancia, inclinacao);
        }

        internal void AtualizarPoseVR(Camera cameraVR, PerfilConfortoRV perfil, bool congelar, float delta,
            float distancia, float inclinacao)
        {
            if (rect == null || cameraVR == null) return;
            var vista = cameraVR.transform;
            float pitch = Mathf.Clamp(-Mathf.Asin(vista.forward.y) * Mathf.Rad2Deg, -inclinacao, inclinacao);
            var orientacao = PoseConfortavelRV.Horizontal(vista.rotation) * Quaternion.Euler(pitch, 0f, 0f);
            if (!seguimento.Atualizar(vista.position, orientacao, perfil, congelar, delta))
                return;
            rect.SetPositionAndRotation(seguimento.Posicao + seguimento.Rotacao * (Vector3.forward * distancia),
                seguimento.Rotacao);
        }

        internal void DefinirDesktop()
        {
            // An Overlay canvas must be a root; the original parent is restored in XR.
            if (pai != null) rect.SetParent(null, false);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (scaler != null)
            {
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = resolucaoDesktop;
                scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            }
            if (selecao != null) selecao.DefinirLayoutDesktop(true);
            if (instrucoes != null) instrucoes.anchoredPosition = Vector2.zero;
            foreach (var painel in paineisRecuperacao) painel.Aplicar();
        }

        internal void Restaurar()
        {
            if (canvas == null) return;
            rect.SetParent(pai, false);
            rect.SetSiblingIndex(indice);
            canvas.renderMode = modo;
            canvas.worldCamera = camera;
            if (scaler != null)
            {
                scaler.uiScaleMode = escalaUi;
                scaler.referenceResolution = resolucao;
                scaler.screenMatchMode = correspondencia;
            }
            canvas.planeDistance = distancia;
            rect.anchorMin = ancoraMin;
            rect.anchorMax = ancoraMax;
            rect.sizeDelta = tamanho;
            rect.pivot = pivo;
            rect.anchoredPosition3D = posicao;
            rect.localRotation = rotacao;
            rect.localScale = escala;
            if (selecao != null) selecao.DefinirLayoutDesktop(false);
            if (instrucoes != null) instrucoes.anchoredPosition = posicaoInstrucoesVR;
            foreach (var painel in paineisRecuperacao) painel.Restaurar();
        }
    }

    private sealed class PainelRecuperacaoDesktop
    {
        private const float Largura = 520f;
        private readonly RectTransform painel;
        private readonly Vector2 ancoraMin, ancoraMax, tamanho, posicao;
        private readonly float altura;
        private readonly float deslocamentoConteudo;
        private readonly List<(RectTransform rect, Vector2 posicao)> filhos = new();

        internal PainelRecuperacaoDesktop(RectTransform painel, float altura)
        {
            this.painel = painel;
            this.altura = altura;
            ancoraMin = painel.anchorMin;
            ancoraMax = painel.anchorMax;
            tamanho = painel.sizeDelta;
            posicao = painel.anchoredPosition;
            deslocamentoConteudo = (Largura - painel.rect.width) * 0.5f;
            foreach (Transform filho in painel)
                if (filho is RectTransform rect && rect.anchorMin.x == 0f && rect.anchorMax.x == 0f)
                    filhos.Add((rect, rect.anchoredPosition));
        }

        internal void Aplicar()
        {
            painel.anchorMin = painel.anchorMax = Vector2.one * 0.5f;
            painel.sizeDelta = new Vector2(Largura, altura);
            painel.anchoredPosition = Vector2.zero;
            foreach (var filho in filhos)
                filho.rect.anchoredPosition = filho.posicao + Vector2.right * deslocamentoConteudo;
        }

        internal void Restaurar()
        {
            painel.anchorMin = ancoraMin;
            painel.anchorMax = ancoraMax;
            painel.sizeDelta = tamanho;
            painel.anchoredPosition = posicao;
            foreach (var filho in filhos)
                filho.rect.anchoredPosition = filho.posicao;
        }
    }

    private void AtualizarApresentacao()
    {
        bool desktop = !ModoVR;
        if (desktop == apresentacaoDesktop || cameraCompartilhada == null || jogador == null)
            return;

        var cameraTransform = cameraCompartilhada.transform;
        if (desktop)
        {
            AtualizarInterfaceXR(false);
            cameraTransform.SetParent(jogador, false);
            cameraTransform.SetLocalPositionAndRotation(posicaoCameraVR, Quaternion.identity);
            var estados = new System.Collections.Generic.List<ApresentacaoCanvas>();
            if (canvasesInterface != null)
                foreach (var canvas in canvasesInterface)
                {
                    if (canvas == null) continue;
                    var estado = new ApresentacaoCanvas(canvas);
                    estados.Add(estado);
                    estado.DefinirDesktop();
                }
            apresentacoes = estados.ToArray();
            loginAjustado = VinculosModaisTcc.Painel(cameraCompartilhada.gameObject, "ModalLogin")?.transform as RectTransform;
            var cadastro = VinculosModaisTcc.Painel(cameraCompartilhada.gameObject, "ModalRegister")?.transform as RectTransform;
            if (loginAjustado != null && cadastro != null && cadastro.parent == loginAjustado.parent
                && cadastro.anchorMin == loginAjustado.anchorMin && cadastro.anchorMax == loginAjustado.anchorMax
                && cadastro.pivot == loginAjustado.pivot)
            {
                posicaoLoginVR = loginAjustado.anchoredPosition;
                loginAjustado.anchoredPosition = Vector2.zero;
            }
            else
                loginAjustado = null;

            OcultarInterfaceSimulador();
        }
        else
        {
            cameraTransform.SetParent(paiCameraVR, false);
            cameraTransform.SetLocalPositionAndRotation(posicaoCameraVR, rotacaoCameraVR);
            cameraTransform.localScale = escalaCameraVR;
            foreach (var estado in apresentacoes)
                estado.Restaurar();
            apresentacoes = null;
            if (loginAjustado != null) loginAjustado.anchoredPosition = posicaoLoginVR;
            loginAjustado = null;
            foreach (var canvas in interfacesSimulador)
                if (canvas != null) canvas.enabled = true;
            interfacesSimulador.Clear();
        }

        apresentacaoDesktop = desktop;
        if (desktop)
            jogador.GetComponent<FirstPlayerController>()?.SincronizarRotacaoInterna();
    }

    private System.Collections.IEnumerator Start()
    {
        // The simulator can instantiate its UI on the first frame.
        yield return null;
        if (apresentacaoDesktop) OcultarInterfaceSimulador();
        else if (ModoVR)
        {
#if UNITY_EDITOR
            var subsistemas = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subsistemas);
            foreach (var xr in subsistemas)
                if (xr.running)
                    Debug.Log($"[RV/Origem] modo={xr.GetTrackingOriginMode()} alturaRastreada=" +
                        $"{(jogador != null ? jogador.InverseTransformPoint(cameraCompartilhada.transform.position).y : 0f):F3} m", this);
#endif
            ConfigurarEventoUi(true);
            PrepararSuperficiesXR();
            AtualizarSuperficiesXR(true);
        }
    }

    private void OcultarInterfaceSimulador()
    {
        foreach (var nome in new[] { "XR Device Simulator", "XR Device Simulator UI", "XR Device Simulator UI(Clone)" })
        {
            var objeto = VinculosModaisTcc.Painel(cameraCompartilhada.gameObject, nome);
            if (objeto == null) continue;
            foreach (var canvas in objeto.GetComponentsInChildren<Canvas>(true))
            {
                if (!canvas.enabled) continue;
                if (!interfacesSimulador.Contains(canvas)) interfacesSimulador.Add(canvas);
                canvas.enabled = false;
            }
        }
    }

    // Detecta se um dispositivo XR está ativo (ex.: Meta Quest via Quest Link).
    public bool ModoVR => XRSettings.isDeviceActive;
    internal bool PodeAlternarXR =>
        Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor;
    internal bool AlternandoXR { get; private set; }
    internal string EstadoDoXR { get; private set; }

    internal async void AlternarXR()
    {
        if (!PodeAlternarXR || AlternandoXR) return;
        var xr = UnityEngine.XR.Management.XRGeneralSettings.Instance?.Manager;
        if (xr == null)
        {
            EstadoDoXR = "OpenXR indisponível. Modo desktop.";
            return;
        }

        AlternandoXR = true;
        EstadoDoXR = null;
        bool entrando = !ModoVR;
        try
        {
            if (!entrando)
            {
                EncerrarXR(xr);
                return;
            }

            // XR Management can initialize loaders only after graphics initialization.
            await Awaitable.NextFrameAsync();
            if (this == null) return;
            // A disconnected headset can leave the loader initialized.
            if (xr.isInitializationComplete) EncerrarXR(xr);
            if (!xr.isInitializationComplete) xr.InitializeLoaderSync();
            if (xr.activeLoader == null)
                throw new System.InvalidOperationException("OpenXR não encontrou um headset disponível.");
            xr.StartSubsystems();
            double limite = Time.realtimeSinceStartupAsDouble + 8;
            bool HeadsetDisponivel() => ModoVR && InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid;
            while (this != null && !HeadsetDisponivel() && Time.realtimeSinceStartupAsDouble < limite)
                await Awaitable.NextFrameAsync();
            if (this == null || !HeadsetDisponivel())
            {
                EncerrarXR(xr);
                EstadoDoXR = "Headset indisponível. Modo desktop.";
                Debug.LogWarning(EstadoDoXR);
            }
        }
        catch (System.Exception erro)
        {
            Debug.LogWarning($"XR: {erro.Message}", this);
            EstadoDoXR = "Não foi possível alternar o XR.";
            if (entrando)
            {
                try { EncerrarXR(xr); }
                catch (System.Exception falha) { Debug.LogWarning($"XR: {falha.Message}", this); }
                EstadoDoXR = "Headset indisponível. Modo desktop.";
            }
        }
        finally { AlternandoXR = false; }
    }

    private static void EncerrarXR(UnityEngine.XR.Management.XRManagerSettings xr)
    {
        if (!xr.isInitializationComplete) return;
        // XR Management stops the subsystems before deinitializing the loader.
        xr.DeinitializeLoader();
    }

    private void OnApplicationQuit()
    {
        if (Instance != this || !PodeAlternarXR) return;
        var xr = UnityEngine.XR.Management.XRGeneralSettings.Instance?.Manager;
        if (xr == null) return;
        try { EncerrarXR(xr); }
        catch (System.Exception erro) { Debug.LogWarning($"XR: {erro.Message}", this); }
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            hud = FindAnyObjectByType<ModalFinalManager>(FindObjectsInactive.Include);
            uiMode = false;
            if (canvasesInterface != null)
                foreach (var canvas in canvasesInterface)
                {
                    if (canvas == null) continue;
                    if (selecaoCenario == null)
                        selecaoCenario = canvas.GetComponentInChildren<ModalSelecaoCenario>(true);
                    if (configuracoes == null)
                        configuracoes = canvas.GetComponentInChildren<ModalConfiguracoes>(true);
                    if (aberturaConfiguracoes == null)
                        aberturaConfiguracoes = canvas.GetComponentInChildren<BotaoConfiguracoes>(true);
                    if (tecladoVR == null)
                        tecladoVR = canvas.GetComponentInChildren<VRVirtualKeyboard>(true);
                }
            if (jogador != null)
            {
                controleJogador = jogador.GetComponent<FirstPlayerController>();
                mediadorXR = jogador.GetComponent<LocomotionMediator>();
                movimentoXR = jogador.GetComponent<ContinuousMoveProvider>();
                rigMeta = jogador.Find("[BuildingBlock] Camera Rig");
                if (rigMeta != null)
                {
                    cameraRigMeta = rigMeta.GetComponent<OVRCameraRig>();
                    posicaoOriginalRig = rigMeta.localPosition;
                    rotacaoOriginalRig = rigMeta.localRotation;
                }
            }
            if (cameraCompartilhada != null)
            {
                var cameraTransform = cameraCompartilhada.transform;
                paiCameraVR = cameraTransform.parent;
                posicaoCameraVR = cameraTransform.localPosition;
                rotacaoCameraVR = cameraTransform.localRotation;
                escalaCameraVR = cameraTransform.localScale;
                offsetCamera = paiCameraVR != null && paiCameraVR.name == "CameraOffSet" ? paiCameraVR : null;
                if (offsetCamera != null) rotacaoOriginalOffset = offsetCamera.localRotation;
            }
            DesabilitarUiDosInteratoresXri();
            ConfigurarEventoUi(ModoVR);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += AoCarregarCena;
            Application.onBeforeRender += AtualizarPoseHudRV;
            AudioSettings.OnAudioConfigurationChanged += AoAlterarAudio;
            AtualizarApresentacao();
            AtualizarInterfaceXR(ModoVR);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= AoCarregarCena;
        Application.onBeforeRender -= AtualizarPoseHudRV;
        RestaurarEntradaDoEventSystem();
        if (materialRaioUIRV != null) Destroy(materialRaioUIRV);
        AudioSettings.OnAudioConfigurationChanged -= AoAlterarAudio;
        RestaurarVinhetasRV();
        RestaurarDistanciasAutenticacaoRV();
        RestaurarHudRV();
        RestaurarGameplayRV();
        if (apresentacoesRV != null)
            foreach (var estado in apresentacoesRV) estado.Restaurar();
        LimparPonteirosRaiz();
        Instance = null;
    }

    private void Update()
    {
        if (PodeAlternarXR && Input.GetKeyDown(KeyCode.F8))
            AlternarXR();
        // No PC, mantém o atalho original para liberar/travar o cursor.
        // No VR, a interação com a interface é feita pelo Ray Interactor
        // dos controles, então não usamos o cursor do mouse.
        bool vr = ModoVR;
        if (vr)
        {
            LimparEntradaDosExerciciosFechadosRV();
            AtualizarRastreamentoMaosRV();
        }
        if (poseLoginAplicada && poseLoginVR != vr)
            RestaurarPoseAntesDoLogin();
        AtualizarApresentacao();
        AtualizarInterfaceXR(vr);
        AtualizarPoseLogin(vr);
        ConfigurarEventoUi(vr);
        AtualizarBotaoDireito(vr);
        if (vr && tecladoVR != null) tecladoVR.ObservarSelecao(cameraCompartilhada);
        bool entradaAberta = selecaoCenario != null && selecaoCenario.EntradaAberta;
        bool autenticacaoAberta = AuthenticationUIController.Instance?.EstaAberta == true;
        bool entradaRV = selecaoCenario != null && selecaoCenario.EntradaBloqueiaLocomocaoRV;
        bool controleAtivo = controleJogador == null || controleJogador.ControleAtivo;
        bool bloqueioAtividade = InteracaoRestaurant.EmTransicaoRefeicao || BotaoConfiguracoes.DialogoSuspenso;
        bool permitirLocomocao = vr && PodeLocomoverRV(entradaRV, autenticacaoAberta, bloqueioAtividade, controleAtivo);
#if UNITY_EDITOR
        if (vr && ultimoBloqueioRV != permitirLocomocao)
        {
            ultimoBloqueioRV = permitirLocomocao;
            Debug.Log($"[RV/Locomoção] liberada={permitirLocomocao} seleçãoOuIntrodução={entradaRV} " +
                $"autenticação={autenticacaoAberta} atividadeBloqueia={bloqueioAtividade} controle={controleAtivo} " +
                $"emJogo={SessaoCenario.Atual.EmJogo} timeScale={Time.timeScale}", this);
        }
        if (!vr) ultimoBloqueioRV = null;
#endif
        if (mediadorXR != null) mediadorXR.enabled = vr;
        if (movimentoXR != null) movimentoXR.enabled = permitirLocomocao;
        var checkpoint = CheckpointJogo.Instance;
        bool sessaoTemConfiguracoes = checkpoint != null;

        sessaoTemConfiguracoes |= CheckpointDinamicoEditor.Ativo != null;
        if (vr)
        {
            if (quadroHudRV == null) MontarHudRV();
            var visita = SessaoCenario.Atual;
            if (!autenticacaoAberta && !entradaAberta && visita.EmJogo && !visita.Bloqueada && CheckpointJogo.PodeAvancar)
            {
                if (hud != null && versaoHudAtivadaRV != visita.Versao)
                {
                    hud.ExibirHudDaVisitaAtiva();
                    versaoHudAtivadaRV = visita.Versao;
                }
            }
            else versaoHudAtivadaRV = -1;
            DiagnosticarOrigemRV(autenticacaoAberta, entradaAberta);
        }
        bool hudDisponivel = hud != null
            && hud.modalBarraProgressao != null && hud.modalBarraProgressao.activeInHierarchy
            && hud.modalMissoes != null && hud.modalMissoes.activeInHierarchy;
        aberturaConfiguracoes?.AtualizarVisibilidade(!autenticacaoAberta
            && AuthenticationUIController.Instance?.Session?.IsAuthenticated == true
            && sessaoTemConfiguracoes && CheckpointJogo.PodeAvancar
            && (SelecaoDeCenarioAberta || (!entradaAberta && hudDisponivel)));
        OrdenarEngrenagemNaSelecaoRV();
        if (vr)
        {
            ObservarEstadoHudRV(autenticacaoAberta, entradaAberta, hudDisponivel, sessaoTemConfiguracoes);
            AtualizarVinhetasRV();
        }
        AtualizarAtalhoConfiguracoesRV(vr);
        AtualizarSuperficiesXR(vr);
        if (configuracoes != null)
            configuracoes.AplicarPreferenciaTurn(vr ? ModalConfiguracoes.ModoGiroAtual : "snap", permitirLocomocao);
        if (!ModoVR && !entradaAberta && !autenticacaoAberta && !BotaoConfiguracoes.DialogoSuspenso
            && !InteracaoRestaurant.EmTransicaoRefeicao
            && Input.GetKeyDown(KeyCode.LeftAlt))
        {
            AlternarModoUI();
        }
    }

    internal static bool PodeLocomoverRV(bool entrada, bool autenticacao, bool atividadeBloqueia, bool controleAtivo) =>
        controleAtivo && !entrada && !autenticacao && !atividadeBloqueia;

    internal bool SelecaoDeCenarioAberta => selecaoCenario != null && selecaoCenario.SelecaoAberta;

    private void OrdenarEngrenagemNaSelecaoRV()
    {
        if (quadroHudRV == null) return;
        if (!SelecaoDeCenarioAberta)
        {
            if (quadroHudRV.GetSiblingIndex() != 0) quadroHudRV.SetAsFirstSibling();
            return;
        }
        var selecao = selecaoCenario.modalSelecaoCenario.transform;
        if (quadroHudRV.parent == selecao.parent && quadroHudRV.GetSiblingIndex() < selecao.GetSiblingIndex())
            quadroHudRV.SetSiblingIndex(selecao.GetSiblingIndex());
    }

    internal bool PodeUsarEngrenagemPeloRaioDaSelecao(Transform painel, Transform alvo)
    {
        var botao = aberturaConfiguracoes != null ? aberturaConfiguracoes.botaoConfiguracoes : null;
        return SelecaoDeCenarioAberta && painel == selecaoCenario.modalSelecaoCenario.transform
            && botao != null && botao.isActiveAndEnabled && botao.IsInteractable()
            && (alvo == botao.transform || alvo.IsChildOf(botao.transform));
    }

    private void AtualizarAtalhoConfiguracoesRV(bool vr)
    {
        if (!vr)
        {
            yPressionadoRV = false;
            return;
        }
        var controle = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        bool pressionado = controle.TryGetFeatureValue(CommonUsages.secondaryButton, out bool valor) && valor;
        bool acionado = pressionado && !yPressionadoRV;
        yPressionadoRV = pressionado;
        if (!acionado) return;
        if (diagnosticarApresentacaoRV)
        {
            var botao = aberturaConfiguracoes != null ? aberturaConfiguracoes.botaoConfiguracoes : null;
            Debug.Log($"[RV/HUD] Y esquerdo quadro={Time.frameCount} engrenagemDisponivel=" +
                $"{botao != null && botao.isActiveAndEnabled && botao.IsInteractable()}", this);
        }
        if (aberturaConfiguracoes != null) aberturaConfiguracoes.AlternarPeloControleRV();
    }

    internal bool TecladoEmUsoRV(RectTransform painel)
    {
        if (pressionandoTecladoRV.HasValue) return true;
        if (maosTecladoRV == null) return false;

        var area = painel.rect;
        foreach (var mao in maosTecladoRV)
        {
            var ponta = mao.Rastreada ? mao.PontaDoIndicador() : null;
            if (ponta == null) continue;
            var local = painel.InverseTransformPoint(ponta.position);
            var maisProximo = painel.TransformPoint(new Vector3(
                Mathf.Clamp(local.x, area.xMin, area.xMax), Mathf.Clamp(local.y, area.yMin, area.yMax), 0f));
            if ((ponta.position - maisProximo).sqrMagnitude <= proximidadeEstavelTecladoRV * proximidadeEstavelTecladoRV)
                return true;
        }
        return false;
    }

    internal void AjustarRigParaAssentoRV(InteracaoRestaurant assento, float alturaOlhosSobreAncora)
    {
        if (!ModoVR || rigMeta == null || jogador == null || cameraCompartilhada == null) return;
        if (!assentoRigRV) origemRigAntesDoAssentoRV = rigMeta.localPosition;
        else rigMeta.localPosition = origemRigAntesDoAssentoRV;
        float alturaAtual = jogador.InverseTransformPoint(cameraCompartilhada.transform.position).y;
        rigMeta.localPosition += Vector3.up * (alturaOlhosSobreAncora - alturaAtual);
        assentoRigRV = true;
        assentoRestaurantRV = assento;
        if (diagnosticarApresentacaoRV)
            Debug.Log($"[RV/Origem] assento yAncora={jogador.position.y:F3} alturaAntes={alturaAtual:F3} " +
                $"alturaAlvo={alturaOlhosSobreAncora:F3} yOlhos={cameraCompartilhada.transform.position.y:F3} " +
                $"yMesa={assento.TopoDaMesaRV:F3}", this);
    }

    internal void RestaurarRigDoAssentoRV()
    {
        if (!assentoRigRV) return;
        assentoRigRV = false;
        assentoRestaurantRV = null;
        if (rigMeta != null && ModoVR) rigMeta.localPosition = origemRigAntesDoAssentoRV;
    }

    internal void ApresentarExercicioSobreMesaRV(RectTransform painel)
    {
        if (!ModoVR || painel == null) return;
        painelExercicioRV = painel;
        if (diagnosticarApresentacaoRV)
            Debug.Log($"[RV/UI] Abrindo {painel.name}, quadro={Time.frameCount}, ponteiros={raizesPorPonteiroRV.Count}", this);
        if (!assentoRigRV || assentoRestaurantRV == null) return;
        exercicioSentadoRV = painel;
        alturaBaseExercicioRV = painel.anchoredPosition3D.y;
        ManterExercicioSobreMesaRV();
    }

    internal void RetirarExercicioSobreMesaRV(RectTransform painel)
    {
        if (exercicioSentadoRV == painel) exercicioSentadoRV = null;
        if (painelExercicioRV == painel) painelExercicioRV = null;
        if (ModoVR && painel != null) exerciciosFechadosRV.Add(painel);
    }

    private void LimparEntradaDosExerciciosFechadosRV()
    {
        if (exerciciosFechadosRV.Count == 0) return;
        // Close can run inside Meta's pointerClick. Finish the previous dispatch first.
        var sistema = EventSystem.current;
        foreach (var painel in exerciciosFechadosRV)
        {
            if (painel == null) continue;
            CancelarPonteirosDoPainel(painel);
            if (sistema != null && sistema.currentSelectedGameObject != null
                && sistema.currentSelectedGameObject.transform.IsChildOf(painel))
                sistema.SetSelectedGameObject(null);
            if (diagnosticarApresentacaoRV)
                Debug.Log($"[RV/UI] Encerrada entrada de {painel.name}, quadro={Time.frameCount}, ponteiros={raizesPorPonteiroRV.Count}", this);
        }
        exerciciosFechadosRV.Clear();
    }

    private void ManterExercicioSobreMesaRV()
    {
        if (!assentoRigRV || assentoRestaurantRV == null || exercicioSentadoRV == null) return;
        float topoDaMesa = assentoRestaurantRV.TopoDaMesaRV;
        if (float.IsNaN(topoDaMesa)) return;
        var painel = exercicioSentadoRV;
        painel.GetWorldCorners(cantosExercicioRV);
        float menorY = float.PositiveInfinity;
        foreach (var canto in cantosExercicioRV) menorY = Mathf.Min(menorY, canto.y);

        Vector3 posicao = painel.anchoredPosition3D;
        float alturaPorUnidade = painel.parent.TransformVector(Vector3.up).y;
        if (alturaPorUnidade <= .00001f) return;
        float baseMundial = menorY - (posicao.y - alturaBaseExercicioRV) * alturaPorUnidade;
        float alvoY = alturaBaseExercicioRV + Mathf.Max(0f, topoDaMesa + FolgaAcimaDaMesaRV - baseMundial) / alturaPorUnidade;
        if (Mathf.Abs(posicao.y - alvoY) > .01f)
        {
            posicao.y = alvoY;
            painel.anchoredPosition3D = posicao;
        }
    }

    private void CentralizarExercicioNaVisaoRV()
    {
        var painel = painelExercicioRV;
        if (painel == null || !painel.gameObject.activeInHierarchy || cameraCompartilhada == null) return;

        var vista = cameraCompartilhada.transform;
        float distancia = distanciaCanvasRV - 60f * escalaCanvasRV;
        Vector3 centro = vista.position + vista.forward * distancia;
        if (exercicioSentadoRV == painel)
            centro += vista.up * Mathf.Max(0f, Vector3.Dot(painel.position - centro, vista.up));
        painel.position = centro;
    }

    internal void DefinirEnquadramentoLogin(bool ativo)
    {
        enquadramentoLogin = ativo;
        if (ativo)
            AtualizarPoseLogin(ModoVR);
        else
            RestaurarPoseAntesDoLogin();
    }

    internal void PrepararDestinoDoCheckpoint()
    {
        // Em RV, o enquadramento é dono da origem do jogador até o transporte.
        // No desktop, a câmera permanece na âncora enquanto o Player muda de posição.
        if (ModoVR || (poseLoginAplicada && poseLoginVR))
            DefinirEnquadramentoLogin(false);
    }

    private void AtualizarPoseLogin(bool vr)
    {
        if (!enquadramentoLogin || loginCameraAnchor == null || cameraCompartilhada == null
            || jogador == null || vr != apresentacaoXRAtiva || vr == apresentacaoDesktop
            || poseLoginAplicada)
            return;

        if (vr)
        {
            var headset = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!headset.isValid
                || (headset.TryGetFeatureValue(CommonUsages.isTracked, out bool rastreado) && !rastreado))
                return;
        }

        var cameraTransform = cameraCompartilhada.transform;
        var objeto = vr ? jogador : cameraTransform;
        posicaoAntesDoLogin = vr ? objeto.position : objeto.localPosition;
        rotacaoAntesDoLogin = vr ? objeto.rotation : objeto.localRotation;
        poseLoginAplicada = true;
        poseLoginVR = vr;
        InteracaoRestaurant.DiagnosticarChamadaCamera("Aplicar pose de login");

        if (!vr)
        {
            paiAntesDoLogin = cameraTransform.parent;
            cameraTransform.SetParent(loginCameraAnchor, true);
            cameraTransform.SetPositionAndRotation(loginCameraAnchor.position, loginCameraAnchor.rotation);
            return;
        }

        // Aplica somente o rumo à origem do jogador. A pose local do headset é dada pelo rastreamento.
        var rumo = Quaternion.Euler(0f, loginCameraAnchor.eulerAngles.y, 0f);
        var deslocamento = rumo * (Quaternion.Inverse(jogador.rotation) * (cameraTransform.position - jogador.position));
        PosicionarOrigemJogador(loginCameraAnchor.position - deslocamento, rumo);
    }

    private void RestaurarPoseAntesDoLogin()
    {
        if (!poseLoginAplicada)
            return;

        poseLoginAplicada = false;
        InteracaoRestaurant.DiagnosticarChamadaCamera("Restaurar pose anterior ao login");
        if (poseLoginVR && jogador != null)
            PosicionarOrigemJogador(posicaoAntesDoLogin, rotacaoAntesDoLogin);
        else if (!poseLoginVR && cameraCompartilhada != null)
        {
            var cameraTransform = cameraCompartilhada.transform;
            cameraTransform.SetParent(paiAntesDoLogin, true);
            cameraTransform.SetLocalPositionAndRotation(posicaoAntesDoLogin, rotacaoAntesDoLogin);
            cameraTransform.localScale = escalaCameraVR;
            if (controleJogador != null) controleJogador.SincronizarRotacaoInterna();
        }
    }

    private void PosicionarOrigemJogador(Vector3 posicao, Quaternion rotacao)
    {
        var controlador = jogador.GetComponent<CharacterController>();
        bool reativar = controlador != null && controlador.enabled;
        if (reativar) controlador.enabled = false;
        jogador.SetPositionAndRotation(posicao, rotacao);
        if (reativar) controlador.enabled = true;
    }

    private void LateUpdate()
    {
        ConcluirSaidasUiRV();
        if (ModoVR)
        {
            // Meta borrows the root's worldCamera to project pointer events.
            // The presentation camera is known, even on frames with a cancelled or empty raycast.
            foreach (var raiz in ponteirosRaiz.Keys)
                if (raiz != null && raiz.worldCamera != cameraCompartilhada)
                    raiz.worldCamera = cameraCompartilhada;
            if (SelecaoDeCenarioAberta && (RaioDireitoNaInterface() || RaioNaInterface(raioEsquerdo)
                || cliqueBotaoRV.Count != 0))
                estabilizarSelecaoAteRV = Time.unscaledTime + .25f;
            bool pressionando = SelecaoDeCenarioAberta && Time.unscaledTime <= estabilizarSelecaoAteRV
                || pressionandoTecladoRV.HasValue
                || (raioDireito != null && raioDireito.SelectedInteractable != null)
                || (raioEsquerdo != null && raioEsquerdo.SelectedInteractable != null);
            var confortoGameplay = confortoModais;
            confortoGameplay.anguloDeInicio = Mathf.Min(confortoGameplay.anguloDeInicio, 4f);
            confortoGameplay.anguloDeParada = Mathf.Min(confortoGameplay.anguloDeParada, 1.5f);
            if (apresentacoesRV != null)
                foreach (var painel in apresentacoesRV)
                    painel.AtualizarPoseVR(cameraCompartilhada,
                        BotaoConfiguracoes.DialogoSuspenso ? confortoGameplay : confortoModais,
                        pressionando, Time.unscaledDeltaTime, distanciaCanvasRV, inclinacaoMaximaCanvasRV);
            gameplayRV?.AtualizarPoseVR(cameraCompartilhada, confortoGameplay, pressionando, Time.unscaledDeltaTime, distanciaCanvasRV, inclinacaoMaximaCanvasRV);
            ManterExercicioSobreMesaRV();
            if (!pressionando) CentralizarExercicioNaVisaoRV();
            AtualizarPoseHudRV();
            if (diagnosticoHudPendente) RegistrarDiagnosticoHudRV();
            if (hud != null && hud.crosshair != null && hud.crosshair.activeSelf) hud.crosshair.SetActive(false);
            if (tecladoVR != null) tecladoVR.AplicarCursorDoRaio();
            AtualizarVisualDaInterfaceRV(raioDireito, true, ref feixeDireitoRV, ref pontoDireitoRV);
            AtualizarVisualDaInterfaceRV(raioEsquerdo, false, ref feixeEsquerdoRV, ref pontoEsquerdoRV);
            AtualizarDestaqueCardRV();
        }
    }

    private void AtualizarInterfaceXR(bool vr)
    {
        if (vr == apresentacaoXRAtiva || cameraCompartilhada == null)
            return;

        apresentacaoXRAtiva = vr;
        InteracaoRestaurant.DiagnosticarChamadaCamera($"AtualizarInterfaceXR({vr})");
        if (selecaoCenario != null) selecaoCenario.DefinirLayoutRV(vr);
        assentoRigRV = false;
        assentoRestaurantRV = null;
        exercicioSentadoRV = null;
        if (rigMeta != null)
            rigMeta.SetLocalPositionAndRotation(vr ? Vector3.up * compensacaoVerticalRigRV : posicaoOriginalRig,
                vr ? Quaternion.identity : rotacaoOriginalRig);
        if (offsetCamera != null)
            offsetCamera.localRotation = vr ? Quaternion.identity : rotacaoOriginalOffset;
        if (!vr)
            cameraCompartilhada.transform.localPosition = posicaoCameraVR;
        else
        {
            // This manager can initialize before OVRCameraRig has assigned its anchors.
            var olho = cameraRigMeta != null ? cameraRigMeta.centerEyeAnchor : null;
            if (olho == null && offsetCamera != null && offsetCamera.parent != null
                && offsetCamera.parent.name == "CenterEyeAnchor")
                olho = offsetCamera.parent;
            var camera = cameraCompartilhada.transform;
            // MainCamera is an untracked render child. CenterEyeAnchor owns headset tracking.
            if (olho != null && camera != olho && camera.IsChildOf(olho))
                camera.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        if (vr)
        {
#if UNITY_EDITOR
            var subsistemas = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subsistemas);
            foreach (var xr in subsistemas)
                if (xr.running)
                    Debug.Log($"[RV/Origem] modo={xr.GetTrackingOriginMode()} alturaRastreada=" +
                        $"{(jogador != null ? jogador.InverseTransformPoint(cameraCompartilhada.transform.position).y : 0f):F3} m", this);
#endif
            ConfigurarEventoUi(true);
            PrepararSuperficiesXR();
            foreach (var item in raiosModais)
                if (item.ponto != null && item.canvas != null)
                {
                    item.canvas.renderMode = RenderMode.WorldSpace;
                    item.canvas.worldCamera = cameraCompartilhada;
                }
            var estados = new List<ApresentacaoCanvas>();
            if (canvasesInterface != null)
                foreach (var raiz in canvasesInterface)
                {
                    if (raiz == null) continue;
                    if (raiz.GetComponentInChildren<AuthenticationUIController>(true) != null)
                    {
                        var estado = new ApresentacaoCanvas(raiz);
                        estados.Add(estado);
                        estado.DefinirVR(cameraCompartilhada, distanciaCanvasRV, escalaCanvasRV, inclinacaoMaximaCanvasRV);
                        foreach (string caminho in PaineisAutenticacaoRV)
                            if (raiz.transform.Find(caminho) is RectTransform painel)
                                AproximarPainelAutenticacaoRV(painel);
                    }
                    else
                    {
                        gameplayRV = new ApresentacaoCanvas(raiz);
                        gameplayRV.DefinirVR(cameraCompartilhada, distanciaCanvasRV, escalaCanvasRV, inclinacaoMaximaCanvasRV);
                    }
                }
            apresentacoesRV = estados.ToArray();
            MontarHudRV();
            AtualizarVinhetasRV();
            AoAlterarAudio(false);
        }
        else
        {
            AtualizarMaosTecladoRV(false);
            RestaurarVinhetasRV();
            if (contornoCardRV != null) contornoCardRV.enabled = false;
            cardApontadoRV = null;
            OcultarLinhaRV(feixeDireitoRV, pontoDireitoRV);
            OcultarLinhaRV(feixeEsquerdoRV, pontoEsquerdoRV);
            ultimoEstadoHudRV = null;
            ultimaAutenticacaoAudioRV = null;
            ultimaVisitaVozRV = -1;
            ultimoEstadoVinhetaRV = null;
            RestaurarDistanciasAutenticacaoRV();
            RestaurarHudRV();
            RestaurarGameplayRV();
            if (apresentacoesRV != null)
                foreach (var estado in apresentacoesRV) estado.Restaurar();
            apresentacoesRV = null;
            foreach (var item in raiosModais)
                if (item.ponto != null && item.canvas != null)
                {
                    item.canvas.renderMode = item.modo;
                    item.canvas.worldCamera = item.camera;
                }
            LimparPonteirosRaiz();
            foreach (var raio in raiosCriados)
                if (raio != null) raio.SetActive(false);
            if (seletorDireito != null) seletorDireito.ControllerButtonUsage = botoesDireito;
            if (tecladoVR != null) tecladoVR.HideKeyboard();
            if (BotaoConfiguracoes.DialogoSuspenso)
                DefinirModoUI(true);
        }
    }

    internal void AproximarPainelAutenticacaoRV(RectTransform painel)
    {
        if (!ModoVR || cameraCompartilhada == null || painel == null || painel.parent == null
            || profundidadesAutenticacaoRV.ContainsKey(painel))
            return;

        var canvas = painel.GetComponentInParent<Canvas>(true);
        if (canvas == null || canvas.rootCanvas == null) return;
        var raiz = canvas.rootCanvas;
        profundidadesAutenticacaoRV.Add(painel, painel.localPosition.z);
        var frente = raiz.transform.forward;
        float profundidade = Vector3.Dot(painel.position - cameraCompartilhada.transform.position, frente);
        painel.position += frente * (distanciaAutenticacaoRV - profundidade);
    }

    internal RectTransform PainelAutenticacaoDoCampoRV(Transform campo)
    {
        if (!ModoVR || campo == null) return null;
        for (var atual = campo; atual != null; atual = atual.parent)
            if (atual is RectTransform painel && profundidadesAutenticacaoRV.ContainsKey(painel))
                return painel;
        return null;
    }

    internal void RestaurarPainelAutenticacaoRV(RectTransform painel)
    {
        if (painel != null && profundidadesAutenticacaoRV.Remove(painel, out float profundidade))
            RestaurarProfundidade(painel, profundidade);
    }

    private static void RestaurarProfundidade(RectTransform painel, float profundidade)
    {
        if (painel == null) return;
        var local = painel.localPosition;
        local.z = profundidade;
        painel.localPosition = local;
    }

    private void RestaurarDistanciasAutenticacaoRV()
    {
        foreach (var item in profundidadesAutenticacaoRV)
            RestaurarProfundidade(item.Key, item.Value);
        profundidadesAutenticacaoRV.Clear();
    }

    private void MontarHudRV()
    {
        if (quadroHudRV != null || hud == null || hud.modalBarraProgressao == null || hud.modalMissoes == null
            || aberturaConfiguracoes == null || aberturaConfiguracoes.botaoConfiguracoes == null
            || hud.modalBarraProgressao.transform is not RectTransform barra
            || hud.modalMissoes.transform is not RectTransform missoes
            || aberturaConfiguracoes.botaoConfiguracoes.transform is not RectTransform icone)
            return;

        // O Canvas de interface usa a MainCamera, que já herda a pose do CenterEyeAnchor.
        // O ícone continua no mesmo Canvas raiz que o PointableCanvas Meta usa.
        var canvas = barra.GetComponentInParent<Canvas>(true);
        if (canvas == null || canvas.rootCanvas == null
            || canvas.rootCanvas.transform is not RectTransform raiz
            || barra.parent is not RectTransform)
            return;

        elementosHudRV = new[] { new ElementoHudRV(barra), new ElementoHudRV(missoes), new ElementoHudRV(icone) };
        var objeto = new GameObject("HUD RV", typeof(RectTransform));
        quadroHudRV = (RectTransform)objeto.transform;
        quadroHudRV.SetParent(raiz, false);
        quadroHudRV.SetAsFirstSibling();
        quadroHudRV.anchorMin = quadroHudRV.anchorMax = Vector2.one * 0.5f;
        quadroHudRV.sizeDelta = dimensoesHudRV;
        // Aproveita a distância de 1,5 m da interface e reduz o tamanho angular do HUD.
        quadroHudRV.localScale = Vector3.one * escalaHudRV;
        AtualizarPoseHudRV();
        elementosHudRV[0].Montar(quadroHudRV, Vector2.one, new Vector2(-24f, -24f));
        elementosHudRV[1].Montar(quadroHudRV, Vector2.one, new Vector2(-24f, -40f - barra.rect.height));
        elementosHudRV[2].Montar(quadroHudRV, Vector2.up, new Vector2(44f, -24f));
        if (!icone.TryGetComponent<CanvasGroup>(out visibilidadeIconeRV))
            visibilidadeIconeRV = icone.gameObject.AddComponent<CanvasGroup>();
        alphaIconeAntesRV = visibilidadeIconeRV.alpha;
        raioIconeAntesRV = visibilidadeIconeRV.blocksRaycasts;
        visibilidadeIconeRV.alpha = 0f;
        visibilidadeIconeRV.blocksRaycasts = false;
    }

    private void AtualizarPoseHudRV()
    {
        if (quadroHudRV == null || cameraCompartilhada == null || !ModoVR) return;
        var vista = cameraCompartilhada.transform;
        // Keep the Meta root and the modal sorting, but use the tracked pose for the HUD itself.
        float profundidade = Mathf.Max(distanciaCanvasRV + 10f * escalaCanvasRV, cameraCompartilhada.nearClipPlane + 0.1f);
        quadroHudRV.SetPositionAndRotation(vista.position + vista.forward * profundidade, vista.rotation);
        var cantoInferior = cameraCompartilhada.ViewportToWorldPoint(
            new Vector3(margemHorizontalHudRV, margemVerticalHudRV, profundidade));
        var cantoSuperior = cameraCompartilhada.ViewportToWorldPoint(
            new Vector3(1f - margemHorizontalHudRV, 1f - margemVerticalHudRV, profundidade));
        Vector3 tamanho = quadroHudRV.InverseTransformVector(cantoSuperior - cantoInferior);
        if (tamanho.x > 1f && tamanho.y > 1f)
            quadroHudRV.sizeDelta = new Vector2(tamanho.x, tamanho.y);

        if (elementosHudRV == null) return;
        var posicaoDados = new Vector3(limiteDireitoDadosHudRV, .5f, profundidade);
        float direita = quadroHudRV.InverseTransformPoint(cameraCompartilhada.ViewportToWorldPoint(posicaoDados)).x;
        if (cameraCompartilhada.stereoEnabled)
        {
            var esquerda = cameraCompartilhada.ViewportToWorldPoint(posicaoDados, Camera.MonoOrStereoscopicEye.Left);
            var direitaOlho = cameraCompartilhada.ViewportToWorldPoint(posicaoDados, Camera.MonoOrStereoscopicEye.Right);
            direita = Mathf.Min(quadroHudRV.InverseTransformPoint(esquerda).x,
                quadroHudRV.InverseTransformPoint(direitaOlho).x);
        }
        elementosHudRV[0].PosicionarHorizontalmente(quadroHudRV, direita - 24f);
        elementosHudRV[1].PosicionarHorizontalmente(quadroHudRV, direita - 24f);
    }

    private void DiagnosticarOrigemRV(bool autenticacao, bool entrada)
    {
        if (!diagnosticarApresentacaoRV || jogador == null || cameraCompartilhada == null
            || Time.unscaledTime < proximoLogOrigemRV) return;
        var visita = SessaoCenario.Atual;
        string marco = $"{visita.Versao}/{autenticacao}/{entrada}/{visita.EmJogo}/{visita.EmResultado}";
        if (marco == ultimoMarcoOrigemRV) return;
        ultimoMarcoOrigemRV = marco;
        proximoLogOrigemRV = Time.unscaledTime + 0.5f;
        var subsistemas = new List<XRInputSubsystem>();
        SubsystemManager.GetSubsystems(subsistemas);
        var modos = new List<string>();
        foreach (var xr in subsistemas)
            if (xr.running) modos.Add(xr.GetTrackingOriginMode().ToString());
        var olho = cameraRigMeta != null ? cameraRigMeta.centerEyeAnchor : null;
        var vista = cameraCompartilhada.transform.position;
        var capsule = jogador.GetComponent<CharacterController>();
        Vector3 baseCapsula = capsule != null
            ? jogador.TransformPoint(capsule.center - Vector3.up * capsule.height * 0.5f) : jogador.position;
        float piso = Physics.Raycast(baseCapsula + Vector3.up * 0.1f, Vector3.down,
            out var hit, 0.45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && !hit.transform.IsChildOf(jogador) ? vista.y - hit.point.y : float.NaN;
        Debug.Log($"[RV/Origem] marco={marco} modo={string.Join(",", modos)} " +
            $"meta={(OVRManager.instance != null ? OVRManager.instance.trackingOriginType.ToString() : "-")} " +
            $"olhoRastreado={(olho != null ? olho.localPosition.y : float.NaN):F3} " +
            $"offsetCamera={(offsetCamera != null ? offsetCamera.localPosition.y : float.NaN):F3} " +
            $"olhoAcimaDaCapsula={vista.y - baseCapsula.y:F3} olhoAcimaDoPiso={piso:F3} " +
            $"origem={jogador.position.ToString("F3")} escala={jogador.lossyScale.ToString("F3")} " +
            $"compensacao={compensacaoVerticalRigRV:F3}", this);
    }

    private void ObservarEstadoHudRV(bool autenticacao, bool entrada, bool hudDisponivel, bool checkpoint)
    {
        if (!diagnosticarApresentacaoRV) return;
        var barra = hud != null ? hud.modalBarraProgressao : null;
        var missoes = hud != null ? hud.modalMissoes : null;
        var botao = aberturaConfiguracoes != null ? aberturaConfiguracoes.botaoConfiguracoes : null;
        string estado = $"autenticacao={autenticacao} entrada={entrada} hudDisponivel={hudDisponivel} " +
            $"checkpoint={checkpoint} podeAvancar={CheckpointJogo.PodeAvancar} " +
            $"dinamico={CheckpointDinamicoEditor.Ativo != null} visita={SessaoCenario.Atual.Versao} " +
            $"montado={quadroHudRV != null} barra={barra != null && barra.activeInHierarchy} " +
            $"missoes={missoes != null && missoes.activeInHierarchy} icone={botao != null && botao.isActiveAndEnabled}";
        if (ultimaAutenticacaoAudioRV != autenticacao)
        {
            ultimaAutenticacaoAudioRV = autenticacao;
            AoAlterarAudio(false);
        }
        if (estado == ultimoEstadoHudRV) return;
        ultimoEstadoHudRV = estado;
        diagnosticoHudPendente = true;
    }

    private void RegistrarDiagnosticoHudRV()
    {
        diagnosticoHudPendente = false;
        var camera = cameraCompartilhada;
        if (camera == null) return;
        var cameras = System.Array.ConvertAll(Camera.allCameras, c =>
            $"{c.name}(XR={c.stereoTargetEye},stereo={c.stereoEnabled},depth={c.depth},mask={c.cullingMask:X8})");
        Debug.Log($"[RV/HUD] quadro={Time.frameCount} {ultimoEstadoHudRV} camera={camera.name} " +
            $"ativa={camera.isActiveAndEnabled} mask={camera.cullingMask:X8} clip={camera.nearClipPlane:F2}/{camera.farClipPlane:F0} " +
            $"cameras={string.Join(", ", cameras)}", this);

        if (hud != null)
        {
            RegistrarElementoHudRV(hud.modalBarraProgressao, camera);
            RegistrarElementoHudRV(hud.modalMissoes, camera);
        }
        if (aberturaConfiguracoes != null && aberturaConfiguracoes.botaoConfiguracoes != null)
            RegistrarElementoHudRV(aberturaConfiguracoes.botaoConfiguracoes.gameObject, camera);
    }

    private void RegistrarElementoHudRV(GameObject objeto, Camera camera)
    {
        if (objeto == null)
        {
            Debug.LogWarning("[RV/HUD] Referencia do elemento ausente.", this);
            return;
        }
        var canvas = objeto.GetComponentInParent<Canvas>(true);
        var raiz = canvas != null ? canvas.rootCanvas : null;
        var cameraCanvas = raiz != null ? raiz.worldCamera : null;
        var caminho = new List<string>();
        float alpha = 1f;
        bool gruposIgnorados = false;
        for (var pai = objeto.transform; pai != null; pai = pai.parent)
        {
            caminho.Add($"{pai.name}:{pai.gameObject.activeSelf}");
            if (gruposIgnorados) continue;
            foreach (var grupo in pai.GetComponents<CanvasGroup>())
            {
                if (!grupo.isActiveAndEnabled) continue;
                alpha *= grupo.alpha;
                gruposIgnorados |= grupo.ignoreParentGroups;
            }
        }
        int visiveis = 0, foraDaMascara = 0;
        foreach (var desenho in objeto.GetComponentsInChildren<Graphic>(false))
        {
            if (!desenho.isActiveAndEnabled) continue;
            if ((camera.cullingMask & (1 << desenho.gameObject.layer)) == 0) foraDaMascara++;
            else if (!desenho.canvasRenderer.cull && desenho.color.a > 0f) visiveis++;
        }

        var centro = objeto.transform is RectTransform rect ? rect.TransformPoint(rect.rect.center) : objeto.transform.position;
        Vector3 janela = camera.WorldToViewportPoint(centro);
        bool dentroDoFrustum = false;
        if (objeto.transform is RectTransform dimensoes)
        {
            dimensoes.GetWorldCorners(cantosDiagnosticoHudRV);
            foreach (var canto in cantosDiagnosticoHudRV)
            {
                var projetado = camera.WorldToViewportPoint(canto);
                dentroDoFrustum |= projetado.z >= camera.nearClipPlane && projetado.z <= camera.farClipPlane
                    && projetado.x >= 0f && projetado.x <= 1f && projetado.y >= 0f && projetado.y <= 1f;
            }
        }
        Debug.Log($"[RV/HUD] {objeto.name} ativo={objeto.activeInHierarchy} pais={string.Join("/", caminho)} " +
            $"canvas={(canvas != null ? canvas.name : "-")} canvasAtivo={canvas != null && canvas.isActiveAndEnabled} " +
            $"raiz={(raiz != null ? raiz.name : "-")} modo={(raiz != null ? raiz.renderMode.ToString() : "-")} ordem={(canvas != null ? canvas.sortingOrder : 0)} " +
            $"cameraCanvas={(cameraCanvas != null ? cameraCanvas.name : "-")} alpha={alpha:F2} " +
            $"escala={objeto.transform.lossyScale.ToString("F5")} layer={objeto.layer} " +
            $"relativo={camera.transform.InverseTransformPoint(centro).ToString("F3")} viewport={janela.ToString("F3")} " +
            $"cantoNoFrustum={dentroDoFrustum} graficosNaoRecortados={visiveis} foraDaMascara={foraDaMascara}", this);
    }

    private void AtualizarVinhetasRV()
    {
        if (ultimoEstadoVinhetaRV == usarVinhetaLocomocaoRV || jogador == null) return;
        ultimoEstadoVinhetaRV = usarVinhetaLocomocaoRV;
        if (usarVinhetaLocomocaoRV)
        {
            RestaurarVinhetasRV();
            return;
        }
        foreach (var vinheta in jogador.GetComponentsInChildren<TunnelingVignetteController>(true))
            if (vinheta.TryGetComponent<Renderer>(out var renderer))
            {
                renderizadoresVinheta[renderer] = renderer.forceRenderingOff;
                renderer.forceRenderingOff = true;
            }
        foreach (var vinheta in jogador.GetComponentsInChildren<OVRVignette>(true))
        {
            vinhetasMeta[vinheta] = vinheta.enabled;
            vinheta.enabled = false;
        }
        if (diagnosticarApresentacaoRV)
            Debug.Log($"[RV/Vinheta] efeitos no jogador: XRI={renderizadoresVinheta.Count} Meta={vinhetasMeta.Count}", this);
    }

    private void RestaurarVinhetasRV()
    {
        foreach (var item in renderizadoresVinheta)
            if (item.Key != null) item.Key.forceRenderingOff = item.Value;
        foreach (var item in vinhetasMeta)
            if (item.Key != null) item.Key.enabled = item.Value;
        renderizadoresVinheta.Clear();
        vinhetasMeta.Clear();
    }

    internal void DiagnosticarFonteAudioRV(string origem, AudioSource fonte, AudioClip clip)
    {
        if (!ModoVR || !diagnosticarApresentacaoRV) return;
        int visita = SessaoCenario.Atual.Versao;
        bool tocando = fonte != null && fonte.isPlaying;
        if (origem == "voz" && tocando)
        {
            if (ultimaVisitaVozRV == visita) return;
            ultimaVisitaVozRV = visita;
        }
        Debug.Log($"[RV/Audio] {origem} visita={visita} DSP={AudioSettings.dspTime:F3} " +
            $"fonte={(fonte != null ? fonte.name : "-")} ativa={fonte != null && fonte.isActiveAndEnabled} tocando={tocando} " +
            $"clip={(clip != null ? clip.length : 0f):F2}s mixer={(fonte != null && fonte.outputAudioMixerGroup != null ? fonte.outputAudioMixerGroup.name : "-")} " +
            $"volume={(fonte != null ? fonte.volume : 0f):F2} mute={fonte != null && fonte.mute} " +
            $"spatial={(fonte != null ? fonte.spatialBlend : 0f):F2} listenerPausado={AudioListener.pause}", this);
    }

    private void AoAlterarAudio(bool dispositivoMudou)
    {
        if (!ModoVR || !diagnosticarApresentacaoRV) return;
        var listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var estados = System.Array.ConvertAll(listeners, l => $"{l.name}:{l.isActiveAndEnabled}");
        var audio = AudioSettings.GetConfiguration();
        Debug.Log($"[RV/Audio] dispositivoMudou={dispositivoMudou} listeners={string.Join(",", estados)} " +
            $"volume={AudioListener.volume:F2} pausado={AudioListener.pause} " +
            $"DSP={audio.dspBufferSize} frequencia={audio.sampleRate} canais={audio.speakerMode}", this);
    }

    private void RestaurarHudRV()
    {
        if (visibilidadeIconeRV != null)
        {
            visibilidadeIconeRV.alpha = alphaIconeAntesRV;
            visibilidadeIconeRV.blocksRaycasts = raioIconeAntesRV;
            visibilidadeIconeRV = null;
        }
        if (elementosHudRV == null) return;
        if (quadroHudRV != null)
            quadroHudRV.SetAsLastSibling();
        foreach (var elemento in elementosHudRV)
            elemento.Restaurar();
        elementosHudRV = null;
        if (quadroHudRV != null)
        {
            quadroHudRV.gameObject.SetActive(false);
            Destroy(quadroHudRV.gameObject);
        }
        quadroHudRV = null;
    }

    private void RestaurarGameplayRV()
    {
        gameplayRV?.Restaurar();
        gameplayRV = null;
    }

    private void PrepararSuperficiesXR()
    {
        if (canvasesInterface == null) return;
        var preparados = new HashSet<RectTransform>();
        foreach (var item in raiosModais)
            if (item.painel != null && item.ponto != null)
                preparados.Add(item.painel);

        int totalAntes = raiosModais.Count;
        foreach (var raiz in canvasesInterface)
        {
            if (raiz == null) continue;
            foreach (var raycaster in raiz.GetComponentsInChildren<GraphicRaycaster>(true))
                if (raycaster is not RaycasterModalVR)
                    PrepararRaycaster(raycaster.GetComponent<Canvas>());
            foreach (string caminho in PaineisComRaioVR)
            {
                if (raiz.transform.Find(caminho) is not RectTransform painel || !preparados.Add(painel))
                    continue;
                PrepararSuperficieXR(painel);
            }
        }
        if (raiosModais.Count != totalAntes)
            Debug.Log($"Interface RV: {raiosModais.Count} painéis com superfícies Meta configuradas.", this);
    }

    private void PrepararSuperficieXR(RectTransform painel)
    {
        string componente = NomeRaioCanvas;
        T ObterOuCriar<T>(GameObject objeto) where T : Component
        {
            componente = typeof(T).Name;
            var instancia = objeto.GetComponent<T>();
            if (instancia == null)
                instancia = objeto.AddComponent<T>();
            if (instancia == null)
                throw new MissingComponentException($"Não foi possível obter ou adicionar {componente} em {objeto.name}.");
            return instancia;
        }

        try
        {
            var raio = painel.Find(NomeRaioCanvas);
            if (raio == null)
            {
                var objeto = new GameObject(NomeRaioCanvas);
                objeto.SetActive(false);
                raio = objeto.transform;
                raio.SetParent(painel, false);
                raiosCriados.Add(objeto);
            }
            else
                raio.gameObject.SetActive(false);

            var canvas = ObterOuCriar<Canvas>(painel.gameObject);
            PrepararRaycaster(canvas);
            var ponto = ObterOuCriar<PointableCanvas>(raio.gameObject);
            var interacao = ObterOuCriar<RayInteractable>(raio.gameObject);
            var superficie = raio.GetComponentInChildren<ClippedPlaneSurface>(true);
            var limites = raio.GetComponentInChildren<BoundsClipper>(true);
            componente = nameof(ClippedPlaneSurface);
            var suporte = superficie != null ? superficie.transform : limites != null ? limites.transform : raio.Find("Surface");
            if (suporte == null)
            {
                suporte = new GameObject("Surface").transform;
                suporte.SetParent(raio, false);
            }
            if (superficie == null || limites == null || !(superficie.BackingSurface is PlaneSurface existente) || existente == null)
            {
                var plano = ObterOuCriar<PlaneSurface>(suporte.gameObject);
                if (limites == null)
                    limites = ObterOuCriar<BoundsClipper>(suporte.gameObject);
                if (superficie == null)
                    superficie = ObterOuCriar<ClippedPlaneSurface>(suporte.gameObject);
                componente = nameof(ClippedPlaneSurface);
                plano.InjectAllPlaneSurface(PlaneSurface.NormalFacing.Backward, false);
                superficie.InjectAllClippedPlaneSurface(plano, new IBoundsClipper[] { limites });
            }
            else
            {
                // A previous attempt may have created the clipper without wiring it.
                var clippers = superficie.GetClippers();
                bool possuiLimites = false;
                if (clippers != null)
                    foreach (var clipper in clippers)
                        if (clipper is BoundsClipper vinculado && vinculado == limites)
                            possuiLimites = true;
                if (!possuiLimites)
                    superficie.InjectClippers(new IBoundsClipper[] { limites });
            }

            componente = nameof(PointableCanvas);
            Canvas raiz = canvas.rootCanvas;
            ponto.enabled = false;
            ponto.InjectCanvas(raiz);
            ponto.WhenPointerEventRaised += evento =>
            {
                if (canvas == null || ponto == null) return;
                var raizAtual = canvas.rootCanvas;
                if (raizAtual == null) return;
                if (ponto.Canvas != raizAtual) ponto.InjectCanvas(raizAtual);
                EncaminharPonteiro(raizAtual, painel, evento);
            };
            componente = nameof(RayInteractable);
            interacao.InjectSurface(superficie);
            interacao.InjectOptionalPointableElement(ponto);
            componente = nameof(Canvas);
            var modoAnterior = canvas.renderMode;
            var cameraAnterior = canvas.worldCamera;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cameraCompartilhada;
            raiosModais.Add((ponto, painel, canvas, limites, modoAnterior, cameraAnterior));
            if (tecladoVR != null && painel.gameObject == tecladoVR.Painel)
            {
                painelTecladoRV = painel;
                toqueTecladoRV = ObterOuCriar<PokeInteractable>(raio.gameObject);
                toqueTecladoRV.InjectAllPokeInteractable(superficie);
                toqueTecladoRV.InjectOptionalPointableElement(ponto);
                filtroToqueTecladoRV = false;
            }
        }
        catch (System.Exception erro)
        {
            Debug.LogError($"Interface RV [{painel.name}] — {componente}: {erro.GetType().Name}: {erro.Message}", painel);
        }
    }

    private void AtualizarSuperficiesXR(bool vr)
    {
        if (!vr) return;
        foreach (var item in raiosModais)
        {
            if (item.ponto == null || item.painel == null || item.canvas == null) continue;
            bool ativo = PermitePonteiro(item.painel);
            if (ativo && item.limites != null)
            {
                var rect = item.painel == painelTecladoRV && tecladoVR != null
                    ? tecladoVR.AreaDasTeclas(item.painel.rect) : item.painel.rect;
                item.limites.Position = item.limites.transform.InverseTransformPoint(item.painel.TransformPoint(rect.center));
                var largura = item.limites.transform.InverseTransformVector(item.painel.TransformVector(Vector3.right * rect.width));
                var altura = item.limites.transform.InverseTransformVector(item.painel.TransformVector(Vector3.up * rect.height));
                item.limites.Size = new Vector3(largura.magnitude, altura.magnitude, item.limites.Size.z);
            }
            var raiz = item.canvas.rootCanvas;
            if (!ativo) CancelarPonteirosDoPainel(item.painel);
            if (ativo && item.ponto.Canvas != raiz) item.ponto.InjectCanvas(raiz);
            if (item.ponto.gameObject.activeSelf != ativo) item.ponto.gameObject.SetActive(ativo);
        }
        AtualizarMaosTecladoRV(painelTecladoRV != null && PermitePonteiro(painelTecladoRV));
    }

    private void AtualizarMaosTecladoRV(bool ativo)
    {
        // Awake do SDK inicializa os filtros a partir dos campos serializados.
        // Injete filtros de runtime depois da primeira ativação.
        if (ativo && toqueTecladoRV != null && toqueTecladoRV.isActiveAndEnabled && !filtroToqueTecladoRV)
        {
            toqueTecladoRV.InjectOptionalInteractorFilters(new List<IGameObjectFilter>
            {
                new FiltroTecladoRV(objeto => maosTecladoRV != null && System.Array.Exists(maosTecladoRV,
                    mao => mao.Interator != null && mao.Interator.gameObject == objeto))
            });
            filtroToqueTecladoRV = true;
        }
        if (maosTecladoRV == null) return;
        foreach (var mao in maosTecladoRV)
        {
            var ponta = PodeUsarToqueTecladoRV(ativo && filtroToqueTecladoRV && toqueTecladoRV != null,
                mao.Rastreada, OVRInput.GetControllerIsInHandState(mao.Lado) == OVRInput.ControllerInHandState.ControllerInHand)
                ? mao.PontaDoIndicador() : null;
            PrepararToqueDoIndicador(mao, ponta);
        }
    }

    internal static bool PodeUsarToqueTecladoRV(bool tecladoAtivo, bool maoRastreada, bool controleNaMao) =>
        tecladoAtivo && maoRastreada && !controleNaMao;

    private void AtualizarRastreamentoMaosRV()
    {
        if (rigMeta == null) return;
        if (maosTecladoRV == null)
        {
            var maos = new List<MaoTecladoRV>();
            foreach (var mao in rigMeta.GetComponentsInChildren<OVRHand>(true))
            {
                if (mao == null || mao.m_showState != OVRInput.InputDeviceShowState.ControllerNotInHand
                    || !mao.TryGetComponent<OVRSkeleton>(out var esqueleto) || esqueleto == null)
                    continue;
                var tipo = esqueleto.GetSkeletonType();
                bool esquerda = tipo == OVRSkeleton.SkeletonType.HandLeft
                    || tipo == OVRSkeleton.SkeletonType.XRHandLeft;
                if (!esquerda && tipo != OVRSkeleton.SkeletonType.HandRight
                    && tipo != OVRSkeleton.SkeletonType.XRHandRight)
                    continue;
                maos.Add(new MaoTecladoRV
                {
                    Mao = mao, Esqueleto = esqueleto,
                    Lado = esquerda ? OVRInput.Hand.HandLeft : OVRInput.Hand.HandRight
                });
            }
            maosTecladoRV = maos.ToArray();
        }

        foreach (var mao in maosTecladoRV)
        {
            if (mao.Mao == null) continue;
            // Link can report NoHand for the controller while still returning a tracked hand.
            var controle = OVRInput.GetControllerIsInHandState(mao.Lado);
            mao.Mao.m_showState = controle == OVRInput.ControllerInHandState.ControllerInHand
                ? OVRInput.InputDeviceShowState.ControllerNotInHand : OVRInput.InputDeviceShowState.Always;
        }

        if (Time.unscaledTime < proximoDiagnosticoMaosRV) return;
        proximoDiagnosticoMaosRV = Time.unscaledTime + 1f;
        var estado = new System.Text.StringBuilder($"runtime={XRSettings.loadedDeviceName}; handTracking={OVRPlugin.GetHandTrackingEnabled()}; fontes={maosTecladoRV.Length}");
        foreach (var mao in maosTecladoRV)
        {
            if (mao.Mao == null) continue;
            bool malhaVisivel = System.Array.Exists(mao.Mao.GetComponentsInChildren<SkinnedMeshRenderer>(true),
                r => r != null && r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff
                    && r.sharedMesh != null
                    && (cameraCompartilhada == null || (cameraCompartilhada.cullingMask & (1 << r.gameObject.layer)) != 0));
            estado.Append($" | {mao.Lado}: ativo={mao.Mao.isActiveAndEnabled}, rastreado={mao.Mao.IsTracked}, dados={mao.Mao.IsDataValid}, esqueleto={mao.Esqueleto != null && mao.Esqueleto.IsDataValid}, indicador={mao.PontaDoIndicador() != null}, malhaHabilitada={malhaVisivel}");
        }
        var diagnostico = estado.ToString();
        if (diagnostico == ultimoDiagnosticoMaosRV) return;
        ultimoDiagnosticoMaosRV = diagnostico;
        Debug.Log($"[Mãos RV] {diagnostico}", this);
    }

    private void PrepararToqueDoIndicador(MaoTecladoRV mao, Transform ponta)
    {
        if (ponta != null && mao.Interator == null)
        {
            var objeto = new GameObject("Toque do indicador no teclado");
            objeto.SetActive(false);
            objeto.transform.SetParent(mao.Mao.transform, false);
            mao.Interator = objeto.AddComponent<PokeInteractor>();
            mao.Interator.InjectAllPokeInteractor(ponta);
            mao.Interator.InjectOptionalTouchReleaseThreshold(folgaSolturaTecladoRV);
            mao.Interator.SetTimeProvider(() => Time.unscaledTime);
            objeto.SetActive(true);
            mao.Interator.InjectOptionalInteractableFilters(new List<IGameObjectFilter>
            {
                new FiltroTecladoRV(alvo => toqueTecladoRV != null && toqueTecladoRV.gameObject == alvo)
            });
        }
        if (mao.Interator == null) return;
        if (ponta != null)
            mao.Interator.InjectPointTransform(ponta);
        else if (mao.Interator.gameObject.activeSelf)
            CancelarPonteiroTecladoRV(mao.Interator.Identifier);
        if (mao.Interator.gameObject.activeSelf != (ponta != null))
            mao.Interator.gameObject.SetActive(ponta != null);
    }

    private MaoTecladoRV MaoDoPonteiro(int id) => maosTecladoRV == null ? null
        : System.Array.Find(maosTecladoRV, mao => mao.Interator != null && mao.Interator.Identifier == id);

    private bool AceitarEventoTecladoRV(PointerEvent evento)
    {
        int id = evento.Identifier;
        if (evento.Type == PointerEventType.Cancel || evento.Type == PointerEventType.Unhover)
        {
            if (pressionandoTecladoRV == id) pressionandoTecladoRV = null;
            return true;
        }

        var mao = MaoDoPonteiro(id);
        if (mao != null && !mao.Rastreada)
        {
            CancelarPonteiroTecladoRV(id);
            return false;
        }

        if (evento.Type == PointerEventType.Select)
        {
            if (pressionandoTecladoRV.HasValue) return false;
            pressionandoTecladoRV = id;
        }
        else if (evento.Type == PointerEventType.Unselect)
        {
            if (pressionandoTecladoRV != id) return false;
            pressionandoTecladoRV = null;
        }
        return true;
    }

    internal void CancelarEntradaTecladoRV()
    {
        pressionandoTecladoRV = null;
        foreach (var item in raiosModais)
            if (painelTecladoRV != null && item.painel == painelTecladoRV && item.canvas != null)
            {
                CancelarPonteirosDoPainel(item.painel);
                if (item.ponto != null) item.ponto.gameObject.SetActive(false);
                break;
            }
    }

    private void CancelarPonteiroTecladoRV(int id)
    {
        if (pressionandoTecladoRV == id) pressionandoTecladoRV = null;
        if (!RaycasterModalVR.PaineisPorPonteiro.TryGetValue(id, out var painel) || painel != painelTecladoRV)
            return;
        EncerrarPonteiroRV(id, PointerEventType.Cancel, Pose.identity);
    }

    internal static bool PermitePonteiro(Transform painel)
    {
        if (InteracaoRestaurant.EmTransicaoRefeicao || !painel.gameObject.activeInHierarchy) return false;
        if (!BotaoConfiguracoes.PermitePonteiro(painel))
            return false;
        for (var atual = painel; atual != null; atual = atual.parent)
            if (atual.TryGetComponent<CanvasGroup>(out var grupo))
            {
                if (!grupo.blocksRaycasts || !grupo.interactable) return false;
                if (grupo.ignoreParentGroups) break;
            }
        return true;
    }

    internal bool GarantirSuperficieConfiguracoesRV(Canvas canvas)
    {
        if (canvas == null || canvas.transform is not RectTransform painel)
            return false;

        bool SuperficieVinculada() => raiosModais.Exists(item =>
            item.painel == painel && item.canvas == canvas && item.ponto != null && item.limites != null);

        PrepararRaycaster(canvas.rootCanvas);
        if (!SuperficieVinculada())
            PrepararSuperficieXR(painel);
        return SuperficieVinculada() && canvas.TryGetComponent<RaycasterModalVR>(out var raycaster)
            && raycaster != null && raycaster.enabled;
    }

    private void PrepararRaycaster(Canvas canvas)
    {
        if (canvas == null || canvas.TryGetComponent<RaycasterModalVR>(out _)) return;

        var anterior = canvas.GetComponent<GraphicRaycaster>();
        var scoped = canvas.gameObject.AddComponent<RaycasterModalVR>();
        if (scoped == null)
            throw new MissingComponentException($"Não foi possível preparar o raycaster de {canvas.name}.");
        if (anterior == null) return;

        scoped.ignoreReversedGraphics = anterior.ignoreReversedGraphics;
        scoped.blockingObjects = anterior.blockingObjects;
        scoped.blockingMask = anterior.blockingMask;
        scoped.enabled = anterior.enabled;
        anterior.enabled = false;
        Destroy(anterior);
    }

    internal RectTransform PainelDe(Transform alvo)
    {
        for (var atual = alvo; atual != null; atual = atual.parent)
            foreach (var item in raiosModais)
                if (item.painel == atual) return item.painel;
        return null;
    }

    internal void RegistrarRaycastCampoRV(int ponteiro, Transform alvo, Vector2 tela, Camera camera)
    {
        alvosUiRV[ponteiro] = (alvo, Time.frameCount);
        if (selecoesCamposRV.Remove(ponteiro, out int quadro) && Time.frameCount - quadro <= 1 && tecladoVR != null)
            tecladoVR.RegistrarCursorDoRaio(alvo, tela, camera);
    }

    private void EncaminharPonteiro(Canvas raiz, RectTransform painel, PointerEvent evento)
    {
        if (!ModoVR || moduloMeta == null || !moduloMeta.isActiveAndEnabled) return;
        if (diagnosticarApresentacaoRV && (evento.Type == PointerEventType.Select
            || evento.Type == PointerEventType.Unselect || evento.Type == PointerEventType.Cancel))
            Debug.Log($"[RV/UI] quadro={Time.frameCount} ponteiro={evento.Identifier} painel={painel.name} " +
                $"evento={evento.Type} permitido={PermitePonteiro(painel)}", this);
        int id = evento.Identifier;
        var paineis = RaycasterModalVR.PaineisPorPonteiro;
        bool mesmoPainel = paineis.TryGetValue(id, out var painelAtual) && painelAtual == painel;
        if (evento.Type == PointerEventType.Cancel || evento.Type == PointerEventType.Unhover)
        {
            // The Meta module processes Unselect on its next EventSystem tick.
            // Unhover in the same tick removes the raycast needed for pointerClick.
            if (mesmoPainel && evento.Type == PointerEventType.Unhover
                && solturasUiRV.TryGetValue(id, out var soltura))
            {
                solturasUiRV[id] = (soltura.quadro, true, evento.Pose);
                return;
            }
            if (mesmoPainel) EncerrarPonteiroRV(id, evento.Type, evento.Pose);
            return;
        }
        if (!PermitePonteiro(painel))
        {
            if (mesmoPainel) EncerrarPonteiroRV(id, PointerEventType.Cancel, evento.Pose);
            return;
        }
        bool mesmaRaiz = raizesPorPonteiroRV.TryGetValue(id, out var existente) && existente.Canvas == raiz;
        if (!mesmoPainel || !mesmaRaiz)
        {
            if (evento.Type != PointerEventType.Hover && evento.Type != PointerEventType.Select
                && evento.Type != PointerEventType.Move)
                return;
            if (paineis.ContainsKey(id)) EncerrarPonteiroRV(id, PointerEventType.Cancel, evento.Pose);
        }
        if (painel == painelTecladoRV && !AceitarEventoTecladoRV(evento)) return;

        if (!mesmoPainel || !mesmaRaiz)
        {
            if (!ponteirosRaiz.TryGetValue(raiz, out existente))
            {
                existente = new PonteiroCanvasRaiz(raiz);
                PointableCanvasModule.RegisterPointableCanvas(existente);
                ponteirosRaiz.Add(raiz, existente);
            }
            paineis[id] = painel;
            raizesPorPonteiroRV[id] = existente;
            existente.ProcessPointerEvent(new PointerEvent(id, PointerEventType.Hover, evento.Pose));
            if (diagnosticarApresentacaoRV && evento.Type == PointerEventType.Select)
                Debug.Log($"[RV/UI] ponteiro={id} religado ao painel={painel.name} antes do Select", this);
        }
        if (evento.Type == PointerEventType.Hover)
        {
            solturasUiRV.Remove(id);
            return;
        }

        if (evento.Type == PointerEventType.Unselect && painel != painelTecladoRV
            && (painel == painelExercicioRV || BotaoConfiguracoes.PainelAdministrativoEmFoco(painel)))
            solturasUiRV[id] = (Time.frameCount, false, evento.Pose);
        else if (evento.Type == PointerEventType.Select)
            solturasUiRV.Remove(id);

        if (evento.Type == PointerEventType.Select && alvosUiRV.TryGetValue(evento.Identifier, out var acerto)
                && Time.frameCount - acerto.quadro <= 1 && acerto.alvo != null && acerto.alvo.IsChildOf(painel)
                && EstabilizarCliqueRV(painel, acerto.alvo))
            cliqueBotaoRV[evento.Identifier] = evento.Pose;
        if (cliqueBotaoRV.TryGetValue(evento.Identifier, out var pressionado))
        {
            if (evento.Type == PointerEventType.Move) return;
            if (evento.Type == PointerEventType.Unselect)
            {
                cliqueBotaoRV.Remove(evento.Identifier);
                float desvio = Vector3.Distance(evento.Pose.position, pressionado.position);
                if (diagnosticarApresentacaoRV)
                    Debug.Log($"[RV/UI] ponteiro={evento.Identifier} painel={painel.name} desvio={desvio:F3} m", this);
                if (desvio <= .04f)
                    evento = new PointerEvent(evento.Identifier, PointerEventType.Unselect, pressionado);
            }
        }
        if (painel != painelTecladoRV && evento.Type == PointerEventType.Select)
            selecoesCamposRV[evento.Identifier] = Time.frameCount;
        existente.ProcessPointerEvent(evento);
    }

    internal bool SoltandoPonteiroAdministrativo(int id, RectTransform painel) =>
        solturasUiRV.ContainsKey(id) && BotaoConfiguracoes.SubmodalAdministrativoEmFoco(painel);

    private void ConcluirSaidasUiRV()
    {
        if (solturasUiRV.Count == 0) return;
        List<int> concluidas = null;
        foreach (var item in solturasUiRV)
            if (Time.frameCount > item.Value.quadro)
                (concluidas ??= new List<int>()).Add(item.Key);
        if (concluidas == null) return;
        foreach (int id in concluidas)
        {
            var soltura = solturasUiRV[id];
            solturasUiRV.Remove(id);
            if (soltura.saiu) EncerrarPonteiroRV(id, PointerEventType.Unhover, soltura.pose);
        }
    }

    private bool EstabilizarCliqueRV(Transform painel, Transform alvo)
    {
        if (alvo.GetComponentInParent<TMPro.TMP_InputField>() != null) return false;
        if (BotaoConfiguracoes.PainelAdministrativoEmFoco(painel))
            return alvo.GetComponentInParent<Selectable>() is Button or TMPro.TMP_Dropdown or Toggle;
        return alvo.GetComponentInParent<Button>() != null
            && (painel == painelExercicioRV || alvo.GetComponentInParent<CardCenarioManager>() != null
                || alvo.GetComponentInParent<AssociacaoUI>() != null || alvo.GetComponentInParent<BlocoItem>() != null);
    }

    private void EncerrarPonteiroRV(int id, PointerEventType tipo, Pose pose)
    {
        RaycasterModalVR.PaineisPorPonteiro.Remove(id);
        selecoesCamposRV.Remove(id);
        cliqueBotaoRV.Remove(id);
        solturasUiRV.Remove(id);
        alvosUiRV.Remove(id);
        if (pressionandoTecladoRV == id) pressionandoTecladoRV = null;
        if (raizesPorPonteiroRV.Remove(id, out var origem))
            origem.ProcessPointerEvent(new PointerEvent(id, tipo, pose));
    }

    private void CancelarPonteirosDoPainel(RectTransform painel)
    {
        List<int> ids = null;
        foreach (var item in RaycasterModalVR.PaineisPorPonteiro)
            if (item.Value == painel) (ids ??= new List<int>()).Add(item.Key);
        if (ids == null) return;
        foreach (var id in ids)
            EncerrarPonteiroRV(id, PointerEventType.Cancel, Pose.identity);
    }

    private void LimparPonteirosRaiz()
    {
        RaycasterModalVR.PaineisPorPonteiro.Clear();
        selecoesCamposRV.Clear();
        cliqueBotaoRV.Clear();
        solturasUiRV.Clear();
        alvosUiRV.Clear();
        foreach (var ponteiro in ponteirosRaiz.Values)
            PointableCanvasModule.UnregisterPointableCanvas(ponteiro);
        ponteirosRaiz.Clear();
        raizesPorPonteiroRV.Clear();
        exerciciosFechadosRV.Clear();
        painelExercicioRV = null;
    }

    private void AoCarregarCena(UnityEngine.SceneManagement.Scene cena,
        UnityEngine.SceneManagement.LoadSceneMode modo)
    {
        DesabilitarUiDosInteratoresXri();
        ConfigurarEventoUi(ModoVR);
    }

    private static void DesabilitarUiDosInteratoresXri()
    {
        // XRI creates XRUIInputModule on registration when its UI integration is enabled.
        foreach (var raio in FindObjectsByType<XRRayInteractor>(FindObjectsInactive.Include))
            raio.enableUIInteraction = false;
        foreach (var toque in FindObjectsByType<XRPokeInteractor>(FindObjectsInactive.Include))
            toque.enableUIInteraction = false;
        foreach (var interator in FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include))
            interator.enableUIInteraction = false;
    }

    private void ConfigurarEventoUi(bool vr)
    {
        if (moduloMeta == null)
            moduloMeta = FindAnyObjectByType<PointableCanvasModule>(FindObjectsInactive.Include);
        if (moduloMeta == null) return;
        var sistema = moduloMeta.GetComponent<EventSystem>();
        if (sistema == null) return;
        if (vr && sistemaComLimiarRV != sistema)
        {
            RestaurarEntradaDoEventSystem();
            sistemaComLimiarRV = sistema;
            limiarArrasteOriginal = sistema.pixelDragThreshold;
            navegacaoOriginal = sistema.sendNavigationEvents;
            sistema.pixelDragThreshold = Mathf.Max(limiarArrasteOriginal, limiarArrasteRV);
            sistema.sendNavigationEvents = false;
        }
        else if (!vr) RestaurarEntradaDoEventSystem();
        if (moduloDesktop == null)
            moduloDesktop = sistema.GetComponent<InputSystemUIInputModule>();
        BaseInputModule esperado = vr ? moduloMeta : (BaseInputModule)moduloDesktop;
        if (esperado == null || (eventosConfiguradosRV == vr && esperado.enabled
            && EventSystem.current == sistema && sistema.currentInputModule == esperado
            && (vr ? moduloDesktop == null || !moduloDesktop.enabled : !moduloMeta.enabled))) return;
        eventosConfiguradosRV = vr;

        foreach (var outro in FindObjectsByType<BaseInputModule>(FindObjectsSortMode.None))
            if (outro != esperado && (outro.gameObject == sistema.gameObject
                || outro is UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule))
                outro.enabled = false;
        EventSystem.current = sistema;
        esperado.enabled = true;
    }

    private void RestaurarEntradaDoEventSystem()
    {
        if (sistemaComLimiarRV == null) return;
        sistemaComLimiarRV.pixelDragThreshold = limiarArrasteOriginal;
        sistemaComLimiarRV.sendNavigationEvents = navegacaoOriginal;
        sistemaComLimiarRV = null;
    }

    private void AtualizarBotaoDireito(bool vr)
    {
        if (!vr || jogador == null) return;
        if (seletorDireito == null)
            foreach (var raio in jogador.GetComponentsInChildren<RayInteractor>(true))
            {
                var seletor = raio.GetComponentInChildren<ControllerSelector>(true);
                if (seletor == null) continue;
                if (seletor.Controller?.Handedness == Handedness.Left && raioEsquerdo == null)
                    raioEsquerdo = raio;
                if (seletor.Controller?.Handedness != Handedness.Right || seletorDireito != null) continue;
                raioDireito = raio;
                seletorDireito = seletor;
                botoesDireito = seletor.ControllerButtonUsage;
            }
        if (seletorDireito == null) return;
        bool interfaceAlvo = RaioDireitoNaInterface();
        if (interfaceAlvo)
        {
            quadroInteracaoUi = Time.frameCount;
            if (SelecaoDeCenarioAberta && !cliqueBotaoRV.ContainsKey(raioDireito.Identifier)
                && raioDireito.SelectedInteractable == null)
            {
                var dispositivo = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
                if (dispositivo.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 eixo)
                    && Mathf.Abs(eixo.y) > 0.35f && Mathf.Abs(eixo.y) > Mathf.Abs(eixo.x))
                    selecaoCenario.RolarListaRV(eixo.y * Time.unscaledDeltaTime * .65f);
            }
        }
        // The stock controller ray uses Any with TriggerButton.
        if (seletorDireito.RequireButtonUsages == ControllerSelector.ControllerSelectorLogicOperator.Any
            && !OVRInput.Get(OVRInput.RawButton.A, OVRInput.Controller.RTouch))
            seletorDireito.ControllerButtonUsage = interfaceAlvo
                ? botoesDireito | ControllerButtonUsage.PrimaryButton : botoesDireito;
    }

    private void AtualizarDestaqueCardRV()
    {
        Button apontado = null;
        if (SelecaoDeCenarioAberta)
        {
            apontado = CartaoApontado(raioDireito);
            if (apontado == null) apontado = CartaoApontado(raioEsquerdo);
        }
        if (cardApontadoRV == apontado) return;
        if (contornoCardRV != null) contornoCardRV.enabled = false;
        cardApontadoRV = apontado;
        if (apontado == null || apontado.targetGraphic == null) return;
        var imagem = apontado.targetGraphic;
        if (!contornosCardsRV.TryGetValue(imagem, out contornoCardRV))
        {
            contornoCardRV = imagem.gameObject.AddComponent<UnityEngine.UI.Outline>();
            if (contornoCardRV == null) return;
            contornosCardsRV.Add(imagem, contornoCardRV);
            contornoCardRV.effectColor = new Color(.2f, .85f, 1f);
            contornoCardRV.effectDistance = new Vector2(3f, 3f);
        }
        if (contornoCardRV != null) contornoCardRV.enabled = true;
    }

    private Button CartaoApontado(RayInteractor raio)
    {
        if (raio == null || !RaioNaInterface(raio) || !alvosUiRV.TryGetValue(raio.Identifier, out var alvo)
            || Time.frameCount - alvo.quadro > 1 || alvo.alvo == null
            || alvo.alvo.GetComponentInParent<CardCenarioManager>() == null)
            return null;
        return alvo.alvo.GetComponentInParent<Button>();
    }

    internal void DiagnosticarRenderizacaoAoAndarRV(bool andando)
    {
        if (!diagnosticarApresentacaoRV) return;
        bool inicio = andando && !estavaAndandoRV;
        estavaAndandoRV = andando;
        if (!andando || (!inicio && Time.unscaledTime < proximaAmostraLocomocaoRV)) return;
        if (Time.unscaledTime + 2f < proximaAmostraLocomocaoRV) return;
        proximaAmostraLocomocaoRV = Time.unscaledTime + 3f;
        var displays = new List<XRDisplaySubsystem>();
        SubsystemManager.GetSubsystems(displays);
        foreach (var display in displays)
        {
            if (!display.running) continue;
            bool mediuQuedas = display.TryGetDroppedFrameCount(out int quedas);
            bool mediuApp = display.TryGetAppGPUTimeLastFrame(out float gpuApp);
            bool mediuCompositor = display.TryGetCompositorGPUTimeLastFrame(out float gpuCompositor);
            Debug.Log($"[RV/Render] quadro={Time.frameCount} delta={Time.unscaledDeltaTime * 1000f:F1} ms " +
                $"quedas={(mediuQuedas ? quedas : -1)} appGPU={(mediuApp ? gpuApp * 1000f : -1f):F1} ms " +
                $"compositorGPU={(mediuCompositor ? gpuCompositor * 1000f : -1f):F1} ms " +
                $"resolucaoDinamica={(OVRManager.instance != null && OVRManager.instance.enableDynamicResolution)}", this);
        }
    }

    private static void OcultarLinhaRV(LineRenderer feixe, LineRenderer ponto)
    {
        if (feixe != null) feixe.enabled = false;
        if (ponto != null) ponto.enabled = false;
    }

    private LineRenderer CriarLinhaRV(string nome, float espessura)
    {
        var objeto = new GameObject(nome);
        objeto.transform.SetParent(transform, false);
        var linha = objeto.AddComponent<LineRenderer>();
        linha.useWorldSpace = true;
        linha.sharedMaterial = materialRaioUIRV;
        linha.positionCount = 2;
        linha.widthMultiplier = espessura;
        linha.numCapVertices = 5;
        linha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        linha.receiveShadows = false;
        return linha;
    }

    internal void RegistrarImpactoAmbienteRV(bool direita, Ray raio, Vector3 impacto)
    {
        quadroImpactoAmbienteRV = Time.frameCount;
        impactoAmbienteDireitoRV = direita;
        raioAmbienteRV = raio;
        impactoAmbienteRV = impacto;
    }

    private void AtualizarVisualDaInterfaceRV(RayInteractor raio, bool direita, ref LineRenderer feixe, ref LineRenderer ponto)
    {
        bool acertouAmbiente = quadroImpactoAmbienteRV == Time.frameCount && impactoAmbienteDireitoRV == direita;
        bool controleAtivo = raio != null && raio.isActiveAndEnabled;
        bool acertouUI = controleAtivo && RaioNaInterface(raio) && raio.CollisionInfo.HasValue;
        bool dialogo = direita && BotaoConfiguracoes.AguardandoAvancoRV;
        bool painelInterativo = SelecaoDeCenarioAberta || BotaoConfiguracoes.DialogoSuspenso || dialogo;
        if (cameraCompartilhada == null || (!acertouAmbiente && !acertouUI && (!controleAtivo || !painelInterativo)))
        {
            OcultarLinhaRV(feixe, ponto);
            return;
        }
        if (materialRaioUIRV == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) return;
            materialRaioUIRV = new Material(shader) { color = new Color(.22f, .86f, 1f) };
        }
        if (feixe == null) feixe = CriarLinhaRV("Raio de interacao RV", .003f);
        if (ponto == null) ponto = CriarLinhaRV("Ponto de interacao RV", .013f);

        var trajeto = acertouAmbiente ? raioAmbienteRV : new Ray(raio.Origin, raio.Forward);
        Vector3 destino = trajeto.GetPoint(distanciaCanvasRV);
        if (acertouUI) destino = raio.CollisionInfo.Value.Point;
        else if (acertouAmbiente) destino = impactoAmbienteRV;
        else if (SelecaoDeCenarioAberta)
        {
            var painel = selecaoCenario.modalSelecaoCenario.transform;
            var plano = new Plane(painel.forward, painel.position);
            if (plano.Raycast(trajeto, out float distancia) && distancia <= distanciaCanvasRV * 2f)
                destino = trajeto.GetPoint(distancia);
        }

        destino -= trajeto.direction * .006f;
        feixe.enabled = true;
        feixe.SetPosition(0, trajeto.origin);
        feixe.SetPosition(1, destino);
        ponto.enabled = acertouUI || acertouAmbiente || dialogo;
        if (ponto.enabled)
        {
            Vector3 margem = cameraCompartilhada.transform.up * .0015f;
            ponto.SetPosition(0, destino - margem);
            ponto.SetPosition(1, destino + margem);
        }
    }

    private bool RaioDireitoNaInterface() => RaioNaInterface(raioDireito);

    private bool RaioNaInterface(RayInteractor raio)
    {
        if (raio == null || !raio.isActiveAndEnabled) return false;
        var alvo = raio.SelectedInteractable != null ? raio.SelectedInteractable : raio.Interactable;
        if (alvo == null || !alvo.TryGetComponent<PointableCanvas>(out var ponto))
            return false;
        foreach (var item in raiosModais)
            if (item.ponto == ponto)
                return item.painel != null && PermitePonteiro(item.painel);
        return false;
    }

    internal bool ObterRaioMetaRV(bool direito, out Ray raio)
    {
        var interator = direito ? raioDireito : raioEsquerdo;
        if (interator != null && interator.isActiveAndEnabled && interator.Forward.sqrMagnitude > 0.5f)
        {
            raio = new Ray(interator.Origin, interator.Forward);
            return true;
        }
        raio = default;
        return false;
    }

    internal bool InterfaceConsomeInteracaoVR =>
        ModoVR && (quadroInteracaoUi == Time.frameCount || RaioDireitoNaInterface() || RaioNaInterface(raioEsquerdo));

    public void AlternarModoUI()
    {
        DefinirModoUI(!uiMode);
    }

    public void AtivarModoUI()
    {
        DefinirModoUI(true);
    }

    public void DesativarModoUI()
    {
        DefinirModoUI(false);
    }

    public void DefinirModoUI(bool ativar)
    {
        uiMode = ativar;

        // Cursor só existe no fluxo desktop.
        if (!ModoVR)
        {
            bool cursorLivre = uiMode || SelecaoDeCenarioAberta || BotaoConfiguracoes.DialogoSuspenso;
            Cursor.lockState = cursorLivre
                ? CursorLockMode.None
                : CursorLockMode.Locked;

            Cursor.visible = cursorLivre;
        }
        InteracaoRestaurant.DiagnosticarChamadaCamera($"DefinirModoUI({ativar})");
    }
}


[System.Serializable]
internal struct PerfilConfortoRV
{
    [Min(0f)] public float anguloDeInicio;
    [Min(0f)] public float anguloDeParada;
    [Min(0f)] public float distanciaDeInicio;
    [Min(0f)] public float distanciaDeParada;
    [Min(0.1f)] public float resposta;

    public PerfilConfortoRV(float anguloInicio, float anguloParada, float distanciaInicio, float distanciaParada, float resposta)
    {
        anguloDeInicio = anguloInicio;
        anguloDeParada = anguloParada;
        distanciaDeInicio = distanciaInicio;
        distanciaDeParada = distanciaParada;
        this.resposta = resposta;
    }
}

internal sealed class PoseConfortavelRV
{
    private bool inicializada, seguindo;
    private Vector3 alvoPosicao;
    private Quaternion alvoRotacao;
    internal Vector3 Posicao { get; private set; }
    internal Quaternion Rotacao { get; private set; }

    internal void Reiniciar() => inicializada = seguindo = false;

    internal static Quaternion Horizontal(Quaternion rotacao)
    {
        Vector3 frente = Vector3.ProjectOnPlane(rotacao * Vector3.forward, Vector3.up);
        return Quaternion.LookRotation(frente.sqrMagnitude > 0.0001f
            ? frente : Vector3.Cross(rotacao * Vector3.right, Vector3.up), Vector3.up);
    }

    internal bool Atualizar(Vector3 posicao, Quaternion rotacao, PerfilConfortoRV perfil, bool congelar, float delta)
    {
        if (!inicializada || (posicao - Posicao).sqrMagnitude > 9f)
        {
            inicializada = true;
            seguindo = false;
            Posicao = alvoPosicao = posicao;
            Rotacao = alvoRotacao = rotacao;
            return true;
        }
        if (congelar) return false;
        float angulo = Quaternion.Angle(Rotacao, rotacao);
        float distancia = Vector3.Distance(Posicao, posicao);
        float limiarAngular = seguindo ? Mathf.Min(perfil.anguloDeParada, perfil.anguloDeInicio) : perfil.anguloDeInicio;
        float limiarPosicional = seguindo ? Mathf.Min(perfil.distanciaDeParada, perfil.distanciaDeInicio) : perfil.distanciaDeInicio;
        if (angulo > limiarAngular || distancia > limiarPosicional)
        {
            seguindo = true;
            alvoPosicao = posicao;
            alvoRotacao = rotacao;
        }
        else seguindo = false;

        if ((Posicao - alvoPosicao).sqrMagnitude < 0.000001f && Quaternion.Angle(Rotacao, alvoRotacao) < 0.05f)
            return false;
        float peso = 1f - Mathf.Exp(-Mathf.Max(0.1f, perfil.resposta) * delta);
        Posicao = Vector3.Lerp(Posicao, alvoPosicao, peso);
        Rotacao = Quaternion.Slerp(Rotacao, alvoRotacao, peso);
        return true;
    }
}
