using Microsoft.AspNetCore.Authorization;

namespace s_tok.Services.Autorizacao;

public static class PoliticasAutorizacao
{
    public static void Registrar(AuthorizationOptions options)
    {
        foreach (var permissao in PermissoesSistema.Todas)
        {
            var nomePolitica = NomeDaPolitica(permissao);

            options.AddPolicy(nomePolitica, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireAssertion(context =>
                        context.User.IsInRole("SuperAdmin") ||
                        context.User.HasClaim(
                            PermissoesSistema.TipoClaim,
                            permissao)));
        }
    }

    public static string NomeDaPolitica(string permissao) => permissao;
}
