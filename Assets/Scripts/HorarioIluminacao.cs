using System;
using UnityEngine;
using UnityEngine.Rendering;

public class HorarioIluminacao : MonoBehaviour
{
    [Serializable]
    private sealed class PerfilIluminacao
    {
        [ColorUsage(false)] public Color corDirecional;
        [Min(0f)] public float intensidadeDirecional;
        [ColorUsage(false)] public Color corAmbiente;
        [Min(0f)] public float intensidadeAmbiente;

        public PerfilIluminacao(Color corDirecional, float intensidadeDirecional,
            Color corAmbiente, float intensidadeAmbiente)
        {
            this.corDirecional = corDirecional;
            this.intensidadeDirecional = intensidadeDirecional;
            this.corAmbiente = corAmbiente;
            this.intensidadeAmbiente = intensidadeAmbiente;
        }
    }

    public Light directionalLight;

    [SerializeField] private PerfilIluminacao manha = new(
        new Color(1f, 0.9f, 0.7f), 0.8f, new Color(0.44f, 0.42f, 0.39f), 0.8f);
    [SerializeField] private PerfilIluminacao tarde = new(
        Color.white, 1.3f, new Color(0.45f, 0.45f, 0.45f), 0.9f);
    [SerializeField] private PerfilIluminacao noite = new(
        new Color(0.2f, 0.25f, 0.45f), 0.1f, new Color(0.31f, 0.33f, 0.39f), 0.8f);

    private int horaInicial;

    private void Start()
    {
        horaInicial = DateTime.Now.Hour;
        AplicarHorario();
    }

#if UNITY_EDITOR
    private bool perfilAlterado;

    private void OnValidate() => perfilAlterado = true;

    private void Update()
    {
        if (!perfilAlterado) return;
        perfilAlterado = false;
        AplicarHorario();
    }
#endif

    private void AplicarHorario()
    {
        PerfilIluminacao perfil;
        Vector3 angulos;
        if (horaInicial >= 6 && horaInicial < 12)
        {
            perfil = manha;
            angulos = new Vector3(20f, 50f, 0f);
        }
        else if (horaInicial >= 12 && horaInicial < 18)
        {
            perfil = tarde;
            angulos = new Vector3(45f, 135f, 0f);
        }
        else
        {
            perfil = noite;
            angulos = new Vector3(-20f, 135f, 0f);
        }

        if (directionalLight != null)
        {
            directionalLight.intensity = perfil.intensidadeDirecional;
            directionalLight.color = perfil.corDirecional;
            directionalLight.transform.rotation = Quaternion.Euler(angulos);
        }

        // Em Flat, o preenchimento vem da cor ambiente uniforme.
        Color ambiente = perfil.corAmbiente * perfil.intensidadeAmbiente;
        ambiente.a = 1f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambiente;
    }
}
