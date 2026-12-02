#if UNITY_EDITOR
using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

internal sealed class ReiniciarContaTesteWindow : EditorWindow
{
    private const string Branch = "br-summer-union-b5kl84pz";
    private static readonly string[] Niveis = { "A1", "A1-A2", "A2", "A2-B1", "B1" };
    private static readonly string[] Cenarios = {
        "Nenhum — selecionar após o login", "Market", "Airport", "Clothing Store", "Hotel",
        "Home", "Visitor Center", "Restaurant", "College"
    };
    private string backend = "http://localhost:5000/";
    private string administrador = "", senha = "", mensagem = "";
    private AuthenticationTokens tokens;
    private Uri ambiente;
    private (int id, string nome)[] contas = Array.Empty<(int, string)>();
    private int conta, nivel, cenario;
    private bool ocupado;
    private CheckpointLocal limpezaPendente;

    [MenuItem("TCC/Reiniciar progresso de conta de teste")]
    private static void Abrir() => GetWindow<ReiniciarContaTesteWindow>("Contas de teste");

    private void OnGUI()
    {
        bool jogando = EditorApplication.isPlayingOrWillChangePlaymode;
        if (jogando) EditorGUILayout.HelpBox("Saia do Play Mode para usar esta ferramenta.", MessageType.Info);
        using (new EditorGUI.DisabledScope(jogando || ocupado))
        {
            using (new EditorGUI.DisabledScope(tokens != null || limpezaPendente != null))
            {
                backend = EditorGUILayout.TextField("Backend de desenvolvimento", backend);
                administrador = EditorGUILayout.TextField("Administrador", administrador);
                senha = EditorGUILayout.PasswordField("Senha", senha);
                if (GUILayout.Button("Autenticar e verificar tcc-test"))
                    Executar(Conectar);
            }

            if (limpezaPendente != null)
            {
                if (GUILayout.Button("Repetir somente a limpeza local"))
                    Executar(() => { Limpar(); return Task.CompletedTask; });
            }
            else if (tokens != null)
            {
                if (contas.Length > 0)
                {
                    conta = EditorGUILayout.Popup("Conta de teste", conta,
                        contas.Select(c => $"{c.nome} (#{c.id})").ToArray());
                    nivel = EditorGUILayout.Popup("Nível inicial", nivel, Niveis);
                    cenario = EditorGUILayout.Popup("Cenário inicial", cenario, Cenarios);
                    var alvo = contas[conta];
                    if (GUILayout.Button("Reiniciar progresso") && EditorUtility.DisplayDialog(
                        "Confirmar reinício",
                        $"Apagar o progresso de {alvo.nome} (#{alvo.id}) na tcc-test ({Branch}) e iniciar em {Niveis[nivel]}?\nCenário inicial: {Cenarios[cenario]}",
                        "Reiniciar", "Cancelar"))
                        Executar(Reiniciar);
                }
                if (GUILayout.Button("Desconectar administrador"))
                    Executar(Desconectar);
            }
        }
        if (!string.IsNullOrEmpty(mensagem))
            EditorGUILayout.HelpBox(mensagem, MessageType.Info);
    }

    private async void Executar(Func<Task> acao)
    {
        ocupado = true;
        try { await acao(); }
        catch (Exception erro) { mensagem = erro.Message; }
        finally
        {
            ocupado = false;
            if (this != null) Repaint();
        }
    }

    private async Task Conectar()
    {
        string credencial = senha;
        senha = "";
        if (!Uri.TryCreate(backend.TrimEnd('/') + "/", UriKind.Absolute, out ambiente)
            || (ambiente.Scheme != Uri.UriSchemeHttps && !(ambiente.IsLoopback && ambiente.Scheme == Uri.UriSchemeHttp))
            || !string.IsNullOrEmpty(ambiente.UserInfo) || !string.IsNullOrEmpty(ambiente.Query)
            || !string.IsNullOrEmpty(ambiente.Fragment))
            throw new InvalidOperationException("Use HTTPS ou um backend HTTP local.");
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var auth = new AuthenticationManager(ambiente.AbsoluteUri, new HttpClientHandler { AllowAutoRedirect = false });
        var login = await auth.LoginAsync(administrador, credencial, prazo.Token);
        if (!login.IsSuccess) throw new InvalidOperationException(login.Error.Message);
        tokens = login.Value;
        try
        {
            var data = await Enviar(null);
            contas = ((JArray)data["accounts"]).Select(c => ((int)c["id"], (string)c["username"])).ToArray();
            conta = 0;
            mensagem = contas.Length == 0 ? "Nenhuma conta de teste elegível." : "Branch tcc-test confirmada.";
        }
        catch
        {
            await Desconectar();
            throw;
        }
    }

    private async Task Reiniciar()
    {
        var alvo = contas[conta];
        int cenarioId = cenario == 0 ? 0 : SessaoCenario.Id(Cenarios[cenario]);
        var pedido = new JObject {
            ["account_id"] = alvo.id, ["username"] = alvo.nome, ["level"] = Niveis[nivel], ["branch"] = Branch
        };
        if (cenarioId != 0)
            pedido["scenario_id"] = cenarioId;
        var data = await Enviar(pedido);
        if ((int?)data["account_id"] != alvo.id)
            throw new InvalidOperationException("O recibo do reinício pertence a outra conta.");
        limpezaPendente = new CheckpointLocal(Application.persistentDataPath, alvo.id, ambiente.AbsoluteUri);
        Limpar();
    }

    private void Limpar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("O reinício remoto foi concluído. Saia do Play Mode para limpar o cache local.");
        try { limpezaPendente.LimparContaDeTeste(); }
        catch (Exception erro) when (erro is System.IO.IOException || erro is UnauthorizedAccessException)
        {
            throw new InvalidOperationException("Reinício remoto concluído. Falha ao limpar o cache local. Repita somente a limpeza.", erro);
        }
        limpezaPendente = null;
        mensagem = "Progresso reiniciado e cache local limpo. Entre com a conta de teste para continuar.";
    }

    private async Task Desconectar()
    {
        var sessao = tokens;
        tokens = null;
        contas = Array.Empty<(int, string)>();
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        using var auth = new AuthenticationManager(ambiente.AbsoluteUri, new HttpClientHandler { AllowAutoRedirect = false });
        await auth.LogoutAsync(sessao.RefreshToken, prazo.Token);
        mensagem = "Administrador desconectado.";
    }

    private async Task<JObject> Enviar(JObject corpo)
    {
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            { Timeout = TimeSpan.FromSeconds(15) };
        using var pedido = new HttpRequestMessage(corpo == null ? HttpMethod.Get : HttpMethod.Post,
            new Uri(ambiente, "api/admin/test-progress"));
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        if (corpo != null)
            pedido.Content = new StringContent(corpo.ToString(Formatting.None), Encoding.UTF8, "application/json");
        using var resposta = await http.SendAsync(pedido);
        string json = await resposta.Content.ReadAsStringAsync();
        if (!resposta.IsSuccessStatusCode)
        {
            string detalhe = null;
            try { detalhe = (string)JObject.Parse(json)["error"]?["message"]; }
            catch (JsonException) { }
            throw new InvalidOperationException(detalhe ?? $"O backend recusou a operação ({(int)resposta.StatusCode}).");
        }
        var data = JObject.Parse(json)["data"] as JObject;
        if ((string)data?["branch"] != Branch)
            throw new InvalidOperationException("O backend não confirmou a branch tcc-test.");
        return data;
    }
}
#endif
