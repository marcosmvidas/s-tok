using Microsoft.AspNetCore.Identity;

namespace s_tok.Models
{
    /// <summary>Abertura, fechamento e auditoria de uma sessão de caixa.</summary>
    public class CaixaSessao
    {
        public int Id { get; set; }

        public int LojaId { get; set; }
        public Loja Loja { get; set; } = null!;

        // PDV físico ao qual a gaveta pertence. Nullable para preservar sessões históricas.
        public int? PontoVendaId { get; set; }
        public PontoVenda? PontoVenda { get; set; }

        public int EquipeId { get; set; }
        public Equipe? Equipe { get; set; } = null!;

        public DateTime AbertoEm { get; set; } = DateTime.UtcNow;
        /// <summary>Saldo inicial total confirmado na gaveta (saldo anterior + fundo novo).</summary>
        public decimal ValorAbertura { get; set; }

        /// <summary>Saldo contado no fechamento da sessão anterior do mesmo PDV.</summary>
        public decimal SaldoAnteriorEsperado { get; set; }

        /// <summary>Saldo anterior efetivamente contado pelo operador na nova abertura.</summary>
        public decimal SaldoAnteriorConferido { get; set; }

        /// <summary>Fundo de caixa entregue pelo responsável.</summary>
        public decimal ValorFundoEntregue { get; set; }

        /// <summary>Fundo novo efetivamente contado pelo operador.</summary>
        public decimal ValorFundoConferido { get; set; }

        public string? ResponsavelEntregaIdentityUserId { get; set; }
        public IdentityUser? ResponsavelEntrega { get; set; }
        public DateTime? FundoEntregueEm { get; set; }

        /// <summary>Justificativa obrigatória quando houver divergência na conferência de abertura.</summary>
        public string? MotivoDivergenciaAbertura { get; set; }

        public string AbertoPorIdentityUserId { get; set; } = string.Empty;

        public DateTime? FechadoEm { get; set; }
        /// <summary>Valor físico contado pelo operador no fechamento.</summary>
        public decimal? ValorFechamento { get; set; }
        /// <summary>Valor retirado fisicamente da gaveta pelo gestor no fechamento.</summary>
        public decimal? ValorRetiradoFechamento { get; set; }
        /// <summary>Valor contado menos a retirada; referência física para a próxima abertura.</summary>
        public decimal? SaldoRemanescenteGaveta { get; set; }
        public string? MotivoRetiradaFechamento { get; set; }
        public decimal? SaldoEsperadoFechamento { get; set; }
        /// <summary>Valor contado menos o saldo esperado.</summary>
        public decimal? DiferencaFechamento { get; set; }
        public string? MotivoFechamento { get; set; }
        public string? FechadoPorIdentityUserId { get; set; }

        public ICollection<MovimentacaoCaixa> Movimentacoes { get; set; }
            = new List<MovimentacaoCaixa>();
    }
}