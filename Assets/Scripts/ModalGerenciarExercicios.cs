using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ModalGerenciarExercicios : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown seletorCenario;
    [SerializeField] private TMP_Dropdown seletorNivel;
    [SerializeField] private TMP_Text status;
    [SerializeField] private ScrollRect rolagem;
    [SerializeField] private Button botaoVoltar;

    private ModalConfiguracoes configuracoes;
    private CancellationTokenSource consulta;
    private SessionManager sessao;
    private int? conta;

    internal static bool TemAcesso => Acesso(AuthenticationUIController.Instance?.Session);
    private static bool Acesso(SessionManager atual) => atual?.IsAuthenticated == true && atual.IsAdmin
        && !atual.RenovacaoEmAndamento;
    private bool MesmaConta => Acesso(sessao) && AuthenticationUIController.Instance?.Session == sessao
        && conta == sessao.AuthenticatedUserId;

    internal bool Abrir(ModalConfiguracoes origem)
    {
        if (!TemAcesso)
            return false;
        ResolverVinculos();
        if (seletorCenario == null || seletorNivel == null || rolagem == null || rolagem.content == null || status == null || botaoVoltar == null)
        {
            Debug.LogWarning("Gerenciar exercícios: vincule cenário, nível, linha do tempo, status e botão Voltar.", this);
            return false;
        }
        configuracoes = origem;
        sessao = AuthenticationUIController.Instance.Session;
        if (conta != sessao.AuthenticatedUserId) LimparRascunhosDaConta();
        conta = sessao.AuthenticatedUserId;
        gameObject.SetActive(true);
        return true;
    }

    private void LimparRascunhosDaConta()
    {
        rascunhos.Clear();
        revisoesRascunho.Clear();
        localAlterado.Clear();
    }

    private void OnEnable()
    {
        if (!MesmaConta)
        {
            gameObject.SetActive(false);
            return;
        }
        LimparLinhas();
        status.text = "Selecione o cenário.";
        seletorCenario.ClearOptions();
        seletorCenario.AddOptions(new[] { "Selecione o cenário" }
            .Concat(Enumerable.Range(1, 8).Select(CheckpointJogo.NomeCenario)).ToList());
        seletorCenario.SetValueWithoutNotify(0);
        seletorNivel.ClearOptions();
        seletorNivel.AddOptions(new[] { "Selecione o nível" }.Concat(LinhaDoTempoExercicios.Niveis).ToList());
        seletorNivel.SetValueWithoutNotify(0);
        seletorNivel.interactable = false;
        seletorCenario.onValueChanged.AddListener(SelecionarCenario);
        seletorNivel.onValueChanged.AddListener(SelecionarNivel);
        botaoVoltar.onClick.AddListener(Voltar);
        if (botaoSalvar != null)
        {
            botaoSalvar.onClick.AddListener(ResumirRascunho);
            PrepararBotaoAnalise();
            PrepararBotoesPublicacao();
        }
        ConfigurarLayoutEditor();
    }

    private void Update()
    {
#if UNITY_EDITOR
        DiagnosticarPonteiroDoCancelamento();
#endif
        var atual = AuthenticationUIController.Instance?.Session;
        if (atual == sessao && atual != null)
        {
            atual.RenovarAcessoAdministrativoSeExpirado();
            if (atual.RenovacaoEmAndamento || atual.RenovacaoAdministrativaPendente) return;
        }
        if (!MesmaConta)
        {
#if UNITY_EDITOR
            Debug.Log($"[Gerenciar roteiros/Sessão] Fechamento: mesma sessão={atual == sessao}, "
                + $"mesma conta={atual?.AuthenticatedUserId == conta}, acesso={atual?.IsAuthenticated}, "
                + $"administrador={atual?.IsAdmin}, rascunhos pendentes={localAlterado.Count}.", this);
#endif
            LimparRascunhosDaConta();
            SairDoEditor();
        }
    }

    private void OnDisable()
    {
        publicacaoAtual?.Cancel();
        EncerrarMovimento(false);
        CancelarConsulta();
        if (seletorCenario != null) seletorCenario.onValueChanged.RemoveListener(SelecionarCenario);
        if (seletorNivel != null) seletorNivel.onValueChanged.RemoveListener(SelecionarNivel);
        if (botaoVoltar != null) botaoVoltar.onClick.RemoveListener(Voltar);
        if (botaoSalvar != null) botaoSalvar.onClick.RemoveListener(ResumirRascunho);
        if (botaoPublicar != null) botaoPublicar.onClick.RemoveListener(ConferirPublicacao);
        if (botaoHistorico != null) botaoHistorico.onClick.RemoveListener(AbrirHistoricoPublicacao);
        analiseAtual?.Cancel();
        if (botaoAnalisarRascunho != null) botaoAnalisarRascunho.onClick.RemoveListener(ValidarOuAnalisarRascunho);
        if (botaoValidarRascunho != null) botaoValidarRascunho.onClick.RemoveListener(ValidarRascunho);
        LimparLinhas();
        FecharSubmodal();
    }

    private void Voltar()
    {
        if (sessao?.RenovacaoEmAndamento == true) return;
        if (movendo != null)
        {
#if UNITY_EDITOR
            Debug.Log("[Gerenciar roteiros] Cancelar recebeu o clique. Encerrando a movimentação.", botaoVoltar);
#endif
            EncerrarMovimento(true);
            return;
        }
        if (MesmaConta && RascunhoPendente)
        {
            Avisar("Rascunho não publicado", "As alterações ficam disponíveis ao reabrir o editor nesta cena. Elas serão perdidas ao recarregar a cena ou sair da conta.", SairDoEditor);
            return;
        }
        SairDoEditor();
    }

    internal bool EhCanvasDeDropdownDeFiltro(Canvas canvas)
    {
        // O TMP configura a ordem no template uma única vez e a copia nas próximas aberturas.
        var pai = canvas.transform.parent;
        return PertenceAoFiltro(seletorCenario) || PertenceAoFiltro(seletorNivel);

        bool PertenceAoFiltro(TMP_Dropdown seletor) =>
            seletor != null && seletor.template != null && (canvas.transform == seletor.template
                || (canvas.name == "Dropdown List" && pai == seletor.template.parent));
    }

    private void SairDoEditor()
    {
        var origem = configuracoes;
        configuracoes = null;
        gameObject.SetActive(false);
        if (origem != null)
            origem.gameObject.SetActive(true);
    }

    private void SelecionarCenario(int valor)
    {
        if (valor == 0)
            seletorNivel.SetValueWithoutNotify(0);
        seletorNivel.interactable = valor > 0;
        AtualizarSelecao(valor, seletorNivel.value);
    }

    private void SelecionarNivel(int valor) => AtualizarSelecao(seletorCenario.value, valor);

    private void AtualizarSelecao(int cenario, int valor)
    {
        EncerrarMovimento(false);
        CancelarConsulta();
        LimparLinhas();
        if (valor <= 0 || valor > LinhaDoTempoExercicios.Niveis.Length || cenario <= 0 || !MesmaConta)
        {
            status.text = cenario > 0 ? "Selecione o nível." : "Selecione o cenário.";
            return;
        }
        consulta = new CancellationTokenSource();
        _ = Carregar(cenario, LinhaDoTempoExercicios.Niveis[valor - 1], consulta);
    }

    private void CancelarConsulta()
    {
        analiseAtual?.Cancel();
        if (consulta == null)
            return;
        consulta.Cancel();
        consulta = null;
    }

    private async Task Carregar(int cenario, string nivel, CancellationTokenSource atual, long? baseEditavel = null)
    {
        var token = atual.Token;
        bool Vigente() => this != null && consulta == atual && !token.IsCancellationRequested && MesmaConta;
        status.text = "Verificando a sessão administrativa…";
        try
        {
            // TMP pode disparar ambos os eventos ao atualizar a seleção no mesmo quadro.
            await Task.Yield();
            if (!Vigente()) return;
            await salvamentoRascunhos;
            if (!Vigente()) return;
            var gerente = ExerciseManager.Instance;
            if (cenario is 1 or 2 or 3 or 4 or 5 or 6 or 7 or 8)
            {
                if (gerente == null)
                    throw new InvalidOperationException("Catálogo administrativo indisponível.");
                status.text = "Carregando a base administrativa…";
                if (baseEditavel == null && localAlterado.Contains((cenario, nivel))
                    && revisoesRascunho.TryGetValue((cenario, nivel), out var pendente))
                    baseEditavel = pendente.Base;
                var respostaVisitor = await gerente.RequisitarRascunho(cenario, nivel, System.Net.Http.HttpMethod.Get,
                    null, token, exigirBaseAdministrativa: true, baseEditavel: baseEditavel);
                if (!Vigente()) return;
                if (respostaVisitor?["data"] is Newtonsoft.Json.Linq.JObject dados
                    && (string)dados["manifest"]?["authoring_format"] is ("visitor_a1" or "visitor_dynamic" or "hotel_dynamic" or "clothing_dynamic" or "college_dynamic" or "airport_dynamic" or "home_dynamic" or "market_dynamic" or "restaurant_dynamic"))
                {
                    ExibirBaseDinamica(dados);
                    long baseAtual = (long)dados["base_version_id"];
                    string referencia = (long?)dados["published_version_id"] is long publicada
                        ? baseAtual == publicada ? $"Versão publicada {publicada}" : $"Base {baseAtual} · publicada {publicada}"
                        : $"Base {baseAtual}";
                    if (localAlterado.Contains((cenario, nivel)))
                        referencia += " · alterações locais ainda não salvas";
                    else if ((long?)dados["revision"] is long revisao && revisao > 0)
                        referencia += $" · rascunho salvo, revisão {revisao}";
                    status.text = $"{CheckpointJogo.NomeCenario(cenario)} {nivel} · {referencia}";
                    VoltarAoInicioDoRoteiro();
                    return;
                }
                if (cenario == 6 && nivel == "A1" && !baseEditavel.HasValue)
                    throw new InvalidOperationException("A base administrativa do Visitor Center A1 não foi retornada.");
            }

            if (!await sessao.ConfirmarAdminAtualAsync(token))
            {
                if (Vigente())
                    status.text = "Não foi possível confirmar o acesso administrativo.";
                return;
            }
            if (!Vigente())
                return;
            status.text = "Consultando o catálogo…";
            string nome = CheckpointJogo.NomeCenario(cenario);
            var linha = LinhaDoTempoExercicios.Criar(nome, nivel);
            var npcs = linha.Etapas.Where(e => e.Tipo == TipoEtapaRoteiro.Exercicio).Select(e => e.Npc).Distinct().ToArray();
            var catalogos = new Dictionary<string, ExerciseLoadResult>();
            foreach (string npc in npcs)
            {
                if (!Vigente())
                    return;
                catalogos[npc] = gerente == null ? ExerciseLoadResult.Failed("ExerciseManager indisponível.")
                    : await gerente.LerCatalogoAdministrativoAsync(cenario, npc, nivel, token);
            }
            if (!Vigente())
                return;
            var resposta = gerente == null ? null : await gerente.RequisitarRascunho(cenario, nivel,
                System.Net.Http.HttpMethod.Get, null, token, baseEditavel: baseEditavel);
            if (!Vigente()) return;
            ExibirRoteiro(cenario, nivel, linha, catalogos, resposta?["data"] as Newtonsoft.Json.Linq.JObject);
            if (!revisoesRascunho.ContainsKey((cenario, nivel)))
                status.text = "Rascunho remoto indisponível ou linha de base diferente. Alterações locais não podem ser enviadas.";
            else if (!RascunhoPendente) status.text = catalogos.Values.All(c => c.Success)
                ? "Linha do tempo · alterações em rascunho"
                : "Catálogo incompleto · confira os avisos na linha do tempo.";
            VoltarAoInicioDoRoteiro();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception e) when (e is InvalidOperationException || e is ArgumentException
            || e is System.Net.Http.HttpRequestException || e is Newtonsoft.Json.JsonException || e is OperationCanceledException)
        {
            if (Vigente())
                status.text = "Não foi possível carregar a linha do tempo. Selecione novamente o nível.";
            Debug.LogWarning("Gerenciar exercícios: " + e.Message, this);
        }
        finally
        {
            if (consulta == atual)
                consulta = null;
            atual.Dispose();
        }
    }

    private void VoltarAoInicioDoRoteiro()
    {
        rolagem.StopMovement();
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
        Canvas.ForceUpdateCanvases();
        rolagem.verticalNormalizedPosition = 1f;
    }

    private static string NomeMarco(string chave)
    {
        if (chave == null)
            return "";
        if (chave.StartsWith("action.shelf.route.", StringComparison.Ordinal))
            return "Seguir o atendente até a prateleira · parada " + chave.Substring("action.shelf.route.".Length);
        if (chave.StartsWith("action.explore.", StringComparison.Ordinal))
            return "Explorar " + chave.Substring("action.explore.".Length);
        if (chave.StartsWith("action.PegarProduto.", StringComparison.Ordinal))
            return "Atendente mostra o produto · " + chave.Substring("action.PegarProduto.".Length);
        return chave switch
        {
            "action.fitting.open" => "Liberar o provador.",
            "action.fitting.wait" => "Aguardar a prova da roupa.",
            "action.dinner" => "Interagir com a mesa e simular o jantar.",
            "action.table.stand" => "Levantar da mesa.",
            "action.table.customer" => "Interagir com o cliente.",
            "action.table.return" => "Retornar à mesa.",
            "action.table.meal" => "Interagir com o prato e simular a refeição.",
            _ => chave
        };
    }
}
