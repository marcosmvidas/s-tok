namespace s_tok.Models
{
    /// <summary>Abertura, fechamento e auditoria de uma sessão de caixa.</summary>
    public class CaixaSessao
    {
        public int Id { get; set; }

        public int LojaId { get; set; }
        public Loja Loja { get; set; } = null!;

        public int EquipeId { get; set; }
        public Equipe? Equipe { get; set; } = null!;

        public DateTime AbertoEm { get; set; } = DateTime.UtcNow;
        public decimal ValorAbertura { get; set; }
        public string AbertoPorIdentityUserId { get; set; } = string.Empty;

        public DateTime? FechadoEm { get; set; }
        /// <summary>Valor físico contado pelo operador no fechamento.</summary>
        public decimal? ValorFechamento { get; set; }
        public decimal? SaldoEsperadoFechamento { get; set; }
        /// <summary>Valor contado menos o saldo esperado.</summary>
        public decimal? DiferencaFechamento { get; set; }
        public string? MotivoFechamento { get; set; }
        public string? FechadoPorIdentityUserId { get; set; }

        public ICollection<MovimentacaoCaixa> Movimentacoes { get; set; }
            = new List<MovimentacaoCaixa>();
    }
}