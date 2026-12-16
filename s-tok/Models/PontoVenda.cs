namespace s_tok.Models;

/// <summary>
/// Representa um ponto físico de venda e sua gaveta de dinheiro.
/// O saldo físico permanece associado ao PDV entre sessões de operadores.
/// </summary>
public class PontoVenda
{
    public int Id { get; set; }

    public int LojaId { get; set; }
    public Loja Loja { get; set; } = null!;

    public string Codigo { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;

    public bool Ativo { get; set; } = true;

    public ICollection<CaixaSessao> CaixaSessoes { get; set; }
        = new List<CaixaSessao>();
}
