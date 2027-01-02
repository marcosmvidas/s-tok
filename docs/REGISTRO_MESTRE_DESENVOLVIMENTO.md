# Registro Mestre de Engenharia, Arquitetura e Desenvolvimento — S-TOK

> **Documento normativo do projeto.** Deve ser consultado antes de propor ou executar mudanças estruturais, funcionais ou técnicas no S-TOK.
>
> **Versão:** 1.0  
> **Última revisão:** 2027-01-02  
> **Repositório:** `marcosmvidas/s-tok`  
> **Branch de referência:** `master`

## 1. Objetivo e autoridade

Este documento reúne os princípios de engenharia, decisões arquiteturais, padrões de qualidade e regras de evolução do S-TOK. Seu objetivo é manter a coerência técnica entre módulos, funcionalidades e sessões de desenvolvimento, inclusive quando o trabalho continuar em uma nova conversa.

- Este registro é a referência oficial para decisões gerais de engenharia do projeto.
- O código, os testes, as migrations e os contratos existentes também devem ser inspecionados antes de qualquer alteração.
- Uma mudança não deve contrariar uma decisão registrada sem apresentar a justificativa técnica e atualizar este documento quando a decisão for permanente.
- Em caso de conflito, não presumir: identificar o conflito, explicar o impacto e propor a menor correção segura.
- Este documento orienta decisões; não exige a aplicação mecânica de padrões ou a criação de abstrações sem necessidade.

## 2. Princípios fundamentais

### 2.1 SOLID

Aplicar os princípios SOLID de forma pragmática:

- **S — Single Responsibility:** cada classe ou módulo deve ter uma responsabilidade coesa e motivo claro para mudar.
- **O — Open/Closed:** favorecer extensão controlada sem modificar repetidamente comportamentos estáveis.
- **L — Liskov Substitution:** implementações derivadas devem respeitar os contratos dos tipos base.
- **I — Interface Segregation:** contratos pequenos e específicos; evitar interfaces genéricas e excessivamente amplas.
- **D — Dependency Inversion:** regras de alto nível não devem ficar indevidamente acopladas a detalhes de infraestrutura.

Não criar interfaces, fábricas, estratégias ou camadas apenas para cumprir formalmente SOLID. A abstração deve resolver uma necessidade real de substituição, isolamento, teste ou evolução.

### 2.2 DRY — Don't Repeat Yourself

- Não duplicar regras de negócio, validações, cálculos ou consultas que tenham a mesma semântica.
- Centralizar regras compartilhadas em componentes com responsabilidade clara.
- Diferenciar duplicação acidental de repetição legítima de dados ou de código simples.
- Evitar abstrações prematuras que tornem o código mais difícil de compreender.

### 2.3 KISS — Keep It Simple

- Preferir a solução mais simples que cumpra os requisitos funcionais, de segurança e de integridade.
- Evitar complexidade, dependências e camadas desnecessárias.
- Manter métodos e fluxos legíveis, com nomes que expressem intenção.
- Não sacrificar clareza para reduzir artificialmente linhas de código.

### 2.4 YAGNI — You Aren't Gonna Need It

Não implementar funcionalidades, generalizações ou infraestrutura hipotéticas sem requisito concreto. Preparar pontos de evolução quando isso tiver baixo custo e benefício demonstrável, sem construir antecipadamente sistemas que ainda não são necessários.

### 2.5 Clean Code e legibilidade

- Usar nomes claros e consistentes em português ou inglês conforme o padrão já estabelecido no contexto.
- Métodos devem expressar uma intenção coesa e evitar responsabilidades escondidas.
- Evitar números e strings mágicos; usar constantes ou tipos nomeados quando isso melhorar a compreensão.
- Reduzir comentários redundantes; documentar decisões, restrições e comportamentos não óbvios.
- Tratar warnings e código morto como itens de qualidade, sem fazer alterações fora do escopo sem necessidade.

### 2.6 Outros princípios

- **Separation of Concerns:** separar apresentação, aplicação, regras de negócio e persistência conforme a complexidade real.
- **High Cohesion / Low Coupling:** manter responsabilidades relacionadas próximas e dependências controladas.
- **Fail Fast:** detectar entradas inválidas e estados inconsistentes o mais cedo possível.
- **Secure by Design:** considerar segurança desde o desenho, não como correção posterior.
- **Idempotência:** operações sujeitas a repetição devem evitar efeitos duplicados quando aplicável.
- **Design by Contract:** definir claramente pré-condições, pós-condições e invariantes.
- **Boy Scout Rule:** deixar o trecho alterado um pouco melhor, sem ampliar desnecessariamente o escopo.
- **Composition over Inheritance:** preferir composição quando reduzir acoplamento e complexidade.

## 3. Arquitetura e organização

### 3.1 Diretrizes

- Preservar a arquitetura existente enquanto ela atender aos requisitos.
- Manter regras de negócio fora das páginas Razor e do JavaScript de interface.
- Utilizar serviços de aplicação para orquestrar casos de uso e regras dedicadas para validações e cálculos reutilizáveis.
- Manter persistência e consultas organizadas, sem introduzir repositórios genéricos sobre o EF Core sem justificativa concreta.
- Usar injeção de dependência e tempos de vida coerentes com os recursos envolvidos.
- Evitar dependências circulares e serviços com responsabilidades excessivas.
- Não transformar o projeto em uma implementação dogmática de Clean Architecture. Adotar separações que tragam testabilidade, clareza e manutenção.

### 3.2 Stack e contexto técnico atual

- ASP.NET Core Razor Pages.
- C# e .NET 10.
- Entity Framework Core 10.
- SQLite como banco atual.
- ASP.NET Core Identity para autenticação e papéis.
- Projeto de testes `s-tok.Tests`.
- Solution: `s-tok.slnx`.

Antes de alterar versões, verificar compatibilidade entre SDK, Target Framework, EF Core, provider e ferramentas. Não atualizar pacotes majoritários sem avaliar compatibilidade e plano de migração.

### 3.3 Evolução tecnológica

A solução deve permanecer preparada para uma possível evolução para PostgreSQL e hospedagem em nuvem, sem antecipar uma migração que ainda não foi aprovada. Evitar dependências desnecessárias de comportamentos exclusivos do SQLite quando houver alternativa simples e compatível.

## 4. Regras de domínio e módulos

### 4.1 Organização funcional

A evolução funcional segue, em linhas gerais, esta sequência:

1. Concluir e estabilizar Vendas e operações transacionais do PDV.
2. Completar Estoque, Compras, recebimento e devoluções.
3. Evoluir Financeiro e processos de liquidação.
4. Avaliar Contabilidade formal conforme requisitos reais.

Novos módulos devem respeitar os limites de domínio e reutilizar regras existentes quando a semântica for realmente compartilhada.

### 4.2 Caixa e PDV

- Distinguir **PDV físico**, **gaveta de dinheiro** e **sessão de caixa do operador**.
- Vendas devem estar vinculadas à sessão de caixa válida, quando o fluxo exigir caixa aberto.
- O saldo físico deve refletir apenas movimentações de dinheiro efetivamente realizadas.
- Dinheiro recebido aumenta a gaveta; Pix e cartão não aumentam o dinheiro físico.
- Boleto e Fiado não devem ser tratados como dinheiro recebido no caixa antes de existir fluxo de liquidação/baixa apropriado.
- Abertura, venda, movimentações e fechamento devem preservar integridade transacional.
- Fechamento deve manter trilha de auditoria e distinguir valor contado, valor retirado e saldo remanescente.
- Movimentações financeiras do caixa devem ser rastreáveis e corrigidas por lançamentos compensatórios quando aplicável, sem apagar o histórico.
- Não confundir movimentações do caixa físico com contas a pagar/receber ou escrituração contábil.

### 4.3 Vendas

- O servidor é a autoridade para validar preços, descontos, estoque, permissões, pagamentos e totais.
- Valores calculados no navegador são apenas auxiliares de apresentação; nunca confiar neles para persistência.
- Finalização deve ocorrer em uma operação transacional coerente, incluindo venda, itens, pagamentos, baixa de estoque e movimentação de caixa aplicável.
- Validar sessão, operador, loja, produtos, formas de venda, fatores de conversão, quantidades, estoque e pagamentos.
- Aplicar idempotência quando o cliente puder repetir uma solicitação por reenvio, falha de rede ou tentativa duplicada.
- A mesma chave idempotente com conteúdo diferente deve ser rejeitada.
- Índices únicos e tratamento de concorrência devem sustentar a garantia de idempotência; validação apenas em memória não é suficiente.
- Não habilitar fluxos da interface antes de o backend, persistência e testes estarem prontos.

### 4.4 Estoque e conversão

- Estoque é controlado na unidade base do produto.
- Formas de venda (unidade, caixa, fardo etc.) convertem a quantidade solicitada para a unidade base.
- Registrar o fator de conversão aplicado na venda para preservar o histórico, evitando que alterações futuras no cadastro modifiquem a interpretação de vendas antigas.
- Toda movimentação deve ter quantidade, tipo, origem e vínculo rastreáveis quando aplicável.
- Evitar atualizações de saldo que não tenham movimentação correspondente, conforme o modelo de domínio.

### 4.5 Financeiro e Contabilidade

- `Lancamento` de contas a pagar/receber não substitui movimentação de dinheiro físico da gaveta.
- Não introduzir plano de contas, débito/crédito, balanço, DRE ou escrituração formal como se fossem parte do controle operacional do caixa.
- Integrações contábeis devem ser projetadas em etapa própria, com requisitos e regras confirmados.

## 5. Banco de dados e persistência

- Usar EF Core e migrations versionadas para mudanças de esquema.
- Nunca alterar manualmente o banco como substituto de uma migration versionada.
- Revisar sempre `Up()`, `Down()`, Designer e ModelSnapshot antes de aplicar uma migration.
- Investigar diferenças inesperadas entre modelo e snapshot; não remover operações de migration às cegas.
- Considerar dados existentes, valores padrão, nulabilidade, chaves estrangeiras, índices e compatibilidade SQLite.
- Não excluir, recriar ou substituir banco de dados para resolver divergências sem autorização explícita e plano de preservação.
- Não versionar bancos locais com dados de execução, como `stok.db`.
- Criar índices para consultas e invariantes de unicidade quando necessários; avaliar o custo de índices adicionais.
- Usar transações para operações que alterem múltiplas entidades e exijam consistência.
- Definir comportamento explícito para concorrência, duplicidade e falhas parciais.
- Não executar migrations automaticamente em produção sem estratégia de implantação, backup e validação.

## 6. Segurança, identidade e autorização

- Autenticação identifica o usuário; autorização decide o que ele pode fazer.
- Validar permissões no servidor em todas as operações protegidas; esconder ou desabilitar controles na interface não é segurança suficiente.
- Aplicar escopo por empresa, loja, equipe, operador e sessão conforme o caso de uso.
- Não confiar em IDs, valores, papéis ou permissões enviados pelo cliente sem validação no servidor.
- Aplicar validação de entrada e limites razoáveis para coleções, quantidades, textos e operações.
- Não expor segredos, credenciais, tokens, dados pessoais ou detalhes internos em logs e mensagens ao usuário.
- Usar mensagens de erro úteis, mas sem revelar informações sensíveis.
- Preservar trilha de auditoria para operações críticas.

## 7. Testes e qualidade

### 7.1 Estratégia de testes

- **Testes unitários:** regras, cálculos, validações e componentes isolados.
- **Testes de integração:** persistência, EF Core, transações e colaboração entre serviços.
- **Testes de regressão:** garantir que correções não quebrem fluxos existentes.
- **Testes de concorrência:** operações sujeitas a disputas, duplicidade ou atualização simultânea.
- **Testes negativos:** permissões inválidas, dados inconsistentes, limites e falhas esperadas.

### 7.2 Requisitos para mudanças

Uma alteração deve incluir testes quando mudar regras, cálculos, validações, autorização, persistência ou comportamento crítico. Os testes devem verificar tanto o resultado esperado quanto a ausência de efeitos colaterais indevidos.

### 7.3 Comandos de validação local

Executar na raiz do repositório:

```powershell
dotnet restore .\s-tok.slnx
dotnet test .\s-tok.slnx
dotnet build .\s-tok.slnx
```

Não declarar que testes, build ou migrations foram executados com sucesso sem resultado real fornecido pelo ambiente que os executou. Registrar falhas e corrigir antes de considerar a etapa concluída.

## 8. Interface, UX e acessibilidade

- Manter identidade visual consistente entre módulos.
- Priorizar temas harmônicos, suaves e com contraste suficiente.
- Utilizar hierarquia visual clara, espaçamento consistente e componentes reutilizáveis.
- Garantir responsividade para os dispositivos previstos.
- Fornecer feedback claro para sucesso, validação, carregamento e falhas.
- Evitar ações destrutivas sem confirmação e contexto.
- Não depender apenas de cor para comunicar estados.
- Considerar acessibilidade, navegação por teclado, rótulos e mensagens compreensíveis.
- Não permitir que a interface seja a única camada de validação de regras críticas.

## 9. Desempenho, disponibilidade e escalabilidade

- Medir antes de otimizar; priorizar gargalos comprovados.
- Evitar consultas N+1, carregamento excessivo e consultas sem filtros/limites quando o volume puder crescer.
- Projetar consultas para retornar somente os dados necessários.
- Avaliar índices com base nos padrões reais de leitura e escrita.
- Considerar concorrência e atomicidade em operações de estoque, vendas e caixa.
- Evitar estado compartilhado mutável desnecessário entre requisições.
- Preparar a aplicação para múltiplos terminais acessando o servidor pela rede local.
- Navegadores não devem acessar o arquivo SQLite diretamente.
- Não compartilhar o arquivo SQLite em uma pasta de rede para acesso concorrente por terminais.
- Em implantação local, o banco deve permanecer no servidor da aplicação; planejar backup, restauração, monitoramento, energia e disponibilidade.
- Avaliar WAL, busy timeout e limites de concorrência conforme testes e características do ambiente, sem assumir que resolvem toda disputa.
- Evoluções para cloud e sincronização devem considerar consistência, autenticação, observabilidade e mecanismos de integração apropriados.

## 10. Logs, auditoria e observabilidade

- Registrar eventos técnicos relevantes com contexto suficiente para diagnóstico.
- Não registrar senhas, tokens, segredos ou dados pessoais desnecessários.
- Diferenciar logs técnicos de auditoria de negócio.
- Operações críticas devem permitir identificar autor, momento, entidade afetada e resultado, conforme requisitos de privacidade.
- Evitar capturar e suprimir exceções silenciosamente.
- Mensagens apresentadas ao usuário devem ser claras; detalhes técnicos devem ficar nos logs apropriados.

## 11. Padrão de trabalho para cada tarefa

Toda tarefa relevante deve seguir este fluxo:

1. **Entender o requisito:** esclarecer o comportamento esperado e os critérios de aceite.
2. **Consultar este registro:** identificar princípios, decisões e restrições aplicáveis.
3. **Inspecionar o código atual:** localizar modelos, serviços, regras, páginas, mapeamentos, migrations e testes envolvidos.
4. **Analisar impactos:** verificar dependências, dados existentes, segurança, transações, concorrência e regressões.
5. **Propor a menor solução adequada:** explicar arquivos afetados, decisões e riscos antes de alterações amplas.
6. **Implementar em etapas pequenas:** evitar misturar refatorações não relacionadas com a entrega principal.
7. **Revisar as alterações:** conferir código, nulabilidade, tratamento de erros, autorização, consistência e migrations.
8. **Testar e validar:** adicionar/ajustar testes e solicitar execução local quando necessária.
9. **Registrar decisões permanentes:** atualizar este documento ou criar um ADR quando a decisão arquitetural merecer histórico próprio.
10. **Informar o estado real:** separar claramente o que foi alterado, o que foi verificado e o que ainda depende de execução local.

### 11.1 Padrão de commits

- Preferir commits pequenos, focados e com mensagens que descrevam a intenção.
- Não misturar alterações de funcionalidades independentes.
- Ao trabalhar pela API de conteúdo do GitHub, reconhecer que cada arquivo alterado pode gerar um commit separado; não afirmar atomicidade entre vários arquivos.
- Após criar ou atualizar um arquivo no GitHub, buscá-lo novamente para confirmar o conteúdo gravado.
- Não sobrescrever alterações concorrentes sem buscar a versão atual e reconciliar o conteúdo.

### 11.2 Comunicação e continuidade entre conversas

Ao iniciar uma nova sessão de trabalho:

1. Consultar este Registro Mestre.
2. Consultar o estado atual do repositório e os arquivos relevantes.
3. Identificar a última tarefa concluída, a pendência atual e os testes ainda não executados.
4. Não presumir que uma alteração local foi sincronizada, que uma migration foi aplicada ou que um teste passou sem confirmação.
5. Preservar decisões já estabelecidas; propor mudanças somente com justificativa técnica.

Este documento reduz perda de contexto, mas não substitui a inspeção do repositório nem garante, por si só, que todo o histórico de conversas seja carregado automaticamente.

## 12. Critérios de aceite técnico

Sempre que aplicável, uma entrega só deve ser considerada concluída quando:

- atende ao requisito e aos critérios de aceite;
- respeita autorização e escopo de dados;
- preserva integridade e consistência transacional;
- trata entradas inválidas e falhas esperadas;
- não introduz duplicação evitável;
- possui testes adequados;
- não quebra funcionalidades existentes;
- migrations foram revisadas e aplicadas somente com autorização e validação;
- build e testes foram executados no ambiente apropriado;
- documentação e decisões permanentes foram atualizadas.

## 13. Registro de decisões e alterações

Decisões arquiteturais importantes devem registrar:

- **Contexto:** qual problema ou necessidade motivou a decisão.
- **Decisão:** o que foi escolhido.
- **Alternativas:** opções consideradas e por que foram descartadas.
- **Consequências:** benefícios, custos, riscos e impactos futuros.
- **Data e estado:** quando foi tomada e se continua vigente.

Mudanças neste Registro Mestre devem ser intencionais, revisadas e versionadas no Git.

---

## Regra final

**Toda implementação, correção ou refatoração do S-TOK deve considerar este Registro Mestre, o estado real do código e os requisitos do módulo.** A prioridade é entregar software correto, seguro, simples de manter, testável e preparado para evoluir — sem complexidade desnecessária e sem comprometer dados ou regras de negócio.
