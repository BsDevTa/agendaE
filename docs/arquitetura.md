# Arquitetura inicial

AgendaE é um monólito modular com separação em Domínio, Aplicação, Infraestrutura e API. O projeto de domínio não referencia bibliotecas externas; a API não acessa persistência diretamente.

Serviços como WhatsApp, notificações, financeiro e automações permanecem módulos internos nesta fase. A extração futura de workers ou serviços pode ocorrer quando houver uma necessidade operacional, preservando os contratos e limites dos módulos.

## Multi-tenancy

`ITenantContext` lê tenant, usuário e unidade das claims do principal autenticado. Nunca aceite `TenantId` como filtro de segurança vindo do corpo, query string ou rota. Entidades tenant-scoped implementam `ITenantEntity`; o DbContext filtra consultas e valida inserts, updates e deletes. Consultas administrativas sem tenant autenticado devem usar um fluxo explícito e restrito, não `IgnoreQueryFilters` em endpoints comuns.

Uma nova entidade tenant-scoped deve implementar `ITenantEntity`, ter query filter, índice apropriado incluindo TenantId e testes de isolamento antes de ser exposta por API. Para relacionamentos entre entidades do tenant, use chaves estrangeiras compostas por `TenantId` e identificador para impedir vínculos cruzados no próprio banco.

O isolamento multi-tenant e a consistência da agenda são requisitos de primeira ordem. Cada caminho de leitura e escrita deve derivar tenant das claims autenticadas. O contexto falha fechado ao tentar gravar sem tenant.

## Agenda concorrente

O caso de uso `ReservaAgendamentoService` obtém TenantId do contexto autenticado, verifica sobreposição pelo tenant, unidade e profissional, e delega gravação ao repositório. O repositório repete a verificação dentro de uma transação serializável antes de salvar, para que reservas simultâneas não sejam aceitas por uma verificação feita apenas fora da transação. Todos os escritores de agendamento devem usar esse caminho. Testes concorrentes com o MySQL real são necessários para validar o comportamento de isolamento e retries de deadlock do provider antes de produção.

Relacionamentos entre unidade, estabelecimento e agendamento usam chaves alternativas compostas com TenantId, evitando vínculo acidental entre tenants.

## Módulos por estabelecimento

`ModuloTenant` representa capacidade geral habilitada para a conta. `ModuloEstabelecimento` permite ativação específica por estabelecimento. Clube de Ofertas é opcional e fica no nível do estabelecimento; o enum `Modulo` o disponibiliza como opção, e não como módulo obrigatório.

## Segurança e autenticação

JWT é configurado por variáveis de ambiente e inclui validação de emissor, audiência, assinatura e expiração. Não há segredo padrão no código. Senhas devem ser processadas por `IPasswordHasher<T>` no serviço de identidade; tokens de atualização devem ser armazenados somente como hash, rotacionados e revogáveis. O cookie de atualização deve ser HttpOnly, Secure e SameSite definido conforme o domínio de implantação.

O pipeline já reserva pontos para CORS, rate limiting, autorização, health checks e OpenAPI. Não há endpoints de login ou refresh até que os fluxos de identidade e armazenamento de tokens sejam implementados.

## Persistência

O provider único é `MySql.EntityFrameworkCore`; mantenha as versões EF Core e provider alinhadas à linha 10 estável. A conexão é opcional no ambiente local, para permitir iniciar a API sem banco; recursos de persistência só devem ser registrados quando a conexão estiver configurada.

## Próximos incrementos

1. Modelar permissões e vínculos com chaves compostas e dados tenant-scoped restantes.
2. Implementar identidade, login, seleção de tenant, JWT, refresh token, logout e revogação.
3. Implementar convites de cliente usando token aleatório, hash persistido, limites de uso e invalidação ao regenerar.
4. Criar migrações, testes de isolamento com MySQL e casos de autorização.
5. Completar permissões e o ciclo de vida de módulos por tenant/estabelecimento.
6. Acrescentar casos de uso de clientes e financeiro sem reduzir as garantias de isolamento e concorrência.
