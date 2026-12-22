using Microsoft.AspNetCore.Identity;

namespace s_tok.Services.Autorizacao;

/// <summary>
/// Centraliza a leitura de perfis do Identity e a autorização administrativa
/// por loja nos fluxos de caixa.
/// </summary>
public sealed class CaixaAutorizacaoService
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly CaixaConsultaService _consultas;

    public CaixaAutorizacaoService(
        UserManager<IdentityUser> userManager,
        CaixaConsultaService consultas)
    {
        _userManager = userManager;
        _consultas = consultas;
    }

    public async Task<PerfilCaixaUsuario?> ObterPerfilAsync(string identityUserId)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return null;

        var usuario = await _userManager.FindByIdAsync(identityUserId);
        if (usuario is null)
            return null;

        var roles = await _userManager.GetRolesAsync(usuario);

        return new PerfilCaixaUsuario(
            roles.Contains("SuperAdmin"),
            roles.Contains("Admin"),
            roles.Contains("Operador"));
    }

    public async Task<bool> PodeAdministrarLojaAsync(
        PerfilCaixaUsuario perfil,
        string identityUserId,
        int lojaId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(perfil);

        if (perfil.EhSuperAdmin)
            return true;

        if (!perfil.EhAdmin || lojaId <= 0)
            return false;

        var vinculo = await _consultas.ObterVinculoEquipeAtivoAsync(
            identityUserId,
            cancellationToken);

        return vinculo?.LojaId == lojaId;
    }
}

/// <summary>Perfis de acesso relevantes para as operações de caixa.</summary>
public sealed record PerfilCaixaUsuario(
    bool EhSuperAdmin,
    bool EhAdmin,
    bool EhOperador);
