# VanderPão

Sistema acadêmico para uma distribuidora de produtos de panificação. A solução reúne API ASP.NET Core, painel administrativo web e aplicativo .NET MAUI para vendedores, com MySQL central e SQLite local para o trabalho offline.

## Funcionalidades

- Login com perfis de administrador e vendedor; senhas armazenadas com hash e sessão web protegida.
- Gestão de vendedores, clientes, carteira e sequência de rota. Alterações de rota entram em vigor após 24 horas.
- Catálogo com categorias, preço, estoque inteiro e validade; filtros para produtos vencidos e próximos do vencimento.
- App Android com sincronização de rota, catálogo e formas de pagamento, rascunhos SQLite, pausa e retomada de ciclos, registro de pedidos ou visitas puladas, e histórico do cliente.
- Envio idempotente de ciclos completos para evitar pedidos duplicados quando a conexão cai.
- Conferência administrativa do corte proporcional de estoque, confirmação transacional, vendas, parcelas e contas a receber.
- Consulta de vendas e recebíveis; previsão de encargos e recebimento manual integral.
- Condições: à vista com desconto fixo de 18%; 7/14 dias; 7/14/21 dias. Encargos e desconto por antecipação seguem as regras do documento de especificação.

## Componentes

- `src/Distribuidora.Core`: contratos e regras de cálculo compartilhadas.
- `src/Distribuidora.Api`: API, autenticação, persistência e fluxos transacionais.
- `src/Distribuidora.Web`: painel administrativo MVC/Razor.
- `src/Distribuidora.Mobile`: aplicativo .NET MAUI para Android, com armazenamento SQLite.
- `docker-compose.yml`: MySQL para desenvolvimento local.

## Requisitos

- .NET 10 SDK.
- Docker Desktop para subir o MySQL local.
- Para compilar o aplicativo Android: workload .NET MAUI/Android e Android SDK.

## Iniciar API e painel (PowerShell)

1. Copie `.env.example` para `.env` e inicie o banco:

   ```powershell
   Copy-Item .env.example .env
   docker compose up -d mysql
   ```

2. Configure as credenciais locais do banco e o primeiro administrador no terminal da API. A senha inicial precisa ter ao menos 12 caracteres:

   ```powershell
   $env:ConnectionStrings__MySql = "Server=localhost;Port=3306;Database=vanderpao;User ID=vanderpao;Password=vanderpao_local;"
   $env:BootstrapAdmin__Login = "ADMIN"
   $env:BootstrapAdmin__Password = "troque-por-uma-senha-local-forte"
   dotnet run --project src/Distribuidora.Api --urls http://localhost:5080
   ```

   Em Development, a API inicializa o esquema e cria o administrador somente se o login ainda não existir. As formas Pix, Boleto, Dinheiro, Crédito e Débito também são cadastradas se estiverem ausentes. O segredo não é gravado nos arquivos do projeto.

3. Em outro terminal, inicie o painel:

   ```powershell
   dotnet run --project src/Distribuidora.Web --urls http://localhost:5007
   ```

   Acesse `http://localhost:5007` e entre com o login e senha do administrador. A API responde em `http://localhost:5080/api/health`.

## Banco existente

Na primeira inicialização em Development, `SchemaInitializer` cria as tabelas ausentes e aplica as alterações previstas para o banco legado. Estoques legados são convertidos para inteiro somente se todos os valores forem inteiros; se houver frações, a inicialização para e informa o problema em vez de arredondar. Produtos legados sem validade recebem uma data sentinela vencida e precisam ser revisados pelo administrador antes de venda. Faça backup antes de apontar a aplicação para dados importantes.

## Aplicativo Android

Abra `DistribuidoraPanificacao.sln` em um ambiente com .NET MAUI instalado e execute `Distribuidora.Mobile` em um emulador ou aparelho Android. No emulador padrão, use `http://10.0.2.2:5080/`; no aparelho físico, informe o endereço IP da máquina que executa a API na tela de login. Entre com uma conta de vendedor criada pelo administrador.

O catálogo e a rota sincronizados ficam disponíveis localmente. Pedidos são guardados em ciclos e enviados quando a conexão estiver disponível. Novos clientes cadastrados pelo app passam a integrar a carteira após o prazo de 24 horas.

## Compilar

```powershell
dotnet build src/Distribuidora.Api/Distribuidora.Api.csproj
dotnet build src/Distribuidora.Web/Distribuidora.Web.csproj
dotnet build src/Distribuidora.Mobile/Distribuidora.Mobile.csproj -f net10.0-android -r android-arm64
```

O caminho do projeto deve usar caracteres ASCII para empacotar o Android com o Android Asset Packaging Tool. A compilação dos projetos API e Web não tem essa restrição.

## Implantação

Os valores do Compose são apenas para desenvolvimento local. Em produção, configure MySQL e HTTPS, use segredos próprios fora do repositório, restrinja `Database:CreateSchemaOnStartup` e prepare o banco com uma estratégia de migração controlada. O token da API expira em 12 horas; a autorização verifica o estado e o perfil do usuário em cada requisição.
