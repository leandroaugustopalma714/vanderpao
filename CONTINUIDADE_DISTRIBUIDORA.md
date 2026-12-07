# VanderPão — registro de entrega

Atualizado em 07/12/2026.

## Escopo concluído

- Solução com projetos Core, API, painel MVC e aplicativo MAUI para Android.
- Autenticação de administrador e vendedor, permissões por perfil e escopo da carteira do vendedor.
- Gestão de clientes, vendedores, categorias, produtos, validade e formas de pagamento.
- Planejamento de rota com alteração efetiva após 24 horas.
- Aplicativo com sincronização, rascunhos de ciclo em SQLite, pedidos, visitas puladas, recuperação idempotente de envios e histórico do cliente.
- Conferência administrativa do lote, sugestão de corte proporcional, confirmação de venda e geração de parcelas/recebíveis.
- Consulta e recebimento manual de contas a receber.
- Inicialização e atualização controlada do esquema MySQL, com validação para estoques legados fracionários.
- README com inicialização, configuração do administrador, execução, build e limites de implantação.

## Verificações executadas

- Build API: passou, sem warnings ou erros (`--no-restore`).
- Build Web: passou, sem warnings ou erros (`--no-restore`).
- Build MAUI Android: compilou assemblies .NET do app, mas o Android Asset Packaging Tool falhou ao acessar recursos gerados neste ambiente Windows restrito (APT2144/APT2261). Não houve execução em aparelho/emulador.
- `git diff --check`: sem erros de whitespace; Git emitiu avisos de conversão de LF para CRLF.
- Não foram adicionados nem executados testes automatizados.

## Publicação

O usuário autorizou substituir o conteúdo de `https://github.com/leandroaugustopalma714/vanderpao` depois de concluir o projeto. Fazer a publicação como etapa final, sem arquivos locais de configuração/secrets (`.env` é ignorado pelo Git). A branch local atual é `main` e `origin` aponta para esse repositório.
