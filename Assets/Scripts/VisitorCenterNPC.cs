// using System.Collections.Generic;
// using System.Threading.Tasks;
// using UnityEngine;
// using UnityEngine.Networking;
// using System.IO;
// using TMPro;
// using System;

// public class VisitorCenterNPC: InteracaoNPC
// {
//     string nivelAtual;
//     string cumprimento;
//     public ExercicioBase exAtual;
//     int horaAtual = DateTime.Now.Hour;
//     List<string> dialogoAtual;

//     private AudioSource audioSource;
//     private BackendManager backendManager;
//     public ModalExercicio modalExercicio;
//     public GameObject modalLegenda;
//     public TextMeshProUGUI textoPularDialogo;

//     public string idNpcParaVoz = "tourGuide";
//     public Transform pontoChegadaCityPark;
//     public GameObject marcadorCityPark;

//     private bool aguardandoChegadaCityPark;
//     private bool finalizacaoIniciada;
//     private string idMissaoChegadaCityPark;

//     private float tempoParadoCityPark;
//     private Vector3 ultimaPosicaoPlayer;

//     private const float DistanciaChegadaCityPark = 2f;
//     private const float TempoNecessarioCityPark = 3f;
//     private const float VelocidadeMaximaParado = 0.15f;

//     [System.NonSerialized] public List<ExercicioBase> exerciciosCompletarFrase;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosCriarFrases;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosSpeaking;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosAlternativas;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosWriting;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosAssociacao;

//     protected override void Start()
//     {
//         base.Start();
//         if (marcadorCityPark != null)
//             marcadorCityPark.SetActive(false);
//         nivelAtual = DadosJogador.nivelUsuario;
//         nomeExibicaoLegenda = "Tour Guide";
//         backendManager = new BackendManager();
//         audioSource = GetComponent<AudioSource>();
//         exerciciosCompletarFrase = GarantirListaExercicios(exerciciosCompletarFrase);
//         exerciciosCriarFrases = GarantirListaExercicios(exerciciosCriarFrases);
//         exerciciosSpeaking = GarantirListaExercicios(exerciciosSpeaking);
//         exerciciosAlternativas = GarantirListaExercicios(exerciciosAlternativas);
//         exerciciosWriting = GarantirListaExercicios(exerciciosWriting);
//         exerciciosAssociacao = GarantirListaExercicios(exerciciosAssociacao);

//         if (horaAtual < 12)
//         {
//             cumprimento = "Good morning!";
//         }
//         else if (horaAtual < 18)
//         {
//             cumprimento = "Good afternoon!";
//         }
//         else
//         {
//             cumprimento = "Good evening!";
//         }
//     }

//     private void Update()
//     {
//         if (!aguardandoChegadaCityPark)
//             return;

//         if (pontoChegadaCityPark == null || movimentoPlayer == null)
//             return;

//         Vector3 posicaoAtual = movimentoPlayer.transform.position;

//         // Verifica a distância até o marcador, ignorando a altura.
//         Vector3 deslocamento = posicaoAtual - pontoChegadaCityPark.position;
//         deslocamento.y = 0f;

//         bool dentroDaArea =
//             deslocamento.sqrMagnitude <=
//             DistanciaChegadaCityPark * DistanciaChegadaCityPark;

//         if (dentroDaArea)
//         {
//             // Calcula quanto o jogador se movimentou.
//             Vector3 movimento = posicaoAtual - ultimaPosicaoPlayer;
//             movimento.y = 0f;

//             float velocidade = movimento.magnitude /
//                 Mathf.Max(Time.deltaTime, 0.0001f);

//             // Verifica se está parado.
//             if (velocidade <= VelocidadeMaximaParado)
//             {
//                 tempoParadoCityPark += Time.deltaTime;
//             }
//             else
//             {
//                 tempoParadoCityPark = 0f;
//             }

//             // Conclui a missão após 3 segundos parado.
//             if (tempoParadoCityPark >= TempoNecessarioCityPark)
//             {
//                 MissionManager.ConcluirMissaoNPC(idMissaoChegadaCityPark);

//                 if (MissionManager.Instance == null
//                     || !MissionManager.Instance.MissaoConcluida(idMissaoChegadaCityPark))
//                 {
//                     Debug.LogError(
//                         "VisitorCenterNPC: a missão de chegada não foi concluída no MissionManager."
//                     );
//                     tempoParadoCityPark = 0f;
//                     return;
//                 }

//                 aguardandoChegadaCityPark = false;

//                 if (marcadorCityPark != null)
//                     marcadorCityPark.SetActive(false);

//                 Debug.Log("City Park encontrado! Missão concluída.");

//                 if (!finalizacaoIniciada)
//                 {
//                     finalizacaoIniciada = true;
//                     FinalizarCenarioAposChegada();
//                 }
//             }
//         }
//         else
//         {
//             // Saiu da área: zera o contador.
//             tempoParadoCityPark = 0f;
//         }

//         ultimaPosicaoPlayer = posicaoAtual;
//     }

//     private async void FinalizarCenarioAposChegada()
//     {
//         bool finalizacaoConcluida = false;

//         if (RevisaoManager.Instance != null)
//             finalizacaoConcluida =
//                 await RevisaoManager.Instance.ExecutarRevisaoEExibirModalFinal(this);
//         else
//             Debug.LogError("RevisaoManager não está disponível para finalizar Visitor Center.");

//         if (!finalizacaoConcluida)
//         {
//             finalizacaoIniciada = false;
//             aguardandoChegadaCityPark = true;
//             tempoParadoCityPark = 0f;

//             if (marcadorCityPark != null)
//                 marcadorCityPark.SetActive(true);
//         }
//     }

//     private void InicializarConteudosPorNivel()
//     {
//         if (nivelAtual == "A1")
//         {
//             dialogoAtual = new List<string>()
//             {
//                 "Hello. Can I help you?",
//                 "Is this your first time here?",
//                 "Do you want to know how to get there?",
//                 "EXPLICA A DIREÇÃO DE FORMA SIMPLES"
//             };

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "You are a tourist. You are at the tourist information center. Say something about the city.",
//                     opcoesFala = new List<string>()
//                     {
//                         "I need to buy a train ticket\n",
//                         "My hotel room is on the third floor\n",
//                         "I want to visit some point of the city\n"
//                     },
//                     respostaCorreta = 2
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "Say that is your first time in the city",
//                     opcoesFala = new List<string>()
//                     {
//                         "Yes, it is\n",
//                         "Yes, I do\n",
//                         "Yes, it are\n"
//                     },
//                     respostaCorreta = 0
//                 }
//             );

//             exerciciosAlternativas.Add(
//                 new ExercicioAlternativas()
//                 {
//                     enunciado = "What place ould you like to visit?",
//                     alternativas = new List<string>() { 
//                         "Living room\r\n", 
//                         "City park\r\n", 
//                         "University clasroom\r\n", 
//                         "Hotel room\r\n" },
//                     alternativaCorreta = 1
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "You want directions. What do you say?",
//                     opcoesFala = new List<string>()
//                     {
//                         "Yes, I went yesterday\n",
//                         "Yes, please\n",
//                         "No, I am a park\n"
//                     },
//                     respostaCorreta = 1
//                 }
//             );

//             exerciciosAssociacao.Add(
//                     new ExercicioAssociacao()
//                     {
//                         enunciado = "Match the Portuguese word with the English word.",
//                         opcoesPort = new List<string>
//                         {
//                             "cidade",
//                             "parque",
//                             "museu",
//                             "passagem",
//                             "ajuda",
//                             "direita",
//                             "esquerda",
//                             "em frente"
//                         },
//                         opcoesIngles = new List<string>
//                         {
//                             "help",
//                             "city",
//                             "park",
//                             "left",
//                             "straight",
//                             "right",
//                             "museum",
//                             "ticket",
//                         },
//                         associacaoCorreta = new List<ParAssociacao>
//                         {
//                         new ParAssociacao { palavraPortugues = "cidade", palavraIngles = "city" },
//                         new ParAssociacao { palavraPortugues = "passagem", palavraIngles = "ticket" },
//                         new ParAssociacao { palavraPortugues = "parque", palavraIngles = "park" },
//                         new ParAssociacao { palavraPortugues = "museu", palavraIngles = "museum" },
//                         new ParAssociacao { palavraPortugues = "ajuda", palavraIngles = "help" },
//                         new ParAssociacao { palavraPortugues = "em frente", palavraIngles = "straight" },
//                         new ParAssociacao { palavraPortugues = "direita", palavraIngles = "right" },
//                         new ParAssociacao { palavraPortugues = "esquerda", palavraIngles = "left" }
//                         }
//                     }
//                 );
//         }
//         else if(nivelAtual=="A2")
//         {
//             dialogoAtual = new List<string>()
//             {
//                 cumprimento+". How can I help you?",
//                 "Have you visited our city before?",
//                 "Here are some tourist attractions. The city garden is very popular.",
//                 "Would you like to know how to get there?",
//                 "DIREÇÕES UM POUCO MAIS COMPLEXAS QUE NO A1.",
//                 "No, it isn't far. It's about a ten-minute walk."
//             };

//             exerciciosCriarFrases.Add(
//                 new ExercicioBlocos()
//                 {
//                     enunciado= "Arrange the words to form the correct sentence in english: Eu gostaria de saber mais sobre a cidade",
//                     blocosPalavras = new List<string>
//                     {
//                         "would",
//                         "city",
//                         "breakfast",
//                         "I",
//                         "more",
//                         "like",
//                         "dinner",
//                         "the",
//                         "know",
//                         "to",
//                         "about",
//                         "room",
//                         "lunch",
//                         "is",
//                         "are"
//                     },
//                     respostaCorreta = "I would like to know more about the city\n"
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "This is your first time in the city. You need help. What do you say?",
//                     opcoesFala = new List<string>()
//                     {
//                         "I am the menu\n",
//                         "The clasroom is right there\n",
//                         "Never, could you help me?\n"
//                     },
//                     respostaCorreta = 2
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "You are looking at the tourist attractions in the brochure. Say which place you want to visit.",
//                     opcoesFala = new List<string>()
//                     {
//                         "I need to check in at the hotel\n",
//                         "The city park looks interesting\n",
//                         "I would like to order a hamburger\n"
//                     },
//                     respostaCorreta = 1
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "Ask for directions to the city park:",
//                     opcoesFala = new List<string>()
//                     {
//                         "Yes, please. I am the directions\n",
//                         "Yes, please. How can I get there?\n",
//                         "Yes, please. How much is the clothe?\n"
//                     },
//                     respostaCorreta = 1
//                 }
//             );

//             //MUDAR O EXERCICIO ABAIXO DE ACORDO COM AS DIREÇÕES REAIS
//             exerciciosAlternativas.Add(
//                 new ExercicioAlternativas()
//                 {
//                     enunciado = "What should you do after walking two blocks?", //ou a direção correta dada no cenário real
//                     alternativas = new List<string>() { 
//                         "Go back\r\n", 
//                         "Turn right\r\n", 
//                         "Turn left\r\n", 
//                         "Enter the bank\r\n" },
//                     alternativaCorreta = 2
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "You have the directions to the park. Now you want to know the distance. Ask the guide",
//                     opcoesFala = new List<string>()
//                     {
//                         "Is the park far from here?\n",
//                         "How much does the park cost?\n",
//                         "Is the park far from yesterday?\n"
//                     },
//                     respostaCorreta = 0
//                 }
//             );

//             exerciciosCompletarFrase.Add(
//                 new ExercicioCompletarFrase()
//                 {
//                     enunciado = "Complete the sentence with the correct word:",
//                     fraseAntes = "The park is about ",
//                     fraseDepois = " minutes away.",
//                     respostaCorreta = "ten",
//                     opcoes = new List<string>
//                     {
//                         "11:00",
//                         "served",
//                         "have",
//                         "Which",
//                         "five",
//                         "ten",
//                         "fifteen",
//                         "is",
//                         "for",
//                         "twenty",
//                         "I",
//                     }
//                 }
//             );

//             exerciciosAssociacao.Add(
//                 new ExercicioAssociacao()
//                 {
//                     enunciado = "Match the Portuguese word with the English word.",
//                     opcoesPort = new List<string>
//                     {
//                         "ponto turístico",
//                         "ajuda",
//                         "quarteirão",
//                         "virar",
//                         "continuar",
//                         "do outro lado de",
//                         "longe",
//                         "caminhada"
//                     },
//                     opcoesIngles = new List<string>
//                     {
//                         "far",
//                         "turn",
//                         "tourist attraction",
//                         "walk",
//                         "block",
//                         "continue",
//                         "help",
//                         "across from",
//                         "straight", // distrator
//                         "ticket"    // distrator
//                     },
//                     associacaoCorreta = new List<ParAssociacao>
//                     {
//                         new ParAssociacao { palavraPortugues = "ponto turístico", palavraIngles = "tourist attraction" },
//                         new ParAssociacao { palavraPortugues = "ajuda", palavraIngles = "help" },
//                         new ParAssociacao { palavraPortugues = "quarteirão", palavraIngles = "block" },
//                         new ParAssociacao { palavraPortugues = "virar", palavraIngles = "turn" },
//                         new ParAssociacao { palavraPortugues = "continuar", palavraIngles = "continue" },
//                         new ParAssociacao { palavraPortugues = "do outro lado de", palavraIngles = "across from" },
//                         new ParAssociacao { palavraPortugues = "longe", palavraIngles = "far" },
//                         new ParAssociacao { palavraPortugues = "caminhada", palavraIngles = "walk" }
//                     }
//                 }
//             );
//         }
//         else if(nivelAtual=="B1")
//         {
//             dialogoAtual = new List<string>()
//             {
//                 cumprimento+". Welcome to the tourist information center. How can I help you today?",
//                 "Have you been here before?",
//                 "If it's your first visit, I'd recommend starting with the city park. It's one of the most famous places in the city.",
//                 "DIREÇÕES MAIS COMPLEXAS QUE NO A2",
//                 "If you don't feel like walking, you can also take bus 42. It stops right in front of the park.",
//                 "I'd go early, though, because it gets crowded in the afternoon."
//             };

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "How would you say that you would like to get to know the city?",
//                     opcoesFala = new List<string>()
//                     {
//                         "I'm cooking the city and I'd like a room.\n",
//                         "I visit the city yesterday and places can.\n",
//                         "I'm visiting the city and I'd like to know what places I can visit.\n"
//                     },
//                     respostaCorreta = 2
//                 }
//             );

//             exerciciosCriarFrases.Add(
//                 new ExercicioBlocos()
//                 {
//                     enunciado= "Arrange the words to form the correct sentence in english: Não, esta é a primeira vez que visito a cidade",
//                     blocosPalavras = new List<string>
//                     {
//                         "this",
//                         "is",
//                         "morning",
//                         "time",
//                         "visiting",
//                         "the",
//                         "city",
//                         "hotel",
//                         "last",
//                         "No",
//                         "your",
//                         "been",
//                         "first",
//                         "my",
//                         "ever"
//                     },
//                     respostaCorreta = "No, this is my first time visiting the city.\n"
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "After choosing the City Park as a tourist attraction to visit, the user must express interest in the place and ask how to get there.",
//                     opcoesFala = new List<string>()
//                     {
//                         "The City Park looks interesting. How can I get there?\n",
//                         "The City Park tastes interesting. Can I pay there?\n",
//                         "I am interesting where the city park.\n"
//                     },
//                     respostaCorreta = 0
//                 }
//             );

//             exerciciosWriting.Add(
//                 new ExercicioWriting()
//                 {
//                     enunciado = "You did not understand one part of the directions. Ask the employee to clarify."
//                 }
//             );

//             //MUDAR O EXERCICIO ABAIXO PRA FICAR DE ACORDO COM A DIREÇÃO REAL
//             exerciciosAlternativas.Add(
//                 new ExercicioAlternativas()
//                 {
//                     enunciado = "Where is the city park?",
//                     alternativas = new List<string>() { 
//                         "Behind the bank\r\n", 
//                         "Next to the hotel\r\n", 
//                         "Across from the museum\r\n", 
//                         "Inside the museum\r\n" },
//                     alternativaCorreta = 2
//                 }
//             );

//             exerciciosAssociacao.Add(
//                 new ExercicioAssociacao()
//                 {
//                     enunciado = "Match the Portuguese word with the English word.",

//                     opcoesPort = new List<string>
//                     {
//                         "ponto turístico",
//                         "arredores",
//                         "indicar",
//                         "cruzamento",
//                         "seguir em frente",
//                         "esclarecer",
//                         "folheto",
//                         "chegar a",
//                         "ponto de referência",
//                         "direções"
//                     },

//                     opcoesIngles = new List<string>
//                     {
//                         "directions",
//                         "landmark",
//                         "brochure",
//                         "reach",
//                         "intersection",
//                         "clarify",
//                         "surroundings",
//                         "recommend",
//                         "go straight",
//                         "tourist attraction"
//                     },

//                     associacaoCorreta = new List<ParAssociacao>
//                     {
//                         new ParAssociacao { palavraPortugues = "ponto turístico", palavraIngles = "tourist attraction" },
//                         new ParAssociacao { palavraPortugues = "arredores", palavraIngles = "surroundings" },
//                         new ParAssociacao { palavraPortugues = "indicar", palavraIngles = "recommend" },
//                         new ParAssociacao { palavraPortugues = "cruzamento", palavraIngles = "intersection" },
//                         new ParAssociacao { palavraPortugues = "seguir em frente", palavraIngles = "go straight" },
//                         new ParAssociacao { palavraPortugues = "esclarecer", palavraIngles = "clarify" },
//                         new ParAssociacao { palavraPortugues = "folheto", palavraIngles = "brochure" },
//                         new ParAssociacao { palavraPortugues = "chegar a", palavraIngles = "reach" },
//                         new ParAssociacao { palavraPortugues = "ponto de referência", palavraIngles = "landmark" },
//                         new ParAssociacao { palavraPortugues = "direções", palavraIngles = "directions" }
//                     }
//                 }
//             );
//         }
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

//         if (nivelAtual == "A1")
//         {
//             await interacaoA1();
//         }
//         else if (nivelAtual == "A2")
//         {
//             await interacaoA2();
//         }
//         else
//         {
//             await interacaoB1();
//         }

//         // Desativa o estado quando a conversa acabar completamente!
//         GameProgress.EstaEmDialogo = false;
//         //MissionManager.Instance.ConcluirMissao("finalizar_compra");

//         if (modalLegenda != null)
//             modalLegenda.SetActive(false);

//         if (textoPularDialogo != null)
//             textoPularDialogo.gameObject.SetActive(false);

//         GameProgress.EstaEmDialogo = false;

//         LiberarControlePlayer();
//     }

//     private void IniciarMissao(string id, string texto, string traducao)
//     {
//         MissionManager.AdicionarMissaoNPC(id, texto, traducao);
//     }

//     private void IniciarMissaoChegadaCityPark(string id, string texto, string traducao)
//     {
//         IniciarMissao(id, texto, traducao);

//         idMissaoChegadaCityPark = id;
//         aguardandoChegadaCityPark = true;

//         // Reinicia o contador de permanência
//         tempoParadoCityPark = 0f;

//         // Registra a posição inicial do jogador
//         if (movimentoPlayer != null)
//             ultimaPosicaoPlayer = movimentoPlayer.transform.position;

//         // Exibe o marcador
//         if (marcadorCityPark != null)
//             marcadorCityPark.SetActive(true);
//         else
//             Debug.LogWarning("VisitorCenterNPC: atribua o marcador do City Park no Inspector.");

//         if (pontoChegadaCityPark == null)
//             Debug.LogWarning("VisitorCenterNPC: atribua o ponto de chegada do City Park no Inspector.");
//     }

//     private async Task interacaoA1()
//     {
//         int i = 0;

//         IniciarMissao("visitor_center_a1_conversa", "Start a conversation with the employee", "Inicie uma conversa com a funcionária");

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         MissionManager.ConcluirMissaoNPC("visitor_center_a1_conversa");

//         IniciarMissao("visitor_center_a1_atracoes", "Learn about the city's tourist attractions", "Conheça os pontos turísticos da cidade");

//         exAtual = exerciciosAlternativas[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[2];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         MissionManager.ConcluirMissaoNPC("visitor_center_a1_atracoes");

//         IniciarMissaoChegadaCityPark(
//             "visitor_center_a1_city_park",
//             "Find the City Park",
//             "Encontre o City Park"
//         );

//         await PlayAudioETexto(i++); // Substituir pela direção real até o City Park.

//         await AbrirExercicio(ObterTipoExercicio(exerciciosAssociacao[0]), exerciciosAssociacao[0]);
//     }

//     private async Task interacaoA2()
//     {
//         int i = 0;

//         IniciarMissao("visitor_center_a2_conversa", "Talk to the employee", "Converse com a funcionária");

//         await PlayAudioETexto(i++);
        
//         exAtual = exerciciosCriarFrases[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);
        
//         exAtual = exerciciosSpeaking[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         MissionManager.ConcluirMissaoNPC("visitor_center_a2_conversa");


//         await PlayAudioETexto(i++);

//         await AbrirExercicio(ObterTipoExercicio(exerciciosSpeaking[1]), exerciciosSpeaking[1]);


//         await PlayAudioETexto(i++);

//         await AbrirExercicio(ObterTipoExercicio(exerciciosSpeaking[2]), exerciciosSpeaking[2]);

//         IniciarMissaoChegadaCityPark(
//             "visitor_center_a2_destino",
//             "Follow the directions to the destination",
//             "Siga as instruções até o destino"
//         );

//         await PlayAudioETexto(i++); // Substituir pela direção real até o City Park.

//         exAtual = exerciciosAlternativas[0]; //EXERCICIO QUE TEM QUE MUDAR DE ACORDO COM A DIREÇÃO CORRETA DO PARQUE
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await AbrirExercicio(ObterTipoExercicio(exerciciosSpeaking[3]), exerciciosSpeaking[3]);

//         await PlayAudioETexto(i++);

//         await AbrirExercicio(ObterTipoExercicio(exerciciosCompletarFrase[0]), exerciciosCompletarFrase[0]);

//         await AbrirExercicio(ObterTipoExercicio(exerciciosAssociacao[0]), exerciciosAssociacao[0]);
//     }

//     private async Task interacaoB1()
//     {
//         int i = 0;

//         IniciarMissao("visitor_center_b1_conversa", "Talk to the visitor center employee", "Converse com a funcionária do visitor center");

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         await AbrirExercicio(ObterTipoExercicio(exerciciosCriarFrases[0]), exerciciosCriarFrases[0]);

//         MissionManager.ConcluirMissaoNPC("visitor_center_b1_conversa");

//         IniciarMissao("visitor_center_b1_escolher_city_park", "Choose the City Park as your destination", "Escolha o City Park como destino");

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         MissionManager.ConcluirMissaoNPC("visitor_center_b1_escolher_city_park");

//         IniciarMissaoChegadaCityPark(
//             "visitor_center_b1_percorrer_trajeto",
//             "Understand the detailed directions and follow the route to the City Park",
//             "Interprete as instruções detalhadas e percorra o trajeto até chegar ao City Park"
//         );

//         await PlayAudioETexto(i++); // Substituir pela direção real até o City Park.

//         exAtual = exerciciosWriting[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosAlternativas[0]; //EXERCICIO QUE TEM QUE MUDAR DE ACORDO COM A DIREÇÃO CORRETA DO PARQUE
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Informações adicionais sobre transporte e visita.

//         await PlayAudioETexto(i++); // Recomendação sobre o melhor horário para visitar.

//         await AbrirExercicio(ObterTipoExercicio(exerciciosAssociacao[0]), exerciciosAssociacao[0]);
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

public partial class VisitorCenterNPC: InteracaoNPC, IRoteiroNpcCheckpoint
{
    // Preserve the dialogue key used by older A2 checkpoints.
    private const string FalaAtracoesA2Legada = "Here are some tourist attractions. The city garden is very popular.";

    string nivelAtual;
    string cumprimento;
    public ExercicioBase exAtual;
    int horaAtual = DateTime.Now.Hour;
    List<string> dialogoAtual;

    private AudioSource audioSource;
    private BackendManager backendManager;
    public ModalExercicio modalExercicio;
    public GameObject modalLegenda;
    public TextMeshProUGUI textoPularDialogo;

    public string idNpcParaVoz = "tourGuide";
    public Transform pontoChegadaCityPark;
    public GameObject marcadorCityPark;

    private const string NpcKey = MissoesVisitorCenter.NpcKey;
    private int visitaAtendida;
    private int VisitaAtual => MissionManager.Instance?.VisitaVisitorCenter ?? 0;

    protected override bool PermitirReinteracaoAposConclusao =>
        VisitaAtual != 0 && VisitaAtual != visitaAtendida;

    public override bool PodeInteragir() => VisitaAtual != 0 && base.PodeInteragir();
    private const string ArrivalAssociationPoint = "arrival_vocabulary";
    private ExerciseLoadResult catalogoExercicios;
    private bool atendimentoConcluido;
    private bool associacaoChegadaConcluida;
    private bool aguardandoChegadaCityPark;
    private bool finalizacaoIniciada;
    private string idMissaoChegadaCityPark;

    private float tempoParadoCityPark;
    private Vector3 ultimaPosicaoPlayer;
    private int versaoChegadaCityPark;
    private GameObject painelAvisoCityPark;
    private AvisoCompacto avisoCityPark;
    private string mensagemChegadaCityPark;

    private const float DistanciaChegadaCityPark = 2f;
    private const float TempoNecessarioCityPark = 3f;
    private const float VelocidadeMaximaParado = 0.15f;

    [System.NonSerialized] public List<ExercicioBase> exerciciosCompletarFrase;
    [System.NonSerialized] public List<ExercicioBase> exerciciosCriarFrases;
    [System.NonSerialized] public List<ExercicioBase> exerciciosSpeaking;
    [System.NonSerialized] public List<ExercicioBase> exerciciosAlternativas;
    [System.NonSerialized] public List<ExercicioBase> exerciciosWriting;
    [System.NonSerialized] public List<ExercicioBase> exerciciosAssociacao;

    protected override void Start()
    {
        base.Start();
        if (marcadorCityPark != null)
            marcadorCityPark.SetActive(false);
        nivelAtual = DadosJogador.nivelUsuario;
        nomeExibicaoLegenda = "Tour Guide";
        backendManager = new BackendManager();
        audioSource = GetComponent<AudioSource>();
        exerciciosCompletarFrase = GarantirListaExercicios(exerciciosCompletarFrase);
        exerciciosCriarFrases = GarantirListaExercicios(exerciciosCriarFrases);
        exerciciosSpeaking = GarantirListaExercicios(exerciciosSpeaking);
        exerciciosAlternativas = GarantirListaExercicios(exerciciosAlternativas);
        exerciciosWriting = GarantirListaExercicios(exerciciosWriting);
        exerciciosAssociacao = GarantirListaExercicios(exerciciosAssociacao);

        if (horaAtual < 12)
        {
            cumprimento = "Good morning!";
        }
        else if (horaAtual < 18)
        {
            cumprimento = "Good afternoon!";
        }
        else
        {
            cumprimento = "Good evening!";
        }
    }

    private void Update()
    {
        if (!PertenceAoCenarioAtivo || !atendimentoConcluido || !aguardandoChegadaCityPark || finalizacaoIniciada)
        {
            FecharAvisoCityPark();
            return;
        }

        if (!SessaoCenario.Atual.Corresponde(versaoChegadaCityPark) || VisitaAtual != visitaAtendida)
        {
            FecharAvisoCityPark();
            aguardandoChegadaCityPark = false;
            if (marcadorCityPark != null)
                marcadorCityPark.SetActive(false);
            return;
        }

        if (pontoChegadaCityPark == null || movimentoPlayer == null)
        {
            FecharAvisoCityPark();
            return;
        }

        Vector3 posicaoAtual = movimentoPlayer.transform.position;
        Vector3 movimento = posicaoAtual - ultimaPosicaoPlayer;
        ultimaPosicaoPlayer = posicaoAtual;

        // Verifica a distância até o marcador, ignorando a altura.
        Vector3 deslocamento = posicaoAtual - pontoChegadaCityPark.position;
        deslocamento.y = 0f;

        bool dentroDaArea =
            deslocamento.sqrMagnitude <=
            DistanciaChegadaCityPark * DistanciaChegadaCityPark;

        if (dentroDaArea && !GameProgress.EstaEmDialogo)
        {

            if (roteiroDinamicoEmTeste) chegouAoParqueEmTeste = true;
            if (avisoCityPark == null && painelAvisoCityPark != null && !painelAvisoCityPark.activeSelf)
                avisoCityPark = AvisoCompacto.AbrirNoPainel(painelAvisoCityPark, mensagemChegadaCityPark, inferior: true);
            movimento.y = 0f;

            float velocidade = movimento.magnitude /
                Mathf.Max(Time.deltaTime, 0.0001f);

            // Verifica se está parado.
            if (velocidade <= VelocidadeMaximaParado)
            {
                tempoParadoCityPark += Time.deltaTime;
            }
            else
            {
                tempoParadoCityPark = 0f;
            }

            // Conclui a missão após 3 segundos parado.
            if (tempoParadoCityPark >= TempoNecessarioCityPark)
            {
                if (MissionManager.Instance?.MissaoConcluida(idMissaoChegadaCityPark) != true)
                    Emitir("permanencia_confirmada", MissoesVisitorCenter.CityPark);

                if (MissionManager.Instance == null
                    || !MissionManager.Instance.MissaoConcluida(idMissaoChegadaCityPark))
                {
                    Debug.LogError(
                        "VisitorCenterNPC: a missão de chegada não foi concluída no MissionManager."
                    );
                    tempoParadoCityPark = 0f;
                    return;
                }

                aguardandoChegadaCityPark = false;
                FecharAvisoCityPark();

                if (marcadorCityPark != null)
                    marcadorCityPark.SetActive(false);

                Debug.Log("City Park encontrado! Missão concluída.");

                if (!finalizacaoIniciada)
                {
                    finalizacaoIniciada = true;

                    if (roteiroDinamicoEmTeste)
                        parqueConcluidoEmTeste = true;
                    else
                        FinalizarCenarioAposChegada();
                }
            }
        }
        else
        {
            tempoParadoCityPark = 0f;
            FecharAvisoCityPark();
        }
    }

    private void FecharAvisoCityPark()
    {
        avisoCityPark?.Dispose();
        avisoCityPark = null;
    }

    private void OnDisable() => FecharAvisoCityPark();

    private async void FinalizarCenarioAposChegada()
    {
        bool finalizacaoConcluida = false;

        try
        {
            if (!associacaoChegadaConcluida)
            {
                GameProgress.EstaEmDialogo = true;
                TravarControlePlayer();
                try
                {
                    CheckpointJogo.Instance?.CapturarAssociacaoFinal(this, ArrivalAssociationPoint, 1);
                    await AbrirExercicioDoPonto(ArrivalAssociationPoint, 1, exerciciosAssociacao[0]);
                    associacaoChegadaConcluida = true;
                }
                finally
                {
                    GameProgress.EstaEmDialogo = false;
                    LiberarControlePlayer();
                }
            }

            if (RevisaoManager.Instance != null)
                finalizacaoConcluida =
                    await RevisaoManager.Instance.ExecutarRevisaoEExibirModalFinal(this, modalExercicio,
                        legendaOverride: modalLegenda);
            else
                Debug.LogError("RevisaoManager não está disponível para finalizar Visitor Center.");
        }
        catch (Exception erro)
        {
            Debug.LogException(erro, this);
        }
        finally
        {
            if (!finalizacaoConcluida && !associacaoChegadaConcluida && VisitaAtual == visitaAtendida)
            {
                finalizacaoIniciada = false;
                aguardandoChegadaCityPark = true;
                tempoParadoCityPark = 0f;

                if (marcadorCityPark != null)
                    marcadorCityPark.SetActive(true);
            }
        }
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
        var cumprimento = descricao == null ? this.cumprimento : "{{greeting}}";

        exerciciosCompletarFrase.Clear();
        exerciciosCriarFrases.Clear();
        exerciciosSpeaking.Clear();
        exerciciosAlternativas.Clear();
        exerciciosWriting.Clear();
        exerciciosAssociacao.Clear();

        if (nivelAtual == "A1")
        {
            dialogoAtual = new List<string>()
            {
                "Hello. Can I help you?",
                "Is this your first time here?",
                "Do you want to know how to get there?",
                "Turn right. Go straight. Turn left. At the end of the block, turn right."
            };

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "You are a tourist. You are at the tourist information center. Say something about the city.",
                    opcoesFala = new List<string>()
                    {
                        "I need to buy a train ticket\n",
                        "My hotel room is on the third floor\n",
                        "I want to visit some point of the city\n"
                    },
                    respostaCorreta = 2
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "Say that is your first time in the city",
                    opcoesFala = new List<string>()
                    {
                        "Yes, it is\n",
                        "Yes, I do\n",
                        "Yes, it are\n"
                    },
                    respostaCorreta = 0
                }
            );

            exerciciosAlternativas.Add(
                new ExercicioAlternativas()
                {
                    enunciado = "What place would you like to visit?",
                    alternativas = new List<string>() { 
                        "Living room\r\n", 
                        "City park\r\n", 
                        "University clasroom\r\n", 
                        "Hotel room\r\n" },
                    alternativaCorreta = 1
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "You want directions. What do you say?",
                    opcoesFala = new List<string>()
                    {
                        "Yes, I went yesterday\n",
                        "Yes, please\n",
                        "No, I am a park\n"
                    },
                    respostaCorreta = 1
                }
            );

            exerciciosAssociacao.Add(
                    new ExercicioAssociacao()
                    {
                        enunciado = "Match the Portuguese word with the English word.",
                        opcoesPort = new List<string>
                        {
                            "cidade",
                            "parque",
                            "museu",
                            "passagem",
                            "ajuda",
                            "direita",
                            "esquerda",
                            "em frente"
                        },
                        opcoesIngles = new List<string>
                        {
                            "help",
                            "city",
                            "park",
                            "left",
                            "straight",
                            "right",
                            "museum",
                            "ticket",
                        },
                        associacaoCorreta = new List<ParAssociacao>
                        {
                        new ParAssociacao { palavraPortugues = "cidade", palavraIngles = "city" },
                        new ParAssociacao { palavraPortugues = "passagem", palavraIngles = "ticket" },
                        new ParAssociacao { palavraPortugues = "parque", palavraIngles = "park" },
                        new ParAssociacao { palavraPortugues = "museu", palavraIngles = "museum" },
                        new ParAssociacao { palavraPortugues = "ajuda", palavraIngles = "help" },
                        new ParAssociacao { palavraPortugues = "em frente", palavraIngles = "straight" },
                        new ParAssociacao { palavraPortugues = "direita", palavraIngles = "right" },
                        new ParAssociacao { palavraPortugues = "esquerda", palavraIngles = "left" }
                        }
                    }
                );
        }
        else if(nivelAtual=="A2")
        {
            dialogoAtual = new List<string>()
            {
                cumprimento+". How can I help you?",
                "Have you visited our city before?",
                "Here are some tourist attractions. The city park is very popular.",
                "Would you like to know how to get there?",
                "Turn right and go straight. Then, turn right. At the end of the block, turn left",
                "No, it isn't far. It's about a ten-minute walk."
            };

            exerciciosCriarFrases.Add(
                new ExercicioBlocos()
                {
                    enunciado= "Arrange the words to form the correct sentence in english: Eu gostaria de saber mais sobre a cidade",
                    blocosPalavras = new List<string>
                    {
                        "would",
                        "city",
                        "breakfast",
                        "I",
                        "more",
                        "like",
                        "dinner",
                        "the",
                        "know",
                        "to",
                        "about",
                        "room",
                        "lunch",
                        "is",
                        "are"
                    },
                    respostaCorreta = "I would like to know more about the city\n"
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "This is your first time in the city. You need help. What do you say?",
                    opcoesFala = new List<string>()
                    {
                        "I am the menu\n",
                        "The clasroom is right there\n",
                        "Never, could you help me?\n"
                    },
                    respostaCorreta = 2
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "The visitor center employee has told you about local attractions. Say which place you want to visit.",
                    opcoesFala = new List<string>()
                    {
                        "I need to check in at the hotel\n",
                        "The city park looks interesting\n",
                        "I would like to order a hamburger\n"
                    },
                    respostaCorreta = 1
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "Ask for directions to the city park:",
                    opcoesFala = new List<string>()
                    {
                        "Yes, please. I am the directions\n",
                        "Yes, please. How can I get there?\n",
                        "Yes, please. How much is the clothe?\n"
                    },
                    respostaCorreta = 1
                }
            );

            //MUDAR O EXERCICIO ABAIXO DE ACORDO COM AS DIREÇÕES REAIS
            exerciciosAlternativas.Add(
                new ExercicioAlternativas()
                {
                    enunciado = "What should you do go straight?", //ou a direção correta dada no cenário real
                    alternativas = new List<string>() { 
                        "Go back\r\n", 
                        "Turn right\r\n", 
                        "Turn left\r\n", 
                        "Enter the bank\r\n" },
                    alternativaCorreta = 1
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "You have the directions to the park. Now you want to know the distance. Ask the guide",
                    opcoesFala = new List<string>()
                    {
                        "Is the park far from here?\n",
                        "How much does the park cost?\n",
                        "Is the park far from yesterday?\n"
                    },
                    respostaCorreta = 0
                }
            );

            exerciciosCompletarFrase.Add(
                new ExercicioCompletarFrase()
                {
                    enunciado = "Complete the sentence with the correct word:",
                    fraseAntes = "The park is about ",
                    fraseDepois = " minutes away.",
                    respostaCorreta = "ten",
                    opcoes = new List<string>
                    {
                        "11:00",
                        "served",
                        "have",
                        "Which",
                        "five",
                        "ten",
                        "fifteen",
                        "is",
                        "for",
                        "twenty",
                        "I",
                    }
                }
            );

            exerciciosAssociacao.Add(
                new ExercicioAssociacao()
                {
                    enunciado = "Match the Portuguese word with the English word.",
                    opcoesPort = new List<string>
                    {
                        "ponto turístico",
                        "ajuda",
                        "quarteirão",
                        "virar",
                        "continuar",
                        "do outro lado de",
                        "longe",
                        "caminhada",
                        "em frente",
                        "bilhete"
                    },
                    opcoesIngles = new List<string>
                    {
                        "far",
                        "turn",
                        "tourist attraction",
                        "walk",
                        "block",
                        "continue",
                        "help",
                        "across from",
                        "straight",
                        "ticket"
                    },
                    associacaoCorreta = new List<ParAssociacao>
                    {
                        new ParAssociacao { palavraPortugues = "ponto turístico", palavraIngles = "tourist attraction" },
                        new ParAssociacao { palavraPortugues = "ajuda", palavraIngles = "help" },
                        new ParAssociacao { palavraPortugues = "quarteirão", palavraIngles = "block" },
                        new ParAssociacao { palavraPortugues = "virar", palavraIngles = "turn" },
                        new ParAssociacao { palavraPortugues = "continuar", palavraIngles = "continue" },
                        new ParAssociacao { palavraPortugues = "do outro lado de", palavraIngles = "across from" },
                        new ParAssociacao { palavraPortugues = "longe", palavraIngles = "far" },
                        new ParAssociacao { palavraPortugues = "caminhada", palavraIngles = "walk" },
                        new ParAssociacao { palavraPortugues = "em frente", palavraIngles = "straight" },
                        new ParAssociacao { palavraPortugues = "bilhete", palavraIngles = "ticket" }
                    }
                }
            );
        }
        else if(nivelAtual=="B1")
        {
            dialogoAtual = new List<string>()
            {
                cumprimento+". Welcome to the tourist information center. How can I help you today?",
                "Have you been here before?",
                "If it's your first visit, I'd recommend starting with the city park. It's one of the most famous places in the city.",
                "Take the first turn on your right and continue straight ahead. When you reach the end of the block, turn left. Then, take a right turn. It's next to the hotel.",
                "If you don't feel like walking, you can also take bus 42. It stops right in front of the park.",
                "I'd go early, though, because it gets crowded in the afternoon."
            };

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "How would you say that you would like to get to know the city?",
                    opcoesFala = new List<string>()
                    {
                        "I'm cooking the city and I'd like a room.\n",
                        "I visit the city yesterday and places can.\n",
                        "I'm visiting the city and I'd like to know what places I can visit.\n"
                    },
                    respostaCorreta = 2
                }
            );

            exerciciosCriarFrases.Add(
                new ExercicioBlocos()
                {
                    enunciado= "Arrange the words to form the correct sentence in english: Não, esta é a primeira vez que visito a cidade",
                    blocosPalavras = new List<string>
                    {
                        "this",
                        "is",
                        "morning",
                        "time",
                        "visiting",
                        "the",
                        "city",
                        "hotel",
                        "last",
                        "No",
                        "your",
                        "been",
                        "first",
                        "my",
                        "ever"
                    },
                    respostaCorreta = "No, this is my first time visiting the city.\n"
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "After choosing the City Park as a tourist attraction to visit, the user must express interest in the place and ask how to get there.",
                    opcoesFala = new List<string>()
                    {
                        "The City Park looks interesting. How can I get there?\n",
                        "The City Park tastes interesting. Can I pay there?\n",
                        "I am interesting where the city park.\n"
                    },
                    respostaCorreta = 0
                }
            );

            exerciciosWriting.Add(
                new ExercicioWriting()
                {
                    enunciado = "You did not understand one part of the directions. Ask the employee to clarify."
                }
            );

            //MUDAR O EXERCICIO ABAIXO PRA FICAR DE ACORDO COM A DIREÇÃO REAL
            exerciciosAlternativas.Add(
                new ExercicioAlternativas()
                {
                    enunciado = "Where is the city park?",
                    alternativas = new List<string>() { 
                        "Behind the bank\r\n", 
                        "Next to the hotel\r\n", 
                        "Across from the museum\r\n", 
                        "Inside the hotel\r\n" },
                    alternativaCorreta = 1
                }
            );

            exerciciosAssociacao.Add(
                new ExercicioAssociacao()
                {
                    enunciado = "Match the Portuguese word with the English word.",

                    opcoesPort = new List<string>
                    {
                        "ponto turístico",
                        "arredores",
                        "indicar",
                        "cruzamento",
                        "seguir em frente",
                        "esclarecer",
                        "folheto",
                        "chegar a",
                        "ponto de referência",
                        "direções"
                    },

                    opcoesIngles = new List<string>
                    {
                        "directions",
                        "landmark",
                        "brochure",
                        "reach",
                        "intersection",
                        "clarify",
                        "surroundings",
                        "recommend",
                        "go straight",
                        "tourist attraction"
                    },

                    associacaoCorreta = new List<ParAssociacao>
                    {
                        new ParAssociacao { palavraPortugues = "ponto turístico", palavraIngles = "tourist attraction" },
                        new ParAssociacao { palavraPortugues = "arredores", palavraIngles = "surroundings" },
                        new ParAssociacao { palavraPortugues = "indicar", palavraIngles = "recommend" },
                        new ParAssociacao { palavraPortugues = "cruzamento", palavraIngles = "intersection" },
                        new ParAssociacao { palavraPortugues = "seguir em frente", palavraIngles = "go straight" },
                        new ParAssociacao { palavraPortugues = "esclarecer", palavraIngles = "clarify" },
                        new ParAssociacao { palavraPortugues = "folheto", palavraIngles = "brochure" },
                        new ParAssociacao { palavraPortugues = "chegar a", palavraIngles = "reach" },
                        new ParAssociacao { palavraPortugues = "ponto de referência", palavraIngles = "landmark" },
                        new ParAssociacao { palavraPortugues = "direções", palavraIngles = "directions" }
                    }
                }
            );
        }
else if (nivelAtual == "A1-A2")
{
    dialogoAtual = new List<string>()
    {
        cumprimento + ". How can I help you?",
        "Is this your first time visiting our city?",
        "The City Park is a popular place to visit. Would you like to go there?",
        "Turn right and walk straight ahead. At the end of the block, turn left. Then turn right again. The park is next to the hotel.",
        "It takes about ten minutes to get there on foot."
    };

    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "You are visiting the city for the first time. Tell the tour guide that you would like to visit some attractions.",
            opcoesFala = new List<string>()
            {
                "I'd like to order something to eat.\n",
                "I'd like to visit some tourist attractions.\n",
                "I need to check in at my hotel.\n"
            },
            respostaCorreta = 1
        }
    );

    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "The guide asks if this is your first time in the city. Choose the appropriate response.",
            opcoesFala = new List<string>()
            {
                "Yes, I am the city.\n",
                "No, I like the directions.\n",
                "Yes, this is my first time here.\n"
            },
            respostaCorreta = 2
        }
    );

    exerciciosAlternativas.Add(
        new ExercicioAlternativas()
        {
            enunciado = "According to the guide, where is the City Park?",
            alternativas = new List<string>()
            {
                "Behind the airport.\r\n",
                "Inside the museum.\r\n",
                "Across from the university.\r\n",
                "Next to the hotel.\r\n"
            },
            alternativaCorreta = 3
        }
    );

    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "You want to know how long it takes to walk to the City Park. What should you ask?",
            opcoesFala = new List<string>()
            {
                "How much does the hotel room cost?\n",
                "What time does the museum close yesterday?\n",
                "How long does it take to get there on foot?\n"
            },
            respostaCorreta = 2
        }
    );

    exerciciosAssociacao.Add(
        new ExercicioAssociacao()
        {
            enunciado = "Match the Portuguese word or expression with the English equivalent.",

            opcoesPort = new List<string>()
            {
                "ponto turístico",
                "primeira visita",
                "quarteirão",
                "virar à direita",
                "virar à esquerda",
                "seguir em frente",
                "ao lado de",
                "a pé"
            },

            opcoesIngles = new List<string>()
            {
                "on foot",
                "turn left",
                "first visit",
                "next to",
                "go straight",
                "block",
                "tourist attraction",
                "turn right"
            },

            associacaoCorreta = new List<ParAssociacao>()
            {
                new ParAssociacao { palavraPortugues = "ponto turístico", palavraIngles = "tourist attraction" },
                new ParAssociacao { palavraPortugues = "primeira visita", palavraIngles = "first visit" },
                new ParAssociacao { palavraPortugues = "quarteirão", palavraIngles = "block" },
                new ParAssociacao { palavraPortugues = "virar à direita", palavraIngles = "turn right" },
                new ParAssociacao { palavraPortugues = "virar à esquerda", palavraIngles = "turn left" },
                new ParAssociacao { palavraPortugues = "seguir em frente", palavraIngles = "go straight" },
                new ParAssociacao { palavraPortugues = "ao lado de", palavraIngles = "next to" },
                new ParAssociacao { palavraPortugues = "a pé", palavraIngles = "on foot" }
            }
        }
    );
}
else if (nivelAtual == "A2-B1")
{
    dialogoAtual = new List<string>()
    {
        cumprimento + ". Welcome to the visitor center. How can I assist you today?",
        "Have you visited our city before, or is this your first time here?",
        "I'd recommend the City Park. It is one of the most popular attractions in the area.",
        "To get there, take the first turn on your right and continue straight ahead. At the end of the block, turn left. Then, take another right. The park is next to the hotel.",
        "The walk should take approximately ten minutes. If you prefer not to walk, you can take bus 42, which stops in front of the park.",
        "I'd recommend visiting in the morning, as the park tends to get crowded in the afternoon."
    };

    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "You are visiting the city and would like recommendations. Explain to the guide that you want to explore local attractions.",
            opcoesFala = new List<string>()
            {
                "I'd like to know where I can collect my luggage.\n",
                "I'm visiting the city and would like to know which attractions you recommend.\n",
                "I'm looking for a hotel room near the airport.\n"
            },
            respostaCorreta = 1
        }
    );

    exerciciosCriarFrases.Add(
        new ExercicioBlocos()
        {
            enunciado = "Arrange the words to form the correct sentence in English: Esta é minha primeira vez visitando a cidade.",
            blocosPalavras = new List<string>()
            {
                "my",
                "city",
                "first",
                "visiting",
                "this",
                "time",
                "the",
                "is",
                "hotel",
                "been",
                "ever",
                "in"
            },
            respostaCorreta = "This is my first time visiting the city.\n"
        }
    );

    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "The guide recommends the City Park. Express your interest and ask for directions.",
            opcoesFala = new List<string>()
            {
                "The City Park looks interesting. Could you tell me how much a hotel room costs?\n",
                "I'd like to know whether the airport has a restaurant.\n",
                "The City Park sounds interesting. Could you explain how I can get there?\n"
            },
            respostaCorreta = 2
        }
    );

    exerciciosWriting.Add(
        new ExercicioWriting()
        {
            enunciado = "You did not understand the directions to the City Park. Write a polite question asking the guide to explain the route again."
        }
    );

    exerciciosAlternativas.Add(
        new ExercicioAlternativas()
        {
            enunciado = "According to the guide's directions, where should you turn after reaching the end of the block?",
            alternativas = new List<string>()
            {
                "Cross the street and enter the museum.\r\n",
                "Turn left.\r\n",
                "Turn right.\r\n",
                "Go back to the visitor center.\r\n"
            },
            alternativaCorreta = 1
        }
    );

    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "You want to know if there is another way to reach the City Park without walking. Ask the guide.",
            opcoesFala = new List<string>()
            {
                "Can I check in at the park?\n",
                "How long does the museum stay open yesterday?\n",
                "Is there any public transportation I can take to get there?\n"
            },
            respostaCorreta = 2
        }
    );

    exerciciosAssociacao.Add(
        new ExercicioAssociacao()
        {
            enunciado = "Match the Portuguese word or expression with the English equivalent.",

            opcoesPort = new List<string>()
            {
                "recomendar",
                "atração popular",
                "área",
                "seguir em frente",
                "no final do quarteirão",
                "aproximadamente",
                "preferir",
                "ponto de ônibus",
                "ficar lotado",
                "durante a tarde"
            },

            opcoesIngles = new List<string>()
            {
                "approximately",
                "get crowded",
                "recommend",
                "in the afternoon",
                "popular attraction",
                "bus stop",
                "area",
                "at the end of the block",
                "go straight",
                "prefer"
            },

            associacaoCorreta = new List<ParAssociacao>()
            {
                new ParAssociacao { palavraPortugues = "recomendar", palavraIngles = "recommend" },
                new ParAssociacao { palavraPortugues = "atração popular", palavraIngles = "popular attraction" },
                new ParAssociacao { palavraPortugues = "área", palavraIngles = "area" },
                new ParAssociacao { palavraPortugues = "seguir em frente", palavraIngles = "go straight" },
                new ParAssociacao { palavraPortugues = "no final do quarteirão", palavraIngles = "at the end of the block" },
                new ParAssociacao { palavraPortugues = "aproximadamente", palavraIngles = "approximately" },
                new ParAssociacao { palavraPortugues = "preferir", palavraIngles = "prefer" },
                new ParAssociacao { palavraPortugues = "ponto de ônibus", palavraIngles = "bus stop" },
                new ParAssociacao { palavraPortugues = "ficar lotado", palavraIngles = "get crowded" },
                new ParAssociacao { palavraPortugues = "durante a tarde", palavraIngles = "in the afternoon" }
            }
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

    private static void Emitir(string tipo, string alvo) =>
        MissionManager.Instance?.RegistrarEventoVisitorCenter(tipo, alvo);

    protected override void AoIniciarInteracao()
    {
        atendimentoConcluido = false;
        visitaAtendida = VisitaAtual;
        Emitir("npc_interagido", NpcKey);
    }

    protected override async Task IniciarInteracao()
    {
        GameProgress.EstaEmDialogo = true;
        nivelAtual = DadosJogador.nivelUsuario;
        atendimentoConcluido = false;
        associacaoChegadaConcluida = false;
        finalizacaoIniciada = false;
        aguardandoChegadaCityPark = false;
        if (marcadorCityPark != null)
            marcadorCityPark.SetActive(false);

        try
        {
            InicializarConteudosPorNivel();
            catalogoExercicios = await ExerciseManager.Instance.LoadForNpcAsync(NpcKey, nivelAtual);
            if (!catalogoExercicios.Success)
                Debug.LogWarning("VisitorCenterNPC: usando exercícios locais. " + catalogoExercicios.Error);

            await CriarRoteiro(SessaoCenario.Atual.Versao).Executar();
        }
        finally
        {
            GameProgress.EstaEmDialogo = false;
            if (modalLegenda != null)
                modalLegenda.SetActive(false);
            if (textoPularDialogo != null)
                textoPularDialogo.gameObject.SetActive(false);

            LiberarControlePlayer();
        }

        if (VisitaAtual == visitaAtendida)
        {
            LiberarChegadaCityPark();
            if (aguardandoChegadaCityPark)
                CheckpointJogo.Instance?.CapturarCaminhoCityPark();
        }
    }

    internal async Task RetomarCaminhoCheckpoint(int visita, System.Threading.CancellationToken token)
    {
        ValidarVisita(visita);
        AtualizarVisita();
        visitaAtendida = VisitaAtual;
        nivelAtual = SessaoCenario.Atual.Nivel;
        interacaoConcluida = true;
        atendimentoConcluido = false;
        associacaoChegadaConcluida = false;
        finalizacaoIniciada = false;
        aguardandoChegadaCityPark = false;
        InicializarConteudosPorNivel();
        catalogoExercicios = await ExerciseManager.Instance.LoadForNpcAsync(NpcKey, nivelAtual, token);
        token.ThrowIfCancellationRequested();
        ValidarVisita(visita);
        LiberarChegadaCityPark();
        LiberarControlePlayer();
    }

    private void LiberarChegadaCityPark()
    {
        if (pontoChegadaCityPark == null || movimentoPlayer == null)
        {
            Debug.LogWarning("VisitorCenterNPC: atribua o ponto de chegada do City Park e o jogador no Inspector.", this);
            return;
        }

        idMissaoChegadaCityPark = MissoesVisitorCenter.ChaveChegada(nivelAtual);
        if (idMissaoChegadaCityPark == null)
            return;

        FecharAvisoCityPark();
        versaoChegadaCityPark = SessaoCenario.Atual.Versao;
        painelAvisoCityPark = VinculosModaisTcc.Painel(gameObject, "ModalErroAviso");
        mensagemChegadaCityPark = $"Fique parado por {TempoNecessarioCityPark} segundos para completar a missão.";
        tempoParadoCityPark = 0f;
        ultimaPosicaoPlayer = movimentoPlayer.transform.position;
        atendimentoConcluido = true;
        aguardandoChegadaCityPark = true;
        if (marcadorCityPark != null)
            marcadorCityPark.SetActive(true);
    }

    async Task<System.Func<Task>> IRoteiroNpcCheckpoint.PrepararRetomada(Newtonsoft.Json.Linq.JObject visita,
        int versao, System.Threading.CancellationToken token)
    {
        ValidarVisita(versao);
        AtualizarVisita();
        nivelAtual = SessaoCenario.Atual.Nivel;
        cumprimento = RoteiroNpcCheckpoint.SaudacaoSalva(visita);
        InicializarConteudosPorNivel();
        var roteiro = CriarRoteiro(versao);
        var cursor = ValidarCursorDoRoteiro(visita, versao, roteiro, out bool repetirDirecoes);
        bool recuperarVisitorA1 = nivelAtual == "A1" && cursor.Indice == 1
            && (string)visita["line_key"] == "line.visitor_center_npc.4";
        if (cursor.Situacao.Length != 1)
            throw new System.IO.InvalidDataException("Estado inesperado no roteiro de Visitor Center.");
        catalogoExercicios = await ExerciseManager.Instance.LoadForNpcAsync(NpcKey, nivelAtual, token);
        token.ThrowIfCancellationRequested();
        ValidarVisita(versao);
        if (!catalogoExercicios.Success)
            throw new System.IO.InvalidDataException("Catálogo indisponível para retomar Visitor Center.");

        return async () =>
        {
            ValidarVisita(versao);
            visitaAtendida = VisitaAtual;
            atendimentoConcluido = associacaoChegadaConcluida = finalizacaoIniciada = aguardandoChegadaCityPark = false;
            if (marcadorCityPark != null) marcadorCityPark.SetActive(false);
            GameProgress.EstaEmDialogo = true;
            TravarControlePlayer();
            try
            {
                if (repetirDirecoes)
                    await PlayAudioETexto(3);
                await roteiro.Executar(cursor.Indice, recuperarVisitorA1);
            }
            finally
            {
                if (SessaoCenario.Atual.Permite(Cenario, versao))
                {
                    GameProgress.EstaEmDialogo = false;
                    if (modalLegenda != null) modalLegenda.SetActive(false);
                    if (textoPularDialogo != null) textoPularDialogo.gameObject.SetActive(false);
                    LiberarControlePlayer();
                }
            }
            ValidarVisita(versao);
            LiberarChegadaCityPark();
            if (aguardandoChegadaCityPark)
                CheckpointJogo.Instance?.CapturarCaminhoCityPark();
        };
    }

    internal RoteiroNpcCheckpoint DescreverRoteiro(string nivel)
    {
        var conteudo = new ConteudoRoteiro();
        InicializarConteudosPorNivel(conteudo, nivel);
        return CriarRoteiro(0, conteudo, nivel);
    }

    private (int Indice, string[] Situacao) ValidarCursorDoRoteiro(Newtonsoft.Json.Linq.JObject visita,
        int versao, RoteiroNpcCheckpoint roteiro, out bool repetirDirecoes)
    {
        repetirDirecoes = false;
        if ((nivelAtual != "A1-A2" && nivelAtual != "A2-B1") || roteiro.CorrespondeAssinatura(visita))
            return roteiro.Validar(visita);

        if (nivelAtual == "A2-B1")
        {
            var antesDaInversao = CriarRoteiro(versao, respostaAntesDaPergunta: true);
            if (antesDaInversao.CorrespondeAssinatura(visita))
            {
                var cursor = antesDaInversao.Validar(visita);
                // Se a pergunta ainda não foi respondida, apresenta o exercício antes da resposta.
                return (cursor.Indice == 12 ? 11 : cursor.Indice, cursor.Situacao);
            }
        }

        var anterior = CriarRoteiro(versao, formatoAnterior: true).Validar(visita);
        int indice = anterior.Indice;
        if (nivelAtual == "A1-A2")
        {
            // A resposta sobre o tempo de caminhada agora precede o marco da missão.
            indice = System.Math.Min(indice, 8);
        }
        else if (indice >= 10)
        {
            // O exercício de confirmação já terminou. Reproduz a repetição sem refazer exercícios.
            repetirDirecoes = true;
            indice = indice switch
            {
                11 => 11,
                12 or 13 => 13,
                _ => indice + 1
            };
        }
        Debug.Log($"Visitor Center {nivelAtual}: cursor anterior {anterior.Indice} retomado em {indice}.");
        return (indice, anterior.Situacao);
    }

    private RoteiroNpcCheckpoint CriarRoteiro(int visita, ConteudoRoteiro descricao = null,
        string nivelDescricao = null, bool formatoAnterior = false, bool respostaAntesDaPergunta = false)
    {
        string nivelAtual = nivelDescricao ?? this.nivelAtual;
        var dialogoAtual = descricao?.Falas ?? this.dialogoAtual;
        var exerciciosCompletarFrase = descricao?.exerciciosCompletarFrase ?? this.exerciciosCompletarFrase;
        var exerciciosCriarFrases = descricao?.exerciciosCriarFrases ?? this.exerciciosCriarFrases;
        var exerciciosSpeaking = descricao?.exerciciosSpeaking ?? this.exerciciosSpeaking;
        var exerciciosAlternativas = descricao?.exerciciosAlternativas ?? this.exerciciosAlternativas;
        var exerciciosWriting = descricao?.exerciciosWriting ?? this.exerciciosWriting;

        var roteiro = new RoteiroNpcCheckpoint(this, visita, () => new[] { RoteiroNpcCheckpoint.ChaveSaudacao(cumprimento) });
        void Fala(int indice) => roteiro.Fala(dialogoAtual[indice], () => PlayAudioETexto(indice),
            textoIdentidade: nivelAtual == "A2" && indice == 2 ? FalaAtracoesA2Legada : null);
        void Exercicio(string ponto, int ordem, ExercicioBase fallback) =>
            roteiro.Exercicio(ponto, ordem, () => AbrirExercicioDoPonto(ponto, ordem, fallback), modelo: fallback);
        void Evento(string chave, string tipo, string alvo) => roteiro.Acao(chave, () =>
        {
            Emitir(tipo, alvo);
            return Task.CompletedTask;
        });

        switch (nivelAtual)
        {
            case "A1":
                Fala(0);
                Exercicio("city_information", 1, exerciciosSpeaking[0]);
                Fala(1);
                Exercicio("first_visit", 1, exerciciosSpeaking[1]);
                Exercicio("destination_choice", 1, exerciciosAlternativas[0]);
                Fala(2);
                Exercicio("directions_request", 1, exerciciosSpeaking[2]);
                Fala(3);
                Evento("conversation.finished", "conversa_encerrada", NpcKey);
                break;
            case "A2":
                Fala(0);
                Exercicio("city_information", 1, exerciciosCriarFrases[0]);
                Fala(1);
                Exercicio("first_visit", 1, exerciciosSpeaking[0]);
                Fala(2);
                Exercicio("destination_choice", 1, exerciciosSpeaking[1]);
                Evento("exercise.destination_choice.1.event", "exercicio_encerrado", MissoesVisitorCenter.AlvoExercicio("destination_choice", 1));
                Fala(3);
                Exercicio("directions_request", 1, exerciciosSpeaking[2]);
                Fala(4);
                Exercicio("directions_confirmation", 1, exerciciosAlternativas[0]);
                Exercicio("walking_time", 1, exerciciosSpeaking[3]);
                Fala(5);
                Exercicio("walking_time", 2, exerciciosCompletarFrase[0]);
                Evento("exercise.walking_time.2.event", "exercicio_encerrado", MissoesVisitorCenter.AlvoExercicio("walking_time", 2));
                break;
            case "B1":
                Fala(0);
                Exercicio("city_information", 1, exerciciosSpeaking[0]);
                Fala(1);
                Exercicio("first_visit", 1, exerciciosCriarFrases[0]);
                Fala(2);
                Exercicio("directions_request", 1, exerciciosSpeaking[1]);
                Fala(3);
                Exercicio("directions_confirmation", 1, exerciciosWriting[0]);
                Fala(3);
                Fala(4);
                Exercicio("park_location", 1, exerciciosAlternativas[0]);
                Fala(5);
                Evento("line.first_visit.event", "marco_fluxo", MissoesVisitorCenter.FalaB1);
                break;
            case "A1-A2":
                Fala(0);
                Exercicio("city_information", 1, exerciciosSpeaking[0]);
                Fala(1);
                Exercicio("first_visit", 1, exerciciosSpeaking[1]);
                Fala(2);
                Exercicio("park_location", 1, exerciciosAlternativas[0]);
                Fala(3);
                Exercicio("walking_time", 1, exerciciosSpeaking[2]);
                if (!formatoAnterior)
                    Fala(4);
                Evento("exercise.walking_time.1.event", "exercicio_encerrado", MissoesVisitorCenter.AlvoExercicio("walking_time", 1));
                break;
            case "A2-B1":
                Fala(0);
                Exercicio("city_information", 1, exerciciosSpeaking[0]);
                Fala(1);
                Exercicio("first_visit", 1, exerciciosCriarFrases[0]);
                Evento("exercise.first_visit.1.event", "exercicio_encerrado", MissoesVisitorCenter.AlvoExercicio("first_visit", 1));
                Fala(2);
                Exercicio("directions_request", 1, exerciciosSpeaking[1]);
                Fala(3);
                Exercicio("directions_confirmation", 1, exerciciosWriting[0]);
                if (!formatoAnterior)
                    Fala(3);
                Exercicio("directions_confirmation", 2, exerciciosAlternativas[0]);
                if (formatoAnterior || respostaAntesDaPergunta)
                    Fala(4);
                Exercicio("transportation", 1, exerciciosSpeaking[2]);
                if (!formatoAnterior && !respostaAntesDaPergunta)
                    Fala(4);
                if (!formatoAnterior)
                    Fala(5);
                Evento("exercise.transportation.1.event", "exercicio_encerrado", MissoesVisitorCenter.AlvoExercicio("transportation", 1));
                if (formatoAnterior)
                    Fala(5);
                break;
        }
        if (visita != 0 && SessaoCenario.Atual.Roteiro is RoteiroVersionado versao)
            roteiro.VincularVersao(versao, ApresentarTexto, "exercise.visitor_center_npc.arrival_vocabulary.1");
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
        if (SessaoCenario.Atual.Roteiro != null)
            throw new System.IO.InvalidDataException("Exercicio ausente na versao fixada.");

        Debug.LogWarning($"VisitorCenterNPC: usando exercício local em {nivelAtual}/{pointKey}/{ordem}.");
        return AbrirExercicio(tipo, fallback);
    }

    public Task AbrirExercicio(TipoExercicio tipo, ExercicioBase ex) =>
        ApresentarExercicioVisitor(tipo, ex);

    private async Task ApresentarExercicioVisitor(TipoExercicio tipo, ExercicioBase ex,
        System.Action<bool?> resultadoEmTeste = null, System.Threading.CancellationToken cancelamento = default,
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

        if (resultadoEmTeste != null && CheckpointDinamicoEditor.Ativo is { } checkpoint)
            await checkpoint.AguardarRenovacaoDoAtendimento(cancelamento);
        modalExercicio.Abrir(tipo, ex, this, faseAssociacao: tipo == TipoExercicio.Associacao,
            resultadoEmTeste: resultadoEmTeste);
        configurar?.Invoke(modalExercicio);

        if (legenda != null) 
        {
            legenda.AjustarPosicaoPeloEstadoDoJogo(); 
        }

        try
        {
            while (!modalExercicio.exercicioFinalizado)
            {
                cancelamento.ThrowIfCancellationRequested();
                if (resultadoEmTeste != null && (modalExercicio.panel == null || !modalExercicio.panel.activeInHierarchy))
                    throw new System.InvalidOperationException("O painel do exercicio de teste foi ocultado.");
                await Task.Yield();
            }
        }
        catch when (resultadoEmTeste != null)
        {
            if (modalExercicio != null) modalExercicio.Fechar();
            if (this != null && PertenceAoCenarioAtivo)
                await SairModoExercicio(tipo);
            throw;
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

    private Task PlayAudioETexto(int i) => ApresentarTexto(dialogoAtual[i]);

    private async Task ApresentarTexto(string texto)
    {
        ultimaFraseDita = texto;
        await ApresentarFalaDoRoteiro(backendManager, audioSource, idNpcParaVoz,
            nomeExibicaoLegenda, ultimaFraseDita, modalLegenda, textoPularDialogo);
    }

    public override async Task FalarFraseCustomizada(string textoParaFalar)
    {
        if (string.IsNullOrEmpty(textoParaFalar)) return;
        int visita = SessaoCenario.Atual.Versao;
        ValidarVisita(visita);

        byte[] audioBytes = await backendManager.GerarAudio(textoParaFalar, idNpcParaVoz);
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
            audioSource.clip = clip;
            if (modalLegenda != null)
            {
                modalLegenda.SetActive(true);

                if (textoPularDialogo != null)
                    textoPularDialogo.gameObject.SetActive(false);

                modalLegenda.GetComponent<ModalLegenda>()
                    .MostrarLegenda(nomeExibicaoLegenda, textoParaFalar);
            }
            
            await ReproduzirVoz(audioSource, visita);
            ValidarVisita(visita);

            if (modalLegenda != null)
            {
                modalLegenda.SetActive(false);
            }
        }
    }
}
