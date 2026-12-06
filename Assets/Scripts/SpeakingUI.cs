using UnityEngine;
using UnityEngine.UI;
using System.Threading.Tasks;
using TMPro;
using System;
using System.Text;
using System.Collections.Generic;

public class SpeakingUI : MonoBehaviour
{
    public enum TipoSpeaking
    {
        ComOpcoes,
        Livre
    }

    public TipoSpeaking tipoSpeaking;
    public Button botaoMicrofone;
    public GameObject modalLegendaNPC;
    public GameObject microfoneIcon;
    public TextMeshProUGUI[] textosOpcoesFala;
    private InteracaoNPC npcAtivo;
    public GameObject ondasSom;
    public bool gravando = false;
    private AudioClip clipGravado;
    private string dispositivoGravacao;
    public TextMeshProUGUI statusGravacao;
    public int frequenciaAmostragem = 16000;
    public int tempoMaximoGravacao = 10;

    public ModalErroSpeaking modalErroSpeaking;
    
    public ModalExercicio modalExercicio;
    public Button pularEx;
    
    // ✨ Novo/Modificado: Guardará os bytes prontos do áudio gravado
    private byte[] dadosAudioWav; 
    
    public Button botaoRepetirFalaNPC; 
    public TextMeshProUGUI textoFeedback;
    private int ultimosFrames;
    private double capturaIniciada;
    private int tentativesRestantes = 3;
    private ExercicioSpeaking dadosExercicioAtual;
    private bool bloqueado = false;
    private RectTransform areaOpcoes;
    private ScrollRect rolagemOpcoes;
    private RectTransform janelaOpcoes;
    private Image alvoRolagemOpcoes;
    private readonly Vector3[] cantosLayout = new Vector3[4];
    private float alturaOpcoes;

    void Start()
    {
        botaoMicrofone.onClick.AddListener(ToggleGravacao);
        if (pularEx != null && modalExercicio != null)
        {
            pularEx.onClick.AddListener(PularExercicio);
        }

        ondasSom.SetActive(false);
        statusGravacao.text = "Press the microphone to start recording.";

        Debug.Log($"Speaking: dispositivos disponíveis={Microphone.devices.Length}.", this);
    }

    private void Update()
    {
        if (!gravando) return;
        RegistrarPosicaoMicrofone();
        double decorrido = Time.realtimeSinceStartupAsDouble - capturaIniciada;
        if (decorrido >= Mathf.Max(1, tempoMaximoGravacao) || (decorrido >= 2 && ultimosFrames == 0))
            PararGravacao();
    }

    private void OnDisable()
    {
        if (gravando) CancelarGravacao();
    }

    private void RegistrarPosicaoMicrofone()
    {
        ultimosFrames = Mathf.Max(ultimosFrames, Microphone.GetPosition(dispositivoGravacao));
    }

    private string NormalizarPalavra(string palavra)
    {
        return palavra
            .ToLower()
            .Replace(".", "")
            .Replace(",", "")
            .Replace("?", "")
            .Replace("!", "")
            .Replace(":", "")
            .Replace(";", "")
            .Replace("\n", "")
            .Replace("\r", "")
            .Trim();
    }

    public void MostrarFeedbackPronuncia(List<string> palavrasErradas, bool passou)
    {
        if (dadosExercicioAtual == null || textoFeedback == null) return;

        string fraseCorreta = dadosExercicioAtual.opcoesFala[dadosExercicioAtual.respostaCorreta]
            .Replace("\n", "")
            .Replace("\r", "")
            .Trim();

        string[] palavras = fraseCorreta.Split(' ');

        List<string> erradasNormalizadas = new List<string>();

        if (palavrasErradas != null)
        {
            foreach (string p in palavrasErradas)
            {
                string limpa = NormalizarPalavra(p);

                if (!string.IsNullOrEmpty(limpa))
                    erradasNormalizadas.Add(limpa);
            }
        }

        StringBuilder boas = new StringBuilder();
        StringBuilder ruins = new StringBuilder();

        foreach (string palavra in palavras)
        {
            string limpa = palavra.Trim();
            string normal = NormalizarPalavra(limpa);

            if (string.IsNullOrEmpty(normal)) continue;

            if (erradasNormalizadas.Contains(normal))
                ruins.Append($"<color=#C62828><b>{limpa}</b></color> ");
            else
                boas.Append($"<color=#2E7D32><b>{limpa}</b></color> ");
        }

        StringBuilder feedbackFinal = new StringBuilder();

        if (passou)
            feedbackFinal.Append("<color=#2E7D32>Good job! Your answer was accepted.</color>");
        else
            feedbackFinal.Append("<color=#C62828>The sentence is correct, but some words need more practice.</color>");

        if (boas.Length > 0)
        {
            feedbackFinal.Append("\n<size=80%><color=#2E7D32>Good words:</color></size> ");
            feedbackFinal.Append(boas);
        }

        if (ruins.Length > 0)
        {
            feedbackFinal.Append("\n<size=80%><color=#C62828>Words to practice:</color></size> ");
            feedbackFinal.Append(ruins);
        }

        DefinirFeedback(feedbackFinal.ToString());
    }

    public void InicializarExercicio(ExercicioSpeaking ex, InteracaoNPC npcQueChamou)
    {
        dadosExercicioAtual = ex;
        tipoSpeaking = ex.modoLivre
            ? TipoSpeaking.Livre
            : TipoSpeaking.ComOpcoes;
        npcAtivo = npcQueChamou;
        tentativesRestantes = 3;
        dadosAudioWav = null;
        bloqueado = false;
        botaoMicrofone.interactable = true;
        statusGravacao.text = "Press the microphone to start recording.";
        DefinirFeedback(string.Empty);

        // ✨ Se a sua legenda pequena estiver ligada de um exercício anterior, desativa ela aqui
        if (modalLegendaNPC != null)
        {
            modalLegendaNPC.SetActive(false);
        }

        if (botaoRepetirFalaNPC != null)
        {
            botaoRepetirFalaNPC.gameObject.SetActive(false);
        }

        if (pularEx != null)
            pularEx.interactable = true;

        if (tipoSpeaking == TipoSpeaking.ComOpcoes && modalExercicio != null
            && textosOpcoesFala != null && textosOpcoesFala.Length > 0 && textosOpcoesFala[0] != null
            && ex.opcoesFala != null && ex.opcoesFala.Count > textosOpcoesFala.Length)
        {
            var modelo = textosOpcoesFala[0];
            int quantidadeAnterior = textosOpcoesFala.Length;
            Array.Resize(ref textosOpcoesFala, ex.opcoesFala.Count);
            for (int i = quantidadeAnterior; i < textosOpcoesFala.Length; i++)
                textosOpcoesFala[i] = Instantiate(modelo, modelo.transform.parent, false);
        }

        if (textosOpcoesFala != null)
        {
            for (int i = 0; i < textosOpcoesFala.Length; i++)
            {
                TextMeshProUGUI textoOpcao = textosOpcoesFala[i];
                if (textoOpcao == null)
                    continue;

                if (tipoSpeaking == TipoSpeaking.ComOpcoes &&
                    ex.opcoesFala != null &&
                    i < ex.opcoesFala.Count)
                {
                    textoOpcao.gameObject.SetActive(true);
                    textoOpcao.text = ex.opcoesFala[i];
                }
                else
                {
                    textoOpcao.gameObject.SetActive(false);
                }
            }
        }

        AtualizarVisibilidadeContainerOpcoes(tipoSpeaking == TipoSpeaking.ComOpcoes);
        if (tipoSpeaking == TipoSpeaking.ComOpcoes)
            PrepararLayoutOpcoes();
    }

    private void PrepararLayoutOpcoes()
    {
        if (modalExercicio == null || modalExercicio.enunciado == null || botaoMicrofone == null
            || textosOpcoesFala == null || textosOpcoesFala.Length == 0 || textosOpcoesFala[0] == null)
            return;

        if (janelaOpcoes == null)
        {
            if (textosOpcoesFala[0].transform.parent is not RectTransform area
                || area.parent is not RectTransform painel)
                return;
            foreach (var opcao in textosOpcoesFala)
                if (opcao == null || opcao.transform.parent != area)
                    return;

            areaOpcoes = area;
            var janela = new GameObject("Área visível das opções", typeof(RectTransform),
                typeof(LayoutElement), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            janela.layer = area.gameObject.layer;
            janelaOpcoes = (RectTransform)janela.transform;
            janelaOpcoes.SetParent(painel, false);
            janelaOpcoes.SetSiblingIndex(area.GetSiblingIndex());
            janelaOpcoes.anchorMin = janelaOpcoes.anchorMax = janelaOpcoes.pivot = new Vector2(0.5f, 1f);
            janelaOpcoes.localPosition = new Vector3(janelaOpcoes.localPosition.x,
                janelaOpcoes.localPosition.y, area.localPosition.z);
            janela.GetComponent<LayoutElement>().ignoreLayout = true;
            alvoRolagemOpcoes = janela.GetComponent<Image>();
            alvoRolagemOpcoes.color = Color.clear;
            if (area.TryGetComponent<LayoutGroup>(out var layout))
                layout.enabled = false;
            area.SetParent(janelaOpcoes, false);
            area.anchorMin = area.anchorMax = area.pivot = new Vector2(0.5f, 1f);
            area.localPosition = Vector3.zero;

            rolagemOpcoes = janela.GetComponent<ScrollRect>();
            rolagemOpcoes.viewport = janelaOpcoes;
            rolagemOpcoes.content = area;
            rolagemOpcoes.horizontal = false;
            rolagemOpcoes.movementType = ScrollRect.MovementType.Clamped;
            rolagemOpcoes.scrollSensitivity = 30f;
        }

        const float margem = 12f;
        const float espacoEntreOpcoes = 8f;
        janelaOpcoes.gameObject.SetActive(true);
        float largura = ((RectTransform)janelaOpcoes.parent).rect.width;
        janelaOpcoes.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, largura);
        areaOpcoes.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, largura);
        alturaOpcoes = margem;
        foreach (var opcao in textosOpcoesFala)
        {
            if (opcao == null || !opcao.gameObject.activeSelf)
                continue;
            opcao.textWrappingMode = TextWrappingModes.Normal;
            var rect = opcao.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            float larguraTexto = Mathf.Max(1f, largura - 2f * margem);
            float altura = Mathf.Ceil(opcao.GetPreferredValues(opcao.text, larguraTexto, 0f).y) + 2f;
            rect.sizeDelta = new Vector2(larguraTexto, altura);
            rect.anchoredPosition = new Vector2(0f, -alturaOpcoes);
            alturaOpcoes += altura + espacoEntreOpcoes;
        }
        alturaOpcoes += margem - espacoEntreOpcoes;
        areaOpcoes.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, alturaOpcoes);
        modalExercicio.enunciado.ForceMeshUpdate();
        AjustarJanelaOpcoes();
        rolagemOpcoes.StopMovement();
        areaOpcoes.anchoredPosition = Vector2.zero;
    }

    private void LateUpdate()
    {
        if (janelaOpcoes != null && janelaOpcoes.gameObject.activeSelf)
            AjustarJanelaOpcoes();
    }

    private void AjustarJanelaOpcoes()
    {
        const float separacao = 14f;
        var painel = (RectTransform)janelaOpcoes.parent;
        var enunciado = modalExercicio.enunciado;
        float topo = painel.InverseTransformPoint(enunciado.transform.TransformPoint(enunciado.textBounds.min)).y
            - separacao;
        ((RectTransform)botaoMicrofone.transform).GetWorldCorners(cantosLayout);
        float baseJanela = painel.InverseTransformPoint(cantosLayout[1]).y + separacao;
        float altura = Mathf.Min(alturaOpcoes, Mathf.Max(0f, topo - baseJanela));
        if (!Mathf.Approximately(janelaOpcoes.rect.height, altura))
            janelaOpcoes.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, altura);
        janelaOpcoes.anchoredPosition = new Vector2(0f, topo - painel.rect.yMax);
        bool precisaRolar = altura > 0f && altura < alturaOpcoes;
        rolagemOpcoes.vertical = precisaRolar;
        alvoRolagemOpcoes.raycastTarget = precisaRolar;
        if (!precisaRolar)
            areaOpcoes.anchoredPosition = Vector2.zero;
    }

    private void AtualizarVisibilidadeContainerOpcoes(bool ativo)
    {
        if (textosOpcoesFala == null || textosOpcoesFala.Length == 0 || textosOpcoesFala[0] == null)
            return;

        Transform container = textosOpcoesFala[0].transform.parent;
        if (container == null)
            return;

        foreach (TextMeshProUGUI textoOpcao in textosOpcoesFala)
        {
            if (textoOpcao == null || textoOpcao.transform.parent != container)
                return;
        }

        container.gameObject.SetActive(ativo);
        if (janelaOpcoes != null)
            janelaOpcoes.gameObject.SetActive(ativo);
    }

    public void PrepararParaNivelamento()
    {
        if (gravando)
            CancelarGravacao();

        dadosAudioWav = null;
        bloqueado = false;



        if (textoFeedback != null)
            textoFeedback.text = "";

        if (statusGravacao != null)
            statusGravacao.text = "Press the microphone to start recording.";

        if (botaoMicrofone != null)
            botaoMicrofone.interactable = true;

        //if (pularEx != null)
            //pularEx.interactable = false;

        if (botaoRepetirFalaNPC != null)
            botaoRepetirFalaNPC.gameObject.SetActive(false);

        if (modalLegendaNPC != null)
            modalLegendaNPC.SetActive(false);

        if (textosOpcoesFala != null)
        {
            foreach (TextMeshProUGUI textoOpcao in textosOpcoesFala)
            {
                if (textoOpcao != null)
                    textoOpcao.gameObject.SetActive(false);
            }
        }

        AtualizarVisibilidadeContainerOpcoes(false);
    }

    public byte[] ObterAudioWav()
    {
        return dadosAudioWav == null ? null : (byte[])dadosAudioWav.Clone();
    }

    public void CancelarGravacao()
    {
        if (gravando)
            Microphone.End(dispositivoGravacao);

        gravando = false;
        dadosAudioWav = null;

        if (statusGravacao != null)
            statusGravacao.text = "Recording cancelled.";
        if (microfoneIcon != null)
            microfoneIcon.SetActive(true);
        if (ondasSom != null)
            ondasSom.SetActive(false);
        if (botaoMicrofone != null)
            botaoMicrofone.interactable = true;
    }

    public int ObterIndiceCorreto() => dadosExercicioAtual.respostaCorreta;
    public int ObterTentativasRestantes() => tentativesRestantes;
    public void ReduzirTentativa() => tentativesRestantes--;

    // ✨ ESSA É A FUNÇÃO PRINCIPAL que o ModalExercicio vai chamar agora usando 'await'
    public async Task<SpeakingResult> VerificarRespostaWhisper(System.Func<bool> aindaVigente = null)
    {
        if (dadosExercicioAtual == null || dadosAudioWav == null || dadosAudioWav.Length == 0)
        {
            statusGravacao.text = "Please record your answer first!";
            if (!bloqueado && botaoMicrofone != null)
                botaoMicrofone.interactable = true;
            return null;
        }

        if (botaoMicrofone != null)
            botaoMicrofone.interactable = false;

        statusGravacao.text = tipoSpeaking == TipoSpeaking.Livre
            ? "Analyzing your answer..."
            : "Analyzing speech accuracy...";

        BackendManager backendManager = new BackendManager();
        string jsonResposta;

        if (tipoSpeaking == TipoSpeaking.Livre)
        {
            jsonResposta = await backendManager.EnviarAudioSpeakingLivre(
                dadosAudioWav,
                dadosExercicioAtual.enunciado,
                DadosJogador.nivelUsuario
            );
        }
        else
        {
            // Mantém o envio e a avaliação existentes para Speaking com opções.
            List<string> frasesLimpas = new List<string>();
            foreach (var frase in dadosExercicioAtual.opcoesFala)
            {
                frasesLimpas.Add(frase.Replace("\n", "").Replace("\r", "").Trim());
            }

            string jsonFrases = "[\"" + string.Join("\",\"", frasesLimpas) + "\"]";
            jsonResposta = await backendManager.EnviarAudioWhisperFast(dadosAudioWav, jsonFrases);
        }

        if (this == null || (aindaVigente != null && !aindaVigente()))
            return null;

        if (!string.IsNullOrEmpty(jsonResposta))
        {
            Debug.Log($"Resposta do Servidor recebida via BackendManager: {jsonResposta}");
            
            SpeakingResult resultado;
            try
            {
                resultado = JsonUtility.FromJson<SpeakingResult>(jsonResposta);
            }
            catch (ArgumentException)
            {
                resultado = null;
            }
            if (resultado == null ||
                (tipoSpeaking == TipoSpeaking.Livre && string.IsNullOrWhiteSpace(resultado.feedback)))
            {
                statusGravacao.text = "<color=red>Invalid response from the server.</color>";
                if (!bloqueado && botaoMicrofone != null)
                    botaoMicrofone.interactable = true;
                return null;
            }

            statusGravacao.text = string.Empty;
            if (!bloqueado && botaoMicrofone != null)
                botaoMicrofone.interactable = true;
            return resultado;
        }
        else
        {
            statusGravacao.text = "<color=red>Server connection error.</color>";
            if (!bloqueado && botaoMicrofone != null)
                botaoMicrofone.interactable = true;
            return null;
        }
    }

    public void MostrarFeedbackSpeakingLivre(string feedback, bool? correto)
    {
        if (statusGravacao != null)
        {
            statusGravacao.text = correto switch { true => "<color=#2E7D32>Answer accepted.</color>", false => "<color=#C62828>Try again.</color>", _ => "" };
        }

        DefinirFeedback(feedback, correto);
    }

    public void AtualizarTextoFeedback(string mensagemBase, List<string> palavrasErradas)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(mensagemBase);

        if (palavrasErradas != null && palavrasErradas.Count > 0)
        {
            sb.AppendLine("\n<size=85%><color=#FFA500>Words that need adjustment:</color></size>");
            sb.Append("\" ");
            foreach (string palavra in palavrasErradas)
            {
                string limpa = palavra.Replace("\n", "").Replace("\r", "").Trim();
                if (!string.IsNullOrEmpty(limpa))
                {
                    // Tags de RichText do TextMeshPro aplicam a cor vermelha em negrito
                    sb.Append($"<color=red><b>{limpa}</b></color> ");
                }
            }
            sb.Append("\"");
        }

        DefinirFeedback(sb.ToString(), false);
    }

    // Mantido o feedback padrão de sucesso para quando o Modal passar direto
    public void MostrarSucessoNativo(float acuracia)
    {
        statusGravacao.text = "<color=#2E7D32>Correct answer.</color>";

        DefinirFeedback("Great pronunciation!", true);
    }

    private void DefinirFeedback(string mensagem, bool? correto = null)
    {
        if (textoFeedback == null) return;
        textoFeedback.text = mensagem;
        textoFeedback.color = CoresFeedbackExercicio.Para(correto);
    }
    void ToggleGravacao()
    {
        if (bloqueado) return;

        if (!gravando) IniciarGravacao();
        else PararGravacao();
    }

    public void BloquearSpeaking()
    {
        bloqueado = true;

        if (gravando)
        {
            PararGravacao();
        }

        if (botaoMicrofone != null)
            botaoMicrofone.interactable = false;

        if (ondasSom != null)
            ondasSom.SetActive(false);

        if (microfoneIcon != null)
            microfoneIcon.SetActive(true);
    }

    public void LiberarSpeaking()
    {
        bloqueado = false;

        if (botaoMicrofone != null)
            botaoMicrofone.interactable = true;
    }

    public void MostrarFeedbackFimTentativas()
    {
        DefinirFeedback("You have used all your chances. You can try again later in the revision section.", false);

        if (statusGravacao != null)
        {
            statusGravacao.text = "<color=#C62828>No attempts remaining.</color>";
        }
    }

    void IniciarGravacao()
    {
        dadosAudioWav = null;
        clipGravado = null;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            if (statusGravacao != null)
                statusGravacao.text = "Allow microphone access and press the microphone again.";
            return;
        }
#endif
        var dispositivos = Microphone.devices;
        if (dispositivos.Length == 0)
        {
            Debug.LogWarning("Speaking: nenhum microfone disponível. Verifique as permissões do sistema.", this);
            if (statusGravacao != null)
                statusGravacao.text = "Microphone not available.";
            return;
        }

        dispositivoGravacao = SelecionarMicrofoneLink(dispositivos,
            UnityEngine.XR.XRSettings.isDeviceActive &&
            Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor);
        if (dispositivoGravacao != null)
        {
            try { clipGravado = IniciarCaptura(dispositivoGravacao); }
            catch (System.Exception erro) { Debug.LogWarning($"Speaking: microfone Link indisponível: {erro.Message}", this); }
        }
        if (clipGravado == null)
        {
            dispositivoGravacao = null;
            clipGravado = IniciarCaptura(null);
        }
        if (clipGravado == null)
        {
            Debug.LogError("O Unity não conseguiu iniciar a gravação do microfone.");
            if (statusGravacao != null)
                statusGravacao.text = "Could not start recording.";
            return;
        }

        gravando = true;
        ultimosFrames = 0;
        capturaIniciada = Time.realtimeSinceStartupAsDouble;
        Debug.Log($"Speaking: captura iniciada; frequência={clipGravado.frequency}, canais={clipGravado.channels}.", this);
        if (microfoneIcon != null)
            microfoneIcon.SetActive(false);
        if (ondasSom != null)
            ondasSom.SetActive(true);
        if (statusGravacao != null)
            statusGravacao.text = "Recording...";

        if(textoFeedback != null) textoFeedback.text = "";
    }

    void PararGravacao()
    {
        gravando = false;
        if (microfoneIcon != null)
            microfoneIcon.SetActive(true);
        if (ondasSom != null)
            ondasSom.SetActive(false);

        RegistrarPosicaoMicrofone();
        bool estavaGravando = Microphone.IsRecording(dispositivoGravacao);
        Microphone.End(dispositivoGravacao);
        int framesGravados = ultimosFrames;
        Debug.Log($"Speaking: captura encerrada; microfone ativo={estavaGravando}, frames={framesGravados}.", this);

        if (clipGravado != null)
        {
            if (statusGravacao != null)
                statusGravacao.text = "Processing audio file...";
            if (framesGravados <= 0)
            {
                dadosAudioWav = null;
                Debug.LogError("A gravação terminou sem amostras de áudio.");
                if (statusGravacao != null)
                    statusGravacao.text = "No audio was recorded. Please try again.";
                return;
            }

            if (!AudioTemSomSuficiente(clipGravado, framesGravados, out float[] amostras))
            {
                dadosAudioWav = null;

                if (statusGravacao != null)
                    statusGravacao.text = "No speech detected. Please try again.";

                if (modalErroSpeaking == null)
                    modalErroSpeaking = VinculosModaisTcc.Painel(gameObject, "ModalErroSpeaking")
                        ?.GetComponent<ModalErroSpeaking>();

                if (modalErroSpeaking != null)
                {
                    modalErroSpeaking.AbrirPara(this);
                    if (botaoMicrofone != null)
                        botaoMicrofone.interactable = false;
                }
                else
                    Debug.LogWarning("ModalErroSpeaking indisponível. Tente gravar novamente.", this);

                return;
            }

            dadosAudioWav = ConvertFloatsToWav(amostras, clipGravado.frequency, clipGravado.channels);
            Debug.Log($"Speaking: WAV pronto; bytes={dadosAudioWav?.Length ?? 0}.", this);

            if (statusGravacao != null)
                statusGravacao.text = "Audio ready! Press 'Confirm' to submit.";
            if (textoFeedback != null)
                DefinirFeedback("<i>Audio recorded. Click the confirmation button to evaluate.</i>");
        }
        else
        {
            Debug.LogError("Não há áudio gravado para processar.");
        }
    }

    private AudioClip IniciarCaptura(string dispositivo)
    {
        Microphone.GetDeviceCaps(dispositivo, out int minimo, out int maximo);
        int frequencia = Mathf.Max(1, frequenciaAmostragem);
        if (minimo > 0) frequencia = Mathf.Max(minimo, frequencia);
        if (maximo > 0) frequencia = Mathf.Min(maximo, frequencia);
        // Keep space past the time limit so the capture cursor does not reset at the end.
        return Microphone.Start(dispositivo, false, Mathf.Max(1, tempoMaximoGravacao) + 1, frequencia);
    }

    internal static string SelecionarMicrofoneLink(string[] dispositivos, bool rvWindows)
    {
        if (!rvWindows) return null;
        string escolhido = null;
        foreach (string nome in dispositivos)
        {
            if (string.IsNullOrEmpty(nome) ||
                (nome.IndexOf("Oculus Virtual Audio", System.StringComparison.OrdinalIgnoreCase) < 0
                && nome.IndexOf("Meta Quest", System.StringComparison.OrdinalIgnoreCase) < 0
                && nome.IndexOf("Meta Horizon Link", System.StringComparison.OrdinalIgnoreCase) < 0))
                continue;
            if (escolhido != null) return null;
            escolhido = nome;
        }
        return escolhido;
    }

    private bool AudioTemSomSuficiente(AudioClip clip, int framesGravados, out float[] amostras)
    {
        amostras = null;
        if (clip == null || framesGravados <= 0)
            return false;

        int quantidade = Mathf.Min(framesGravados, clip.samples)
                        * clip.channels;

        if (quantidade <= 0)
            return false;

        amostras = new float[quantidade];
        if (!clip.GetData(amostras, 0))
        {
            Debug.LogWarning("Speaking: não foi possível ler as amostras do AudioClip.", this);
            return false;
        }

        double somaQuadrados = 0;

        foreach (float amostra in amostras)
            somaQuadrados += amostra * amostra;

        double rms = System.Math.Sqrt(somaQuadrados / quantidade);

        // Limite inicial para detectar silêncio ou volume muito baixo.
        bool audivel = rms >= 0.01;
        Debug.Log($"Speaking: amostras lidas={quantidade}, sinal acima do limiar={audivel}.", this);
        return audivel;
    }


    internal bool PodePularPeloAviso => modalExercicio != null && pularEx != null
        && pularEx.isActiveAndEnabled && pularEx.IsInteractable();

    internal void PularExercicio()
    {
        Debug.Log("BOTAO FOI CLICADO PORRRA!!!!!!!");
        dadosAudioWav = null;
        modalExercicio.FinalizarExercicio();
    }

    private byte[] ConvertFloatsToWav(float[] samples, int frequency, int channels)
    {
        const int bitsPerSample = 16;
        const int headerSize = 44;
        int dataSize = samples.Length * sizeof(short);
        byte[] wav = new byte[headerSize + dataSize];

        Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
        BitConverter.GetBytes(36 + dataSize).CopyTo(wav, 4);
        Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
        Encoding.ASCII.GetBytes("fmt ").CopyTo(wav, 12);
        BitConverter.GetBytes(16).CopyTo(wav, 16);
        BitConverter.GetBytes((short)1).CopyTo(wav, 20);
        BitConverter.GetBytes((short)channels).CopyTo(wav, 22);
        BitConverter.GetBytes(frequency).CopyTo(wav, 24);
        BitConverter.GetBytes(frequency * channels * bitsPerSample / 8).CopyTo(wav, 28);
        BitConverter.GetBytes((short)(channels * bitsPerSample / 8)).CopyTo(wav, 32);
        BitConverter.GetBytes((short)bitsPerSample).CopyTo(wav, 34);
        Encoding.ASCII.GetBytes("data").CopyTo(wav, 36);
        BitConverter.GetBytes(dataSize).CopyTo(wav, 40);

        short[] shortSamples = new short[samples.Length];
        for (int i = 0; i < samples.Length; i++)
        {
            shortSamples[i] = (short)(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue);
        }

        Buffer.BlockCopy(shortSamples, 0, wav, headerSize, dataSize);
        return wav;
    }

    public void TentarNovamente()
    {
        CancelarGravacao();

        clipGravado = null;
        dadosAudioWav = null;

        if (textoFeedback != null)
            textoFeedback.text = "";

        if (statusGravacao != null)
            statusGravacao.text = "Press the microphone to start recording.";

        if (!bloqueado && botaoMicrofone != null)
            botaoMicrofone.interactable = true;
    }
}
