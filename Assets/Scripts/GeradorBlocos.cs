using UnityEngine;
using TMPro;

public class GeradorDeBlocos : MonoBehaviour
{
    public GameObject blocoPrefab;
    public Transform containerPalavras; // AreaPalavrasDisponiveis
    public Transform containerMontagem; // AreaDeMontagem

    public void CriarBlocosDasPalavras(string[] listaDePalavras)
    {
        // Remove blocos antigos de ambos os containers por segurança
        LimparContainers();

        // Cria novos blocos para cada palavra do vetor recebido
        foreach (string palavra in listaDePalavras)
        {
            GameObject novoBloco = Instantiate(blocoPrefab, containerPalavras);

            CanvasGroup cg = novoBloco.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = novoBloco.AddComponent<CanvasGroup>();
            }

            cg.interactable = true;
            cg.blocksRaycasts = true;

            TextMeshProUGUI textoComponente = novoBloco.GetComponentInChildren<TextMeshProUGUI>();
            if (textoComponente != null)
            {
                textoComponente.text = palavra;
            }

            // Adiciona e configura o comportamento de clique no bloco
            BlocoItem itemScript = novoBloco.GetComponent<BlocoItem>();
            if (itemScript == null)
            {
                itemScript = novoBloco.AddComponent<BlocoItem>();
            }
            
            itemScript.Setup(containerPalavras, containerMontagem);
        }
    }

    public void LimparContainers()
    {
        LimparContainer(containerPalavras);
        LimparContainer(containerMontagem);
    }

    private void LimparContainer(Transform container)
    {
        foreach (Transform filho in container)
        {
            filho.gameObject.SetActive(false);
            Destroy(filho.gameObject);
        }
    }
}