// using System.Collections.Generic;
// using System.Threading.Tasks;
// using UnityEngine;
// using UnityEngine.Networking;
// using System.IO;
// using TMPro;
// using System;

// public class ClothingSellerNPC : InteracaoNPC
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

//     public FirstPlayerController playerController;

//     [System.NonSerialized] public List<ExercicioBase> exerciciosCompletarFrase;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosCriarFrases;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosSpeaking;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosAlternativas;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosWriting;
//     [System.NonSerialized] public List<ExercicioBase> exerciciosAssociacao;

//     public string idNpcParaVoz = "clothingSeller";

//     protected override void Start()
//     {
//         base.Start();
//         nivelAtual = DadosJogador.nivelUsuario;
//         nomeExibicaoLegenda = "Clothing Seller";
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
//         if (nivelAtual == "A1")
//         {
//             dialogoAtual = new List<string>()
//             {
//                 "Hello! Welcome to our clothing store. Can I help you?",
//                 "What size do you need?",
//                 "What color would you like?",
//                 "Sure! Here is a blue T-shirt in size small.",
//                 "Would you like to try it on?",
//                 "How does it fit?",
//                 "I'll bring you a larger one.",
//                 "Here is a larger one. Would you like to buy it?",
//                 "Of course! Would you like a bag?",
//                 "Thank you. Have a nice day!"
//             };

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "You are in a clothing store. Tell the salesperson what you are looking for.",
//                     opcoesFala = new List<string>() {
//                         "I'm looking for a T-shirt\r\n",
//                         "I need to book a hotel room\r\n",
//                         "Where is the airport?\r\n"
//                     },
//                     respostaCorreta = 0
//                 }
//             );

//             exerciciosAlternativas.Add(
//                 new ExercicioAlternativas()
//                 {
//                     enunciado = "Say your size to the salesperson:",
//                     alternativas = new List<string>() { 
//                         "At five o'clock\r\n", 
//                         "It's blue yesterday\r\n", 
//                         "Small, please\r\n", 
//                         "On the second floor\r\n" },
//                     alternativaCorreta = 2
//                 }
//             );

//             exerciciosWriting.Add(
//                 new ExercicioWriting()
//                 {
//                     enunciado = "Tell the salesperson what color T-shirt you want with a sentence."
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "Choose the correct answer to the salesperson's question.",
//                     opcoesFala = new List<string>() {
//                         "I would like the bill\r\n",
//                         "Yes, please\r\n",
//                         "I am a T-shirt\r\n"
//                     },
//                     respostaCorreta = 1
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "Choose the correct answer to the salesperson's question about the T-shirt.",
//                     opcoesFala = new List<string>() {
//                         "It's too small\r\n",
//                         "It's on the table\r\n",
//                         "I have a blue yesterday\r\n"
//                     },
//                     respostaCorreta = 0
//                 }
//             );

//             exerciciosCriarFrases.Add(
//                 new ExercicioBlocos()
//                 {
//                     enunciado= "Arrange the words to form the correct sentence in english: Eu gostaria de comprar esta camiseta, por favor.",
//                     blocosPalavras = new List<string>
//                     {
//                         "please.",
//                         "buy",
//                         "that",
//                         "would",
//                         "T-shirt",
//                         "sell",
//                         "I",
//                         "shirt",
//                         "to",
//                         "could",
//                         "this",
//                         "like",
//                         "want",
//                         "the",
//                         "you"
//                     },
//                     respostaCorreta = "I would like to buy this T-shirt, please.\n"
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "Choose the correct answer to the question.",
//                     opcoesFala = new List<string>() {
//                         "I would like a car\r\n",
//                         "The shirt it's looks good\r\n",
//                         "Yes, please. Thank you\r\n"
//                     },
//                     respostaCorreta = 2
//                 }
//             );

//             exerciciosAssociacao.Add(new ExercicioAssociacao
//             {
//                 enunciado = "Match the Portuguese word with the English word.",

//                 opcoesPort = new List<string>
//                 {
//                     "camiseta",
//                     "calça",
//                     "vestido",
//                     "sapato",
//                     "camisa",
//                     "saia",
//                     "azul",
//                     "tamanho"
//                 },

//                 opcoesIngles = new List<string>
//                 {
//                     "shoes",
//                     "shirt",
//                     "blue",
//                     "skirt",
//                     "T-shirt",
//                     "size",
//                     "dress",
//                     "pants"
//                 },

//                 associacaoCorreta = new List<ParAssociacao>
//                 {
//                     new ParAssociacao { palavraPortugues = "camiseta", palavraIngles = "T-shirt" },
//                     new ParAssociacao { palavraPortugues = "calça", palavraIngles = "pants" },
//                     new ParAssociacao { palavraPortugues = "vestido", palavraIngles = "dress" },
//                     new ParAssociacao { palavraPortugues = "sapato", palavraIngles = "shoes" },
//                     new ParAssociacao { palavraPortugues = "camisa", palavraIngles = "shirt" },
//                     new ParAssociacao { palavraPortugues = "saia", palavraIngles = "skirt" },
//                     new ParAssociacao { palavraPortugues = "azul", palavraIngles = "blue" },
//                     new ParAssociacao { palavraPortugues = "tamanho", palavraIngles = "size" }
//                 }
//             });
//         }
//         else if (nivelAtual == "A2")
//         {
//             dialogoAtual = new List<string>()
//             {
//                 cumprimento+" Welcome to our store. Are you looking for something specific?",
//                 "Sure! What kind of style do you prefer?",
//                 "How about this shirt? It's one of our most popular models",
//                 "Yes! We have it in black and white. What size do you usually wear?",
//                 "Great! Let me check. We have a medium in black. It's thirty-five dollars.",
//                 "Of course! You can try it on.",
//                 "How does it fit?",
//                 "Of course! I have a large one.",
//                 "Would you like to buy it?",
//                 "Great! That will be thirty-five dollars. How would you like to pay?",
//                 "Perfect! Thank you for shopping with us. Have a great day!"
//             };

//             exerciciosCriarFrases.Add(
//                 new ExercicioBlocos()
//                 {
//                     enunciado= "Arrange the words to form the correct sentence in english: Estou procurando uma camisa para um jantar de família.",
//                     blocosPalavras = new List<string>
//                     {
//                         "dinner",
//                         "a",
//                         "family",
//                         "I'm",
//                         "dress",
//                         "for",
//                         "shirt",
//                         "buying",
//                         "the",
//                         "at",
//                         "is",
//                         "my",
//                         "for",
//                         "looking"
//                     },
//                     respostaCorreta = "I'm looking for a shirt for a family dinner\n"
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "Say what kind of style you want for your dinner:",
//                     opcoesFala = new List<string>() {
//                         "I would like to check in at the restaurant\r\n",
//                         "I usually eat dinner at seven\r\n",
//                         "Something casual but elegant\r\n"
//                     },
//                     respostaCorreta = 2
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "You would like to see another color. Ask the salesperson if it is available in a different color",
//                     opcoesFala = new List<string>() {
//                         "How much does the dress cost?\r\n",
//                         "Do you have this in another color?\r\n",
//                         "Where can I find the park?\r\n"
//                     },
//                     respostaCorreta = 1
//                 }
//             );

//             exerciciosAlternativas.Add(
//                 new ExercicioAlternativas()
//                 {
//                     enunciado = "Which answer tells the salesperson your clothing size?",
//                     alternativas = new List<string>() { 
//                         "I have a reservation for two\r\n", 
//                         "I would like to pay tomorrow\r\n", 
//                         "I usually go to work by bus\r\n", 
//                         "I usually wear a medium\r\n" },
//                     alternativaCorreta = 3
//                 }
//             );

//             exerciciosAlternativas.Add(
//                 new ExercicioAlternativas()
//                 {
//                     enunciado = "How much does the shirt cost?",
//                     alternativas = new List<string>() { 
//                         "$35\r\n", 
//                         "$15\r\n", 
//                         "$25\r\n", 
//                         "$50\r\n" },
//                     alternativaCorreta = 0
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "You found a black shirt you like. Ask the salesperson if you can try it on."
//                 }
//             );

//             exerciciosWriting.Add(
//                 new ExercicioWriting()
//                 {
//                     enunciado = "The shirt feels a little tight. Ask the salesperson for a bigger size with a sentece."
//                 }
//             );

//             exerciciosCompletarFrase.Add(
//                 new ExercicioCompletarFrase()
//                 {
//                     enunciado = "Complete the sentence with the correct word:",
//                     fraseAntes = "This size is ",
//                     fraseDepois = " comfortable than the medium one.",
//                     respostaCorreta = "more",
//                     opcoes = new List<string>
//                     {
//                         "better",
//                         "very",
//                         "more",
//                         "less",
//                         "too",
//                         "much",
//                         "most",
//                         "enough",
//                         "quite",
//                         "really",
//                         "as"
//                     }
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "You have decided to buy the shirt. Tell the salesperson you would like to purchase it.",
//                     opcoesFala = new List<string>() {
//                         "I would like to try the restaurant\r\n",
//                         "Yes, I'll take it, please\r\n",
//                         "I have a class at eight\r\n"
//                     },
//                     respostaCorreta = 1
//                 }
//             );

//             exerciciosAlternativas.Add(
//                 new ExercicioAlternativas()
//                 {
//                     enunciado = "How can you tell the salesperson that you want to pay by card?",
//                     alternativas = new List<string>() { 
//                         "I'd like to wear a card, please\r\n", 
//                         "I'd like to pay by card, please\r\n", 
//                         "I'd like to pay by shirt, please\r\n",
//                         "I'd like to buy a different color, please\r\n" },
//                     alternativaCorreta = 1
//                 }
//             );

//             exerciciosAssociacao.Add(new ExercicioAssociacao
//             {
//                 enunciado = "Match the Portuguese word with the English word.",

//                 opcoesPort = new List<string>
//                 {
//                     "experimentar",
//                     "vendedor",
//                     "tamanho médio",
//                     "caro",
//                     "barato",
//                     "outra cor",
//                     "ajustar",
//                     "vestir bem"
//                 },

//                 opcoesIngles = new List<string>
//                 {
//                     "affordable",
//                     "try on",
//                     "fit well",
//                     "salesperson",
//                     "another color",
//                     "medium size",
//                     "adjust",
//                     "expensive"
//                 },

//                 associacaoCorreta = new List<ParAssociacao>
//                 {
//                     new ParAssociacao { palavraPortugues = "experimentar", palavraIngles = "try on" },
//                     new ParAssociacao { palavraPortugues = "vendedor", palavraIngles = "salesperson" },
//                     new ParAssociacao { palavraPortugues = "tamanho médio", palavraIngles = "medium size" },
//                     new ParAssociacao { palavraPortugues = "caro", palavraIngles = "expensive" },
//                     new ParAssociacao { palavraPortugues = "barato", palavraIngles = "affordable" },
//                     new ParAssociacao { palavraPortugues = "outra cor", palavraIngles = "another color" },
//                     new ParAssociacao { palavraPortugues = "ajustar", palavraIngles = "adjust" },
//                     new ParAssociacao { palavraPortugues = "vestir bem", palavraIngles = "fit well" }
//                 }
//             });

//         }
//         else if (nivelAtual == "B1")
//         {
//             dialogoAtual = new List<string>()
//             {
//                 cumprimento+" Welcome to our store. How can I assist you today?",
//                 "Certainly! Do you have any particular preferences regarding style or color?",
//                 "I think this blazer could be a good option. It has a smart-casual design and can be combined with different types of trousers.",
//                 "Yes, we have it in navy. It's made from a cotton blend, and we recommend dry cleaning to keep the fabric in good condition.",
//                 "Would you like to see some trousers that would match the blazer?",
//                 "Certainly! We have these navy trousers for seventy-five dollars. They match the blazer quite well.",
//                 "Would you like to try both pieces on before making a decision?",
//                 "How do they fit? Are you comfortable with them?",
//                 "Of course! I'll get a larger size for you. Just a moment, please.",
//                 "How about this one? Does it feel more comfortable?",
//                 "Great! Would you like to purchase the blazer and the trousers?",
//                 "Excellent choice! The total is one hundred and sixty-four dollars. Would you like to pay by card or cash?",
//                 "Perfect! Your purchase is complete. Thank you for shopping with us. I hope you enjoy your new outfit!"
//             };

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "You are attending a work event next week and need an appropriate outfit. Explain to the salesperson what kind of clothing you are looking for."
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "Tell the salesperson what colors and style you prefer for your outfit.",
//                     opcoesFala = new List<string>() {
//                         "I would like to reserve a table for two\r\n",
//                         "I'd prefer something in neutral colors, preferably navy or black\r\n",
//                         "I'd prefer something in neutral colors, preferably navy or black, because it match the event\r\n"
//                     },
//                     respostaCorreta = 1
//                 }
//             );

//             exerciciosAlternativas.Add(
//                 new ExercicioAlternativas()
//                 {
//                     enunciado = "Why does the salesperson recommend the blazer?",
//                     alternativas = new List<string>() { 
//                         "Because it has a smart-casual design and can be combined with different trousers\r\n", 
//                         "Because it is the cheapest item in the store\r\n", 
//                         "Because it is only available in sports sizes\r\n", 
//                         "Because it is designed for cold weather only\r\n" },
//                     alternativaCorreta = 0
//                 }
//             );

//             exerciciosWriting.Add(
//                 new ExercicioWriting()
//                 {
//                     enunciado = "You like the blazer and want to know more about it. Ask the salesperson if it is available in navy and how to care for the fabric."
//                 }
//             );

//             exerciciosAlternativas.Add(
//                 new ExercicioAlternativas()
//                 {
//                     enunciado = "How should the blazer be cleaned?",
//                     alternativas = new List<string>() { 
//                         "It should be cleaned with a wet cloth\r\n", 
//                         "It should be washed with cold water only\r\n", 
//                         "It should be machine washed\r\n", 
//                         "It should be dry cleaned\r\n" },
//                     alternativaCorreta = 3
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "You would like to complete your outfit with a pair of trousers. Ask the salesperson about the available styles and their prices."
//                 }
//             );

//             exerciciosCriarFrases.Add(
//                 new ExercicioBlocos()
//                 {
//                     enunciado= "Arrange the words to form the correct sentence in english: Embora o blazer seja um pouco caro, acho que vale a pena comprá-lo",
//                     blocosPalavras = new List<string>
//                     {
//                         "buying",
//                         "Although",
//                         "worth",
//                         "the",
//                         "expensive,",
//                         "think",
//                         "blazer",
//                         "a",
//                         "it's",
//                         "little",
//                         "I",
//                         "worth",
//                         "because",
//                         "is",
//                         "buy"
//                     },
//                     respostaCorreta = "Although the blazer is a little expensive, I think it's worth buying\n"
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "The salesperson shows you how the blazer and trousers look together. Tell them what you think about the combination.",
//                     opcoesFala = new List<string>() {
//                         "No, I would like to order some food\r\n",
//                         "Yes, I have been working at the airport\r\n",
//                         "Yes, I'd like to see how they look together\r\n"
//                     },
//                     respostaCorreta = 2
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "The blazer looks good, but the shoulders feel a little tight. Explain the problem to the salesperson and ask if they have a larger size."
//                 }
//             );

//             exerciciosCompletarFrase.Add(
//                 new ExercicioCompletarFrase()
//                 {
//                     enunciado = "Complete the sentence with the correct word:",
//                     fraseAntes = "The larger size fits ",
//                     fraseDepois = " than the previous one.",
//                     respostaCorreta = "better",
//                     opcoes = new List<string>
//                     {
//                         "quite",
//                         "best",
//                         "as",
//                         "comfortable",
//                         "too",
//                         "worse",
//                         "more",
//                         "enough",
//                         "less",
//                         "really",
//                         "better"
//                     }
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "The salesperson asks if you would like to buy both the blazer and the trousers. Tell them you have decided to purchase both items.",
//                     opcoesFala = new List<string>() {
//                         "No, I didn’t like it this way. Do have another combination?\r\n",
//                         "Yes, I'll take both, please. They are exactly what I was looking for\r\n",
//                         "Yes, and I have a flight at five o'clock\r\n"
//                     },
//                     respostaCorreta = 1
//                 }
//             );

//             exerciciosAlternativas.Add(
//                 new ExercicioAlternativas()
//                 {
//                     enunciado = "You have chosen a shirt and are ready to pay. How would you politely inform the salesperson that you prefer to use your credit card instead of cash?",
//                     alternativas = new List<string>() {
//                         "Would you mind giving me a discount?",
//                         "I'd prefer to pay by credit card, if that's possible.",
//                         "Could you exchange this shirt for a larger one?",
//                         "I'd rather take another look at the other options."
//                     },
//                     alternativaCorreta = 1
//                 }
//             );

//             exerciciosSpeaking.Add(
//                 new ExercicioSpeaking()
//                 {
//                     enunciado = "The salesperson tells you the total price of both items. Say how much they cost together.",
//                     opcoesFala = new List<string>() {
//                         "Two hundred and sixty-four dollars\r\n",
//                         "One hundred and six dollars\r\n",
//                         "One hundred and sixty-four dollars\r\n"
//                     },
//                     respostaCorreta = 2
//                 }
//             );

//             exerciciosAssociacao.Add(new ExercicioAssociacao
//             {
//                 enunciado = "Match the Portuguese word with the English word.",

//                 opcoesPort = new List<string>
//                 {
//                     "tecido",
//                     "mistura de algodão",
//                     "lavagem a seco",
//                     "elegante",
//                     "confortável",
//                     "ombros",
//                     "ajustado",
//                     "vale a pena"
//                 },

//                 opcoesIngles = new List<string>
//                 {
//                     "worth it",
//                     "shoulders",
//                     "fabric",
//                     "comfortable",
//                     "dry cleaning",
//                     "fitted",
//                     "cotton blend",
//                     "elegant"
//                 },

//                 associacaoCorreta = new List<ParAssociacao>
//                 {
//                     new ParAssociacao { palavraPortugues = "tecido", palavraIngles = "fabric" },
//                     new ParAssociacao { palavraPortugues = "mistura de algodão", palavraIngles = "cotton blend" },
//                     new ParAssociacao { palavraPortugues = "lavagem a seco", palavraIngles = "dry cleaning" },
//                     new ParAssociacao { palavraPortugues = "elegante", palavraIngles = "elegant" },
//                     new ParAssociacao { palavraPortugues = "confortável", palavraIngles = "comfortable" },
//                     new ParAssociacao { palavraPortugues = "ombros", palavraIngles = "shoulders" },
//                     new ParAssociacao { palavraPortugues = "ajustado", palavraIngles = "fitted" },
//                     new ParAssociacao { palavraPortugues = "vale a pena", palavraIngles = "worth it" }
//                 }
//             });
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

//         GameProgress.EstaEmDialogo = false;

//         if (modalLegenda != null)
//             modalLegenda.SetActive(false);

//         if (textoPularDialogo != null)
//             textoPularDialogo.gameObject.SetActive(false);

//         LiberarControlePlayer();
//     }

//     private async Task interacaoA1()
//     {
//         int i = 0;

//         // Missão 1: aparece quando a conversa com o vendedor começa.
//         IniciarMissao(
//             "roupas_a1_1",
//             "Talk to the salesperson in the clothing store",
//             "Converse com o vendedor na loja de roupas"
//         );

//         // Missão 1: conversar com o vendedor e explicar o que procura.
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);
//         MissionManager.ConcluirMissaoNPC("roupas_a1_1");

//         // Missão 2: informar tamanho e cor e escolher a camiseta.
//         IniciarMissao(
//             "roupas_a1_2",
//             "Choose a T-shirt and tell the salesperson your size and preferred color",
//             "Escolha uma camiseta e informe o tamanho e a cor desejados"
//         );
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosAlternativas[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosWriting[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await AndarAteRoupa("blue_tshirt");
//         await PlayAudioETexto(i++);
//         MissionManager.ConcluirMissaoNPC("roupas_a1_2");

//         // O vendedor apresenta a camiseta e pergunta se o usuário deseja experimentá-la.
//         await PlayAudioETexto(i++);

//         // Missão 3: aparece quando o usuário já pode começar a experimentar a camiseta.
//         IniciarMissao(
//             "roupas_a1_3",
//             "Try on the T-shirt and explain how it fits",
//             "Experimente a camiseta e explique como ela serviu"
//         );
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[2];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);
//         MissionManager.ConcluirMissaoNPC("roupas_a1_3");

//         // O vendedor avisa que vai buscar uma camiseta maior.
//         await PlayAudioETexto(i++);

//         // Missão 4: aparece quando a camiseta maior é apresentada para a compra.
//         IniciarMissao(
//             "roupas_a1_4",
//             "Choose the T-shirt and complete the purchase",
//             "Escolha a camiseta e finalize a compra"
//         );
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosCriarFrases[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         await PlayAudioETexto(i++);
//         MissionManager.ConcluirMissaoNPC("roupas_a1_4");

//         await AbrirExercicio(ObterTipoExercicio(exerciciosAssociacao[0]), exerciciosAssociacao[0]);
//     }

//     private async Task interacaoA2()
//     {
//         int i = 0;

//         // Missão 1: aparece quando a conversa com o vendedor começa.
//         IniciarMissao(
//             "roupas_a2_1",
//             "Talk to the salesperson and explain what you are looking for",
//             "Converse com o vendedor e explique o que está procurando"
//         );

//         // Missão 1: explicar o que está procurando.
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosCriarFrases[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);
//         MissionManager.ConcluirMissaoNPC("roupas_a2_1");

//         // Missão 2: conhecer as opções, pedir outra cor e verificar tamanho/preço.
//         IniciarMissao(
//             "roupas_a2_2",
//             "Explore the available options and ask for recommendations",
//             "Conheça as opções disponíveis e peça recomendações"
//         );
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosAlternativas[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosAlternativas[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);
//         MissionManager.ConcluirMissaoNPC("roupas_a2_2");

//         // Missão 3: começa quando o usuário decide experimentar a camisa.
//         IniciarMissao(
//             "roupas_a2_3",
//             "Try on the shirt and explain if you need a different size",
//             "Experimente a camisa e informe se precisa de outro tamanho"
//         );

//         // O usuário pede para experimentar a camisa antes da resposta do vendedor.
//         exAtual = exerciciosSpeaking[2];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         // Missão 3: experimentar, explicar o problema e solicitar outro tamanho.
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosWriting[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         await AbrirExercicio(ObterTipoExercicio(exerciciosCompletarFrase[0]), exerciciosCompletarFrase[0]);
//         MissionManager.ConcluirMissaoNPC("roupas_a2_3");

//         // Missão 4: começa quando o vendedor pergunta se o usuário deseja comprar.
//         IniciarMissao(
//             "roupas_a2_4",
//             "Choose the shirt and complete the purchase",
//             "Escolha a roupa desejada e finalize a compra"
//         );
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[3];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosAlternativas[2];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);
//         MissionManager.ConcluirMissaoNPC("roupas_a2_4");

//         await AbrirExercicio(ObterTipoExercicio(exerciciosAssociacao[0]), exerciciosAssociacao[0]);
//     }

//     private async Task interacaoB1()
//     {
//         int i = 0;

//         // Missão 1: aparece quando a conversa com o vendedor começa.
//         IniciarMissao(
//             "roupas_b1_1",
//             "Explain what kind of outfit you need and for what occasion",
//             "Explique que tipo de roupa você precisa e para qual ocasião"
//         );

//         // Missão 1: explicar a ocasião e o tipo de roupa desejado.
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);
//         MissionManager.ConcluirMissaoNPC("roupas_b1_1");

//         // Missão 2: começa quando o vendedor pergunta sobre preferências.
//         IniciarMissao(
//             "roupas_b1_2",
//             "Explore the options and ask about the characteristics of the clothing",
//             "Conheça as opções disponíveis e pergunte sobre as características das peças"
//         );
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosAlternativas[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         exAtual = exerciciosWriting[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosAlternativas[1];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);
//         MissionManager.ConcluirMissaoNPC("roupas_b1_2");

//         // Missão 3: começa quando o vendedor oferece calças para combinar com o blazer.
//         IniciarMissao(
//             "roupas_b1_3",
//             "Compare the options and ask about price and fabric care",
//             "Compare as opções e esclareça suas dúvidas sobre preço e conservação"
//         );
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[2];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosCriarFrases[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);
//         MissionManager.ConcluirMissaoNPC("roupas_b1_3");

//         // Missão 4: começa quando o vendedor pergunta se o usuário quer experimentar as peças.
//         IniciarMissao(
//             "roupas_b1_4",
//             "Try on the outfit, explain what needs adjusting, and ask for another size",
//             "Experimente a roupa, explique o que precisa ser ajustado e solicite outro tamanho"
//         );
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[3];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[4];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         await PlayAudioETexto(i++);

//         exAtual = exerciciosCompletarFrase[0];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);
//         MissionManager.ConcluirMissaoNPC("roupas_b1_4");

//         // Missão 5: começa quando o vendedor pergunta se o usuário deseja comprar as peças.
//         IniciarMissao(
//             "roupas_b1_5",
//             "Choose the outfit that best meets your needs and complete the purchase",
//             "Escolha a roupa que melhor atende às suas necessidades e finalize a compra"
//         );
//         await PlayAudioETexto(i++);

//         exAtual = exerciciosSpeaking[5];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);

//         // Primeiro, o usuário informa o valor total; depois, escolhe a forma de pagamento.
//         exAtual = exerciciosSpeaking[6];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         exAtual = exerciciosAlternativas[2];
//         await AbrirExercicio(ObterTipoExercicio(exAtual), exAtual);

//         await PlayAudioETexto(i++);
//         MissionManager.ConcluirMissaoNPC("roupas_b1_5");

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

//     //MODIFICAR PARA FICAR DO JEITO CORRETO
//     private async Task<string> AndarAteRoupa(string nomeRoupa)
//     {
//        return await Task.Run(() =>
//         {
//             return "Roupa não encontrada: " + nomeRoupa;
//         });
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

public class ClothingSellerNPC : InteracaoNPC, IRoteiroNpcCheckpoint
{
    string nivelAtual;
    string cumprimento;
    private const string NpcKey = MissoesClothingStore.NpcKey;
    [SerializeField] private ProvadorClothingStore provador;
    private bool provaDisponivel;
    private bool roupaExperimentada;
    private int ultimaVisitaComInteracao;
    private int VisitaAtual => MissionManager.Instance?.VisitaClothingStore ?? 0;
    protected override bool PermitirReinteracaoAposConclusao =>
        VisitaAtual != 0 && VisitaAtual != ultimaVisitaComInteracao;

    private readonly Dictionary<int, string> alvosExerciciosDoBanco = new Dictionary<int, string>();
    private ExerciseLoadResult catalogoExercicios;
    int horaAtual = DateTime.Now.Hour;
    List<string> dialogoAtual;
    public ModalExercicio modalExercicio;
    public GameObject modalLegenda;
    public TextMeshProUGUI textoPularDialogo;
    public ExercicioBase exAtual;

    public FirstPlayerController playerController;

    [System.NonSerialized] public List<ExercicioBase> exerciciosCompletarFrase;
    [System.NonSerialized] public List<ExercicioBase> exerciciosCriarFrases;
    [System.NonSerialized] public List<ExercicioBase> exerciciosSpeaking;
    [System.NonSerialized] public List<ExercicioBase> exerciciosAlternativas;
    [System.NonSerialized] public List<ExercicioBase> exerciciosWriting;
    [System.NonSerialized] public List<ExercicioBase> exerciciosAssociacao;

    public string idNpcParaVoz = "clothingSeller";

    protected override void Start()
    {
        base.Start();
        if (audioSourceComum == null)
        {
            audioSourceComum = gameObject.AddComponent<AudioSource>();
            audioSourceComum.playOnAwake = false;
        }

        nivelAtual = DadosJogador.nivelUsuario;
        nomeExibicaoLegenda = "Clothing Seller";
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
                "Hello! Welcome to our clothing store. Can I help you?",
                "What size do you need?",
                "What color would you like?",
                "Sure! Here is a blue T-shirt in size small.",
                "Would you like to try it on?",
                "How does it fit?",
                "I'll bring you a larger one.",
                "Here is a larger one. Would you like to buy it?",
                "Of course! Would you like a bag?",
                "Thank you. Have a nice day!"
            };

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "You are in a clothing store. Tell the salesperson what you are looking for.",
                    opcoesFala = new List<string>() {
                        "I'm looking for a T-shirt\r\n",
                        "I need to book a hotel room\r\n",
                        "Where is the airport?\r\n"
                    },
                    respostaCorreta = 0
                }
            );

            exerciciosAlternativas.Add(
                new ExercicioAlternativas()
                {
                    enunciado = "Say your size to the salesperson:",
                    alternativas = new List<string>() { 
                        "At five o'clock\r\n", 
                        "It's blue yesterday\r\n", 
                        "Small, please\r\n", 
                        "On the second floor\r\n" },
                    alternativaCorreta = 2
                }
            );

            exerciciosWriting.Add(
                new ExercicioWriting()
                {
                    enunciado = "Tell the salesperson what color T-shirt you want with a sentence."
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "Choose the correct answer to the salesperson's question.",
                    opcoesFala = new List<string>() {
                        "I would like the bill\r\n",
                        "Yes, please\r\n",
                        "I am a T-shirt\r\n"
                    },
                    respostaCorreta = 1
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "Choose the correct answer to the salesperson's question about the T-shirt.",
                    opcoesFala = new List<string>() {
                        "It's too small\r\n",
                        "It's on the table\r\n",
                        "I have a blue yesterday\r\n"
                    },
                    respostaCorreta = 0
                }
            );

            exerciciosCriarFrases.Add(
                new ExercicioBlocos()
                {
                    enunciado= "Arrange the words to form the correct sentence in english: Eu gostaria de comprar esta camiseta, por favor.",
                    blocosPalavras = new List<string>
                    {
                        "please.",
                        "buy",
                        "that",
                        "would",
                        "T-shirt",
                        "sell",
                        "I",
                        "shirt",
                        "to",
                        "could",
                        "this",
                        "like",
                        "want",
                        "the",
                        "you"
                    },
                    respostaCorreta = "I would like to buy this T-shirt, please.\n"
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "Choose the correct answer to the question.",
                    opcoesFala = new List<string>() {
                        "I would like a car\r\n",
                        "The shirt it's looks good\r\n",
                        "Yes, please. Thank you\r\n"
                    },
                    respostaCorreta = 2
                }
            );

            exerciciosAssociacao.Add(new ExercicioAssociacao
            {
                enunciado = "Match the Portuguese word with the English word.",

                opcoesPort = new List<string>
                {
                    "camiseta",
                    "calça",
                    "vestido",
                    "sapato",
                    "camisa",
                    "saia",
                    "azul",
                    "tamanho"
                },

                opcoesIngles = new List<string>
                {
                    "shoes",
                    "shirt",
                    "blue",
                    "skirt",
                    "T-shirt",
                    "size",
                    "dress",
                    "pants"
                },

                associacaoCorreta = new List<ParAssociacao>
                {
                    new ParAssociacao { palavraPortugues = "camiseta", palavraIngles = "T-shirt" },
                    new ParAssociacao { palavraPortugues = "calça", palavraIngles = "pants" },
                    new ParAssociacao { palavraPortugues = "vestido", palavraIngles = "dress" },
                    new ParAssociacao { palavraPortugues = "sapato", palavraIngles = "shoes" },
                    new ParAssociacao { palavraPortugues = "camisa", palavraIngles = "shirt" },
                    new ParAssociacao { palavraPortugues = "saia", palavraIngles = "skirt" },
                    new ParAssociacao { palavraPortugues = "azul", palavraIngles = "blue" },
                    new ParAssociacao { palavraPortugues = "tamanho", palavraIngles = "size" }
                }
            });
        }
        else if (nivelAtual == "A2")
        {
            dialogoAtual = new List<string>()
            {
                cumprimento+" Welcome to our store. Are you looking for something specific?",
                "Sure! What kind of style do you prefer?",
                "How about this shirt? It's one of our most popular models",
                "Yes! We have it in black and white. What size do you usually wear?",
                "Great! Let me check. We have a medium in black. It's thirty-five dollars.",
                "Of course! You can try it on.",
                "How does it fit?",
                "Of course! I have a large one.",
                "Would you like to buy it?",
                "Great! That will be thirty-five dollars. How would you like to pay?",
                "Perfect! Thank you for shopping with us. Have a great day!"
            };

            exerciciosCriarFrases.Add(
                new ExercicioBlocos()
                {
                    enunciado= "Arrange the words to form the correct sentence in english: Estou procurando uma camisa para um jantar de família.",
                    blocosPalavras = new List<string>
                    {
                        "dinner",
                        "a",
                        "family",
                        "I'm",
                        "dress",
                        "for",
                        "shirt",
                        "buying",
                        "the",
                        "at",
                        "is",
                        "my",
                        "a",
                        "for",
                        "looking"
                    },
                    respostaCorreta = "I'm looking for a shirt for a family dinner\n"
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "Say what kind of style you want for your dinner:",
                    opcoesFala = new List<string>() {
                        "I would like to check in at the restaurant\r\n",
                        "I usually eat dinner at seven\r\n",
                        "Something casual but elegant\r\n"
                    },
                    respostaCorreta = 2
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "You would like to see another color. Ask the salesperson if it is available in a different color",
                    opcoesFala = new List<string>() {
                        "How much does the dress cost?\r\n",
                        "Do you have this in another color?\r\n",
                        "Where can I find the park?\r\n"
                    },
                    respostaCorreta = 1
                }
            );

            exerciciosAlternativas.Add(
                new ExercicioAlternativas()
                {
                    enunciado = "Which answer tells the salesperson your clothing size?",
                    alternativas = new List<string>() { 
                        "I have a reservation for two\r\n", 
                        "I would like to pay tomorrow\r\n", 
                        "I usually go to work by bus\r\n", 
                        "I usually wear a medium\r\n" },
                    alternativaCorreta = 3
                }
            );

            exerciciosAlternativas.Add(
                new ExercicioAlternativas()
                {
                    enunciado = "How much does the shirt cost?",
                    alternativas = new List<string>() { 
                        "$35\r\n", 
                        "$15\r\n", 
                        "$25\r\n", 
                        "$50\r\n" },
                    alternativaCorreta = 0
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    modoLivre = true,
                    enunciado = "You found a black shirt you like. Ask the salesperson if you can try it on."
                }
            );

            exerciciosWriting.Add(
                new ExercicioWriting()
                {
                    enunciado = "The shirt feels a little tight. Ask the salesperson for a bigger size with a sentece."
                }
            );

            exerciciosCompletarFrase.Add(
                new ExercicioCompletarFrase()
                {
                    enunciado = "Complete the sentence with the correct word:",
                    fraseAntes = "This size is ",
                    fraseDepois = " comfortable than the medium one.",
                    respostaCorreta = "more",
                    opcoes = new List<string>
                    {
                        "better",
                        "very",
                        "more",
                        "less",
                        "too",
                        "much",
                        "most",
                        "enough",
                        "quite",
                        "really",
                        "as"
                    }
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "You have decided to buy the shirt. Tell the salesperson you would like to purchase it.",
                    opcoesFala = new List<string>() {
                        "I would like to try the restaurant\r\n",
                        "Yes, I'll take it, please\r\n",
                        "I have a class at eight\r\n"
                    },
                    respostaCorreta = 1
                }
            );

            exerciciosAlternativas.Add(
                new ExercicioAlternativas()
                {
                    enunciado = "How can you tell the salesperson that you want to pay by card?",
                    alternativas = new List<string>() { 
                        "I'd like to wear a card, please\r\n", 
                        "I'd like to pay by card, please\r\n", 
                        "I'd like to pay by shirt, please\r\n",
                        "I'd like to buy a different color, please\r\n" },
                    alternativaCorreta = 1
                }
            );

            exerciciosAssociacao.Add(new ExercicioAssociacao
            {
                enunciado = "Match the Portuguese word with the English word.",

                opcoesPort = new List<string>
                {
                    "experimentar",
                    "vendedor",
                    "tamanho médio",
                    "caro",
                    "barato",
                    "outra cor",
                    "ajustar",
                    "servir bem"
                },

                opcoesIngles = new List<string>
                {
                    "cheap",
                    "try on",
                    "fit well",
                    "salesperson",
                    "another color",
                    "medium size",
                    "adjust",
                    "expensive"
                },

                associacaoCorreta = new List<ParAssociacao>
                {
                    new ParAssociacao { palavraPortugues = "experimentar", palavraIngles = "try on" },
                    new ParAssociacao { palavraPortugues = "vendedor", palavraIngles = "salesperson" },
                    new ParAssociacao { palavraPortugues = "tamanho médio", palavraIngles = "medium size" },
                    new ParAssociacao { palavraPortugues = "caro", palavraIngles = "expensive" },
                    new ParAssociacao { palavraPortugues = "barato", palavraIngles = "cheap" },
                    new ParAssociacao { palavraPortugues = "outra cor", palavraIngles = "another color" },
                    new ParAssociacao { palavraPortugues = "ajustar", palavraIngles = "adjust" },
                    new ParAssociacao { palavraPortugues = "servir bem", palavraIngles = "fit well" }
                }
            });

        }
        else if (nivelAtual == "B1")
        {
            dialogoAtual = new List<string>()
            {
                cumprimento+" Welcome to our store. How can I assist you today?",
                "Certainly! Do you have any particular preferences regarding style or color?",
                "I think this blazer could be a good option. It has a smart-casual design and can be combined with different types of trousers.",
                "Yes, we have it in navy. It's made from a cotton blend, and we recommend dry cleaning to keep the fabric in good condition.",
                "Would you like to see some trousers that would match the blazer?",
                "Certainly! We have these navy trousers for seventy-five dollars. They match the blazer quite well.",
                "Would you like to try both pieces on before making a decision?",
                "How do they fit? Are you comfortable with them?",
                "Of course! I'll get a larger size for you. Just a moment, please.",
                "How about this one? Does it feel more comfortable?",
                "Great! Would you like to purchase the blazer and the trousers?",
                "Excellent choice! The total is one hundred and sixty-four dollars. Would you like to pay by card or cash?",
                "Perfect! Your purchase is complete. Thank you for shopping with us. I hope you enjoy your new outfit!"
            };

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    modoLivre = true,
                    enunciado = "You are attending a work event next week and need an appropriate outfit. Explain to the salesperson what kind of clothing you are looking for."
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "Tell the salesperson what colors and style you prefer for your outfit.",
                    opcoesFala = new List<string>() {
                        "I would like to reserve a table for two\r\n",
                        "I'd prefer something in neutral colors, preferably navy or black\r\n",
                        "I'd prefer something in neutral colors, preferably navy or black, because it match the event\r\n"
                    },
                    respostaCorreta = 1
                }
            );

            exerciciosAlternativas.Add(
                new ExercicioAlternativas()
                {
                    enunciado = "Why does the salesperson recommend the blazer?",
                    alternativas = new List<string>() { 
                        "Because it has a smart-casual design and can be combined with different trousers\r\n", 
                        "Because it is the cheapest item in the store\r\n", 
                        "Because it is only available in sports sizes\r\n", 
                        "Because it is designed for cold weather only\r\n" },
                    alternativaCorreta = 0
                }
            );

            exerciciosWriting.Add(
                new ExercicioWriting()
                {
                    enunciado = "You like the blazer and want to know more about it. Ask the salesperson if it is available in navy and how to care for the fabric."
                }
            );

            exerciciosAlternativas.Add(
                new ExercicioAlternativas()
                {
                    enunciado = "How should the blazer be cleaned?",
                    alternativas = new List<string>() { 
                        "It should be cleaned with a wet cloth\r\n", 
                        "It should be washed with cold water only\r\n", 
                        "It should be machine washed\r\n", 
                        "It should be dry cleaned\r\n" },
                    alternativaCorreta = 3
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    modoLivre = true,
                    enunciado = "You would like to complete your outfit with a pair of trousers. Ask the salesperson about the available styles and their prices."
                }
            );

            exerciciosCriarFrases.Add(
                new ExercicioBlocos()
                {
                    enunciado= "Arrange the words to form the correct sentence in english: Embora o blazer seja um pouco caro, acho que vale a pena comprá-lo",
                    blocosPalavras = new List<string>
                    {
                        "buying",
                        "Although",
                        "worth",
                        "the",
                        "expensive,",
                        "think",
                        "blazer",
                        "a",
                        "it's",
                        "little",
                        "I",
                        "worth",
                        "because",
                        "is",
                        "buy"
                    },
                    respostaCorreta = "Although the blazer is a little expensive, I think it's worth buying\n"
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "The salesperson shows you how the blazer and trousers look together. Tell them what you think about the combination.",
                    opcoesFala = new List<string>() {
                        "No, I would like to order some food\r\n",
                        "Yes, I have been working at the airport\r\n",
                        "Yes, I'd like to see how they look together\r\n"
                    },
                    respostaCorreta = 2
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    modoLivre = true,
                    enunciado = "The blazer looks good, but the shoulders feel a little tight. Explain the problem to the salesperson and ask if they have a larger size."
                }
            );

            exerciciosCompletarFrase.Add(
                new ExercicioCompletarFrase()
                {
                    enunciado = "Complete the sentence with the correct word:",
                    fraseAntes = "The larger size fits ",
                    fraseDepois = " than the previous one.",
                    respostaCorreta = "better",
                    opcoes = new List<string>
                    {
                        "quite",
                        "best",
                        "as",
                        "comfortable",
                        "too",
                        "worse",
                        "more",
                        "enough",
                        "less",
                        "really",
                        "better"
                    }
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "The salesperson asks if you would like to buy both the blazer and the trousers. Tell them you have decided to purchase both items.",
                    opcoesFala = new List<string>() {
                        "No, I didn’t like it this way. Do have another combination?\r\n",
                        "Yes, I'll take both, please. They are exactly what I was looking for\r\n",
                        "Yes, and I have a flight at five o'clock\r\n"
                    },
                    respostaCorreta = 1
                }
            );

            exerciciosAlternativas.Add(
                new ExercicioAlternativas()
                {
                    enunciado = "You have chosen a blazer and trousers and are ready to pay. How would you politely inform the salesperson that you prefer to use your credit card instead of cash?",
                    alternativas = new List<string>() {
                        "Would you mind giving me a discount?",
                        "I'd prefer to pay by credit card, if that's possible.",
                        "Could you exchange this shirt for a larger one?",
                        "I'd rather take another look at the other options."
                    },
                    alternativaCorreta = 1
                }
            );

            exerciciosSpeaking.Add(
                new ExercicioSpeaking()
                {
                    enunciado = "The salesperson tells you the total price of both items. Say how much they cost together.",
                    opcoesFala = new List<string>() {
                        "Two hundred and sixty-four dollars\r\n",
                        "One hundred and six dollars\r\n",
                        "One hundred and sixty-four dollars\r\n"
                    },
                    respostaCorreta = 2
                }
            );

            exerciciosAssociacao.Add(new ExercicioAssociacao
            {
                enunciado = "Match the Portuguese word with the English word.",

                opcoesPort = new List<string>
                {
                    "tecido",
                    "mistura de algodão",
                    "lavagem a seco",
                    "elegante",
                    "confortável",
                    "ombros",
                    "ajustado",
                    "vale a pena"
                },

                opcoesIngles = new List<string>
                {
                    "worth it",
                    "shoulders",
                    "fabric",
                    "comfortable",
                    "dry cleaning",
                    "fitted",
                    "cotton blend",
                    "elegant"
                },

                associacaoCorreta = new List<ParAssociacao>
                {
                    new ParAssociacao { palavraPortugues = "tecido", palavraIngles = "fabric" },
                    new ParAssociacao { palavraPortugues = "mistura de algodão", palavraIngles = "cotton blend" },
                    new ParAssociacao { palavraPortugues = "lavagem a seco", palavraIngles = "dry cleaning" },
                    new ParAssociacao { palavraPortugues = "elegante", palavraIngles = "elegant" },
                    new ParAssociacao { palavraPortugues = "confortável", palavraIngles = "comfortable" },
                    new ParAssociacao { palavraPortugues = "ombros", palavraIngles = "shoulders" },
                    new ParAssociacao { palavraPortugues = "ajustado", palavraIngles = "fitted" },
                    new ParAssociacao { palavraPortugues = "vale a pena", palavraIngles = "worth it" }
                }
            });
        }
        else if (nivelAtual == "A1-A2")
        {
            dialogoAtual = new List<string>()
{
    cumprimento + " Welcome to our store! Are you looking for something special?",
    "Do you prefer casual or formal clothing?",
    "This T-shirt is available in blue, black, and white. What size do you wear?",
    "The medium is twenty-eight dollars. Would you like to try it on?",
    "How does it feel? Is it too tight?",
    "No problem! I can bring you a larger size.",
    "Here is the larger one. Would you like to purchase it?",
    "The total is $144. Would you like to pay by cash or card?",
    "Thank you! Have a nice day!"
};


    // EXERCÍCIO 1 - MÚLTIPLA ESCOLHA
exerciciosAlternativas.Add(
        new ExercicioAlternativas()
        {
            enunciado = "You are looking for a T-shirt for everyday use. Tell the salesperson what you need and describe the style you prefer.",
            alternativas = new List<string>()
            {
                "I would like a black sneakers.",
                "I'm looking for a fancy dress.",
                "I'm looking for a T-shirt for everyday use.",
                "I don’t like something comfortable to use."
            },
            alternativaCorreta = 2
        }
    );


    // EXERCÍCIO 2 - MÚLTIPLA ESCOLHA
    exerciciosAlternativas.Add(
        new ExercicioAlternativas()
        {
            enunciado = "The salesperson asks whether you prefer casual or formal clothing. Which answer expresses a casual preference?",
            alternativas = new List<string>()
            {
                "I would like to reserve a hotel room.",
                "I usually wear a medium yesterday.",
                "I usually wear a medium.",
                "I'd prefer something comfortable for everyday use."
            },
            alternativaCorreta = 3
        }
    );

    // EXERCÍCIO 3 - ESCRITA
    exerciciosWriting.Add(
        new ExercicioWriting()
        {
            enunciado = "Tell the salesperson which color and size you would like. Write a complete sentence."
        }
    );

    // EXERCÍCIO 6 - SPEAKING COM OPÇÕES
    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "The salesperson asks if you would like to try the T-shirt on. Choose the appropriate response.",
            opcoesFala = new List<string>()
            {
                "Yes, I'd like to wash it yesterday.\r\n",
                "No, I don't know the price of the shoes.\r\n",
                "Yes, I'd like to try it on, please.\r\n"
            },
            respostaCorreta = 2
        }
    );

    // EXERCÍCIO 8 - COMPLETAR FRASE
    exerciciosCompletarFrase.Add(
        new ExercicioCompletarFrase()
        {
            enunciado = "Complete the sentence with the correct word:",
            fraseAntes = "The small T-shirt is ",
            fraseDepois = " tight for me.",
            respostaCorreta = "too",
            opcoes = new List<string>()
            {
                "many",
                "much",
                "enough",
                "too",
                "as",
                "better",
                "less",
                "very",
                "most",
                "more"
            }
        }
    );

    // EXERCÍCIO 9 - MONTAGEM DE PALAVRAS
    exerciciosCriarFrases.Add(
        new ExercicioBlocos()
        {
            enunciado = "Arrange the words to form the correct sentence in English: Eu gostaria de experimentar um tamanho maior, por favor.",
            blocosPalavras = new List<string>()
            {
                "larger",
                "please.",
                "would",
                "try",
                "a",
                "I",
                "like",
                "size",
                "the",
                "smaller",
                "could",
                "buy",
                "to",
                "one"
            },
            respostaCorreta = "I would like to try a larger size, please.\n"
        }
    );

    // EXERCÍCIO 10 - SPEAKING COM OPÇÕES
    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "The salesperson asks if you would like to buy the larger T-shirt. Tell them you have decided to purchase it.",
            opcoesFala = new List<string>()
            {
                "I usually go shopping on Sundays yesterday.\r\n",
                "I'll take it, please. This size is much better.\r\n",
                "I would like to try another restaurant.\r\n"
            },
            respostaCorreta = 1
        }
    );

    // EXERCÍCIO 11 - MÚLTIPLA ESCOLHA
    exerciciosAlternativas.Add(
        new ExercicioAlternativas()
        {
            enunciado = "The salesperson asks how you would like to pay. Which answer tells them that you prefer to use a credit card?",
            alternativas = new List<string>()
            {
                "I usually wear a large size.",
                "I'd like to try another size.",
                "I'd prefer to pay by credit card.",
                "I'd like to buy another color."
            },
            alternativaCorreta = 2
        }
    );

    // EXERCÍCIO FINAL - ASSOCIAÇÃO
    exerciciosAssociacao.Add(new ExercicioAssociacao
    {
        enunciado = "Match the Portuguese word with the English word.",

        opcoesPort = new List<string>
        {
            "roupa casual",
            "ocasião",
            "confortável",
            "experimentar",
            "apertado",
            "tamanho maior",
            "disponível",
            "comprar"
        },

        opcoesIngles = new List<string>
        {
            "available",
            "purchase",
            "tight",
            "try on",
            "occasion",
            "casual clothing",
            "larger size",
            "comfortable"
        },

        associacaoCorreta = new List<ParAssociacao>
        {
            new ParAssociacao { palavraPortugues = "roupa casual", palavraIngles = "casual clothing" },
            new ParAssociacao { palavraPortugues = "ocasião", palavraIngles = "occasion" },
            new ParAssociacao { palavraPortugues = "confortável", palavraIngles = "comfortable" },
            new ParAssociacao { palavraPortugues = "experimentar", palavraIngles = "try on" },
            new ParAssociacao { palavraPortugues = "apertado", palavraIngles = "tight" },
            new ParAssociacao { palavraPortugues = "tamanho maior", palavraIngles = "larger size" },
            new ParAssociacao { palavraPortugues = "disponível", palavraIngles = "available" },
            new ParAssociacao { palavraPortugues = "comprar", palavraIngles = "purchase" }
        }
    });
        }
        else if(nivelAtual== "A2-B1")
        {
            dialogoAtual = new List<string>()
{
    cumprimento + " Welcome to our clothing store! What brings you here today?",
    "Would you prefer a formal outfit or something more casual?",
    "We have a navy blazer that might suit the occasion. It can be combined with different types of trousers.",
    "It is made from a cotton blend. It is lightweight and comfortable, but it should be dry cleaned.",
    "We also have matching navy trousers. Would you like to see them?",
    "The trousers are fifty-five dollars, and the blazer is eighty-nine.",
    "Would you like to try both pieces on before deciding?",
    "How do they fit? Is there anything you would like to change?",
    "Certainly! I'll bring you a different size. How does it fit now?",
    "Would you like to purchase both pieces, or just the blazer?",
    "The total is one hundred and forty-four dollars. Would you prefer to pay by card or cash?",
    "Thank you for choosing our store! I hope you enjoy your new outfit."
};


    // EXERCÍCIO 1 - SPEAKING LIVRE
    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            modoLivre = true,
            enunciado = "You need an outfit for an upcoming event. Explain to the salesperson what the event is and what kind of clothing you are looking for."
        }
    );

    // EXERCÍCIO 2 - SPEAKING COM OPÇÕES
    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "The salesperson asks whether you prefer a formal or casual outfit. Choose the answer that best describes a smart-casual preference.",
            opcoesFala = new List<string>()
            {
                "I would like to order a table for dinner.\r\n",
                "I'd like something elegant but not too formal.\r\n",
                "I need something for swimming in the ocean yesterday.\r\n"
            },
            respostaCorreta = 1
        }
    );

    // EXERCÍCIO 3 - MÚLTIPLA ESCOLHA
    exerciciosAlternativas.Add(
        new ExercicioAlternativas()
        {
            enunciado = "Why might the salesperson recommend the navy blazer?",
            alternativas = new List<string>()
            {
                "Because it is only suitable for sports activities.",
                "Because it is made entirely of leather.",
                "Because it is the only item available in the store.",
                "Because it can be combined with different types of trousers."
            },
            alternativaCorreta = 3
        }
    );

    // EXERCÍCIO 4 - ESCRITA
    exerciciosWriting.Add(
        new ExercicioWriting()
        {
            enunciado = "You like the blazer but want to know how to take care of it. Ask the salesperson about the recommended cleaning instructions in a complete sentence."
        }
    );

    // EXERCÍCIO 5 - MÚLTIPLA ESCOLHA
    exerciciosAlternativas.Add(
        new ExercicioAlternativas()
        {
            enunciado = "According to the salesperson, how should the blazer be cleaned?",
            alternativas = new List<string>()
            {
                "It should be placed in the freezer.",
                "It should be washed with hot water.",
                "It should be dry cleaned.",
                "It should be cleaned with soap every day."
            },
            alternativaCorreta = 2
        }
    );

    // EXERCÍCIO 6 - SPEAKING LIVRE
    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "The salesperson offers matching trousers. Ask about their price.",
opcoesFala = new List<string>() { "Yes, please. Where are the trousers cost?\r\n", "No, thank you. I would like to see the trousers.\r\n", "Yes, please. How much are the trousers?\r\n" },
respostaCorreta = 2
        }
    );

    // EXERCÍCIO 8 - SPEAKING COM OPÇÕES
    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "The salesperson asks if you would like to try both pieces on. Choose the most appropriate response.",
            opcoesFala = new List<string>()
            {
                "Yes, I have already paid for the restaurant.\r\n",
                "Yes, I'd like to try them on together, please.\r\n",
                "No, I would like to book a flight instead.\r\n"
            },
            respostaCorreta = 1
        }
    );

    // EXERCÍCIO 9 - SPEAKING LIVRE
    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            modoLivre = true,
            enunciado = "After trying on the outfit, you notice that the blazer feels tight around the shoulders. Explain the problem and ask the salesperson whether another size is available."
        }
    );

    // EXERCÍCIO 10 - COMPLETAR FRASE
    exerciciosCompletarFrase.Add(
        new ExercicioCompletarFrase()
        {
            enunciado = "Complete the sentence with the correct word:",
            fraseAntes = "The new size fits ",
            fraseDepois = " than the previous one.",
            respostaCorreta = "better",
            opcoes = new List<string>()
            {
                "worse",
                "quite",
                "as",
                "too",
                "less",
                "best",
                "well",
                "better",
                "more",
                "enough"
            }
        }
    );

    // EXERCÍCIO 11 - MÚLTIPLA ESCOLHA
    exerciciosAlternativas.Add(
        new ExercicioAlternativas()
        {
            enunciado = "The salesperson asks whether you want to buy both pieces or only the blazer. Which response clearly expresses that you want to purchase both?",
            alternativas = new List<string>()
            {
                "Could you show me a different store?",
                "I'd rather return both items tomorrow.",
                "I'll take both pieces, as they work well together.",
                "I only need the trousers, because I already bought the blazer."
            },
            alternativaCorreta = 2
        }
    );

    // EXERCÍCIO 12 - SPEAKING COM OPÇÕES
    exerciciosSpeaking.Add(
        new ExercicioSpeaking()
        {
            enunciado = "You have decided to purchase both items. The salesperson tells you the total is $144. Choose the correct response to say that you would like to pay by card.",
            opcoesFala = new List<string>()
            {
                "I'd rather try on a different color.\r\n",
                "I'd prefer to pay by card, please\r\n",
		        "I'd like to exchange the trousers for another size yesterday.\r\n"
            },
            respostaCorreta = 1
        }
    );

    // EXERCÍCIO FINAL - ASSOCIAÇÃO
    exerciciosAssociacao.Add(new ExercicioAssociacao
    {
        enunciado = "Match the Portuguese word with the English word.",

        opcoesPort = new List<string>
        {
            "evento",
            "formal",
            "mistura de algodão",
            "leve",
            "lavagem a seco",
            "combinar",
            "ombros",
            "decidir"
        },

        opcoesIngles = new List<string>
        {
            "shoulders",
            "lightweight",
            "decide",
            "formal",
            "cotton blend",
            "event",
            "match",
            "dry cleaning"
        },

        associacaoCorreta = new List<ParAssociacao>
        {
            new ParAssociacao { palavraPortugues = "evento", palavraIngles = "event" },
            new ParAssociacao { palavraPortugues = "formal", palavraIngles = "formal" },
            new ParAssociacao { palavraPortugues = "mistura de algodão", palavraIngles = "cotton blend" },
            new ParAssociacao { palavraPortugues = "leve", palavraIngles = "lightweight" },
            new ParAssociacao { palavraPortugues = "lavagem a seco", palavraIngles = "dry cleaning" },
            new ParAssociacao { palavraPortugues = "combinar", palavraIngles = "match" },
            new ParAssociacao { palavraPortugues = "ombros", palavraIngles = "shoulders" },
            new ParAssociacao { palavraPortugues = "decidir", palavraIngles = "decide" }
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

#if UNITY_EDITOR
    internal async Task RetomarPilotoLoja()
    {
        if (CheckpointDinamicoEditor.Ativo is not { Loja: true } piloto) return;
        int visita = SessaoCenario.Atual.Versao;
        try
        {
            await ExecutarRoteiroRetomado(visita, () => ExecutarPilotoLoja(piloto, retomada: true),
                atendimentoConcluido: () => CheckpointJogo.Instance != null);
        }
        catch (OperationCanceledException) { }
        catch (Exception erro)
        {
            if (this != null && SessaoCenario.Atual.Corresponde(visita))
                CheckpointJogo.DiagnosticarFalha("Clothing Store dynamic pilot", erro, this);
        }
    }

    private async Task ExecutarPilotoLoja(CheckpointDinamicoEditor piloto, bool retomada)
    {
        using var vida = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(piloto.Token, destroyCancellationToken);
        var token = vida.Token;
        int visita = SessaoCenario.Atual.Versao;
        nivelAtual = SessaoCenario.Atual.Nivel;
        if (VisitaAtual != 0) ultimaVisitaComInteracao = VisitaAtual;
        void Validar()
        {
            token.ThrowIfCancellationRequested();
            ValidarVisita(visita);
        }

        try
        {
            Validar();
            if (piloto.Estado == null)
                await piloto.Registrar(new Newtonsoft.Json.Linq.JObject
                {
                    ["kind"] = "start", ["greeting"] = cumprimento
                }, token, aguardarServidor: !piloto.TemManifesto);

            var estado = piloto.Estado;
            var snapshot = (Newtonsoft.Json.Linq.JObject)estado["snapshot"];
            string cursor = (string)snapshot["cursor"];
            if (cursor == null || piloto.RevisaoDeCenarioPronta(snapshot))
            {
                await piloto.ContinuarTrilha(token);
                return;
            }

            var marcos = snapshot["missions"];
            roupaExperimentada = (bool?)marcos?["clothing.fitting.complete"] == true;
            provaDisponivel = false;
            if ((bool?)marcos?["clothing.fitting.open"] == true && !roupaExperimentada)
                AbrirProvador();

            GameProgress.EstaEmDialogo = true;
            TravarControlePlayer();
            if (retomada)
            {
                FindAnyObjectByType<ModalSelecaoCenario>(FindObjectsInactive.Include)?.PosicionarJuntoAoNpcCheckpoint(this);
                if (cursor != piloto.EtapaRevisao)
                {
                    FocarFalaRetomada();
                    await VirarParaPlayer();
                }
            }
            Validar();
            string Contexto(string texto) => texto.Replace("{{greeting}}", (string)snapshot["greeting"] ?? cumprimento);
            var passos = (Newtonsoft.Json.Linq.JArray)piloto.Manifesto["steps"];
            var falaAnterior = passos.TakeWhile(passo => (string)passo["step_id"] != cursor)
                .LastOrDefault(passo => (string)passo["kind"] == "line");
            ultimaFraseDita = falaAnterior == null ? "" : Contexto((string)falaAnterior["text"]);
            var roteiro = RoteiroDinamico.ValidarManifesto(piloto.Manifesto, (string)estado["script_digest"], Contexto);
            var avaliacao = AvaliacaoRoteiroDinamico.RestaurarEmTeste(roteiro, estado);
            var revisao = RevisaoManager.Instance;
            if (revisao == null) throw new InvalidOperationException("Revisão indisponível.");
            void Barra() => ProgressoNivelManager.Instance?.AtualizarVisual(piloto.Aproveitamento(avaliacao));
            void Evento(string tipo, string alvo) => MissionManager.Instance?.RegistrarEventoClothingStore(tipo, alvo);

            var acoes = new Dictionary<string, Func<Task>>
            {
                ["clothing.fitting.open"] = () =>
                {
                    AbrirProvador();
                    return Task.CompletedTask;
                },
                ["clothing.fitting.wait"] = AguardarProvaSeNecessario,
                ["clothing.review"] = () => revisao.ApresentarRevisaoDinamicaEmTeste(
                    this, modalExercicio, modalLegenda, avaliacao, Barra, token, piloto)
            };
            var catalogo = MissoesClothingStore.Criar(nivelAtual);
            foreach (var missao in catalogo.Definicoes)
            foreach (var evento in missao.conclusao.eventos)
            {
                if (evento.tipo != MissoesClothingStore.ExercicioEncerrado) continue;
                string alvo = evento.alvo;
                var partes = alvo.Split('/');
                string id = $"action.exercise.{partes[1]}.{partes[2]}.event";
                acoes[id] = () =>
                {
                    Evento(MissoesClothingStore.ExercicioEncerrado, alvo);
                    return Task.CompletedTask;
                };
            }

            // Reaplica os gatilhos na ordem do manifesto. A prova pode já ter
            // ocorrido durante uma fala, antes da barreira de feedback.
            foreach (var passo in passos)
            {
                string id = (string)passo["step_id"];
                if (id == "clothing.fitting.open" && roupaExperimentada)
                    Evento(MissoesClothingStore.RoupaExperimentada, NpcKey);
                else if (id.StartsWith("action.exercise.", StringComparison.Ordinal) && (bool?)marcos?[id] == true)
                    await acoes[id]();
            }

            revisao.IniciarCenario(Cenario);
            Barra();
            await roteiro.ExecutarEmTeste((_, texto) => PlayAudioETexto(texto), async (id, tipo, modelo) =>
            {
                bool registrado = false;
                await ApresentarExercicioLoja(tipo, modelo, correto =>
                {
                    registrado = avaliacao.RegistrarResultadoApresentado(id, correto, false, ultimaFraseDita);
                    if (registrado) Barra();
                }, token, painel => painel.ConfigurarCheckpointDinamico(piloto, id, "normal", token));
                if (!registrado) throw new InvalidOperationException("Exercício terminou sem resultado: " + id);
            }, acoes, token, cursor, async id =>
            {
                if (id == piloto.EtapaRevisao)
                {
                    await piloto.ContinuarTrilha(token);
                    return;
                }
                if ((string)piloto.Estado?["snapshot"]?["cursor"] == id)
                    await piloto.Registrar(new Newtonsoft.Json.Linq.JObject { ["kind"] = "advance", ["step_id"] = id }, token);
            });
        }
        catch (Exception erro) when (!retomada && erro is not OperationCanceledException)
        {
            CheckpointJogo.DiagnosticarFalha("Clothing Store dynamic pilot", erro, this);
            throw new OperationCanceledException("Atendimento interrompido.", erro);
        }
        finally
        {
            if (this != null && SessaoCenario.Atual.Permite(Cenario, visita) && CheckpointJogo.Instance == null)
            {
                if (modalLegenda != null) modalLegenda.SetActive(false);
                if (textoPularDialogo != null) textoPularDialogo.gameObject.SetActive(false);
                if (modalExercicio != null) modalExercicio.Fechar();
                GameProgress.EstaEmDialogo = false;
                LiberarControlePlayer();
            }
        }
    }
#endif

    protected override async Task IniciarInteracao()
    {
#if UNITY_EDITOR
        if (CheckpointDinamicoEditor.Ativo is { Loja: true } piloto)
        {
            await ExecutarPilotoLoja(piloto, retomada: false);
            return;
        }
#endif
        bool dialogoAnterior = GameProgress.EstaEmDialogo;
        GameProgress.EstaEmDialogo = true;
        nivelAtual = DadosJogador.nivelUsuario;

        try
        {
            if (VisitaAtual != 0)
                ultimaVisitaComInteracao = VisitaAtual;
            InicializarConteudosPorNivel();
            catalogoExercicios = await ExerciseManager.Instance.LoadForNpcAsync(NpcKey, nivelAtual);
            if (!catalogoExercicios.Success)
                Debug.LogWarning("ClothingSellerNPC: usando exercícios locais. " + catalogoExercicios.Error);
            VincularExerciciosDoBanco();
            roupaExperimentada = false;

            await ExecutarRoteiro(CriarRoteiro(SessaoCenario.Atual.Versao));
        }
        catch (InvalidOperationException e)
        {
            Debug.LogError($"Clothing Store: {e.Message}", this);
            return;
        }
        finally
        {
            provaDisponivel = false;
            GameProgress.EstaEmDialogo = dialogoAnterior;
            if (modalLegenda != null)
                modalLegenda.SetActive(false);

            if (textoPularDialogo != null)
                textoPularDialogo.gameObject.SetActive(false);

            LiberarControlePlayer();
        }

        if (RevisaoManager.Instance != null)
            await RevisaoManager.Instance.ExecutarRevisaoEExibirModalFinal(this);
        else
            Debug.LogError("Clothing Store: RevisaoManager não configurado.", this);
    }

    async Task<Func<Task>> IRoteiroNpcCheckpoint.PrepararRetomada(Newtonsoft.Json.Linq.JObject visita,
        int versao, System.Threading.CancellationToken token)
    {
        ValidarVisita(versao);
        AtualizarVisita();
        nivelAtual = SessaoCenario.Atual.Nivel;
        cumprimento = RoteiroNpcCheckpoint.SaudacaoSalva(visita);
        InicializarConteudosPorNivel();
        var roteiro = CriarRoteiro(versao);
        var cursor = roteiro.ValidarComRoteiroAnterior(visita, () => CriarRoteiro(versao, formatoAnterior: true),
            "action.fitting.wait", DestinosRoteiroAnterior(nivelAtual));
        if (cursor.Situacao.Length > 2 || (cursor.Situacao.Length == 2
            && cursor.Situacao[1] != "fitting.ready" && cursor.Situacao[1] != "fitting.done"))
            throw new System.IO.InvalidDataException("Estado do provador inválido.");
        if (cursor.Situacao.Contains("fitting.ready") && (provador == null || !provador.Preparar(nivelAtual)))
            throw new System.IO.InvalidDataException("O provador do checkpoint precisa estar configurado para a retomada.");

        catalogoExercicios = await ExerciseManager.Instance.LoadForNpcAsync(NpcKey, nivelAtual, token);
        token.ThrowIfCancellationRequested();
        ValidarVisita(versao);
        if (!catalogoExercicios.Success)
            throw new System.IO.InvalidDataException("O catálogo da Clothing Store está indisponível para a retomada.");
        VincularExerciciosDoBanco();

        return async () =>
        {
            ValidarVisita(versao);
            ultimaVisitaComInteracao = VisitaAtual;
            interacaoConcluida = true;
            roupaExperimentada = cursor.Situacao.Contains("fitting.done");
            provaDisponivel = false;
            ultimaFraseDita = "";
            GameProgress.EstaEmDialogo = true;
            TravarControlePlayer();
            try
            {
                if (cursor.Situacao.Contains("fitting.ready"))
                    AbrirProvador();
                await ExecutarRoteiro(roteiro, cursor.Indice);
            }
            finally
            {
                if (SessaoCenario.Atual.Permite(Cenario, versao))
                {
                    provaDisponivel = false;
                    GameProgress.EstaEmDialogo = false;
                    if (modalLegenda != null) modalLegenda.SetActive(false);
                    if (textoPularDialogo != null) textoPularDialogo.gameObject.SetActive(false);
                    LiberarControlePlayer();
                }
            }

            if (SessaoCenario.Atual.Permite(Cenario, versao) && RevisaoManager.Instance != null)
                await RevisaoManager.Instance.ExecutarRevisaoEExibirModalFinal(this);
        };
    }

    private RoteiroNpcCheckpoint roteiroAtual;

    private static int[] DestinosRoteiroAnterior(string nivel) => nivel switch
    {
        "A1" => new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 13, 14, 15, 16, 17, 18, 20 },
        "A1-A2" => new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 13, 13, 14, 16, 16, 18, 18, 20 },
        "A2" => new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 16, 16, 17, 18, 19, 20, 21, 22, 23, 24 },
        "A2-B1" => new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 15, 16, 18, 18, 18, 20, 20, 22, 22, 24, 24, 26 },
        "B1" => new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 19, 20, 21, 22, 22, 23, 24, 25, 26, 27, 28, 29 },
        _ => throw new System.IO.InvalidDataException("Nível sem roteiro anterior da Clothing Store.")
    };

    private async Task ExecutarRoteiro(RoteiroNpcCheckpoint roteiro, int inicio = 0)
    {
        roteiroAtual = roteiro;
        try { await roteiro.Executar(inicio); }
        finally { if (roteiroAtual == roteiro) roteiroAtual = null; }
    }

    internal RoteiroNpcCheckpoint DescreverRoteiro(string nivel)
    {
        var conteudo = new ConteudoRoteiro();
        InicializarConteudosPorNivel(conteudo, nivel);
        return CriarRoteiro(0, conteudo, nivel);
    }

    private RoteiroNpcCheckpoint CriarRoteiro(int visita, ConteudoRoteiro descricao = null,
        string nivelDescricao = null, bool formatoAnterior = false)
    {
        string nivelAtual = nivelDescricao ?? this.nivelAtual;
        var dialogoAtual = descricao?.Falas ?? this.dialogoAtual;
        var exerciciosCompletarFrase = descricao?.exerciciosCompletarFrase ?? this.exerciciosCompletarFrase;
        var exerciciosCriarFrases = descricao?.exerciciosCriarFrases ?? this.exerciciosCriarFrases;
        var exerciciosSpeaking = descricao?.exerciciosSpeaking ?? this.exerciciosSpeaking;
        var exerciciosAlternativas = descricao?.exerciciosAlternativas ?? this.exerciciosAlternativas;
        var exerciciosWriting = descricao?.exerciciosWriting ?? this.exerciciosWriting;
        var exerciciosAssociacao = descricao?.exerciciosAssociacao ?? this.exerciciosAssociacao;

        var roteiro = new RoteiroNpcCheckpoint(this, visita, () =>
        {
            string saudacao = RoteiroNpcCheckpoint.ChaveSaudacao(cumprimento);
            if (saudacao == null)
                return null;
            if (roupaExperimentada)
                return new[] { saudacao, "fitting.done" };
            return provaDisponivel ? new[] { saudacao, "fitting.ready" } : new[] { saudacao };
        });
        void Fala(int indice) => roteiro.Fala(dialogoAtual[indice], () => PlayAudioETexto(indice));
        void Exercicio(string ponto, int ordem, ExercicioBase fallback) =>
            roteiro.Exercicio(ponto, ordem, () => AbrirExercicioDoPonto(ponto, ordem, fallback), modelo: fallback);
        void Abrir() => roteiro.Acao("fitting.open", () => { AbrirProvador(); return Task.CompletedTask; });
        int indiceProva = -1;
        void Aguardar()
        {
            indiceProva = roteiro.QuantidadeEtapas;
            roteiro.Acao("fitting.wait", AguardarProvaSeNecessario);
        }

        switch (nivelAtual)
        {
            case "A1":
                Fala(0);
                Exercicio("shopping_request", 1, exerciciosSpeaking[0]);
                Fala(1);
                Exercicio("size_choice", 1, exerciciosAlternativas[0]);
                Fala(2);
                Exercicio("color_choice", 1, exerciciosWriting[0]);
                Fala(3);
                Fala(4);
                Exercicio("fitting", 1, exerciciosSpeaking[1]);
                Abrir();
                Fala(5);
                if (!formatoAnterior) Aguardar();
                Exercicio("fit_feedback", 1, exerciciosSpeaking[2]);
                if (formatoAnterior) Aguardar();
                Fala(6);
                Fala(7);
                Exercicio("purchase", 1, exerciciosCriarFrases[0]);
                Fala(8);
                Exercicio("bag_choice", 1, exerciciosSpeaking[3]);
                if (!formatoAnterior) Fala(9);
                Exercicio("clothing_vocabulary", 1, exerciciosAssociacao[0]);
                break;
            case "A2":
                Fala(0);
                Exercicio("shopping_request", 1, exerciciosCriarFrases[0]);
                Fala(1);
                Exercicio("style_preference", 1, exerciciosSpeaking[0]);
                Fala(2);
                Exercicio("color_choice", 1, exerciciosSpeaking[1]);
                Fala(3);
                Exercicio("size_choice", 1, exerciciosAlternativas[0]);
                Fala(4);
                Exercicio("price", 1, exerciciosAlternativas[1]);
                Exercicio("fitting", 1, exerciciosSpeaking[2]);
                Abrir();
                Fala(5);
                Fala(6);
                if (!formatoAnterior) Aguardar();
                Exercicio("fit_feedback", 1, exerciciosWriting[0]);
                if (formatoAnterior) Aguardar();
                Fala(7);
                Exercicio("fit_feedback", 2, exerciciosCompletarFrase[0]);
                Fala(8);
                Exercicio("purchase", 1, exerciciosSpeaking[3]);
                Fala(9);
                Exercicio("payment", 1, exerciciosAlternativas[2]);
                Fala(10);
                Exercicio("clothing_vocabulary", 1, exerciciosAssociacao[0]);
                break;
            case "B1":
                Fala(0);
                Exercicio("shopping_request", 1, exerciciosSpeaking[0]);
                Fala(1);
                Exercicio("style_preference", 1, exerciciosSpeaking[1]);
                Fala(2);
                Exercicio("product_recommendation", 1, exerciciosAlternativas[0]);
                Exercicio("garment_care", 1, exerciciosWriting[0]);
                Fala(3);
                Exercicio("garment_care", 2, exerciciosAlternativas[1]);
                Fala(4);
                Exercicio("price", 1, exerciciosSpeaking[2]);
                Fala(5);
                Exercicio("purchase", 1, exerciciosCriarFrases[0]);
                Fala(6);
                Exercicio("fitting", 1, exerciciosSpeaking[3]);
                Abrir();
                Fala(7);
                if (!formatoAnterior) Aguardar();
                Exercicio("fit_feedback", 1, exerciciosSpeaking[4]);
                Fala(8);
                Fala(9);
                Exercicio("fit_feedback", 2, exerciciosCompletarFrase[0]);
                if (formatoAnterior) Aguardar();
                Fala(10);
                Exercicio("purchase", 2, exerciciosSpeaking[5]);
                Fala(11);
                Exercicio("price", 2, exerciciosSpeaking[6]);
                Exercicio("payment", 1, exerciciosAlternativas[2]);
                Fala(12);
                Exercicio("clothing_vocabulary", 1, exerciciosAssociacao[0]);
                break;
            case "A1-A2":
                Fala(0);
                Exercicio("shopping_request", 1, exerciciosAlternativas[0]);
                Fala(1);
                Exercicio("style_preference", 1, exerciciosAlternativas[1]);
                Fala(2);
                Exercicio("size_choice", 1, exerciciosWriting[0]);
                Fala(3);
                Exercicio("fitting", 1, exerciciosSpeaking[0]);
                Abrir();
                Fala(4);
                if (!formatoAnterior) Aguardar();
                Exercicio("fit_feedback", 1, exerciciosCompletarFrase[0]);
                Exercicio("fit_feedback", 2, exerciciosCriarFrases[0]);
                if (formatoAnterior) Aguardar();
                Fala(5);
                if (!formatoAnterior) Fala(6);
                Exercicio("purchase", 1, exerciciosSpeaking[1]);
                Fala(formatoAnterior ? 6 : 7);
                Exercicio("payment", 1, exerciciosAlternativas[2]);
                Fala(formatoAnterior ? 7 : 8);
                Exercicio("clothing_vocabulary", 1, exerciciosAssociacao[0]);
                break;
            case "A2-B1":
                Fala(0);
                Exercicio("shopping_request", 1, exerciciosSpeaking[0]);
                Fala(1);
                Exercicio("style_preference", 1, exerciciosSpeaking[1]);
                Fala(2);
                Exercicio("product_recommendation", 1, exerciciosAlternativas[0]);
                Exercicio("garment_care", 1, exerciciosWriting[0]);
                Fala(3);
                Exercicio("garment_care", 2, exerciciosAlternativas[1]);
                Fala(4);
                Exercicio("price", 1, exerciciosSpeaking[2]);
                Fala(5);
                if (!formatoAnterior) Fala(6);
                Exercicio("fitting", 1, exerciciosSpeaking[3]);
                Abrir();
                Fala(formatoAnterior ? 6 : 7);
                if (!formatoAnterior) Aguardar();
                Exercicio("fit_feedback", 1, exerciciosSpeaking[4]);
                if (formatoAnterior)
                {
                    Aguardar();
                    Fala(7);
                }
                else
                    Fala(8);
                Exercicio("fit_feedback", 2, exerciciosCompletarFrase[0]);
                Fala(formatoAnterior ? 8 : 9);
                Exercicio("purchase", 1, exerciciosAlternativas[2]);
                Fala(formatoAnterior ? 9 : 10);
                Exercicio("payment", 1, exerciciosSpeaking[5]);
                Fala(formatoAnterior ? 10 : 11);
                Exercicio("clothing_vocabulary", 1, exerciciosAssociacao[0]);
                break;
        }
        // Nos checkpoints anteriores, o jogador podia ter um resultado de feedback com a prova ainda pendente.
        if (!formatoAnterior && indiceProva >= 0)
            roteiro.AntesDaEtapa = indice => indice > indiceProva && !roupaExperimentada
                ? AguardarProvaSeNecessario() : Task.CompletedTask;
        return roteiro;
    }

    private void VincularExerciciosDoBanco()
    {
        alvosExerciciosDoBanco.Clear();
        foreach (var ponto in catalogoExercicios.ByPoint)
        {
            foreach (ExerciseCatalogItem item in ponto.Value)
            {
                ExercicioBase exercicio = item.Exercise;
                if (exercicio.idExercise > 0 && exercicio.nivelBanco == nivelAtual
                    && exercicio.pointKey == ponto.Key && exercicio.ordemBanco > 0)
                {
                    alvosExerciciosDoBanco[exercicio.idExercise] =
                        MissoesClothingStore.AlvoExercicio(ponto.Key, exercicio.ordemBanco);
                }
            }
        }
    }

    private async Task AbrirExercicioDoPonto(string pointKey, int ordem, ExercicioBase fallback)
    {
        int visita = SessaoCenario.Atual.Versao;
        if (pointKey == "clothing_vocabulary")
            CheckpointJogo.Instance?.CapturarAssociacaoFinal(this, pointKey, ordem);
        CheckpointJogo.IdentificarFallback(fallback, pointKey, ordem, nivelAtual);
        TipoExercicio tipo = ObterTipoExercicio(fallback);
        bool? speakingLivre = (fallback as ExercicioSpeaking)?.modoLivre;
        ExerciseCatalogItem item = catalogoExercicios?.Find(pointKey, nivelAtual, ordem, tipo, speakingLivre);
        string alvo;
        if (item != null)
        {
            await AbrirExercicio(item.Tipo, item.Exercise);
            if (!alvosExerciciosDoBanco.TryGetValue(item.Exercise.idExercise, out alvo))
            {
                Debug.LogWarning($"ClothingSellerNPC: exercício {item.Exercise.idExercise} sem vínculo de missão.");
                return;
            }
        }
        else
        {
            Debug.LogWarning($"ClothingSellerNPC: usando exercício local em {nivelAtual}/{pointKey}/{ordem}.");
            await AbrirExercicio(tipo, fallback);
            alvo = MissoesClothingStore.AlvoExercicio(pointKey, ordem);
        }

        ValidarVisita(visita);
        MissionManager.Instance?.RegistrarEventoClothingStore(MissoesClothingStore.ExercicioEncerrado, alvo);
    }

    private void AbrirProvador()
    {
        if (provador == null || !provador.Preparar(nivelAtual))
            throw new InvalidOperationException($"Provador indisponível em {nivelAtual}. Configure o componente, as peças, o canvas de transição e a origem da interação.");
        provaDisponivel = true;
    }

    private async Task AguardarProvaSeNecessario()
    {
        if (roupaExperimentada)
            return;
        if (!provaDisponivel)
            throw new InvalidOperationException("A prova de roupa precisa estar disponível para continuar.");

        CursorLockMode cursorAnterior = Cursor.lockState;
        bool cursorVisivel = Cursor.visible;
        int visita = SessaoCenario.Atual.Versao;
        try
        {
            DefinirCursorDesktop(true);
            if (await provador.AguardarEscolha(false, () => ValidarVisita(visita)))
                await ExperimentarRoupa();
            ValidarVisita(visita);
            if (!roupaExperimentada)
                throw new InvalidOperationException("A prova de roupa não foi concluída.");
        }
        finally
        {
            if (!ModoVR && SessaoCenario.Atual.Permite(Cenario, visita))
            {
                Cursor.lockState = cursorAnterior;
                Cursor.visible = cursorVisivel;
            }
        }
    }

    private async Task ExperimentarRoupa()
    {
        int visita = SessaoCenario.Atual.Versao;
        if (!await provador.Experimentar())
            return;
        ValidarVisita(visita);

        provaDisponivel = false;
        roupaExperimentada = true;
#if UNITY_EDITOR
        if (CheckpointDinamicoEditor.Ativo is { Loja: true } piloto)
        {
            string cursor = (string)piloto.Estado?["snapshot"]?["cursor"];
            await piloto.Registrar(new Newtonsoft.Json.Linq.JObject
            {
                ["kind"] = "fitting_complete", ["step_id"] = cursor
            }, piloto.Token);
        }
#endif
        MissionManager.Instance?.RegistrarEventoClothingStore(MissoesClothingStore.RoupaExperimentada, NpcKey);
        roteiroAtual?.AtualizarCursor();
        await provador.AguardarLiberacaoDoClique();
    }

    private async Task AguardarAvancoNaLoja()
    {
        int visita = SessaoCenario.Atual.Versao;
        if (provaDisponivel)
        {
            DefinirCursorDesktop(true);
            if (!await provador.AguardarEscolha(true, () => ValidarVisita(visita)))
                return;

            await ExperimentarRoupa();
            ValidarVisita(visita);
        }

        await AguardarAvancoDialogo();
    }

    public Task AbrirExercicio(TipoExercicio tipo, ExercicioBase ex) => ApresentarExercicioLoja(tipo, ex);

    private async Task ApresentarExercicioLoja(TipoExercicio tipo, ExercicioBase ex,
        Action<bool?> resultado = null, System.Threading.CancellationToken token = default,
        Action<ModalExercicio> configurar = null)
    {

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
                throw new OperationCanceledException("Exercício fechado antes do resultado.");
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
            nomeExibicaoLegenda, ultimaFraseDita, modalLegenda, textoPularDialogo, avancar: AguardarAvancoNaLoja);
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
