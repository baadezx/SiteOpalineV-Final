# Opaline — Fase 2 (API + banco + client)

> **Status honesto:** este código foi escrito e revisado estaticamente, mas **não foi compilado nem executado** no ambiente
> em que foi gerado (sem .NET SDK, sem SQL Server e sem acesso a pacotes). Nenhum teste foi rodado.
> Siga a seção "Primeira execução" e rode `dotnet test`; corrija o que o compilador/teste apontar antes de publicar.

## Primeira execução

```bash
# 1) Segredo do JWT (NUNCA no código/repositório). Mínimo 32 caracteres.
cd OpalineAPI
dotnet user-secrets set "Jwt:Key" "troque-por-uma-chave-aleatoria-com-mais-de-32-caracteres"

# (opcional) administrador inicial — necessário para escrever produtos/categorias e mudar status de pedidos
# (em desenvolvimento o admin já vem de appsettings.Development.json: adm@opaline.com)
dotnet user-secrets set "Admin:Email" "admin@suaLoja.com"
dotnet user-secrets set "Admin:Senha"  "UmaSenhaForte123"

# 2) Migration (NÃO foi gerada aqui: precisa do SDK). Não-destrutiva: só adiciona.
dotnet ef migrations add Fase2_JwtPedidosEnderecos
dotnet ef database update

# 3) Rodar
dotnet run                      # API em https://localhost:7001
cd ../Opaline_PF && dotnet run  # Client; ApiSettings:BaseUrl em appsettings.json
```

Em produção use variáveis de ambiente (`Jwt__Key`, `Admin__Email`, `Admin__Senha`, `ConnectionStrings__DefaultConnection`) ou um cofre de segredos.

### Sobre a migration
- Ela adiciona: tabelas do ASP.NET Identity (`AspNetUsers`, `AspNetRoles`, …), `Pedidos`, `ItensPedido`, `Enderecos`, `RefreshTokens`, `FreteOpcoes`, e as colunas `PrecoPromocional`, `ImagemUrl`, `DataCriacao` em `Produtos`.
- `Produtos.DataCriacao` é criada com `defaultValueSql: "GETUTCDATE()"`: produtos já existentes recebem a data da migration (ficam "novos" até alguém ajustar a data). Se quiser outra data, altere o `Up()` antes de aplicar.
- **Nada é apagado:** a tabela legada `Compras` é mantida (sem endpoints). Ela nunca teve usuário, então **não dá para migrar compras antigas para usuários** — ficam apenas como histórico.
- Revise o arquivo gerado antes do `database update`. Se o EF propuser algo destrutivo, pare e ajuste.

## Estratégia de autenticação (JWT)
- `POST /api/auth/register|login` → `{ accessToken, refreshToken, ... }`. Access token JWT (HS256, 15 min), claims `sub/email/name/role`, validação de issuer, audience, assinatura e expiração.
- Refresh token: 64 bytes aleatórios, **guardado só como hash SHA-256**, validade 14 dias, **rotação a cada uso**; reutilizar um refresh já rotacionado (fora de 10 s de tolerância a corridas) revoga todas as sessões do usuário.
- `POST /api/auth/logout` revoga o refresh token. `GET /api/auth/me` exige JWT.
- Bloqueio de conta: 5 senhas erradas → 5 min (HTTP 423).
- Papéis: `Cliente` (padrão no cadastro) e `Admin`. Escrita em produtos/categorias e `PUT /api/pedidos/{id}/status` exigem `Admin`.
- Client (BFF): o JWT **nunca vai para o browser**. O client MVC guarda access/refresh token dentro de um cookie `HttpOnly + Secure + SameSite=Lax` criptografado (Data Protection), só como contêiner (não é sessão do Identity). `OnValidatePrincipal` renova o token perto de expirar e derruba a sessão se o refresh falhar. Nada em localStorage.
- CORS: desligado (o client chama a API pelo servidor). Para um front em outra origem, preencha `Cors:AllowedOrigins`.

## Painel administrativo e frete editável
- Entre com a conta do `Admin:Email`/`Admin:Senha` (criada automaticamente ao subir a API se esses segredos existirem). O menu da conta mostra **Painel administrativo** (`/Admin`): produtos (preço, promoção, imagem, estoque), categorias, **opções de frete** e pedidos (marcar enviado/entregue).
- Frete fica na tabela `FreteOpcoes` (código, nome, valor, prazo, ativo). `Frete:Opcoes` do `appsettings.json` é só a **semente da primeira execução** (tabela vazia); depois quem manda é o painel. Se apagar todas as opções e reiniciar a API, a semente é recriada.
- Só opções **ativas** aparecem no checkout; o servidor revalida e usa o valor do banco. Editar uma opção não altera pedidos antigos (eles guardam cópia).
- A opção semente `padrao` (R$ 0,00, 7 dias) é **provisória**: ajuste no painel.
- Os papéis ficam no cookie desde o login: se promover alguém a Admin, ele precisa sair e entrar de novo. A API sempre revalida o papel no JWT.
- Para promover outro usuário a Admin não há tela (ainda): use o seed (`Admin:*`) ou o banco (tabela `AspNetUserRoles`).

## Textos institucionais
`Opaline_PF/Services/ConteudoInstitucional.cs` (Privacidade, Trocas e Devoluções, Termos). São **rascunhos** com o aviso visível; o que depende da loja está como `[A DEFINIR PELA LOJA]`. Para remover o aviso após revisão jurídica: `ExibirAvisoRascunho = false`.

## Testes
- `OpalineAPI.Tests`: sobe a API real (WebApplicationFactory) contra um banco **SQL Server LocalDB descartável** (`OpalineDb_Tests_<guid>`). Cobre auth/JWT (registro, login, bloqueio, token inválido/expirado/chave errada, refresh e rotação, logout, papéis), pedidos (multi-item, total no servidor, snapshot de preço, rollback, estoque concorrente, propriedade, cancelamento, status), produtos (promoção, imagem, data de criação, novidades, mais vendidos, exclusão com pedidos), endereços (CRUD, propriedade) e frete.
- `Opaline_PF.Tests`: DTOs, textos institucionais e UI (páginas institucionais, redirecionamento de áreas privadas, tolerância à API fora do ar).
- Rodar: `dotnet test` na raiz (a API precisa de LocalDB, só Windows).

## Dependem de serviços externos / ainda não existentes
Gateway de pagamento (pagamento só é *registrado*), cálculo de frete por transportadora/CEP, e-mail transacional (confirmação de conta/recuperação de senha), consulta de CEP (preenchimento automático do endereço), cupons/descontos (`Desconto` sempre 0).
