using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class AuthenticationUIController : MonoBehaviour
{
    public static AuthenticationUIController Instance { get; private set; }
    [SerializeField] private string backendBaseUrl = "http://localhost:5000/";
    [SerializeField] private GameObject errorModal;
    [Tooltip("Texto do modal de erro em português.")]
    [SerializeField] private TMP_Text errorModalMessage;
    [Tooltip("Texto do modal de erro em inglês.")]
    [SerializeField] private TMP_Text errorModalMessageEnglish;

    [SerializeField] private GameObject loginPanel;
    [SerializeField] private GameObject registerPanel;
    [SerializeField] private GameObject loginLoading;
    [SerializeField] private GameObject registerLoading;
    [SerializeField] private TMP_InputField loginIdentityInput;
    [SerializeField] private TMP_InputField loginPasswordInput;
    [SerializeField] private Toggle rememberMeToggle;
    [SerializeField] private TMP_InputField registerUsernameInput;
    [SerializeField] private TMP_InputField registerEmailInput;
    [SerializeField] private TMP_InputField registerPasswordInput;
    [SerializeField] private TMP_InputField registerConfirmPasswordInput;
    [SerializeField] private TMP_Text loginStatusText;
    [SerializeField] private TMP_Text registerStatusText;
    [SerializeField] private Button loginButton;
    [SerializeField] private Button registerButton;
    [SerializeField] private Button openRegisterButton;
    [SerializeField] private Button openLoginButton;
    [SerializeField] private VRVirtualKeyboard virtualKeyboard;

    [SerializeField] private Button botaoEsqueciSenha;
    private RecuperacaoSenhaUI recuperacao;

    private AuthenticationManager ownedAuthenticationManager;
    private LoginController loginController;
    private RegisterController registerController;
    private SessionManager sessionManager;
    private ModoJogoManager modeManager;
    private bool referencesReady;
    private bool referencesBound;
    private bool initialized;
    private bool dependenciesInitializationAttempted;
    private bool requestInProgress;
    private CancellationTokenSource retornoCadastro;
    private bool isOpen;
    internal bool EstaAberta => isOpen && isActiveAndEnabled;
    private bool previousUiMode;
    private string missingReferenceDescription;

    public SessionManager Session
    {
        get { return sessionManager; }
    }

    public string BackendBaseUrl
    {
        get { return backendBaseUrl; }
    }

    private UnityAction loginClickHandler;
    private UnityAction registerClickHandler;
    private UnityAction openRegisterClickHandler;
    private UnityAction openLoginClickHandler;

    private void Awake()
    {
        Instance = this;
        recuperacao = new RecuperacaoSenhaUI(gameObject, () => ownedAuthenticationManager,
            OpenLogin, () => virtualKeyboard?.HideKeyboard());
        BindUiReferences();
        ResetarIndicadores();
        ConfigurarCamposDeSenha();
        ClearStatusMessages();
        BindButtonHandlers();
        botaoEsqueciSenha ??= VinculosModaisTcc.Filho<Button>(loginPanel, "BotaoEsqueciSenha");
        VinculosModaisTcc.Ligar(botaoEsqueciSenha, AbrirRecuperacaoSenha);
    }

    private void OnDestroy()
    {
        recuperacao?.Dispose();
        RemoveButtonHandlers();
        if (botaoEsqueciSenha != null) botaoEsqueciSenha.onClick.RemoveListener(AbrirRecuperacaoSenha);
        if (Instance == this)
            Instance = null;
        ownedAuthenticationManager?.Dispose();
    }

    private async void Start()
    {
        await InitializeAuthenticationAsync();
    }

    public void Initialize(
        LoginController loginController,
        RegisterController registerController,
        SessionManager sessionManager,
        ModoJogoManager modeManager)
    {
        BindUiReferences();
        BindButtonHandlers();

        if (!referencesReady)
        {
            throw new InvalidOperationException(
                "A hierarquia do prefab de autenticação está incompleta: " +
                missingReferenceDescription + ".");
        }

        if (initialized)
        {
            if (ReferenceEquals(this.loginController, loginController) &&
                ReferenceEquals(this.registerController, registerController) &&
                ReferenceEquals(this.sessionManager, sessionManager) &&
                ReferenceEquals(this.modeManager, modeManager))
            {
                return;
            }

            throw new InvalidOperationException(
                "AuthenticationUIController já foi inicializado com outras instâncias.");
        }

        this.loginController = loginController ??
                               throw new ArgumentNullException(nameof(loginController));
        this.registerController = registerController ??
                                  throw new ArgumentNullException(nameof(registerController));
        this.sessionManager = sessionManager ??
                              throw new ArgumentNullException(nameof(sessionManager));
        this.modeManager = modeManager;
        initialized = true;
    }

    public void AbrirRecuperacaoSenha()
    {
        if (requestInProgress || !EnsureOpen())
            return;

        if (recuperacao?.Abrir() != true)
        {
            VinculosModaisTcc.Texto(loginStatusText, "Recupera??o indispon?vel. Verifique a configura??o dos modais e do backend.");
            return;
        }
        virtualKeyboard.HideKeyboard();
        loginPasswordInput?.SetTextWithoutNotify("");
        loginPanel.SetActive(false);
        registerPanel.SetActive(false);
        HideErrorModal();
    }

    public void OpenLogin()
    {
        CancelarRetornoCadastro();
        recuperacao?.Limpar();
        if (!EnsureOpen())
        {
            return;
        }

        ResetarIndicadores();
        rememberMeToggle.SetIsOnWithoutNotify(false);
        VisibilidadeSenha.RestaurarOcultacao(loginPasswordInput);
        loginPanel.SetActive(true);
        registerPanel.SetActive(false);
        virtualKeyboard.HideKeyboard();
        ClearStatusMessages();
        HideErrorModal();
    }

    internal void ObterAcoesSecundariasDoLogin(TMP_InputField campo, out RectTransform cadastro,
        out RectTransform recuperacao)
    {
        bool noLogin = loginPanel != null && campo.transform.IsChildOf(loginPanel.transform);
        cadastro = noLogin && openRegisterButton != null ? openRegisterButton.transform as RectTransform : null;
        recuperacao = noLogin && botaoEsqueciSenha != null ? botaoEsqueciSenha.transform as RectTransform : null;
    }

    public void OpenRegister()
    {
        CancelarRetornoCadastro();
        recuperacao?.Limpar();
        if (!EnsureOpen())
        {
            return;
        }

        loginPanel.SetActive(false);
        ResetarIndicadores();
        VisibilidadeSenha.RestaurarOcultacao(registerPasswordInput);
        VisibilidadeSenha.RestaurarOcultacao(registerConfirmPasswordInput);
        registerPanel.SetActive(true);
        virtualKeyboard.HideKeyboard();
        ClearStatusMessages();
        HideErrorModal();
    }

    private void OnDisable()
    {
        if (modeManager != null) modeManager.DefinirEnquadramentoLogin(false);
        CancelarRetornoCadastro();
        recuperacao?.Limpar();
    }

    public void Close()
    {
        CancelarRetornoCadastro();
        ResetarIndicadores();
        recuperacao?.Limpar();
        HideErrorModal();
        if (virtualKeyboard != null)
        {
            virtualKeyboard.HideKeyboard();
        }

        if (isOpen && modeManager != null)
        {
            modeManager.DefinirModoUI(previousUiMode);
        }

        isOpen = false;
        gameObject.SetActive(false);
    }

    public async Task<AuthenticationResult<bool>> RestoreSessionAsync(
        CancellationToken cancellationToken = default(CancellationToken))
    {
        EnsureInitialized();

        AuthenticationResult<bool> result =
            await sessionManager.RestoreSessionAsync(cancellationToken);

        if (!result.IsSuccess)
        {
            OpenLogin();
            ShowAuthenticationError(
                loginStatusText,
                result.Error == null ? "Não foi possível restaurar a sessão." : result.Error.Message,
                GetEnglishErrorMessage(result.Error));
        }
        else if (result.Value)
        {
            if (!await AbrirJogoAutenticado())
                return AuthenticationResult<bool>.Failure(new AuthenticationError(
                    AuthenticationFailureType.Connection, "Não foi possível preparar o checkpoint."));
        }
        else
        {
            OpenLogin();
        }

        return result;
    }

    private async Task InitializeAuthenticationAsync()
    {
        try
        {
            if (!initialized)
            {
                InitializeOwnedDependencies();
            }

            if (EnsureOpen())
                await RestoreSessionAsync();
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Autenticação: falha ({exception.GetType().Name}).", this);
            if (referencesReady)
            {
                OpenLogin();
                ShowAuthenticationError(
                    loginStatusText,
                    "Não foi possível restaurar a sessão. Faça login novamente.",
                    "The session could not be restored. Please sign in again.");
            }
        }
    }

    private void InitializeOwnedDependencies()
    {
        if (dependenciesInitializationAttempted)
        {
            if (initialized)
            {
                return;
            }

            throw new InvalidOperationException(
                "A inicialização das dependências de autenticação já foi tentada.");
        }

        dependenciesInitializationAttempted = true;
        if (string.IsNullOrWhiteSpace(backendBaseUrl))
        {
            throw new InvalidOperationException(
                "Configure uma URL HTTP ou HTTPS válida no campo Backend Base Url.");
        }

        AuthenticationManager authentication = new AuthenticationManager(backendBaseUrl);
        try
        {
            var session = new SessionManager(
                authentication,
                new WindowsDpapiRefreshTokenStore());
            Initialize(
                new LoginController(session),
                new RegisterController(authentication),
                session,
                modeManager != null ? modeManager : ModoJogoManager.Instance);
            ownedAuthenticationManager = authentication;
        }
        catch
        {
            authentication.Dispose();
            throw;
        }
    }

    public void SetErrorModal(
        GameObject modal,
        TMP_Text portugueseMessageText = null,
        TMP_Text englishMessageText = null)
    {
        errorModal = modal;
        errorModalMessage = portugueseMessageText;
        errorModalMessageEnglish = englishMessageText;
    }

    private void LoginClicked()
    {
        if (requestInProgress)
        {
            return;
        }

        ObserveRequest(LoginAsync(), loginStatusText);
    }

    private async Task LoginAsync()
    {
        if (!EnsureInitializedFromButton())
        {
            return;
        }

        HideErrorModal();
        SetStatus(loginStatusText, "Entrando...");
        var tempo = System.Diagnostics.Stopwatch.StartNew();

        AuthenticationControllerResult result;
        try
        {
            var requisicao = loginController.LoginAsync(
                loginIdentityInput.text,
                loginPasswordInput.text,
                rememberMeToggle.isOn);
            SetRequestInProgress(true, requisicao.IsCompleted ? null : loginLoading);
            result = await requisicao;
        }
        finally
        {
            SetRequestInProgress(false, loginLoading);
            Debug.Log($"Autenticação: requisição e preparação da sessão em {tempo.ElapsedMilliseconds} ms.");
        }

        SetStatus(loginStatusText, result.Message);
        if (!result.IsSuccess || result.IsWarning)
        {
            ShowAuthenticationError(
                loginStatusText,
                result.Message,
                GetEnglishErrorMessage(result.Error));
            return;
        }

        await AbrirJogoAutenticado();
    }

    private async Task<bool> AbrirJogoAutenticado()
    {
        if (requestInProgress) return false;
        var tempo = System.Diagnostics.Stopwatch.StartNew();
        SetRequestInProgress(true);
        loginPanel.SetActive(false);
        virtualKeyboard.HideKeyboard();
        BloquearControleDoJogador();
        CheckpointJogo checkpoint = null;
        AvisoCompacto aviso = null;
        var resultado = CheckpointJogo.ResultadoConexao.Restauracao;
        try
        {
            aviso = AvisoCompacto.AbrirAutenticacao(gameObject, "Carregando progresso...");
            var (aberto, retomarDinamico) = await PrepararDinamico();
            if (aberto)
            {
                aviso?.Dispose();
                Close();
                if (retomarDinamico != null) _ = retomarDinamico();
                else modeManager?.DefinirModoUI(true);
                return true;
            }

            resultado = await CheckpointJogo.Conectar(this);
            if (resultado == CheckpointJogo.ResultadoConexao.Sucesso)
            {
                if (this == null) return false;
                checkpoint = CheckpointJogo.Instance;
                aviso?.Dispose();
                Close();
                if (checkpoint?.RetomadaInterna == true)
                    _ = checkpoint.ContinuarMarcoDepoisDoLogin();
                else if (checkpoint?.RetomouFase == true)
                    modeManager?.DefinirModoUI(true);
                else
                    FindAnyObjectByType<ModalBoasVindasGerenciador>(FindObjectsInactive.Include)
                        ?.AbrirModal(ModalBoasVindasGerenciador.TipoModal.BoasVindas);
                return true;
            }
        }
        catch (Exception exception)
        {
            resultado = CheckpointJogo.ResultadoConexao.Restauracao;
            CheckpointJogo.DiagnosticarFalha(checkpoint?.EtapaDiagnostico ?? "authenticated game opening", exception, this);
        }
        finally
        {
            aviso?.Dispose();
            if (this != null) SetRequestInProgress(false);
            Debug.Log($"Autenticação: preparação do checkpoint concluída em {tempo.ElapsedMilliseconds} ms.");
        }

        if (this == null || resultado == CheckpointJogo.ResultadoConexao.Cancelado || (checkpoint != null
            && (CheckpointJogo.Instance != checkpoint || !CheckpointJogo.PodeAvancar)))
            return false;

        checkpoint?.Descartar();
        var exercicio = FindAnyObjectByType<ModalExercicio>(FindObjectsInactive.Include);
        if (exercicio != null && exercicio.panel != null && exercicio.panel.activeSelf)
            exercicio.Fechar();
        SessaoCenario.Atual.Encerrar();
        DadosJogador.nivelUsuario = null;
        GameProgress.EstaEmDialogo = false;
        MissionManager.Instance?.EncerrarCenario();
        var boasVindas = FindAnyObjectByType<ModalBoasVindasGerenciador>(FindObjectsInactive.Include);
        if (boasVindas != null)
        {
            boasVindas.OcultarParaCheckpoint();
            boasVindas.modalBarraProgressao?.SetActive(false);
            boasVindas.crosshair?.SetActive(false);
        }
        FindAnyObjectByType<ModalFinalManager>(FindObjectsInactive.Include)?.LimparVisita();
        BloquearControleDoJogador();
        OpenLogin();
        modeManager?.DefinirModoUI(true);
        var (mensagem, ingles) = resultado switch
        {
            CheckpointJogo.ResultadoConexao.Conexao => (
                "Não foi possível conectar ao serviço de progresso. Tente entrar novamente.",
                "Could not connect to the progress service. Try signing in again."),
            CheckpointJogo.ResultadoConexao.Autenticacao => (
                "A sessão não pôde ser confirmada para carregar o progresso. Entre novamente.",
                "Your session could not be verified to load progress. Sign in again."),
            CheckpointJogo.ResultadoConexao.Validacao => (
                "Não foi possível validar um checkpoint seguro para esta conta.",
                "A safe checkpoint could not be validated for this account."),
            _ => ("O checkpoint foi encontrado, mas não foi possível restaurar o progresso.",
                "The checkpoint was found, but progress could not be restored.")
        };
        ShowAuthenticationError(loginStatusText, mensagem, ingles);
        return false;
    }

#if UNITY_EDITOR
    [SerializeField] private bool ativarPilotoVisitorCenterA1;
#endif

    internal async Task<bool> TentarSelecionarDinamico(string cenario)
    {
        if (CheckpointJogo.Instance == null) return false;
        var (aberto, _) = await PrepararDinamico(SessaoCenario.Id(cenario));
        return aberto;
    }

    private async Task<(bool Aberto, Func<Task> Retomar)> PrepararDinamico(int? escolha = null)
    {
        if (Session.AuthenticatedUserId is not int conta)
            throw new OperationCanceledException("Sessao encerrada.");
        using var prazo = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(45));
        var api = new CheckpointApi(BackendBaseUrl, Session, conta);
        var anterior = escolha.HasValue ? CheckpointJogo.Instance : null;

        Newtonsoft.Json.Linq.JObject dados = null;
        bool publicado = true;
        string admissao = null;
        if (!escolha.HasValue)
        {
            var arquivo = new CheckpointLocal(Application.persistentDataPath, conta, api.Ambiente);
            var local = await Task.Run(arquivo.Ler, prazo.Token);
            admissao = (string)local?.EventosDinamicos?.First?["admission"];
        }
#if UNITY_EDITOR
        if (admissao == null && ativarPilotoVisitorCenterA1 && new Uri(BackendBaseUrl).IsLoopback)
        {
            try
            {
                if (anterior != null) await anterior.ConfirmarSelecaoParaPiloto();
                dados = await api.LerPilotoDinamico(prazo.Token, escolha);
                publicado = false;
            }
            catch (CheckpointApiException erro) when (erro.Status == 404) { }
        }
#endif
        if (dados == null)
        {
            if (anterior != null && !anterior.RoteiroPublicadoDisponivel) return (false, null);
            try
            {
                dados = await api.AbrirDinamicoPublicado(prazo.Token, escolha, admissao);
                if (anterior != null)
                {
                    await anterior.ConfirmarSelecaoParaPiloto();
                    if (!anterior.CorrespondeSelecaoDinamica((long)dados["game"]["revision"]))
                        dados = await api.AbrirDinamicoPublicado(prazo.Token, escolha);
                }
            }
            catch (CheckpointApiException erro) when (erro.Status == 404 && admissao == null) { return (false, null); }
        }
        var selecao = FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include);
        var final = FindAnyObjectByType<ModalFinalManager>(FindObjectsInactive.Include);
        var manifesto = (Newtonsoft.Json.Linq.JObject)dados["manifest"];
        RoteiroDinamico.ValidarManifesto(manifesto, (string)dados["digest"]);
        int idCenario = (int)manifesto["scenario_id"];
        if (escolha.HasValue && escolha.Value != idCenario)
            throw new InvalidOperationException("Cenário do piloto diverge da seleção.");
        string cenario = CheckpointJogo.NomeCenario(idCenario);
        Func<Task> retomar = null;
        if (idCenario == 6 && FindAnyObjectByType<VisitorCenterNPC>(FindObjectsInactive.Include) is { } visitante && visitante != null)
            retomar = visitante.ExecutarPilotoComDiagnostico;
        if (idCenario == 4 && FindAnyObjectByType<RecepcionistHotelNPC>(FindObjectsInactive.Include) is { } recepcao && recepcao != null)
        {
            if (MissoesHotel.UsaCartao((string)manifesto["level"]) && !recepcao.TemCartaoDoRoteiroDinamico)
                throw new InvalidOperationException("Cartão do Hotel indisponível.");
            retomar = recepcao.RetomarPilotoHotel;
        }
        if (idCenario == 3 && FindAnyObjectByType<ClothingSellerNPC>(FindObjectsInactive.Include) is { } vendedor && vendedor != null)
            retomar = vendedor.RetomarPilotoLoja;
        if (idCenario == 7 && FindAnyObjectByType<RestaurantWaiterNPC>(FindObjectsInactive.Include) is { } garcom && garcom != null)
            retomar = garcom.RetomarPilotoRestaurant;
        if (idCenario == 1)
            retomar = RoteiroMarketDinamico.Retomar;
        if (idCenario == 5 && FindAnyObjectByType<FamiliaManager>(FindObjectsInactive.Include) is { } familia && familia != null)
            retomar = familia.RetomarPilotoHome;
        if (idCenario == 2)
            retomar = RoteiroAirportDinamico.Retomar;
        if (idCenario == 8)
            retomar = RoteiroCollegeDinamico.Retomar;
        bool atoresDisponiveis = idCenario switch
        {
            1 => TemComponente<ShelfNPC>() && TemComponente<BakeryNPC>() && TemComponente<CashierNPC>(),
            2 => TemComponente<AirportInfoNPC>() && TemComponente<checkinNPC>(),
            5 => TemComponente<motherNPC>() && TemComponente<fatherNPC>() && TemComponente<brotherNPC>(),
            7 => TemComponente<InteracaoRestaurant>() && TemComponente<RestaurantClient>(),
            8 => TemComponente<RecepcionistCollegeNPC>() && TemComponente<SecretaryCollegeNPC>(),
            _ => true
        };
        if (selecao == null || final == null || retomar == null || !atoresDisponiveis)
            throw new InvalidOperationException("O piloto requer a cena demo_city_night.");
        if (selecao.ObterPontoDestino(cenario) == null || MissionManager.Instance == null)
            throw new InvalidOperationException("O destino ou o gerenciador de missoes do cenario esta indisponivel.");
        string nivel = (string)manifesto["level"];
        var missoes = manifesto["missions"] as Newtonsoft.Json.Linq.JArray;
        if (missoes != null)
            _ = new CatalogoMissoes(missoes.ToObject<System.Collections.Generic.List<CatalogoMissoes.Definicao>>(),
                nivel, cenario);

        var restaurarSelecao = escolha.HasValue ? selecao.CapturarSelecaoParaPreparacao() : null;
        string nivelAnterior = DadosJogador.nivelUsuario;
        int visita = 0;
        try
        {
            DadosJogador.nivelUsuario = nivel;
            visita = SessaoCenario.Atual.Preparar(cenario, nivel);
            if (visita == 0) throw new InvalidOperationException("Ja existe uma visita ativa.");
            await selecao.PrepararEntradaCheckpoint(cenario, visita, prazo.Token, missoes);
            var checkpoint = await CheckpointDinamicoEditor.Abrir(BackendBaseUrl, Session,
                Guid.Parse((string)dados["visit_id"]), (long)dados["version"], (string)dados["digest"], prazo.Token,
                manifesto, dados, publicado, anterior);
            prazo.Token.ThrowIfCancellationRequested();
            if (Session.AuthenticatedUserId != conta) throw new OperationCanceledException();
            selecao.PosicionarEntradaCheckpoint(cenario);
            bool nova = checkpoint.Estado == null;
            if (nova)
            {
                if (!final.MostrarInicioCenario(cenario))
                    throw new InvalidOperationException("Introducao do roteiro indisponivel.");
            }
            else
            {
                if (!SessaoCenario.Atual.Iniciar(visita))
                    throw new InvalidOperationException("Nao foi possivel retomar a visita.");
                GerenciadorProgressao.Instance?.IniciarCenario();
                final.LiberarCenarioAtivo();
            }

            checkpoint.Ativar();
            anterior?.Descartar();
            Debug.Log($"[Roteiro {cenario} {nivel}] script_version_id={(long)dados["version"]}; retomada={!nova}.", this);
            return (true, nova ? null : retomar);
        }
        catch
        {
            if (visita != 0 && SessaoCenario.Atual.Corresponde(visita))
            {
                SessaoCenario.Atual.Encerrar();
                MissionManager.Instance?.EncerrarCenario();
                if (final != null) final.LimparVisita();
            }
            if (Session.AuthenticatedUserId == conta)
            {
                DadosJogador.nivelUsuario = nivelAnterior;
                restaurarSelecao?.Invoke();
            }
            throw;
        }
    }

    private static bool TemComponente<T>() where T : UnityEngine.Object =>
        FindAnyObjectByType<T>(FindObjectsInactive.Include) != null;

    internal async Task RestaurarDinamicoReconciliado()
    {
        var conta = Session.AuthenticatedUserId;
        SessaoCenario.Atual.Encerrar();
        GameProgress.EstaEmDialogo = false;
        await Task.Yield();
        if (this == null || conta == null || Session.AuthenticatedUserId != conta) return;

        BloquearControleDoJogador();
        foreach (var painel in FindObjectsByType<ModalExercicio>(FindObjectsInactive.Include))
            if (painel.panel != null && painel.panel.activeInHierarchy) painel.Fechar();
        foreach (var mesa in FindObjectsByType<InteracaoRestaurant>(FindObjectsInactive.Include))
            mesa.Encerrar();
        FindAnyObjectByType<ModalFinalManager>(FindObjectsInactive.Include)?.LimparVisita();
        MissionManager.Instance?.EncerrarCenario();
        try
        {
            var (aberto, retomar) = await PrepararDinamico();
            if (aberto && retomar != null)
                await retomar();
            else if (!aberto)
                throw new InvalidOperationException("O resultado foi salvo, mas a visita não está disponível para retomada.");
        }
        catch (Exception erro)
        {
            CheckpointJogo.DiagnosticarFalha("dynamic checkpoint reconciliation", erro, this);
            if (this != null && Session.AuthenticatedUserId == conta)
            {
                loginPanel.SetActive(true);
                SetRequestInProgress(false);
                ShowAuthenticationError(loginStatusText,
                    "O servidor confirmou o resultado. Entre novamente para retomar a visita.",
                    "Your result was saved. Sign in again to resume the visit.");
            }
        }
    }

    private static void BloquearControleDoJogador()
    {
        var jogador = FindAnyObjectByType<FirstPlayerController>();
        jogador?.PermitirOlharSemMover(false);
        jogador?.DesativarControle();
    }

    private void RegisterClicked()
    {
        if (requestInProgress || retornoCadastro != null)
        {
            return;
        }

        ObserveRequest(RegisterAsync(), registerStatusText);
    }

    private async Task RegisterAsync()
    {
        if (!EnsureInitializedFromButton())
        {
            return;
        }

        HideErrorModal();
        if (!string.Equals(
                registerPasswordInput.text,
                registerConfirmPasswordInput.text,
                StringComparison.Ordinal))
        {
            const string mismatchMessage = "As senhas informadas não coincidem.";
            SetStatus(registerStatusText, mismatchMessage);
            ShowAuthenticationError(
                registerStatusText,
                mismatchMessage,
                "The passwords do not match.");
            return;
        }

        SetStatus(registerStatusText, "Cadastrando...");

        AuthenticationControllerResult result;
        try
        {
            var requisicao = registerController.RegisterAsync(
                registerEmailInput.text,
                registerUsernameInput.text,
                registerPasswordInput.text);
            SetRequestInProgress(true, requisicao.IsCompleted ? null : registerLoading);
            result = await requisicao;
        }
        finally
        {
            SetRequestInProgress(false, registerLoading);
        }

        SetStatus(registerStatusText, result.Message);
        if (!result.IsSuccess || result.IsWarning)
        {
            ShowAuthenticationError(
                registerStatusText,
                result.Message,
                GetEnglishErrorMessage(result.Error));
            return;
        }

        if (!registerPanel.activeInHierarchy)
            return;

        using var retorno = new CancellationTokenSource();
        retornoCadastro = retorno;
        registerButton.interactable = false;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(5), retorno.Token);
            if (retornoCadastro == retorno && registerPanel.activeInHierarchy)
                OpenLogin();
        }
        catch (OperationCanceledException) when (retorno.IsCancellationRequested) { }
        finally
        {
            if (retornoCadastro == retorno)
                CancelarRetornoCadastro();
        }
    }

    private void CancelarRetornoCadastro()
    {
        var atual = retornoCadastro;
        retornoCadastro = null;
        atual?.Cancel();
        if (registerButton != null && !requestInProgress)
            registerButton.interactable = true;
    }

    private void ResetarIndicadores()
    {
        if (loginLoading != null) loginLoading.SetActive(false);
        if (registerLoading != null) registerLoading.SetActive(false);
    }

    private void ConfigurarCamposDeSenha()
    {
        foreach (var campo in new[] { loginPasswordInput, registerPasswordInput, registerConfirmPasswordInput })
            VisibilidadeSenha.Configurar(campo);
        foreach (var status in new[] { loginStatusText, registerStatusText })
            if (status != null)
            {
                status.fontSizeMax = Mathf.Min(status.fontSizeMax, status.fontSize);
                status.fontSizeMin = Mathf.Min(status.fontSizeMin, status.fontSizeMax);
                status.enableAutoSizing = true;
                status.textWrappingMode = TextWrappingModes.Normal;
                status.overflowMode = TextOverflowModes.Ellipsis;
            }
    }

    private bool EnsureOpen()
    {
        if (!referencesReady)
        {
            Debug.LogError(
                "Não foi possível abrir a autenticação: a hierarquia do prefab está incompleta.",
                this);
            return false;
        }

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        if (!isOpen)
        {
            if (modeManager == null)
            {
                Debug.LogError(
                    "AuthenticationUIController precisa receber o ModoJogoManager para alternar o modo de interação.",
                    this);
            }
            else
            {
                previousUiMode = modeManager.uiMode;
                modeManager.DefinirModoUI(true);
            }

            isOpen = true;
        }

        if (modeManager != null) modeManager.DefinirEnquadramentoLogin(true);
        return true;
    }

    private bool EnsureInitializedFromButton()
    {
        if (EnsureInitialized())
        {
            return true;
        }

        Debug.LogError(
            "AuthenticationUIController ainda não recebeu LoginController, RegisterController e SessionManager.",
            this);
        return false;
    }

    private bool EnsureInitialized()
    {
        return initialized;
    }

    private void ObserveRequest(Task request, TMP_Text statusText)
    {
        request.ContinueWith(
            completed =>
            {
                if (completed.IsFaulted)
                {
                    Exception exception = completed.Exception.Flatten().InnerExceptions[0];
                    Debug.LogWarning($"Autenticação: falha ({exception.GetType().Name}).", this);
                    ShowAuthenticationError(
                        statusText,
                        "Ocorreu um erro inesperado. Tente novamente.",
                        "An unexpected error occurred. Please try again.");
                }
                else if (completed.IsCanceled)
                {
                    ShowAuthenticationError(
                        statusText,
                        "A operação foi cancelada.",
                        "The operation was canceled.");
                }
            },
            TaskScheduler.FromCurrentSynchronizationContext());
    }

    private void BindUiReferences()
    {
        if (referencesBound)
        {
            return;
        }

        referencesBound = true;
        registerLoading ??= VinculosModaisTcc.Filho<LoadingSpinner>(registerPanel, "RegisterLoading")?.gameObject;
        virtualKeyboard ??= VinculosModaisTcc.Painel(gameObject, "VirtualKeyboard")?.GetComponent<VRVirtualKeyboard>();
        var missingReferences = new List<string>();
        AddMissing(missingReferences, loginPanel, "LoginPanel");
        AddMissing(missingReferences, registerPanel, "RegisterPanel");
        AddMissing(missingReferences, loginLoading, "LoginLoading");
        AddMissing(missingReferences, registerLoading, "RegisterLoading");
        AddMissing(missingReferences, loginIdentityInput, "LoginIdentityInput");
        AddMissing(missingReferences, loginPasswordInput, "LoginPasswordInput");
        AddMissing(missingReferences, rememberMeToggle, "RememberMeToggle");
        AddMissing(missingReferences, registerUsernameInput, "RegisterUsernameInput");
        AddMissing(missingReferences, registerEmailInput, "RegisterEmailInput");
        AddMissing(missingReferences, registerPasswordInput, "RegisterPasswordInput");
        AddMissing(missingReferences, registerConfirmPasswordInput, "RegisterConfirmPasswordInput");
        AddMissing(missingReferences, loginStatusText, "LoginStatusText");
        AddMissing(missingReferences, registerStatusText, "RegisterStatusText");
        AddMissing(missingReferences, loginButton, "LoginButton");
        AddMissing(missingReferences, registerButton, "RegisterButton");
        AddMissing(missingReferences, openRegisterButton, "OpenRegisterButton");
        AddMissing(missingReferences, openLoginButton, "OpenLoginButton");
        AddMissing(missingReferences, virtualKeyboard, "VRVirtualKeyboard");

        referencesReady = missingReferences.Count == 0;
        missingReferenceDescription = string.Join(", ", missingReferences);
        if (!referencesReady)
        {
            Debug.LogError(
                "Atribua estas referências no Inspector do AuthenticationUIController: " +
                missingReferenceDescription + ".",
                this);
            return;
        }

        var camposTeclado = new List<TMP_InputField>
        {
            loginIdentityInput, loginPasswordInput, registerUsernameInput, registerEmailInput,
            registerPasswordInput, registerConfirmPasswordInput
        };
        if (recuperacao != null) camposTeclado.AddRange(recuperacao.Campos);
        virtualKeyboard.SetAllowedFields(camposTeclado.ToArray());
    }

    private void BindButtonHandlers()
    {
        if (!referencesReady || loginClickHandler != null)
        {
            return;
        }

        loginClickHandler = LoginClicked;
        registerClickHandler = RegisterClicked;
        openRegisterClickHandler = OpenRegister;
        openLoginClickHandler = OpenLogin;
        loginButton.onClick.AddListener(loginClickHandler);
        registerButton.onClick.AddListener(registerClickHandler);
        openRegisterButton.onClick.AddListener(openRegisterClickHandler);
        openLoginButton.onClick.AddListener(openLoginClickHandler);
    }

    private void RemoveButtonHandlers()
    {
        if (loginButton != null && loginClickHandler != null)
        {
            loginButton.onClick.RemoveListener(loginClickHandler);
        }

        if (registerButton != null && registerClickHandler != null)
        {
            registerButton.onClick.RemoveListener(registerClickHandler);
        }

        if (openRegisterButton != null && openRegisterClickHandler != null)
        {
            openRegisterButton.onClick.RemoveListener(openRegisterClickHandler);
        }

        if (openLoginButton != null && openLoginClickHandler != null)
        {
            openLoginButton.onClick.RemoveListener(openLoginClickHandler);
        }
    }

    private void SetRequestInProgress(bool value, GameObject loadingIndicator = null)
    {
        requestInProgress = value;
        ResetarIndicadores();
        if (value && loadingIndicator != null && loadingIndicator.transform.parent != null
            && loadingIndicator.transform.parent.gameObject.activeInHierarchy)
            loadingIndicator.SetActive(true);
        loginButton.interactable = !value;
        registerButton.interactable = !value;
        openRegisterButton.interactable = !value;
        openLoginButton.interactable = !value;
    }

    private void ShowAuthenticationError(
        TMP_Text statusText,
        string portugueseMessage,
        string englishMessage)
    {
        string visiblePortugueseMessage = string.IsNullOrWhiteSpace(portugueseMessage)
            ? "Ocorreu um erro inesperado. Tente novamente."
            : portugueseMessage;
        SetStatus(statusText, visiblePortugueseMessage);
        HideErrorModal();
    }

    private static string GetEnglishErrorMessage(AuthenticationError error)
    {
        if (error == null)
        {
            return "An unexpected error occurred. Please try again.";
        }

        switch (error.Type)
        {
            case AuthenticationFailureType.Validation:
                switch (error.Message)
                {
                    case "Informe seu e-mail ou nome de usuário.":
                        return "Please enter your email or username.";
                    case "Informe sua senha.":
                        return "Please enter your password.";
                    case "Informe seu e-mail.":
                        return "Please enter your email.";
                    case "Informe seu nome de usuário.":
                        return "Please enter your username.";
                    case "Informe um e-mail válido.":
                        return "Please enter a valid email address.";
                    case "A senha deve conter pelo menos 8 caracteres.":
                        return "Your password must be at least 8 characters long.";
                    default:
                        return "Please check the information you entered.";
                }
            case AuthenticationFailureType.InvalidCredentials:
                return "The email/username or password is incorrect.";
            case AuthenticationFailureType.InvalidSession:
                return "Your session has expired. Please sign in again.";
            case AuthenticationFailureType.Connection:
                return "Could not connect to the server. Check your connection and try again.";
            case AuthenticationFailureType.Http:
                return error.StatusCode == System.Net.HttpStatusCode.Conflict
                    ? "This email or username is already registered."
                    : "The request could not be completed.";
            case AuthenticationFailureType.Server:
                return "The server is temporarily unavailable. Please try again later.";
            case AuthenticationFailureType.UnexpectedResponse:
                return "The server returned an unexpected response.";
            case AuthenticationFailureType.Storage:
                return "The session could not be securely stored or restored on this device.";
            case AuthenticationFailureType.RegistrationCleanup:
                return "Your account was created, but the temporary session could not be closed. Do not submit the registration again; try signing in.";
            default:
                return "An unexpected error occurred. Please try again.";
        }
    }

    private void HideErrorModal()
    {
        if (errorModal != null)
        {
            AvisoCompacto.EncerrarNoPainel(errorModal);
            errorModal.SetActive(false);
        }
    }

    private void ClearStatusMessages()
    {
        SetStatus(loginStatusText, string.Empty);
        SetStatus(registerStatusText, string.Empty);
    }

    private static void SetStatus(TMP_Text text, string value)
    {
        if (text != null)
        {
            text.text = value ?? string.Empty;
        }
    }

    private static void AddMissing<T>(ICollection<string> missing, T reference, string name)
        where T : UnityEngine.Object
    {
        if (reference == null)
        {
            missing.Add(name);
        }
    }

}
