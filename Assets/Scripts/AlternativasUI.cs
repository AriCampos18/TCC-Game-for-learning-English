using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AlternativasUI : MonoBehaviour
{
    public Button[] botoes;

    private int respostaSelecionada = -1;

    public TextMeshProUGUI textoFeedback;
    private ExercicioAlternativas exercicio;

    private Color32 corNormal = new Color32(255, 255, 255, 255);
    private Color32 corSelecionada = new Color32(220, 235, 255, 255);
    private Color32 corCorreta = new Color32(200, 230, 201, 255);
    private Color32 corErrada = new Color32(255, 205, 210, 255);

    // ✨ NOVAS VARIÁVEIS PARA CONTROLE DE CHANCES
    private int tentativasRestantes = 3; 

    public void Setup(ExercicioAlternativas ex)
    {
        exercicio = ex;
        tentativasRestantes = 3;

        LimparSelecao();

        for (int i = 0; i < botoes.Length; i++)
        {
            int index = i;
            Button botao = botoes[i];
            bool temOpcao = i < ex.alternativas.Count;
            botao.onClick.RemoveAllListeners();
            botao.interactable = temOpcao;
            botao.gameObject.SetActive(temOpcao);
            if (!temOpcao) continue;
            botao.GetComponentInChildren<TextMeshProUGUI>(true).text = ex.alternativas[i];
            botao.onClick.AddListener(() => Selecionar(index));
        }
    }

    public void LimparSelecao()
    {
        respostaSelecionada = -1;

        for (int i = 0; i < botoes.Length; i++)
        {
            botoes[i].image.color = corNormal;
        }

        MostrarFeedback(string.Empty);
    }

    void Selecionar(int index)
    {
        respostaSelecionada = index;

        for (int i = 0; i < botoes.Length; i++)
            botoes[i].image.color = corNormal;

        botoes[index].image.color = corSelecionada;
    }

    public void MostrarResultadoVisual()
    {
        if (respostaSelecionada == -1) return;

        if (EstaCorreto())
            botoes[respostaSelecionada].image.color = corCorreta;
        else
            botoes[respostaSelecionada].image.color = corErrada;
    }

    public void BloquearAlternativas()
    {
        for (int i = 0; i < botoes.Length; i++)
        {
            botoes[i].interactable = false;
        }
    }

    public void LiberarAlternativas()
    {
        for (int i = 0; i < botoes.Length; i++)
        {
            botoes[i].interactable = exercicio != null && i < exercicio.alternativas.Count;
        }
    }

    public void MostrarFeedback(string mensagem, bool? correto = null)
    {
        if (textoFeedback != null)
        {
            textoFeedback.text = mensagem;
            textoFeedback.color = CoresFeedbackExercicio.Para(correto);
        }
    }
    
    public bool Respondeu()
    {
        return respostaSelecionada != -1;
    }

    internal string ObterRespostaSelecionada() =>
        Respondeu() ? exercicio.alternativas[respostaSelecionada] : null;

    public bool EstaCorreto()
    {
        return respostaSelecionada == exercicio.alternativaCorreta;
    }

    // ✨ MÉTODOS AUXILIARES PARA O MODAL CONSULTAR AS CHANCES
    public void ReduzirTentativa()
    {
        tentativasRestantes--;
    }

    public int ObterTentativasRestantes()
    {
        return tentativasRestantes;
    }
}
