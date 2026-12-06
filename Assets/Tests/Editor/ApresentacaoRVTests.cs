using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class ApresentacaoRVTests
{
    private const BindingFlags Interno = BindingFlags.NonPublic | BindingFlags.Instance;
    private const BindingFlags Estatico = BindingFlags.NonPublic | BindingFlags.Static;

    [TestCase(false, false, false, true, true)]
    [TestCase(true, false, false, true, false)]
    [TestCase(false, true, false, true, false)]
    [TestCase(false, false, true, true, false)]
    [TestCase(false, false, false, false, false)]
    public void LocomocaoRespeitaBloqueios(bool entrada, bool autenticacao, bool atividade, bool controle, bool esperado)
    {
        var calcular = typeof(ModoJogoManager).GetMethod("PodeLocomoverRV", Estatico);
        Assert.That(calcular.Invoke(null, new object[] { entrada, autenticacao, atividade, controle }), Is.EqualTo(esperado));
    }

    [TestCase(true, true, false, true)]
    [TestCase(false, true, false, false)]
    [TestCase(true, false, false, false)]
    [TestCase(true, true, true, false)]
    public void ToqueSoOcorreComTecladoMaoValidaESemControle(bool ativo, bool mao, bool controle, bool esperado)
    {
        var calcular = typeof(ModoJogoManager).GetMethod("PodeUsarToqueTecladoRV", Estatico);
        Assert.That(calcular.Invoke(null, new object[] { ativo, mao, controle }), Is.EqualTo(esperado));
    }

    [Test]
    public void InterfaceIgnoraOscilacoesECongelaDuranteInteracao()
    {
        var seguir = NovoSeguidor();
        Assert.That(seguir.Mover(Vector3.zero, Quaternion.identity), Is.True);
        Assert.That(seguir.Mover(new Vector3(0.015f, 0, 0), Yaw(3f)), Is.False);
        Assert.That(seguir.Mover(new Vector3(0.025f, 0, 0), Yaw(-5f)), Is.False);
        Assert.That(seguir.Mover(new Vector3(0.22f, 0, 0), Yaw(25f), congelar: true), Is.False);
        Assert.That(seguir.Posicao, Is.EqualTo(Vector3.zero));
    }

    [Test]
    public void InterfaceSegueSuavementeERealinhaEmTransporte()
    {
        var seguir = NovoSeguidor();
        seguir.Mover(Vector3.zero, Quaternion.identity);
        var destino = new Vector3(0.3f, 0f, 0f);
        Assert.That(seguir.Mover(destino, Yaw(20f)), Is.True);
        Assert.That(seguir.Posicao.x, Is.InRange(0.001f, 0.299f));
        for (int i = 0; i < 120; i++) seguir.Mover(destino, Yaw(20f));
        Assert.That(seguir.Posicao.x, Is.EqualTo(destino.x).Within(0.002f));
        destino = new Vector3(20f, 0f, 0f);
        seguir.Mover(destino, Quaternion.identity);
        Assert.That(seguir.Posicao, Is.EqualTo(destino));
    }

    [Test]
    public void RaioDoAmbienteRespeitaPrimeiroObstaculoSolido()
    {
        var raiz = new GameObject("Teste raio");
        var painel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var alvo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            painel.transform.position = new Vector3(1000f, 1000f, 1001f);
            alvo.transform.position = new Vector3(1000f, 1000f, 1003f);
            var obstaculo = painel.GetComponent<Collider>();
            var destino = alvo.GetComponent<Collider>();
            var emissor = raiz.AddComponent<RaioCentralInteracao>();
            var metodo = typeof(RaioCentralInteracao).GetMethod("MirarAmbienteRV", Interno);
            object[] args = { new Ray(new Vector3(1000f, 1000f, 1000f), Vector3.forward), 5f, raiz.transform,
                new Func<Collider, bool>(colisor => colisor == destino), default(RaycastHit) };
            Physics.SyncTransforms();
            Assert.That(metodo.Invoke(emissor, args), Is.False);

            obstaculo.isTrigger = true;
            Physics.SyncTransforms();
            Assert.That(metodo.Invoke(emissor, args), Is.True);
            Assert.That(((RaycastHit)args[4]).collider, Is.SameAs(destino));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(alvo);
            UnityEngine.Object.DestroyImmediate(painel);
            UnityEngine.Object.DestroyImmediate(raiz);
        }
    }

    private static Quaternion Yaw(float graus)
    {
        float metade = graus * Mathf.Deg2Rad * 0.5f;
        return new Quaternion(0f, Mathf.Sin(metade), 0f, Mathf.Cos(metade));
    }

    private static (Func<Vector3, Quaternion, bool, bool> Atualizar, Func<Vector3> LerPosicao) Criar()
    {
        var assembly = typeof(ModoJogoManager).Assembly;
        var tipo = assembly.GetType("PoseConfortavelRV", true);
        var perfil = Activator.CreateInstance(assembly.GetType("PerfilConfortoRV", true),
            11f, 4f, 0.14f, 0.05f, 5f);
        var seguidor = Activator.CreateInstance(tipo, true);
        var atualizar = tipo.GetMethod("Atualizar", Interno);
        var posicao = tipo.GetProperty("Posicao", Interno);
        return ((p, r, b) => (bool)atualizar.Invoke(seguidor, new[] { (object)p, r, perfil, b, 0.02f }),
            () => (Vector3)posicao.GetValue(seguidor));
    }

    private sealed class Seguidor
    {
        private readonly (Func<Vector3, Quaternion, bool, bool> Atualizar, Func<Vector3> LerPosicao) estado = Criar();
        internal Vector3 Posicao => estado.LerPosicao();
        internal bool Mover(Vector3 posicao, Quaternion rotacao, bool congelar = false) =>
            estado.Atualizar(posicao, rotacao, congelar);
    }

    private static Seguidor NovoSeguidor() => new();
}
