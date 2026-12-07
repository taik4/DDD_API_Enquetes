using Enquete.Dominio.Enums;
using Enquete.Dominio.ValueObjects;
using EnqueteEntidade = Enquete.Dominio.Entidades.Enquete;

namespace Enquete.Testes;

public class EnqueteTestes
{
    private static PrazoDeVotacao PrazoAtivo() =>
        new(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(7));

    private static EnqueteEntidade NovaEnquete(params string[] opcoes) =>
        new("Qual a melhor linguagem?", PrazoAtivo(), opcoes.Length > 0 ? opcoes : new[] { "C#", "Go" });

    [Fact]
    public void NovaEnquete_DeveComecarComoRascunho()
    {
        var enquete = NovaEnquete();

        Assert.Equal(StatusEnquete.Rascunho, enquete.Status);
        Assert.Equal(2, enquete.Opcoes.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void NovaEnquete_ComPerguntaVazia_DeveLancarExcecao(string pergunta)
    {
        Assert.Throws<ArgumentException>(() => new EnqueteEntidade(pergunta, PrazoAtivo(), new[] { "A" }));
    }

    [Fact]
    public void Publicar_Rascunho_DeveMudarStatusParaPublicada()
    {
        var enquete = NovaEnquete();

        enquete.Publicar();

        Assert.Equal(StatusEnquete.Publicada, enquete.Status);
    }

    [Fact]
    public void Publicar_EnqueteSemOpcoes_DeveLancarExcecao()
    {
        var enquete = new EnqueteEntidade("Pergunta?", PrazoAtivo(), Array.Empty<string>());

        Assert.Throws<InvalidOperationException>(() => enquete.Publicar());
    }

    [Fact]
    public void Encerrar_EnqueteEmRascunho_DeveLancarExcecao()
    {
        var enquete = NovaEnquete();

        Assert.Throws<InvalidOperationException>(() => enquete.Encerrar());
    }

    [Fact]
    public void Votar_EnquetePublicada_DeveRegistrarVoto()
    {
        var enquete = NovaEnquete();
        enquete.Publicar();

        enquete.Votar(Guid.NewGuid(), new OpcaoDeResposta("C#"));

        Assert.Single(enquete.Votos);
    }

    [Fact]
    public void Votar_EnqueteNaoPublicada_DeveLancarExcecao()
    {
        var enquete = NovaEnquete();

        Assert.Throws<InvalidOperationException>(() => enquete.Votar(Guid.NewGuid(), new OpcaoDeResposta("C#")));
    }

    [Fact]
    public void Votar_MesmoParticipanteDuasVezes_DeveLancarExcecao()
    {
        var enquete = NovaEnquete();
        enquete.Publicar();
        var participante = Guid.NewGuid();
        enquete.Votar(participante, new OpcaoDeResposta("C#"));

        Assert.Throws<InvalidOperationException>(() => enquete.Votar(participante, new OpcaoDeResposta("Go")));
    }

    [Fact]
    public void Votar_OpcaoInexistente_DeveLancarExcecao()
    {
        var enquete = NovaEnquete();
        enquete.Publicar();

        Assert.Throws<InvalidOperationException>(() => enquete.Votar(Guid.NewGuid(), new OpcaoDeResposta("Java")));
    }

    [Fact]
    public void Votar_ForaDoPrazo_DeveLancarExcecao()
    {
        var prazoEncerrado = new PrazoDeVotacao(DateTime.UtcNow.AddDays(-10), DateTime.UtcNow.AddDays(-1));
        var enquete = new EnqueteEntidade("Pergunta?", prazoEncerrado, new[] { "Sim", "Não" });
        enquete.Publicar();

        Assert.Throws<InvalidOperationException>(() => enquete.Votar(Guid.NewGuid(), new OpcaoDeResposta("Sim")));
    }

    [Fact]
    public void Editar_EnqueteEncerrada_DeveLancarExcecao()
    {
        var enquete = NovaEnquete();
        enquete.Publicar();
        enquete.Encerrar();

        Assert.Throws<InvalidOperationException>(() => enquete.Editar("Nova pergunta?", PrazoAtivo()));
    }

    [Fact]
    public void ObterResultados_DeveCalcularPercentuais()
    {
        var enquete = NovaEnquete("C#", "Go");
        enquete.Publicar();
        enquete.Votar(Guid.NewGuid(), new OpcaoDeResposta("C#"));
        enquete.Votar(Guid.NewGuid(), new OpcaoDeResposta("C#"));
        enquete.Votar(Guid.NewGuid(), new OpcaoDeResposta("Go"));

        var resultados = enquete.ObterResultados();

        var csharp = resultados.Single(r => r.Texto == "C#");
        Assert.Equal(2, csharp.TotalVotos);
        Assert.Equal(66.7, csharp.Percentual);
    }
}
