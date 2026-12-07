using Enquete.Aplicacao.DTOs;
using Enquete.Aplicacao.Interfaces;
using Enquete.Dominio.Entidades;
using Enquete.Dominio.Interfaces.Servicos;

namespace Enquete.Aplicacao.Servicos;

public abstract class ServicoAppBase<TEntidade, TDTO> : IAppBase<TEntidade, TDTO>
    where TEntidade : EntidadeBase
    where TDTO : BaseDTO
{
    protected readonly IServicoBase<TEntidade> _servico;

    protected ServicoAppBase(IServicoBase<TEntidade> servico)
    {
        _servico = servico;
    }

    public async Task<TDTO?> ObterPorIdAsync(Guid id)
    {
        var entidade = await _servico.ObterPorIdAsync(id);
        return entidade is null ? null : ParaDTO(entidade);
    }

    public async Task<IEnumerable<TDTO>> ObterTodosAsync()
    {
        var entidades = await _servico.ObterTodosAsync();
        return entidades.Select(ParaDTO).ToList();
    }

    public async Task AdicionarAsync(TDTO dto)
    {
        var entidade = ParaEntidade(dto);
        await _servico.AdicionarAsync(entidade);
    }

    public async Task AtualizarAsync(TDTO dto)
    {
        var entidade = ParaEntidade(dto);
        await _servico.AtualizarAsync(entidade);
    }

    /// <summary>Converte a entidade de domínio em DTO de saída.</summary>
    protected abstract TDTO ParaDTO(TEntidade entidade);

    /// <summary>Converte o DTO em entidade de domínio.</summary>
    protected abstract TEntidade ParaEntidade(TDTO dto);

    public Task RemoverAsync(Guid id) => _servico.RemoverAsync(id);
}