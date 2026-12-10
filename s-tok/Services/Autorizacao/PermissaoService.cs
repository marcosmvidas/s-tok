using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace s_tok.Services.Autorizacao;

public sealed class PermissaoService : IPermissaoService
{
    private readonly UserManager<IdentityUser> _userManager;

    public PermissaoService(UserManager<IdentityUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<bool> PossuiAsync(
        string identityUserId,
        string permissao)
    {
        if (!PermissoesSistema.Todas.Contains(permissao))
            return false;

        var usuario = await _userManager.FindByIdAsync(identityUserId);
        if (usuario is null)
            return false;

        if (await _userManager.IsInRoleAsync(usuario, "SuperAdmin"))
            return true;

        var claims = await _userManager.GetClaimsAsync(usuario);

        return claims.Any(claim =>
            claim.Type == PermissoesSistema.TipoClaim &&
            string.Equals(claim.Value, permissao, StringComparison.Ordinal));
    }

    public async Task<IdentityResult> ConcederAsync(
        string identityUserId,
        string permissao)
    {
        if (!PermissoesSistema.Todas.Contains(permissao))
            return IdentityResult.Failed(new IdentityError
            {
                Description = "A permissão informada não está cadastrada."
            });

        var usuario = await _userManager.FindByIdAsync(identityUserId);
        if (usuario is null)
            return IdentityResult.Failed(new IdentityError
            {
                Description = "Usuário não encontrado."
            });

        var claims = await _userManager.GetClaimsAsync(usuario);
        if (claims.Any(claim =>
            claim.Type == PermissoesSistema.TipoClaim &&
            claim.Value == permissao))
            return IdentityResult.Success;

        return await _userManager.AddClaimAsync(
            usuario,
            new Claim(PermissoesSistema.TipoClaim, permissao));
    }

    public async Task<IdentityResult> RevogarAsync(
        string identityUserId,
        string permissao)
    {
        if (!PermissoesSistema.Todas.Contains(permissao))
            return IdentityResult.Failed(new IdentityError
            {
                Description = "A permissão informada não está cadastrada."
            });

        var usuario = await _userManager.FindByIdAsync(identityUserId);
        if (usuario is null)
            return IdentityResult.Failed(new IdentityError
            {
                Description = "Usuário não encontrado."
            });

        var claims = await _userManager.GetClaimsAsync(usuario);
        var claimsPermissao = claims
            .Where(claim =>
                claim.Type == PermissoesSistema.TipoClaim &&
                claim.Value == permissao)
            .ToList();

        if (claimsPermissao.Count == 0)
            return IdentityResult.Success;

        return await _userManager.RemoveClaimsAsync(usuario, claimsPermissao);
    }
}
