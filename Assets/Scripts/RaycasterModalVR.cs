using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class RaycasterModalVR : GraphicRaycaster
{
    internal static readonly Dictionary<int, RectTransform> PaineisPorPonteiro = new();
    private static readonly List<RaycastResult> candidatos = new();
    private static bool coletando;
    private Canvas canvasLocal;

    public override Camera eventCamera
    {
        get
        {
            if (ModoJogoManager.Instance != null && ModoJogoManager.Instance.ModoVR)
            {
                if (canvasLocal == null) canvasLocal = GetComponent<Canvas>();
                if (canvasLocal != null && canvasLocal.rootCanvas.worldCamera != null)
                    return canvasLocal.rootCanvas.worldCamera;
            }
            return base.eventCamera;
        }
    }

    public override void Raycast(PointerEventData evento, List<RaycastResult> resultados)
    {
        var manager = ModoJogoManager.Instance;
        if (coletando || manager == null || !manager.ModoVR)
        {
            base.Raycast(evento, resultados);
            return;
        }

        if (!PaineisPorPonteiro.TryGetValue(evento.pointerId, out var painel) ||
            painel == null || !ModoJogoManager.PermitePonteiro(painel))
            return;

        if (canvasLocal == null) canvasLocal = GetComponent<Canvas>();
        var canvasPainel = painel.GetComponent<Canvas>();
        if (canvasLocal == null || canvasPainel == null || canvasLocal != canvasPainel.rootCanvas)
            return;

        if (manager.SoltandoPonteiroAdministrativo(evento.pointerId, painel)
            && TentarSolturaDeBotaoAdministrativo(evento, painel, canvasLocal, out var pressionado))
        {
            pressionado.index = resultados.Count;
            resultados.Add(pressionado);
            return;
        }

        // Collect the normal, globally sorted uGUI raycast on behalf of this root.
        // A foreground graphic owned by another modal occludes this pointer.
        var sistema = EventSystem.current;
        if (sistema == null) return;

        var cameraDeProjecao = canvasLocal.worldCamera;
        coletando = true;
        try
        {
            sistema.RaycastAll(evento, candidatos);
            foreach (var candidato in candidatos)
            {
                if (candidato.module is not GraphicRaycaster || candidato.gameObject == null) continue;
                var alvo = candidato.gameObject.transform;
                if (!BotaoConfiguracoes.PermitePonteiro(alvo)) continue;
                var canvasAlvo = alvo.GetComponentInParent<Canvas>();
                if (canvasAlvo == null || canvasAlvo.rootCanvas != canvasLocal) continue;
                var dono = manager.PainelDe(alvo);
                if (dono != painel && !manager.PodeUsarEngrenagemPeloRaioDaSelecao(painel, alvo))
                {
                    // A foreign decoration has no pointer target on the Meta surface.
                    // Keep real foreground controls as occluders.
                    if (dono != null && (alvo.GetComponentInParent<Selectable>() != null
                        || alvo.GetComponentInParent<ScrollRect>() != null))
                        break;
                    continue;
                }
                var resultado = candidato;
                resultado.index = resultados.Count;
                resultados.Add(resultado);
                if (manager.DiagnosticoUiRV && evento.pointerPress != null
                    && evento.pointerCurrentRaycast.gameObject != alvo.gameObject)
                    Debug.Log($"[RV/UI] quadro={Time.frameCount} ponteiro={evento.pointerId} " +
                        $"pressionado={evento.pointerPress.name} alvo={alvo.name} arrastando={evento.dragging}", painel);
                manager.RegistrarRaycastCampoRV(evento.pointerId, alvo, evento.position, cameraDeProjecao);
                break;
            }
        }
        finally
        {
            candidatos.Clear();
            coletando = false;
        }
    }

    // The Meta module records the press raycast. Keep that hit until it processes the
    // release of a form button, while preserving cancellation and scrolling.
    internal static bool TentarSolturaDeBotaoAdministrativo(PointerEventData evento, RectTransform painel,
        Canvas raiz, out RaycastResult resultado)
    {
        resultado = evento.pointerPressRaycast;
        if (!evento.eligibleForClick || evento.dragging || evento.pointerPress == null
            || resultado.gameObject == null || !evento.pointerPress.TryGetComponent<Button>(out var botao)
            || !botao.isActiveAndEnabled || !botao.IsInteractable() || !botao.transform.IsChildOf(painel)
            || botao.GetComponentInParent<ScrollRect>() != null
            || !resultado.gameObject.transform.IsChildOf(botao.transform))
            return false;

        var canvas = resultado.gameObject.GetComponentInParent<Canvas>();
        return canvas != null && canvas.rootCanvas == raiz;
    }
}
