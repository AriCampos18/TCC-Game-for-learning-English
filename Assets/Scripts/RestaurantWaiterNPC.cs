// using System.Collections.Generic;
// using System.Threading.Tasks;
// using UnityEngine;
// using UnityEngine.Networking;
// using System.IO;
// using TMPro;
// using System;

// public class RestaurantWaiterNPC : InteracaoNPC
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

//     private bool conversaClienteConcluida;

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
//         nomeExibicaoLegenda = "Restaurant Waiter";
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

//     private void InicializarConteudosPorNivel()
//     {
//         exerciciosCompletarFrase.Clear();
//         exerciciosCriarFrases.Clear();
//         exerciciosSpeaking.Clear();
//         exerciciosAlternativas.Clear();
//         exerciciosWriting.Clear();
//         exerciciosAssociacao.Clear();

//         if (nivelAtual == "A1")
//         {
//             dialogoAtual = new List<string>()
//             {
//                 "Welcome!",
//                 "Here is the menu.",
//                 "Are you ready to order?",
//                 "Anything to drink?",
//                 "OK. Your order will be ready in about fifteen minutes.",
//                 "How can I help you?",
//                 "Of course",
//                 "Here it is",
//                 "Sure. The bill is 30 dollars. Cash or card?"
//             };

//             exerciciosSpeaking.Add(
//                     new ExercicioSpeaking()
//                     {
//                         enunciado = "You want a hamburger. What do you say to the waiter?",
//                         opcoesFala = new List<string>()
//                         {
//                             "I need to check out of my hotel\n",
//                             "CI like order hamburger yesterday\n",
//                             "I would like a hamburger, please\n"
//                         },
//                         respostaCorreta = 2
//                     }
//             );  

//             exerciciosAlternativas.Add(
//                     new ExercicioAlternativas()
//                     {
//                         enunciado = "Ask for some drink to the waiter",
//                         alternativas = new List<string>() { 
//                         "I would like a juice, please\r\n", 
//                         "I would like a hamburger, please\r\n", 
//                         "I would like the menu, please\r\n", 
//                         "I would like the bill, please\r\n" },
//                         alternativaCorreta = 0
//                     }
//             );  

//             exerciciosCriarFrases.Add(
//                 new ExercicioBlocos()
//                 {
//                     enunciado= "Arrange the words to form the correct sentence in english: Posso levar isso para viagem?",
//                     blocosPalavras = new List<string>
//                     {
//                         "this",
//                         "Can",
//                         "order",
//                         "go",
//                         "I",
//                         "take",
//                         "menu",
//                         "to",
//                         "eat",
//                         "it",
//                         "please",
//                         "for",
//                         "table",
//                         "the"
//                     },
//                     respostaCorreta = "Can I take this to go?\n"
//                 }
//             );

//             exerciciosSpeaking.Add(
//                     new ExercicioSpeaking()
//                     {
//                         enunciado = "You want to pay. What do you say to the waiter?",
//                         opcoesFala = new List<string>()
//                         {
//                             "Could I have some extra napkins, please?\n",
//                             "Can I have the bill, please?\n",
//                             "Is the soup served hot?\n"
//                         },
//                         respostaCorreta = 1
//                     }
//             );  

//             exerciciosAlternativas.Add(
//                     new ExercicioAlternativas()
//                     {
//                         enunciado = "The waiter asks how you want to pay. Choose the correct answer.",
//                         alternativas = new List<string>() { 
//                         "By card\r\n", 
//                         "By table\r\n", 
//                         "By menu\r\n", 
//                         "By hamburger\r\n" },
//                         alternativaCorreta = 0
//                     }
//             );  

//             exerciciosSpeaking.Add(
//                     new ExercicioSpeaking()
//                     {
//                         enunciado = "Say thank you to the waiter."
//                     }
//             );  

//             exerciciosAssociacao.Add(
//                 new ExercicioAssociacao()
//                 {
//                     enunciado = "Match the Portuguese word with the English word.",

//                     opcoesPort = new List<string>
//                     {
//                         "cardápio",
//                         "pedido",
//                         "hambúrguer",
//                         "suco",
//                         "conta",
//                         "pagar",
//                         "água"
//                     },

//                     opcoesIngles = new List<string>
//                     {
//                         "water",
//                         "menu",
//                         "bill",
//                         "hamburger",
//                         "pay",
//                         "order",
//                         "juice"
//                     },

//                     associacaoCorreta = new List<ParAssociacao>
//                     {
//                         new ParAssociacao { palavraPortugues = "cardápio", palavraIngles = "menu" },
//                         new ParAssociacao { palavraPortugues = "pedido", palavraIngles = "order" },
//                         new ParAssociacao { palavraPortugues = "hambúrguer", palavraIngles = "hamburger" },
//                         new ParAssociacao { palavraPortugues = "suco", palavraIngles = "juice" },
//                         new ParAssociacao { palavraPortugues = "conta", palavraIngles = "bill" },
//                         new ParAssociacao { palavraPortugues = "pagar", palavraIngles = "pay" },
//                         new ParAssociacao { palavraPortugues = "água", palavraIngles = "water" }
//                     }
//                 }
//             );
//         }
//         else if(nivelAtual=="A2")
//         {
//             dialogoAtual = new List<string>()
//             {
//                 cumprimento+". Welcome to our restaurant.",
//                 "Here is the menu. Take your time.",
//                 "Are you ready to order?",
//                 "Your order will be ready in about twenty minutes.",
//                 "Here is your hamburger and orange juice",
//                 "Is everything okay with your meal?",
//                 "Of course. I'll bring it right away.",
//                 "Sure. Your bill is $43. WWould you like to pay by card or cash?",
//                 "Thank you. I hope you enjoyed your meal. Come back soon!"
//             };

//             exerciciosCriarFrases.Add(
//                 new ExercicioBlocos()
//                 {
//                     enunciado= "Arrange the words to form the correct sentence in english: Eu gostaria de um hambúrguer e um suco de laranja, por favor",
//                     blocosPalavras = new List<string>
//                     {
//                         "orange",
//                         "I",
//                         "please",
//                         "sandwich",
//                         "would",
//                         "juice",
//                         "like",
//                         "a",
//                         "hamburger",
//                         "and",
//                         "water",
//                         "some",
//                         "the",
//                         "pizza",
//                         "an"
//                     },
//                     respostaCorreta = "I would like a hamburger and an orange juice, please\n"
//                 }
//             );

//             exerciciosAlternativas.Add(
//                     new ExercicioAlternativas()
//                     {
//                         enunciado = "How long will the order take?",
//                         alternativas = new List<string>() { 
//                         "5 minutes\r\n", 
//                         "10 minutes\r\n", 
//                         "15 minutes\r\n", 
//                         "30 minutes\r\n" },
//                         alternativaCorreta = 2
//                     }
//             ); 

//             exerciciosCompletarFrase.Add(
//                 new ExercicioCompletarFrase()
//                 {
//                     enunciado = "Complete the sentence with the correct words:",
//                     partesFrase = new List<string>
//                     {
//                         "Could you ",
//                         " up the ",
//                         " of my burger, please?"
//                     },
//                     respostaCorreta = "wrap, rest",
//                     opcoes = new List<string>
//                     {
//                         "everything",
//                         "rest",
//                         "ready",
//                         "wrap",
//                         "perfect",
//                         "No",
//                         "are",
//                         "the",
//                         "food",
//                         "very",
//                         "it"
//                     }
//                 }
//             );

//             exerciciosCompletarFrase.Add(
//                 new ExercicioCompletarFrase()
//                 {
//                     enunciado = "Complete the sentence with the correct words:",
//                     partesFrase = new List<string>
//                     {
//                         "",
//                         " I have the ",
//                         ", please?"
//                     },
//                     respostaCorreta = "Could, bill",
//                     opcoes = new List<string>
//                     {
//                         "bill",
//                         "price",
//                         "heat",
//                         "menu",
//                         "pack",
//                         "cut",
//                         "order",
//                         "Could"
//                     }
//                 }
//             );

//             exerciciosAlternativas.Add(
//                     new ExercicioAlternativas()
//                     {
//                         enunciado = "Select the correct option to answer the waiter.",
//                         alternativas = new List<string>() { 
//                         "I'd like to pay by card, please\r\n", 
//                         "I'd like to pay by table\r\n", 
//                         "I'd like to pay by hamburger\r\n", 
//                         "I'd like to pay by menu\r\n" },
//                         alternativaCorreta = 0
//                     }
//             ); 

//             exerciciosAssociacao.Add(
//                 new ExercicioAssociacao()
//                 {
//                     enunciado = "Match the Portuguese word with the English word.",

//                     opcoesPort = new List<string>
//                     {
//                         "acompanhamento",
//                         "embalagem",
//                         "talheres",
//                         "pedido",
//                         "restante",
//                         "conta",
//                         "dinheiro em espécie",
//                         "troco"
//                     },

//                     opcoesIngles = new List<string>
//                     {
//                         "change",
//                         "order",
//                         "cash",
//                         "side dish",
//                         "package",
//                         "bill",
//                         "cutlery",
//                         "leftovers"
//                     },

//                     associacaoCorreta = new List<ParAssociacao>
//                     {
//                         new ParAssociacao { palavraPortugues = "acompanhamento", palavraIngles = "side dish" },
//                         new ParAssociacao { palavraPortugues = "embalagem", palavraIngles = "package" },
//                         new ParAssociacao { palavraPortugues = "talheres", palavraIngles = "cutlery" },
//                         new ParAssociacao { palavraPortugues = "pedido", palavraIngles = "order" },
//                         new ParAssociacao { palavraPortugues = "restante", palavraIngles = "leftovers" },
//                         new ParAssociacao { palavraPortugues = "conta", palavraIngles = "bill" },
//                         new ParAssociacao { palavraPortugues = "dinheiro em espécie", palavraIngles = "cash" },
//                         new ParAssociacao { palavraPortugues = "troco", palavraIngles = "change" }
//                     }
//                 }
//             );
//         }
//         else if(nivelAtual=="B1")
//         {
//             dialogoAtual = new List<string>()
//             {
//                 cumprimento+". Welcome. Here is the menu. Let me know when you're ready to order.",
//                 "It comes with a beef patty, cheese, lettuce, tomato, and onion. You can also add bacon for 5 dollars.",
//                 "The haburger is our best-seller. Most customers love it.",
//                 "Anything else?",
//                 "Your order should be ready in about ten minutes. I'll bring it to you as soon as it's ready.",
//                 "How was everything? Did you enjoy your meal?",
//                 "Certainly. I'll be right back.",
//                 "Here is the bag with your food.",
//                 "Your bill is R$42. Would you like to pay by card or cash?",
//                 "Thank you very much. Would you like a receipt?"
//             };

//             exerciciosSpeaking.Add(
//                     new ExercicioSpeaking()
//                     {
//                         enunciado = "You are interested in the hambuger. Ask what comes with it.",
//                     }
//             );

//             exerciciosSpeaking.Add(
//                     new ExercicioSpeaking()
//                     {
//                         enunciado = "Ask the restaurant employee for a recommendation to help you choose a dish.",
//                         opcoesFala = new List<string>()
//                         {
//                             "Why did you recommended this dish to me?\n",
//                             "Could you tell me when the airport check-in desk opens?\n",
//                             "Could you recommend a dish from the menu?\n"
//                         },
//                         respostaCorreta = 2
//                     }
//             );  

//             exerciciosCriarFrases.Add(
//                 new ExercicioBlocos()
//                 {
//                     enunciado= "Arrange the words to form the correct sentence in english: Eu gostaria de pedir um hambúrguer acompanhado de um suco de limão, por favor.",
//                     blocosPalavras = new List<string>
//                     {
//                         "lemon",
//                         "would",
//                         "meal",
//                         "please",
//                         "hamburger",
//                         "to",
//                         "some",
//                         "I",
//                         "by",
//                         "juice",
//                         "order",
//                         "the",
//                         "an",
//                         "accompanied",
//                         "drink",
//                         "a",
//                         "like",
//                         "Could",
//                         "with"
//                     },
//                     respostaCorreta = "I would like to order a hamburger, accompanied by an lemon juice, please.\n"
//                 }
//             );

//             exerciciosCriarFrases.Add(
//                 new ExercicioBlocos()
//                 {
//                     enunciado= "Arrange the words to form the correct sentence in english: Não, obrigado. Isso é tudo o que vou pedir por enquanto.",
//                     blocosPalavras = new List<string>
//                     {
//                         "order",
//                         "No",
//                         "everything",
//                         "for",
//                         "I'll",
//                         "thank",
//                         "now",
//                         "That's",
//                         "please",
//                         "you",
//                         "all",
//                         "the",
//                         "would",
//                         "too",
//                         "much"
//                     },
//                     respostaCorreta = "No, thank you. That’s all I’ll order for now.\n"
//                 }
//             );

//             exerciciosCompletarFrase.Add(
//                 new ExercicioCompletarFrase()
//                 {
//                     enunciado = "Complete the sentence with the correct words:",
//                     partesFrase = new List<string>
//                     {
//                         "Your order should be ready in about ",
//                         " ",
//                         ", please?"
//                     },
//                     respostaCorreta = "20, minutes",
//                     opcoes = new List<string>
//                     {
//                         "minutes",
//                         "price",
//                         "heat",
//                         "menu",
//                         "pack",
//                         "20",
//                         "cut",
//                         "30",
//                         "12",
//                         "half",
//                         "hour",
//                         "ready"
//                     }
//                 }
//             );

//             exerciciosWriting.Add(
//                 new ExercicioWriting()
//                 {
//                     enunciado = "Compliment the burger to the waiter."
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "You couldn't finish your hamburger. Ask the waiter to wrap the rest for you."
//                 }
//             );  

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "Ask the waiter for the bill politely so you can pay for your meal."
//                 }
//             ); 

//             exerciciosSpeaking.Add(
//                     new ExercicioSpeaking()
//                     {
//                         enunciado = "You are ready to pay for your meal. Choose the most appropriate way to tell the waiter how you would like to pay.",
//                         opcoesFala = new List<string>()
//                         {
//                             "I’d prefer to pay by card, if that’s possible\n",
//                             "I’ve already paid for my meal, so I don’t need the bill\n",
//                             "Could I pay for the table next to the window, please?\n"
//                         },
//                         respostaCorreta = 0
//                     }
//             );

//             exerciciosAlternativas.Add(
//                     new ExercicioAlternativas()
//                     {
//                         enunciado = "Choose the most appropriate response to politely decline an additional offer after finishing your meal",
//                         alternativas = new List<string>() { 
//                         "I’d like to buy a coat that matches my shoes\r\n", 
//                         "I usually take the bus to school because it’s more convenient\r\n", 
//                         "She’s preparing dinner at home while her family sets the table\r\n", 
//                         "No, thank you. Everything was delicious, and I really enjoyed the meal.\r\n" },
//                         alternativaCorreta = 3
//                     }
//             );

//             exerciciosAssociacao.Add(
//                 new ExercicioAssociacao()
//                 {
//                     enunciado = "Match the Portuguese word or expression with its English equivalent.",

//                     opcoesPort = new List<string>
//                     {
//                         "ingredientes",
//                         "mais vendido",
//                         "porção",
//                         "saboroso",
//                         "sobras",
//                         "embrulhar para viagem",
//                         "conta",
//                         "pagar em dinheiro",
//                         "recomendar",
//                         "acompanhamento"
//                     },

//                     opcoesIngles = new List<string>
//                     {
//                         "bill",
//                         "side dish",
//                         "leftovers",
//                         "ingredients",
//                         "pay in cash",
//                         "best-seller",
//                         "wrap up",
//                         "portion",
//                         "recommend",
//                         "delicious"
//                     },

//                     associacaoCorreta = new List<ParAssociacao>
//                     {
//                         new ParAssociacao { palavraPortugues = "ingredientes", palavraIngles = "ingredients" },
//                         new ParAssociacao { palavraPortugues = "mais vendido", palavraIngles = "best-seller" },
//                         new ParAssociacao { palavraPortugues = "porção", palavraIngles = "portion" },
//                         new ParAssociacao { palavraPortugues = "saboroso", palavraIngles = "delicious" },
//                         new ParAssociacao { palavraPortugues = "sobras", palavraIngles = "leftovers" },
//                         new ParAssociacao { palavraPortugues = "embrulhar para viagem", palavraIngles = "wrap up" },
//                         new ParAssociacao { palavraPortugues = "conta", palavraIngles = "bill" },
//                         new ParAssociacao { palavraPortugues = "pagar em dinheiro", palavraIngles = "pay in cash" },
//                         new ParAssociacao { palavraPortugues = "recomendar", palavraIngles = "recommend" },
//                         new ParAssociacao { palavraPortugues = "acompanhamento", palavraIngles = "side dish" }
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

//     private void IniciarMissao(string id, string texto, string traducao)
//     {
//         MissionManager.AdicionarMissaoNPC(id, texto, traducao);
//     }

//     private void ConcluirMissao(string id)
//     {
//         MissionManager.ConcluirMissaoNPC(id);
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

//         if (RevisaoManager.Instance != null)
//             await RevisaoManager.Instance.ExecutarRevisaoEExibirModalFinal(this);
//         else
//             Debug.LogError("RevisaoManager não está disponível para finalizar Restaurant.");
//     }

//     private async Task interacaoA1()
//     {
//         int i = 0;

//         IniciarMissao("rest_a1_entrar", "Entre no restaurante e sente-se em uma mesa", "Enter the restaurant and sit at a table");
//         await PlayAudioETexto(i++); // Welcome!
//         await PlayAudioETexto(i++); // Here is the menu.
//         ConcluirMissao("rest_a1_entrar");

//         IniciarMissao("rest_a1_pedido", "Olhe o menu e faça seu pedido", "Look at the menu and place your order");
//         await PlayAudioETexto(i++); // Are you ready to order?

//         exAtual = exerciciosSpeaking[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Anything to drink?

//         exAtual = exerciciosAlternativas[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Your order will be ready...
//         ConcluirMissao("rest_a1_pedido");

//         IniciarMissao("rest_a1_comer", "Coma a comida", "Eat your meal");
//         // O avanço para a próxima fala representa o retorno do usuário após a refeição.
//         await PlayAudioETexto(i++); // How can I help you?
//         ConcluirMissao("rest_a1_comer");

//         IniciarMissao("rest_a1_viagem", "Solicite a refeição para viagem", "Ask to have your meal packed to go");
//         exAtual = exerciciosCriarFrases[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Of course.
//         await PlayAudioETexto(i++); // Here it is.
//         ConcluirMissao("rest_a1_viagem");

//         IniciarMissao("rest_a1_pagamento", "Realize o pagamento", "Pay the bill");
//         exAtual = exerciciosSpeaking[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Bill amount and payment question.

//         await AbrirExercicio(ObterTipoExercicio(exerciciosAlternativas[1]), exerciciosAlternativas[1]);

//         exAtual = exerciciosSpeaking[2];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         ConcluirMissao("rest_a1_pagamento");
//         await AbrirExercicio(ObterTipoExercicio(exerciciosAssociacao[0]), exerciciosAssociacao[0]);
//     }

//     private async Task interacaoA2()
//     {
//         int i = 0;

//         IniciarMissao("rest_a2_entrar", "Entre no restaurante e sente-se em uma mesa", "Enter the restaurant and sit at a table");
//         await PlayAudioETexto(i++); // Welcome.
//         await PlayAudioETexto(i++); // Menu.
//         ConcluirMissao("rest_a2_entrar");

//         IniciarMissao("rest_a2_pedido", "Faça seu pedido ao garçom", "Place your order with the waiter");
//         await PlayAudioETexto(i++); // Are you ready to order?

//         exAtual = exerciciosCriarFrases[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Order ready in 15 minutes.
//         exAtual = exerciciosAlternativas[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);
//         ConcluirMissao("rest_a2_pedido");

//         IniciarMissao("rest_a2_comer", "Coma a comida", "Eat your meal");
//         await PlayAudioETexto(i++); // Food is served.
//         await PlayAudioETexto(i++); // Is everything okay?
//         ConcluirMissao("rest_a2_comer");

//         IniciarMissao("rest_a2_embalagem", "Peça uma embalagem para levar o resto para viagem", "Ask for a container to take the leftovers away");
//         await AbrirExercicio(ObterTipoExercicio(exerciciosCompletarFrase[0]), exerciciosCompletarFrase[0]);

//         await PlayAudioETexto(i++); // Of course. I'll bring it right away.
//         await AbrirExercicio(ObterTipoExercicio(exerciciosCompletarFrase[1]), exerciciosCompletarFrase[1]);
//         ConcluirMissao("rest_a2_embalagem");

//         IniciarMissao("rest_a2_pagamento", "Pague sua conta", "Pay your bill");
//         await PlayAudioETexto(i++); // Bill amount and payment question.

//         exAtual = exerciciosAlternativas[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Thank you.
//         ConcluirMissao("rest_a2_pagamento");

//         await AbrirExercicio(ObterTipoExercicio(exerciciosAssociacao[0]), exerciciosAssociacao[0]);
//     }

//     private async Task interacaoB1()
//     {
//         int i = 0;

//         IniciarMissao("rest_b1_entrar", "Entre no restaurante e sente-se em uma mesa", "Enter the restaurant and sit at a table");
//         await PlayAudioETexto(i++); // Welcome, menu and invitation to order.
//         ConcluirMissao("rest_b1_entrar");

//         IniciarMissao("rest_b1_perguntar_pratos", "Pergunte sobre os pratos disponíveis", "Ask about the dishes on the menu");
//         exAtual = exerciciosSpeaking[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Ingredients.
//         exAtual = exerciciosSpeaking[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Recommendation.
//         ConcluirMissao("rest_b1_perguntar_pratos");

//         IniciarMissao("rest_b1_pedido", "Faça seu pedido", "Place your order");
//         exAtual = exerciciosCriarFrases[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Anything else?
//         exAtual = exerciciosCriarFrases[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Order will be ready.
//         ConcluirMissao("rest_b1_pedido");

//         IniciarMissao("rest_b1_cliente", "Converse com o outro cliente", "Talk to the other customer");
//         await AguardarConversaComCliente();
//         // A conversa com o cliente conclui esta missão no RestaurantClient.

//         IniciarMissao("rest_b1_comer", "Coma sua comida", "Eat your meal");
//         await PlayAudioETexto(i++); // How was everything?
//         ConcluirMissao("rest_b1_comer");

//         IniciarMissao("rest_b1_viagem", "Solicite para levar o restante da refeição para viagem", "Ask to have the rest of your meal packed to go");
//         exAtual = exerciciosWriting[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         exAtual = exerciciosSpeaking[2];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Certainly. I'll be right back.
//         await PlayAudioETexto(i++); // Here is the bag.
//         ConcluirMissao("rest_b1_viagem");

//         IniciarMissao("rest_b1_pagamento", "Pague a conta", "Pay the bill");
//         exAtual = exerciciosSpeaking[3];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Bill amount and payment question.

//         exAtual = exerciciosSpeaking[4];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++); // Thank you. Would you like a receipt?
//         await AbrirExercicio(ObterTipoExercicio(exerciciosAlternativas[0]), exerciciosAlternativas[0]);

//         ConcluirMissao("rest_b1_pagamento");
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

//     private async Task AguardarConversaComCliente()
//     {
//         conversaClienteConcluida = false;

//         // Aqui você pode colocar o garçom no balcão
//         // e iniciar a animação de preparação do pedido.

//         while (!conversaClienteConcluida)
//         {
//             await Task.Yield();
//         }

//         // Aqui você pode finalizar a animação
//         // e fazer o garçom voltar ao atendimento.
//     }

//     public void FinalizarConversaComCliente()
//     {
//         conversaClienteConcluida = true;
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

#if UNITY_EDITOR
using Newtonsoft.Json.Linq;
using System.Threading;
#endif

using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using System.IO;
using TMPro;
using System;
using System.Linq;

public class RestaurantWaiterNPC : InteracaoNPC, IRoteiroNpcCheckpoint
{
    string nivelAtual;
    string cumprimento;
    int horaAtual = DateTime.Now.Hour;
    List<string> dialogoAtual;
    private const string NpcKey = MissoesRestaurant.Garcom;
    private InteracaoRestaurant mesaAtual;
    [SerializeField] private Transform pontoMesa;
    [SerializeField] private Transform pontoBalcao;
    [SerializeField, Tooltip("Pontos intermediários em ordem do balcão para a mesa.")]
    private Transform[] pontosIntermediarios = Array.Empty<Transform>();
    [SerializeField, Min(0.1f)] private float velocidadeGarcom = 1.5f;
    [SerializeField, Min(1f)] private float velocidadeGiroGarcom = 240f;
    private Transform paradaAtual;
    [SerializeField] private Animator animatorGarcom;
    private static readonly int Andando = Animator.StringToHash("IsWalking");
    private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
    private bool temParametroAndando;
    private Quaternion orientacaoDoModelo = Quaternion.identity;
    private float alturaDoModelo;
    private Renderer[] partesVisuais;
    [SerializeField] private Collider[] collidersPisoGarcom = Array.Empty<Collider>();
    [SerializeField] private Transform edificioRestaurante;
    private MeshFilter pisoRestaurante;
    private bool cameraLivreNaMesa;
    private const string GarcomNoBalcao = "waiter.counter";
    private const string GarcomNaMesa = "waiter.table";
    private const string PedidoPronto = "waiter.meal_ready";
    private const string EmbalagemPronta = "waiter.takeaway_ready";
    private const string GarcomAguardandoConsumo = "waiter.meal_counter";
    private const float DuracaoPreparoPedido = 5f;
    private const float DuracaoPreparoEmbalagem = 4f;
    private int ultimaVisita;
    private int VisitaAtual => MissionManager.Instance?.VisitaRestaurant ?? 0;

    protected override bool PermitirReinteracaoAposConclusao => mesaAtual != null;

    protected override bool PodeIniciarComDialogo => mesaAtual != null;
    protected override bool EnquadrarAoIniciarInteracao => false;

    public override bool PodeInteragir() => mesaAtual != null && VisitaAtual == ultimaVisita && base.PodeInteragir();

    internal bool PodeIniciarAtendimento() =>
        isActiveAndEnabled && PertenceAoCenarioAtivo && !GameProgress.EstaEmDialogo && VisitaAtual != 0 && ultimaVisita != VisitaAtual && mesaAtual == null;

    internal async void IniciarAtendimento(InteracaoRestaurant mesa)
    {
        if (!PodeIniciarAtendimento() || mesa == null)
            return;

        bool atendimentoConcluido = false;
        try
        {
            mesa.Sentar();
            mesaAtual = mesa;
            cameraLivreNaMesa = true;
            if (IdentificarMesa(mesa, MesasCheckpoint()) == null)
                Debug.LogWarning("Restaurant: configure chaves de checkpoint únicas nas mesas do garçom.", mesa);
            ultimaVisita = VisitaAtual;
            Emitir("marco_fluxo", "mesa_sentou");
            GameProgress.EstaEmDialogo = true;
            await Interagir();
            atendimentoConcluido = SessaoCenario.Atual.EmResultado;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            Debug.LogException(e, this);
        }
        finally
        {
            if (mesaAtual != null)
            {
                mesaAtual.Encerrar();
                mesaAtual = null;
                if (!atendimentoConcluido)
                {
                    GameProgress.EstaEmDialogo = false;
                    LiberarControlePlayer();
                }
            }
        }
    }
    private ExerciseLoadResult catalogoExercicios;
    public ModalExercicio modalExercicio;
    public GameObject modalLegenda;
    public TextMeshProUGUI textoPularDialogo;
    public ExercicioBase exAtual;

    private bool aguardandoConversaComCliente;
    private bool conversaClienteConcluida;

    [System.NonSerialized] public List<ExercicioBase> exerciciosCompletarFrase;
    [System.NonSerialized] public List<ExercicioBase> exerciciosCriarFrases;
    [System.NonSerialized] public List<ExercicioBase> exerciciosSpeaking;
    [System.NonSerialized] public List<ExercicioBase> exerciciosAlternativas;
    [System.NonSerialized] public List<ExercicioBase> exerciciosWriting;
    [System.NonSerialized] public List<ExercicioBase> exerciciosAssociacao;

    private const string idNpcParaVoz = "waiter";

    protected override void Start()
    {
        base.Start();
        orientacaoDoModelo = CorrecaoDeOrientacaoImportada();
        MedirPivoDaMalha();
        if (edificioRestaurante != null)
        {
            pisoRestaurante = edificioRestaurante.GetComponentsInChildren<MeshFilter>(true)
                .FirstOrDefault(filtro => filtro.sharedMesh != null &&
                    string.Equals(filtro.sharedMesh.name.Replace('_', '.'), "Floor.001", StringComparison.OrdinalIgnoreCase));
        }
        if (pisoRestaurante == null)
            Debug.LogWarning("Restaurant: malha Floor.001 ausente. A altura do garçom usará os colliders de piso vinculados.", this);
        if (animatorGarcom == null) animatorGarcom = GetComponentInChildren<Animator>(true);
        if (animatorGarcom != null)
        {
            animatorGarcom.applyRootMotion = false;
            if (GetComponentInChildren<SkinnedMeshRenderer>(true) == null)
            {
                // O GLB original é uma malha estática, sem um rig para animar.
                animatorGarcom.enabled = false;
            }
            temParametroAndando = animatorGarcom.isActiveAndEnabled && animatorGarcom.parameters.Any(p => p.nameHash == Andando
                && p.type == AnimatorControllerParameterType.Bool);
        }
        RestaurarParada(pontoBalcao);
        if (audioSourceComum == null)
        {
            audioSourceComum = gameObject.AddComponent<AudioSource>();
            audioSourceComum.playOnAwake = false;
        }

        nivelAtual = DadosJogador.nivelUsuario;
        nomeExibicaoLegenda = "Restaurant Waiter";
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

    private void MedirPivoDaMalha()
    {
        partesVisuais = GetComponentsInChildren<Renderer>()
            .Where(r => r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer)).ToArray();
        if (partesVisuais.Length == 0)
        {
            Debug.LogError("Restaurant: o garçom está sem renderizadores ativos.", this);
            return;
        }

        float sola = float.PositiveInfinity;
        var vertices = new List<Vector3>();
        foreach (var parte in partesVisuais)
        {
            if (parte is MeshRenderer && parte.TryGetComponent<MeshFilter>(out var filtro)
                && filtro.sharedMesh != null && filtro.sharedMesh.isReadable)
            {
                filtro.sharedMesh.GetVertices(vertices);
                foreach (var vertice in vertices)
                    sola = Mathf.Min(sola, parte.transform.TransformPoint(vertice).y);
            }
            else
                sola = Mathf.Min(sola, parte.bounds.min.y);
        }
        if (!float.IsInfinity(sola))
            alturaDoModelo = transform.position.y - sola;
    }

    protected override Vector3 ObterPontoDeFoco()
    {
        if (partesVisuais == null || partesVisuais.Length == 0)
            return base.ObterPontoDeFoco();
        var limites = partesVisuais[0].bounds;
        for (int i = 1; i < partesVisuais.Length; i++)
            limites.Encapsulate(partesVisuais[i].bounds);
        var alvo = limites.center;
        alvo.y = Mathf.Lerp(limites.min.y, limites.max.y, alturaFocoCamera);
        return alvo;
    }

    protected override void ReiniciarVisita()
    {
        RestaurarParada(pontoBalcao);
    }

    private void DefinirAndando(bool andando)
    {
        if (animatorGarcom != null && temParametroAndando)
            animatorGarcom.SetBool(Andando, andando);
    }

    private void RestaurarParada(Transform parada)
    {
        DefinirAndando(false);
        if (animatorGarcom != null && animatorGarcom.isActiveAndEnabled && animatorGarcom.HasState(0, Idle))
            animatorGarcom.Play(Idle, 0, 0f);
        if (parada == null) return;
        PosicionarModeloNoPiso(parada.position);
        paradaAtual = parada;
        OrientarNaParada(parada);
    }

    private void PosicionarModeloNoPiso(Vector3 piso)
    {
        piso.y = AlturaDoPiso(piso);
        transform.position = piso + Vector3.up * alturaDoModelo;
    }

    private float AlturaDoPiso(Vector3 referencia)
    {
        if (pisoRestaurante != null)
        {
            var malha = pisoRestaurante.sharedMesh.bounds;
            var piso = pisoRestaurante.transform;
            var dimensoes = malha.size;
            var normalLocal = dimensoes.y <= dimensoes.x && dimensoes.y <= dimensoes.z
                ? Vector3.up : dimensoes.x <= dimensoes.z ? Vector3.right : Vector3.forward;
            var plano = new Plane(piso.TransformDirection(normalLocal), piso.TransformPoint(malha.center));
            if (Mathf.Abs(plano.normal.y) > 0.7f)
            {
                float distancia = plano.GetDistanceToPoint(referencia) / plano.normal.y;
                var contato = referencia - Vector3.up * distancia;
                malha.Expand(0.002f);
                if (malha.Contains(piso.InverseTransformPoint(contato)))
                    return contato.y;
            }
        }

        // Consulta só os colliders do prédio. Tampos e assentos ficam fora da amostragem.
        var raio = new Ray(referencia + Vector3.up * 0.12f, Vector3.down);
        float menorDistancia = 1.2f;
        float altura = referencia.y;
        foreach (var piso in collidersPisoGarcom)
        {
            if (piso == null || !piso.enabled || !piso.gameObject.activeInHierarchy
                || !piso.Raycast(raio, out var contato, menorDistancia) || contato.normal.y < 0.7f) continue;
            menorDistancia = contato.distance;
            altura = contato.point.y;
        }
        return altura;
    }

    protected override float AlturaDoNpcNoExercicio(Vector3 posicaoAlvo, float alturaOriginal)
    {
        posicaoAlvo.y = alturaOriginal - alturaDoModelo;
        return AlturaDoPiso(posicaoAlvo) + alturaDoModelo;
    }

    private void OrientarNaParada(Transform parada)
    {
        Vector3 direcao = parada == pontoMesa && movimentoPlayer != null
            ? movimentoPlayer.transform.position - transform.position : parada.forward;
        OrientarModelo(direcao);
    }

    private void OrientarModelo(Vector3 direcao)
    {
        direcao.y = 0f;
        if (direcao.sqrMagnitude > 0.001f)
            transform.rotation = RotacaoDoModeloNaDirecao(direcao);
    }

    protected override Quaternion RotacaoDoModeloNaDirecao(Vector3 direcao) =>
        base.RotacaoDoModeloNaDirecao(-direcao) * orientacaoDoModelo;

    private async Task IrAte(Transform parada, int visita, System.Threading.CancellationToken cancelamento = default)
    {
        ValidarVisita(visita);
        cancelamento.ThrowIfCancellationRequested();
        if (parada == null || pontoMesa == null || pontoBalcao == null)
            throw new InvalidOperationException("Restaurant: vincule PontoMesa e PontoBalcao para iniciar o atendimento.");

        if (paradaAtual == parada)
        {
            OrientarNaParada(parada);
            return;
        }

        bool indoParaMesa = parada == pontoMesa;
        var percurso = pontosIntermediarios ?? Array.Empty<Transform>();
        int quantidade = percurso.Length;
        float velocidade = Mathf.Max(0.1f, velocidadeGarcom);
        Vector3 piso = transform.position - Vector3.up * alturaDoModelo;
        paradaAtual = null;
        try
        {
            for (int i = 0; i <= quantidade; i++)
            {
                var ponto = i == quantidade ? parada : percurso[indoParaMesa ? i : quantidade - 1 - i];
                if (ponto == null) continue;

                Vector3 destino = ponto.position;
                destino.y = piso.y;
                while (piso != destino)
                {
                    ValidarVisita(visita);
                    cancelamento.ThrowIfCancellationRequested();
                    if (!isActiveAndEnabled) throw new OperationCanceledException();
                    float delta = Time.deltaTime;
                    Vector3 direcao = destino - piso;
                    direcao.y = 0f;
                    if (direcao.sqrMagnitude > 0.0001f)
                        transform.rotation = Quaternion.RotateTowards(transform.rotation,
                            RotacaoDoModeloNaDirecao(direcao), velocidadeGiroGarcom * delta);
                    DefinirAndando(delta > 0f);
                    piso = Vector3.MoveTowards(piso, destino, velocidade * delta);
                    PosicionarModeloNoPiso(piso);
                    await Awaitable.NextFrameAsync();
                }
            }
            ValidarVisita(visita);
            PosicionarModeloNoPiso(parada.position);
            paradaAtual = parada;
            OrientarNaParada(parada);
        }
        finally
        {
            DefinirAndando(false);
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
                "Welcome!",
                "Here is the menu.",
                "Are you ready to order?",
                "Anything to drink?",
                "OK. Your order will be ready in about fifteen minutes.",
                "How can I help you?",
                "Of course",
                "Here it is",
                "Sure. The bill is 30 dollars. Cash or card?"
            };

            exerciciosSpeaking.Add(
                    new ExercicioSpeaking()
                    {
                        enunciado = "You want a hamburger. What do you say to the waiter?",
                        opcoesFala = new List<string>()
                        {
                            "I need to check out of my hotel\n",
                            "CI like order hamburger yesterday\n",
                            "I would like a hamburger, please\n"
                        },
                        respostaCorreta = 2
                    }
            );  

            exerciciosAlternativas.Add(
                    new ExercicioAlternativas()
                    {
                        enunciado = "Ask for some drink to the waiter",
                        alternativas = new List<string>() { 
                        "I would like a juice, please\r\n", 
                        "I would like a hamburger, please\r\n", 
                        "I would like the menu, please\r\n", 
                        "I would like the bill, please\r\n" },
                        alternativaCorreta = 0
                    }
            );  

            exerciciosCriarFrases.Add(
                new ExercicioBlocos()
                {
                    enunciado= "Arrange the words to form the correct sentence in english: Posso levar isso para viagem?",
                    blocosPalavras = new List<string>
                    {
                        "this",
                        "Can",
                        "order",
                        "go",
                        "I",
                        "take",
                        "menu",
                        "to",
                        "eat",
                        "it",
                        "please",
                        "for",
                        "table",
                        "the"
                    },
                    respostaCorreta = "Can I take this to go?\n"
                }
            );

            exerciciosSpeaking.Add(
                    new ExercicioSpeaking()
                    {
                        enunciado = "You want to pay. What do you say to the waiter?",
                        opcoesFala = new List<string>()
                        {
                            "Could I have some extra napkins, please?\n",
                            "Can I have the bill, please?\n",
                            "Is the soup served hot?\n"
                        },
                        respostaCorreta = 1
                    }
            );  

            exerciciosAlternativas.Add(
                    new ExercicioAlternativas()
                    {
                        enunciado = "The waiter asks how you want to pay. Choose the correct answer.",
                        alternativas = new List<string>() { 
                        "By card\r\n", 
                        "By table\r\n", 
                        "By menu\r\n", 
                        "By hamburger\r\n" },
                        alternativaCorreta = 0
                    }
            );  

            exerciciosSpeaking.Add(
                    new ExercicioSpeaking()
                    {
                        modoLivre = true,
                        enunciado = "Say thank you to the waiter."
                    }
            );  

            exerciciosAssociacao.Add(
                new ExercicioAssociacao()
                {
                    enunciado = "Match the Portuguese word with the English word.",

                    opcoesPort = new List<string>
                    {
                        "cardápio",
                        "pedido",
                        "hambúrguer",
                        "suco",
                        "conta",
                        "pagar",
                        "água"
                    },

                    opcoesIngles = new List<string>
                    {
                        "water",
                        "menu",
                        "bill",
                        "hamburger",
                        "pay",
                        "order",
                        "juice"
                    },

                    associacaoCorreta = new List<ParAssociacao>
                    {
                        new ParAssociacao { palavraPortugues = "cardápio", palavraIngles = "menu" },
                        new ParAssociacao { palavraPortugues = "pedido", palavraIngles = "order" },
                        new ParAssociacao { palavraPortugues = "hambúrguer", palavraIngles = "hamburger" },
                        new ParAssociacao { palavraPortugues = "suco", palavraIngles = "juice" },
                        new ParAssociacao { palavraPortugues = "conta", palavraIngles = "bill" },
                        new ParAssociacao { palavraPortugues = "pagar", palavraIngles = "pay" },
                        new ParAssociacao { palavraPortugues = "água", palavraIngles = "water" }
                    }
                }
            );
        }
        else if(nivelAtual=="A2")
        {
            dialogoAtual = new List<string>()
            {
                cumprimento+". Welcome to our restaurant.",
                "Here is the menu. Take your time.",
                "Are you ready to order?",
                "Your order will be ready in about twenty minutes.",
                "Here is your hamburger and orange juice",
                "Is everything okay with your meal?",
                "Of course. I'll bring it right away.",
                "Sure. Your bill is $43. Would you like to pay by card or cash?",
                "Thank you. I hope you enjoyed your meal. Come back soon!"
            };

            exerciciosCriarFrases.Add(
                new ExercicioBlocos()
                {
                    enunciado= "Arrange the words to form the correct sentence in english: Eu gostaria de um hambúrguer e um suco de laranja, por favor",
                    blocosPalavras = new List<string>
                    {
                        "orange",
                        "I",
                        "please",
                        "sandwich",
                        "would",
                        "juice",
                        "like",
                        "a",
                        "hamburger",
                        "and",
                        "water",
                        "some",
                        "the",
                        "pizza",
                        "an"
                    },
                    respostaCorreta = "I would like a hamburger and an orange juice, please\n"
                }
            );

            exerciciosAlternativas.Add(
                    new ExercicioAlternativas()
                    {
                        enunciado = "How long will the order take?",
                        alternativas = new List<string>() { 
                        "5 minutes\r\n", 
                        "10 minutes\r\n", 
                        "20 minutes\r\n", 
                        "30 minutes\r\n" },
                        alternativaCorreta = 2
                    }
            ); 

            exerciciosCompletarFrase.Add(
                new ExercicioCompletarFrase()
                {
                    enunciado = "Complete the sentence with the correct words:",
                    partesFrase = new List<string>
                    {
                        "Could you ",
                        " up the ",
                        " of my burger, please?"
                    },
                    respostasCorretas = new List<string> { "wrap", "rest" },
                    opcoes = new List<string>
                    {
                        "everything",
                        "rest",
                        "ready",
                        "wrap",
                        "perfect",
                        "No",
                        "are",
                        "the",
                        "food",
                        "very",
                        "it"
                    }
                }
            );

            exerciciosCompletarFrase.Add(
                new ExercicioCompletarFrase()
                {
                    enunciado = "Complete the sentence with the correct words:",
                    partesFrase = new List<string>
                    {
                        "",
                        " I have the ",
                        ", please?"
                    },
                    respostasCorretas = new List<string> { "Could", "bill" },
                    opcoes = new List<string>
                    {
                        "bill",
                        "price",
                        "heat",
                        "menu",
                        "pack",
                        "cut",
                        "order",
                        "Could"
                    }
                }
            );

            exerciciosAlternativas.Add(
                    new ExercicioAlternativas()
                    {
                        enunciado = "Select the correct option to answer the waiter.",
                        alternativas = new List<string>() { 
                        "I'd like to pay by card, please\r\n", 
                        "I'd like to pay by table\r\n", 
                        "I'd like to pay by hamburger\r\n", 
                        "I'd like to pay by menu\r\n" },
                        alternativaCorreta = 0
                    }
            ); 

            exerciciosAssociacao.Add(
                new ExercicioAssociacao()
                {
                    enunciado = "Match the Portuguese word with the English word.",

                    opcoesPort = new List<string>
                    {
                        "acompanhamento",
                        "embalagem",
                        "talheres",
                        "pedido",
                        "restante",
                        "conta",
                        "dinheiro em espécie",
                        "troco"
                    },

                    opcoesIngles = new List<string>
                    {
                        "change",
                        "order",
                        "cash",
                        "side dish",
                        "package",
                        "bill",
                        "cutlery",
                        "leftovers"
                    },

                    associacaoCorreta = new List<ParAssociacao>
                    {
                        new ParAssociacao { palavraPortugues = "acompanhamento", palavraIngles = "side dish" },
                        new ParAssociacao { palavraPortugues = "embalagem", palavraIngles = "package" },
                        new ParAssociacao { palavraPortugues = "talheres", palavraIngles = "cutlery" },
                        new ParAssociacao { palavraPortugues = "pedido", palavraIngles = "order" },
                        new ParAssociacao { palavraPortugues = "restante", palavraIngles = "leftovers" },
                        new ParAssociacao { palavraPortugues = "conta", palavraIngles = "bill" },
                        new ParAssociacao { palavraPortugues = "dinheiro em espécie", palavraIngles = "cash" },
                        new ParAssociacao { palavraPortugues = "troco", palavraIngles = "change" }
                    }
                }
            );
        }
        else if(nivelAtual=="B1")
        {
            dialogoAtual = new List<string>()
            {
                cumprimento+". Welcome. Here is the menu. Let me know when you're ready to order.",
                "It comes with a beef patty, cheese, lettuce, tomato, and onion. You can also add bacon for 5 dollars.",
                "The hamburger is our best-seller. Most customers love it.",
                "Anything else?",
                "Your order should be ready in about ten minutes. I'll bring it to you as soon as it's ready.",
                "How was everything? Did you enjoy your meal?",
                "Certainly. I'll be right back.",
                "Here is the bag with your food.",
                "Your bill is R$42. Would you like to pay by card or cash?",
                "Thank you very much. Would you like a receipt?"
            };

            exerciciosSpeaking.Add(
                    new ExercicioSpeaking()
                    {
                        modoLivre = true,
                        enunciado = "You are interested in the hambuger. Ask what comes with it.",
                    }
            );

            exerciciosSpeaking.Add(
                    new ExercicioSpeaking()
                    {
                        enunciado = "Ask the restaurant employee for a recommendation to help you choose a dish.",
                        opcoesFala = new List<string>()
                        {
                            "Why did you recommended this dish to me?\n",
                            "Could you tell me when the airport check-in desk opens?\n",
                            "Could you recommend a dish from the menu?\n"
                        },
                        respostaCorreta = 2
                    }
            );  

            exerciciosCriarFrases.Add(
                new ExercicioBlocos()
                {
                    enunciado= "Arrange the words to form the correct sentence in english: Eu gostaria de pedir um hambúrguer acompanhado de um suco de limão, por favor.",
                    blocosPalavras = new List<string>
                    {
                        "lemon",
                        "would",
                        "meal",
                        "please",
                        "hamburger",
                        "to",
                        "some",
                        "I",
                        "by",
                        "juice",
                        "order",
                        "the",
                        "a",
                        "accompanied",
                        "drink",
                        "a",
                        "like",
                        "Could",
                        "with"
                    },
                    respostaCorreta = "I would like to order a hamburger, accompanied by a lemon juice, please.\n"
                }
            );

            exerciciosCriarFrases.Add(
                new ExercicioBlocos()
                {
                    enunciado= "Arrange the words to form the correct sentence in english: Não, obrigado. Isso é tudo o que vou pedir por enquanto.",
                    blocosPalavras = new List<string>
                    {
                        "order",
                        "No",
                        "everything",
                        "for",
                        "I'll",
                        "thank",
                        "now",
                        "That's",
                        "please",
                        "you",
                        "all",
                        "the",
                        "would",
                        "too",
                        "much"
                    },
                    respostaCorreta = "No, thank you. That's all I'll order for now.\n"
                }
            );

            exerciciosCompletarFrase.Add(
                new ExercicioCompletarFrase()
                {
                    enunciado = "Complete the sentence with the correct words:",
                    partesFrase = new List<string>
                    {
                        "Your order should be ready in about ",
                        " ",
                        "."
                    },
                    respostasCorretas = new List<string> { "10", "minutes" },
                    opcoes = new List<string>
                    {
                        "minutes",
                        "price",
                        "heat",
                        "menu",
                        "pack",
                        "10",
                        "cut",
                        "30",
                        "12",
                        "half",
                        "hour",
                        "ready"
                    }
                }
            );

            exerciciosWriting.Add(
                new ExercicioWriting()
                {
                    enunciado = "Compliment the burger to the waiter."
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    modoLivre = true,
                    enunciado = "You couldn't finish your hamburger. Ask the waiter to wrap the rest for you."
                }
            );  

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    modoLivre = true,
                    enunciado = "Ask the waiter for the bill politely so you can pay for your meal."
                }
            ); 

            exerciciosSpeaking.Add(
                    new ExercicioSpeaking()
                    {
                        enunciado = "You are ready to pay for your meal. Choose the most appropriate way to tell the waiter how you would like to pay.",
                        opcoesFala = new List<string>()
                        {
                            "I’d prefer to pay by card, if that’s possible\n",
                            "I’ve already paid for my meal, so I don’t need the bill\n",
                            "Could I pay for the table next to the window, please?\n"
                        },
                        respostaCorreta = 0
                    }
            );

            exerciciosAlternativas.Add(
                    new ExercicioAlternativas()
                    {
                        enunciado = "Choose the most appropriate response to politely decline an additional offer after finishing your meal",
                        alternativas = new List<string>() { 
                        "I’d like to buy a coat that matches my shoes\r\n", 
                        "I usually take the bus to school because it’s more convenient\r\n", 
                        "She’s preparing dinner at home while her family sets the table\r\n", 
                        "No, thank you. Everything was delicious, and I really enjoyed the meal.\r\n" },
                        alternativaCorreta = 3
                    }
            );

            exerciciosAssociacao.Add(
                new ExercicioAssociacao()
                {
                    enunciado = "Match the Portuguese word or expression with its English equivalent.",

                    opcoesPort = new List<string>
                    {
                        "ingredientes",
                        "mais vendido",
                        "porção",
                        "saboroso",
                        "sobras",
                        "embrulhar para viagem",
                        "conta",
                        "pagar em dinheiro",
                        "recomendar",
                        "acompanhamento"
                    },

                    opcoesIngles = new List<string>
                    {
                        "bill",
                        "side dish",
                        "leftovers",
                        "ingredients",
                        "pay in cash",
                        "best-seller",
                        "wrap up",
                        "portion",
                        "recommend",
                        "delicious"
                    },

                    associacaoCorreta = new List<ParAssociacao>
                    {
                        new ParAssociacao { palavraPortugues = "ingredientes", palavraIngles = "ingredients" },
                        new ParAssociacao { palavraPortugues = "mais vendido", palavraIngles = "best-seller" },
                        new ParAssociacao { palavraPortugues = "porção", palavraIngles = "portion" },
                        new ParAssociacao { palavraPortugues = "saboroso", palavraIngles = "delicious" },
                        new ParAssociacao { palavraPortugues = "sobras", palavraIngles = "leftovers" },
                        new ParAssociacao { palavraPortugues = "embrulhar para viagem", palavraIngles = "wrap up" },
                        new ParAssociacao { palavraPortugues = "conta", palavraIngles = "bill" },
                        new ParAssociacao { palavraPortugues = "pagar em dinheiro", palavraIngles = "pay in cash" },
                        new ParAssociacao { palavraPortugues = "recomendar", palavraIngles = "recommend" },
                        new ParAssociacao { palavraPortugues = "acompanhamento", palavraIngles = "side dish" }
                    }
                }
            );
        }
        else if (nivelAtual == "A1-A2")
{
    dialogoAtual = new List<string>()
    {
        cumprimento + " Welcome to our restaurant!",
        "Here is the menu. You can take your time.",
        "Are you ready to order?",
        "Would you like something to drink?",
        "Your hamburger and orange juice will be ready in about fifteen minutes.",
        "How is your meal? Is everything okay?",
        "Of course. I can bring you a container.",
        "Here is your food to go.",
        "Your bill is 35 dollars. Would you like to pay by card or cash?",
        "Thank you for coming. Have a great day!"
    };

    exerciciosSpeaking.Add(new ExercicioSpeaking()
    {
        enunciado = "You would like to order a hamburger. Tell the waiter what you want.",
        opcoesFala = new List<string>()
        {
            "I would like the bill, please.\n",
            "I would like to book a hotel room.\n",
            "I would like a hamburger, please.\n"
        },
        respostaCorreta = 2
    });

    exerciciosAlternativas.Add(new ExercicioAlternativas()
    {
        enunciado = "The waiter asks if you would like something to drink. Choose the best answer.",
        alternativas = new List<string>()
        {
            "I'd like a table, please.\r\n",
            "I'd like an orange juice, please.\r\n",
            "I'd like another menu, please.\r\n",
            "I'd like the restaurant, please.\r\n"
        },
        alternativaCorreta = 1
    });

    exerciciosCriarFrases.Add(new ExercicioBlocos()
    {
        enunciado = "Arrange the words to form the correct sentence in English: Você poderia trazer uma embalagem para levar o restante, por favor?",
        blocosPalavras = new List<string>()
        {
            "container",
            "Could",
            "the",
            "bring",
            "please",
            "you",
            "me",
            "rest",
            "for",
            "a",
            "bill",
            "my"
        },
        respostaCorreta = "Could you bring me a container for the rest, please?\n"
    });

    exerciciosSpeaking.Add(new ExercicioSpeaking()
    {
        enunciado = "You have finished eating. Ask the waiter for the bill.",
        opcoesFala = new List<string>()
        {
            "Could I have the menu, please?\n",
            "Could I have another hamburger, please?\n",
            "Could I have the bill, please?\n"
        },
        respostaCorreta = 2
    });

    exerciciosAlternativas.Add(new ExercicioAlternativas()
    {
        enunciado = "The waiter asks how you would like to pay. Choose the correct answer.",
        alternativas = new List<string>()
        {
            "I'd like to pay by menu, please.\r\n",
            "I'd like to pay by hamburger, please.\r\n",
            "I'd like to pay by table, please.\r\n",
            "I'd like to pay by card, please.\r\n"
        },
        alternativaCorreta = 3
    });

    exerciciosSpeaking.Add(new ExercicioSpeaking()
    {
        modoLivre = true,
        enunciado = "Thank the waiter politely."
    });

    exerciciosAssociacao.Add(new ExercicioAssociacao()
    {
        enunciado = "Match the Portuguese word with its English equivalent.",
        opcoesPort = new List<string>()
        {
            "garçom",
            "cardápio",
            "pedido",
            "bebida",
            "embalagem",
            "conta",
            "dinheiro"
        },
        opcoesIngles = new List<string>()
        {
            "bill",
            "waiter",
            "drink",
            "cash",
            "menu",
            "container",
            "order"
        },
        associacaoCorreta = new List<ParAssociacao>()
        {
            new ParAssociacao { palavraPortugues = "garçom", palavraIngles = "waiter" },
            new ParAssociacao { palavraPortugues = "cardápio", palavraIngles = "menu" },
            new ParAssociacao { palavraPortugues = "pedido", palavraIngles = "order" },
            new ParAssociacao { palavraPortugues = "bebida", palavraIngles = "drink" },
            new ParAssociacao { palavraPortugues = "embalagem", palavraIngles = "container" },
            new ParAssociacao { palavraPortugues = "conta", palavraIngles = "bill" },
            new ParAssociacao { palavraPortugues = "dinheiro", palavraIngles = "cash" }
        }
    });
}
else if (nivelAtual == "A2-B1")
{
    dialogoAtual = new List<string>()
    {
        cumprimento + " Welcome to our restaurant. Here is the menu.",
        "Our hamburger is very popular. It comes with cheese, lettuce, tomato, and fries.",
        "Is there anything else you would like to order?",
        "Your order should be ready in about twenty minutes.",
        "How was your meal? Was everything to your liking?",
        "Certainly. I can pack the remaining food for you.",
        "Here is your order. I hope you enjoy it later!",
        "Your bill is R$42. Would you prefer to pay by card or in cash?",
        "Here is your receipt. Thank you for visiting us!"
    };

    exerciciosSpeaking.Add(new ExercicioSpeaking()
    {
        enunciado = "You want to know what comes with the restaurant's hamburger. Ask the waiter.",
        opcoesFala = new List<string>()
        {
            "Could you tell me where the airport is?\n",
            "Could you tell me when the restaurant closes yesterday?\n",
            "Could you tell me what comes with the hamburger?\n"
        },
        respostaCorreta = 2
    });

    exerciciosCriarFrases.Add(new ExercicioBlocos()
    {
        enunciado = "Arrange the words to form the correct sentence in English: Eu gostaria de pedir um hambúrguer com queijo e batatas fritas, por favor.",
        blocosPalavras = new List<string>()
        {
            "fries",
            "would",
            "cheese",
            "please",
            "hamburger",
            "I",
            "with",
            "like",
            "and",
            "to",
            "order",
            "a",
            "salad",
            "some"
        },
        respostaCorreta = "I would like to order a hamburger with cheese and fries, please.\n"
    });

    exerciciosCriarFrases.Add(new ExercicioBlocos()
    {
        enunciado = "Arrange the words to form the correct sentence in English: Isso é tudo por enquanto, obrigado.",
        blocosPalavras = new List<string>()
        {
            "That's",
            "for",
            "thank",
            "all",
            "now",
            "you",
            "everything",
            "much",
            "order",
            "No",
            "please"
        },
        respostaCorreta = "That's all for now, thank you.\n"
    });

    exerciciosCompletarFrase.Add(new ExercicioCompletarFrase()
    {
        enunciado = "Complete the sentence with the correct words:",
        partesFrase = new List<string>()
        {
            "Could you ",
            " the rest of my meal, please?"
        },
        respostaCorreta = "pack",
        opcoes = new List<string>()
        {
            "order",
            "pay",
            "serve",
            "choose",
            "pack",
            "recommend"
        }
    });

    exerciciosWriting.Add(new ExercicioWriting()
    {
        enunciado = "You enjoyed your meal. Write a short message to compliment the waiter on the food and service."
    });

    exerciciosSpeaking.Add(new ExercicioSpeaking()
    {
        modoLivre = true,
        enunciado = "Ask the waiter for the bill and explain that you are ready to pay."
    });

    exerciciosAlternativas.Add(new ExercicioAlternativas()
    {
        enunciado = "The waiter asks whether you would prefer to pay by card or in cash. Choose the most appropriate answer.",
        alternativas = new List<string>()
        {
            "I'd prefer to order another table, if that's possible.\r\n",
            "I'd prefer to take the menu home, if that's possible.\r\n",
            "I'd prefer to change my meal yesterday, if that's possible.\r\n",
            "I'd prefer to pay by card, if that's possible.\r\n"
        },
        alternativaCorreta = 3
    });

    exerciciosAssociacao.Add(new ExercicioAssociacao()
    {
        enunciado = "Match the Portuguese word or expression with its English equivalent.",
        opcoesPort = new List<string>()
        {
            "ingredientes",
            "acompanhamento",
            "recomendar",
            "sobras",
            "embalar",
            "atendimento",
            "recibo",
            "dinheiro em espécie"
        },
        opcoesIngles = new List<string>()
        {
            "receipt",
            "leftovers",
            "service",
            "ingredients",
            "cash",
            "side dish",
            "pack",
            "recommend"
        },
        associacaoCorreta = new List<ParAssociacao>()
        {
            new ParAssociacao { palavraPortugues = "ingredientes", palavraIngles = "ingredients" },
            new ParAssociacao { palavraPortugues = "acompanhamento", palavraIngles = "side dish" },
            new ParAssociacao { palavraPortugues = "recomendar", palavraIngles = "recommend" },
            new ParAssociacao { palavraPortugues = "sobras", palavraIngles = "leftovers" },
            new ParAssociacao { palavraPortugues = "embalar", palavraIngles = "pack" },
            new ParAssociacao { palavraPortugues = "atendimento", palavraIngles = "service" },
            new ParAssociacao { palavraPortugues = "recibo", palavraIngles = "receipt" },
            new ParAssociacao { palavraPortugues = "dinheiro em espécie", palavraIngles = "cash" }
        }
    });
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
        MissionManager.Instance?.RegistrarEventoRestaurant(tipo, alvo);

    protected override async Task IniciarInteracao()
    {
#if UNITY_EDITOR
        if (CheckpointDinamicoEditor.Ativo is { Restaurant: true } piloto)
        {
            await ExecutarPilotoRestaurant(piloto, false);
            return;
        }
#endif
        int visita = SessaoCenario.Atual.Versao;
        LiberarOlharNaMesa(mostrarMira: false);
        nivelAtual = DadosJogador.nivelUsuario;
        try
        {
            InicializarConteudosPorNivel();
            catalogoExercicios = await ExerciseManager.Instance.LoadForNpcAsync(NpcKey, nivelAtual);
            if (!catalogoExercicios.Success)
                Debug.LogWarning("RestaurantWaiterNPC: usando exercícios locais. " + catalogoExercicios.Error);

            await CriarRoteiro(visita).Executar();
        }
        finally
        {
            aguardandoConversaComCliente = false;
            if (modalLegenda != null)
                modalLegenda.SetActive(false);
            if (textoPularDialogo != null)
                textoPularDialogo.gameObject.SetActive(false);
        }

        await FinalizarAtendimento(visita);
    }

#if UNITY_EDITOR
    private const string InicioClientePiloto = "restaurant.customer.start";
    private const string FimClientePiloto = "restaurant.customer.finished";
    private const string VoltaMesaPiloto = "restaurant.table.return";
    private const string ConsumoPiloto = "restaurant.meal.eat";
    private const string RevisaoPiloto = "restaurant.review";
    private TaskCompletionSource<bool> inicioClientePiloto;
    private TaskCompletionSource<bool> fimClientePiloto;

    internal static bool PassoLivreRestaurant(string cursor) => cursor is InicioClientePiloto or VoltaMesaPiloto;

    private static bool MarcoPiloto(JObject snapshot, string id) =>
        (bool?)snapshot?["missions"]?[id] == true;

    internal Task ConfirmarInicioClientePiloto()
    {
        if (!PodeReceberConversaDoCliente(SessaoCenario.Atual.Nivel) || inicioClientePiloto == null)
            return Task.CompletedTask;
        inicioClientePiloto.TrySetResult(true);
        return fimClientePiloto.Task;
    }

    internal async Task RetomarPilotoRestaurant()
    {
        if (CheckpointDinamicoEditor.Ativo is not { Restaurant: true } piloto) return;
        int visita = SessaoCenario.Atual.Versao;
        try { await ExecutarPilotoRestaurant(piloto, true); }
        catch (OperationCanceledException) { }
        catch (Exception erro) { CheckpointJogo.DiagnosticarFalha("Restaurant dynamic pilot", erro, this); }
        finally
        {
            if (SessaoCenario.Atual.Corresponde(visita) && mesaAtual != null)
            {
                mesaAtual.Encerrar();
                mesaAtual = null;
                if (CheckpointJogo.Instance == null)
                {
                    GameProgress.EstaEmDialogo = false;
                    LiberarControlePlayer();
                }
            }
        }
    }

    private ApresentadorDinamico ApresentadorRestaurant() => new(this, modalExercicio, modalLegenda,
        cumprimento, (texto, _) => PlayAudioETexto(texto), ApresentarExercicioRestaurante,
        TravarControlePlayer, LiberarControlePlayer, async () => { FocarFalaRetomada(); await VirarParaPlayer(); },
        () =>
        {
            if (modalLegenda != null) modalLegenda.SetActive(false);
            if (textoPularDialogo != null) textoPularDialogo.gameObject.SetActive(false);
        }, null);

    private static void EmitirEtapaPiloto(string id)
    {
        const string prefixo = "restaurant.event.";
        if (id.StartsWith(prefixo, StringComparison.Ordinal))
            Emitir("exercicio_encerrado", id.Substring(prefixo.Length).Replace('.', '/'));
        else if (id == "restaurant.table.stand")
            Emitir("marco_fluxo", "mesa_levantou");
        else if (id == FimClientePiloto)
            Emitir("conversa_encerrada", MissoesRestaurant.Cliente);
        else if (id == VoltaMesaPiloto)
            Emitir("marco_fluxo", "mesa_retornou");
    }

    private void RestaurarMesaPiloto(JObject snapshot, JArray passos)
    {
        var mesas = MesasCheckpoint();
        string chave = (string)snapshot["restaurant_table"];
        var mesa = mesas.SingleOrDefault(m => IdentificarMesa(m, mesas) == chave);
        if (mesa == null || !mesa.isActiveAndEnabled)
            throw new System.IO.InvalidDataException("A mesa do roteiro dinâmico está indisponível.");

        AtualizarVisita();
        ultimaVisita = VisitaAtual;
        mesaAtual = mesa;
        string cursor = (string)snapshot["cursor"];
        bool emPe = MarcoPiloto(snapshot, "restaurant.table.stand") && !MarcoPiloto(snapshot, VoltaMesaPiloto);
        mesa.RetomarPosicao(!emPe);
        cameraLivreNaMesa = !emPe;
        Emitir("marco_fluxo", "mesa_sentou");

        // Reproduz somente os marcos concluídos, sem executar ações físicas novamente.
        foreach (var passo in passos)
        {
            string id = (string)passo["step_id"];
            if (MarcoPiloto(snapshot, id))
                EmitirEtapaPiloto(id);
            if (id == ConsumoPiloto && (bool?)snapshot["restaurant_consumed"] == true)
                Emitir("marco_fluxo", MissoesRestaurant.RefeicaoConcluida);
        }

        var refeicao = InteracaoRestaurant.EstadoRefeicao.Oculta;
        if (MarcoPiloto(snapshot, "restaurant.takeaway.deliver"))
            refeicao = InteracaoRestaurant.EstadoRefeicao.Embalada;
        else if ((bool?)snapshot["restaurant_consumed"] == true)
            refeicao = InteracaoRestaurant.EstadoRefeicao.Restante;
        else if (MarcoPiloto(snapshot, "restaurant.meal.deliver") && cursor == ConsumoPiloto)
            refeicao = InteracaoRestaurant.EstadoRefeicao.Servida;
        mesa.ApresentarRefeicao(refeicao);

        bool noBalcao = !MarcoPiloto(snapshot, "restaurant.arrive")
            || (MarcoPiloto(snapshot, "restaurant.customer.counter") && !MarcoPiloto(snapshot, "restaurant.meal.deliver"))
            || (MarcoPiloto(snapshot, "restaurant.meal.counter") && !MarcoPiloto(snapshot, "restaurant.meal.deliver"))
            || (MarcoPiloto(snapshot, "restaurant.takeaway.counter") && !MarcoPiloto(snapshot, "restaurant.takeaway.deliver"))
            || (cursor == ConsumoPiloto && (bool?)snapshot["restaurant_at_counter"] == true
                && (bool?)snapshot["restaurant_consumed"] != true);
        RestaurarParada(noBalcao ? pontoBalcao : pontoMesa);
    }

    private async Task ExecutarPilotoRestaurant(CheckpointDinamicoEditor piloto, bool retomada)
    {
        int visita = SessaoCenario.Atual.Versao;
        using var vida = CancellationTokenSource.CreateLinkedTokenSource(piloto.Token, destroyCancellationToken);
        var token = vida.Token;
        nivelAtual = SessaoCenario.Atual.Nivel;
        void Validar()
        {
            token.ThrowIfCancellationRequested();
            ValidarVisita(visita);
        }
        if (piloto.Estado == null)
        {
            string mesa = IdentificarMesa(mesaAtual, MesasCheckpoint());
            if (mesa == null || !mesaAtual.Sentado)
                throw new InvalidOperationException("Sente-se em uma mesa válida para iniciar o roteiro.");
            await piloto.Registrar(new JObject { ["kind"] = "start", ["greeting"] = cumprimento, ["table"] = mesa },
                token, aguardarServidor: !piloto.TemManifesto);
        }

        var estado = piloto.Estado;
        var snapshot = (JObject)estado["snapshot"];
        string cursor = (string)snapshot["cursor"];
        if (cursor == null || piloto.RevisaoDeCenarioPronta(snapshot))
        {
            await piloto.ContinuarTrilha(token);
            return;
        }

        var passos = (JArray)piloto.Manifesto["steps"];
        if (retomada) RestaurarMesaPiloto(snapshot, passos);
        Validar();
        string Contextualizar(string texto) => texto.Replace("{{greeting}}", (string)snapshot["greeting"] ?? cumprimento);
        var roteiro = RoteiroDinamico.ValidarManifesto(piloto.Manifesto, (string)estado["script_digest"], Contextualizar);
        var garcom = ApresentadorRestaurant();
        var atores = new Dictionary<string, ApresentadorDinamico> { [MissoesRestaurant.Garcom] = garcom };
        if (nivelAtual is "A2-B1" or "B1")
        {
            var cliente = FindObjectsByType<RestaurantClient>(FindObjectsInactive.Include)
                .SingleOrDefault(npc => npc.VinculadoAoGarcom(this));
            if (cliente == null) throw new InvalidOperationException("Cliente do Restaurant indisponível.");
            atores[MissoesRestaurant.Cliente] = cliente.ApresentadorRestaurant();
        }

        var contexto = new Dictionary<string, string>();
        foreach (var passo in passos.TakeWhile(p => (string)p["step_id"] != cursor))
            if ((string)passo["kind"] == "line")
                contexto[(string)passo["npc"]] = Contextualizar((string)passo["text"]);
        foreach (var ator in atores)
            ator.Value.Npc.ultimaFraseDita = contexto.GetValueOrDefault(ator.Key) ?? "";

        GameProgress.EstaEmDialogo = true;
        TravarControlePlayer();
        if (retomada)
        {
            var selecao = FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include);
            if (PassoLivreRestaurant(cursor) && selecao != null && snapshot["pose"] is JObject pose)
                CheckpointJogo.AplicarPoseDaRetomada(selecao, pose, "Restaurant", false, null);
            else if (roteiro.NpcDaEtapa(cursor) == MissoesRestaurant.Cliente && cursor != InicioClientePiloto)
            {
                var cliente = atores[MissoesRestaurant.Cliente];
                selecao?.PosicionarJuntoAoNpcCheckpoint(cliente.Npc);
                await cliente.Enquadrar();
            }
        }
        Validar();

        var avaliacao = AvaliacaoRoteiroDinamico.RestaurarEmTeste(roteiro, estado);
        var revisao = RevisaoManager.Instance;
        if (revisao == null) throw new InvalidOperationException("Revisão do Restaurant indisponível.");
        void Barra() => ProgressoNivelManager.Instance?.AtualizarVisual(piloto.Aproveitamento(avaliacao));
        async Task Caminhar(Transform destino)
        {
            LiberarOlharNaMesa();
            await IrAte(destino, visita, token);
        }

        var acoes = new Dictionary<string, Func<Task>>
        {
            ["restaurant.arrive"] = () => Caminhar(pontoMesa),
            ["restaurant.customer.counter"] = () => Caminhar(pontoBalcao),
            ["restaurant.table.stand"] = LevantarParaCliente,
            [InicioClientePiloto] = async () =>
            {
                if (mesaAtual.Sentado)
                    throw new InvalidOperationException("Levante-se antes de conversar com o cliente.");
                inicioClientePiloto = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                fimClientePiloto = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                using var cancelar = token.Register(() => inicioClientePiloto?.TrySetCanceled());
                AbrirConversaComCliente();
                try { await inicioClientePiloto.Task; }
                finally { aguardandoConversaComCliente = false; }
                Validar();
                GameProgress.EstaEmDialogo = true;
                TravarControlePlayer();
                if (crosshair != null) crosshair.SetActive(false);
            },
            [FimClientePiloto] = () =>
            {
                EmitirEtapaPiloto(FimClientePiloto);
                atores[MissoesRestaurant.Cliente].Limpar();
                fimClientePiloto?.TrySetResult(true);
                return Task.CompletedTask;
            },
            [VoltaMesaPiloto] = RetornarParaMesa,
            ["restaurant.meal.counter"] = () => Caminhar(pontoBalcao),
            ["restaurant.meal.prepare"] = () => AguardarPreparo(true, visita, token),
            ["restaurant.meal.deliver"] = () => Caminhar(pontoMesa),
            ["restaurant.takeaway.counter"] = () => Caminhar(pontoBalcao),
            ["restaurant.takeaway.prepare"] = () => AguardarPreparo(false, visita, token),
            ["restaurant.takeaway.deliver"] = async () =>
            {
                await Caminhar(pontoMesa);
                mesaAtual.ApresentarRefeicao(InteracaoRestaurant.EstadoRefeicao.Embalada);
            },
            [ConsumoPiloto] = async () =>
            {
                var pendentes = new List<Task>();
                void Registrar(string kind) => pendentes.Add(piloto.Registrar(new JObject
                {
                    ["kind"] = kind, ["step_id"] = ConsumoPiloto
                }, token));
                var atual = (JObject)piloto.Estado["snapshot"];
                await Comer(InteracaoRestaurant.EstadoRefeicao.Restante, visita,
                    () =>
                    {
                        if ((bool?)atual["restaurant_at_counter"] != true)
                            Registrar("restaurant_meal_counter");
                    },
                    () =>
                    {
                        if ((bool?)atual["restaurant_consumed"] != true)
                            Registrar("restaurant_consumed");
                    });
                await Task.WhenAll(pendentes);
            },
            [RevisaoPiloto] = () =>
            {
                mesaAtual.ApresentarRefeicao(InteracaoRestaurant.EstadoRefeicao.Oculta);
                EnquadrarAtendimento();
                return revisao.ApresentarRevisaoDinamicaEmTeste(this, modalExercicio, modalLegenda,
                    avaliacao, Barra, token, piloto, id => atores[roteiro.NpcDaEtapa(id)]);
            }
        };
        foreach (var id in passos.Select(p => (string)p["step_id"]).Where(p => p.StartsWith("restaurant.event.", StringComparison.Ordinal)))
            acoes[id] = () => { EmitirEtapaPiloto(id); return Task.CompletedTask; };

        revisao.IniciarCenario("Restaurant");
        Barra();
        try
        {
            await roteiro.ExecutarTrecho(async (id, fala) =>
            {
                Validar();
                string npc = roteiro.NpcDaEtapa(id);
                contexto[npc] = fala;
                if (npc == MissoesRestaurant.Garcom)
                {
                    if (nivelAtual == "A2" && id == "restaurant.line.restaurant_waiter_npc.4")
                        LiberarOlharNaMesa(mostrarMira: false);
                    else
                        EnquadrarAtendimento();
                }
                await atores[npc].Falar(fala, false);
            }, async (id, tipo, modelo) =>
            {
                Validar();
                string npc = roteiro.NpcDaEtapa(id);
                if (npc == MissoesRestaurant.Garcom) EnquadrarAtendimento();
                bool registrado = false;
                await atores[npc].Exercicio(tipo, modelo, correto =>
                {
                    registrado = avaliacao.RegistrarResultadoApresentado(id, correto, false, contexto.GetValueOrDefault(npc));
                    if (registrado) Barra();
                }, token, painel => painel.ConfigurarCheckpointDinamico(piloto, id, "normal", token));
                if (!registrado) throw new InvalidOperationException("Exercício terminou sem resultado: " + id);
            }, acoes, token, cursor, async id =>
            {
                Validar();
                if (id == RevisaoPiloto)
                {
                    await piloto.ContinuarTrilha(token);
                    return;
                }
                if ((string)piloto.Estado?["snapshot"]?["cursor"] == id)
                    await piloto.Registrar(new JObject { ["kind"] = "advance", ["step_id"] = id }, token);
                if (id == "restaurant.table.stand" || id == FimClientePiloto)
                    await piloto.SalvarManual(token, reprocessarPendente: false);
            });
        }
        finally
        {
            aguardandoConversaComCliente = false;
            inicioClientePiloto?.TrySetCanceled();
            fimClientePiloto?.TrySetCanceled();
            inicioClientePiloto = fimClientePiloto = null;
            if (SessaoCenario.Atual.Corresponde(visita))
                foreach (var ator in atores.Values)
                    ator.Limpar();
        }
    }
#endif

    private async Task FinalizarAtendimento(int visita)
    {
        ValidarVisita(visita);
        mesaAtual?.ApresentarRefeicao(InteracaoRestaurant.EstadoRefeicao.Oculta);
        EnquadrarAtendimento();
        var revisao = RevisaoManager.Instance;
        if (revisao == null || !await revisao.ExecutarRevisaoEExibirModalFinal(this,
            modalOverride: modalExercicio, legendaOverride: modalLegenda))
        {
            ValidarVisita(visita);
            throw new InvalidOperationException("Restaurant: a revisão ou o resultado da visita não pôde ser concluído.");
        }
        if (crosshair != null) crosshair.SetActive(false);
    }

    private async Task LevantarParaCliente()
    {
        await AguardarSentado(InteracaoRestaurant.Etapa.Levantar);
        Emitir("marco_fluxo", "mesa_levantou");
    }

    private async Task ConversarComCliente()
    {
        await AguardarConversaComCliente();
        Emitir("conversa_encerrada", MissoesRestaurant.Cliente);
    }

    private async Task RetornarParaMesa()
    {
        LiberarControlePlayer();
        try
        {
            await mesaAtual.Aguardar(InteracaoRestaurant.Etapa.Retornar);
        }
        finally
        {
            TravarControlePlayer();
        }
        Emitir("marco_fluxo", "mesa_retornou");
    }

    private async Task AguardarSentado(InteracaoRestaurant.Etapa etapa)
    {
        LiberarOlharNaMesa();
        await mesaAtual.Aguardar(etapa);
    }

    private void LiberarOlharNaMesa(bool mostrarMira = true)
    {
        cameraLivreNaMesa = true;
        mesaAtual?.DefinirOlharSentado(true);
        if (crosshair != null) crosshair.SetActive(mostrarMira);
    }

    private void EnquadrarAtendimento()
    {
        if (mesaAtual == null || !mesaAtual.Sentado) return;
        if (crosshair != null) crosshair.SetActive(false);
        mesaAtual.DefinirOlharSentado(false);
        if (cameraLivreNaMesa)
            FocarNPCNoDesktop();
        cameraLivreNaMesa = false;
    }

    private bool RefeicaoConcluida()
    {
        string missao = MissoesRestaurant.ChaveRefeicao(SessaoCenario.Atual.Nivel);
        return missao != null && MissionManager.Instance?.MissaoConcluida(missao) == true;
    }

    private async Task Comer(InteracaoRestaurant.EstadoRefeicao estadoFinal, int visita,
        Action registrarBalcao, Action registrarProximaEtapa)
    {
        if (RefeicaoConcluida())
        {
            // Checkpoints antigos podem ter persistido a missão antes de avançar o cursor.
            mesaAtual.ApresentarRefeicao(estadoFinal);
            RestaurarParada(pontoMesa);
            registrarProximaEtapa();
            return;
        }

        var mesa = mesaAtual;
#if UNITY_EDITOR
        mesa.IniciarDiagnosticoRenderEat();
#endif
        mesa.DiagnosticarEtapaRefeicao("Comer: antes de exibir a refeicao");
        mesa.ApresentarRefeicao(InteracaoRestaurant.EstadoRefeicao.Servida);
        using var cancelamento = new System.Threading.CancellationTokenSource();
        bool consumoIniciado = false;

        async Task IrAoBalcao()
        {
            await IrAte(pontoBalcao, visita, cancelamento.Token);
            if (!consumoIniciado) registrarBalcao();
        }

        var ida = IrAoBalcao();
        async Task VoltarAMesa()
        {
            await ida;
            await IrAte(pontoMesa, visita, cancelamento.Token);
        }

        try
        {
            var confirmar = AguardarSentado(InteracaoRestaurant.Etapa.Comer);
            if (await Task.WhenAny(confirmar, ida) == ida)
                await ida;
            await confirmar;
            consumoIniciado = true;
            await Task.WhenAll(mesa.SimularRefeicao(estadoFinal, () =>
            {
                Emitir("marco_fluxo", MissoesRestaurant.RefeicaoConcluida);
                registrarProximaEtapa();
            }), VoltarAMesa());
        }
        finally
        {
            cancelamento.Cancel();
            try { await ida; }
            catch (OperationCanceledException) when (cancelamento.IsCancellationRequested) { }
        }
    }

    private InteracaoRestaurant[] MesasCheckpoint() =>
        FindObjectsByType<InteracaoRestaurant>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(mesa => mesa.PertenceAoGarcom(this)).ToArray();

    private static string IdentificarMesa(InteracaoRestaurant mesa, InteracaoRestaurant[] mesas)
    {
        if (mesa == null || !mesas.Contains(mesa))
            return null;
        string chave = mesa.ChaveCheckpoint;
        if (chave != null)
            return mesas.Count(m => m.ChaveCheckpoint == chave) == 1 ? "table.key." + chave : null;
        return mesas.Length == 1 ? "table.single" : null;
    }

    Task<Func<Task>> IRoteiroNpcCheckpoint.PrepararRetomada(Newtonsoft.Json.Linq.JObject visita,
        int versao, System.Threading.CancellationToken token) => PrepararRoteiroRestaurado(visita, versao, token);

    private async Task<Func<Task>> PrepararRoteiroRestaurado(Newtonsoft.Json.Linq.JObject visita,
        int versao, System.Threading.CancellationToken token)
    {
        ValidarVisita(versao);
        AtualizarVisita();
        nivelAtual = SessaoCenario.Atual.Nivel;
        cumprimento = RoteiroNpcCheckpoint.SaudacaoSalva(visita);
        InicializarConteudosPorNivel();
        string paradaSalva = (string)visita["safe_steps"]?.ElementAtOrDefault(5);
        var roteiro = CriarRoteiro(versao, retomando: true, paradaSalva: paradaSalva);
        var cursor = roteiro.Validar(visita);
        if (cursor.Situacao.Length < 3 || cursor.Situacao.Length > 4
            || (cursor.Situacao.Length == 4 && paradaSalva != GarcomNoBalcao && paradaSalva != GarcomNaMesa
                && paradaSalva != PedidoPronto && paradaSalva != EmbalagemPronta && paradaSalva != GarcomAguardandoConsumo)
            || (cursor.Situacao[2] != "table.seated" && cursor.Situacao[2] != "table.standing"))
            throw new System.IO.InvalidDataException("Estado da mesa inválido.");
        string etapa = (string)visita["safe_steps"][1];
        bool estavaEmPe = etapa == "action.table.customer" || etapa == "action.table.return";
        if (estavaEmPe != (cursor.Situacao[2] == "table.standing"))
            throw new System.IO.InvalidDataException("A posição da mesa diverge da etapa do atendimento.");
        var mesas = MesasCheckpoint();
        var mesa = mesas.SingleOrDefault(m => IdentificarMesa(m, mesas) == cursor.Situacao[1]);
        if (mesa == null || !mesa.isActiveAndEnabled)
            throw new System.IO.InvalidDataException("A mesa do checkpoint está indisponível ou tem chave duplicada.");

        catalogoExercicios = await ExerciseManager.Instance.LoadForNpcAsync(NpcKey, nivelAtual, token);
        token.ThrowIfCancellationRequested();
        ValidarVisita(versao);
        if (!catalogoExercicios.Success)
            throw new System.IO.InvalidDataException("Catálogo de Restaurant indisponível para retomar o atendimento.");

        return async () =>
        {
            ValidarVisita(versao);
            ultimaVisita = VisitaAtual;
            interacaoConcluida = true;
            mesaAtual = mesa;
            GameProgress.EstaEmDialogo = true;
            TravarControlePlayer();
            try
            {
                if (etapa == "action.table.meal" || (nivelAtual == "A2" && etapa == "line.restaurant_waiter_npc.5"))
                    mesa.DiagnosticarEtapaRefeicao($"checkpoint: etapa={etapa}, indice={cursor.Indice}, parada={paradaSalva}");
                mesa.RetomarPosicao(cursor.Situacao[2] == "table.seated");
                cameraLivreNaMesa = true;
                await roteiro.Executar(cursor.Indice);
                await FinalizarAtendimento(versao);
            }
            finally
            {
                if (SessaoCenario.Atual.Corresponde(versao))
                {
                    aguardandoConversaComCliente = false;
                    mesa.Encerrar();
                    mesaAtual = null;
                    GameProgress.EstaEmDialogo = false;
                    if (modalLegenda != null) modalLegenda.SetActive(false);
                    if (textoPularDialogo != null) textoPularDialogo.gameObject.SetActive(false);
                    if (SessaoCenario.Atual.EmJogo)
                        LiberarControlePlayer();
                }
            }
        };
    }

    internal string[] EstadoMesaDuranteCliente()
    {
        string chave = IdentificarMesa(mesaAtual, MesasCheckpoint());
        string saudacao = RoteiroNpcCheckpoint.ChaveSaudacao(cumprimento);
        return aguardandoConversaComCliente && chave != null && saudacao != null && !mesaAtual.Sentado
            ? new[] { saudacao, chave, "table.standing", "parent." + CriarRoteiro(SessaoCenario.Atual.Versao).Identidade }
            : null;
    }

    internal async Task<(Action Posicionar, Func<Task> Continuar)> PrepararRetomadaDoCliente(
        Newtonsoft.Json.Linq.JObject visita, string[] estado, int versao, System.Threading.CancellationToken token)
    {
        if (estado.Length != 4 || estado[2] != "table.standing")
            throw new System.IO.InvalidDataException("Estado da mesa durante a conversa com o cliente inválido.");
        AtualizarVisita();
        nivelAtual = SessaoCenario.Atual.Nivel;
        var pai = (Newtonsoft.Json.Linq.JObject)visita.DeepClone();
        pai.Remove("line_key");
        pai.Remove("next_exercise");
        pai["safe_steps"] = new Newtonsoft.Json.Linq.JArray("script", "step", estado[0]);
        cumprimento = RoteiroNpcCheckpoint.SaudacaoSalva(pai);
        InicializarConteudosPorNivel();
        var roteiro = CriarRoteiro(versao);
        if (estado[3] != "parent." + roteiro.Identidade)
            throw new System.IO.InvalidDataException("O roteiro do garçom mudou desde a conversa com o cliente.");
        pai["safe_steps"] = roteiro.CursorDaAcao("table.return", estado.Take(3).ToArray());
        var mesas = MesasCheckpoint();
        var mesa = mesas.SingleOrDefault(m => IdentificarMesa(m, mesas) == estado[1]);
        var retorno = await PrepararRoteiroRestaurado(pai, versao, token);
        return (() =>
        {
            ValidarVisita(versao);
            mesa.RetomarPosicao(false);
            RestaurarParada(pontoBalcao);
        }, async () =>
        {
            ValidarVisita(versao);
            Emitir("conversa_encerrada", MissoesRestaurant.Cliente);
            await ExecutarRoteiroRetomado(versao, retorno);
        });
    }

    internal RoteiroNpcCheckpoint DescreverRoteiro(string nivel)
    {
        var conteudo = new ConteudoRoteiro();
        InicializarConteudosPorNivel(conteudo, nivel);
        return CriarRoteiro(0, conteudo, nivel);
    }

    private RoteiroNpcCheckpoint CriarRoteiro(int visita, ConteudoRoteiro descricao = null,
        string nivelDescricao = null, bool retomando = false, string paradaSalva = null)
    {
        string nivelAtual = nivelDescricao ?? this.nivelAtual;
        var dialogoAtual = descricao?.Falas ?? this.dialogoAtual;
        var exerciciosCompletarFrase = descricao?.exerciciosCompletarFrase ?? this.exerciciosCompletarFrase;
        var exerciciosCriarFrases = descricao?.exerciciosCriarFrases ?? this.exerciciosCriarFrases;
        var exerciciosSpeaking = descricao?.exerciciosSpeaking ?? this.exerciciosSpeaking;
        var exerciciosAlternativas = descricao?.exerciciosAlternativas ?? this.exerciciosAlternativas;
        var exerciciosWriting = descricao?.exerciciosWriting ?? this.exerciciosWriting;
        var exerciciosAssociacao = descricao?.exerciciosAssociacao ?? this.exerciciosAssociacao;

        var mesas = MesasCheckpoint();
        string marcoParada = null;
        var roteiro = new RoteiroNpcCheckpoint(this, visita, () =>
        {
            string mesa = IdentificarMesa(mesaAtual, mesas);
            string saudacao = RoteiroNpcCheckpoint.ChaveSaudacao(cumprimento);
            if (mesa == null || saudacao == null) return null;
            var posicao = mesaAtual.Sentado ? "table.seated" : "table.standing";
            return marcoParada == null ? new[] { saudacao, mesa, posicao }
                : new[] { saudacao, mesa, posicao, marcoParada };
        });
        void Fala(int indice, string textoIdentidade = null) =>
            roteiro.Fala(dialogoAtual[indice], async () =>
            {
                await PlayAudioETexto(indice);
                if (nivelAtual == "A2-B1" && indice == 3)
                {
                    ValidarVisita(visita);
                    Emitir("exercicio_encerrado", $"{NpcKey}/meal_order/1");
                }
            }, textoIdentidade: textoIdentidade);
        void Exercicio(string ponto, int ordem, ExercicioBase fallback) =>
            roteiro.Exercicio(ponto, ordem, () => AbrirExercicioDoPonto(ponto, ordem, fallback), modelo: fallback);
        int saidaCliente = -1, retornoCliente = -1;
        void Cliente()
        {
            saidaCliente = roteiro.QuantidadeEtapas;
            roteiro.Acao("table.stand", LevantarParaCliente);
            roteiro.Acao("table.customer", ConversarComCliente);
            retornoCliente = roteiro.QuantidadeEtapas;
            roteiro.Acao("table.return", RetornarParaMesa);
        }
        int entrega = -1, embalagem = -1, viagemEntrega = -1, viagemEmbalagem = -1;
        void Refeicao()
        {
            entrega = roteiro.QuantidadeEtapas;
            if (viagemEntrega < 0) viagemEntrega = entrega;
            roteiro.Acao("table.meal", () => Comer(embalagem > entrega
                ? InteracaoRestaurant.EstadoRefeicao.Restante : InteracaoRestaurant.EstadoRefeicao.Oculta,
                visita,
                () =>
                {
                    marcoParada = GarcomAguardandoConsumo;
                    roteiro.AtualizarCursor();
                },
                () =>
                {
                    marcoParada = null;
                    roteiro.RegistrarProximaEtapa();
                }));
        }
        void Embalagem(int indice)
        {
            if (nivelAtual != "A2") viagemEmbalagem = roteiro.QuantidadeEtapas;
            Fala(indice);
            embalagem = roteiro.QuantidadeEtapas;
            if (nivelAtual == "A2") viagemEmbalagem = embalagem;
        }

        switch (nivelAtual)
        {
            case "A1":
                Fala(0);
                Fala(1);
                Fala(2);
                Exercicio("meal_order", 1, exerciciosSpeaking[0]);
                Fala(3);
                Exercicio("drink_order", 1, exerciciosAlternativas[0]);
                Fala(4);
                Refeicao();
                Fala(5);
                Exercicio("takeaway", 1, exerciciosCriarFrases[0]);
                Fala(6);
                Embalagem(7);
                Exercicio("bill_request", 1, exerciciosSpeaking[1]);
                Fala(8);
                Exercicio("payment", 1, exerciciosAlternativas[1]);
                Exercicio("farewell", 1, exerciciosSpeaking[2]);
                Exercicio("restaurant_vocabulary", 1, exerciciosAssociacao[0]);
                break;
            case "A2":
                Fala(0);
                Fala(1);
                Fala(2);
                Exercicio("meal_order", 1, exerciciosCriarFrases[0]);
                Fala(3);
                Exercicio("preparation_time", 1, exerciciosAlternativas[0]);
                viagemEntrega = roteiro.QuantidadeEtapas;
                Fala(4);
                Refeicao();
                Fala(5);
                Exercicio("takeaway", 1, exerciciosCompletarFrase[0]);
                Embalagem(6);
                Exercicio("bill_request", 1, exerciciosCompletarFrase[1]);
                // Keep the legacy checkpoint cursor for the corrected line.
                Fala(7, textoIdentidade: "Sure. Your bill is $43. WWould you like to pay by card or cash?");
                Exercicio("payment", 1, exerciciosAlternativas[1]);
                Fala(8);
                Exercicio("restaurant_vocabulary", 1, exerciciosAssociacao[0]);
                break;
            case "B1":
                Fala(0);
                Exercicio("menu_details", 1, exerciciosSpeaking[0]);
                Fala(1);
                Exercicio("menu_details", 2, exerciciosSpeaking[1]);
                Fala(2);
                Exercicio("meal_order", 1, exerciciosCriarFrases[0]);
                Fala(3);
                Exercicio("order_closing", 1, exerciciosCriarFrases[1]);
                Fala(4);
                Exercicio("preparation_time", 1, exerciciosCompletarFrase[0]);
                Cliente();
                Refeicao();
                Fala(5);
                Exercicio("meal_feedback", 1, exerciciosWriting[0]);
                Exercicio("takeaway", 1, exerciciosSpeaking[2]);
                Fala(6);
                Embalagem(7);
                Exercicio("bill_request", 1, exerciciosSpeaking[3]);
                Fala(8);
                Exercicio("payment", 1, exerciciosSpeaking[4]);
                Fala(9);
                Exercicio("farewell", 1, exerciciosAlternativas[0]);
                Exercicio("restaurant_vocabulary", 1, exerciciosAssociacao[0]);
                break;
            case "A1-A2":
                Fala(0);
                Fala(1);
                Fala(2);
                Exercicio("meal_order", 1, exerciciosSpeaking[0]);
                Fala(3);
                Exercicio("drink_order", 1, exerciciosAlternativas[0]);
                Fala(4);
                Refeicao();
                Fala(5);
                Exercicio("takeaway", 1, exerciciosCriarFrases[0]);
                Fala(6);
                Embalagem(7);
                Exercicio("bill_request", 1, exerciciosSpeaking[1]);
                Fala(8);
                Exercicio("payment", 1, exerciciosAlternativas[1]);
                Fala(9);
                Exercicio("farewell", 1, exerciciosSpeaking[2]);
                Exercicio("restaurant_vocabulary", 1, exerciciosAssociacao[0]);
                break;
            case "A2-B1":
                Fala(0);
                Exercicio("menu_details", 1, exerciciosSpeaking[0]);
                Fala(1);
                Exercicio("meal_order", 1, exerciciosCriarFrases[0]);
                Fala(2);
                Exercicio("order_closing", 1, exerciciosCriarFrases[1]);
                Fala(3);
                Cliente();
                Refeicao();
                Fala(4);
                Exercicio("takeaway", 1, exerciciosCompletarFrase[0]);
                Fala(5);
                Embalagem(6);
                Exercicio("meal_feedback", 1, exerciciosWriting[0]);
                Exercicio("bill_request", 1, exerciciosSpeaking[1]);
                Fala(7);
                Exercicio("payment", 1, exerciciosAlternativas[0]);
                Fala(8);
                Exercicio("restaurant_vocabulary", 1, exerciciosAssociacao[0]);
                break;
        }
        roteiro.PrepararEtapa = indice =>
        {
            marcoParada = retomando ? paradaSalva : null;
            if (mesaAtual == null) return;
            var estado = InteracaoRestaurant.EstadoRefeicao.Oculta;
            if (viagemEmbalagem >= 0 && indice > entrega && indice < roteiro.QuantidadeEtapas)
                estado = indice < viagemEmbalagem || (indice == viagemEmbalagem && marcoParada != GarcomNaMesa)
                    ? InteracaoRestaurant.EstadoRefeicao.Restante
                    : InteracaoRestaurant.EstadoRefeicao.Embalada;
            mesaAtual.ApresentarRefeicao(estado);
        };
        roteiro.AntesDaEtapa = async indice =>
        {
            if (indice == roteiro.QuantidadeEtapas) return;

            bool duranteCliente = saidaCliente >= 0 && indice > saidaCliente && indice <= retornoCliente;
            bool preparandoPedido = indice == viagemEntrega;
            if (preparandoPedido || indice == entrega)
                mesaAtual?.DiagnosticarEtapaRefeicao(
                    $"AntesDaEtapa indice={indice}, viagemEntrega={viagemEntrega}, Eat={entrega}, retomando={retomando}, parada={marcoParada}");
            bool depoisDoCliente = retornoCliente >= 0 && preparandoPedido;
            bool preparandoEmbalagem = indice == viagemEmbalagem;
            bool vaiAoBalcao = preparandoPedido || preparandoEmbalagem;
            bool vaiAMesa = indice == 0 || vaiAoBalcao;
            string marcoPronto = preparandoPedido ? PedidoPronto : EmbalagemPronta;
            if (retomando)
            {
                if (!vaiAMesa && indice != entrega) marcoParada = null;
                bool noBalcao = marcoParada == GarcomNoBalcao || marcoParada == PedidoPronto || marcoParada == EmbalagemPronta
                    || marcoParada == GarcomAguardandoConsumo || (marcoParada != GarcomNaMesa
                    && (indice == 0 || duranteCliente || depoisDoCliente));
                RestaurarParada(noBalcao ? pontoBalcao : pontoMesa);
                retomando = false;
            }

            if (indice == saidaCliente)
            {
                LiberarOlharNaMesa();
                await IrAte(pontoBalcao, visita);
            }
            else if (!duranteCliente)
            {
                if (vaiAMesa && marcoParada != GarcomNaMesa && marcoParada != GarcomAguardandoConsumo)
                {
                    LiberarOlharNaMesa(mostrarMira: false);
                    if (vaiAoBalcao && marcoParada != GarcomNoBalcao && marcoParada != marcoPronto)
                    {
                        await IrAte(pontoBalcao, visita);
                        marcoParada = GarcomNoBalcao;
                        roteiro.AtualizarCursor();
                    }
                    if (vaiAoBalcao && marcoParada != marcoPronto)
                    {
                        await AguardarPreparo(preparandoPedido, visita);
                        marcoParada = marcoPronto;
                        roteiro.AtualizarCursor();
                    }
                    await IrAte(pontoMesa, visita);
                    marcoParada = GarcomNaMesa;
                    roteiro.AtualizarCursor();
                }
                else if (pontoMesa != null)
                    OrientarNaParada(pontoMesa);

                if (indice == entrega) LiberarOlharNaMesa();
                // A2 announces delivery after the trip. Keep the seated view free;
                // Comer reveals the meal and enables its interaction together.
                else if (preparandoPedido)
                {
                    mesaAtual?.DiagnosticarEtapaRefeicao("fala de entrega: ramo sem reenquadramento");
                    LiberarOlharNaMesa(mostrarMira: false);
                }
                else EnquadrarAtendimento();
            }
            if (indice == viagemEmbalagem && mesaAtual != null)
                mesaAtual.ApresentarRefeicao(InteracaoRestaurant.EstadoRefeicao.Embalada);
        };
        return roteiro;
    }

    private async Task AguardarPreparo(bool pedido, int visita, System.Threading.CancellationToken token = default)
    {
        float fim = Time.time + (pedido ? DuracaoPreparoPedido : DuracaoPreparoEmbalagem);
        while (Time.time < fim)
        {
            await Awaitable.NextFrameAsync();
            ValidarVisita(visita);
            token.ThrowIfCancellationRequested();
        }
    }

    private async Task AbrirExercicioDoPonto(string pointKey, int ordem, ExercicioBase fallback)
    {
        int visita = SessaoCenario.Atual.Versao;
        if (pointKey == "restaurant_vocabulary")
            CheckpointJogo.Instance?.CapturarAssociacaoFinal(this, pointKey, ordem);
        CheckpointJogo.IdentificarFallback(fallback, pointKey, ordem, nivelAtual);
        TipoExercicio tipo = ObterTipoExercicio(fallback);
        bool? speakingLivre = (fallback as ExercicioSpeaking)?.modoLivre;
        ExerciseCatalogItem item = catalogoExercicios?.Find(pointKey, nivelAtual, ordem, tipo, speakingLivre);
        if (item != null)
            await AbrirExercicio(item.Tipo, item.Exercise);
        else
        {
            Debug.LogWarning($"RestaurantWaiterNPC: usando exercício local em {nivelAtual}/{pointKey}/{ordem}.");
            await AbrirExercicio(tipo, fallback);
        }

        ValidarVisita(visita);
        // No A2-B1 a missão de conversar com o cliente só é liberada após a fala de preparo.
        if (nivelAtual != "A2-B1" || pointKey != "meal_order" || ordem != 1)
            Emitir("exercicio_encerrado", $"{NpcKey}/{pointKey}/{ordem}");
    }

    public Task AbrirExercicio(TipoExercicio tipo, ExercicioBase ex) => ApresentarExercicioRestaurante(tipo, ex);

    private async Task ApresentarExercicioRestaurante(TipoExercicio tipo, ExercicioBase ex,
        System.Action<bool?> resultado = null, System.Threading.CancellationToken token = default,
        System.Action<ModalExercicio> configurar = null)
    {
        int visita = SessaoCenario.Atual.Versao;
        ModalLegenda legenda = modalLegenda != null ? modalLegenda.GetComponent<ModalLegenda>() : null;
        if (modalLegenda != null)
            modalLegenda.SetActive(false);
        if (modalExercicio == null)
            throw new InvalidOperationException("Restaurant: o modal de exercícios do garçom não está vinculado.");

        bool enquadrado = tipo != TipoExercicio.Associacao && movimentoPlayer != null && playerCamera != null;
        if (enquadrado)
            await EntrarModoExercicio(tipo);
        try
        {
            ValidarVisita(visita);
            DefinirCursorDesktop(true);
            modalExercicio.Abrir(tipo, ex, this, resultadoEmTeste: resultado);
            configurar?.Invoke(modalExercicio);
            legenda?.AjustarPosicaoPeloEstadoDoJogo();
            while (!modalExercicio.exercicioFinalizado)
            {
                token.ThrowIfCancellationRequested();
                if (resultado != null && (modalExercicio.panel == null || !modalExercicio.panel.activeInHierarchy))
                    throw new System.OperationCanceledException();
                await Awaitable.NextFrameAsync();
                ValidarVisita(visita);
            }
        }
        finally
        {
            if (this != null && SessaoCenario.Atual.Permite(Cenario, visita))
            {
                if (modalLegenda != null) modalLegenda.SetActive(false);
                if (enquadrado) await SairModoExercicio(tipo);
                DefinirCursorDesktop(false);
                legenda?.AjustarPosicaoPeloEstadoDoJogo();
            }
        }
    }

    public bool PodeReceberConversaDoCliente(string nivel)
    {
        return aguardandoConversaComCliente && !conversaClienteConcluida
            && nivel == nivelAtual && (nivel == "A2-B1" || nivel == "B1");
    }

    private void AbrirConversaComCliente()
    {
        conversaClienteConcluida = false;
        aguardandoConversaComCliente = true;
        GameProgress.EstaEmDialogo = false;
        LiberarControlePlayer();
    }

    private async Task AguardarConversaComCliente()
    {
        AbrirConversaComCliente();
        while (!conversaClienteConcluida)
        {
            await Task.Yield();
            if (this == null || !isActiveAndEnabled || VisitaAtual != ultimaVisita)
                throw new OperationCanceledException();
        }

        aguardandoConversaComCliente = false;
        GameProgress.EstaEmDialogo = true;
        TravarControlePlayer();
    }

    public void FinalizarConversaComCliente()
    {
        if (PertenceAoCenarioAtivo && VisitaAtual == ultimaVisita && aguardandoConversaComCliente)
            conversaClienteConcluida = true;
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
