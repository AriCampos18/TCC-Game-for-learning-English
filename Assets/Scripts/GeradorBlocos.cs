using UnityEngine;
using TMPro;
using UnityEngine.UI;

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
            // The parent flow owns the RectTransform size. The prefab layout still measures its label and padding.
            if (novoBloco.TryGetComponent<ContentSizeFitter>(out var ajuste))
                ajuste.enabled = false;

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
                var tamanho = novoBloco.GetComponent<LayoutElement>();
                if (tamanho == null) tamanho = novoBloco.AddComponent<LayoutElement>();
                tamanho.preferredWidth = Mathf.Max(48f, textoComponente.GetPreferredValues(palavra, 0f, 0f).x + 24f);
                tamanho.preferredHeight = 36f;
                textoComponente.fontSizeMax = textoComponente.fontSize;
                textoComponente.fontSizeMin = 14f;
                textoComponente.enableAutoSizing = true;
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
        while (container.childCount > 0)
        {
            Transform filho = container.GetChild(container.childCount - 1);
            filho.gameObject.SetActive(false);
            filho.SetParent(null, false);
            Destroy(filho.gameObject);
        }
    }
}
