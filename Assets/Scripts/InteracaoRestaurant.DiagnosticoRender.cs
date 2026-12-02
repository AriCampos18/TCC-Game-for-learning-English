#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed partial class InteracaoRestaurant
{
    private const string PrefixoRenderEat = "[Restaurant/Eat Render]";
    private bool renderEatAtivo;
    private bool renderEatFalhaRegistrada;
    private int renderEatVisita, renderEatQuadro, renderEatAmostras;
    private float renderEatInicio, renderEatProximaAmostra;
    private readonly List<string> renderEatAvisos = new();
    private readonly HashSet<string> renderEatAvisosUnicos = new();
    private readonly Dictionary<Camera, int> renderEatCamerasPendentes = new();

    internal void IniciarDiagnosticoRenderEat()
    {
        try
        {
            if (!SessaoCenario.Atual.Permite("Restaurant") || SessaoCenario.Atual.Nivel != "A2") return;
            EncerrarDiagnosticoRenderEat();
            renderEatVisita = SessaoCenario.Atual.Versao;
            renderEatQuadro = -1;
            renderEatAmostras = 0;
            renderEatInicio = Time.unscaledTime;
            renderEatProximaAmostra = 0f;
            renderEatFalhaRegistrada = false;
            renderEatAvisos.Clear();
            renderEatAvisosUnicos.Clear();
            renderEatCamerasPendentes.Clear();
            renderEatAtivo = true;
            Application.logMessageReceived += RegistrarAvisoRenderEat;
            RenderPipelineManager.beginCameraRendering += CapturarInicioRenderEat;
            RenderPipelineManager.endCameraRendering += CapturarFimRenderEat;
        }
        catch (Exception erro) { FalhaRenderEat(erro); }
    }

    private void EncerrarDiagnosticoRenderEat()
    {
        if (!renderEatAtivo) return;
        renderEatAtivo = false;
        try
        {
            RenderPipelineManager.beginCameraRendering -= CapturarInicioRenderEat;
            RenderPipelineManager.endCameraRendering -= CapturarFimRenderEat;
            Application.logMessageReceived -= RegistrarAvisoRenderEat;
            EmitirAvisosRenderEat(Time.frameCount);
        }
        catch (Exception erro) { FalhaRenderEat(erro); }
    }

    private void RegistrarAvisoRenderEat(string mensagem, string pilha, LogType tipo)
    {
        try
        {
            if (!renderEatAtivo || mensagem.StartsWith(PrefixoRenderEat, StringComparison.Ordinal)
                || tipo is not (LogType.Warning or LogType.Error or LogType.Exception or LogType.Assert)
                || renderEatAvisosUnicos.Count >= 12)
                return;
            bool outline = pilha.IndexOf("Outline:", StringComparison.OrdinalIgnoreCase) >= 0
                || pilha.IndexOf("Outline.", StringComparison.OrdinalIgnoreCase) >= 0;
            bool malha = mensagem.IndexOf("isReadable", StringComparison.OrdinalIgnoreCase) >= 0
                || mensagem.IndexOf("Read/Write", StringComparison.OrdinalIgnoreCase) >= 0;
            if ((outline || malha) && renderEatAvisosUnicos.Add(mensagem))
                renderEatAvisos.Add($"quadroOrigem={Time.frameCount}; tipo={tipo}; outlineNaPilha={outline}; {mensagem}");
        }
        catch (Exception erro) { FalhaRenderEat(erro); }
    }

    private void EmitirAvisosRenderEat(int quadro)
    {
        if (renderEatAvisos.Count == 0) return;
        var avisos = renderEatAvisos.ToArray();
        renderEatAvisos.Clear();
        foreach (string aviso in avisos)
            Debug.Log($"{PrefixoRenderEat} quadroAmostra={quadro}; alertaUnity; {aviso}", this);
    }

    private void CapturarInicioRenderEat(ScriptableRenderContext _, Camera camera)
    {
        try
        {
            if (!renderEatAtivo) return;
            if (!SessaoCenario.Atual.Permite("Restaurant", renderEatVisita)
                || (Pendente != this && Time.unscaledTime - renderEatInicio > 10f))
            {
                EncerrarDiagnosticoRenderEat();
                return;
            }

            if (Pendente != this || etapa != Etapa.Comer || confirmado || camera == null
                || camera.cameraType != CameraType.Game)
                return;

            int quadro = Time.frameCount;
            if (renderEatQuadro != quadro)
            {
                bool movimentoNesteQuadro = quadroOlhar == quadro && entradaOlhar.sqrMagnitude > 0.0001f;
                if (renderEatAmostras >= 8 || (Time.unscaledTime < renderEatProximaAmostra
                    && (!movimentoNesteQuadro || renderEatAmostras >= 4)))
                    return;

                renderEatQuadro = quadro;
                renderEatAmostras++;
                renderEatProximaAmostra = Time.unscaledTime + (renderEatAmostras < 4 ? 0.7f : 3f);
                renderEatCamerasPendentes.Clear();
                var registro = new StringBuilder($"{PrefixoRenderEat} quadro={quadro}; captura={renderEatAmostras}; "
                    + $"UpdateQuadro={quadroOlhar}; olharExecutado={executouOlhar}; input={entradaOlhar.ToString("F4")}; "
                    + $"cameraAposUpdate={cameraAposOlhar.ToString("F4")}/{rotacaoAposOlhar.eulerAngles.ToString("F3")}; "
                    + $"GameView={Screen.width}x{Screen.height}");
                foreach (var ativa in Camera.allCameras)
                    if (ativa != null) registro.Append("\nativa: ").Append(ConfiguracaoCameraEat(ativa));
                Debug.Log(registro.ToString(), this);
                EmitirAvisosRenderEat(quadro);
            }

            renderEatCamerasPendentes[camera] = quadro;
            RegistrarCameraRenderEat(camera, quadro, "beginCameraRendering", incluirAlimentos: true);
        }
        catch (Exception erro) { FalhaRenderEat(erro); }
    }

    private void CapturarFimRenderEat(ScriptableRenderContext _, Camera camera)
    {
        try
        {
            if (!renderEatAtivo || camera == null || !renderEatCamerasPendentes.Remove(camera, out int quadro)
                || quadro != Time.frameCount)
                return;
            RegistrarCameraRenderEat(camera, quadro, "endCameraRendering", incluirAlimentos: false);
            EmitirAvisosRenderEat(quadro);
        }
        catch (Exception erro) { FalhaRenderEat(erro); }
    }

    private static string ConfiguracaoCameraEat(Camera camera)
    {
        var principal = Camera.main;
        var destino = camera.targetTexture;
        var dados = camera.GetComponent<UniversalAdditionalCameraData>();
        var configuracao = new StringBuilder(
            $"{camera.name}#{camera.GetEntityId()} tipo={camera.cameraType}; habilitada={camera.isActiveAndEnabled}; "
            + $"principal={principal == camera}; display={camera.targetDisplay}; depth={camera.depth}; "
            + $"destino={(destino != null ? destino.name : "display")}; rect={camera.rect}; pixels={camera.pixelRect}; "
            + $"near={camera.nearClipPlane}; far={camera.farClipPlane}; fov={camera.fieldOfView}; ortografica={camera.orthographic}; "
            + $"mask=0x{camera.cullingMask:X8}; clear={camera.clearFlags}; stereo={camera.stereoEnabled}/{camera.stereoTargetEye}");
        if (dados != null)
        {
            configuracao.Append($"; URP={dados.renderType}; antialias={dados.antialiasing}");
            if (dados.renderType == CameraRenderType.Base && dados.cameraStack is List<Camera> pilha)
                foreach (var sobreposta in pilha)
                    if (sobreposta != null) configuracao.Append($"; overlay={sobreposta.name}#{sobreposta.GetEntityId()}");
        }
        return configuracao.ToString();
    }

    private void RegistrarCameraRenderEat(Camera camera, int quadro, string etapaRender, bool incluirAlimentos)
    {
        var transformCamera = camera.transform;
        var controle = jogador != null ? jogador.GetComponent<FirstPlayerController>() : null;
        var cameraControlada = controle != null ? controle.playerCamera : null;
        var registro = new StringBuilder(
            $"{PrefixoRenderEat} quadro={quadro}; {etapaRender}; {ConfiguracaoCameraEat(camera)}; "
            + $"controlada={cameraControlada == transformCamera}; pos={transformCamera.position.ToString("F4")}; "
            + $"rot={transformCamera.eulerAngles.ToString("F3")}; local={transformCamera.localPosition.ToString("F4")}/"
            + $"{transformCamera.localEulerAngles.ToString("F3")}");
        if (cameraControlada == transformCamera && quadroOlhar == quadro)
            registro.Append($"; deltaDesdeUpdate={Vector3.Distance(transformCamera.position, cameraAposOlhar):F5}m/"
                + $"{Quaternion.Angle(transformCamera.rotation, rotacaoAposOlhar):F4}graus");
        AdicionarMatrizEat(registro, "view", camera.worldToCameraMatrix);
        AdicionarMatrizEat(registro, "projection", camera.projectionMatrix);
        AdicionarMatrizEat(registro, "nonJitteredProjection", camera.nonJitteredProjectionMatrix);
        AdicionarMatrizEat(registro, "gpuProjectionDisplay", GL.GetGPUProjectionMatrix(camera.projectionMatrix, false));
        AdicionarMatrizEat(registro, "gpuProjectionTexture", GL.GetGPUProjectionMatrix(camera.projectionMatrix, true));
        if (camera.stereoEnabled)
        {
            AdicionarMatrizEat(registro, "viewLeft", camera.GetStereoViewMatrix(Camera.StereoscopicEye.Left));
            AdicionarMatrizEat(registro, "projectionLeft", camera.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left));
            AdicionarMatrizEat(registro, "viewRight", camera.GetStereoViewMatrix(Camera.StereoscopicEye.Right));
            AdicionarMatrizEat(registro, "projectionRight", camera.GetStereoProjectionMatrix(Camera.StereoscopicEye.Right));
        }

        if (incluirAlimentos && refeicao != null)
            foreach (var renderer in refeicao.GetComponentsInChildren<Renderer>(false))
                if (renderer != null && renderer.enabled && !renderer.forceRenderingOff)
                    AdicionarBoundsEat(registro, camera, renderer, refeicao.transform);

        Debug.Log(registro.ToString(), this);
    }

    private static void AdicionarMatrizEat(StringBuilder registro, string nome, Matrix4x4 matriz)
    {
        registro.Append('\n').Append(nome).Append('=');
        for (int linha = 0; linha < 4; linha++)
        {
            if (linha > 0) registro.Append("; ");
            for (int coluna = 0; coluna < 4; coluna++)
            {
                if (coluna > 0) registro.Append(", ");
                registro.Append(matriz[linha, coluna].ToString("F7", CultureInfo.InvariantCulture));
            }
        }
    }

    private static void AdicionarBoundsEat(StringBuilder registro, Camera camera, Renderer renderer, Transform raizRefeicao)
    {
        Bounds bounds = renderer.bounds;
        var min = bounds.min;
        var max = bounds.max;
        var pontos = new Vector3[8];
        var profundidades = new float[8];
        var telaMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        var telaMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        float zMin = float.PositiveInfinity, zMax = float.NegativeInfinity;
        float near = camera.nearClipPlane;
        bool projetado = false;
        void Projetar(Vector3 ponto)
        {
            var pixel = camera.WorldToScreenPoint(ponto);
            telaMin = Vector2.Min(telaMin, new Vector2(pixel.x, pixel.y));
            telaMax = Vector2.Max(telaMax, new Vector2(pixel.x, pixel.y));
            projetado = true;
        }
        for (int i = 0; i < pontos.Length; i++)
        {
            pontos[i] = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y,
                (i & 4) == 0 ? min.z : max.z);
            float z = camera.WorldToScreenPoint(pontos[i]).z;
            profundidades[i] = z;
            zMin = Mathf.Min(zMin, z);
            zMax = Mathf.Max(zMax, z);
            if (z >= near) Projetar(pontos[i]);
        }
        // Clip the bounds edges against the near plane before projecting their envelope.
        for (int i = 0; i < pontos.Length; i++)
            for (int eixo = 1; eixo <= 4; eixo <<= 1)
            {
                int j = i ^ eixo;
                if (j <= i || (profundidades[i] >= near) == (profundidades[j] >= near)) continue;
                float t = (near - profundidades[i]) / (profundidades[j] - profundidades[i]);
                Projetar(Vector3.LerpUnclamped(pontos[i], pontos[j], t));
            }

        Transform raizModelo = renderer.transform;
        while (raizModelo.parent != null && raizModelo.parent != raizRefeicao)
            raizModelo = raizModelo.parent;
        var filtro = renderer.GetComponent<MeshFilter>();
        Mesh malha = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh : filtro != null ? filtro.sharedMesh : null;
        string nomeMalha = malha != null ? $"{malha.name}, legivel={malha.isReadable}" : "ausente";
        string tela = projetado ? $"{telaMin.ToString("F1")}..{telaMax.ToString("F1")}" : "atras do near plane";
        bool noFrustum = GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera), bounds);
        bool camadaVisivel = (camera.cullingMask & (1 << renderer.gameObject.layer)) != 0;
        registro.Append($"\nmodelo={raizModelo.name}; renderer={renderer.name}#{renderer.GetEntityId()}; malha={nomeMalha}; "
            + $"boundsCentro={bounds.center.ToString("F4")}; boundsTamanho={bounds.size.ToString("F4")}; "
            + $"boundsMin={min.ToString("F4")}; boundsMax={max.ToString("F4")}; "
            + $"distancia={Vector3.Distance(camera.transform.position, bounds.ClosestPoint(camera.transform.position)):F4}m; "
            + $"profundidade={zMin:F4}..{zMax:F4}; telaPx={tela}; frustum={noFrustum}; camadaVisivel={camadaVisivel}");
    }

    private void FalhaRenderEat(Exception erro)
    {
        if (renderEatFalhaRegistrada) return;
        renderEatFalhaRegistrada = true;
        try { Debug.LogWarning($"{PrefixoRenderEat} amostra descartada; {erro.GetType().Name}: {erro.Message}", this); }
        catch (Exception) { /* The diagnostic must not propagate failures from logging. */ }
    }
}
#endif
