namespace s_tok.Models
{
    public class Loja
    {
        public int Id { get; set; }

        public string Nome { get; set; } = string.Empty;

        public bool Ativa { get; set; } = true;

        // Empresa à qual a loja pertence
        public int? EmpresaId { get; set; }
        public Empresa? Empresa { get; set; }

        // Equipe vinculada à loja
        public ICollection<Equipe> Equipes { get; set; }
            = new List<Equipe>();
    }
}
