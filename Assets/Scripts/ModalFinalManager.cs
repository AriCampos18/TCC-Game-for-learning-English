
// using UnityEngine;
// using UnityEngine.UI;
// using TMPro;

// public class ModalFinalManager : MonoBehaviour
// {
//     public GameObject modalFinal;
//     public TMP_Text titulo;
//     public TMP_Text textoIngles;
//     public TMP_Text textoPortugues;
//     public TMP_Text textoBotao;
//     public Button botaoContinuar;
//     public GameObject modalBarraProgressao;
//     public GameObject modalMissoes;
//     public Button botaoAjuda;
//     public GameObject crosshair;

//     private string modoAtual;
//     private string cenarioAtual;

//     [Header("Modo de teste")]
//     public bool modoTesteSemExercicios = false;

//     private void Awake()
//     {
//         if (modalFinal != null)
//             modalFinal.SetActive(false);

//         if (botaoContinuar != null)
//         {
//             botaoContinuar.onClick.RemoveListener(
//                 Continuar
//             );

//             botaoContinuar.onClick.AddListener(
//                 Continuar
//             );
//         }
//     }

//     public void MostrarInicioCenario(string cenario)
//     {
//         modoAtual = "InicioCenario";
//         cenarioAtual = cenario;

//         string nome;
//         string ingles;
//         string portugues;

//         switch (cenario)
//         {
//             case "Home":
//                 nome = "At Home";
//                 ingles = "Practice talking about daily routines, "
//                     + "family, and objects at home.";
//                 portugues = "Pratique conversas sobre a rotina "
//                     + "diária, a família e os objetos de casa.";
//                 break;

//             case "Market":
//                 nome = "At the Market";
//                 ingles = "Practice asking for products, "
//                     + "talking about food, and shopping.";
//                 portugues = "Pratique como perguntar sobre "
//                     + "produtos, falar sobre alimentos e fazer compras.";
//                 break;

//             case "College":
//                 nome = "At College";
//                 ingles = "Practice talking about studies, "
//                     + "subjects, and college life.";
//                 portugues = "Pratique conversas sobre estudos, "
//                     + "disciplinas e a vida na faculdade.";
//                 break;

//             case "Hotel":
//                 nome = "At the Hotel";
//                 ingles = "Practice checking in, asking about "
//                     + "your room, and talking to the receptionist.";
//                 portugues = "Pratique como fazer o check-in, "
//                     + "perguntar sobre o quarto e conversar com "
//                     + "o recepcionista.";
//                 break;

//             case "Airport":
//                 nome = "At the Airport";
//                 ingles = "Practice checking in, asking for "
//                     + "directions, and understanding travel information.";
//                 portugues = "Pratique como fazer o check-in, "
//                     + "pedir informações e entender orientações "
//                     + "sobre viagens.";
//                 break;

//             case "Restaurant":
//                 nome = "At the Restaurant";
//                 ingles = "Practice ordering food, asking about "
//                     + "the menu, and talking to the waiter.";
//                 portugues = "Pratique como pedir comida, "
//                     + "perguntar sobre o cardápio e conversar "
//                     + "com o garçom.";
//                 break;

//             case "Visitor Center":
//                 nome = "Visitor Center";
//                 ingles = "Practice asking about tourist "
//                     + "attractions, directions, and local places.";
//                 portugues = "Pratique como perguntar sobre "
//                     + "atrações turísticas, direções e lugares "
//                     + "da cidade.";
//                 break;

//             default:
//                 Debug.LogError(
//                     "Não há descrição cadastrada para: " + cenario
//                 );
//                 return;
//         }

//         titulo.text = "Welcome to " + nome + "!";
//         textoIngles.text = ingles;
//         textoPortugues.text = portugues;
//         textoBotao.text = "Start Scenario";

//         Abrir();
//     }

//     public void MostrarResultado(string resultado, string nivelAnterior, string nivelNovo)
//     {
//         modoAtual = "FimCenario";

//         switch (resultado)
//         {
//             case "ContinuarCenarios":
//                 titulo.text = "Great job!";
//                 textoIngles.text =
//                     "You have completed this scenario. "
//                     + "Choose another scenario to continue "
//                     + "practicing at your current level.";
//                 textoPortugues.text =
//                     "Você concluiu este cenário. Escolha outro "
//                     + "cenário para continuar praticando no "
//                     + "nível atual.";
//                 break;

//             case "CenarioExtra":
//                 titulo.text = "One More Challenge!";
//                 textoIngles.text =
//                     "You need to complete one extra scenario "
//                     + "to evaluate your English level.";
//                 textoPortugues.text =
//                     "Você precisa concluir um cenário extra "
//                     + "para avaliar seu nível de inglês.";
//                 break;

//             case "Avancar":
//                 titulo.text = "Congratulations!";
//                 textoIngles.text =
//                     $"You advanced from level {nivelAnterior} "
//                     + $"to level {nivelNovo}!";
//                 textoPortugues.text =
//                     $"Parabéns! Você avançou do nível "
//                     + $"{nivelAnterior} para o nível {nivelNovo}!";
//                 break;

//             case "Regredir":
//                 titulo.text = "Keep Practicing!";
//                 textoIngles.text =
//                     $"You will continue at level {nivelNovo}. "
//                     + "Practice more to strengthen your English skills.";
//                 textoPortugues.text =
//                     $"Você continuará no nível {nivelNovo}. "
//                     + "Pratique mais para fortalecer suas "
//                     + "habilidades em inglês.";
//                 break;

//             case "Manter":
//                 titulo.text = "Keep Going!";
//                 textoIngles.text =
//                     $"You will remain at level {nivelNovo}. "
//                     + "Keep practicing to improve your English.";
//                 textoPortugues.text =
//                     $"Você permanecerá no nível {nivelNovo}. "
//                     + "Continue praticando para melhorar seu inglês.";
//                 break;

//             case "Concluido":
//                 titulo.text = "Congratulations!";
//                 textoIngles.text =
//                     "You have completed all English levels! "
//                     + "Choose any scenario to keep practicing.";
//                 textoPortugues.text =
//                     "Parabéns! Você concluiu todos os níveis "
//                     + "de inglês! Escolha qualquer cenário "
//                     + "para continuar praticando.";
//                 break;
//             case "Teste":
//                 titulo.text = "Scenario Completed!";

//                 textoIngles.text =
//                     "This is a test message. No exercises were completed, "
//                     + "and your English level has not changed.";

//                 textoPortugues.text =
//                     "Esta é uma mensagem de teste. Nenhum exercício foi "
//                     + "realizado e seu nível de inglês não foi alterado.";

//                 break;
//             default:
//                 Debug.LogWarning(
//                     "Resultado não reconhecido: " + resultado
//                 );
//                 return;
//         }

//         textoBotao.text = "Choose Scenario";
//         FirstPlayerController player = FindObjectOfType<FirstPlayerController>();
//         if (player != null)
//             player.DesativarControle();

//         Cursor.lockState = CursorLockMode.None;
//         Cursor.visible = true;
//         Abrir();
//     }

//     private void Abrir()
//     {
//         if (modalFinal != null)
//             modalFinal.SetActive(true);
//     }

//     public void Continuar()
//     {
//         if (modalFinal != null)
//             modalFinal.SetActive(false);
        
//         if (modoAtual == "InicioCenario")
//         {
//             // Os outros cenários ainda estão em modo de teste.
//             if (cenarioAtual != "Market" && modoTesteSemExercicios)
//             {
//                 modoAtual = "FimCenario";

//                 MostrarResultado(
//                     "Teste",
//                     DadosJogador.nivelUsuario,
//                     DadosJogador.nivelUsuario
//                 );

//                 return;
//             }

//             if (RevisaoManager.Instance != null)
//                 RevisaoManager.Instance.IniciarCenario(cenarioAtual);
//             else
//                 Debug.LogError(
//                     "RevisaoManager não está disponível para iniciar o cenário."
//                 );

//             // Inicia o cenário do mercado.
//             GerenciadorProgressao gerenciador =
//                 GerenciadorProgressao.Instance;

//             if (gerenciador != null)
//                 gerenciador.IniciarCenario();

//             if (modalBarraProgressao != null)
//                 modalBarraProgressao.SetActive(true);

//             if (modalMissoes != null)
//                 modalMissoes.SetActive(true);

//             if (botaoAjuda != null)
//                 botaoAjuda.gameObject.SetActive(true);

//             if (crosshair != null)
//                 crosshair.SetActive(true);

//             FirstPlayerController player =
//                 FindObjectOfType<FirstPlayerController>();

//             if (player != null)
//                 player.AtivarControle();

//             Cursor.lockState = CursorLockMode.Locked;
//             Cursor.visible = false;

//             return;
//         }

//         // O botão do modal final sempre encaminha
//         // o jogador para a seleção de cenários.
//         if (modoAtual == "FimCenario")
//         {
//             GerenciadorProgressao gerenciador =
//                 GerenciadorProgressao.Instance;

//             if (gerenciador != null)
//                 gerenciador.ContinuarParaSelecao();
//         }
//     }
// }


using UnityEngine;
using UnityEngine.XR;
using Newtonsoft.Json.Linq;
using UnityEngine.UI;
using TMPro;

public class ModalFinalManager : MonoBehaviour
{
    // Detecta se o jogo está sendo executado com um dispositivo XR ativo (ex.: Quest Link).
    private bool ModoVR => XRSettings.isDeviceActive;

    public GameObject modalFinal;
    public TMP_Text titulo;
    public TMP_Text textoIngles;
    public TMP_Text textoPortugues;
    public TMP_Text textoBotao;
    public Button botaoContinuar;
    public GameObject modalBarraProgressao;
    public GameObject modalMissoes;
    public Button botaoAjuda;
    public GameObject crosshair;

    private string modoAtual;
    private string cenarioAtual;
    private int visita;
    internal bool IntroducaoAberta => modoAtual == "InicioCenario"
        && modalFinal != null && modalFinal.activeInHierarchy;

    [Header("Modo de teste")]
    public bool modoTesteSemExercicios = false;

    private void Awake()
    {
        if (botaoContinuar != null)
        {
            var clique = botaoContinuar.onClick;
            for (int i = 0; i < clique.GetPersistentEventCount(); i++)
                if (clique.GetPersistentTarget(i) == this && clique.GetPersistentMethodName(i) == "PlayAgain")
                    clique.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);

            botaoContinuar.onClick.RemoveListener(
                Continuar
            );

            botaoContinuar.onClick.AddListener(
                Continuar
            );
        }
    }

    private void OnDestroy()
    {
        if (botaoContinuar != null)
            botaoContinuar.onClick.RemoveListener(Continuar);
    }

    internal void LimparVisita()
    {
        modoAtual = null;
        cenarioAtual = null;
        if (modalFinal != null)
            modalFinal.SetActive(false);
        if (modalMissoes != null)
            modalMissoes.SetActive(false);
        if (botaoAjuda != null)
            botaoAjuda.gameObject.SetActive(false);
    }

    internal bool MostrarInicioCenario(string cenario)
    {
        var sessao = SessaoCenario.Atual;
        if (sessao.Nome != cenario || sessao.EmJogo || sessao.EmResultado
            || modalFinal == null || titulo == null || textoIngles == null
            || textoPortugues == null || textoBotao == null || botaoContinuar == null)
            return false;
        visita = sessao.Versao;
        modoAtual = "InicioCenario";
        cenarioAtual = cenario;

        string nome;
        string ingles;
        string portugues;

        switch (cenario)
        {
            case "Home":
                nome = "At Home";
                ingles = "Practice talking about daily routines, "
                    + "family, and objects at home.";
                portugues = "Pratique conversas sobre a rotina "
                    + "diária, a família e os objetos de casa.";
                break;

            case "Market":
                nome = "At the Market";
                ingles = "Practice asking for products, "
                    + "talking about food, and shopping.";
                portugues = "Pratique como perguntar sobre "
                    + "produtos, falar sobre alimentos e fazer compras.";
                break;

            case "College":
                nome = "At College";
                ingles = "Practice talking about studies, "
                    + "subjects, and college life.";
                portugues = "Pratique conversas sobre estudos, "
                    + "disciplinas e a vida na faculdade.";
                break;

            case "Hotel":
                nome = "At the Hotel";
                ingles = "Practice checking in, asking about "
                    + "your room, and talking to the receptionist.";
                portugues = "Pratique como fazer o check-in, "
                    + "perguntar sobre o quarto e conversar com "
                    + "o recepcionista.";
                break;

            case "Airport":
                nome = "At the Airport";
                ingles = "Practice checking in, asking for "
                    + "directions, and understanding travel information.";
                portugues = "Pratique como fazer o check-in, "
                    + "pedir informações e entender orientações "
                    + "sobre viagens.";
                break;

            case "Restaurant":
                nome = "At the Restaurant";
                ingles = "Practice ordering food, asking about "
                    + "the menu, and talking to the waiter.";
                portugues = "Pratique como pedir comida, "
                    + "perguntar sobre o cardápio e conversar "
                    + "com o garçom.";
                break;

            case MissoesClothingStore.Cenario:
                nome = "the Clothing Store";
                ingles = "Practice choosing, trying on, and buying clothes.";
                portugues = "Pratique como escolher, experimentar e comprar roupas.";
                break;

            case MissoesVisitorCenter.Cenario:
                nome = "Visitor Center";
                ingles = "Practice asking about tourist "
                    + "attractions, directions, and local places.";
                portugues = "Pratique como perguntar sobre "
                    + "atrações turísticas, direções e lugares "
                    + "da cidade.";
                break;

            default:
                Debug.LogError(
                    "Não há descrição cadastrada para: " + cenario
                );
                return false;
        }

        titulo.text = "Welcome to " + nome + "!";
        textoIngles.text = ingles;
        textoPortugues.text = portugues;
        textoBotao.text = "Start Scenario";

        Abrir();
        if (!modalFinal.activeInHierarchy)
            return false;

        var jogador = FindAnyObjectByType<FirstPlayerController>();
        jogador?.PermitirOlharSemMover(false);
        jogador?.DesativarControle();
        return true;
    }

    public void MostrarResultado(string resultado, string nivelAnterior, string nivelNovo)
    {
        var sessao = SessaoCenario.Atual;
        if (!sessao.EmResultado)
            return;

        ExibirResultado(sessao.Versao, resultado, nivelAnterior, nivelNovo, avaliarAoContinuar: false);
        CheckpointJogo.Instance?.ResultadoProgressao(resultado, nivelAnterior, nivelNovo);
    }

    internal void MostrarResultadoDinamicoEmTeste(int visita)
    {
        var sessao = SessaoCenario.Atual;
        if (CheckpointJogo.Instance != null || !sessao.Permite("Visitor Center", visita) || sessao.Nivel != "A1"
            || !sessao.MostrarResultado(visita))
            throw new System.InvalidOperationException("Resultado dinamico fora da visita isolada.");
        ExibirResultado(visita, "ContinuarCenarios", "A1", "A1", avaliarAoContinuar: false);
        if (CheckpointDinamicoEditor.Ativo != null)
        {
            titulo.text = "Visitor Center A1";
            textoIngles.text = "Experimental visit completed.";
            textoPortugues.text = "Visita experimental concluída.";
            textoBotao.text = "Log out";
        }
    }

    internal void MostrarResultadoDaVisita(int visitaOrigem, string resultado, string nivelAnterior, string nivelNovo)
    {
        var sessao = SessaoCenario.Atual;
        if (!sessao.MostrarResultado(visitaOrigem))
            return;

        foreach (var npc in FindObjectsByType<InteracaoNPC>(FindObjectsSortMode.None))
        {
            if (npc.Cenario == sessao.Nome && npc.TryGetComponent<AudioSource>(out var voz))
                voz.Stop();
        }

        var progressao = GerenciadorProgressao.Instance;
        if (resultado != "Teste")
        {
            bool decidir = progressao != null && progressao.DeveExibirDecisaoDiretamente;
            CheckpointJogo.Instance?.Resultado(salvarResultadoVisita: !decidir);
            if (progressao?.ModoLivre == true)
            {
                progressao.FinalizarCenario();
                return;
            }
            if (decidir)
            {
                progressao.FinalizarCenario();
                return;
            }
        }

        ExibirResultado(visitaOrigem, resultado, nivelAnterior, nivelNovo, avaliarAoContinuar: resultado != "Teste");
    }

    internal void RetomarResultadoCheckpoint(int visitaOrigem, string fase, JObject decisao)
    {
        bool avaliar = fase == "scenario_result";
        string resultado = avaliar ? "ContinuarCenarios" : (string)decisao["kind"] switch
        {
            "advance" => "Avancar", "regress" => "Regredir", "maintain" => "Manter",
            "extra" => "CenarioExtra", "complete" => "Concluido",
            _ => throw new System.InvalidOperationException("Decisão de progresso desconhecida.")
        };
        if (modalBarraProgressao != null)
            modalBarraProgressao.SetActive(true);
        ExibirResultado(visitaOrigem, resultado, (string)decisao?["previous_level"] ?? DadosJogador.nivelUsuario,
            (string)decisao?["new_level"] ?? DadosJogador.nivelUsuario, avaliar);
    }

    internal void MostrarResultadoModoLivre(int visitaOrigem, float desempenho)
    {
        ExibirResultado(visitaOrigem, "ModoLivre", null, null, avaliarAoContinuar: false, desempenho: desempenho);
    }

    internal static string MensagemDesempenhoModoLivre(float desempenho) =>
        desempenho >= 75f ? "Excellent performance!" :
        desempenho >= 50f ? "Good effort! Keep practicing." :
        "Keep practicing! You can improve your performance.";

    private void ExibirResultado(int visitaOrigem, string resultado, string nivelAnterior, string nivelNovo,
        bool avaliarAoContinuar, float desempenho = 0f)
    {
        visita = visitaOrigem;
        modoAtual = avaliarAoContinuar ? "ConclusaoCenario" : "FimCenario";

        switch (resultado)
        {
            case "ModoLivre":
                titulo.text = "Scenario Performance";
                textoIngles.text = $"{desempenho:0.##}%\n{MensagemDesempenhoModoLivre(desempenho)}";
                textoPortugues.text = "";
                break;

            case "ContinuarCenarios":
                titulo.text = "Great job!";
                textoIngles.text =
                    "You have completed this scenario. "
                    + "Choose another scenario to continue "
                    + "practicing at your current level.";
                textoPortugues.text =
                    "Você concluiu este cenário. Escolha outro "
                    + "cenário para continuar praticando no "
                    + "nível atual.";
                break;

            case "CenarioExtra":
                titulo.text = "One More Challenge!";
                textoIngles.text =
                    "You need to complete one extra scenario "
                    + "to evaluate your English level.";
                textoPortugues.text =
                    "Você precisa concluir um cenário extra "
                    + "para avaliar seu nível de inglês.";
                break;

            case "Avancar":
                titulo.text = "Congratulations!";
                textoIngles.text =
                    $"You advanced from level {nivelAnterior} "
                    + $"to level {nivelNovo}!";
                textoPortugues.text =
                    $"Parabéns! Você avançou do nível "
                    + $"{nivelAnterior} para o nível {nivelNovo}!";
                break;

            case "Regredir":
                titulo.text = "Keep Practicing!";
                textoIngles.text =
                    $"You will continue at level {nivelNovo}. "
                    + "Practice more to strengthen your English skills.";
                textoPortugues.text =
                    $"Você continuará no nível {nivelNovo}. "
                    + "Pratique mais para fortalecer suas "
                    + "habilidades em inglês.";
                break;

            case "Manter":
                titulo.text = "Keep Going!";
                textoIngles.text =
                    $"You will remain at level {nivelNovo}. "
                    + "Keep practicing to improve your English.";
                textoPortugues.text =
                    $"Você permanecerá no nível {nivelNovo}. "
                    + "Continue praticando para melhorar seu inglês.";
                break;

            case "Concluido":
                titulo.text = "Congratulations!";
                textoIngles.text =
                    "You have completed all English levels! "
                    + "Choose a level and a scenario to keep practicing.";
                textoPortugues.text =
                    "Parabéns! Você concluiu todos os níveis "
                    + "de inglês! Escolha um nível e um cenário "
                    + "para continuar praticando.";
                break;
            case "Teste":
                titulo.text = "Scenario Completed!";

                textoIngles.text =
                    "This is a test message. No exercises were completed, "
                    + "and your English level has not changed.";

                textoPortugues.text =
                    "Esta é uma mensagem de teste. Nenhum exercício foi "
                    + "realizado e seu nível de inglês não foi alterado.";

                break;
            default:
                Debug.LogWarning(
                    "Resultado não reconhecido: " + resultado
                );
                return;
        }

        textoBotao.text = "Choose Scenario";
        FirstPlayerController player = FindObjectOfType<FirstPlayerController>();
        if (player != null)
            player.DesativarControle();

        // O cursor do mouse só deve ser liberado no modo desktop.
        // No VR, os botões serão selecionados pelos controles XR.
        if (!ModoVR)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        Abrir();
    }

    private void Abrir()
    {
        if (modalFinal != null)
            modalFinal.SetActive(true);
    }

    internal void ExibirHudDaVisitaAtiva()
    {
        if (modalBarraProgressao != null) modalBarraProgressao.SetActive(true);
        if (modalMissoes != null) modalMissoes.SetActive(true);
    }

    internal void LiberarCenarioAtivo()
    {
        ExibirHudDaVisitaAtiva();

        if (botaoAjuda != null)
            botaoAjuda.gameObject.SetActive(true);

        if (crosshair != null)
            crosshair.SetActive(true);

        FirstPlayerController player =
            FindObjectOfType<FirstPlayerController>();

        if (player != null)
            player.AtivarControle();

        // No desktop, retoma o cursor travado para movimentação com mouse.
        // No VR, não há cursor de mouse para controlar.
        if (!ModoVR)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void Continuar()
    {
        var sessao = SessaoCenario.Atual;
        if (!CheckpointJogo.PodeAvancar || !sessao.Corresponde(visita) || modalFinal == null || !modalFinal.activeInHierarchy)
            return;

        string modo = modoAtual;

        if (modo == "FimCenario" && SessaoCenario.Atual.Nome == "Visitor Center"
            && CheckpointDinamicoEditor.Ativo is { } piloto)
        {
            _ = piloto.SalvarOuSair(true);
            return;
        }
        modoAtual = null;
        if (modalFinal != null)
            modalFinal.SetActive(false);
        
        if (modo == "InicioCenario")
        {
            if (!sessao.Iniciar(visita))
                return;

            GerenciadorProgressao.Instance?.RegistrarCenarioEscolhido(cenarioAtual);
            GameProgress.EstaEmDialogo = false;
            if (cenarioAtual == "Market")
                GameProgress.Instance?.ReiniciarMarket();
            // Os outros cenários ainda estão em modo de teste.
            if (cenarioAtual != "Market" && modoTesteSemExercicios)
            {
                modoAtual = "FimCenario";

                MostrarResultadoDaVisita(
                    visita, "Teste",
                    DadosJogador.nivelUsuario,
                    DadosJogador.nivelUsuario
                );

                return;
            }

            if (RevisaoManager.Instance != null)
                RevisaoManager.Instance.IniciarCenario(cenarioAtual);
            else
                Debug.LogError(
                    "RevisaoManager não está disponível para iniciar o cenário."
                );

            // Inicia o cenário do mercado.
            GerenciadorProgressao gerenciador =
                GerenciadorProgressao.Instance;

            if (gerenciador != null)
                gerenciador.IniciarCenario();
            CheckpointJogo.Instance?.Inicio();

            LiberarCenarioAtivo();

            return;
        }

        if (!sessao.EmResultado)
            return;

        var progressao = GerenciadorProgressao.Instance;
        if (progressao == null)
            return;

        if (modo == "ConclusaoCenario")
        {
            if (progressao.FinalizarCenario() == "CenarioJaFinalizado")
                progressao.ContinuarParaSelecao();
        }
        else if (modo == "FimCenario")
        {
            progressao.ContinuarParaSelecao();
        }
    }
}
