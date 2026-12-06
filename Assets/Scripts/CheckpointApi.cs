using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

internal sealed class CheckpointApi
{
    private static readonly HttpClient HttpCompartilhado = new HttpClient();
    private readonly HttpClient http;
    private readonly Uri url;
    private readonly SessionManager sessao;
    private readonly int conta;
    internal string Ambiente => url.AbsoluteUri;

    internal CheckpointApi(string backend, SessionManager sessao, int conta, HttpClient http = null)
    {
        url = new Uri(backend.TrimEnd('/') + "/", UriKind.Absolute);
        this.sessao = sessao;
        this.conta = conta;
        this.http = http ?? HttpCompartilhado;
    }

    internal Task<JObject> RoteiroInicial(int cenario, string nivel, CancellationToken ct) =>
        Enviar($"api/scripts/{cenario}/{Uri.EscapeDataString(nivel)}", null, ct);

    internal Task<JObject> RoteiroPorVersao(long versao, CancellationToken ct) =>
        Enviar($"api/scripts/versions/{versao}", null, ct);

    internal Task<JObject> Estado(CancellationToken ct) =>
        LerEstadoComTentativas(token => Enviar("api/game/state?schema_version=1", null, token, aplicarPrazo: false),
            () => sessao.AuthenticatedUserId == conta, TimeSpan.FromSeconds(15), ct,
            (mensagem, aviso) =>
            {
                if (aviso) UnityEngine.Debug.LogWarning(mensagem);
                else UnityEngine.Debug.Log(mensagem);
            });

    internal static async Task<JObject> LerEstadoComTentativas(Func<CancellationToken, Task<JObject>> ler,
        Func<bool> contaAtual, TimeSpan duracao, CancellationToken ct, Action<string, bool> registrar = null)
    {
        for (int tentativa = 1; ; tentativa++)
        {
            ct.ThrowIfCancellationRequested();
            if (!contaAtual()) throw new OperationCanceledException("A conta autenticada mudou.");
            using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
            prazo.CancelAfter(duracao);
            var tempo = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                var estado = await ler(prazo.Token);
                prazo.Token.ThrowIfCancellationRequested();
                if (!contaAtual()) throw new OperationCanceledException("A conta autenticada mudou.");
                registrar?.Invoke($"[Checkpoint] leitura remota concluída; tentativa={tentativa} duração_ms={tempo.ElapsedMilliseconds}.", false);
                return estado;
            }
            catch (Exception erro) when (!ct.IsCancellationRequested && contaAtual() &&
                (erro is OperationCanceledException || erro is HttpRequestException
                    || erro is CheckpointApiException api && api.Status is 408 or 502 or 503 or 504))
            {
                string motivo = prazo.IsCancellationRequested ? "timeout" : "conexão temporária";
                registrar?.Invoke($"[Checkpoint] leitura remota: {motivo}; tentativa={tentativa} duração_ms={tempo.ElapsedMilliseconds}.", true);
                if (tentativa == 2)
                    throw new HttpRequestException("A leitura remota do checkpoint falhou nas duas tentativas.", erro);
            }
        }
    }

    internal Task<JObject> Assumir(string escritor, string claim, long esperada, CancellationToken ct) =>
        Enviar("api/game/save", new JObject {
            ["schema_version"] = 1, ["operation"] = "claim", ["writer_id"] = escritor,
            ["claim_id"] = claim, ["expected_writer_epoch"] = esperada
        }, ct);

    internal Task<JObject> Salvar(string escritor, string vinculo, long geracao, CheckpointPendente pendente,
        CancellationToken ct) =>
        Enviar("api/game/save", new JObject {
            ["schema_version"] = 1, ["writer_id"] = escritor, ["checkpoint_binding"] = vinculo,
            ["writer_epoch"] = geracao, ["base_revision"] = pendente.Base, ["save_id"] = pendente.Id,
            ["checkpoint"] = pendente.Estado.DeepClone()
        }, ct);

    internal Task<JObject> LerPilotoDinamico(CancellationToken ct, int? cenario = null) =>
        Enviar(cenario.HasValue ? $"api/game/editor-dynamic/pilot?selection_scenario={cenario}" : "api/game/editor-dynamic/pilot", null, ct);

    internal Task<JObject> AbrirDinamicoPublicado(CancellationToken ct, int? cenario = null, string admissao = null) =>
        Enviar(cenario.HasValue ? $"api/game/dynamic/open?scenario={cenario}" : "api/game/dynamic/open", null, ct, admissao: admissao);

    private static string RotaDinamica(string visita, bool publicado) =>
        publicado ? $"api/game/dynamic/visits/{visita}" : $"api/game/editor-dynamic/{visita}";

    internal Task<JObject> LerDinamicoEmTeste(string visita, CancellationToken ct, bool publicado = false) =>
        Enviar(RotaDinamica(visita, publicado), null, ct);

    internal Task<JObject> SalvarDinamicoEmTeste(string visita, JObject envio, CancellationToken ct, bool publicado = false) =>
        Enviar(RotaDinamica(visita, publicado), envio, ct, aplicarPrazo: false, reciboCompleto: true);

    private async Task<JObject> Enviar(string rota, JObject corpo, CancellationToken ct, bool aplicarPrazo = true,
        bool reciboCompleto = false, string admissao = null)
    {
        using (var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct))
        {
            if (aplicarPrazo) prazo.CancelAfter(TimeSpan.FromSeconds(8));
            for (int tentativa = 0; tentativa < 2; tentativa++)
            {
                if (sessao.AuthenticatedUserId != conta)
                    throw new OperationCanceledException("A conta autenticada mudou.");
                if (tentativa > 0 || sessao.AccessToken == null)
                {
                    var refresh = await sessao.RefreshAsync(prazo.Token);
                    if (!refresh.IsSuccess && (refresh.Error?.Type == AuthenticationFailureType.Connection
                        || refresh.Error?.Type == AuthenticationFailureType.Server))
                        throw new HttpRequestException("Não foi possível renovar a sessão do checkpoint.");
                    if (!refresh.IsSuccess || sessao.AuthenticatedUserId != conta)
                        throw new CheckpointApiException(401, "checkpoint_auth");
                }
                using (var request = new HttpRequestMessage(corpo == null ? HttpMethod.Get : HttpMethod.Post, new Uri(url, rota)))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sessao.AccessToken);
                    if (admissao != null) request.Headers.Add("X-TCC-Dynamic-Admission", admissao);
                    if (reciboCompleto) request.Headers.Add("X-TCC-Checkpoint-Receipt", "state");
                    if (corpo != null)
                        request.Content = new StringContent(corpo.ToString(Formatting.None), Encoding.UTF8, "application/json");
                    using (var resposta = await http.SendAsync(request, prazo.Token))
                    {
                        if ((int)resposta.StatusCode == 401 && tentativa == 0)
                            continue;
                        string json = await resposta.Content.ReadAsStringAsync();
                        prazo.Token.ThrowIfCancellationRequested();
                        if (sessao.AuthenticatedUserId != conta)
                            throw new OperationCanceledException("A resposta pertence a outra conta.");

                        if (!resposta.IsSuccessStatusCode)
                        {
                            string codigo = null;
                            try { codigo = (string)JObject.Parse(json)["error"]?["code"]; }
                            catch (JsonException) { }
                            throw new CheckpointApiException((int)resposta.StatusCode, codigo);
                        }
                        return JObject.Parse(json)["data"] as JObject
                            ?? throw new JsonException("Resposta de checkpoint sem data.");
                    }
                }
            }
        }
        throw new CheckpointApiException(401, "checkpoint_auth");
    }
}

internal sealed class CheckpointApiException : Exception
{
    internal readonly int Status;
    internal readonly string Codigo;

    internal CheckpointApiException(int status, string codigo) : base($"Checkpoint HTTP {status} ({codigo}).")
    {
        Status = status;
        Codigo = codigo;
    }
}
