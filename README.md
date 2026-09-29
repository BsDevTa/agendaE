# AgendaE

Fundação de backend para um SaaS multi-tenant de gestão de serviços, em monólito modular .NET 10 e MySQL 8. O projeto mantém regras de domínio independentes da API e da persistência.

## Estrutura

- `src/AgendaE.Dominio`: entidades e tipos de domínio.
- `src/AgendaE.Aplicacao`: contratos e contexto do tenant.
- `src/AgendaE.Infraestrutura`: EF Core, provider MySQL e filtros tenant.
- `src/AgendaE.Api`: pipeline HTTP, OpenAPI, autenticação JWT configurável, CORS, rate limiting e health check.
- `tests`: projetos para testes unitários e integração.
- `docker-compose.yml`: MySQL 8.4 local.

## Executar

Requer SDK .NET 10. Copie `.env.example` para `.env`, troque os segredos de desenvolvimento e inicie `docker compose up -d mysql`. Configure `ConnectionStrings__AgendaE` e as opções `Authentication__Jwt__*` no ambiente. Execute `dotnet restore` e `dotnet run --project src/AgendaE.Api`.

O JWT só é habilitado quando a chave estiver configurada; não use a chave de exemplo em produção. A API ainda não oferece fluxos de login/refresh ou endpoints de negócio.

O agendamento reserva horários por tenant, unidade e profissional, com nova verificação em transação serializável. Todas as gravações devem passar por esse caso de uso. Clube de Ofertas é opcional por estabelecimento (`ModuloEstabelecimento`). Consulte a documentação sobre validação de concorrência com MySQL.

## Versões

O alvo é `net10.0`. O provider usado é somente `MySql.EntityFrameworkCore`, sem mistura de providers. Consulte `docs/arquitetura.md` para os limites atuais e próximos incrementos.
