using Enquete.Dominio.ValueObjects;

namespace Enquete.Testes;

public class PrazoDeVotacaoTestes
{
    [Fact]
    public void Prazo_ComFimAntesDoInicio_DeveLancarExcecao()
    {
        var inicio = DateTime.UtcNow;

        Assert.Throws<ArgumentException>(() => new PrazoDeVotacao(inicio, inicio.AddHours(-1)));
    }

    [Fact]
    public void Prazo_DentroDoPeriodo_DeveEstarAtivo()
    {
        var prazo = new PrazoDeVotacao(DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1));

        Assert.True(prazo.EstaAtivo());
    }

    [Fact]
    public void Prazo_Futuro_NaoDeveEstarAtivo()
    {
        var prazo = new PrazoDeVotacao(DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddDays(2));

        Assert.False(prazo.EstaAtivo());
    }
}
