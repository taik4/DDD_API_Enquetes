using Enquete.Aplicacao.DTOs;
using Enquete.Aplicacao.Interfaces;
using Enquete.Dominio.Interfaces.Servicos;
using Enquete.Dominio.ValueObjects;

namespace Enquete.Aplicacao.Servicos;

public class EnqueteApp : ServicoAppBase<Dominio.Entidades.Enquete, EnqueteDTO>, IEnqueteApp
{
    private readonly IEnqueteServico _enqueteServico;
    
    public EnqueteApp(IEnqueteServico enqueteServico)
        : base(enqueteServico)
    {
        _enqueteServico = enqueteServico;
    }

    protected override EnqueteDTO ParaDTO(Dominio.Entidades.Enquete e) => new()
    {
        Id          = e.Id,
        Pergunta    = e.Pergunta,
        Status      = e.Status.ToString(),
        PrazoInicio = e.Prazo.Inicio,
        PrazoFim    = e.Prazo.Fim,
        PrazoAtivo  = e.Prazo.EstaAtivo(),
        Opcoes      = e.Opcoes.Select(o => o.Texto).ToList(),
        TotalVotos  = e.Votos.Count
    };

    // Enquetes são criadas por CriarEnqueteAsync, que aplica as regras do domínio.
    protected override Dominio.Entidades.Enquete ParaEntidade(EnqueteDTO dto)
        => throw new NotSupportedException("Use CriarEnqueteAsync para criar enquetes.");

    public async Task CriarEnqueteAsync(CriarEnqueteDTO dto)
    {
        var prazo = new PrazoDeVotacao(dto.PrazoInicio, dto.PrazoFim);
        var enquete = new Dominio.Entidades.Enquete(dto.Pergunta, prazo, dto.Opcoes);

        await _enqueteServico.AdicionarAsync(enquete);
    }

    public async Task EditarAsync(Guid id, EditarEnqueteDTO dto)
    {
        await _enqueteServico.EditarAsync(id, dto.Pergunta, dto.PrazoInicio, dto.PrazoFim);
    }

    public async Task<ResultadoEnqueteDTO> ObterResultadosAsync(Guid id)
    {
        var enquete = await _enqueteServico.ObterPorIdAsync(id)
                      ?? throw new KeyNotFoundException("Enquete não encontrada.");

        var resultados = await _enqueteServico.ObterResultadosAsync(id);

        return new ResultadoEnqueteDTO
        {
            EnqueteId  = enquete.Id,
            Pergunta   = enquete.Pergunta,
            Status     = enquete.Status.ToString(),
            TotalVotos = enquete.Votos.Count,
            Resultados = resultados.Select(r => new ResultadoOpcaoDTO
            {
                Texto      = r.Texto,
                TotalVotos = r.TotalVotos,
                Percentual = r.Percentual
            }).ToList()
        };
    }

    public Task PublicarAsync(Guid id)
        => _enqueteServico.PublicarAsync(id);

    public Task EncerrarAsync(Guid id)
        => _enqueteServico.EncerrarAsync(id);

    public Task VotarAsync(Guid enqueteId, VotarDTO dto)
        => _enqueteServico.VotarAsync(enqueteId, dto.ParticipanteId, dto.OpcaoTexto);
}