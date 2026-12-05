// using System.Collections.Generic;
// using System.Threading.Tasks;
// using UnityEngine;
// using UnityEngine.Networking;
// using System.IO;
// using TMPro;
// using System;

// public class RestaurantClient : InteracaoNPC
// {
//     string nivelAtual;
//     string cumprimento;
//     int horaAtual = DateTime.Now.Hour;
//     List<string> dialogoAtual;
//     private AudioSource audioSource;
//     private BackendManager backendManager;
//     public ModalExercicio modalExercicio;
//     public GameObject modalLegenda;
//     public TextMeshProUGUI textoPularDialogo;
//     public ExercicioBase exAtual;
//     [SerializeField] private RestaurantWaiterNPC garcom; //ARRASTAR NO INSPECTOR O GARÇOM DPS

//     [System.NonSerialized] public List<ExercicioBase> exerciciosCompletarFrase;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosCriarFrases;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosSpeaking;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosAlternativas;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosWriting;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosAssociacao;

//     public string idNpcParaVoz = "recepcionistHotel";

//     protected override void Start()
//     {
//         base.Start();
//         nivelAtual = DadosJogador.nivelUsuario;
//         nomeExibicaoLegenda = "Restaurant Client";
//         exerciciosCompletarFrase = GarantirListaExercicios(exerciciosCompletarFrase);
//         exerciciosCriarFrases = GarantirListaExercicios(exerciciosCriarFrases);
//         exerciciosSpeaking = GarantirListaExercicios(exerciciosSpeaking);
//         exerciciosAlternativas = GarantirListaExercicios(exerciciosAlternativas);
//         exerciciosWriting = GarantirListaExercicios(exerciciosWriting);
//         exerciciosAssociacao = GarantirListaExercicios(exerciciosAssociacao);
//     }

//     private void InicializarConteudosPorNivel()
//     {
//         exerciciosCompletarFrase.Clear();
//         exerciciosCriarFrases.Clear();
//         exerciciosSpeaking.Clear();
//         exerciciosAlternativas.Clear();
//         exerciciosWriting.Clear();
//         exerciciosAssociacao.Clear();

//             dialogoAtual = new List<string>()
//             {
//                 "Hi. Is this your first time here?",
//                 "Have you tried the food here before?",
//                 "I come here almost every week. I really like the burgers, and the portions are generous, too.",
//                 "Yes, it’s delicious. The fries are great, too."
//             };

//         exerciciosSpeaking.Add(
//             new ExercicioSpeaking()
//             {
//                 enunciado = "Respond to the customer’s question by sharing your experience and how you feel about the place",
//                 opcoesFala = new List<string>()
//                 {
//                     "Yes, I ordered a hamburger and it’s already arriving \n",
//                     "No, I’d like to pay by card\n",
//                     "Yes, it is. I’m enjoying the atmosphere\n"
//                 },
//                 respostaCorreta = 2
//             }
//         ); 

//         exerciciosSpeaking.Add(
//             new ExercicioSpeaking()
//             {
//                 enunciado = "Respond to the customer’s question by explaining whether you have tried the restaurant’s food before",
//                 opcoesFala = new List<string>()
//                 {
//                     "No, I haven't, but I'm looking forward to it\n",
//                     "Yes, I’d like to book a table for two, please\n",
//                     "Could I have the bill, please? I'd like to pay before leaving\n"
//                 },
//                 respostaCorreta = 0
//             }
//         ); 

//         exerciciosCriarFrases.Add(
//                 new ExercicioBlocos()
//                 {
//                     enunciado= "Arrange the words to form the correct sentence in english: Não, obrigado. Você diria que vale a pena experimentar o hambúrguer?",
//                     blocosPalavras = new List<string>
//                     {
//                         "trying",
//                         "hamburger",
//                         "you",
//                         "worth",
//                         "Would",
//                         "delicious",
//                         "the",
//                         "say",
//                         "is",
//                         "it",
//                         "a",
//                         "be",
//                         "the",
//                         "enjoy",
//                         "try"
//                     },
//                     respostaCorreta = "Would you say the hamburger is worth trying?\n"
//                 }
//             );
//     }

//     private TipoExercicio ObterTipoExercicio(ExercicioBase exercicio)
//     {
//         if (exercicio is ExercicioSpeaking)
//             return TipoExercicio.Speaking;
//         if (exercicio is ExercicioAlternativas)
//             return TipoExercicio.Alternativas;
//         if (exercicio is ExercicioBlocos)
//             return TipoExercicio.Blocos;
//         if (exercicio is ExercicioCompletarFrase)
//             return TipoExercicio.CompletarFrase;
//         if (exercicio is ExercicioWriting)
//             return TipoExercicio.Writing;
//         if (exercicio is ExercicioAssociacao)
//             return TipoExercicio.Associacao;

//         throw new InvalidOperationException("Tipo de exercício não suportado: " + exercicio.GetType().Name);
//     }

//     protected override async Task IniciarInteracao()
//     {
//         GameProgress.EstaEmDialogo = true;
//         nivelAtual = DadosJogador.nivelUsuario;
//         InicializarConteudosPorNivel();

//         await interacaoUnica();

//         // A missão é criada pelo garçom antes de aguardar esta conversa.
//         MissionManager.ConcluirMissaoNPC("rest_b1_cliente");

//         // Desativa o estado quando a conversa acabar completamente!
//         garcom.FinalizarConversaComCliente();
//         GameProgress.EstaEmDialogo = false;

//         //MissionManager.Instance.ConcluirMissao("finalizar_compra");

//         if (modalLegenda != null)
//             modalLegenda.SetActive(false);

//         if (textoPularDialogo != null)
//             textoPularDialogo.gameObject.SetActive(false);

//         GameProgress.EstaEmDialogo = false;

//         LiberarControlePlayer();
//     }

//     private async Task interacaoUnica()
//     {
//         int i = 0;

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);//

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual); //

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosCriarFrases[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual); //

//         await PlayAudioETexto(i++);
//     }

//     public async Task AbrirExercicio(TipoExercicio tipo, ExercicioBase ex)
//     {
//         //Debug.Log("Abrindo exercício: " + tipo);

//         ModalLegenda legenda = modalLegenda.GetComponent<ModalLegenda>();

//         if (modalLegenda != null)
//         {
//             modalLegenda.SetActive(false);
//         }

//         await EntrarModoExercicio();

//         Cursor.lockState = CursorLockMode.None;
//         Cursor.visible = true;

//         modalExercicio.Abrir(tipo, ex, this);

//         if (legenda != null) 
//         {
//             legenda.AjustarPosicaoPeloEstadoDoJogo(); 
//         }

//         while (!modalExercicio.exercicioFinalizado)
//         {
//             await Task.Yield();
//         }

//         if (modalLegenda != null)
//         {
//             modalLegenda.SetActive(false);
//         }

//         await SairModoExercicio();

//         // ✨ Volta a prender o mouse após terminar o exercício (se o diálogo geral não tiver acabado)
//         Cursor.lockState = CursorLockMode.Locked;
//         Cursor.visible = false;

//         if (legenda != null)
//         {
//             legenda.AjustarPosicaoPeloEstadoDoJogo();
//         }
//     }

//     private async Task PlayAudioETexto(int i)
//     {
//         ultimaFraseDita = dialogoAtual[i];
//         // 1. PASSANDO O ID DO NPC JUNTO COM O TEXTO PARA O BACKEND
//         byte[] audioBytes = await backendManager.GerarAudio(dialogoAtual[i], idNpcParaVoz);
        
//         if (audioBytes != null && audioBytes.Length > 0)
//         {
//             //Debug.Log($"Áudio recebido! Tamanho: {audioBytes.Length} bytes");
//             string caminho = Path.Combine(Application.persistentDataPath, "audio_temp.wav");
//             File.WriteAllBytes(caminho, audioBytes);
            
//             UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip("file://" + caminho, AudioType.WAV);
//             var operation = www.SendWebRequest();
            
//             while (!operation.isDone)
//                 await Task.Yield();

//             AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
//             audioSource.clip = clip;

//             if (textoPularDialogo != null)
//                 textoPularDialogo.gameObject.SetActive(false);

//             modalLegenda.GetComponent<ModalLegenda>().MostrarLegenda(nomeExibicaoLegenda, dialogoAtual[i]);
//             audioSource.Play();
//             while (audioSource.isPlaying)
//             {
//                 await Task.Yield();
//             }

//             if (textoPularDialogo != null)
//             {
//                 textoPularDialogo.gameObject.SetActive(true);

//                 Cursor.lockState = CursorLockMode.None;
//                 Cursor.visible = true;
//             }

//             await Task.Yield();

//             bool clicou = false;
//             while (!clicou)
//             {
//                 if (Input.GetMouseButtonDown(0)) 
//                 {
//                     clicou = true; 
//                 }
//                 else
//                 {
//                     await Task.Yield(); 
//                 }
//             }


//             if (textoPularDialogo != null)
//             {
//                 textoPularDialogo.gameObject.SetActive(false);
//             }

//             if (modalLegenda != null)
//             {
//                 modalLegenda.SetActive(false);
//             }
            
//             while (Input.GetMouseButton(0))
//             {
//                 await Task.Yield();
//             }
//         }
//         else
//         {
//             Debug.LogError("O servidor retornou um array de bytes vazio.");
//             modalLegenda.GetComponent<ModalLegenda>().MostrarLegenda(nomeExibicaoLegenda, dialogoAtual[i]);
//         }
//     }

//     public override async Task FalarFraseCustomizada(string textoParaFalar)
//     {
//         if (string.IsNullOrEmpty(textoParaFalar)) return;

//         byte[] audioBytes = await backendManager.GerarAudio(textoParaFalar, idNpcParaVoz);
        
//         if (audioBytes != null && audioBytes.Length > 0)
//         {
//             string caminho = Path.Combine(Application.persistentDataPath, "audio_temp_custom.wav");
//             File.WriteAllBytes(caminho, audioBytes);
            
//             UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip("file://" + caminho, AudioType.WAV);
//             var operation = www.SendWebRequest();
            
//             while (!operation.isDone)
//                 await Task.Yield();

//             AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
//             audioSource.clip = clip;
//             if (modalLegenda != null)
//             {
//                 modalLegenda.SetActive(true);

//                 if (textoPularDialogo != null)
//                     textoPularDialogo.gameObject.SetActive(false);

//                 modalLegenda.GetComponent<ModalLegenda>()
//                     .MostrarLegenda(nomeExibicaoLegenda, textoParaFalar);
//             }
            
//             audioSource.Play();
            
//             while (audioSource.isPlaying)
//             {
//                 await Task.Yield();
//             }

//             if (modalLegenda != null)
//             {
//                 modalLegenda.SetActive(false);
//             }
//         }
//     }
// }

using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using System.IO;
using TMPro;
using System;
using System.Linq;

public class RestaurantClient : InteracaoNPC, IRoteiroNpcCheckpoint
{
    string nivelAtual;
    string cumprimento;
    int horaAtual = DateTime.Now.Hour;
    List<string> dialogoAtual;
    private const string NpcKey = MissoesRestaurant.Cliente;
    private int ultimaVisita;
    private int VisitaAtual => MissionManager.Instance?.VisitaRestaurant ?? 0;

    protected override bool PermitirReinteracaoAposConclusao =>
        VisitaAtual != 0 && VisitaAtual != ultimaVisita;
    private ExerciseLoadResult catalogoExercicios;
    public ModalExercicio modalExercicio;
    public GameObject modalLegenda;
    public TextMeshProUGUI textoPularDialogo;
    public ExercicioBase exAtual;
    [SerializeField] private RestaurantWaiterNPC garcom; //ARRASTAR NO INSPECTOR O GARÇOM DPS

    [System.NonSerialized] public List<ExercicioBase> exerciciosCompletarFrase;
    [System.NonSerialized] public List<ExercicioBase> exerciciosCriarFrases;
    [System.NonSerialized] public List<ExercicioBase> exerciciosSpeaking;
    [System.NonSerialized] public List<ExercicioBase> exerciciosAlternativas;
    [System.NonSerialized] public List<ExercicioBase> exerciciosWriting;
    [System.NonSerialized] public List<ExercicioBase> exerciciosAssociacao;

    private const string idNpcParaVoz = "restaurantClient";

    protected override void Start()
    {
        base.Start();
        orientacaoDoModelo = CorrecaoDeOrientacaoImportada();
        _ = PrepararModeloInterativo();
        if (audioSourceComum == null)
        {
            audioSourceComum = gameObject.AddComponent<AudioSource>();
            audioSourceComum.playOnAwake = false;
        }

        nivelAtual = DadosJogador.nivelUsuario;
        nomeExibicaoLegenda = "Restaurant Client";
        exerciciosCompletarFrase = GarantirListaExercicios(exerciciosCompletarFrase);
        exerciciosCriarFrases = GarantirListaExercicios(exerciciosCriarFrases);
        exerciciosSpeaking = GarantirListaExercicios(exerciciosSpeaking);
        exerciciosAlternativas = GarantirListaExercicios(exerciciosAlternativas);
        exerciciosWriting = GarantirListaExercicios(exerciciosWriting);
        exerciciosAssociacao = GarantirListaExercicios(exerciciosAssociacao);
    }

    private Avatar avatarDoGlb;
    private Quaternion orientacaoDoModelo = Quaternion.identity;

    private async Task PrepararModeloInterativo()
    {
        await ConfigurarPoseSentada();
        if (this == null || !isActiveAndEnabled) return;

        var malhas = GetComponentsInChildren<SkinnedMeshRenderer>();
        if (TryGetComponent<DestacarObjeto>(out var destaque))
        {
            foreach (var malha in malhas)
            {
                if (malha.sharedMesh == null) continue;
                if (!malha.TryGetComponent<Outline>(out var contorno))
                    contorno = malha.gameObject.AddComponent<Outline>();
                contorno.OutlineColor = Color.yellow;
            }
            destaque.RecarregarContornos();
        }

        // O collider original é uma caixa unitária no pivô de um GLB escalado.
        // Use o tronco na pose sentada como alvo, sem mudar o Transform do cliente.
        if (!TryGetComponent<BoxCollider>(out var alvo)) return;
        var ossos = GetComponentsInChildren<Transform>();
        Transform Osso(string nome) => Array.Find(ossos,
            t => t.name.StartsWith(nome + "_", StringComparison.OrdinalIgnoreCase));
        var peito = Osso("Spine_02");
        var cabeca = Osso("Head");
        var ombroEsquerdo = Osso("LeftArm");
        var ombroDireito = Osso("RightArm");
        if (peito == null || cabeca == null || ombroEsquerdo == null || ombroDireito == null) return;

        float largura = Vector3.Distance(ombroEsquerdo.position, ombroDireito.position);
        if (largura < 0.05f) return;
        var caixa = new Bounds(peito.position, Vector3.zero);
        caixa.Encapsulate(cabeca.position);
        caixa.Encapsulate(ombroEsquerdo.position);
        caixa.Encapsulate(ombroDireito.position);
        caixa.Expand(new Vector3(largura * 0.6f, largura * 0.8f, largura * 0.6f));
        var local = new Bounds(transform.InverseTransformPoint(caixa.center), Vector3.zero);
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            var canto = caixa.center + Vector3.Scale(caixa.extents, new Vector3(x, y, z));
            local.Encapsulate(transform.InverseTransformPoint(canto));
        }
        alvo.center = local.center;
        alvo.size = local.size;
    }

    protected override Quaternion RotacaoDoModeloNaDirecao(Vector3 direcao) =>
        base.RotacaoDoModeloNaDirecao(-direcao) * orientacaoDoModelo;

    private void OnDestroy()
    {
        if (avatarDoGlb != null) Destroy(avatarDoGlb);
    }

    private async Task ConfigurarPoseSentada()
    {
        if (!TryGetComponent<Animator>(out var animator) || animator == null) return;
        var ossos = GetComponentsInChildren<Transform>(true);
        Transform Osso(string nome) => Array.Find(ossos, t => t.name.StartsWith(nome + "_", StringComparison.OrdinalIgnoreCase));
        var mapa = new (string humano, string modelo)[]
        {
            ("Hips", "Hips"), ("Spine", "Spine_01"), ("Chest", "Spine_02"), ("Neck", "Neck"), ("Head", "Head"),
            ("LeftUpperLeg", "LeftUpLeg"), ("LeftLowerLeg", "LeftLeg"), ("LeftFoot", "LeftFoot"),
            ("RightUpperLeg", "RightUpLeg"), ("RightLowerLeg", "RightLeg"), ("RightFoot", "RightFoot"),
            ("LeftShoulder", "LeftClavicle"), ("LeftUpperArm", "LeftArm"), ("LeftLowerArm", "LeftForeArm"), ("LeftHand", "LeftHand"),
            ("RightShoulder", "RightClavicle"), ("RightUpperArm", "RightArm"), ("RightLowerArm", "RightForeArm"), ("RightHand", "RightHand")
        };
        var humanos = new List<HumanBone>();
        foreach (var (humano, modelo) in mapa)
        {
            var osso = Osso(modelo);
            if (osso != null)
                humanos.Add(new HumanBone { humanName = humano, boneName = osso.name, limit = new HumanLimit { useDefaultValues = true } });
        }

        var quadril = Osso("Hips");
        var coxaEsquerda = Osso("LeftUpLeg");
        var coxaDireita = Osso("RightUpLeg");
        var joelhoEsquerdo = Osso("LeftLeg");
        var joelhoDireito = Osso("RightLeg");
        var peEsquerdo = Osso("LeftFoot");
        var peDireito = Osso("RightFoot");
        if (humanos.Count != mapa.Length || quadril == null || coxaEsquerda == null || coxaDireita == null
            || joelhoEsquerdo == null || joelhoDireito == null || peEsquerdo == null || peDireito == null)
            return;

        var poseOriginal = ossos.Select(t => (t.localPosition, t.localRotation, t.localScale)).ToArray();
        var descricao = new HumanDescription
        {
            human = humanos.ToArray(),
            skeleton = ossos.Select(t => new SkeletonBone {
                name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale
            }).ToArray(),
            upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
            armStretch = 0.05f, legStretch = 0.05f
        };
        animator.applyRootMotion = false;
        try { avatarDoGlb = AvatarBuilder.BuildHumanAvatar(gameObject, descricao); }
        catch (InvalidOperationException erro) { Debug.LogWarning(erro.Message, this); }
        string motivo = "o Avatar Humanoid do GLB não foi validado";
        if (avatarDoGlb != null && avatarDoGlb.isValid && avatarDoGlb.isHuman && animator.runtimeAnimatorController != null)
        {
            animator.avatar = avatarDoGlb;
            animator.Rebind();
            int estadoSentado = Animator.StringToHash("Base Layer.Sitting Idle");
            if (animator.HasState(0, estadoSentado))
            {
                animator.Play(estadoSentado, 0, 0f);
                // Rebind e Update(0) podem expor a pose de repouso antes da avaliação real do clip.
                float limite = Time.unscaledTime + 1f;
                do
                {
                    await Awaitable.NextFrameAsync();
                    if (this == null || animator == null || !isActiveAndEnabled) return;
                    var estado = animator.GetCurrentAnimatorStateInfo(0);
                    if (estado.fullPathHash == estadoSentado && estado.normalizedTime > 0f
                        && Mathf.Abs(Vector3.Dot((joelhoEsquerdo.position - coxaEsquerda.position).normalized, Vector3.up)) < 0.65f)
                        return;
                }
                while (Time.unscaledTime < limite);
                motivo = "Sitting Idle não produziu uma pose sentada no Avatar do GLB";
            }
            else motivo = "o Animator Controller não contém Base Layer.Sitting Idle";
        }

        // O GLB continua usando a malha, os ossos e os materiais originais se o retargeting rejeitar a pose.
        Debug.LogWarning($"Restaurant Client: {motivo}. Aplicando pose sentada nos ossos originais.", this);
        animator.enabled = false;
        for (int i = 0; i < ossos.Length; i++)
        {
            var (posicao, rotacao, escala) = poseOriginal[i];
            ossos[i].SetLocalPositionAndRotation(posicao, rotacao);
            ossos[i].localScale = escala;
        }
        var lateral = Vector3.ProjectOnPlane(coxaDireita.position - coxaEsquerda.position, Vector3.up);
        if (lateral.sqrMagnitude < 0.0001f) return;
        var frente = Vector3.Cross(lateral, Vector3.up).normalized;
        float alturaCoxas = Vector3.Dot((coxaEsquerda.position + coxaDireita.position
            - joelhoEsquerdo.position - joelhoDireito.position) * 0.5f, Vector3.up);
        quadril.position -= Vector3.up * Mathf.Max(0f, alturaCoxas);
        DobrarPerna(coxaEsquerda, joelhoEsquerdo, peEsquerdo, frente);
        DobrarPerna(coxaDireita, joelhoDireito, peDireito, frente);
        ApoiarBraco(Osso("LeftArm"), Osso("LeftForeArm"), Osso("LeftHand"), coxaEsquerda, joelhoEsquerdo);
        ApoiarBraco(Osso("RightArm"), Osso("RightForeArm"), Osso("RightHand"), coxaDireita, joelhoDireito);
    }

    private static void ApoiarBraco(Transform braco, Transform antebraco, Transform mao, Transform coxa, Transform joelho)
    {
        if (braco == null || antebraco == null || mao == null) return;
        Vector3 ombro = braco.position;
        Vector3 alvo = Vector3.Lerp(coxa.position, joelho.position, 0.72f);
        float superior = Vector3.Distance(ombro, antebraco.position);
        float inferior = Vector3.Distance(antebraco.position, mao.position);
        alvo += Vector3.up * (superior * 0.18f);
        Vector3 direcao = (alvo - ombro).normalized;
        float distancia = Mathf.Clamp(Vector3.Distance(ombro, alvo),
            Mathf.Abs(superior - inferior) + 0.001f, superior + inferior - 0.001f);
        Vector3 paraBaixo = Vector3.ProjectOnPlane(Vector3.down, direcao).normalized;
        float projecao = (distancia * distancia + superior * superior - inferior * inferior) / (2f * distancia);
        float dobra = Mathf.Sqrt(Mathf.Max(0f, superior * superior - projecao * projecao));
        Vector3 cotovelo = ombro + direcao * projecao + paraBaixo * dobra;
        braco.rotation = Quaternion.FromToRotation(antebraco.position - ombro, cotovelo - ombro) * braco.rotation;
        antebraco.rotation = Quaternion.FromToRotation(mao.position - antebraco.position, alvo - antebraco.position)
            * antebraco.rotation;
    }

    private static void DobrarPerna(Transform coxa, Transform joelho, Transform pe, Vector3 frente)
    {
        var rotacaoPe = pe.rotation;
        coxa.rotation = Quaternion.FromToRotation(joelho.position - coxa.position, frente) * coxa.rotation;
        joelho.rotation = Quaternion.FromToRotation(pe.position - joelho.position, Vector3.down) * joelho.rotation;
        pe.rotation = rotacaoPe;
    }

    private void InicializarConteudosPorNivel(ConteudoRoteiro descricao = null, string nivelDescricao = null)
    {
        string nivelAtual = nivelDescricao ?? this.nivelAtual;
        var dialogoAtual = this.dialogoAtual;
        var exerciciosCompletarFrase = descricao?.exerciciosCompletarFrase ?? this.exerciciosCompletarFrase;
        var exerciciosCriarFrases = descricao?.exerciciosCriarFrases ?? this.exerciciosCriarFrases;
        var exerciciosSpeaking = descricao?.exerciciosSpeaking ?? this.exerciciosSpeaking;
        var exerciciosAlternativas = descricao?.exerciciosAlternativas ?? this.exerciciosAlternativas;
        var exerciciosWriting = descricao?.exerciciosWriting ?? this.exerciciosWriting;
        var exerciciosAssociacao = descricao?.exerciciosAssociacao ?? this.exerciciosAssociacao;

        exerciciosCompletarFrase.Clear();
        exerciciosCriarFrases.Clear();
        exerciciosSpeaking.Clear();
        exerciciosAlternativas.Clear();
        exerciciosWriting.Clear();
        exerciciosAssociacao.Clear();

        if(nivelAtual== "A2-B1")
        {
            dialogoAtual = new List<string>()
            {
                "Hi! Is this your first time at this restaurant?",
                "Have you tried the hamburger here before?",
                "I come here quite often. The hamburgers are really good, and the portions are quite large.",
                "For sure! The fries are delicious, too."
            };

            exerciciosSpeaking.Add(new ExercicioSpeaking()
            {
                enunciado = "Respond to the customer and explain whether this is your first visit.",
                opcoesFala = new List<string>()
                {
                    "Yes, this is my first time here. I'm enjoying it so far.\n",
                    "Yes, I'd like to pay the bill now.\n",
                    "No, I need to book a hotel room.\n"
                },
                respostaCorreta = 0
            });

            exerciciosSpeaking.Add(new ExercicioSpeaking()
            {
                enunciado = "The customer asks if you have tried the hamburger before. Answer appropriately.",
                opcoesFala = new List<string>()
                {
                    "No, I haven't, but I'm looking forward to trying it.\n",
                    "Yes, could you bring me the bill?\n",
                    "No, I'd like to reserve a table for tomorrow.\n"
                },
                respostaCorreta = 0
            });

            exerciciosCriarFrases.Add(new ExercicioBlocos()
            {
                enunciado = "Arrange the words to form the correct sentence in English: Você recomendaria experimentar o hambúrguer daqui?",
                blocosPalavras = new List<string>()
                {
                    "recommend",
                    "Would",
                    "here",
                    "trying",
                    "the",
                    "you",
                    "hamburger",
                    "recommendation",
                    "try",
                    "a",
                    "to"
                },
                respostaCorreta = "Would you recommend trying the hamburger here?\n"
            });
        }
        else if(nivelAtual== "B1")
        {
            dialogoAtual = new List<string>()
            {
                "Hi. Is this your first time here?",
                "Have you tried the food here before?",
                "I come here almost every week. I really like the burgers, and the portions are generous, too.",
                "Yes, it’s delicious. The fries are great, too."
            };

        exerciciosSpeaking.Add(
            new ExercicioSpeaking()
            {
                enunciado = "Respond to the customer’s question by sharing your experience and how you feel about the place",
                opcoesFala = new List<string>()
                {
                    "I'd like to check in for my flight, please.\n",
                    "No, I’d like to pay by card\n",
                    "Yes, it is. I’m enjoying the atmosphere\n"
                },
                respostaCorreta = 2
            }
        ); 

        exerciciosSpeaking.Add(
            new ExercicioSpeaking()
            {
                enunciado = "Respond to the customer’s question by explaining whether you have tried the restaurant’s food before",
                opcoesFala = new List<string>()
                {
                    "No, I haven't, but I'm looking forward to it\n",
                    "Yes, I’d like to book a table for two, please\n",
                    "Could I have the bill, please? I'd like to pay before leaving\n"
                },
                respostaCorreta = 0
            }
        ); 

        exerciciosCriarFrases.Add(
                new ExercicioBlocos()
                {
                    enunciado= "Arrange the words to form the correct sentence in english: Você diria que vale a pena experimentar o hambúrguer?",
                    blocosPalavras = new List<string>
                    {
                        "trying",
                        "hamburger",
                        "you",
                        "worth",
                        "Would",
                        "delicious",
                        "the",
                        "say",
                        "is",
                        "it",
                        "a",
                        "be",
                        "the",
                        "enjoy",
                        "try"
                    },
                    respostaCorreta = "Would you say the hamburger is worth trying?\n"
                }
            );
        }

        if (descricao != null)
            descricao.Falas = dialogoAtual;
        else
        {
            this.dialogoAtual = dialogoAtual;
        }
    }

    private TipoExercicio ObterTipoExercicio(ExercicioBase exercicio)
    {
        if (exercicio is ExercicioSpeaking)
            return TipoExercicio.Speaking;
        if (exercicio is ExercicioAlternativas)
            return TipoExercicio.Alternativas;
        if (exercicio is ExercicioBlocos)
            return TipoExercicio.Blocos;
        if (exercicio is ExercicioCompletarFrase)
            return TipoExercicio.CompletarFrase;
        if (exercicio is ExercicioWriting)
            return TipoExercicio.Writing;
        if (exercicio is ExercicioAssociacao)
            return TipoExercicio.Associacao;

        throw new InvalidOperationException("Tipo de exercício não suportado: " + exercicio.GetType().Name);
    }

    public override bool PodeInteragir()
    {
        return base.PodeInteragir() && garcom != null
            && garcom.PodeReceberConversaDoCliente(SessaoCenario.Atual.Nivel);
    }

    protected override Task IniciarInteracao()
    {
#if UNITY_EDITOR
        if (CheckpointDinamicoEditor.Ativo is { Restaurant: true })
        {
            ultimaVisita = VisitaAtual;
            return garcom != null ? garcom.ConfirmarInicioClientePiloto() : Task.CompletedTask;
        }
#endif
        return ExecutarConversa(0, null, null);
    }

#if UNITY_EDITOR
    internal bool VinculadoAoGarcom(RestaurantWaiterNPC candidato) => garcom == candidato;

    internal ApresentadorDinamico ApresentadorRestaurant() => new(this, modalExercicio, modalLegenda,
        null, (texto, _) => PlayAudioETexto(texto), ApresentarExercicioRestaurante,
        TravarControlePlayer, LiberarControlePlayer, async () => { FocarFalaRetomada(); await VirarParaPlayer(); },
        () =>
        {
            if (modalLegenda != null) modalLegenda.SetActive(false);
            if (textoPularDialogo != null) textoPularDialogo.gameObject.SetActive(false);
        }, null);
#endif

    private async Task ExecutarConversa(int inicio, string[] estadoMesa, Func<Task> concluir)
    {
        int versao = SessaoCenario.Atual.Versao;
        nivelAtual = SessaoCenario.Atual.Nivel;
        if (garcom == null || (concluir == null && !garcom.PodeReceberConversaDoCliente(nivelAtual)))
        {
            LiberarControlePlayer();
            return;
        }

        ultimaVisita = VisitaAtual;
        GameProgress.EstaEmDialogo = true;
        try
        {
            InicializarConteudosPorNivel();
            catalogoExercicios = await ExerciseManager.Instance.LoadForNpcAsync(NpcKey, nivelAtual);
            if (!catalogoExercicios.Success)
                Debug.LogWarning("RestaurantClient: usando exercícios locais. " + catalogoExercicios.Error);

            await CriarRoteiro(SessaoCenario.Atual.Versao, estadoMesa).Executar(inicio);

        }
        finally
        {
            if (modalLegenda != null)
                modalLegenda.SetActive(false);

            if (textoPularDialogo != null)
                textoPularDialogo.gameObject.SetActive(false);

            GameProgress.EstaEmDialogo = false;
            LiberarControlePlayer();
        }

        ValidarVisita(versao);
        if (concluir == null)
            garcom.FinalizarConversaComCliente();
        else
            await concluir();
    }


    async Task<Func<Task>> IRoteiroNpcCheckpoint.PrepararRetomada(Newtonsoft.Json.Linq.JObject visita,
        int versao, System.Threading.CancellationToken token)
    {
        ValidarVisita(versao);
        AtualizarVisita();
        nivelAtual = SessaoCenario.Atual.Nivel;
        if (garcom == null || (nivelAtual != "A2-B1" && nivelAtual != "B1"))
            throw new System.IO.InvalidDataException("Garçom ou nível incompatível com a conversa do cliente.");
        InicializarConteudosPorNivel();
        var cursor = CriarRoteiro(versao, null).Validar(visita);
        await RoteiroNpcCheckpoint.ExigirCatalogo(this, versao, token);
        var retorno = await garcom.PrepararRetomadaDoCliente(visita, cursor.Situacao, versao, token);
        return async () =>
        {
            ValidarVisita(versao);
            retorno.Posicionar();
            if (movimentoPlayer != null)
            {
                Vector3 direcao = movimentoPlayer.transform.position - transform.position;
                direcao.y = 0f;
                if (direcao.sqrMagnitude > 0.0001f)
                    transform.rotation = RotacaoDoModeloNaDirecao(direcao);
            }
            TravarControlePlayer();
            await ExecutarConversa(cursor.Indice, cursor.Situacao, retorno.Continuar);
        };
    }

    internal RoteiroNpcCheckpoint DescreverRoteiro(string nivel)
    {
        var conteudo = new ConteudoRoteiro();
        InicializarConteudosPorNivel(conteudo, nivel);
        return CriarRoteiro(0, null, conteudo, nivel);
    }

    private RoteiroNpcCheckpoint CriarRoteiro(int visita, string[] estadoMesa, ConteudoRoteiro descricao = null, string nivelDescricao = null)
    {
        string nivelAtual = nivelDescricao ?? this.nivelAtual;
        var dialogoAtual = descricao?.Falas ?? this.dialogoAtual;
        var exerciciosCriarFrases = descricao?.exerciciosCriarFrases ?? this.exerciciosCriarFrases;
        var exerciciosSpeaking = descricao?.exerciciosSpeaking ?? this.exerciciosSpeaking;

        var roteiro = new RoteiroNpcCheckpoint(this, visita, () => estadoMesa ?? garcom?.EstadoMesaDuranteCliente());
        void Fala(int indice, string textoIdentidade = null) =>
            roteiro.Fala(dialogoAtual[indice], () => PlayAudioETexto(indice), textoIdentidade: textoIdentidade);
        void Exercicio(string ponto, int ordem, ExercicioBase fallback) =>
            roteiro.Exercicio(ponto, ordem, () => AbrirExercicioDoPonto(ponto, ordem, fallback), modelo: fallback);

        switch (nivelAtual)
        {
            case "B1":
                Fala(0);
                Exercicio("first_visit", 1, exerciciosSpeaking[0]);
                Fala(1);
                Exercicio("menu_experience", 1, exerciciosSpeaking[1]);
                Fala(2);
                Exercicio("meal_comment", 1, exerciciosCriarFrases[0]);
                Fala(3);
                break;
            case "A2-B1":
                Fala(0);
                Exercicio("first_visit", 1, exerciciosSpeaking[0]);
                Fala(1);
                Exercicio("menu_experience", 1, exerciciosSpeaking[1]);
                Fala(2);
                Exercicio("meal_comment", 1, exerciciosCriarFrases[0]);
                Fala(3, textoIdentidade: "I agree! The fries are delicious, too.");
                break;
        }
        return roteiro;
    }

    private Task AbrirExercicioDoPonto(string pointKey, int ordem, ExercicioBase fallback)
    {
        CheckpointJogo.IdentificarFallback(fallback, pointKey, ordem, nivelAtual);
        TipoExercicio tipo = ObterTipoExercicio(fallback);
        bool? speakingLivre = (fallback as ExercicioSpeaking)?.modoLivre;
        ExerciseCatalogItem item = catalogoExercicios?.Find(pointKey, nivelAtual, ordem, tipo, speakingLivre);
        if (item != null)
            return AbrirExercicio(item.Tipo, item.Exercise);

        Debug.LogWarning($"RestaurantClient: usando exercício local em {nivelAtual}/{pointKey}/{ordem}.");
        return AbrirExercicio(tipo, fallback);
    }

    public Task AbrirExercicio(TipoExercicio tipo, ExercicioBase ex) => ApresentarExercicioRestaurante(tipo, ex);

    private async Task ApresentarExercicioRestaurante(TipoExercicio tipo, ExercicioBase ex,
        System.Action<bool?> resultado = null, System.Threading.CancellationToken token = default,
        System.Action<ModalExercicio> configurar = null)
    {
        //Debug.Log("Abrindo exercício: " + tipo);

        ModalLegenda legenda = modalLegenda.GetComponent<ModalLegenda>();

        if (modalLegenda != null)
        {
            modalLegenda.SetActive(false);
        }

        await EntrarModoExercicio(tipo);

        DefinirCursorDesktop(true);

        modalExercicio.Abrir(tipo, ex, this, resultadoEmTeste: resultado);
        configurar?.Invoke(modalExercicio);

        if (legenda != null) 
        {
            legenda.AjustarPosicaoPeloEstadoDoJogo(); 
        }

        while (!modalExercicio.exercicioFinalizado)
        {
            token.ThrowIfCancellationRequested();
            if (resultado != null && (modalExercicio.panel == null || !modalExercicio.panel.activeInHierarchy))
                throw new System.OperationCanceledException();
            await Task.Yield();
        }

        if (modalLegenda != null)
        {
            modalLegenda.SetActive(false);
        }

        await SairModoExercicio(tipo);

        // ✨ Volta a prender o mouse após terminar o exercício (se o diálogo geral não tiver acabado)
        DefinirCursorDesktop(false);

        if (legenda != null)
        {
            legenda.AjustarPosicaoPeloEstadoDoJogo();
        }
    }

    private Task PlayAudioETexto(int i) => PlayAudioETexto(dialogoAtual[i]);

    private async Task PlayAudioETexto(string texto)
    {
        ultimaFraseDita = texto;
        await ApresentarFalaDoRoteiro(backendManagerComum, audioSourceComum, idNpcParaVoz,
            nomeExibicaoLegenda, ultimaFraseDita, modalLegenda, textoPularDialogo);
    }

    public override async Task FalarFraseCustomizada(string textoParaFalar)
    {
        if (string.IsNullOrEmpty(textoParaFalar)) return;
        int visita = SessaoCenario.Atual.Versao;
        ValidarVisita(visita);

        byte[] audioBytes = await backendManagerComum.GerarAudio(textoParaFalar, idNpcParaVoz);
        ValidarVisita(visita);
        
        if (audioBytes != null && audioBytes.Length > 0)
        {
            string caminho = Path.Combine(Application.persistentDataPath, "audio_temp_custom.wav");
            File.WriteAllBytes(caminho, audioBytes);
            
            UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip("file://" + caminho, AudioType.WAV);
            var operation = www.SendWebRequest();
            
            while (!operation.isDone)
                await Task.Yield();

            ValidarVisita(visita);
            AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
            audioSourceComum.clip = clip;
            if (modalLegenda != null)
            {
                modalLegenda.SetActive(true);

                if (textoPularDialogo != null)
                    textoPularDialogo.gameObject.SetActive(false);

                modalLegenda.GetComponent<ModalLegenda>()
                    .MostrarLegenda(nomeExibicaoLegenda, textoParaFalar);
            }
            
            await ReproduzirVoz(audioSourceComum, visita);
            ValidarVisita(visita);

            if (modalLegenda != null)
            {
                modalLegenda.SetActive(false);
            }
        }
    }
}
