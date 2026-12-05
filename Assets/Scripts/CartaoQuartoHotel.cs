using System.Linq;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CartaoQuartoHotel : MonoBehaviour
{
    internal static CartaoQuartoHotel Disponivel { get; private set; }
    internal bool Recolhido { get; private set; }
    private int quadroDisponibilizacao;
    private int visita;
    private System.Action aoRecolher;

    internal void Resetar()
    {
        aoRecolher = null;
        Recolhido = false;
        gameObject.SetActive(false);
    }

    internal void ResetarVisita(int versao)
    {
        if (visita == versao) Resetar();
    }

    internal bool Disponibilizar(System.Action registrarColeta = null)
    {
        if (!SessaoCenario.Atual.Permite("Hotel") || Disponivel != null)
            return false;

        gameObject.SetActive(true);
        if (!isActiveAndEnabled || !GetComponentsInChildren<Collider>().Any(colisor => colisor.enabled))
        {
            gameObject.SetActive(false);
            return false;
        }

        visita = SessaoCenario.Atual.Versao;
        quadroDisponibilizacao = Time.frameCount;
        aoRecolher = registrarColeta;
        Disponivel = this;
        return true;
    }

    internal bool TentarRecolher()
    {
        if (!SessaoCenario.Atual.Permite("Hotel", visita) || Disponivel != this || Recolhido || Time.frameCount <= quadroDisponibilizacao)
            return false;

        Recolhido = true;
        var registrar = aoRecolher;
        aoRecolher = null;
        gameObject.SetActive(false);
        registrar?.Invoke();
        return true;
    }

    private void OnDisable()
    {
        if (Disponivel == this)
            Disponivel = null;
    }
}
