using Microsoft.AspNetCore.Identity;

namespace s_tok.Services.Autorizacao;

public interface IPermissaoService
{
    Task<bool> PossuiAsync(string identityUserId, string permissao);
    Task<IdentityResult> ConcederAsync(string identityUserId, string permissao);
    Task<IdentityResult> RevogarAsync(string identityUserId, string permissao);
}
