using System.ComponentModel.DataAnnotations;

namespace s_tok.Models
{
    public class Empresa
    {
        public int Id { get; set; }

        public int PessoaId { get; set; }
        public Pessoa Pessoa { get; set; } = null!;

        // Identificação comercial
        [StringLength(150)]
        public string? NomeFantasia { get; set; }

        [StringLength(30)]
        public string? InscricaoEstadual { get; set; }

        [StringLength(30)]
        public string? InscricaoMunicipal { get; set; }

        // Matriz e filiais
        // Nulo = empresa matriz
        // Preenchido = empresa filial vinculada à matriz
        public int? EmpresaMatrizId { get; set; }
        public Empresa? EmpresaMatriz { get; set; }

        public ICollection<Empresa> Filiais { get; set; }
            = new List<Empresa>();

        // Lojas operacionais pertencentes à empresa
        public ICollection<Loja> Lojas { get; set; }
            = new List<Loja>();

        public bool Ativa { get; set; } = true;

        public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

        // Propriedade calculada: não é armazenada no banco.
        public bool EhMatriz => EmpresaMatrizId is null;
    }
}
