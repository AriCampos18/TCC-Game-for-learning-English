// using UnityEngine;
// using UnityEngine.UI;
// using TMPro;
// using System.Threading.Tasks;

// public class ModalExercicio : MonoBehaviour
// {
//     public bool exercicioFinalizado = false;

//     private TipoExercicio tipoAtual;
//     private ExercicioBase exercicioAtual;
//     private InteracaoNPC npcAtual;
//     private bool aguardandoOkFinal = false;
//     private string textoOriginalBotao = "Confirm your Answer";
//     private bool modoRevisao = false;

//     public Vector2 posicaoLegendaRepeticao = new Vector2(350f, 50f);

//     public GameObject panel;
//     public Button confirmarResposta;
//     public TextMeshProUGUI titulo, enunciado;

//     public Button botaoRepetirFalaNPC; 
//     public GameObject modalAvisoCampoVazio;

//     public GameObject exercicioAlternativas;
//     public GameObject exercicioSpeaking;
//     public GameObject exercicioBlocos;
//     public GameObject exercicioWriting;
//     public GameObject exercicioAssociacao;
//     public GameObject exercicioCompletarFrase;
//     public GameObject crosshair;

//     public AlternativasUI alternativasUI;
//     public SpeakingUI speakingUI;
//     public BlocosUI blocosUI;
//     public WritingUI writingUI;
//     public AssociacaoUI associacaoUI;
//     public CompletarFraseUI completarFraseUI;

//     void Start()
//     {
//         panel.SetActive(false);
//         if (modalAvisoCampoVazio != null)
//             modalAvisoCampoVazio.SetActive(false);

//         if (confirmarResposta != null)
//         {
//             confirmarResposta.onClick.AddListener(() => Confirmar());
//         }

//         if (botaoRepetirFalaNPC != null)
//         {
//             botaoRepetirFalaNPC.onClick.RemoveAllListeners();
//             botaoRepetirFalaNPC.onClick.AddListener(RepetirUltimaFala);
//             botaoRepetirFalaNPC.gameObject.SetActive(false); 
//         }
//     }

//     public async void Confirmar()
//     {
//         if (tipoAtual == TipoExercicio.Associacao &&
//             exercicioAssociacao != null &&
//             exercicioAssociacao.activeSelf)
//         {
//             if (associacaoUI == null || !associacaoUI.PodeContinuar)
//                 return;

//             if (!associacaoUI.TodasAssociacoesConcluidas
//                 && associacaoUI.TentativasEsgotadas)
//             {
//                 RegistrarErroParaRevisao();
//             }
//             else if (associacaoUI.TodasAssociacoesConcluidas
//                 && ProgressoNivelManager.Instance != null)
//                 ProgressoNivelManager.Instance.RegistrarAcerto(exercicioAtual);

//             if (RevisaoManager.Instance != null)
//                 RevisaoManager.Instance.ConcluirAssociacao(exercicioAtual);

//             Fechar();
//             return;
//         }

//         if (aguardandoOkFinal)
//         {
//             aguardandoOkFinal = false;
//             Fechar();
//         }
//         else
//         {
//             bool acertouExercicio = false;
//             confirmarResposta.interactable = false;

//             if (exercicioAlternativas.activeSelf)
//             {
//                 if (!alternativasUI.Respondeu())
//                 {
//                     Debug.Log("Escolha uma alternativa primeiro");
//                     confirmarResposta.interactable = true;
//                     return;
//                 }
//                 else
//                 {
//                     if (alternativasUI.EstaCorreto())
//                     {
//                         alternativasUI.MostrarResultadoVisual();
//                         alternativasUI.MostrarFeedback("Good job! You got the answer right.");
//                         alternativasUI.BloquearAlternativas();

//                         Debug.Log("Good. You got the answer right!");
//                         acertouExercicio = true;
//                     }
//                     else
//                     {
//                         alternativasUI.MostrarResultadoVisual();
//                         alternativasUI.ReduzirTentativa();
//                         int chances = alternativasUI.ObterTentativasRestantes();

//                         Debug.Log($"Resposta incorreta nas Alternativas. Tentativas restantes: {chances}");

//                         if (!modoRevisao)
//                         {
//                             if (chances == 1 && botaoRepetirFalaNPC != null)
//                             {
//                                 Debug.Log("Errou pela 2ª vez nas Alternativas! Ativando botão de repetição...");
//                                 botaoRepetirFalaNPC.gameObject.SetActive(true);
//                             }
//                         }

//                         if (chances > 0)
//                         {
//                             confirmarResposta.interactable = true;
//                             return;
//                         }
//                         else
//                         {
//                             alternativasUI.MostrarFeedback("You have used all your chances. You can try again later in the revision section.");
//                             alternativasUI.BloquearAlternativas();

//                             RegistrarErroParaRevisao();
//                         }
//                     }
//                 }
//             }
//             else if (exercicioSpeaking.activeSelf)
//             {
//                 if (speakingUI != null)
//                 {
//                     SpeakingResult resultado = await speakingUI.VerificarRespostaWhisper();

//                     if (resultado == null)
//                     {
//                         Debug.LogError("Falha ao se comunicar com o servidor de Voz.");
//                         confirmarResposta.interactable = true;
//                         return;
//                     }

//                     if (speakingUI.tipoSpeaking == SpeakingUI.TipoSpeaking.Livre)
//                     {
//                         speakingUI.MostrarFeedbackSpeakingLivre(resultado.feedback, resultado.correto);

//                         if (!resultado.correto)
//                         {
//                             speakingUI.ReduzirTentativa();
//                             int chances = speakingUI.ObterTentativasRestantes();

//                             MostrarBotaoRepetirNaUltimaTentativa(chances);

//                             if (chances > 0)
//                             {
//                                 confirmarResposta.interactable = true;
//                                 return;
//                             }

//                             if (speakingUI.statusGravacao != null)
//                                 speakingUI.statusGravacao.text = "No attempts remaining.";
//                             speakingUI.BloquearSpeaking();
//                             RegistrarErroParaRevisao();
//                         }
//                         else
//                         {
//                             speakingUI.BloquearSpeaking();
//                             acertouExercicio = true;
//                         }
//                     }
//                     else
//                     {
//                         int respostaCorretaDoExercicio = speakingUI.ObterIndiceCorreto();

//                         if (resultado.indice_detectado != respostaCorretaDoExercicio)
//                         {
//                             speakingUI.ReduzirTentativa();
//                             int chances = speakingUI.ObterTentativasRestantes();

//                             string erroTexto = "Você escolheu ou pronunciou a alternativa errada. Tente responder novamente!";

//                             // Não mostra palavras erradas quando a opção detectada foi outra
//                             speakingUI.AtualizarTextoFeedback(erroTexto, null);

//                             if (!modoRevisao)
//                             {
//                                 if (chances == 1 && botaoRepetirFalaNPC != null)
//                                     botaoRepetirFalaNPC.gameObject.SetActive(true);
//                             }

//                             if (chances > 0)
//                             {
//                                 confirmarResposta.interactable = true;
//                                 return;
//                             }
//                             else
//                             {
//                                 speakingUI.MostrarFeedbackFimTentativas();
//                                 speakingUI.BloquearSpeaking();
//                                 RegistrarErroParaRevisao();
//                             }
//                         }
//                         else if (resultado.acuracia < 70f)
//                         {
//                             speakingUI.ReduzirTentativa();
//                             int chances = speakingUI.ObterTentativasRestantes();

//                             speakingUI.MostrarFeedbackPronuncia(resultado.palavras_erradas, false);

//                             if (chances > 0)
//                             {
//                                 confirmarResposta.interactable = true;
//                                 return;
//                             }
//                             else
//                             {
//                                 speakingUI.MostrarFeedbackFimTentativas();
//                                 speakingUI.BloquearSpeaking();
//                                 RegistrarErroParaRevisao();
//                             }
//                         }
//                         else
//                         {
//                             speakingUI.MostrarFeedbackPronuncia(resultado.palavras_erradas, true);
//                             speakingUI.BloquearSpeaking();
//                             acertouExercicio = true;
//                         }
//                     }
//                 }
//             }
//             else if (exercicioBlocos.activeSelf)
//             {
//                 if (blocosUI != null)
//                 {
//                     bool correto = blocosUI.VerificarResposta();

//                     if (correto)
//                     {
//                         Debug.Log("Exercicio acertado!");

//                         blocosUI.BloquearBlocos();

//                         acertouExercicio = true;
//                     }
//                     else
//                     {
//                         int chances = blocosUI.ObterTentativasRestantes();

//                         if (chances > 0)
//                         {
//                             confirmarResposta.interactable = true;
//                             return;
//                         }
//                         else
//                         {
//                             blocosUI.BloquearBlocos();

//                             if (blocosUI.textoFeedback != null)
//                             {
//                                 blocosUI.textoFeedback.text +=
//                                     "\nYou have used all your chances. You can try again later in the revision section.";
//                             }

//                             RegistrarErroParaRevisao();

//                             Debug.Log("Acabaram as chances nos blocos.");
//                         }
//                     }
//                 }
//             }
//             else if (exercicioCompletarFrase != null && exercicioCompletarFrase.activeSelf)
//             {
//                 if (completarFraseUI == null)
//                 {
//                     Debug.LogError("Associe o CompletarFraseUI no ModalExercicio.");
//                     confirmarResposta.interactable = true;
//                     return;
//                 }

//                 if (completarFraseUI.ObterTentativasRestantes() <= 0)
//                 {
//                     completarFraseUI.MostrarFeedback(
//                         "You have used all your chances. You can try again later in the revision section.",
//                         Color.red);
//                     completarFraseUI.BloquearOpcoes();
//                     RegistrarErroParaRevisao();
//                 }
//                 else if (!completarFraseUI.Respondeu())
//                 {
//                     completarFraseUI.MostrarFeedback("Complete every blank before confirming.", Color.yellow);
//                     confirmarResposta.interactable = true;
//                     return;
//                 }
//                 else if (completarFraseUI.EstaCorreto())
//                 {
//                     completarFraseUI.MostrarFeedback("Good job! You got the answer right.", new Color32(46, 125, 50, 255));
//                     completarFraseUI.BloquearOpcoes();
//                     acertouExercicio = true;
//                 }
//                 else
//                 {
//                     Debug.LogError("O CompletarFraseUI reportou uma resposta selecionada incorreta.");
//                     confirmarResposta.interactable = true;
//                     return;
//                 }
//             }
//             else if (exercicioWriting != null && exercicioWriting.activeSelf)
//             {
//                 if (writingUI == null)
//                 {
//                     Debug.LogError("Associe o WritingUI no ModalExercicio.");
//                     confirmarResposta.interactable = true;
//                     return;
//                 }

//                 if (!writingUI.SalvarResposta())
//                 {
//                     if (writingUI.RespostaVazia() && modalAvisoCampoVazio != null)
//                         modalAvisoCampoVazio.SetActive(true);

//                     confirmarResposta.interactable = true;
//                     return;
//                 }

//                 BackendManager backendManager = new BackendManager();
//                 string respostaJson = await backendManager.AvaliarWriting(
//                     exercicioAtual.enunciado,
//                     ((ExercicioWriting)exercicioAtual).respostaJogador,
//                     DadosJogador.nivelUsuario
//                 );

//                 if (string.IsNullOrWhiteSpace(respostaJson))
//                 {
//                     writingUI.MostrarFeedback("The answer could not be evaluated. Please try again.");
//                     confirmarResposta.interactable = true;
//                     return;
//                 }

//                 SpeakingResult resultadoWriting = JsonUtility.FromJson<SpeakingResult>(respostaJson);
//                 if (resultadoWriting == null || string.IsNullOrWhiteSpace(resultadoWriting.feedback))
//                 {
//                     Debug.LogError("Resposta inválida recebida do servidor de Writing.");
//                     writingUI.MostrarFeedback("The answer could not be evaluated. Please try again.");
//                     confirmarResposta.interactable = true;
//                     return;
//                 }

//                 writingUI.MostrarFeedback(resultadoWriting.feedback);
//                 if (!resultadoWriting.correto)
//                 {
//                     writingUI.ReduzirTentativa();
//                     int chances = writingUI.ObterTentativasRestantes();

//                     MostrarBotaoRepetirNaUltimaTentativa(chances);

//                     if (chances > 0)
//                     {
//                         confirmarResposta.interactable = true;
//                         return;
//                     }

//                     writingUI.MostrarFeedback(
//                         resultadoWriting.feedback +
//                         "\nYou have used all your chances. You can try again later in the revision section."
//                     );
//                     writingUI.BloquearResposta();
//                     RegistrarErroParaRevisao();
//                 }
//                 else
//                 {
//                     writingUI.BloquearResposta();
//                     acertouExercicio = true;
//                 }
//             }
//             if (acertouExercicio)
//             {
//                 if (ProgressoNivelManager.Instance != null)
//                 {
//                     ProgressoNivelManager.Instance.RegistrarAcerto(exercicioAtual);
//                 }
//             }
//             confirmarResposta.interactable = true;
//             MudarBotaoParaOK();
//         }
//     }

//     private void MudarBotaoParaOK()
//     {
//         aguardandoOkFinal = true;

//         if (confirmarResposta != null)
//         {
//             confirmarResposta.interactable = true;

//             TextMeshProUGUI textoBotao = confirmarResposta.GetComponentInChildren<TextMeshProUGUI>();
//             if (textoBotao != null)
//             {
//                 textoBotao.text = "OK";
//             }
//         }
//     }

//     private void MostrarBotaoRepetirNaUltimaTentativa(int tentativasRestantes)
//     {
//         if (modoRevisao ||
//             tentativasRestantes != 1 ||
//             botaoRepetirFalaNPC == null ||
//             npcAtual == null ||
//             string.IsNullOrWhiteSpace(npcAtual.ultimaFraseDita))
//             return;

//         botaoRepetirFalaNPC.gameObject.SetActive(true);
//     }

//     private async void RepetirUltimaFala()
//     {
//         if (npcAtual == null) return;

//         botaoRepetirFalaNPC.interactable = false;

//         // esconde legenda grande
//         ModalLegenda legendaGrande = FindObjectOfType<ModalLegenda>();

//         if (legendaGrande != null)
//             legendaGrande.gameObject.SetActive(false);

//         // mostra legenda pequena
//         if (speakingUI != null && speakingUI.modalLegendaNPC != null)
//         {
//             GameObject legendaPequena = speakingUI.modalLegendaNPC;

//             legendaPequena.SetActive(true);
//             legendaPequena.transform.SetAsLastSibling();

//             RectTransform rect = legendaPequena.GetComponent<RectTransform>();

//             ModalLegenda legenda =
//                 legendaPequena.GetComponent<ModalLegenda>();

//             legenda.fonteLegenda.text = npcAtual.nomeExibicaoLegenda;
//             legenda.textoLegenda.text = npcAtual.ultimaFraseDita;
//         }

//         await npcAtual.FalarFraseCustomizada(npcAtual.ultimaFraseDita);

//         botaoRepetirFalaNPC.interactable =  true;
//     }

//     private void RegistrarErroParaRevisao()
//     {
//         if (!modoRevisao)
//         {
//             if (RevisaoManager.Instance != null)
//             {
//                 if (exercicioAtual != null)
//                 {
//                     string contexto = "";

//                     if (tipoAtual == TipoExercicio.Speaking ||
//                         tipoAtual == TipoExercicio.Alternativas ||
//                         tipoAtual == TipoExercicio.Writing)
//                     {
//                         if (npcAtual != null)
//                         {
//                             contexto = npcAtual.ultimaFraseDita;
//                         }
//                     }

//                     RevisaoManager.Instance.RegistrarErro(
//                         tipoAtual,
//                         exercicioAtual,
//                         contexto,
//                         npcAtual
//                     );
//                 }
//             }
//             else
//             {
//                 Debug.LogError(
//                     "RevisaoManager não está disponível para registrar o exercício incorreto."
//                 );
//             }
//         }
//     }

//     public void Abrir(
//         TipoExercicio tipo,
//         ExercicioBase ex,
//         InteracaoNPC npc,
//         bool revisao = false,
//         bool faseAssociacao = false)
//     {
//         tipoAtual = tipo;
//         exercicioAtual = ex;
//         npcAtual = npc;
//         modoRevisao = revisao;

//         if (tipo == TipoExercicio.Associacao
//             && !revisao
//             && !faseAssociacao
//             && RevisaoManager.Instance != null
//             && RevisaoManager.Instance.DeveAdiarAssociacoes)
//         {
//             RevisaoManager.Instance.RegistrarAssociacao(
//                 ex as ExercicioAssociacao,
//                 npc
//             );
//             exercicioFinalizado = true;
//             return;
//         }

//         if (tipo == TipoExercicio.Associacao)
//             GarantirPainelAssociacao();

//         if (enunciado != null && ex != null)
//         {
//             enunciado.text = ex.enunciado;
//         }

//         if (crosshair != null)
//         {
//             crosshair.SetActive(false);
//         }

//         exercicioFinalizado = false;
//         panel.SetActive(true);

//         aguardandoOkFinal = false;

//         if (confirmarResposta != null)
//         {
//             TextMeshProUGUI textoBotao = confirmarResposta.GetComponentInChildren<TextMeshProUGUI>();
//             if (textoBotao != null)
//                 textoBotao.text = tipo == TipoExercicio.Associacao ? "Continue" : textoOriginalBotao;

//             confirmarResposta.interactable = tipo != TipoExercicio.Associacao;
//         }

//         if (exercicioAlternativas != null)
//             exercicioAlternativas.SetActive(false);
//         if (exercicioSpeaking != null)
//             exercicioSpeaking.SetActive(false);
//         if (exercicioBlocos != null)
//             exercicioBlocos.SetActive(false);
//         if (exercicioWriting != null)
//             exercicioWriting.SetActive(false);
//         if (exercicioAssociacao != null)
//             exercicioAssociacao.SetActive(false);
//         if (exercicioCompletarFrase != null)
//             exercicioCompletarFrase.SetActive(false);

//         if (botaoRepetirFalaNPC != null)
//         {
//             botaoRepetirFalaNPC.gameObject.SetActive(false);
//         }
//         if (modalAvisoCampoVazio != null)
//             modalAvisoCampoVazio.SetActive(false);

//         if (tipo == TipoExercicio.Alternativas)
//         {
//             titulo.text = "Multiple Choice Exercise";
//             exercicioAlternativas.SetActive(true);
//             alternativasUI.Setup((ExercicioAlternativas)ex);
//         }
//         else if (tipo == TipoExercicio.Speaking)
//         {
//             titulo.text = "Speaking Exercise";
//             exercicioSpeaking.SetActive(true);
//             speakingUI.InicializarExercicio((ExercicioSpeaking)ex, npc);

//             if (modoRevisao)
//             {
//                 if (speakingUI.botaoRepetirFalaNPC != null)
//                 {
//                     speakingUI.botaoRepetirFalaNPC.gameObject.SetActive(false);
//                 }
//             }
//         }
//         else if (tipo == TipoExercicio.Blocos)
//         {
//             titulo.text = "Ordering Exercise";
//             exercicioBlocos.SetActive(true);
//             blocosUI.InicializarExercicio((ExercicioBlocos)ex);
//         }
//         else if (tipo == TipoExercicio.Writing)
//         {
//             if (exercicioWriting == null || writingUI == null)
//                 throw new System.InvalidOperationException("Configure o painel e o WritingUI no ModalExercicio.");

//             titulo.text = "Writing Exercise";
//             exercicioWriting.SetActive(true);
//             writingUI.InicializarExercicio((ExercicioWriting)ex);
//         }
//         else if (tipo == TipoExercicio.Associacao)
//         {
//             titulo.text = "Matching Exercise";
//             exercicioAssociacao.SetActive(true);
//             associacaoUI.EstadoFinalizado -= AtualizarBotaoContinueAssociacao;
//             associacaoUI.EstadoFinalizado += AtualizarBotaoContinueAssociacao;
//             if (!associacaoUI.InicializarExercicio((ExercicioAssociacao)ex))
//                 Debug.LogError("Não foi possível inicializar o exercício de associação.");
//         }
//         else if (tipo == TipoExercicio.CompletarFrase)
//         {
//             if (exercicioCompletarFrase == null || completarFraseUI == null)
//                 throw new System.InvalidOperationException("Configure o painel e o CompletarFraseUI no ModalExercicio.");

//             titulo.text = "Complete the Sentence";
//             exercicioCompletarFrase.SetActive(true);
//             completarFraseUI.InicializarExercicio((ExercicioCompletarFrase)ex);
//         }
//     }

//     private void GarantirPainelAssociacao()
//     {
//         if (exercicioAssociacao == null)
//         {
//             GameObject painel = new GameObject(
//                 "ExercicioAssociacao",
//                 typeof(RectTransform));
//             painel.transform.SetParent(panel.transform, false);

//             RectTransform rect = painel.GetComponent<RectTransform>();
//             rect.anchorMin = Vector2.zero;
//             rect.anchorMax = Vector2.one;
//             rect.offsetMin = Vector2.zero;
//             rect.offsetMax = Vector2.zero;
//             exercicioAssociacao = painel;
//         }

//         if (associacaoUI == null)
//             associacaoUI = exercicioAssociacao.GetComponent<AssociacaoUI>();
//         if (associacaoUI == null)
//             associacaoUI = exercicioAssociacao.AddComponent<AssociacaoUI>();
//     }

//     private void AtualizarBotaoContinueAssociacao()
//     {
//         if (confirmarResposta != null && associacaoUI != null)
//             confirmarResposta.interactable = associacaoUI.PodeContinuar;
//     }

//     public void Fechar()
//     {
//         exercicioFinalizado = true;
//         panel.SetActive(false);
//         Time.timeScale = 1f;

//         // Esconde a legenda pequena do Repeat
//         if (speakingUI != null && speakingUI.modalLegendaNPC != null)
//         {
//             speakingUI.modalLegendaNPC.SetActive(false);
//         }

//         Cursor.lockState = CursorLockMode.Locked;
//         Cursor.visible = false;
//     }

//     public void FinalizarExercicio()
//     {
//         Fechar();
//     }
// }

using UnityEngine;
using UnityEngine.XR;
using UnityEngine.UI;
using TMPro;
using System.Threading.Tasks;

public class ModalExercicio : MonoBehaviour
{

    private CheckpointDinamicoEditor checkpointDinamico;
    private System.Threading.CancellationToken cancelamentoDinamico;
    private string passoDinamico, faseDinamica;

    internal void ConfigurarCheckpointDinamico(CheckpointDinamicoEditor checkpoint, string passo,
        string fase, System.Threading.CancellationToken cancelamento)
    {
        checkpointDinamico = checkpoint;
        passoDinamico = passo;
        faseDinamica = fase;
        cancelamentoDinamico = cancelamento;
        if (tipoAtual == TipoExercicio.Associacao)
        {
            var pares = (checkpoint.Estado?["snapshot"]?["matched_pairs"] as Newtonsoft.Json.Linq.JObject)?[fase + ":" + passo]
                as Newtonsoft.Json.Linq.JObject;
            associacaoUI.ConfigurarCheckpointDinamico(
                (portugues, ingles) => checkpoint.Tentar(passo, fase, new Newtonsoft.Json.Linq.JObject
                    { [portugues] = ingles }, cancelamento), pares, checkpoint.TentativasRestantes(passo, fase));
        }
    }

    private async System.Threading.Tasks.Task ConfirmarDinamico(int versao)
    {
        var checkpoint = checkpointDinamico;
        Newtonsoft.Json.Linq.JToken resposta = null;
        if (tipoAtual == TipoExercicio.Alternativas && alternativasUI.Respondeu())
            resposta = new Newtonsoft.Json.Linq.JValue(alternativasUI.ObterRespostaSelecionada());
        else if (tipoAtual == TipoExercicio.Speaking && speakingUI.ObterAudioWav() is byte[] audio)
            resposta = new Newtonsoft.Json.Linq.JObject { ["wav_base64"] = System.Convert.ToBase64String(audio) };
        else if (tipoAtual == TipoExercicio.Blocos)
        {
            var palavras = blocosUI.ObterPalavrasEscolhidas();
            if (palavras.Count != 0) resposta = new Newtonsoft.Json.Linq.JArray(palavras);
        }
        else if (tipoAtual == TipoExercicio.CompletarFrase && completarFraseUI.Respondeu())
            resposta = new Newtonsoft.Json.Linq.JArray(completarFraseUI.ObterRespostasSelecionadas());
        else if (tipoAtual == TipoExercicio.Writing && writingUI.SalvarResposta())
            resposta = new Newtonsoft.Json.Linq.JValue(((ExercicioWriting)exercicioAtual).respostaJogador);
        if (resposta == null) return;

        confirmarResposta.interactable = false;
        var campoWriting = tipoAtual == TipoExercicio.Writing ? writingUI : null;
        campoWriting?.BloquearResposta();
        try
        {
            string feedback = null;
            bool correto = await checkpoint.Tentar(passoDinamico, faseDinamica, resposta, cancelamentoDinamico,
                mensagem => feedback = mensagem);
            if (!ExercicioVigente(versao)) return;
            int restantes = checkpoint.TentativasRestantes(passoDinamico, faseDinamica);
            if (string.IsNullOrWhiteSpace(feedback)) feedback = correto ? "Good job!" : "Incorrect answer.";
            if (!correto) feedback += $" Attempts remaining: {restantes}.";
            MostrarFeedbackDinamico(feedback, correto);
            if (!correto && restantes > 0) campoWriting?.LiberarResposta();
            if (correto || restantes == 0)
            {
                if (tipoAtual == TipoExercicio.Alternativas) alternativasUI.BloquearAlternativas();
                else if (tipoAtual == TipoExercicio.Speaking) speakingUI.BloquearSpeaking();
                else if (tipoAtual == TipoExercicio.Writing) writingUI.BloquearResposta();
                else if (tipoAtual == TipoExercicio.CompletarFrase) completarFraseUI.BloquearOpcoes();
                else blocosUI.BloquearBlocos();
                RegistrarResultadoExercicio(correto);
                MudarBotaoParaOK();
            }
        }
        catch (System.Exception erro)
        {
            if (ExercicioVigente(versao))
                MostrarFeedbackDinamico("Could not confirm the answer. Retry the same answer.", null);
            CheckpointJogo.DiagnosticarFalha("dynamic exercise save", erro, this);
        }
        finally
        {
            if (ExercicioVigente(versao)) confirmarResposta.interactable = true;
        }
    }

    private void MostrarFeedbackDinamico(string mensagem, bool? correto)
    {
        if (tipoAtual == TipoExercicio.Alternativas) alternativasUI.MostrarFeedback(mensagem, correto);
        else if (tipoAtual == TipoExercicio.Speaking) speakingUI.MostrarFeedbackSpeakingLivre(mensagem, correto);
        else if (tipoAtual == TipoExercicio.Writing) writingUI.MostrarFeedback(mensagem, correto);
        else if (tipoAtual == TipoExercicio.CompletarFrase)
            completarFraseUI.MostrarFeedback(mensagem, CoresFeedbackExercicio.Para(correto));
        else if (blocosUI.textoFeedback != null)
        {
            blocosUI.textoFeedback.text = mensagem;
            blocosUI.textoFeedback.color = CoresFeedbackExercicio.Para(correto);
        }
    }

    private async System.Threading.Tasks.Task PularSpeakingDinamico(int versao)
    {
        try
        {
            confirmarResposta.interactable = false;
            await checkpointDinamico.Registrar(new Newtonsoft.Json.Linq.JObject
                { ["kind"] = "skip", ["step_id"] = passoDinamico }, cancelamentoDinamico);
            if (!ExercicioVigente(versao)) return;
            resultadoRoteiroEmTeste?.Invoke(null);
            Fechar();
        }
        catch (System.Exception erro)
        {
            if (ExercicioVigente(versao))
            {
                confirmarResposta.interactable = true;
                MostrarFeedbackDinamico("Could not save. Try skipping again.", false);
            }
            CheckpointJogo.DiagnosticarFalha("dynamic speaking skip", erro, this);
        }
    }
    // Detecta o uso de um headset XR (incluindo Quest Link).
    private bool ModoVR => XRSettings.isDeviceActive;

    public bool exercicioFinalizado = false;

    private TipoExercicio tipoAtual;
    private ExercicioBase exercicioAtual;
    private InteracaoNPC npcAtual;
    private bool aguardandoOkFinal = false;
    private string textoOriginalBotao = "Confirm your Answer";
    private bool modoRevisao = false;
    private System.Action<bool?> resultadoRoteiroEmTeste;
    private ApresentacaoModal apresentacaoModal;

    public Vector2 posicaoLegendaRepeticao = new Vector2(350f, 50f);

    public GameObject panel;
    public Button confirmarResposta;
    public TextMeshProUGUI titulo, enunciado;

    public Button botaoRepetirFalaNPC; 
    public GameObject modalAvisoCampoVazio;

    public GameObject exercicioAlternativas;
    public GameObject exercicioSpeaking;
    public GameObject exercicioBlocos;
    public GameObject exercicioWriting;
    public GameObject exercicioAssociacao;
    public GameObject exercicioCompletarFrase;
    public GameObject crosshair;

    public AlternativasUI alternativasUI;
    public SpeakingUI speakingUI;
    public BlocosUI blocosUI;
    public WritingUI writingUI;
    public AssociacaoUI associacaoUI;
    public CompletarFraseUI completarFraseUI;

    void Awake()
    {
        if (confirmarResposta != null)
        {
            confirmarResposta.onClick.AddListener(Confirmar);
        }

        if (botaoRepetirFalaNPC != null)
        {
            botaoRepetirFalaNPC.onClick.RemoveAllListeners();
            botaoRepetirFalaNPC.onClick.AddListener(RepetirUltimaFala);
        }
    }

    private int visitaExercicio;
    private int versaoExercicio;
    internal int VersaoAbertura => versaoExercicio;

    internal void RestaurarEnunciadoExibido(int abertura)
    {
        if (versaoExercicio == abertura && enunciado != null && exercicioAtual != null)
            enunciado.text = exercicioAtual.enunciado;
    }

    private bool ExercicioDaVisita(int versao) =>
        this != null && versao == versaoExercicio && npcAtual != null && CheckpointJogo.PodeAvancar
        && SessaoCenario.Atual.Permite(npcAtual.Cenario, visitaExercicio);

    private bool ExercicioVigente(int versao) =>
        ExercicioDaVisita(versao) && panel != null && panel.activeInHierarchy;

    private void OnDestroy()
    {
        if (associacaoUI != null)
        {
            associacaoUI.EstadoFinalizado -= AtualizarBotaoContinueAssociacao;
            associacaoUI.ResultadoDefinitivo -= RegistrarResultadoAssociacao;
        }
        if (confirmarResposta != null)
            confirmarResposta.onClick.RemoveListener(Confirmar);
        if (botaoRepetirFalaNPC != null)
            botaoRepetirFalaNPC.onClick.RemoveListener(RepetirUltimaFala);
    }

    public async void Confirmar()
    {
        int versao = versaoExercicio;
        if (!ExercicioVigente(versao) || exercicioFinalizado || !confirmarResposta.interactable)
            return;
        if (tipoAtual == TipoExercicio.Associacao &&
            exercicioAssociacao != null &&
            exercicioAssociacao.activeSelf)
        {
            if (associacaoUI == null || !associacaoUI.PodeContinuar)
                return;

            if (resultadoRoteiroEmTeste == null && RevisaoManager.Instance != null)
                RevisaoManager.Instance.ConcluirAssociacao(exercicioAtual);

            Fechar();
            return;
        }

        if (aguardandoOkFinal)
        {
            aguardandoOkFinal = false;
            Fechar();
        }

        else if (checkpointDinamico != null)
            await ConfirmarDinamico(versao);
        else
        {
            bool acertouExercicio = false;
            confirmarResposta.interactable = false;

            if (exercicioAlternativas.activeSelf)
            {
                if (!alternativasUI.Respondeu())
                {
                    Debug.Log("Escolha uma alternativa primeiro");
                    confirmarResposta.interactable = true;
                    return;
                }
                else
                {
                    if (alternativasUI.EstaCorreto())
                    {
                        alternativasUI.MostrarResultadoVisual();
                        alternativasUI.MostrarFeedback("Good job! You got the answer right.", true);
                        alternativasUI.BloquearAlternativas();

                        Debug.Log("Good. You got the answer right!");
                        acertouExercicio = true;
                    }
                    else
                    {
                        alternativasUI.MostrarResultadoVisual();
                        alternativasUI.ReduzirTentativa();
                        int chances = alternativasUI.ObterTentativasRestantes();
                        alternativasUI.MostrarFeedback($"Incorrect answer. Attempts remaining: {chances}.", false);

                        Debug.Log($"Resposta incorreta nas Alternativas. Tentativas restantes: {chances}");

                        if (!modoRevisao)
                        {
                            if (chances == 1 && botaoRepetirFalaNPC != null)
                            {
                                Debug.Log("Errou pela 2ª vez nas Alternativas! Ativando botão de repetição...");
                                botaoRepetirFalaNPC.gameObject.SetActive(true);
                            }
                        }

                        if (chances > 0)
                        {
                            confirmarResposta.interactable = true;
                            return;
                        }
                        else
                        {
                            alternativasUI.MostrarFeedback("You have used all your chances. You can try again later in the revision section.", false);
                            alternativasUI.BloquearAlternativas();

                            RegistrarErroParaRevisao();
                        }
                    }
                }
            }
            else if (exercicioSpeaking.activeSelf)
            {
                if (speakingUI != null)
                {
                    SpeakingResult resultado = await speakingUI.VerificarRespostaWhisper(() => ExercicioVigente(versao));
                    if (!ExercicioVigente(versao))
                        return;

                    if (resultado == null)
                    {
                        Debug.LogError("Falha ao se comunicar com o servidor de Voz.");
                        confirmarResposta.interactable = true;
                        return;
                    }

                    if (speakingUI.tipoSpeaking == SpeakingUI.TipoSpeaking.Livre)
                    {
                        speakingUI.MostrarFeedbackSpeakingLivre(resultado.feedback, resultado.correto);

                        if (!resultado.correto)
                        {
                            speakingUI.ReduzirTentativa();
                            int chances = speakingUI.ObterTentativasRestantes();

                            MostrarBotaoRepetirNaUltimaTentativa(chances);

                            if (chances > 0)
                            {
                                confirmarResposta.interactable = true;
                                return;
                            }

                            if (speakingUI.statusGravacao != null)
                                speakingUI.statusGravacao.text = "No attempts remaining.";
                            speakingUI.BloquearSpeaking();
                            RegistrarErroParaRevisao();
                        }
                        else
                        {
                            speakingUI.BloquearSpeaking();
                            acertouExercicio = true;
                        }
                    }
                    else
                    {
                        int respostaCorretaDoExercicio = speakingUI.ObterIndiceCorreto();

                        if (resultado.indice_detectado != respostaCorretaDoExercicio)
                        {
                            speakingUI.ReduzirTentativa();
                            int chances = speakingUI.ObterTentativasRestantes();

                            string erroTexto = "Você escolheu ou pronunciou a alternativa errada. Tente responder novamente!";

                            // Não mostra palavras erradas quando a opção detectada foi outra
                            speakingUI.AtualizarTextoFeedback(erroTexto, null);

                            if (!modoRevisao)
                            {
                                if (chances == 1 && botaoRepetirFalaNPC != null)
                                    botaoRepetirFalaNPC.gameObject.SetActive(true);
                            }

                            if (chances > 0)
                            {
                                confirmarResposta.interactable = true;
                                return;
                            }
                            else
                            {
                                speakingUI.MostrarFeedbackFimTentativas();
                                speakingUI.BloquearSpeaking();
                                RegistrarErroParaRevisao();
                            }
                        }
                        else if (resultado.acuracia < 70f)
                        {
                            speakingUI.ReduzirTentativa();
                            int chances = speakingUI.ObterTentativasRestantes();

                            speakingUI.MostrarFeedbackPronuncia(resultado.palavras_erradas, false);

                            if (chances > 0)
                            {
                                confirmarResposta.interactable = true;
                                return;
                            }
                            else
                            {
                                speakingUI.MostrarFeedbackFimTentativas();
                                speakingUI.BloquearSpeaking();
                                RegistrarErroParaRevisao();
                            }
                        }
                        else
                        {
                            speakingUI.MostrarFeedbackPronuncia(resultado.palavras_erradas, true);
                            speakingUI.BloquearSpeaking();
                            acertouExercicio = true;
                        }
                    }
                }
            }
            else if (exercicioBlocos.activeSelf)
            {
                if (blocosUI != null)
                {
                    bool correto = blocosUI.VerificarResposta();

                    if (correto)
                    {
                        Debug.Log("Exercicio acertado!");

                        blocosUI.BloquearBlocos();

                        acertouExercicio = true;
                    }
                    else
                    {
                        int chances = blocosUI.ObterTentativasRestantes();

                        if (chances > 0)
                        {
                            confirmarResposta.interactable = true;
                            return;
                        }
                        else
                        {
                            blocosUI.BloquearBlocos();

                            if (blocosUI.textoFeedback != null)
                            {
                                blocosUI.textoFeedback.text +=
                                    "\nYou have used all your chances. You can try again later in the revision section.";
                            }

                            RegistrarErroParaRevisao();

                            Debug.Log("Acabaram as chances nos blocos.");
                        }
                    }
                }
            }
            else if (exercicioCompletarFrase != null && exercicioCompletarFrase.activeSelf)
            {
                if (completarFraseUI == null)
                {
                    Debug.LogError("Associe o CompletarFraseUI no ModalExercicio.");
                    confirmarResposta.interactable = true;
                    return;
                }

                // Primeiro verificamos se todas as lacunas foram preenchidas.
                if (!completarFraseUI.Respondeu())
                {
                    completarFraseUI.MostrarFeedback(
                        "Complete every blank before confirming.",
                        Color.yellow);
                    confirmarResposta.interactable = true;
                    return;
                }

                // Resposta correta: bloqueia a interface e registra o acerto
                // no fluxo geral do ModalExercicio.
                if (completarFraseUI.EstaCorreto())
                {
                    completarFraseUI.MostrarFeedback(
                        "Good job! You got the answer right.",
                        CoresFeedbackExercicio.Correto);
                    completarFraseUI.BloquearOpcoes();
                    acertouExercicio = true;
                }
                else
                {
                    // Resposta incorreta: desconta uma tentativa.
                    completarFraseUI.ReduzirTentativa();
                    int chances = completarFraseUI.ObterTentativasRestantes();

                    if (chances > 0)
                    {
                        completarFraseUI.MostrarFeedback(
                            $"Not quite. Try again! Attempts remaining: {chances}",
                            CoresFeedbackExercicio.Incorreto);
                        confirmarResposta.interactable = true;
                        return;
                    }

                    // Sem tentativas: bloqueia o exercício e envia para revisão.
                    completarFraseUI.MostrarFeedback(
                        "You have used all your chances. You can try again later in the revision section.",
                        CoresFeedbackExercicio.Incorreto);
                    completarFraseUI.BloquearOpcoes();
                    RegistrarErroParaRevisao();
                }
            }
            else if (exercicioWriting != null && exercicioWriting.activeSelf)
            {
                if (writingUI == null)
                {
                    Debug.LogError("Associe o WritingUI no ModalExercicio.");
                    confirmarResposta.interactable = true;
                    return;
                }

                if (!writingUI.SalvarResposta())
                {
                    if (writingUI.RespostaVazia() && modalAvisoCampoVazio != null)
                        modalAvisoCampoVazio.SetActive(true);

                    confirmarResposta.interactable = true;
                    return;
                }

                string respostaJson;
                writingUI.BloquearResposta();
                try
                {
                    respostaJson = await new BackendManager().AvaliarWriting(exercicioAtual.enunciado,
                        ((ExercicioWriting)exercicioAtual).respostaJogador, DadosJogador.nivelUsuario);
                }
                finally
                {
                    if (ExercicioVigente(versao)) writingUI.LiberarResposta();
                }

                if (!ExercicioVigente(versao))
                    return;

                if (string.IsNullOrWhiteSpace(respostaJson))
                {
                    writingUI.MostrarFeedback("The answer could not be evaluated. Please try again.");
                    confirmarResposta.interactable = true;
                    return;
                }

                SpeakingResult resultadoWriting = JsonUtility.FromJson<SpeakingResult>(respostaJson);
                if (resultadoWriting == null || string.IsNullOrWhiteSpace(resultadoWriting.feedback))
                {
                    Debug.LogError("Resposta inválida recebida do servidor de Writing.");
                    writingUI.MostrarFeedback("The answer could not be evaluated. Please try again.");
                    confirmarResposta.interactable = true;
                    return;
                }

                writingUI.MostrarFeedback(resultadoWriting.feedback, resultadoWriting.correto);
                if (!resultadoWriting.correto)
                {
                    writingUI.ReduzirTentativa();
                    int chances = writingUI.ObterTentativasRestantes();

                    MostrarBotaoRepetirNaUltimaTentativa(chances);

                    if (chances > 0)
                    {
                        confirmarResposta.interactable = true;
                        return;
                    }

                    writingUI.MostrarFeedback(
                        resultadoWriting.feedback +
                        "\nYou have used all your chances. You can try again later in the revision section.", false
                    );
                    writingUI.BloquearResposta();
                    RegistrarErroParaRevisao();
                }
                else
                {
                    writingUI.BloquearResposta();
                    acertouExercicio = true;
                }
            }
            RegistrarResultadoExercicio(acertouExercicio);
            confirmarResposta.interactable = true;
            MudarBotaoParaOK();
        }
    }

    private void RegistrarResultadoExercicio(bool acertou)
    {
        if (resultadoRoteiroEmTeste != null)
        {
            resultadoRoteiroEmTeste(acertou);
            return;
        }
        if (!modoRevisao)
            GerenciadorProgressao.Instance?.RegistrarResultado(exercicioAtual, acertou, npcAtual);

        else if (acertou)
            GerenciadorProgressao.Instance?.RecuperarAcerto(exercicioAtual, npcAtual);
    }

    private void MudarBotaoParaOK()
    {
        aguardandoOkFinal = true;

        if (confirmarResposta != null)
        {
            confirmarResposta.interactable = true;

            TextMeshProUGUI textoBotao = confirmarResposta.GetComponentInChildren<TextMeshProUGUI>();
            if (textoBotao != null)
            {
                textoBotao.text = "OK";
            }
        }
    }

    private void MostrarBotaoRepetirNaUltimaTentativa(int tentativasRestantes)
    {
        if (modoRevisao ||
            tentativasRestantes != 1 ||
            botaoRepetirFalaNPC == null ||
            npcAtual == null ||
            string.IsNullOrWhiteSpace(npcAtual.ultimaFraseDita))
            return;

        botaoRepetirFalaNPC.gameObject.SetActive(true);
    }

    private async void RepetirUltimaFala()
    {
        int versao = versaoExercicio;
        if (!ExercicioVigente(versao) || exercicioFinalizado)
            return;

        botaoRepetirFalaNPC.interactable = false;

        // esconde legenda grande
        ModalLegenda legendaGrande = FindObjectOfType<ModalLegenda>();

        if (legendaGrande != null)
            legendaGrande.gameObject.SetActive(false);

        // mostra legenda pequena
        if (speakingUI != null && speakingUI.modalLegendaNPC != null)
        {
            GameObject legendaPequena = speakingUI.modalLegendaNPC;

            legendaPequena.SetActive(true);
            legendaPequena.transform.SetAsLastSibling();

            RectTransform rect = legendaPequena.GetComponent<RectTransform>();

            ModalLegenda legenda =
                legendaPequena.GetComponent<ModalLegenda>();

            legenda.fonteLegenda.text = npcAtual.nomeExibicaoLegenda;
            legenda.textoLegenda.text = npcAtual.ultimaFraseDita;
        }

        try
        {
            await npcAtual.FalarFraseCustomizada(npcAtual.ultimaFraseDita);
        }
        catch (System.OperationCanceledException)
        {
        }
        finally
        {
            if (ExercicioDaVisita(versao) && botaoRepetirFalaNPC != null)
                botaoRepetirFalaNPC.interactable = true;
        }
    }

    private void RegistrarErroParaRevisao()
    {
        if (resultadoRoteiroEmTeste == null && !modoRevisao)
        {
            if (RevisaoManager.Instance != null)
            {
                if (exercicioAtual != null)
                {
                    string contexto = "";

                    if (tipoAtual == TipoExercicio.Speaking ||
                        tipoAtual == TipoExercicio.Alternativas ||
                        tipoAtual == TipoExercicio.Writing)
                    {
                        if (npcAtual != null)
                        {
                            contexto = npcAtual.ultimaFraseDita;
                        }
                    }

                    RevisaoManager.Instance.RegistrarErro(
                        tipoAtual,
                        exercicioAtual,
                        contexto,
                        npcAtual
                    );
                }
            }
            else
            {
                Debug.LogError(
                    "RevisaoManager não está disponível para registrar o exercício incorreto."
                );
            }
        }
    }

    public void Abrir(
        TipoExercicio tipo,
        ExercicioBase ex,
        InteracaoNPC npc,
        bool revisao = false,
        bool faseAssociacao = false,
        string contextoVisual = null,
        System.Action<bool?> resultadoEmTeste = null)
    {
        if (resultadoEmTeste != null)
        {
            bool visitaDinamica = CheckpointDinamicoEditor.Ativo?.CorrespondeAoAtendimentoAtual() == true;
            bool pilotoIsolado = CheckpointDinamicoEditor.Ativo == null && CheckpointJogo.Instance == null
                && npc is VisitorCenterNPC && SessaoCenario.Atual.Nivel == "A1";
            if (!visitaDinamica && !pilotoIsolado)
            {
                if (ModoVR)
                    Debug.LogWarning($"[RV/Exercicio] checkpoint da visita indisponivel para modalidade={tipo}.", this);
                throw new System.InvalidOperationException("O apresentador dinamico exige o checkpoint da visita ativa.");
            }
        }
        if (npc == null || !npc.PertenceAoCenarioAtivo)
            throw new System.OperationCanceledException("Exercício de uma visita inativa.");

        try
        {
            resultadoRoteiroEmTeste = resultadoEmTeste;
            AbrirConteudo(tipo, ex, npc, revisao, faseAssociacao, contextoVisual);
        }
        catch (System.Exception erro)
        {
            if (ModoVR) Debug.LogError($"[RV/Exercicio] abertura falhou modalidade={tipo}: {erro.Message}", this);
            resultadoRoteiroEmTeste = null;
            RestaurarApresentacaoModal();
            if (panel != null) panel.SetActive(false);
            throw;
        }
    }

    private void AbrirConteudo(TipoExercicio tipo, ExercicioBase ex, InteracaoNPC npc,
        bool revisao, bool faseAssociacao, string contextoVisual)
    {
        RestaurarApresentacaoModal();
        visitaExercicio = SessaoCenario.Atual.Versao;
        versaoExercicio++;
        tipoAtual = tipo;
        exercicioAtual = ex;
        npcAtual = npc;
        modoRevisao = revisao;

        if (tipo == TipoExercicio.Associacao
            && !revisao
            && !faseAssociacao
            && resultadoRoteiroEmTeste == null
            && RevisaoManager.Instance != null
            && RevisaoManager.Instance.DeveAdiarAssociacoes)
        {
            RevisaoManager.Instance.RegistrarAssociacao(
                ex as ExercicioAssociacao,
                npc
            );
            exercicioFinalizado = true;
            return;
        }

        if (ModoVR || tipo == TipoExercicio.Associacao || npc is RestaurantWaiterNPC)
        {
            if (tipo == TipoExercicio.Associacao)
                GarantirPainelAssociacao();
            if (panel.transform is RectTransform rect)
                apresentacaoModal = new ApresentacaoModal(rect, ModoVR,
                    lateral: !revisao && !ModoVR && tipo != TipoExercicio.Associacao);
        }

        if (enunciado != null && ex != null)
        {
            enunciado.text = revisao && contextoVisual != null
                ? "Context: " + contextoVisual + "\n\n" + ex.enunciado
                : ex.enunciado;
        }

        if (crosshair != null)
        {
            crosshair.SetActive(false);
        }

        exercicioFinalizado = false;
        panel.SetActive(true);
#if UNITY_EDITOR
        if (ModoVR && ModoJogoManager.Instance?.CameraDaInterfaceRV is Camera cameraRV && cameraRV != null)
        {
            var canvas = panel.GetComponentInParent<Canvas>(true);
            Debug.Log($"[RV/Exercício] modalidade={tipo} visívelNaHierarquia={panel.activeInHierarchy} " +
                $"canvas={canvas?.rootCanvas?.renderMode} centro={cameraRV.WorldToViewportPoint(panel.transform.position):F2}", panel);
        }
#endif

        aguardandoOkFinal = false;

        if (confirmarResposta != null)
        {
            TextMeshProUGUI textoBotao = confirmarResposta.GetComponentInChildren<TextMeshProUGUI>();
            if (textoBotao != null)
                textoBotao.text = tipo == TipoExercicio.Associacao ? "Continue" : textoOriginalBotao;

            confirmarResposta.interactable = tipo != TipoExercicio.Associacao;
        }

        if (exercicioAlternativas != null)
            exercicioAlternativas.SetActive(false);
        if (exercicioSpeaking != null)
            exercicioSpeaking.SetActive(false);
        if (exercicioBlocos != null)
            exercicioBlocos.SetActive(false);
        if (exercicioWriting != null)
            exercicioWriting.SetActive(false);
        if (exercicioAssociacao != null)
            exercicioAssociacao.SetActive(false);
        if (exercicioCompletarFrase != null)
            exercicioCompletarFrase.SetActive(false);

        if (botaoRepetirFalaNPC != null)
        {
            botaoRepetirFalaNPC.interactable = true;
            botaoRepetirFalaNPC.gameObject.SetActive(false);
        }
        if (modalAvisoCampoVazio != null)
            modalAvisoCampoVazio.SetActive(false);

        if (tipo == TipoExercicio.Alternativas)
        {
            titulo.text = "Multiple Choice Exercise";
            exercicioAlternativas.SetActive(true);
            alternativasUI.Setup((ExercicioAlternativas)ex);
        }
        else if (tipo == TipoExercicio.Speaking)
        {
            titulo.text = "Speaking Exercise";
            exercicioSpeaking.SetActive(true);
            speakingUI.InicializarExercicio((ExercicioSpeaking)ex, npc);

            if (modoRevisao)
            {
                if (speakingUI.botaoRepetirFalaNPC != null)
                {
                    speakingUI.botaoRepetirFalaNPC.gameObject.SetActive(false);
                }
            }
        }
        else if (tipo == TipoExercicio.Blocos)
        {
            titulo.text = "Ordering Exercise";
            exercicioBlocos.SetActive(true);
            blocosUI.InicializarExercicio((ExercicioBlocos)ex, embaralhar: resultadoRoteiroEmTeste != null);
        }
        else if (tipo == TipoExercicio.Writing)
        {
            if (exercicioWriting == null || writingUI == null)
                throw new System.InvalidOperationException("Configure o painel e o WritingUI no ModalExercicio.");

            titulo.text = "Writing Exercise";
            exercicioWriting.SetActive(true);
            writingUI.InicializarExercicio((ExercicioWriting)ex);
        }
        else if (tipo == TipoExercicio.Associacao)
        {
            titulo.text = "Matching Exercise";
            exercicioAssociacao.SetActive(true);
            associacaoUI.EstadoFinalizado -= AtualizarBotaoContinueAssociacao;
            associacaoUI.EstadoFinalizado += AtualizarBotaoContinueAssociacao;
            associacaoUI.ResultadoDefinitivo -= RegistrarResultadoAssociacao;
            associacaoUI.ResultadoDefinitivo += RegistrarResultadoAssociacao;
            if (!associacaoUI.InicializarExercicio((ExercicioAssociacao)ex,
                enunciado != null ? enunciado.rectTransform : null,
                confirmarResposta != null ? confirmarResposta.transform as RectTransform : null))
                Debug.LogError("Não foi possível inicializar o exercício de associação.");
            else if (resultadoRoteiroEmTeste == null && !modoRevisao && GerenciadorProgressao.Instance?.ResultadoRegistrado(ex, npc) is bool acertou)
            {
                associacaoUI.RestaurarResultado(acertou);
                if (confirmarResposta != null)
                    confirmarResposta.interactable = true;
            }
        }
        else if (tipo == TipoExercicio.CompletarFrase)
        {
            if (exercicioCompletarFrase == null || completarFraseUI == null)
                throw new System.InvalidOperationException("Configure o painel e o CompletarFraseUI no ModalExercicio.");

            titulo.text = "Complete the Sentence";
            if (revisao) CheckpointJogo.Instance?.DiagnosticarEtapa("review phrase: activate exercise panel");
            exercicioCompletarFrase.SetActive(true);
            if (revisao) CheckpointJogo.Instance?.DiagnosticarEtapa(
                $"review phrase: initialize controls (panel_active={exercicioCompletarFrase.activeInHierarchy})");
            bool inicializado = completarFraseUI.InicializarExercicio((ExercicioCompletarFrase)ex);
            if (revisao) CheckpointJogo.Instance?.DiagnosticarEtapa($"review phrase: initialized={inicializado}");
            if (revisao && !inicializado)
                throw new System.InvalidOperationException("Completar Frase: painel, lacunas ou opcoes indisponiveis na revisao.");
        }
    }

    private void GarantirPainelAssociacao()
    {
        if (exercicioAssociacao == null)
        {
            GameObject painel = new GameObject(
                "ExercicioAssociacao",
                typeof(RectTransform));
            painel.transform.SetParent(panel.transform, false);

            RectTransform rect = painel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            exercicioAssociacao = painel;
        }

        if (associacaoUI == null)
            associacaoUI = exercicioAssociacao.GetComponent<AssociacaoUI>();
        if (associacaoUI == null)
            associacaoUI = exercicioAssociacao.AddComponent<AssociacaoUI>();
    }

    private void OnDisable() => RestaurarApresentacaoModal();

    private void RestaurarApresentacaoModal()
    {
        var apresentacao = apresentacaoModal;
        apresentacaoModal = null;
        apresentacao?.Restaurar();
    }

    private sealed class ApresentacaoModal
    {
        private readonly RectTransform rect;
        private readonly Transform pai;
        private readonly Vector2 ancoraMin, ancoraMax, pivo, tamanho;
        private readonly Vector3 posicao, escala;
        private readonly Quaternion rotacao;

        internal ApresentacaoModal(RectTransform rect, bool vr, bool lateral)
        {
            this.rect = rect;
            pai = rect.parent;
            ancoraMin = rect.anchorMin;
            ancoraMax = rect.anchorMax;
            pivo = rect.pivot;
            tamanho = rect.sizeDelta;
            posicao = rect.anchoredPosition3D;
            escala = rect.localScale;
            rotacao = rect.localRotation;

            Vector2 dimensoes = rect.rect.size;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
            rect.sizeDelta = dimensoes;
            rect.anchoredPosition3D = new Vector3(0f, 0f, posicao.z);
            if (!vr)
            {
                if (lateral && pai is RectTransform area && area.rect.width > 0f && dimensoes.x > 0f)
                {
                    float largura = dimensoes.x * Mathf.Abs(escala.x);
                    float fator = Mathf.Min(1f, area.rect.width * 0.58f / Mathf.Max(1f, largura));
                    rect.localScale = escala * fator;
                    float margemDireita = area.rect.width * 0.04f;
                    rect.anchoredPosition3D = new Vector3((area.rect.width - largura * fator) / 2f - margemDireita, 0f, posicao.z);
                }
                return;
            }

            // Mantém a superfície do Canvas e seus alvos de interação juntos.
            if (dimensoes.x > 0f && dimensoes.y > 0f)
                rect.localScale = Vector3.one * Mathf.Min(690f / dimensoes.x, 570f / dimensoes.y);
            rect.localRotation = Quaternion.identity;
            rect.anchoredPosition3D = new Vector3(0f, 0f, -100f);
            var modo = ModoJogoManager.Instance;
            if (modo != null) modo.ApresentarExercicioSobreMesaRV(rect);
        }

        internal void Restaurar()
        {
            if (rect == null) return;
            var modo = ModoJogoManager.Instance;
            if (modo != null) modo.RetirarExercicioSobreMesaRV(rect);
            rect.anchorMin = ancoraMin;
            rect.anchorMax = ancoraMax;
            rect.pivot = pivo;
            rect.sizeDelta = tamanho;
            rect.anchoredPosition3D = posicao;
            rect.localRotation = rotacao;
            rect.localScale = escala;
        }
    }

    private void AtualizarBotaoContinueAssociacao()
    {
        if (confirmarResposta != null && associacaoUI != null)
            confirmarResposta.interactable = associacaoUI.PodeContinuar;
    }

    private void RegistrarResultadoAssociacao(bool acertou)
    {
        if (!ExercicioVigente(versaoExercicio) || exercicioFinalizado || tipoAtual != TipoExercicio.Associacao)
            return;

        if (!acertou)
            RegistrarErroParaRevisao();
        RegistrarResultadoExercicio(acertou);
        if (resultadoRoteiroEmTeste != null) return;
        if (modoRevisao)
            RevisaoManager.Instance?.RegistrarAssociacaoRevisada(exercicioAtual, npcAtual);
        else
            CheckpointJogo.Instance?.CapturarRespostaDaAssociacao(exercicioAtual, npcAtual);
    }

    public void Fechar()
    {
        if (exercicioFinalizado || !ExercicioDaVisita(versaoExercicio))
            return;

        RestaurarEnunciadoExibido(versaoExercicio);
        versaoExercicio++;
        exercicioFinalizado = true;
        resultadoRoteiroEmTeste = null;

        checkpointDinamico = null;
        RestaurarApresentacaoModal();
        if (panel != null)
            panel.SetActive(false);
        Time.timeScale = 1f;

        // Esconde a legenda pequena do Repeat
        if (speakingUI != null && speakingUI.modalLegendaNPC != null)
        {
            speakingUI.modalLegendaNPC.SetActive(false);
        }

        // O cursor do mouse só é controlado no modo desktop.
        // No VR, a seleção dos elementos da interface fica a cargo dos ray interactors.
        if (!ModoVR)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void FinalizarExercicio()
    {

        if (checkpointDinamico != null)
        {
            if (tipoAtual == TipoExercicio.Speaking && !modoRevisao && confirmarResposta.interactable
                && !aguardandoOkFinal && ExercicioVigente(versaoExercicio))
                _ = PularSpeakingDinamico(versaoExercicio);
            return;
        }
        if (tipoAtual == TipoExercicio.Speaking && !modoRevisao && !exercicioFinalizado && ExercicioVigente(versaoExercicio))
        {
            if (resultadoRoteiroEmTeste != null)
                resultadoRoteiroEmTeste(null);
            else
                GerenciadorProgressao.Instance?.RegistrarExercicioPulado(exercicioAtual, npcAtual);
        }
        Fechar();
    }
}

internal static class CoresFeedbackExercicio
{
    internal static readonly Color Correto = new Color32(46, 125, 50, 255);
    internal static readonly Color Incorreto = new Color32(198, 40, 40, 255);
    internal static readonly Color Neutro = Color.black;

    internal static Color Para(bool? correto) =>
        correto.HasValue ? (correto.Value ? Correto : Incorreto) : Neutro;
}
