using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

public sealed class RoteiroDinamicoTests
{
    [TestCase("scenario_result", 2, true)]
    [TestCase("scenario_intro", 2, false)]
    [TestCase("progression_result", 2, false)]
    [TestCase("scenario_result", 1, false)]
    public void SomenteResultadoDinamicoSegueDiretoParaProgressao(string fase, int formato, bool esperado)
    {
        var checkpoint = typeof(VisitorCenterNPC).Assembly.GetType("CheckpointJogo", throwOnError: true);
        var metodo = checkpoint.GetMethod("EhResultadoDinamico", BindingFlags.Static | BindingFlags.NonPublic);
        var visita = new JObject { ["script_format"] = formato };
        Assert.That(metodo.Invoke(null, new object[] { fase, visita }), Is.EqualTo(esperado));
    }

    [Test]
    public void OrdenacaoDinamicaEmbaralhaCopiaSemAlterarGabarito()
    {
        var exercicio = new ExercicioBlocos
        {
            blocosPalavras = new List<string> { "I", "want", "to", "walk", "to", "museum" },
            respostaCorreta = "I want to walk"
        };
        var preparar = typeof(BlocosUI).GetMethod("PrepararPalavras", BindingFlags.Static | BindingFlags.NonPublic);
        var original = exercicio.blocosPalavras.ToArray();
        var sorteadas = (string[])preparar.Invoke(null, new object[] { exercicio, true });
        Assert.That(sorteadas, Is.EquivalentTo(original));
        Assert.That(sorteadas, Is.Not.EqualTo(original));
        Assert.That(exercicio.blocosPalavras, Is.EqualTo(original));
        Assert.That(exercicio.respostaCorreta, Is.EqualTo("I want to walk"));
        Assert.That(preparar.Invoke(null, new object[] { exercicio, false }), Is.EqualTo(original));
    }

    [Test]
    public void RetomadaSoFinalizaRevisaoComTodosOsResultadosEPendenciasResolvidas()
    {
        var tipo = typeof(VisitorCenterNPC).Assembly.GetType("CheckpointDinamicoEditor", throwOnError: true);
        var pronto = tipo.GetMethod("RevisaoProntaParaFinalizar", BindingFlags.Static | BindingFlags.NonPublic);
        var snapshot = JObject.Parse(@"{
          ""cursor"": ""visitor.review"",
          ""planned"": 1,
          ""results"": { ""visitor.arrival_association"": ""failed"" },
          ""review"": [""visitor.arrival_association""],
          ""review_done"": [""visitor.arrival_association""],
          ""missions"": { ""conversation"": true, ""park_released"": true, ""park_arrived"": true, ""park_completed"": true }
        }");
        bool Pronto() => (bool)pronto.Invoke(null, new object[] { snapshot });
        Assert.That(Pronto(), Is.True);
        snapshot["review_done"] = new JArray();
        Assert.That(Pronto(), Is.False);
        snapshot["review_done"] = snapshot["review"].DeepClone();
        snapshot["missions"]["park_completed"] = false;
        Assert.That(Pronto(), Is.False);
        snapshot["missions"]["park_completed"] = true;
        snapshot["cursor"] = JValue.CreateNull();
        Assert.That(Pronto(), Is.False, "O avanço já persistido não deve ser repetido.");
    }

    [Test]
    public void FilaDinamicaMantemOrdemERecuperaDoBackup()
    {
        const BindingFlags interno = BindingFlags.Instance | BindingFlags.NonPublic;
        var assembly = typeof(ExercicioBase).Assembly;
        var tipoArquivo = assembly.GetType("CheckpointLocal", throwOnError: true);
        var tipoDispositivo = assembly.GetType("CheckpointDispositivo", throwOnError: true);
        string raiz = Path.Combine(Path.GetTempPath(), "tcc-checkpoint-" + Guid.NewGuid().ToString("N"));
        try
        {
            var disco = Activator.CreateInstance(tipoArquivo, interno, null, new object[] { raiz, 14, "fixture" }, null);
            var dispositivo = Activator.CreateInstance(tipoDispositivo, nonPublic: true);
            var fila = new JArray(new JObject { ["kind"] = "advance" }, new JObject { ["kind"] = "attempt" });
            foreach (var (campo, valor) in new (string, object)[]
            {
                ("Conta", 14), ("Ambiente", "fixture"), ("Vinculo", new string('a', 64)),
                ("Revisao", 34L), ("EventosDinamicos", fila)
            })
                tipoDispositivo.GetField(campo).SetValue(dispositivo, valor);
            string Serializar() => Newtonsoft.Json.JsonConvert.SerializeObject(dispositivo);
            var gravar = tipoArquivo.GetMethod("Gravar", interno);
            var ler = tipoArquivo.GetMethod("Ler", interno, null, Type.EmptyTypes, null);
            Assert.That(gravar.Invoke(disco, new object[] { Serializar(), 1L }), Is.True);
            fila.RemoveAt(0);
            Assert.That(gravar.Invoke(disco, new object[] { Serializar(), 2L }), Is.True);
            string principal = Directory.GetFiles(raiz, "14.json", SearchOption.AllDirectories).Single();
            File.WriteAllText(principal, "incompleto");

            var restaurado = ler.Invoke(disco, null);
            var recuperados = (JArray)tipoDispositivo.GetField("EventosDinamicos").GetValue(restaurado);
            Assert.That(recuperados.Select(item => (string)item["kind"]), Is.EqualTo(new[] { "advance", "attempt" }));
        }
        finally
        {
            if (Directory.Exists(raiz)) Directory.Delete(raiz, recursive: true);
        }
    }

    [Test]
    public void AlternativasOcultamEReativamQuartoBotaoEntreAberturas()
    {
        var painel = new UnityEngine.GameObject("Alternativas");
        try
        {
            var ui = painel.AddComponent<AlternativasUI>();
            ui.botoes = Enumerable.Range(0, 4).Select(i =>
            {
                var objeto = new UnityEngine.GameObject($"Option {i}", typeof(UnityEngine.RectTransform),
                    typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                objeto.transform.SetParent(painel.transform);
                var rotulo = new UnityEngine.GameObject("Label", typeof(TMPro.TextMeshProUGUI));
                rotulo.transform.SetParent(objeto.transform);
                return objeto.GetComponent<UnityEngine.UI.Button>();
            }).ToArray();

            ExercicioAlternativas Montar(int quantidade) => new ExercicioAlternativas
            {
                alternativas = Enumerable.Range(1, quantidade).Select(i => $"Option {i}").ToList(),
                alternativaCorreta = quantidade - 1
            };

            ui.Setup(Montar(4));
            ui.botoes[3].onClick.Invoke();
            Assert.That(ui.EstaCorreto(), Is.True);
            ui.Setup(Montar(3));
            ui.LiberarAlternativas();
            Assert.That(ui.botoes[3].gameObject.activeSelf, Is.False);
            Assert.That(ui.botoes[3].interactable, Is.False);
            ui.botoes[3].onClick.Invoke();
            Assert.That(ui.Respondeu(), Is.False);
            ui.botoes[2].onClick.Invoke();
            Assert.That(ui.EstaCorreto(), Is.True);
            ui.Setup(Montar(4));
            Assert.That(ui.botoes[3].gameObject.activeSelf, Is.True);
            Assert.That(ui.botoes[3].interactable, Is.True);
            ui.botoes[3].onClick.Invoke();
            Assert.That(ui.EstaCorreto(), Is.True);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(painel);
        }
    }

    [Test]
    public async Task RetomadaSoEncerraInteracaoAposConcluirAtendimento()
    {
        const BindingFlags interno = BindingFlags.Instance | BindingFlags.NonPublic;
        var tipoSessao = typeof(InteracaoNPC).Assembly.GetType("SessaoCenario", throwOnError: true);
        var sessao = tipoSessao.GetField("Atual", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var encerrar = tipoSessao.GetMethod("Encerrar", interno);
        var objeto = new UnityEngine.GameObject("Visitor Center NPC");
        try
        {
            encerrar.Invoke(sessao, null);
            int visita = (int)tipoSessao.GetMethod("Preparar", interno)
                .Invoke(sessao, new object[] { "Visitor Center", "A1" });
            Assert.That(tipoSessao.GetMethod("Iniciar", interno).Invoke(sessao, new object[] { visita }), Is.True);
            var npc = objeto.AddComponent<VisitorCenterNPC>();
            var executar = typeof(InteracaoNPC).GetMethod("ExecutarRoteiroRetomado", interno);
            var visitaNpc = typeof(InteracaoNPC).GetField("visitaInteracao", interno);
            var interacaoConcluida = typeof(InteracaoNPC).GetField("interacaoConcluida", interno);
            Task Retomar(bool concluido) => (Task)executar.Invoke(npc,
                new object[] { visita, (Func<Task>)(() =>
                {
                    Assert.That(visitaNpc.GetValue(npc), Is.EqualTo(visita));
                    return Task.CompletedTask;
                }), (Func<bool>)(() => concluido) });

            await Retomar(false);
            Assert.That(interacaoConcluida.GetValue(npc), Is.False);
            await Retomar(true);
            Assert.That(interacaoConcluida.GetValue(npc), Is.True);
        }
        finally
        {
            encerrar.Invoke(sessao, null);
            UnityEngine.Object.DestroyImmediate(objeto);
        }
    }

    private static readonly string[] Acoes =
    {
        "action.conversation.finished", "visitor.park.release", "visitor.park.arrive",
        "visitor.park.dwell", "visitor.review"
    };

    private static Type Executor => typeof(ExercicioBase).Assembly.GetType("RoteiroDinamico", throwOnError: true);

    private static JObject Etapa(string id, string tipo) =>
        new JObject { ["step_id"] = id, ["kind"] = tipo, ["npc"] = "visitor_center_npc" };

    private static JObject Fala(string id, string texto)
    {
        var etapa = Etapa(id, "line");
        etapa["text"] = texto;
        return etapa;
    }

    private static JObject Exercicio(string etapaId, int id, string ponto, string tipo)
    {
        var etapa = Etapa(etapaId, "exercise");
        etapa["exercise"] = new JObject
        {
            ["id"] = id, ["id_cenario"] = 6, ["nivel"] = "A1", ["ordem"] = 1, ["point_key"] = ponto,
            ["enunciado"] = "Example prompt", ["tipo"] = new JObject { ["nome"] = tipo },
            ["association_pairs"] = new JArray(new JObject { ["portugues"] = "parque", ["ingles"] = "park" })
        };
        return etapa;
    }

    private static JObject Manifesto() => new JObject
    {
        ["execution_format"] = 2, ["scenario_id"] = 6, ["level"] = "A1",
        ["steps"] = new JArray(
            Fala("hello", "Hello."), Exercicio("task.first", 2, "first", "Writing"),
            Fala("extra", "Of course."), Exercicio("task.second", 3, "second", "Writing"),
            Fala("visitor.directions", "Turn right. Go straight. Turn left. At the end of the block, turn right."),
            Etapa(Acoes[0], "action"), Etapa(Acoes[1], "action"), Etapa(Acoes[2], "action"), Etapa(Acoes[3], "action"),
            Exercicio("visitor.arrival_association", 1, "arrival_vocabulary", "Association"), Etapa(Acoes[4], "action"))
    };

    private static object Compilar(JObject manifesto) => Executor.GetMethod("ParaTesteVisitorA1",
        BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { manifesto, null });

    private static Task Executar(object roteiro, List<string> eventos, Dictionary<string, Func<Task>> acoes,
        CancellationToken token = default, string cursor = null, Func<string, Task> confirmar = null)
    {
        Task Falar(string id, string texto)
        {
            Assert.That(texto, Is.Not.Empty);
            eventos.Add(id);
            return Task.CompletedTask;
        }
        Task Exercitar(string id, TipoExercicio tipo, ExercicioBase modelo)
        {
            Assert.That(modelo.idExercise, Is.GreaterThanOrEqualTo(0));
            Assert.That(modelo.nivelBanco, Is.EqualTo("A1"));
            if (id == "visitor.arrival_association")
            {
                Assert.That(tipo, Is.EqualTo(TipoExercicio.Associacao));
                Assert.That(((ExercicioAssociacao)modelo).associacaoCorreta.Count, Is.EqualTo(1));
            }
            eventos.Add(id);
            return Task.CompletedTask;
        }
        return (Task)Executor.GetMethod("ExecutarEmTeste", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(
            roteiro, new object[] { (Func<string, string, Task>)Falar,
                (Func<string, TipoExercicio, ExercicioBase, Task>)Exercitar, acoes, token, cursor, confirmar });
    }

    private static Dictionary<string, Func<Task>> Handlers(List<string> eventos)
    {
        var handlers = new Dictionary<string, Func<Task>>();
        foreach (string acao in Acoes)
            handlers.Add(acao, () => { eventos.Add(acao); return Task.CompletedTask; });
        return handlers;
    }

    [Test]
    public async Task MontaFalasEExerciciosPelaOrdemDoManifesto()
    {
        var manifesto = Manifesto();
        var etapas = (JArray)manifesto["steps"];
        etapas.RemoveAt(2);
        etapas.RemoveAt(1);
        var movida = etapas[1];
        movida.Remove();
        etapas.Insert(0, movida);
        etapas.Insert(1, Fala("new.line", "Welcome."));
        etapas.Insert(2, Exercicio("task.new", 4, "new", "Writing"));
        var eventos = new List<string>();

        await Executar(Compilar(manifesto), eventos, Handlers(eventos));

        Assert.That(eventos, Is.EqualTo(new[]
        {
            "task.second", "new.line", "task.new", "hello", "visitor.directions",
            "action.conversation.finished", "visitor.park.release", "visitor.park.arrive",
            "visitor.park.dwell", "visitor.arrival_association", "visitor.review"
        }));
    }

    [TestCase("arrival")]
    [TestCase("dwell")]
    public async Task EsperaConfirmacaoFisicaAntesDaAssociacaoERevisao(string barreira)
    {
        var eventos = new List<string>();
        var acoes = Handlers(eventos);
        var espera = new TaskCompletionSource<bool>();
        string acao = barreira == "arrival" ? Acoes[2] : Acoes[3];
        acoes[acao] = () => { eventos.Add(acao); return espera.Task; };

        var execucao = Executar(Compilar(Manifesto()), eventos, acoes);
        Assert.That(execucao.IsCompleted, Is.False);
        Assert.That(eventos[eventos.Count - 1], Is.EqualTo(acao));
        Assert.That(eventos, Does.Not.Contain("visitor.arrival_association"));
        espera.SetResult(true);
        await execucao;
        Assert.That(eventos[eventos.Count - 1], Is.EqualTo("visitor.review"));
    }

    [Test]
    public void RetomadaPreservaCursorEParaSeOCheckpointNaoConfirmar()
    {
        var eventos = new List<string>();
        var roteiro = Compilar(Manifesto());
        Assert.ThrowsAsync<IOException>(() => Executar(roteiro, eventos, Handlers(eventos),
            cursor: "visitor.park.dwell", confirmar: _ => throw new IOException("offline")));
        Assert.That(eventos, Is.EqualTo(new[] { "visitor.park.dwell" }));
    }

    [TestCase(4)]
    [TestCase(5)]
    [TestCase(6)]
    [TestCase(7)]
    [TestCase(8)]
    [TestCase(9)]
    [TestCase(10)]
    public void RejeitaRemocaoDeCadaEtapaProtegida(int indice)
    {
        var manifesto = Manifesto();
        ((JArray)manifesto["steps"]).RemoveAt(indice);
        Rejeitar(manifesto);
    }

    [Test]
    public void RejeitaAcoesArbitrariasDependenciasEConteudoInvalido()
    {
        foreach (Action<JArray> alterar in new Action<JArray>[]
        {
            etapas => { var chegada = etapas[7]; chegada.Remove(); etapas.Insert(8, chegada); },
            etapas => etapas.Insert(0, Etapa("unapproved.action", "action")),
            etapas => etapas.Insert(7, Fala("late.line", "Late.")),
            etapas => etapas[4]["text"] = "The park is somewhere.",
            etapas => etapas[5]["args"] = new JObject(),
            etapas => etapas[9]["exercise"]["tipo"]["nome"] = "Writing",
            etapas => etapas[9]["exercise"]["association_pairs"] = new JArray(),
            etapas => etapas[9]["exercise"]["point_key"] = "different",
            etapas => etapas[3]["exercise"]["id"] = 0,
            etapas => etapas[3]["exercise"]["id"] = "2",
            etapas => etapas[0]["npc"] = "shelf_npc",
            etapas => etapas[1]["step_id"] = "hello",
        })
        {
            var manifesto = Manifesto();
            alterar((JArray)manifesto["steps"]);
            Rejeitar(manifesto);
        }
    }

    [Test]
    public void FormatoDoPilotoEmJogoContinuaBloqueandoFormatoDois()
    {
        var tipo = typeof(ExercicioBase).Assembly.GetType("RoteiroVersionado", throwOnError: true);
        var construir = tipo.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)[0];
        var manifesto = Manifesto();
        manifesto["missions"] = new JArray();
        var pacote = new JObject { ["version_id"] = 1, ["digest"] = new string('a', 64),
            ["manifest"] = manifesto };
        var erro = Assert.Throws<TargetInvocationException>(() =>
            construir.Invoke(new object[] { pacote, "Visitor Center", "A1", null, null }));
        Assert.That(erro.InnerException, Is.TypeOf<InvalidDataException>());
    }

    private static object Avaliacao(JObject manifesto)
    {
        var roteiro = Compilar(manifesto);
        return Invocar(roteiro, "CriarAvaliacaoEmTeste");
    }

    private static object Invocar(object alvo, string metodo, params object[] argumentos) =>
        alvo.GetType().GetMethod(metodo, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(alvo, argumentos);

    private static T Ler<T>(object alvo, string propriedade) =>
        (T)alvo.GetType().GetProperty(propriedade, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(alvo);

    private static bool Responder(object avaliacao, string id, bool correto, Guid? chave = null) =>
        (bool)Invocar(avaliacao, "RegistrarTentativa", id, chave ?? Guid.NewGuid(), correto, "contexto fixado");

    private static bool Revisar(object avaliacao, string id, bool correto, Guid? chave = null) =>
        (bool)Invocar(avaliacao, "RegistrarTentativaRevisao", id, chave ?? Guid.NewGuid(), correto);

    private static (string StepId, TipoExercicio Tipo, ExercicioBase Modelo, string Contexto)[] Fila(object avaliacao) =>
        ((IEnumerable<(string, TipoExercicio, ExercicioBase, string)>)Invocar(avaliacao, "FilaRevisao")).ToArray();

    [Test]
    public void DenominadorVemDaVisitaFixadaIncluindoAssociacao()
    {
        var manifesto = Manifesto();
        var original = Avaliacao(manifesto);
        var etapas = (JArray)manifesto["steps"];
        etapas.AddFirst(Exercicio("new.exercise", 4, "new", "Writing"));
        var expandido = Avaliacao(manifesto);
        var mover = etapas[2];
        mover.Remove();
        etapas.AddFirst(mover);
        etapas.RemoveAt(2);
        Assert.That(Ler<int>(original, "Planejados"), Is.EqualTo(3));
        Assert.That(Ler<int>(expandido, "Planejados"), Is.EqualTo(4));
        Assert.That(Ler<int>(Avaliacao(manifesto), "Planejados"), Is.EqualTo(4));
        etapas.RemoveAt(0);
        Assert.That(Ler<int>(Avaliacao(manifesto), "Planejados"), Is.EqualTo(3));
        etapas.RemoveAt(0);
        etapas.RemoveAt(0);
        etapas.RemoveAt(0);
        var somenteAssociacao = Avaliacao(manifesto);
        Assert.That(Ler<int>(somenteAssociacao, "Planejados"), Is.EqualTo(1));
        Assert.That(Responder(somenteAssociacao, "visitor.arrival_association", true), Is.True);
        Assert.That(Ler<float>(somenteAssociacao, "PercentualVisita"), Is.EqualTo(100f));
    }

    [Test]
    public void TentativasPuladasERevisaoSaoContabilizadasPorStepId()
    {
        var manifesto = Manifesto();
        var etapas = (JArray)manifesto["steps"];
        etapas[3]["exercise"] = etapas[1]["exercise"].DeepClone();
        var novo = Exercicio("task.new", 4, "new", "Speaking");
        ((JObject)novo["exercise"]).Remove("id");
        etapas.AddFirst(novo);
        var avaliacao = Avaliacao(manifesto);
        var repetida = Guid.NewGuid();
        Assert.That(Responder(avaliacao, "task.first", false, repetida), Is.True);
        Assert.That(Responder(avaliacao, "task.first", false, repetida), Is.False);
        Assert.That(Responder(avaliacao, "task.second", true, repetida), Is.False);
        Assert.That(Responder(avaliacao, "task.first", false), Is.True);
        Assert.That(Fila(avaliacao), Is.Empty);
        Assert.That(Responder(avaliacao, "task.first", false), Is.True);
        Assert.That(Responder(avaliacao, "task.first", true), Is.False);
        Assert.That(Responder(avaliacao, "task.second", true), Is.True);
        Assert.That(Responder(avaliacao, "task.new", false), Is.True);
        Assert.That(Invocar(avaliacao, "PularSpeaking", "task.new"), Is.EqualTo(true));
        Assert.That(Responder(avaliacao, "task.new", true), Is.False);
        Assert.That(Responder(avaliacao, "unknown", true), Is.False);
        Assert.That(Revisar(avaliacao, "task.first", true), Is.False);
        Assert.That(Responder(avaliacao, "visitor.arrival_association", true), Is.True);
        var pendente = Fila(avaliacao).Single();
        Assert.That(pendente.StepId, Is.EqualTo("task.first"));
        Assert.That(pendente.Modelo.idExercise, Is.EqualTo(2));
        Assert.That(pendente.Contexto, Is.EqualTo("contexto fixado"));
        pendente.Modelo.enunciado = "mutated UI copy";
        Assert.That(Fila(avaliacao).Single().Modelo.enunciado, Is.EqualTo("Example prompt"));
        Assert.That(Ler<float>(avaliacao, "PercentualVisita"), Is.EqualTo(50f));

        var tentativaRevisao = Guid.NewGuid();
        Assert.That(Revisar(avaliacao, "task.first", false, tentativaRevisao), Is.True);
        Assert.That(Revisar(avaliacao, "task.first", true, tentativaRevisao), Is.False);
        Assert.That(Revisar(avaliacao, "task.first", true), Is.True);
        Assert.That(Revisar(avaliacao, "task.first", true), Is.False);
        Assert.That(Revisar(avaliacao, "task.new", true), Is.False);
        Assert.That(Fila(avaliacao), Is.Empty);
        Assert.That(Ler<int>(avaliacao, "Planejados"), Is.EqualTo(4));
        Assert.That(Ler<int>(avaliacao, "Respondidos"), Is.EqualTo(3));
        Assert.That(Ler<int>(avaliacao, "Incorretos"), Is.EqualTo(1));
        Assert.That(Ler<int>(avaliacao, "Pulados"), Is.EqualTo(1));
        Assert.That(Ler<int>(avaliacao, "Recuperados"), Is.EqualTo(1));
        Assert.That(Ler<float>(avaliacao, "PercentualVisita"), Is.EqualTo(75f));
    }

    [Test]
    public void RevisaoComExercicioNovoNaoExigeIdDoCatalogo()
    {
        var manifesto = Manifesto();
        var novo = (JObject)((JArray)manifesto["steps"])[1]["exercise"];
        novo.Remove("id");
        var avaliacao = Avaliacao(manifesto);
        for (int i = 0; i < 3; i++) Assert.That(Responder(avaliacao, "task.first", false), Is.True);
        Assert.That(Fila(avaliacao).Single().Modelo.idExercise, Is.Zero);
        Responder(avaliacao, "task.second", true);
        Responder(avaliacao, "visitor.arrival_association", true);
        for (int i = 0; i < 3; i++) Assert.That(Revisar(avaliacao, "task.first", false), Is.True);
        Assert.That(Revisar(avaliacao, "task.first", true), Is.False);
        Assert.That(Fila(avaliacao), Is.Empty);
        Assert.That(Ler<int>(avaliacao, "Recuperados"), Is.Zero);
    }

    [TestCase("A1", 2)]
    [TestCase("A1-A2", 1)]
    [TestCase("A2", 2)]
    [TestCase("A2-B1", 1)]
    [TestCase("B1", 2)]
    public void AplicaOsPesosELimitesExistentes(string nivel, int cenarios)
    {
        var avaliacao = Avaliacao(Manifesto());
        Assert.That(Invocar(avaliacao, "Aproveitamento", nivel, true, 1f), Is.EqualTo(0f));
        Assert.That(Invocar(avaliacao, "Decisao", nivel, false, cenarios - 1, 1f).ToString(), Is.EqualTo("Nenhuma"));
        Responder(avaliacao, "task.first", true);
        Responder(avaliacao, "task.second", true);
        Responder(avaliacao, "visitor.arrival_association", true);
        Assert.That(Invocar(avaliacao, "Aproveitamento", nivel, false, 0f), Is.EqualTo(100f / cenarios));
        Assert.That(Invocar(avaliacao, "Aproveitamento", nivel, false, (float)(cenarios - 1)), Is.EqualTo(100f));
        Assert.That(Invocar(avaliacao, "Aproveitamento", nivel, true, 1f), Is.EqualTo(100f));
        Assert.That(Invocar(avaliacao, "Decisao", nivel, true, 0, 0f).ToString(), Is.EqualTo("Avancar"));
        Assert.That(Invocar(avaliacao, "Decisao", nivel, false, cenarios - 1, (float)(cenarios - 1)).ToString(),
            Is.EqualTo("Avancar"));
    }

    [TestCase("A1", false, 49f, "Extra")]
    [TestCase("A2", false, 49f, "Regredir")]
    [TestCase("B1", false, 50f, "Extra")]
    [TestCase("A1-A2", false, 75f, "Avancar")]
    [TestCase("A2-B1", true, 74f, "Manter")]
    [TestCase("A2-B1", true, 75f, "Avancar")]
    public void LimiaresSaoCompartilhadosComFluxoEmJogo(string nivel, bool extra, float percentual, string esperado)
    {
        var regra = typeof(GerenciadorProgressao).GetMethod("DecidirDesempenho", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.That(regra.Invoke(null, new object[] { nivel, extra, percentual }).ToString(), Is.EqualTo(esperado));
    }

    [Test]
    public void ResultadoDefinitivoDoModalIsolaRevisaoEDuplicatas()
    {
        var avaliacao = Avaliacao(Manifesto());
        bool Resultado(string id, bool? correto, bool revisao = false) =>
            (bool)Invocar(avaliacao, "RegistrarResultadoApresentado", id, correto, revisao, "fala do guia");

        Assert.That(Resultado("task.first", false), Is.True);
        Assert.That(Resultado("task.first", true), Is.False);
        Assert.That(Resultado("task.first", true, true), Is.False);
        Assert.That(Resultado("task.second", true), Is.True);
        Assert.That(Resultado("visitor.arrival_association", null), Is.False);
        Assert.That(Resultado("visitor.arrival_association", true), Is.True);
        Assert.That(Fila(avaliacao).Select(item => item.StepId), Is.EqualTo(new[] { "task.first" }));
        Assert.That(Resultado("task.first", true, true), Is.True);
        Assert.That(Resultado("task.first", true, true), Is.False);
        Assert.That(Ler<int>(avaliacao, "Planejados"), Is.EqualTo(3));
        Assert.That(Ler<int>(avaliacao, "Recuperados"), Is.EqualTo(1));
        Assert.That(Ler<bool>(avaliacao, "RevisaoConcluida"), Is.True);
    }

    [Test]
    public void RecuperaTentativasResultadosEAcertosDaRevisao()
    {
        var roteiro = Compilar(Manifesto());
        var restaurar = typeof(ExercicioBase).Assembly.GetType("AvaliacaoRoteiroDinamico")
            .GetMethod("RestaurarEmTeste", BindingFlags.Static | BindingFlags.NonPublic);
        JObject Tentativa(string id, int numero, bool certo, string fase = "normal") => new JObject
        {
            ["step_id"] = id, ["phase"] = fase, ["attempt_number"] = numero, ["correct"] = certo,
            ["attempt_id"] = Guid.NewGuid().ToString()
        };
        var salvo = new JObject
        {
            ["attempts"] = new JArray(Tentativa("task.first", 1, false), Tentativa("task.first", 2, false),
                Tentativa("task.first", 3, false), Tentativa("task.second", 1, true),
                Tentativa("task.first", 1, true, "review")),
            ["snapshot"] = new JObject
            {
                ["planned"] = 3, ["correct"] = 3,
                ["results"] = new JObject { ["task.first"] = "failed", ["task.second"] = "correct",
                    ["visitor.arrival_association"] = "correct" },
                ["review"] = new JArray("task.first"), ["review_done"] = new JArray("task.first"),
                ["recovered"] = new JArray("task.first"),
                ["matched_pairs"] = new JObject
                {
                    ["normal:visitor.arrival_association"] = new JObject { ["parque"] = "park" }
                }
            }
        };
        var retomada = restaurar.Invoke(null, new[] { roteiro, salvo });
        Assert.That(Ler<int>(retomada, "Recuperados"), Is.EqualTo(1));
        Assert.That(Ler<float>(retomada, "PercentualVisita"), Is.EqualTo(100f));
        Assert.That(Fila(retomada), Is.Empty);
        salvo["snapshot"]["correct"] = 2;
        var erro = Assert.Throws<TargetInvocationException>(() => restaurar.Invoke(null, new[] { roteiro, salvo }));
        Assert.That(erro.InnerException, Is.TypeOf<InvalidDataException>());
    }

    private static void Rejeitar(JObject manifesto)
    {
        var erro = Assert.Throws<TargetInvocationException>(() => Compilar(manifesto));
        Assert.That(erro.InnerException, Is.TypeOf<InvalidDataException>());
    }
}
