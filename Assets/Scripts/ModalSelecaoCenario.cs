// using UnityEngine;

// public class ModalSelecaoCenario : MonoBehaviour
// {
//     public Transform player;
//     public Transform pontoHome;
//     public Transform pontoMarket;
//     public Transform pontoCollege;
//     public Transform pontoHotel;
//     public Transform pontoAirport;
//     public Transform pontoRestaurant;
//     public Transform pontoInfoCenter;

//     private CardCenarioManager[] cardsCenarios;

//     public ModalFinalManager modalFinalManager;

//     public GameObject modalSelecaoCenario;

//     void Awake()
//     {
//         cardsCenarios = GetComponentsInChildren<CardCenarioManager>(true);
//     }

//     private void OnEnable()
//     {
//         if (GerenciadorProgressao.Instance == null)
//         {
//             Debug.LogWarning(
//                 "GerenciadorProgressao ainda não está disponível. " +
//                 "Os cards serão atualizados quando o modal for aberto novamente."
//             );

//             return;
//         }

//         AtualizarCards();
//     }

//     // Mostra somente os cenários permitidos.
//     public void AtualizarCards()
//     {
//         if (cardsCenarios == null)
//         {
//             cardsCenarios =
//                 GetComponentsInChildren<CardCenarioManager>(true);
//         }

//         Debug.Log(
//             "MODAL EXECUTOU. INSTANCE: " +
//             (GerenciadorProgressao.Instance != null
//                 ? GerenciadorProgressao.Instance.gameObject.name
//                 : "NULL")
//         );
//         GerenciadorProgressao gerenciador =
//             GerenciadorProgressao.Instance;

//         if (gerenciador == null)
//         {
//             Debug.LogError(
//                 "GerenciadorProgressao não encontrado."
//             );
//             return;
//         }

//         foreach (CardCenarioManager card in cardsCenarios)
//         {
//             if (card == null)
//                 continue;

//             bool permitido =
//                 gerenciador.PodeSelecionarCenario(
//                     card.nomeCenario
//                 );

//             card.gameObject.SetActive(permitido);
//         }
//     }

//     public void SelecionarCenario(string cenario)
//     {
//         GerenciadorProgressao gerenciador =
//             GerenciadorProgressao.Instance;

//         if (gerenciador == null)
//         {
//             Debug.LogError(
//                 "GerenciadorProgressao não encontrado."
//             );
//             return;
//         }

//         // Valida novamente antes de iniciar o cenário.
//         if (!gerenciador.PodeSelecionarCenario(cenario))
//         {
//             Debug.LogWarning(
//                 "Não é permitido escolher este cenário: " +
//                 cenario
//             );

//             AtualizarCards();
//             return;
//         }

//         if (player == null)
//         {
//             Debug.LogError(
//                 "O Transform do jogador não foi associado."
//             );
//             return;
//         }

//         //logica para transportar o usuário para o cenario selecionado
//         if(cenario == "Home")
//             player.position = pontoHome.position;
//         else if(cenario == "Market")
//             player.position = pontoMarket.position;
//         else if(cenario == "College")
//             player.position = pontoCollege.position;
//         else if(cenario == "Hotel")
//             player.position = pontoHotel.position;
//          else if(cenario == "Airport")
//             player.position = pontoAirport.position;
//         else if(cenario == "Restaurant")
//             player.position = pontoRestaurant.position;
//         else if(cenario == "Visitor Center")
//             player.position = pontoInfoCenter.position;
        
//         // Registra somente quando a escolha é válida e o destino está configurado.
//         gerenciador.RegistrarCenarioEscolhido(cenario);
//         modalFinalManager.MostrarInicioCenario(cenario);

//         modalSelecaoCenario.SetActive(false);
//     }
// }

using System;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

public class ModalSelecaoCenario : MonoBehaviour
{
    [Header("Jogador")]
    [Tooltip("No modo VR, associe este campo ao objeto raiz do XR Origin.")]
    public Transform player;

    [Header("Pontos de destino")]
    public Transform pontoHome;
    public Transform pontoMarket;
    public Transform pontoCollege;
    public Transform pontoHotel;
    public Transform pontoAirport;
    public Transform pontoRestaurant;
    public Transform pontoInfoCenter;
    public Transform pontoClothingStore;

    private CardCenarioManager[] cardsCenarios;

    [Header("Modais")]
    public ModalFinalManager modalFinalManager;
    public GameObject modalSelecaoCenario;

    internal bool SelecaoAberta => isActiveAndEnabled && modalSelecaoCenario != null
        && modalSelecaoCenario.activeInHierarchy;

    internal bool EntradaAberta => isActiveAndEnabled
        || (modalFinalManager != null && modalFinalManager.IntroducaoAberta);

    internal bool EntradaBloqueiaLocomocaoRV => SelecaoAberta || preparando
        || (modalFinalManager != null && modalFinalManager.IntroducaoAberta);

    private bool preparando;
    private bool selecaoInterrompida;
    private ScrollRect rolagem;
    private TMP_Text titulo;
    private string tituloOriginal;
    private Vector2 ancoraMinContentVR, ancoraMaxContentVR, pivoContentVR;
    private Vector2 posicaoContentVR, tamanhoContentVR, tamanhoScrollVR;
    private bool layoutDesktop;
    private static readonly string[] NiveisLivres = { "A1", "A1-A2", "A2", "A2-B1", "B1" };
    private TMP_Dropdown seletorNivelLivre;
    private bool espacoNivelReservado;
    private const float EspacoSeletorNivel = 64f;
    private bool layoutRV;
    private Vector2 ancoraMinPainelRV, ancoraMaxPainelRV, pivoPainelRV, tamanhoPainelRV;
    private Vector3 posicaoPainelRV, escalaPainelRV;
    private Vector2 ancoraMinCardsRV, ancoraMaxCardsRV, pivoCardsRV, tamanhoCardsRV, posicaoCardsRV;

    [SerializeField] private bool usarRoteiroVersionadoPiloto;

    private bool ModoVR => XRSettings.isDeviceActive;

    void Awake()
    {
        cardsCenarios = GetComponentsInChildren<CardCenarioManager>(true);
        titulo = transform.Find("Text (TMP)")?.GetComponent<TMP_Text>();
        tituloOriginal = titulo != null ? titulo.text : null;
    }

    private void OnEnable()
    {
        if (player != null && player.TryGetComponent<FirstPlayerController>(out var controlador))
        {
            controlador.PermitirOlharSemMover(false);
            controlador.DesativarControle();
        }

        if (GerenciadorProgressao.Instance == null)
        {
            Debug.LogWarning(
                "GerenciadorProgressao ainda não está disponível. " +
                "Os cards serão atualizados quando o modal for aberto novamente."
            );

            return;
        }

        AtualizarSeletorNivelLivre();
        AtualizarCards();
        MostrarStatus(tituloOriginal);
        if (layoutDesktop)
            VoltarAoTopo();
        CheckpointJogo.Instance?.Selecionando();
    }

    private void AtualizarSeletorNivelLivre()
    {
        bool livre = GerenciadorProgressao.Instance?.ModoLivre == true;
        if (livre && seletorNivelLivre == null)
        {
            var admin = FindAnyObjectByType<ModalGerenciarExercicios>(FindObjectsInactive.Include);
            TMP_Dropdown modelo = null;
            if (admin != null)
                foreach (var seletor in admin.GetComponentsInChildren<TMP_Dropdown>(true))
                    if (seletor.name == "DropdownNivel")
                    {
                        modelo = seletor;
                        break;
                    }

            if (modelo == null)
            {
                Debug.LogError("Modo livre: modelo DropdownNivel nao encontrado.", this);
                return;
            }

            seletorNivelLivre = Instantiate(modelo, transform, false);
            seletorNivelLivre.name = "DropdownNivelLivre";
            seletorNivelLivre.interactable = true;
            seletorNivelLivre.onValueChanged = new TMP_Dropdown.DropdownEvent();
            seletorNivelLivre.ClearOptions();
            seletorNivelLivre.AddOptions(new System.Collections.Generic.List<string>(NiveisLivres));
            var area = (RectTransform)seletorNivelLivre.transform;
            area.anchorMin = area.anchorMax = area.pivot = Vector2.one * 0.5f;
            area.sizeDelta = new Vector2(220f, 38f);
            area.anchoredPosition3D = new Vector3(0f, 182f, 0f);
            area.localRotation = Quaternion.identity;
            area.localScale = Vector3.one;
            area.SetAsLastSibling();
            seletorNivelLivre.onValueChanged.AddListener(SelecionarNivelLivre);
        }

        if (seletorNivelLivre == null) return;
        seletorNivelLivre.gameObject.SetActive(livre);
        if (livre) SincronizarNivelLivre();
        ReservarEspacoNivel(livre);
    }

    private void SelecionarNivelLivre(int indice)
    {
        if (!preparando && indice >= 0 && indice < NiveisLivres.Length
            && GerenciadorProgressao.Instance?.EscolherNivelLivre(NiveisLivres[indice]) == true)
            AtualizarCards();
        SincronizarNivelLivre();
    }

    private void SincronizarNivelLivre()
    {
        int indice = Array.IndexOf(NiveisLivres, DadosJogador.nivelUsuario);
        seletorNivelLivre.SetValueWithoutNotify(Mathf.Max(0, indice));
    }

    private void ReservarEspacoNivel(bool reservar)
    {
        if (espacoNivelReservado == reservar) return;
        if (rolagem == null) rolagem = GetComponentInChildren<ScrollRect>(true);
        if (rolagem == null) return;
        var area = (RectTransform)rolagem.transform;
        float delta = reservar ? EspacoSeletorNivel : -EspacoSeletorNivel;
        area.sizeDelta -= Vector2.up * delta;
        area.anchoredPosition -= Vector2.up * (delta / 2f);
        espacoNivelReservado = reservar;
    }

    internal void RolarListaRV(float delta)
    {
        if (rolagem == null || !rolagem.isActiveAndEnabled) return;
        rolagem.StopMovement();
        rolagem.verticalNormalizedPosition = Mathf.Clamp01(rolagem.verticalNormalizedPosition + delta);
    }

    internal void DefinirLayoutRV(bool ativo)
    {
        if (layoutRV == ativo || transform is not RectTransform painel) return;
        if (rolagem == null) rolagem = GetComponentInChildren<ScrollRect>(true);
        if (rolagem == null || rolagem.content == null) return;
        bool reservarNivel = espacoNivelReservado;
        ReservarEspacoNivel(false);
        var cards = rolagem.content;
        if (ativo)
        {
            DefinirLayoutDesktop(false);
            ancoraMinPainelRV = painel.anchorMin;
            ancoraMaxPainelRV = painel.anchorMax;
            pivoPainelRV = painel.pivot;
            tamanhoPainelRV = painel.sizeDelta;
            posicaoPainelRV = painel.anchoredPosition3D;
            escalaPainelRV = painel.localScale;
            painel.anchorMin = painel.anchorMax = painel.pivot = Vector2.one * 0.5f;
            painel.sizeDelta = new Vector2(1080f, 560f);
            painel.anchoredPosition3D = new Vector3(0f, 0f, posicaoPainelRV.z);
            painel.localScale = escalaPainelRV * 0.74f;
            ancoraMinCardsRV = cards.anchorMin;
            ancoraMaxCardsRV = cards.anchorMax;
            pivoCardsRV = cards.pivot;
            tamanhoCardsRV = cards.sizeDelta;
            posicaoCardsRV = cards.anchoredPosition;
            cards.anchorMin = new Vector2(0f, 1f);
            cards.anchorMax = Vector2.one;
            cards.pivot = new Vector2(0.5f, 1f);
            cards.sizeDelta = new Vector2(-44f, tamanhoCardsRV.y);
            cards.anchoredPosition = new Vector2(0f, posicaoCardsRV.y);
        }
        else
        {
            painel.anchorMin = ancoraMinPainelRV;
            painel.anchorMax = ancoraMaxPainelRV;
            painel.pivot = pivoPainelRV;
            painel.sizeDelta = tamanhoPainelRV;
            painel.anchoredPosition3D = posicaoPainelRV;
            painel.localScale = escalaPainelRV;
            cards.anchorMin = ancoraMinCardsRV;
            cards.anchorMax = ancoraMaxCardsRV;
            cards.pivot = pivoCardsRV;
            cards.sizeDelta = tamanhoCardsRV;
            cards.anchoredPosition = posicaoCardsRV;
        }
        layoutRV = ativo;
        ReservarEspacoNivel(reservarNivel);
    }

    internal void DefinirLayoutDesktop(bool desktop)
    {
        if (desktop) DefinirLayoutRV(false);
        rolagem ??= GetComponentInChildren<ScrollRect>(true);
        if (rolagem == null || rolagem.content == null || layoutDesktop == desktop)
            return;

        bool reservarNivel = espacoNivelReservado;
        ReservarEspacoNivel(false);
        var painel = (RectTransform)rolagem.transform;
        var content = rolagem.content;
        if (desktop)
        {
            ancoraMinContentVR = content.anchorMin;
            ancoraMaxContentVR = content.anchorMax;
            pivoContentVR = content.pivot;
            posicaoContentVR = content.anchoredPosition;
            tamanhoContentVR = content.sizeDelta;
            tamanhoScrollVR = painel.sizeDelta;
            painel.sizeDelta = new Vector2(1008f, 460f);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, tamanhoContentVR.y);
            content.anchoredPosition = Vector2.zero;
            if (isActiveAndEnabled)
                VoltarAoTopo();
        }
        else
        {
            painel.sizeDelta = tamanhoScrollVR;
            content.anchorMin = ancoraMinContentVR;
            content.anchorMax = ancoraMaxContentVR;
            content.pivot = pivoContentVR;
            content.sizeDelta = tamanhoContentVR;
            content.anchoredPosition = posicaoContentVR;
        }
        layoutDesktop = desktop;
        ReservarEspacoNivel(reservarNivel);
    }

    private void VoltarAoTopo()
    {
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(rolagem.content);
        rolagem.StopMovement();
        rolagem.verticalNormalizedPosition = 1f;
    }

    private void OnDisable()
    {
        // An old download must not open an introduction after leaving selection.
        if (preparando)
            selecaoInterrompida = true;
    }

    private void MostrarStatus(string mensagem)
    {
        if (titulo != null)
            titulo.text = mensagem;
    }

    // Mostra somente os cenários permitidos.
    public void AtualizarCards()
    {
        if (cardsCenarios == null)
        {
            cardsCenarios = GetComponentsInChildren<CardCenarioManager>(true);
        }

        Debug.Log(
            "MODAL EXECUTOU. INSTANCE: " +
            (GerenciadorProgressao.Instance != null
                ? GerenciadorProgressao.Instance.gameObject.name
                : "NULL")
        );

        GerenciadorProgressao gerenciador = GerenciadorProgressao.Instance;

        if (gerenciador == null)
        {
            Debug.LogError("GerenciadorProgressao não encontrado.");
            return;
        }

        foreach (CardCenarioManager card in cardsCenarios)
        {
            if (card == null)
                continue;

            bool permitido = gerenciador.PodeSelecionarCenario(card.nomeCenario);
            card.gameObject.SetActive(permitido);
        }
    }

    public async void SelecionarCenario(string cenario) => await PrepararCenarioSelecionado(cenario);

    internal async Task PrepararCenarioSelecionado(string cenario)
    {
        if (preparando || !isActiveAndEnabled || !CheckpointJogo.PodeAvancar)
            return;
        GerenciadorProgressao gerenciador = GerenciadorProgressao.Instance;

        if (gerenciador == null)
        {
            Debug.LogError("GerenciadorProgressao não encontrado.");
            MostrarStatus("Could not prepare the scenario. Try again.");
            return;
        }

        // Valida novamente antes de iniciar o cenário.
        if (!gerenciador.PodeSelecionarCenario(cenario))
        {
            Debug.LogWarning("Não é permitido escolher este cenário: " + cenario);
            AtualizarCards();
            MostrarStatus("Scenario unavailable. Choose another scenario.");
            return;
        }

        if (player == null)
        {
            Debug.LogError("O Transform do jogador não foi associado.");
            MostrarStatus("Scenario unavailable. Choose another scenario.");
            return;
        }

        Transform destino = ObterPontoDestino(cenario);

        if (destino == null)
        {
            Debug.LogError(
                "O ponto de destino do cenário '" + cenario +
                "' não foi associado ou o cenário não possui um destino configurado."
            );
            MostrarStatus("Scenario unavailable. Choose another scenario.");
            return;
        }

        // No VR, player deve ser a raiz do XR Origin.
        // Assim, o rig inteiro é deslocado e a posição local da câmera
        // (altura e deslocamento do headset) é preservada.
        if (modalFinalManager == null || MissionManager.Instance == null || modalSelecaoCenario == null)
        {
            Debug.LogError("A seleção requer ModalFinalManager, MissionManager e o painel de seleção.");
            MostrarStatus("Could not open the scenario. Try again.");
            return;
        }

        var sessao = SessaoCenario.Atual;
        if ((cenario is "Visitor Center" or "Hotel" or "Clothing Store" or "College" or "Airport" or "Home" or "Market" or "Restaurant") && AuthenticationUIController.Instance is { } auth)
        {
            preparando = true;
            try { if (await auth.TentarSelecionarDinamico(cenario)) return; }
            catch (Exception erro)
            {
                CheckpointJogo.DiagnosticarFalha("dynamic scenario selection", erro, this);
                MostrarStatus("Could not open the scenario. Try again.");
                return;
            }
            finally { preparando = false; }
        }

        int visita = sessao.Preparar(cenario, DadosJogador.nivelUsuario);
        if (visita == 0)
        {
            MostrarStatus("Could not prepare the scenario. Try again.");
            return;
        }

        preparando = true;
        selecaoInterrompida = false;
        MissionManager missoes = MissionManager.Instance;
        bool entradaConfirmada = false;
        Vector3? posicaoAnterior = null;
        try
        {
            MostrarStatus("Preparing scenario…");
            if (usarRoteiroVersionadoPiloto && CheckpointJogo.Instance != null)
                await CheckpointJogo.Instance.PrepararRoteiroInicial(visita);
            else if (cenario == "Visitor Center" && sessao.Nivel == "A1")
                Debug.Log($"[Checkpoint] Visitor Center/A1: roteiro legado, " +
                    (usarRoteiroVersionadoPiloto ? "gerenciador de checkpoint indispon?vel." : "piloto desativado."), this);
            if (!sessao.Corresponde(visita)) return;
            await missoes.PrepararCatalogoAsync(cenario);
            if (this == null || selecaoInterrompida || !isActiveAndEnabled || !CheckpointJogo.PodeAvancar
                || !sessao.Corresponde(visita))
                return;

            if (player == null || destino == null || modalFinalManager == null
                || modalSelecaoCenario == null || MissionManager.Instance != missoes)
                throw new InvalidOperationException("Uma referência da entrada deixou de estar disponível.");

            posicaoAnterior = player.position;
            TransportarJogador(destino.position);
            if (!modalFinalManager.MostrarInicioCenario(cenario))
                throw new InvalidOperationException("A introdução do cenário não está ativa na hierarquia.");

            CheckpointJogo.Instance?.Entrada(cenario);
            entradaConfirmada = true;
            modalSelecaoCenario.SetActive(false);
        }
        catch (Exception erro)
        {
            Debug.LogException(erro, this);
        }
        finally
        {
            preparando = false;
            if (!entradaConfirmada && sessao.Corresponde(visita))
            {
                sessao.Encerrar();
                if (missoes != null && MissionManager.Instance == missoes)
                    missoes.EncerrarCenario();
                if (this != null)
                {
                    if (modalFinalManager != null)
                        modalFinalManager.LimparVisita();
                    if (posicaoAnterior.HasValue && player != null)
                        TransportarJogador(posicaoAnterior.Value);
                    MostrarStatus("Could not open the scenario. Try again.");
                }
            }
        }
    }

    internal void PosicionarEntradaCheckpoint(string cenario)
    {
        Transform destino = ObterPontoDestino(cenario);
        if (player == null || destino == null)
            throw new InvalidOperationException("Entrada do cenário não está configurada.");
        if (ModoJogoManager.Instance != null)
            ModoJogoManager.Instance.PrepararDestinoDoCheckpoint();
        TransportarJogador(destino.position);
    }

    internal bool PosicionarJuntoAoNpcCheckpoint(InteracaoNPC npc)
    {
        if (player == null || npc == null || !player.TryGetComponent<CharacterController>(out var controle))
            return false;

        Vector3 origem = npc.transform.position;
        Vector3 frente = Vector3.ProjectOnPlane(player.position - origem, Vector3.up).normalized;
        if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
        Vector3 escala = player.lossyScale;
        float raio = controle.radius * Mathf.Max(Mathf.Abs(escala.x), Mathf.Abs(escala.z));
        float altura = Mathf.Max(2f * raio, controle.height * Mathf.Abs(escala.y));
        Vector3 centro = player.TransformVector(controle.center);
        Vector3 foco = npc.AlvoDaFalaRetomada;

        foreach (float distancia in new[] { 1.8f, 2.5f })
        foreach (float angulo in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f })
        {
            Vector3 candidato = origem + Quaternion.AngleAxis(angulo, Vector3.up) * frente * distancia;
            if (!Physics.Raycast(candidato + Vector3.up * 0.8f, Vector3.down, out var piso, 2.8f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || piso.normal.y < 0.65f
                || piso.transform.IsChildOf(npc.transform) || piso.transform.IsChildOf(player))
                continue;

            Vector3 sola = piso.point + Vector3.up * 0.06f;
            var colisoes = Physics.OverlapCapsule(sola + Vector3.up * raio, sola + Vector3.up * (altura - raio),
                raio, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (System.Array.Exists(colisoes, c => !c.transform.IsChildOf(player))) continue;

            Vector3 olhos = sola + Vector3.up * (altura * 0.85f);
            if (System.Array.Exists(Physics.RaycastAll(olhos, (foco - olhos).normalized, Vector3.Distance(olhos, foco),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore),
                h => !h.transform.IsChildOf(npc.transform) && !h.transform.IsChildOf(player)))
                continue;

            TransportarJogador(sola + Vector3.up * (altura * 0.5f) - centro);
            return true;
        }

        Debug.LogWarning($"Checkpoint: não foi encontrado um ponto livre próximo de {npc.name}.", npc);
        return false;
    }

    private float PitchDaCamera() =>
        !ModoVR && player.TryGetComponent<FirstPlayerController>(out var controle) && controle.playerCamera != null
            ? Mathf.Clamp(Mathf.DeltaAngle(0f, controle.playerCamera.localEulerAngles.x), -89f, 89f) : 0f;

    internal string ResumirPoseJogador() => player == null ? "jogador indispon?vel"
        : FormattableString.Invariant($"position={player.position.ToString("F4")}; yaw={player.eulerAngles.y:F4}; pitch={PitchDaCamera():F4}");

    internal bool CapturarPoseSegura(out Vector3 posicao, out float yaw, out float pitch,
        Action<string> diagnostico = null)
    {
        posicao = Vector3.zero;
        yaw = pitch = 0f;
        diagnostico?.Invoke($"pose lida: {ResumirPoseJogador()}");
        if (player == null) return false;
        yaw = player.eulerAngles.y;
        if (!AjustarPoseAoPiso(player.position, yaw, out posicao, diagnostico)) return false;
        pitch = PitchDaCamera();
        return true;
    }

    internal bool RestaurarPoseSegura(Vector3 posicao, float yaw, float pitch, Action<string> diagnostico = null)
    {
        if (!AjustarPoseAoPiso(posicao, yaw, out var destino, diagnostico)) return false;
        TransportarJogador(destino);
        player.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (!ModoVR && player.TryGetComponent<FirstPlayerController>(out var controle) && controle.playerCamera != null)
        {
            controle.playerCamera.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            controle.SincronizarRotacaoInterna();
        }
        return true;
    }

    internal bool RestaurarPertoDaReferencia(Transform referencia, Action<string> diagnostico = null)
    {
        float yaw = referencia.eulerAngles.y;
        if (RestaurarPoseSegura(referencia.position, yaw, 0f, diagnostico)) return true;
        foreach (var deslocamento in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            if (RestaurarPoseSegura(referencia.position + deslocamento, yaw, 0f, diagnostico)) return true;
        return false;
    }

    private bool AjustarPoseAoPiso(Vector3 posicao, float yaw, out Vector3 ajustada, Action<string> diagnostico)
    {
        ajustada = posicao;
        bool Rejeitar(string motivo)
        {
            diagnostico?.Invoke($"pose rejeitada: {motivo}; posi??o={posicao.ToString("F4")}");
            return false;
        }
        if (player == null || !player.TryGetComponent<CharacterController>(out var controle))
            return Rejeitar("jogador ou CharacterController indispon?vel");
        Vector3 escala = player.lossyScale;
        float raio = controle.radius * Mathf.Max(Mathf.Abs(escala.x), Mathf.Abs(escala.z));
        float altura = Mathf.Max(2f * raio, controle.height * Mathf.Abs(escala.y));
        Vector3 centro = Quaternion.Euler(0f, yaw, 0f) * Vector3.Scale(controle.center, escala);
        Vector3 sola = posicao + centro - Vector3.up * (altura * 0.5f);
        var pisos = Physics.RaycastAll(sola + Vector3.up * 0.25f, Vector3.down, 0.85f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Array.Sort(pisos, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var piso in pisos)
        {
            if (piso.transform.IsChildOf(player)) continue;
            if (piso.normal.y < 0.65f)
                return Rejeitar($"piso inclinado: {piso.collider.name}, normal.y={piso.normal.y:F3}");
            var baseSegura = piso.point + Vector3.up * 0.04f;
            var obstaculos = Physics.OverlapCapsule(baseSegura + Vector3.up * raio,
                baseSegura + Vector3.up * (altura - raio), raio,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var bloqueio = Array.Find(obstaculos, c => !c.transform.IsChildOf(player));
            if (bloqueio != null)
                return Rejeitar($"c?psula obstru?da por {bloqueio.name}; piso={piso.collider.name}");
            ajustada = posicao + Vector3.up * (baseSegura.y - sola.y);
            return true;
        }
        return Rejeitar($"sem piso na faixa do raycast; sola estimada={sola.ToString("F4")}");
    }

    internal Action CapturarSelecaoParaPreparacao()
    {
        var destinoOriginal = player.position;
        var orientacaoOriginal = player.rotation;
        bool selecaoVisivel = modalSelecaoCenario != null && modalSelecaoCenario.activeSelf;
        return () =>
        {
            if (this == null || player == null) return;
            TransportarJogador(destinoOriginal);
            player.rotation = orientacaoOriginal;
            if (modalSelecaoCenario != null) modalSelecaoCenario.SetActive(selecaoVisivel);
            if (selecaoVisivel)
            {
                AtualizarCards();
                ModoJogoManager.Instance?.DefinirModoUI(true);
            }
        };
    }

    internal async Task PrepararEntradaCheckpoint(string cenario, int visita, CancellationToken ct,
        Newtonsoft.Json.Linq.JArray missoesFixadas = null)
    {
        var missoes = MissionManager.Instance;
        if (missoes == null)
            throw new InvalidOperationException("Gerenciador de missões indisponível.");

        await missoes.PrepararCatalogoAsync(cenario, missoesFixadas);
        ct.ThrowIfCancellationRequested();
        if (this == null || !SessaoCenario.Atual.Corresponde(visita))
            throw new OperationCanceledException();

        if (modalSelecaoCenario != null)
            modalSelecaoCenario.SetActive(false);
    }

    internal Transform ObterPontoDestino(string cenario)
    {
        switch (cenario)
        {
            case "Home":
                return pontoHome;
            case "Market":
                return pontoMarket;
            case "College":
                return pontoCollege;
            case "Hotel":
                return pontoHotel;
            case "Airport":
                return pontoAirport;
            case "Restaurant":
                return pontoRestaurant;
            case MissoesVisitorCenter.Cenario:
                return pontoInfoCenter;
            case MissoesClothingStore.Cenario:
                return pontoClothingStore;
            default:
                Debug.LogWarning("Cenário sem ponto de destino configurado: " + cenario);
                return null;
        }
    }

    private void TransportarJogador(Vector3 posicaoDestino)
    {
        CharacterController characterController =
            player.GetComponent<CharacterController>();

        bool controladorEstavaAtivo =
            characterController != null && characterController.enabled;

        // Evita que o CharacterController bloqueie ou corrija
        // o reposicionamento instantâneo do jogador.
        if (controladorEstavaAtivo)
            characterController.enabled = false;

        player.position = posicaoDestino;

        if (controladorEstavaAtivo)
            characterController.enabled = true;

        if (ModoVR)
        {
            Debug.Log("Jogador transportado no modo VR: " + posicaoDestino);
        }
        else
        {
            Debug.Log("Jogador transportado no modo desktop: " + posicaoDestino);
        }
    }
}
