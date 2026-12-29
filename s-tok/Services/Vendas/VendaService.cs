using System.Data;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Models.Enums;
using s_tok.Rules.Vendas;
using s_tok.Services.Autorizacao;

namespace s_tok.Services.Vendas;

/// <summary>
/// Finaliza vendas do PDV em uma única unidade transacional:
/// venda, pagamentos, baixa de estoque e entrada de dinheiro no caixa.
/// </summary>
public sealed class VendaService
{
    private const decimal QuantidadeMaxima = 999999999999999.999m;
    private const decimal ValorMonetarioMaximo = 9999999999999999.99m;

    private readonly S_tokDbContext _context;
    private readonly CaixaAutorizacaoService _autorizacao;
    private readonly CaixaConsultaService _consultas;
    private readonly RegraFinalizacaoVenda _regraFinalizacao;

    public VendaService(
        S_tokDbContext context,
        CaixaAutorizacaoService autorizacao,
        CaixaConsultaService consultas,
        RegraFinalizacaoVenda regraFinalizacao)
    {
        _context = context;
        _autorizacao = autorizacao;
        _consultas = consultas;
        _regraFinalizacao = regraFinalizacao;
    }

    public async Task<ResultadoOperacao<int>> FinalizarAsync(
        FinalizarVendaRequest? solicitacao,
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return ResultadoOperacao<int>.Falhou(
                "Não foi possível identificar o operador responsável pela venda.");

        if (solicitacao?.ChaveIdempotencia == Guid.Empty)
            return ResultadoOperacao<int>.Falhou(
                "A chave de identificação da venda é inválida.");

        if (solicitacao?.Itens is null || solicitacao.Itens.Count == 0)
            return ResultadoOperacao<int>.Falhou(
                "Adicione pelo menos um produto à venda.");

        if (solicitacao.Itens.Count > 100 || solicitacao.Itens.Any(x => x is null))
            return ResultadoOperacao<int>.Falhou(
                "A venda contém uma quantidade inválida de itens.");

        if (solicitacao.Pagamentos is null || solicitacao.Pagamentos.Count == 0
            || solicitacao.Pagamentos.Count > 10
            || solicitacao.Pagamentos.Any(x => x is null))
            return ResultadoOperacao<int>.Falhou(
                "Informe formas de pagamento válidas.");

        var perfil = await _autorizacao.ObterPerfilAsync(identityUserId);
        if (perfil is null || !perfil.EhOperador)
            return ResultadoOperacao<int>.Falhou(
                "Somente um usuário com perfil Operador pode finalizar vendas.");

        var vinculo = await _consultas.ObterVinculoEquipeAtivoAsync(
            identityUserId, cancellationToken);

        if (vinculo is null || !vinculo.LojaId.HasValue)
            return ResultadoOperacao<int>.Falhou(
                "O operador não possui vínculo ativo com uma loja.");

        var lojaAtiva = await _context.Lojas
            .AsNoTracking()
            .AnyAsync(x => x.Id == vinculo.LojaId.Value && x.Ativa, cancellationToken);

        if (!lojaAtiva)
            return ResultadoOperacao<int>.Falhou(
                "A loja vinculada ao operador está inativa.");

        await using var transacao = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            // Uma repetição da mesma solicitação retorna a venda já registrada.
            // A consulta ocorre antes da sessão aberta para permitir uma resposta
            // idempotente mesmo que o caixa tenha sido fechado após a primeira gravação.
            var vendaExistente = await _context.Vendas
                .AsNoTracking()
                .Include(x => x.Itens)
                .Include(x => x.Pagamentos)
                .SingleOrDefaultAsync(x =>
                    x.LojaId == vinculo.LojaId.Value
                    && x.ChaveIdempotencia == solicitacao.ChaveIdempotencia,
                    cancellationToken);

            if (vendaExistente is not null)
            {
                if (vendaExistente.EquipeId != vinculo.EquipeId
                    || !SolicitacaoCorresponde(vendaExistente, solicitacao))
                    return ResultadoOperacao<int>.Falhou(
                        "A chave informada já foi utilizada em outra solicitação de venda.");

                return ResultadoOperacao<int>.Concluida(vendaExistente.Id);
            }

            var sessao = await _context.CaixaSessoes
                .SingleOrDefaultAsync(x =>
                    x.EquipeId == vinculo.EquipeId
                    && x.LojaId == vinculo.LojaId.Value
                    && x.FechadoEm == null,
                    cancellationToken);

            if (sessao is null)
                return ResultadoOperacao<int>.Falhou(
                    "Não existe uma sessão de caixa aberta para este operador.");

            var produtoIds = solicitacao.Itens
                .Select(x => x.ProdutoId)
                .Distinct()
                .ToArray();

            if (solicitacao.Itens.Any(x =>
                x.ProdutoId <= 0 || x.ProdutoItemId is <= 0
                || x.Quantidade <= 0
                || x.Quantidade > QuantidadeMaxima
                || x.Quantidade != decimal.Round(x.Quantidade, 3, MidpointRounding.AwayFromZero)))
                return ResultadoOperacao<int>.Falhou(
                    "Existe um produto ou uma quantidade inválida na venda.");

            var duplicados = solicitacao.Itens
                .GroupBy(x => new { x.ProdutoId, x.ProdutoItemId })
                .Any(x => x.Count() > 1);

            if (duplicados)
                return ResultadoOperacao<int>.Falhou(
                    "Remova os itens duplicados antes de finalizar a venda.");

            var produtos = await _context.Produtos
                .Include(x => x.Itens)
                .Where(x => produtoIds.Contains(x.Id))
                .ToListAsync(cancellationToken);

            var produtosPorId = produtos.ToDictionary(x => x.Id);

            if (produtos.Count != produtoIds.Length)
                return ResultadoOperacao<int>.Falhou(
                    "Um ou mais produtos não foram encontrados.");

            var estoques = await _context.Estoques
                .Where(x =>
                    x.LojaId == vinculo.LojaId.Value
                    && produtoIds.Contains(x.ProdutoId))
                .ToListAsync(cancellationToken);

            var estoquesPorProduto = estoques.ToDictionary(x => x.ProdutoId);
            var itensVenda = new List<VendaItem>(solicitacao.Itens.Count);
            var movimentosEstoque = new List<MovimentacaoEstoque>(solicitacao.Itens.Count);
            var quantidadesBaixa = new Dictionary<int, decimal>();
            decimal subtotal = 0m;

            foreach (var itemSolicitado in solicitacao.Itens)
            {
                var produto = produtosPorId[itemSolicitado.ProdutoId];

                if (!produto.Ativo)
                    return ResultadoOperacao<int>.Falhou(
                        $"O produto '{produto.Nome}' está inativo.");

                if (!estoquesPorProduto.TryGetValue(produto.Id, out var estoque))
                    return ResultadoOperacao<int>.Falhou(
                        $"Não existe saldo de estoque cadastrado para '{produto.Nome}' nesta loja.");

                decimal fatorConversao;
                decimal precoUnitario;

                if (itemSolicitado.ProdutoItemId.HasValue)
                {
                    var produtoItem = produto.Itens.SingleOrDefault(x =>
                        x.Id == itemSolicitado.ProdutoItemId.Value);

                    if (produtoItem is null || !produtoItem.Ativo)
                        return ResultadoOperacao<int>.Falhou(
                            $"A forma de venda selecionada para '{produto.Nome}' não está disponível.");

                    fatorConversao = produtoItem.FatorConversao;
                    precoUnitario = produtoItem.PrecoVenda;
                }
                else
                {
                    if (produto.Itens.Any(x => x.Ativo))
                        return ResultadoOperacao<int>.Falhou(
                            $"Selecione uma forma de venda para '{produto.Nome}'.");

                    fatorConversao = 1m;
                    precoUnitario = produto.PrecoVenda;
                }

                if (fatorConversao <= 0
                    || fatorConversao > QuantidadeMaxima
                    || fatorConversao != decimal.Round(
                        fatorConversao, 3, MidpointRounding.AwayFromZero))
                    return ResultadoOperacao<int>.Falhou(
                        $"O fator de conversão de '{produto.Nome}' é inválido.");

                if (precoUnitario <= 0 || precoUnitario > ValorMonetarioMaximo
                    || precoUnitario != decimal.Round(
                        precoUnitario, 2, MidpointRounding.AwayFromZero))
                    return ResultadoOperacao<int>.Falhou(
                        $"O preço de venda de '{produto.Nome}' é inválido.");

                var quantidadeBase = itemSolicitado.Quantidade * fatorConversao;

                if (quantidadeBase > QuantidadeMaxima
                    || quantidadeBase != decimal.Round(
                        quantidadeBase, 3, MidpointRounding.AwayFromZero))
                    return ResultadoOperacao<int>.Falhou(
                        $"A quantidade convertida de '{produto.Nome}' é inválida.");

                if (estoque.Quantidade < quantidadeBase)
                    return ResultadoOperacao<int>.Falhou(
                        $"Estoque insuficiente para '{produto.Nome}'. Disponível: {estoque.Quantidade:0.###} {produto.UnidadeBase}.");

                var totalItem = decimal.Round(
                    itemSolicitado.Quantidade * precoUnitario,
                    2,
                    MidpointRounding.AwayFromZero);

                if (totalItem <= 0 || totalItem > ValorMonetarioMaximo)
                    return ResultadoOperacao<int>.Falhou(
                        $"O total calculado para '{produto.Nome}' é inválido.");

                subtotal = checked(subtotal + totalItem);
                if (subtotal > ValorMonetarioMaximo)
                    return ResultadoOperacao<int>.Falhou(
                        "O total da venda ultrapassa o limite permitido.");

                quantidadesBaixa[produto.Id] = checked(
                    quantidadesBaixa.GetValueOrDefault(produto.Id) + quantidadeBase);

                itensVenda.Add(new VendaItem
                {
                    ProdutoId = produto.Id,
                    ProdutoItemId = itemSolicitado.ProdutoItemId,
                    Quantidade = itemSolicitado.Quantidade,
                    FatorConversaoAplicado = fatorConversao,
                    PrecoUnitario = precoUnitario,
                    Desconto = 0m,
                    Total = totalItem
                });

                movimentosEstoque.Add(new MovimentacaoEstoque
                {
                    ProdutoId = produto.Id,
                    LojaId = vinculo.LojaId.Value,
                    Tipo = TipoMovimentacao.Venda,
                    Quantidade = -quantidadeBase,
                    CustoUnitario = produto.PrecoCusto,
                    DataHora = DateTime.UtcNow,
                    EquipeId = vinculo.EquipeId,
                    Observacao = "Baixa automática da venda do PDV."
                });
            }

            // A validação individual acima não basta quando o mesmo produto aparece
            // em formas de venda diferentes. O estoque é compartilhado na unidade base.
            foreach (var (produtoId, quantidadeBaixa) in quantidadesBaixa)
            {
                var estoque = estoquesPorProduto[produtoId];
                if (estoque.Quantidade < quantidadeBaixa)
                {
                    var produto = produtosPorId[produtoId];
                    return ResultadoOperacao<int>.Falhou(
                        $"Estoque insuficiente para '{produto.Nome}'. Disponível: {estoque.Quantidade:0.###} {produto.UnidadeBase}.");
                }
            }

            var validacao = _regraFinalizacao.Validar(solicitacao, subtotal);
            if (!validacao.Permitido)
                return ResultadoOperacao<int>.Falhou(
                    validacao.Motivo ?? "Os dados da venda são inválidos.");

            var ultimoNumero = await _context.Vendas
                .Where(x => x.LojaId == vinculo.LojaId.Value)
                .Select(x => x.Numero)
                .DefaultIfEmpty(0)
                .MaxAsync(cancellationToken);

            if (ultimoNumero == int.MaxValue)
                return ResultadoOperacao<int>.Falhou(
                    "A numeração de vendas desta loja atingiu o limite permitido.");

            foreach (var (produtoId, quantidadeBaixa) in quantidadesBaixa)
                estoquesPorProduto[produtoId].Quantidade -= quantidadeBaixa;

            var agora = DateTime.UtcNow;
            var venda = new Venda
            {
                Numero = ultimoNumero + 1,
                ChaveIdempotencia = solicitacao.ChaveIdempotencia,
                LojaId = vinculo.LojaId.Value,
                CaixaSessaoId = sessao.Id,
                EquipeId = vinculo.EquipeId,
                DataHora = agora,
                Subtotal = subtotal,
                Desconto = 0m,
                Total = subtotal,
                Status = StatusVenda.Concluida,
                Itens = itensVenda,
                Pagamentos = solicitacao.Pagamentos
                    .Select(x => new VendaPagamento
                    {
                        Forma = x.Forma,
                        Valor = x.Valor
                    })
                    .ToList()
            };

            foreach (var movimento in movimentosEstoque)
            {
                movimento.DataHora = agora;
                movimento.Venda = venda;
            }

            _context.Vendas.Add(venda);
            _context.MovimentacoesEstoque.AddRange(movimentosEstoque);

            var valorEmDinheiro = solicitacao.Pagamentos
                .Where(x => x.Forma == FormaPagamento.Dinheiro)
                .Sum(x => x.Valor);

            if (valorEmDinheiro > 0)
            {
                _context.MovimentacoesCaixa.Add(new MovimentacaoCaixa
                {
                    CaixaSessaoId = sessao.Id,
                    Tipo = TipoMovimentacaoCaixa.Venda,
                    Valor = valorEmDinheiro,
                    Motivo = $"Venda {venda.Numero}",
                    DataHora = agora,
                    ResponsavelIdentityUserId = identityUserId
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transacao.CommitAsync(cancellationToken);

            return ResultadoOperacao<int>.Concluida(venda.Id);
        }
        catch (OverflowException)
        {
            return ResultadoOperacao<int>.Falhou(
                "Os valores ou quantidades informados ultrapassam os limites permitidos.");
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacao<int>.Falhou(
                "Não foi possível registrar a venda. A operação foi cancelada; atualize os dados e tente novamente.");
        }
    }

    private static bool SolicitacaoCorresponde(
        Venda venda,
        FinalizarVendaRequest solicitacao)
    {
        var itensExistentes = venda.Itens
            .OrderBy(x => x.ProdutoId)
            .ThenBy(x => x.ProdutoItemId)
            .Select(x => (x.ProdutoId, x.ProdutoItemId, x.Quantidade));

        var itensSolicitados = solicitacao.Itens
            .OrderBy(x => x.ProdutoId)
            .ThenBy(x => x.ProdutoItemId)
            .Select(x => (x.ProdutoId, x.ProdutoItemId, x.Quantidade));

        var pagamentosExistentes = venda.Pagamentos
            .OrderBy(x => x.Forma)
            .ThenBy(x => x.Valor)
            .Select(x => (x.Forma, x.Valor));

        var pagamentosSolicitados = solicitacao.Pagamentos
            .OrderBy(x => x.Forma)
            .ThenBy(x => x.Valor)
            .Select(x => (x.Forma, x.Valor));

        return itensExistentes.SequenceEqual(itensSolicitados)
            && pagamentosExistentes.SequenceEqual(pagamentosSolicitados);
    }
}
