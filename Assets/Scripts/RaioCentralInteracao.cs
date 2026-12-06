using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.XR;
using TMPro;

public class RaioCentralInteracao : MonoBehaviour
{
    [Header("Interação desktop")]
    public float distance = 3f;
    public LayerMask interactLayer;
    public GameObject modalAvisoMouse;

    [Header("Interação VR")]
    [Tooltip("Transform do ponto de origem do raio do controle direito.")]
    public Transform vrRayOrigin;
    [SerializeField] private Transform origemEsquerdaRV;
    [SerializeField, Min(0.1f)] private float alcanceRV = 3f;

    [Tooltip("Input Action vinculada ao botão A do controle direito.")]
    public InputActionReference vrInteractAction;

    private readonly RaycastHit[] hitsRV = new RaycastHit[24];
    private static readonly IComparer<RaycastHit> ordemHitsRV = Comparer<RaycastHit>.Create(
        (a, b) => a.distance.CompareTo(b.distance));
    private DestacarObjeto lastHighlighted;
    private InteracaoRestaurant conjuntoRestaurant;
    private InteracaoNPC lastNPC;
    private GameObject objetoAtual;
    private TMP_Text textoAvisoInteracao;
    private string textoAvisoOriginal;
    private bool avisoEatAtivo;
    private bool avisoTalkAtivo;
    private Transform iconeMouseDoAviso;
    private bool iconeMouseEstavaAtivo;
    private bool? modoAvisosRV;
    private readonly Dictionary<InteracaoNPC, DestacarObjeto> destaquesNpc = new();

    private readonly System.Collections.Generic.List<GameObject> cestasRecolhidas =
        new System.Collections.Generic.List<GameObject>();

    internal void RestaurarCestas()
    {
        foreach (var cesta in cestasRecolhidas)
            if (cesta != null)
                cesta.SetActive(true);
        cestasRecolhidas.Clear();
        ClearLast();
    }

    private const string PrefixoCestaCheckpoint = "market.basket.";

    internal string MarcoCestaCheckpoint() => cestasRecolhidas.Count == 0
        ? null : PrefixoCestaCheckpoint + RoteiroNpcCheckpoint.Hash(cestasRecolhidas[0].name);

    internal void RestaurarCestaColetada(string marco)
    {
        if (cestasRecolhidas.Count != 0) return;
        var mercado = GameObject.Find("MercadoCompleto");
        if (mercado == null) return;
        GameObject primeira = null;
        foreach (var filho in mercado.GetComponentsInChildren<Transform>(true))
        {
            var cesta = filho.gameObject;
            if (EncontrarCesta(cesta) != cesta) continue;
            primeira ??= cesta;
            if (marco != PrefixoCestaCheckpoint + RoteiroNpcCheckpoint.Hash(cesta.name)) continue;
            primeira = cesta;
            break;
        }
        if (primeira == null) return;
        cestasRecolhidas.Add(primeira);
        primeira.SetActive(false);
    }

    private bool ModoVR => XRSettings.isDeviceActive;

    private void MostrarAvisoTalk(bool mostrar)
    {
        if (modalAvisoMouse == null || avisoTalkAtivo == mostrar) return;
        if (mostrar && textoAvisoInteracao == null)
            foreach (var texto in modalAvisoMouse.GetComponentsInChildren<TMP_Text>(true))
                if (texto.text?.Trim() == "Take")
                {
                    textoAvisoInteracao = texto;
                    textoAvisoOriginal = texto.text;
                    break;
                }

        avisoTalkAtivo = mostrar;
        if (mostrar)
        {
            iconeMouseDoAviso = modalAvisoMouse.transform.Find("Image");
            if (iconeMouseDoAviso != null)
            {
                iconeMouseEstavaAtivo = iconeMouseDoAviso.gameObject.activeSelf;
                iconeMouseDoAviso.gameObject.SetActive(false);
            }
        }
        else if (iconeMouseDoAviso != null)
        {
            iconeMouseDoAviso.gameObject.SetActive(iconeMouseEstavaAtivo);
            iconeMouseDoAviso = null;
        }

        if (textoAvisoInteracao != null)
        {
            const string primarioDireito = "<XRController>{RightHand}/primaryButton";
            bool usaA = false;
            if (vrInteractAction?.action != null)
                foreach (var vinculo in vrInteractAction.action.bindings)
                    if (string.Equals(vinculo.effectivePath, primarioDireito, System.StringComparison.OrdinalIgnoreCase))
                        usaA = true;
            textoAvisoInteracao.text = mostrar ? (usaA ? "Talk [A]" : "Talk") : textoAvisoOriginal;
        }
        modalAvisoMouse.SetActive(mostrar);
    }

    private DestacarObjeto PrepararDestaqueNpc(InteracaoNPC npc)
    {
        if (destaquesNpc.TryGetValue(npc, out var destaque)) return destaque;
        destaque = npc.GetComponent<DestacarObjeto>();
        if (destaque == null) destaque = npc.gameObject.AddComponent<DestacarObjeto>();
        foreach (var malha in npc.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!malha.TryGetComponent<Outline>(out var contorno))
                contorno = malha.gameObject.AddComponent<Outline>();
            contorno.OutlineColor = Color.yellow;
        }
        destaque.RecarregarContornos();
        destaquesNpc[npc] = destaque;
        return destaque;
    }

    private void MostrarAvisoRefeicao(bool mostrar)
    {
        if (modalAvisoMouse == null) return;
        if (mostrar && textoAvisoInteracao == null)
        {
            foreach (var texto in modalAvisoMouse.GetComponentsInChildren<TMP_Text>(true))
            {
                if (texto.text?.Trim() != "Take") continue;
                textoAvisoInteracao = texto;
                textoAvisoOriginal = texto.text;
                break;
            }
            if (textoAvisoInteracao == null) return;
        }

        if (avisoEatAtivo == mostrar) return;
        avisoEatAtivo = mostrar;
        if (textoAvisoInteracao != null)
            textoAvisoInteracao.text = mostrar ? "Eat" : textoAvisoOriginal;
        modalAvisoMouse.SetActive(mostrar);
    }

    private void OnDisable()
    {
        MostrarAvisoRefeicao(false);
        ClearLast();
    }

    private void Update()
    {
        if (modoAvisosRV != ModoVR)
        {
            modoAvisosRV = ModoVR;
            MostrarAvisoRefeicao(false);
            ClearLast();
            if (modalAvisoMouse != null) modalAvisoMouse.SetActive(false);
        }

        var sessao = SessaoCenario.Atual;
        if (!sessao.EmJogo || !CheckpointJogo.PodeAvancar || InteracaoRestaurant.EmTransicaoRefeicao)
        {
            MostrarAvisoRefeicao(false);
            ClearLast();
            if (modalAvisoMouse != null)
                modalAvisoMouse.SetActive(false);
            return;
        }

        // Enquanto houver diálogo/exercício ativo, não permite novas interações.
        CartaoQuartoHotel cartaoHotel = sessao.Permite("Hotel") ? CartaoQuartoHotel.Disponivel : null;
        InteracaoHome mesaHome = sessao.Permite("Home") ? InteracaoHome.MesaDisponivel : null;
        InteracaoRestaurant etapaRestaurant = sessao.Permite("Restaurant") ? InteracaoRestaurant.Pendente : null;
        if (etapaRestaurant == null) MostrarAvisoRefeicao(false);
        if (GameProgress.EstaEmDialogo && cartaoHotel == null && mesaHome == null && etapaRestaurant == null)
        {
            if (modalAvisoMouse != null)
                modalAvisoMouse.SetActive(false);

            ClearLast();
            return;
        }

        Ray ray;
        RaycastHit hit;
        bool hitSomething;
        float alcance = ModoVR ? alcanceRV : distance;

        if (ModoVR)
        {
            var modo = ModoJogoManager.Instance;
            if (modo != null && modo.InterfaceConsomeInteracaoVR)
            {
                MostrarAvisoRefeicao(false);
                if (modalAvisoMouse != null) modalAvisoMouse.SetActive(false);
                ClearLast();
                return;
            }

            bool Escolher(Transform origem, OVRInput.Controller controle, out Ray candidato, out RaycastHit alvo)
            {
                candidato = default;
                alvo = default;
                if (origem == null || !origem.gameObject.activeInHierarchy
                    || !ControleRastreadoRV(controle)) return false;
                if (modo == null || !modo.ObterRaioMetaRV(controle == OVRInput.Controller.RTouch, out candidato))
                    candidato = new Ray(origem.position, origem.forward);
                bool EhAlvo(Collider colisor) => AlvoDisponivelRV(colisor, cartaoHotel, mesaHome, etapaRestaurant);
                return MirarAmbienteRV(candidato, alcance, modo != null ? modo.OrigemDoJogador : null, EhAlvo, out alvo);
            }

            var esquerda = origemEsquerdaRV != null ? origemEsquerdaRV : modo?.OrigemControleEsquerdoRV;
            bool maoDireita = Escolher(vrRayOrigin, OVRInput.Controller.RTouch, out ray, out hit);
            hitSomething = maoDireita || Escolher(esquerda, OVRInput.Controller.LTouch, out ray, out hit);
            if (hitSomething && modo != null) modo.RegistrarImpactoAmbienteRV(maoDireita, ray, hit.point);
            if (!hitSomething)
            {
                MostrarAvisoRefeicao(false);
                if (modalAvisoMouse != null) modalAvisoMouse.SetActive(false);
                ClearLast();
                return;
            }
        }
        else
        {
            if (Camera.main == null)
            {
                MostrarAvisoRefeicao(false);
                ClearLast();
                return;
            }

            ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            hitSomething = Physics.Raycast(ray, out hit, distance, interactLayer);
            if (TentarAtingirNpcForaDaMascara(ray, hitSomething ? hit.distance : distance, out var hitNpc))
            {
                hit = hitNpc;
                hitSomething = true;
            }
        }

        // No PC: F interage com NPC.
        // No VR: botão A interage com NPC ou pega objetos.
        bool solicitouInteracaoVR =
            ModoVR &&
            ModoJogoManager.Instance?.InterfaceConsomeInteracaoVR != true &&
            ((vrInteractAction != null && vrInteractAction.action != null
                && vrInteractAction.action.WasPressedThisFrame())
                || OVRInput.GetDown(OVRInput.RawButton.A, OVRInput.Controller.RTouch));

        if (cartaoHotel != null)
        {
            ClearLast();
            if (modalAvisoMouse != null)
                modalAvisoMouse.SetActive(false);

            bool solicitouColeta = ModoVR ? solicitouInteracaoVR : Input.GetMouseButtonDown(1);
            if (solicitouColeta && hitSomething && hit.collider.GetComponentInParent<CartaoQuartoHotel>() == cartaoHotel)
                cartaoHotel.TentarRecolher();

            return;
        }

        if (mesaHome != null)
        {
            ClearLast();
            if (modalAvisoMouse != null)
                modalAvisoMouse.SetActive(false);

            if (hitSomething && (ModoVR ? solicitouInteracaoVR : Input.GetMouseButtonDown(0)))
                mesaHome.TentarInteragirComMesa(hit.collider);

            return;
        }

        if (etapaRestaurant != null)
        {
            if (BotaoConfiguracoes.DialogoSuspenso)
            {
                MostrarAvisoRefeicao(false);
                ClearLast();
                return;
            }
            if (!ModoVR && etapaRestaurant.MirarRefeicao(ray, hitSomething ? hit.distance : distance, interactLayer, out var refeicao))
            {
                hit = refeicao;
                hitSomething = true;
            }
            bool mirandoRefeicao = hitSomething && etapaRestaurant.AlvoDaRefeicao(hit.collider);
            var destaque = mirandoRefeicao ? etapaRestaurant.DestaqueRefeicao : null;
            var conjunto = hitSomething && etapaRestaurant.PodeMirarConjuntoNaEtapa(hit.collider) ? etapaRestaurant : null;
            AtualizarDestaqueRestaurant(conjunto, destaque);
            bool mostrarAvisoDesktop = !ModoVR && mirandoRefeicao;
            MostrarAvisoRefeicao(mostrarAvisoDesktop);
            if (!mostrarAvisoDesktop && modalAvisoMouse != null)
                modalAvisoMouse.SetActive(false);

            if (hitSomething && (ModoVR ? solicitouInteracaoVR : Input.GetMouseButtonDown(0)))
                etapaRestaurant.TentarConfirmar(hit.collider);
            return;
        }

        if (!GameProgress.EstaEmDialogo && hitSomething && MissionManager.Instance?.UsaCatalogoRestaurant == true
            && ModoJogoManager.Instance?.uiMode != true)
        {
            InteracaoRestaurant mesaRestaurant = InteracaoRestaurant.MesaDoAlvo(hit.collider);
            if (mesaRestaurant != null && mesaRestaurant.PodeSentar(hit.collider))
            {
                AtualizarDestaqueRestaurant(mesaRestaurant.AtendimentoDisponivel ? mesaRestaurant : null, null);
                if (modalAvisoMouse != null)
                    modalAvisoMouse.SetActive(false);

                if (ModoVR ? solicitouInteracaoVR : Input.GetMouseButtonDown(0))
                    mesaRestaurant.TentarSentar();
                return;
            }
        }

        DestacarObjeto h = null;
        InteracaoNPC npc = null; //caso colida com um NPC
        GameObject novoObjeto = null; //caso colida com um objeto interativo
        bool podeInteragirObjeto = false;

        //se colidiu com algo
        if (hitSomething) 
        {
            GameObject obj = hit.collider.gameObject;

            h = obj.GetComponentInParent<DestacarObjeto>();
            npc = obj.GetComponentInParent<InteracaoNPC>();

            if (npc != null)
            {
                if (!NpcDisponivel(npc) || (ModoVR && ModoJogoManager.Instance?.InterfaceConsomeInteracaoVR == true))
                {
                    h = null;
                    npc = null;
                }
                else if (ModoVR || npc is VisitorCenterNPC)
                    h = PrepararDestaqueNpc(npc);
            }
            else if (h != null && sessao.Permite("Market") && AlvoMarket(obj))
            {
                novoObjeto = obj;
                podeInteragirObjeto = true;
            }
            else
            {
                h = null;
            }
        }

        // Atualiza o destaque e os avisos quando o alvo muda.
        if (h != lastHighlighted || npc != lastNPC || novoObjeto != objetoAtual || conjuntoRestaurant != null)
        {
            ClearLast();

            lastNPC = npc;
            objetoAtual = novoObjeto;
            lastHighlighted = h;
            if (lastHighlighted != null)
                lastHighlighted.SetHighlight(true);

            if (lastNPC != null && !ModoVR)
                lastNPC.MostrarAviso(true);

            if (lastNPC != null && ModoVR)
                MostrarAvisoTalk(true);
            else if (modalAvisoMouse != null)
                modalAvisoMouse.SetActive(!ModoVR && podeInteragirObjeto);
        }

        //Esse if lida com a interação com avatar pelo desktop e com o interação com o avatar ou pegar objetos pelo VR.
        if ((!ModoVR && Input.GetKeyDown(KeyCode.F)) || solicitouInteracaoVR)
        {
            if (lastNPC != null)
            {
                _ = lastNPC.Interagir();
            }
            else if (ModoVR && objetoAtual != null)
            {
                PegarObjetoAtual();
            }
        }

        // No PC, mantém o clique esquerdo para pegar objetos.
        if (!ModoVR && Input.GetMouseButtonDown(0))
        {
            if (objetoAtual != null && lastNPC == null)
                PegarObjetoAtual();
        }

        if (!hitSomething)
        {
            if (modalAvisoMouse != null)
                modalAvisoMouse.SetActive(false);

            ClearLast();
        }
    }

    private static bool ControleRastreadoRV(OVRInput.Controller controle)
    {
        if (OVRInput.GetControllerPositionTracked(controle)) return true;
        var lado = controle == OVRInput.Controller.RTouch ? XRNode.RightHand : XRNode.LeftHand;
        var dispositivo = InputDevices.GetDeviceAtXRNode(lado);
        return dispositivo.isValid && dispositivo.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool rastreado) && rastreado;
    }

    private bool AlvoDisponivelRV(Collider colisor, CartaoQuartoHotel cartao, InteracaoHome mesaHome,
        InteracaoRestaurant etapaRestaurant)
    {
        if (cartao != null) return colisor.GetComponentInParent<CartaoQuartoHotel>() == cartao;
        if (mesaHome != null) return mesaHome.CorrespondeAMesa(colisor);
        if (etapaRestaurant != null)
            return etapaRestaurant.AlvoDaRefeicao(colisor) || etapaRestaurant.PodeMirarConjuntoNaEtapa(colisor);
        var npc = colisor.GetComponentInParent<InteracaoNPC>();
        if (npc != null) return NpcDisponivel(npc);
        if (MissionManager.Instance?.UsaCatalogoRestaurant == true
            && InteracaoRestaurant.MesaDoAlvo(colisor) is { } mesa && mesa != null && mesa.PodeSentar(colisor))
            return true;
        return SessaoCenario.Atual.Permite("Market") && colisor.GetComponentInParent<DestacarObjeto>() != null
            && AlvoMarket(colisor.gameObject);
    }

    private bool MirarAmbienteRV(Ray raio, float alcance, Transform jogador,
        System.Func<Collider, bool> ehAlvo, out RaycastHit alvo)
    {
        var hits = hitsRV;
        int quantidade = Physics.RaycastNonAlloc(raio, hits, alcance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        if (quantidade == hits.Length)
        {
            hits = Physics.RaycastAll(raio, alcance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            quantidade = hits.Length;
        }
        System.Array.Sort(hits, 0, quantidade, ordemHitsRV);
        var produtos = SessaoCenario.Atual.Permite("Market") ? ProdutoManager.Instance : null;
        bool dentroDoVolumeHortifruti = false;
        for (int i = 0; i < quantidade; i++)
        {
            var hit = hits[i];
            var colisor = hit.collider;
            if (colisor == null || (jogador != null && colisor.transform.IsChildOf(jogador))) continue;
            if (ehAlvo(colisor) && (!dentroDoVolumeHortifruti || produtos.EhProdutoHortifrutiDisponivel(colisor)))
            {
                alvo = hit;
                return true;
            }
            // A ray that starts inside the display does not hit the enclosing collider.
            if (produtos != null && (produtos.EhVolumeExpositorHortifruti(colisor)
                || produtos.EhDecoracaoHortifrutiNoB1(colisor, hit.point)))
            {
                dentroDoVolumeHortifruti = true;
                continue;
            }
            if (!colisor.isTrigger) break;
        }
        alvo = default;
        return false;
    }

    private bool TentarAtingirNpcForaDaMascara(Ray raio, float alcance, out RaycastHit hit)
    {
        int outrasCamadas = Physics.DefaultRaycastLayers & ~interactLayer.value;
        if (!Physics.Raycast(raio, out hit, alcance, outrasCamadas, QueryTriggerInteraction.Ignore))
            return false;

        var npc = hit.collider.GetComponentInParent<InteracaoNPC>();
        return NpcDisponivel(npc);
    }

    private static bool NpcDisponivel(InteracaoNPC npc)
    {
        if (npc == null || !npc.PertenceAoCenarioAtivo)
            return false;

        // A cesta faz parte da entrada no Market, independentemente da camada do NPC.
        if (npc.Cenario == "Market" && MissionManager.Instance?.MissaoConcluida("pegar_cesta") != true)
            return false;

        return npc.PodeInteragir();
    }

    private static GameObject EncontrarCesta(GameObject objeto)
    {
        for (Transform alvo = objeto.transform; alvo != null; alvo = alvo.parent)
        {
            if (alvo.name == "shopping_basket" || alvo.name.StartsWith("shopping_basket (", System.StringComparison.Ordinal))
                return alvo.gameObject;
        }
        return null;
    }

    private static bool AlvoMarket(GameObject objeto)
    {
        var sacola = objeto.GetComponentInParent<SacolaInterativaScript>();
        var produto = objeto.GetComponentInParent<ProdutoInterativo>();
        return (sacola != null && sacola.PodeRecolher)
            || (produto != null && produto.podePegar)
            || (MissionManager.Instance?.MissaoAtiva("pegar_cesta") == true && EncontrarCesta(objeto) != null);
    }

    private void PegarObjetoAtual()
    {
        if (!SessaoCenario.Atual.Permite("Market") || objetoAtual == null || !AlvoMarket(objetoAtual))
            return;

        SacolaInterativaScript sacola =
            objetoAtual.GetComponentInParent<SacolaInterativaScript>();

        if (sacola != null)
        {
            sacola.PegarSacola();

            if (modalAvisoMouse != null)
                modalAvisoMouse.SetActive(false);

            ClearLast();
            return;
        }

        ProdutoInterativo produto =
            objetoAtual.GetComponentInParent<ProdutoInterativo>();

        GameObject cesta = produto == null ? EncontrarCesta(objetoAtual) : null;

        if (produto != null)
        {
            if (ProdutoManager.Instance != null)
                ProdutoManager.Instance.RegistrarProduto(produto);

            produto.gameObject.SetActive(false);
        }
        else if (cesta != null)
        {
            cestasRecolhidas.Add(cesta);
            cesta.SetActive(false);

            RoteiroMarketDinamico.RegistrarCesta(MarcoCestaCheckpoint());
        }

        if (MissionManager.NivelMarketIntermediario(DadosJogador.nivelUsuario))
        {
            if (produto == null && cesta != null)
                MissionManager.Instance?.RegistrarCestaMarketIntermediario();
        }
        // Mantém a lógica original de conclusão da primeira missão nos demais níveis.
        else if (cesta != null && MissionManager.Instance?.MissaoAtiva("pegar_cesta") == true)
        {
            MissionManager.Instance.ConcluirMissaoMarket("pegar_cesta", "marco_fluxo", "cesta_coletada");
            if (!MissionManager.Instance.UsaCatalogoMarket)
            {

                MissionManager.Instance.AdicionarMissao(
                    "falar_atendente",
                    "Talk to the market attendant",
                    "Fale com o atendente do mercado"
                );

                MissionManager.Instance.AdicionarMissao(
                    "falar_padaria",
                    "Talk to the bakery attendant",
                    "Fale com o atendente da padaria"
                );
            }
        }

        if (modalAvisoMouse != null)
            modalAvisoMouse.SetActive(false);

        ClearLast();
    }

    private void AtualizarDestaqueRestaurant(InteracaoRestaurant conjunto, DestacarObjeto destaque)
    {
        if (conjuntoRestaurant == conjunto && lastHighlighted == destaque && lastNPC == null && objetoAtual == null)
            return;
        ClearLast();
        conjuntoRestaurant = conjunto;
        if (conjunto != null) conjunto.DestacarConjunto(true);
        lastHighlighted = destaque;
        if (destaque != null) destaque.SetHighlight(true);
    }

    private void ClearLast()
    {
        MostrarAvisoTalk(false);
        if (conjuntoRestaurant != null) conjuntoRestaurant.DestacarConjunto(false);
        conjuntoRestaurant = null;
        if (lastHighlighted != null)
            lastHighlighted.SetHighlight(false);

        if (lastNPC != null)
            lastNPC.MostrarAviso(false);

        lastHighlighted = null;
        lastNPC = null;
        objetoAtual = null;
    }
}
