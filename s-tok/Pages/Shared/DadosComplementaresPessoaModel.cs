namespace s_tok.Pages.Shared;

public sealed class DadosComplementaresPessoaModel
{
    public int PessoaId { get; set; }
    public string NomePessoa { get; set; } = string.Empty;
    public string PaginaConcluir { get; set; } = "/Cliente/Index";
    public bool PossuiDocumento { get; set; }
    public DocumentoPessoaItem? Documento { get; set; }
    public int QuantidadeContatos => Contatos.Count;
    public List<ContatoPessoaItem> Contatos { get; set; } = [];
    public int QuantidadeEnderecos => Enderecos.Count;
    public List<EnderecoPessoaItem> Enderecos { get; set; } = [];
    public bool SomenteVisualizacao { get; set; }
}

public sealed class DocumentoPessoaItem
{
    public int Id { get; set; }
    public int Tipo { get; set; }
    public string TipoDescricao { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
}

public sealed class ContatoPessoaItem
{
    public int Id { get; set; }
    public int Tipo { get; set; }
    public string TipoDescricao { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public string? Observacao { get; set; }
}

public sealed class EnderecoPessoaItem
{
    public int Id { get; set; }
    public string Logradouro { get; set; } = string.Empty;
    public string? Numero { get; set; }
    public string? Complemento { get; set; }
    public string Bairro { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public string Uf { get; set; } = string.Empty;
    public string? Cep { get; set; }
    public bool Principal { get; set; }
}
