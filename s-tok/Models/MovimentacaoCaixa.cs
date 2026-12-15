using Microsoft.AspNetCore.Identity;
using s_tok.Models.Enums;

namespace s_tok.Models;

/// <summary>
/// Registro imutável de uma movimentação do dinheiro físico de uma sessão de caixa.
/// Correções devem ser feitas por uma nova movimentação compensatória, nunca por edição ou exclusão.
/// </summary>
public class MovimentacaoCaixa
{
    public int Id { get; set; }

    public int CaixaSessaoId { get; set; }
    public CaixaSessao CaixaSessao { get; set; } = null!;

    public TipoMovimentacaoCaixa Tipo { get; set; }

    public decimal Valor { get; set; }

    public string Motivo { get; set; } = string.Empty;

    public DateTime DataHora { get; set; } = DateTime.UtcNow;

    public string ResponsavelIdentityUserId { get; set; } = string.Empty;
    public IdentityUser Responsavel { get; set; } = null!;
}
