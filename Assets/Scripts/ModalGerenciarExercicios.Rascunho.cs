using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ModalGerenciarExercicios
{
    [SerializeField] private GameObject itemFala, itemExercicio, itemMarco, itemAdicionar, linhaPar;
    [SerializeField] private Button botaoSalvar;
    private readonly Dictionary<GameObject, (Linha linha, int cenario, string nivel)> linhasGeradas = new();
    private readonly Dictionary<(int, string), List<Linha>> rascunhos = new();
    private readonly Dictionary<(int, string), (long Base, long Revision)> revisoesRascunho = new();
    private readonly HashSet<(int, string)> localAlterado = new();
    private Task salvamentoRascunhos = Task.CompletedTask;
    private List<Linha> roteiro;
    private (int cenario, string nivel) filtro;
    private GameObject submodal, aviso;
    internal GameObject SubmodalAberto => submodal;
    internal GameObject AvisoAberto => aviso;
    private CanvasGroup bloqueio;
    private int indiceSubmodal;
    private bool interagiaAntes, bloqueavaAntes;
    private Action limparSubmodal;
    private readonly string[] nomesFormularios = { "FormWriting", "FormularioSpeaking", "FormularioSpeaking",
        "FormularioAlternativas", "FormularioCriarFrase", "FormularioCompletarFrase", "FormularioAssociacao" };
    private readonly string[] botoesTipos = { "BtnWriting", "BtnSpeaking", "BtnSpeakingLivre", "BtnAlternativas",
        "BtnCriarFrase", "BtnCompletarFrase", "BtnAssociacao" };

    private sealed class Linha
    {
        internal DescricaoEtapaRoteiro Etapa;
        internal string Chave;
        internal string IdBase;
        internal bool Protegida, SomenteMover;
        internal string TrechoVisitor;
        internal ExercicioBase Exercicio;
        internal ExercicioBase Original;
        internal bool Ancora, Mudou, Excluida, FalaNova, FalaMovida;
        internal string TextoFala;
        internal string FalaAtual => TextoFala ?? Etapa.Texto;
        internal string aviso;
        internal DescricaoEtapaRoteiro Destino;
        internal DescricaoEtapaRoteiro Posicao => Destino ?? Etapa;
    }

    private bool RascunhoPendente => localAlterado.Count > 0;

    [ContextMenu("Vincular prefabs e controles existentes")]
    private void ResolverVinculos()
    {
        itemFala = VinculosModaisTcc.Prefab(itemFala, "ItemFalaNPC");
        itemExercicio = VinculosModaisTcc.Prefab(itemExercicio, "ItemExercicio");
        itemMarco = VinculosModaisTcc.Prefab(itemMarco, "ItemMarcoInteracao");
        itemAdicionar = VinculosModaisTcc.Prefab(itemAdicionar, "ItemAdicionarExercicio");
        linhaPar = VinculosModaisTcc.Prefab(linhaPar, "LinhaPar");
        seletorCenario ??= VinculosModaisTcc.Filho<TMP_Dropdown>(gameObject, "DropdownCenario");
        seletorNivel ??= VinculosModaisTcc.Filho<TMP_Dropdown>(gameObject, "DropdownNivel");
        rolagem ??= VinculosModaisTcc.Filho<ScrollRect>(gameObject, "ScrollViewDialogo");
        status ??= VinculosModaisTcc.Filho<TMP_Text>(gameObject, "TxtStatus");
        botaoVoltar ??= VinculosModaisTcc.Filho<Button>(gameObject, "BotaoVoltar");
        botaoSalvar ??= VinculosModaisTcc.Filho<Button>(gameObject, "BotaoSalvarAlteracoes");
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            if (gameObject.scene.IsValid())
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }

    private static T Filho<T>(GameObject raiz, string nome) where T : Component => VinculosModaisTcc.Filho<T>(raiz, nome);
    private static void Texto(GameObject raiz, string campo, string valor) =>
        VinculosModaisTcc.Texto(Filho<TMP_Text>(raiz, campo), valor);

    private void LimparLinhas()
    {
        foreach (var objeto in linhasGeradas.Keys)
            if (objeto != null) { objeto.SetActive(false); Destroy(objeto); }
        linhasGeradas.Clear();
    }

    private static LayoutElement ElementoLayout(Component componente) =>
        componente.TryGetComponent<LayoutElement>(out var elemento)
            ? elemento : componente.gameObject.AddComponent<LayoutElement>();

    private static void DimensionarFaixa(Component componente, float altura, float flexivel = 0f)
    {
        var elemento = ElementoLayout(componente);
        elemento.minHeight = altura;
        elemento.preferredHeight = altura;
        elemento.flexibleHeight = flexivel;
    }

    private static void ConfigurarGrupoVertical(VerticalLayoutGroup grupo, RectOffset margem, float espacamento)
    {
        grupo.padding = margem;
        grupo.spacing = espacamento;
        grupo.childAlignment = TextAnchor.UpperLeft;
        grupo.childControlWidth = grupo.childControlHeight = true;
        grupo.childForceExpandWidth = true;
        grupo.childForceExpandHeight = false;
    }

    private bool rodapeEmRV;
    private float topoRodapeDesktop, baseStatusDesktop, topoStatusDesktop, baseRolagemDesktop;

    private void ConfigurarRodapeRV(HorizontalLayoutGroup horizontal)
    {
        bool rv = UnityEngine.XR.XRSettings.isDeviceActive;
        if (!rv && !rodapeEmRV) return;
        var rect = (RectTransform)horizontal.transform;
        var lista = (RectTransform)rolagem.transform;
        if (rv && !rodapeEmRV)
        {
            topoRodapeDesktop = rect.anchorMax.y;
            baseStatusDesktop = status.rectTransform.anchorMin.y;
            topoStatusDesktop = status.rectTransform.anchorMax.y;
            baseRolagemDesktop = lista.anchorMin.y;
        }
        rodapeEmRV = rv;
        horizontal.enabled = !rv;
        var botoes = new List<RectTransform>();
        foreach (Transform filho in horizontal.transform)
            if (filho.gameObject.activeSelf && filho.TryGetComponent<Button>(out _))
                botoes.Add((RectTransform)filho);
        const int colunas = 3;
        int linhas = Mathf.Max(1, Mathf.CeilToInt(botoes.Count / (float)colunas));
        float altura = ((RectTransform)transform).rect.height;
        float faixa = rv ? (44f * linhas + 8f) / Mathf.Max(400f, altura) : topoRodapeDesktop;
        float delta = faixa - topoRodapeDesktop;
        rect.anchorMax = new Vector2(rect.anchorMax.x, faixa);
        status.rectTransform.anchorMin = new Vector2(status.rectTransform.anchorMin.x, baseStatusDesktop + delta);
        status.rectTransform.anchorMax = new Vector2(status.rectTransform.anchorMax.x, topoStatusDesktop + delta);
        lista.anchorMin = new Vector2(lista.anchorMin.x, baseRolagemDesktop + delta);
        if (!rv) return;
        for (int i = 0; i < botoes.Count; i++)
        {
            int linha = i / colunas;
            int coluna = i % colunas;
            int nestaLinha = Mathf.Min(colunas, botoes.Count - linha * colunas);
            float recuo = (colunas - nestaLinha) / (2f * colunas);
            float esquerda = recuo + coluna / (float)colunas;
            float topo = 1f - linha / (float)linhas;
            ModalCreditosUI.Posicionar(botoes[i], esquerda + .012f, esquerda + 1f / colunas - .012f,
                topo - 1f / linhas + .04f, topo - .04f);
        }
    }

    private void ConfigurarLayoutEditor()
    {
        status.textWrappingMode = TextWrappingModes.Normal;
        status.raycastTarget = false;
        var rodape = botaoVoltar.transform.parent.GetComponent<HorizontalLayoutGroup>();
        if (rodape != null)
        {
            ConfigurarRodapeRV(rodape);
            rodape.childAlignment = TextAnchor.MiddleCenter;
            rodape.spacing = 12f;
            rodape.childForceExpandWidth = false;
            rodape.childControlWidth = true;
            foreach (Transform filho in rodape.transform)
            {
                if (!filho.TryGetComponent<Button>(out var botao)) continue;
                foreach (var grafico in botao.GetComponentsInChildren<Graphic>(true))
                    grafico.raycastTarget = grafico == botao.targetGraphic;
                var texto = botao.GetComponentInChildren<TMP_Text>(true);
                var elemento = ElementoLayout(botao);
                elemento.preferredWidth = Mathf.Max(100f, (texto != null ? texto.preferredWidth : 0f) + 24f);
            }
        }

        rolagem.horizontal = false;
        if (rolagem.horizontalScrollbar != null)
        {
            rolagem.horizontalScrollbar.gameObject.SetActive(false);
            rolagem.horizontalScrollbar = null;
        }
        rolagem.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        rolagem.verticalScrollbarSpacing = 5f;
        rolagem.scrollSensitivity = 24f;
        if (rolagem.content.TryGetComponent<VerticalLayoutGroup>(out var lista))
            ConfigurarGrupoVertical(lista, new RectOffset(8, 8, 8, 8), 8f);
        if (rolagem.content.TryGetComponent<ContentSizeFitter>(out var alturaConteudo))
            alturaConteudo.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        rolagem.content.anchorMin = new Vector2(0f, 1f);
        rolagem.content.anchorMax = new Vector2(1f, 1f);
        rolagem.content.pivot = new Vector2(0.5f, 1f);
    }

    private static void ConfigurarBloco(GameObject bloco, bool insercao)
    {
        if (!bloco.TryGetComponent<VerticalLayoutGroup>(out var grupo))
            return;
        ConfigurarGrupoVertical(grupo, insercao ? new RectOffset(0, 0, 0, 0) : new RectOffset(12, 12, 8, 8), 5f);

        if (insercao)
        {
            var adicionar = Filho<Button>(bloco, "AdicionarExercicio");
            if (adicionar != null) DimensionarFaixa(adicionar, 32f);
            return;
        }

        if (!bloco.TryGetComponent<Image>(out var fundo))
            fundo = bloco.AddComponent<Image>();
        fundo.color = new Color(0f, 0f, 0f, 0.06f);
        fundo.raycastTarget = false;
        foreach (Transform filho in bloco.transform)
        {
            if (filho.TryGetComponent<TMP_Text>(out var texto))
            {
                texto.textWrappingMode = TextWrappingModes.Normal;
                texto.overflowMode = TextOverflowModes.Overflow;
            }
        }
        var botoes = Filho<HorizontalLayoutGroup>(bloco, "Botoes");
        if (botoes != null)
        {
            botoes.childForceExpandWidth = false;
            botoes.childAlignment = TextAnchor.MiddleLeft;
            botoes.spacing = 8f;
        }
    }

    private void ExibirRoteiro(int cenario, string nivel, LinhaDoTempoExercicios linha, Dictionary<string, ExerciseLoadResult> catalogos, JObject remoto)
    {
        filtro = (cenario, nivel);
        if (!localAlterado.Contains(filtro) || !rascunhos.TryGetValue(filtro, out roteiro))
        {
            roteiro = new List<Linha>();
            var manifesto = ManifestoBase(cenario, nivel, linha);
            var baseLocal = (JArray)manifesto["steps"];
            bool confere = remoto != null && JToken.DeepEquals(baseLocal, remoto["manifest"]?["steps"]);
            for (int i = 0; i < linha.Etapas.Count; i++)
            {
                var etapa = linha.Etapas[i];
                var row = new Linha { Etapa = etapa, Chave = etapa.Chave,
                    IdBase = (string)baseLocal[i]["id"], Protegida = (bool)baseLocal[i]["protected"],
                    SomenteMover = (bool)baseLocal[i]["move_only"] };
                if (etapa.Tipo == TipoEtapaRoteiro.Exercicio)
                {
                    var catalogo = catalogos[etapa.Npc];
                    if (catalogo.Success && catalogo.ByPoint.TryGetValue(etapa.Ponto, out var itens))
                        row.Original = itens.FirstOrDefault(i => i.Exercise.ordemBanco == etapa.Ordem)?.Exercise;
                    row.Exercicio = row.Original;
                    bool compativel = row.Exercicio != null && (etapa.ModeloEsperado == null
                        || (row.Exercicio.GetType() == etapa.ModeloEsperado && (etapa.SpeakingLivre == null
                        || (row.Exercicio as ExercicioSpeaking)?.modoLivre == etapa.SpeakingLivre)));
                    row.Ancora = compativel && etapa.AncoraDeInsercao;
                    if (!compativel)
                        row.aviso = row.Exercicio == null ? "Sem catálogo correspondente." : "Tipo diferente do esperado pelo roteiro.";
                }
                roteiro.Add(row);
            }
            if (confere)
            {
                revisoesRascunho[filtro] = ((long)remoto["base_version_id"], (long)remoto["revision"]);
                rascunhos.Remove(filtro);
                if (remoto["steps"] is JArray salvo)
                {
                    AplicarRascunhoSalvo(salvo);
                    rascunhos[filtro] = roteiro;
                }
            }
            else revisoesRascunho.Remove(filtro);
        }
        Renderizar();
    }

    private void ExibirBaseDinamica(JObject remoto)
    {
        filtro = ((int)remoto["manifest"]["scenario_id"], (string)remoto["manifest"]["level"]);
        long versao = (long)remoto["base_version_id"];
        if (localAlterado.Contains(filtro) && rascunhos.TryGetValue(filtro, out roteiro))
        {
            if (!revisoesRascunho.TryGetValue(filtro, out var original) || original.Base != versao)
                throw new InvalidOperationException("A base mudou enquanto havia alterações locais.");
            Renderizar();
            return;
        }
        roteiro = new List<Linha>();
        string trecho = "inicio";
        var passos = (JArray)remoto["manifest"]["steps"];
        foreach (JObject passo in passos)
        {
            string id = (string)passo["id"], npc = (string)passo["npc"];
            bool protegida = (bool)passo["protected"];
            var tipo = (string)passo["kind"];
            var linha = new Linha { IdBase = id, Chave = id, Protegida = protegida, TrechoVisitor = trecho,
                Ancora = passo["insert_before"] is JArray permissoes && permissoes.Count > 0 };
            if (tipo == "exercise")
            {
                passo["exercise"].ToObject<ExerciseApiDTO>().ConvertToExecutable(out var ex);
                linha.Original = linha.Exercicio = ex;
                linha.Etapa = new DescricaoEtapaRoteiro(TipoEtapaRoteiro.Exercicio, id, npc, null,
                    (string)passo["point"], (int)passo["order"], ex);
            }
            else
                linha.Etapa = new DescricaoEtapaRoteiro(tipo == "line" ? TipoEtapaRoteiro.Fala : TipoEtapaRoteiro.Marco,
                    (string)passo["source_key"], npc, (string)passo["text"]);
            roteiro.Add(linha);
            if (protegida) trecho = id;
        }
        revisoesRascunho[filtro] = (versao, (long)remoto["revision"]);
        if (remoto["steps"] is JArray salvo) AplicarRascunhoSalvo(salvo);
        rascunhos[filtro] = roteiro;
        Renderizar();
        var linhasExibidas = linhasGeradas.Keys.ToArray();
#if UNITY_EDITOR
        foreach (var item in linhasExibidas)
        {
            var fala = Filho<TMP_Text>(item, "FalaNPC");
            if (fala == null) continue;
            var linha = linhasGeradas[item].linha;
            var recebido = passos.OfType<JObject>()
                .FirstOrDefault(passo => (string)passo["id"] == linha.IdBase);
            var nome = Filho<TMP_Text>(item, "NomeNPC");
            Debug.Log($"[Roteiro administrativo/Fala] {linha.Chave}: "
                + $"API={(string)recebido?["text"] ?? "<sem fala na base>"}; "
                + $"NomeNPC={nome?.text}; FalaNPC={fala.text}; profundidade={item.transform.localPosition.z}.", item);
        }
#endif
        Debug.Log($"[Roteiro administrativo] {CheckpointJogo.NomeCenario(filtro.Item1)} {filtro.Item2} base {versao}: "
            + $"manifesto {passos.Count(p => (string)p["kind"] == "line")} falas, "
            + $"{passos.Count(p => (string)p["kind"] == "exercise")} exercícios; "
            + $"interface {linhasExibidas.Count(o => Filho<TMP_Text>(o, "FalaNPC") != null)} falas, "
            + $"{linhasExibidas.Count(o => Filho<TMP_Text>(o, "Enunciado") != null)} exercícios.", this);
    }

    private GameObject Instanciar(GameObject modelo, Linha linha)
    {
        var objeto = Instantiate(modelo, rolagem.content, false);
        linhasGeradas.Add(objeto, (linha, filtro.cenario, filtro.nivel));
        ConfigurarBloco(objeto, modelo == itemAdicionar);
        objeto.SetActive(true);
        return objeto;
    }

    private void Renderizar()
    {
        LimparLinhas();
        if (itemFala == null || itemExercicio == null || itemMarco == null || itemAdicionar == null)
            throw new InvalidOperationException("Os quatro prefabs da linha do tempo devem estar vinculados.");
        foreach (var row in roteiro)
        {
            if (row.Excluida) continue;
            var etapa = row.Etapa;
            if (etapa.Tipo == TipoEtapaRoteiro.Fala)
            {
                if (movendo != null ? DestinoValido(movendo, row) : AncoraFala(row))
                    RenderizarAncora(row);
                var item = Instanciar(itemFala, row);
                bool editavel = FalaEditavel(row);
                Texto(item, "NomeNPC", etapa.Npc + (row.FalaNova ? " · Nova no rascunho"
                    : !editavel ? " · Fala protegida" : row.FalaMovida ? " · Movida no rascunho"
                    : row.Mudou ? " · Editada no rascunho" : ""));
                Texto(item, "FalaNPC", row.FalaAtual);
                VincularAcao(item, "Editar", editavel, () => AbrirFala(row, null));
                VincularAcao(item, "Excluir", editavel, () => ExcluirFala(row));
                VincularAcao(item, "Mover", editavel, () => Mover(row));
            }
            else if (etapa.Tipo == TipoEtapaRoteiro.Exercicio)
            {
                if (movendo != null ? DestinoValido(movendo, row) : row.Ancora)
                {
                    var botao = Filho<Button>(Instanciar(itemAdicionar, row), "AdicionarExercicio");
                    if (movendo != null)
                    {
                        if (botao != null)
                            VinculosModaisTcc.Texto(botao.GetComponentInChildren<TMP_Text>(true), "Mover para cá");
                        VinculosModaisTcc.Ligar(botao, () => AplicarMovimento(row));
                    }
                    else
                        VinculosModaisTcc.Ligar(botao, () => EscolherInsercao(row));
                }
                var item = Instanciar(itemExercicio, row);
                var ex = row.Exercicio;
                var identificacao = item.GetComponentsInChildren<TMP_Text>(true)
                    .FirstOrDefault(t => t.name != "TipoEx" && t.name != "Enunciado" && t.transform.parent == item.transform);
                VinculosModaisTcc.Texto(identificacao, $"{row.Posicao.Npc} · {filtro.nivel} · {row.Posicao.Ponto}/{row.Posicao.Ordem} · "
                    + (row.Original == null && ex != null ? "Novo rascunho" : $"ID {ex?.idExercise}")
                    + (row == movendo ? " · em movimentação" : row.Destino != null ? " · movido no rascunho" : ""));
                if (identificacao != null)
                {
                    identificacao.transform.SetSiblingIndex(2);
                    identificacao.alpha = 0.75f;
                }
                Texto(item, "TipoEx", ex == null ? "" : NomeTipo(ex));
                Texto(item, "Enunciado", (ex?.enunciado ?? "") + (row.aviso == null ? "" : "\n" + row.aviso));
                VincularAcao(item, "Editar", ex != null && !row.Protegida && !row.SomenteMover, () => AbrirFormulario(row, null, Tipo(ex)));
                VincularAcao(item, "Excluir", ex != null && !row.Protegida && !row.SomenteMover, () => Excluir(row));
                VincularAcao(item, "Mover", ex != null && !row.Protegida, () => Mover(row));
            }
            else
            {
                if (row.TrechoVisitor != null && (movendo != null ? DestinoValido(movendo, row) : row.Ancora))
                    RenderizarAncora(row);
                Texto(Instanciar(itemMarco, row), "DescricaoInteracao", etapa.Texto ?? NomeMarco(etapa.Chave));
            }
        }
        if (RascunhoPendente)
            status.text = "Há alterações em rascunho nesta cena · nenhuma publicação.";
    }

    private void VincularAcao(GameObject item, string nome, bool habilitado, Action executar)
    {
        var botao = Filho<Button>(item, nome);
        if (botao == null) return;
        botao.interactable = habilitado && movendo == null;
        VinculosModaisTcc.Ligar(botao, () => { if (MesmaConta && submodal == null && aviso == null) executar(); });
    }

    private void RegistrarMudanca()
    {
        rascunhos[filtro] = roteiro;
        localAlterado.Add(filtro);
        Renderizar();
    }

    private void Excluir(Linha row)
    {
        if (row.Protegida && row.Original != null)
        {
            Avisar("Exercício publicado", "A desativação exige validar dependências do roteiro e publicar uma nova versão.");
            return;
        }
        Avisar("Excluir do rascunho?", row.Exercicio.enunciado, () =>
        {
            if (row.IdBase == null) roteiro.Remove(row);
            else row.Excluida = true;
            RegistrarMudanca();
        });
    }

    private void ResumirRascunho()
    {
        if (!MesmaConta || submodal != null || aviso != null || consulta != null || analiseAtual != null) return;
        int novos = rascunhos.Values.Sum(l => l.Count(r => r.Original == null && r.Exercicio != null));
        int editados = rascunhos.Values.Sum(l => l.Count(r => r.Exercicio != null && r.Original != null && r.Mudou));
        int movidos = rascunhos.Values.Sum(l => l.Count(r => r.Destino != null));
        var falas = rascunhos.Values.SelectMany(l => l).Where(r => r.Etapa.Tipo == TipoEtapaRoteiro.Fala).ToArray();
        string resumoFalas = $"Falas: {falas.Count(r => r.FalaNova)} novas, {falas.Count(r => !r.Excluida && !r.FalaNova && r.Mudou)} editadas, "
            + $"{falas.Count(r => !r.Excluida && r.FalaMovida)} movidas e {falas.Count(r => r.Excluida)} excluídas.";
        Avisar("Resumo do rascunho", $"{novos} novos, {editados} editados e {movidos} movidos em {rascunhos.Count} filtros. "
            + resumoFalas + " Salvar as alterações do rascunho?", IniciarSalvamentoRascunhos);
    }

    internal static JObject ManifestoBase(int cenario, string nivel, LinhaDoTempoExercicios linha)
    {
        var etapas = linha.Etapas;
        var rows = new JArray();
        var ocorrencias = new Dictionary<string, int>();
        bool Estatica(DescricaoEtapaRoteiro e) => e.Tipo == TipoEtapaRoteiro.Fala
            && !string.IsNullOrWhiteSpace(e.Texto) && !TextoTecnico.IsMatch(e.Texto)
            && RoteiroNpcCheckpoint.ChaveSaudacao(e.Texto) == null;
        for (int i = 0; i < etapas.Count; i++)
        {
            var etapa = etapas[i];
            var anterior = i > 0 ? etapas[i - 1] : null;
            var seguinte = i + 1 < etapas.Count ? etapas[i + 1] : null;
            bool antesFala = anterior != null && Estatica(etapa) && Estatica(anterior) && anterior.Npc == etapa.Npc;
            bool falaEditavel = antesFala && FalaSocial.IsMatch(etapa.Texto) && seguinte != null
                && Estatica(seguinte) && seguinte.Npc == etapa.Npc
                && etapas.Count(e => e.Tipo == TipoEtapaRoteiro.Fala && e.Npc == etapa.Npc && e.Texto == etapa.Texto) == 1;
            bool somenteMover = cenario == 6 && nivel == "A2-B1" && etapa.Npc == MissoesVisitorCenter.NpcKey
                && etapa.Ponto == "directions_confirmation" && etapa.Ordem is 1 or 2
                && etapa.Tipo == TipoEtapaRoteiro.Exercicio;
            string kind = etapa.Tipo switch
            {
                TipoEtapaRoteiro.Fala => "line", TipoEtapaRoteiro.Exercicio => "exercise",
                TipoEtapaRoteiro.Marco when etapa.Chave == null => "boundary",
                TipoEtapaRoteiro.Marco when !etapa.Chave.EndsWith(".annotation", StringComparison.Ordinal) => "action",
                _ => "note"
            };
            string origem = etapa.Chave ?? $"{kind}.{etapa.Texto}";
            ocorrencias.TryGetValue(origem, out int ocorrencia);
            ocorrencias[origem] = ocorrencia + 1;
            var ancora = new JArray();
            if (antesFala) ancora.Add("line");
            if (etapa.AncoraDeInsercao) ancora.Add("exercise");
            rows.Add(new JObject
            {
                ["id"] = "base." + RoteiroNpcCheckpoint.Hash($"{cenario}/{nivel}/{origem}/{ocorrencia}").ToLowerInvariant(),
                ["source_key"] = etapa.Chave, ["kind"] = kind, ["npc"] = etapa.Npc,
                ["executable"] = kind is "action" or "line" or "exercise",
                ["text"] = etapa.Texto, ["point"] = etapa.Ponto, ["order"] = etapa.Ordem,
                ["model"] = etapa.ModeloEsperado?.Name, ["protected"] = !falaEditavel && !somenteMover,
                ["move_only"] = somenteMover,
                ["insert_before"] = ancora
            });
        }
        return new JObject { ["format"] = 1, ["scenario_id"] = cenario, ["level"] = nivel, ["steps"] = rows };
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("TCC/Roteiros/Exportar linha de base administrativa")]
    private static void ExportarLinhaDeBaseAdministrativa()
    {
        if (Application.isPlaying || !UnityEngine.SceneManagement.SceneManager.GetSceneByName("demo_city_night").isLoaded)
            throw new InvalidOperationException("Abra demo_city_night no Editor, fora do Play Mode.");
        var manifesto = new JArray();
        var falhas = new List<Exception>();
        for (int cenario = 1; cenario <= 8; cenario++)
        foreach (string nivel in LinhaDoTempoExercicios.Niveis)
        {
            string nome = CheckpointJogo.NomeCenario(cenario);
            try
            {
                var linha = LinhaDoTempoExercicios.Criar(nome, nivel);
                if (linha.Incompleta || !linha.Etapas.Any(e => e.Tipo == TipoEtapaRoteiro.Exercicio))
                    throw new InvalidOperationException("Recorte incompleto: " + string.Join(" | ",
                        linha.Etapas.Where(e => e.Tipo == TipoEtapaRoteiro.Lacuna).Select(e => e.Texto)));
                var recorte = ManifestoBase(cenario, nivel, linha);
                var etapas = (JArray)recorte["steps"];
                var ids = new HashSet<string>();
                foreach (var etapa in etapas)
                {
                    string id = (string)etapa["id"];
                    string npc = (string)etapa["npc"];
                    string chave = (string)etapa["source_key"];
                    if (!ids.Add(id))
                        throw new InvalidOperationException($"NPC {npc}, etapa {chave}: ID duplicado.");
                    if ((string)etapa["kind"] == "exercise" && (string.IsNullOrEmpty(npc)
                        || string.IsNullOrEmpty((string)etapa["point"]) || (int)etapa["order"] <= 0))
                        throw new InvalidOperationException($"NPC {npc}, etapa {chave}: referencia de exercicio incompleta.");
                }
                manifesto.Add(recorte);
            }
            catch (Exception erro)
            {
                falhas.Add(new InvalidOperationException($"Linha de base {nome}/{nivel}.", erro));
            }
        }
        if (falhas.Count > 0)
        {
            foreach (var falha in falhas) Debug.LogException(falha);
            throw new InvalidOperationException($"Exportação cancelada: {falhas.Count} de 40 recortes inválidos.");
        }

        string caminho = UnityEditor.EditorUtility.SaveFilePanel("Exportar linha de base", "", "scenario-script-baseline", "json");
        if (!string.IsNullOrEmpty(caminho))
        {
            System.IO.File.WriteAllText(caminho, manifesto.ToString(Newtonsoft.Json.Formatting.Indented));
            Debug.Log($"Linha de base: {manifesto.Count} recortes exportados.");
        }
    }
#endif

    private static JArray SerializarRascunho(IEnumerable<Linha> linhas) => new JArray(
        linhas.Where(row => !row.Excluida).Select(row =>
        {
            string kind = row.Etapa.Tipo switch
            {
                TipoEtapaRoteiro.Fala => "line", TipoEtapaRoteiro.Exercicio => "exercise",
                TipoEtapaRoteiro.Marco when row.Etapa.Chave == null => "boundary",
                TipoEtapaRoteiro.Marco when !row.Etapa.Chave.EndsWith(".annotation", StringComparison.Ordinal) => "action",
                _ => "note"
            };
            var json = new JObject { ["id"] = row.IdBase ?? row.Chave, ["kind"] = kind, ["npc"] = row.Etapa.Npc };
            if (kind == "line" && (row.FalaNova || row.Mudou)) json["content"] = row.FalaAtual;
            if (kind == "exercise" && (row.IdBase == null || row.Mudou))
            {
                var dados = JObject.FromObject(row.Exercicio);
                foreach (string campo in new[] { "idExercise", "idTipoBanco", "nomeTipoBanco", "nivelBanco",
                    "pointKey", "ordemBanco", "respostaJogador" }) dados.Remove(campo);
                foreach (var nulo in dados.Properties().Where(p => p.Value.Type == JTokenType.Null).ToArray()) nulo.Remove();
                json["model"] = row.Exercicio.GetType().Name;
                json["content"] = dados;
            }
            return json;
        }));

    private void AplicarRascunhoSalvo(JArray salvo)
    {
        var basePorId = roteiro.ToDictionary(row => row.IdBase);
        var linhas = new List<Linha>();
        foreach (JObject etapa in salvo)
        {
            string id = (string)etapa["id"];
            string npc = (string)etapa["npc"];
            var row = basePorId.TryGetValue(id, out var original) ? original : new Linha { Chave = id };
            if (original == null && basePorId.Values.Any(item => item.TrechoVisitor != null))
            {
                var anterior = linhas.LastOrDefault(item => item.Protegida);
                row.TrechoVisitor = anterior?.IdBase ?? "inicio";
            }
            if ((string)etapa["kind"] == "line")
            {
                if (original == null)
                {
                    row.FalaNova = true;
                    row.Etapa = new DescricaoEtapaRoteiro(TipoEtapaRoteiro.Fala, id, npc, (string)etapa["content"]);
                }
                else if (etapa["content"] != null) { row.TextoFala = (string)etapa["content"]; row.Mudou = true; }
            }
            else if (etapa["content"] is JObject dados)
            {
                var tipo = (string)etapa["model"] switch
                {
                    nameof(ExercicioAlternativas) => typeof(ExercicioAlternativas),
                    nameof(ExercicioSpeaking) => typeof(ExercicioSpeaking),
                    nameof(ExercicioWriting) => typeof(ExercicioWriting),
                    nameof(ExercicioBlocos) => typeof(ExercicioBlocos),
                    nameof(ExercicioCompletarFrase) => typeof(ExercicioCompletarFrase),
                    nameof(ExercicioAssociacao) => typeof(ExercicioAssociacao),
                    _ => throw new InvalidOperationException("Modelo de rascunho desconhecido.")
                };
                row.Exercicio = (ExercicioBase)dados.ToObject(tipo);
                row.Mudou = true;
                if (original == null)
                {
                    var ancora = salvo.Skip(linhas.Count + 1).Select(e => (string)e["id"])
                        .First(basePorId.ContainsKey);
                    var destino = basePorId[ancora].Etapa;
                    row.Etapa = row.TrechoVisitor == null ? destino :
                        new DescricaoEtapaRoteiro(TipoEtapaRoteiro.Exercicio, id, npc, null,
                            destino.Ponto ?? id, 1, row.Exercicio);
                }
                row.Exercicio.idExercise = row.Original?.idExercise ?? 0;
                row.Exercicio.nivelBanco = filtro.nivel;
                row.Exercicio.pointKey = row.Etapa.Ponto;
                row.Exercicio.ordemBanco = row.Etapa.Ordem;
            }
            linhas.Add(row);
        }
        foreach (var row in roteiro.Where(row => !linhas.Contains(row)))
        {
            row.Excluida = true;
            linhas.Add(row);
        }
        roteiro = linhas;
    }

    private void IniciarSalvamentoRascunhos()
    {
        if (salvamentoRascunhos.IsCompleted)
            salvamentoRascunhos = SalvarRascunhos();
    }

    private async Task SalvarRascunhos()
    {
        if (!MesmaConta || botaoSalvar == null || !botaoSalvar.interactable) return;
        var administrador = conta;
        botaoSalvar.interactable = false;
        try
        {
            var gerente = ExerciseManager.Instance ?? throw new InvalidOperationException("Catálogo administrativo indisponível.");
            foreach (var chave in localAlterado.ToArray())
            {
                if (!revisoesRascunho.TryGetValue(chave, out var revisao))
                    throw new InvalidOperationException("Linha de base ausente ou diferente do roteiro local.");
                var dados = new JObject { ["base_version_id"] = revisao.Base, ["revision"] = revisao.Revision,
                    ["steps"] = SerializarRascunho(rascunhos[chave]) };
                var resposta = await gerente.RequisitarRascunho(chave.Item1, chave.Item2,
                    HttpMethod.Put, dados, CancellationToken.None);
                if (!MesmaConta || conta != administrador) return;
                if (resposta?["data"]?["revision"] is not JValue rev)
                    throw new InvalidOperationException((string)resposta?["error"]?["message"] ?? "Falha ao salvar rascunho.");
                revisoesRascunho[chave] = (revisao.Base, (long)rev);
                if (JToken.DeepEquals(dados["steps"], SerializarRascunho(rascunhos[chave])))
                    localAlterado.Remove(chave);
            }
            if (isActiveAndEnabled && consulta == null) status.text = "Rascunhos salvos no servidor.";
        }
        catch (Exception e) when (e is HttpRequestException || e is InvalidOperationException
            || e is Newtonsoft.Json.JsonException || e is OperationCanceledException)
        {
            if (this != null && MesmaConta && conta == administrador && isActiveAndEnabled) status.text = e.Message;
        }
        finally { if (botaoSalvar != null) botaoSalvar.interactable = true; }
    }

    private bool AbrirSubmodal(GameObject painel)
    {
        if (!MesmaConta || painel == null || aviso != null) return false;
        FecharSubmodal();
        bloqueio = ObterGrupoDeInteracao(gameObject);
        interagiaAntes = bloqueio.interactable;
        bloqueavaAntes = bloqueio.blocksRaycasts;
        bloqueio.interactable = false;
        bloqueio.blocksRaycasts = false;
        submodal = painel;
        indiceSubmodal = painel.transform.GetSiblingIndex();
        painel.transform.SetAsLastSibling();
        painel.SetActive(true);
        AtualizarFocoDoPainelRV();
        return true;
    }

    private void FecharSubmodal()
    {
        fecharAviso?.Invoke();
        limparSubmodal?.Invoke();
        limparSubmodal = null;
        if (submodal != null)
        {
            submodal.SetActive(false);
            submodal.transform.SetSiblingIndex(indiceSubmodal);
        }
        submodal = null;
        if (bloqueio != null)
        {
            bloqueio.interactable = interagiaAntes;
            bloqueio.blocksRaycasts = bloqueavaAntes;
            bloqueio = null;
        }
        AtualizarFocoDoPainelRV();
    }

    private void AtualizarFocoDoPainelRV()
    {
        if (configuracoes != null && isActiveAndEnabled)
            configuracoes.AtualizarFocoAdministrativoRV();
    }

    private Action fecharAviso;

    private static CanvasGroup ObterGrupoDeInteracao(GameObject painel)
    {
        var grupo = painel.GetComponent<CanvasGroup>();
        if (grupo == null)
            grupo = painel.AddComponent<CanvasGroup>();
        return grupo;
    }

    private void Avisar(string titulo, string mensagem, Action confirmar = null, string rotulo = "OK",
        Action proximo = null, Action restaurar = null, bool historico = false)
    {
        if (aviso != null) return;
        if (painelAvisoAdministrativo == null)
        {
            var modelo = VinculosModaisTcc.Painel(gameObject, "ModalErroAviso");
            if (modelo != null)
            {
                painelAvisoAdministrativo = Instantiate(modelo, modelo.transform.parent, false);
                painelAvisoAdministrativo.name = "ModalAvisoAdministrativo";
                painelAvisoAdministrativo.SetActive(false);
            }
        }
        GameObject painel = painelAvisoAdministrativo;
        var ok = Filho<Button>(painel, "Ok");
        if (painel == null || ok == null || ok.onClick.GetPersistentEventCount() != 0)
        {
            status.text = titulo + " · " + mensagem;
            return;
        }
        aviso = painel;
        int indiceAviso = painel.transform.GetSiblingIndex();
        painel.transform.SetAsLastSibling();
        Texto(painel, "Titulo", titulo);
        Texto(painel, "MsgErroAviso", mensagem);
        var fundo = submodal != null ? submodal : gameObject;
        var grupo = ObterGrupoDeInteracao(fundo);
        bool interagia = grupo.interactable, bloqueava = grupo.blocksRaycasts;
        grupo.interactable = grupo.blocksRaycasts = false;
        Button cancelar = null;
        var adicionais = new List<Button>();
        VinculosModaisTcc.Texto(ok.GetComponentInChildren<TMP_Text>(true), rotulo);
        UnityEngine.Events.UnityAction fechar = () => fecharAviso?.Invoke();
        UnityEngine.Events.UnityAction aceitar = () => { fechar(); if (MesmaConta) confirmar?.Invoke(); };
        fecharAviso = () =>
        {
            if (ok != null) ok.onClick.RemoveListener(aceitar);
            if (cancelar != null) { cancelar.gameObject.SetActive(false); Destroy(cancelar.gameObject); }
            foreach (var adicional in adicionais) { adicional.gameObject.SetActive(false); Destroy(adicional.gameObject); }
            if (painel != null)
            {
                painel.SetActive(false);
                painel.transform.SetSiblingIndex(indiceAviso);
            }
            if (grupo != null)
            {
                grupo.interactable = interagia;
                grupo.blocksRaycasts = bloqueava;
            }
            aviso = null;
            fecharAviso = null;
            AtualizarFocoDoPainelRV();
        };
        if (confirmar != null)
        {
            cancelar = Instantiate(ok, ok.transform.parent, false);
            VinculosModaisTcc.Texto(cancelar.GetComponentInChildren<TMP_Text>(true), "Cancelar");
            cancelar.onClick.AddListener(fechar);
        }
        ok.onClick.AddListener(aceitar);
        painel.SetActive(true);
        foreach (var (acao, rotuloOpcional) in new[] { (proximo, "Próximo"), (restaurar, "Restaurar") })
        {
            if (acao == null) continue;
            var extra = Instantiate(ok, ok.transform.parent, false);
            extra.onClick = new Button.ButtonClickedEvent();
            VinculosModaisTcc.Texto(extra.GetComponentInChildren<TMP_Text>(true), rotuloOpcional);
            extra.onClick.AddListener(() => { fechar(); if (MesmaConta) acao(); });
            adicionais.Add(extra);
        }
        OrganizarAviso(painel, ok, cancelar, adicionais, historico && UnityEngine.XR.XRSettings.isDeviceActive);
        AtualizarFocoDoPainelRV();
    }

    private void OnDestroy()
    {
        if (painelAvisoAdministrativo != null) Destroy(painelAvisoAdministrativo);
    }
}
