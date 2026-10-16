using System.Data;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Text;
using AgendaE.Aplicacao.Abstracoes;
using AgendaE.Dominio.Entidades;
using AgendaE.Dominio.Enums;
using AgendaE.Infraestrutura.Persistencia;
using AgendaE.Infraestrutura.Seguranca;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MySql.Data.MySqlClient;

const string schemaPermitido = "agendae_testes";
var etapa = "Validar argumentos";

if (args.Length != 0)
{
    Console.Error.WriteLine("Este comando não aceita argumentos. Execute-o interativamente.");
    return 2;
}

try
{
    etapa = "Ler connection string";
    var connectionString = LerEntradaSegura("Connection string MySQL (entrada oculta): ");
    etapa = "Validar schema configurado";
    var connectionSettings = new MySqlConnectionStringBuilder(connectionString);
    if (!connectionSettings.Database.Equals(schemaPermitido, StringComparison.Ordinal))
        throw new BootstrapValidationException("A conexão deve selecionar exatamente o schema agendae_testes.");
    etapa = "Validar servidor local";
    await ValidarEFixarServidorLocalAsync(connectionSettings);

    etapa = "Ler dados do tenant e proprietário";
    var nomeTenant = LerObrigatorio("Nome do tenant: ", 180);
    var slug = LerObrigatorio("Slug único do tenant: ", 100).ToLowerInvariant();
    if (!SlugValido(slug))
        throw new BootstrapValidationException("O slug deve conter apenas letras minúsculas, números e hífens internos.");
    var tipoNegocio = LerTipoNegocio();
    var nomeProprietario = LerObrigatorio("Nome do proprietário: ", 180);
    var email = LerEmail();
    var senha = LerSenha();

    etapa = "Preparar entidades e hash";
    var tenant = new Tenant(nomeTenant, slug, tipoNegocio);
    var usuario = new Usuario(email, nomeProprietario);
    usuario.DefinirSenhaHash(new BcryptHashSenha().Gerar(senha));

    var tenantContext = new BootstrapTenantContext();
    tenantContext.DefinirTenant(tenant.Id);

    etapa = "Configurar contexto de persistência";
    var options = new DbContextOptionsBuilder<AgendaEDbContext>()
        .UseMySQL(connectionSettings.ConnectionString)
        .Options;

    await using var db = new AgendaEDbContext(options, tenantContext);
    etapa = "Abrir transação";
    await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
    try
    {
        etapa = "Confirmar schema conectado";
        await ConfirmarSchemaConectadoAsync(db, schemaPermitido);

        etapa = "Verificar tenants existentes";
        if (await db.Tenants.IgnoreQueryFilters().AnyAsync())
            throw new BootstrapValidationException("Bootstrap cancelado: já existe ao menos um tenant.");

        etapa = "Verificar vínculos existentes";
        if (await db.UsuariosTenants.IgnoreQueryFilters().AnyAsync())
            throw new BootstrapValidationException("Bootstrap cancelado: já existe ao menos um vínculo de usuário e tenant.");

        etapa = "Verificar e-mail existente";
        if (await db.Usuarios.IgnoreQueryFilters().AnyAsync(x => x.Email == usuario.Email))
            throw new BootstrapValidationException("Bootstrap cancelado: o e-mail informado já existe. Os usuários existentes não foram alterados.");

        etapa = "Verificar slug existente";
        if (await db.Tenants.IgnoreQueryFilters().AnyAsync(x => x.Slug == tenant.Slug))
            throw new BootstrapValidationException("Bootstrap cancelado: o slug informado já existe.");

        etapa = "Adicionar tenant, usuário e vínculo";
        var vinculo = new UsuarioTenant(tenant.Id, usuario.Id, PerfilSistema.Proprietario);
        db.Tenants.Add(tenant);
        db.Usuarios.Add(usuario);
        db.UsuariosTenants.Add(vinculo);

        etapa = "Salvar alterações";
        await db.SaveChangesAsync();
        etapa = "Confirmar transação";
        await transaction.CommitAsync();
    }
    catch
    {
        try
        {
            await transaction.RollbackAsync();
        }
        catch
        {
            // Do not replace the original failure or print provider details that may contain connection data.
        }

        throw;
    }

    Console.WriteLine("Bootstrap concluído.");
    Console.WriteLine($"TenantId: {tenant.Id}");
    return 0;
}
catch (Exception ex)
{
    var tipoExcecao = TipoDaCausa(ex).GetType().Name;
    var codigoMySql = ObterCodigoMySql(ex);
    Console.Error.WriteLine(
        $"Bootstrap abortado na etapa '{etapa}': tipo={tipoExcecao}; código MySQL={codigoMySql?.ToString() ?? "não disponível"}. {MensagemSegura(ex)}");
    return 1;
}

static async Task ConfirmarSchemaConectadoAsync(AgendaEDbContext db, string schemaEsperado)
{
    await db.Database.OpenConnectionAsync();
    await using var command = db.Database.GetDbConnection().CreateCommand();
    command.CommandText = "SELECT DATABASE()";
    command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
    var schemaConectado = Convert.ToString(await command.ExecuteScalarAsync());
    if (!string.Equals(schemaConectado, schemaEsperado, StringComparison.Ordinal))
        throw new BootstrapValidationException("Conexão abortada: o servidor não selecionou exatamente o schema agendae_testes.");
}

static async Task ValidarEFixarServidorLocalAsync(MySqlConnectionStringBuilder connectionSettings)
{
    IPAddress[] enderecos;
    if (IPAddress.TryParse(connectionSettings.Server, out var enderecoLiteral))
    {
        enderecos = [enderecoLiteral];
    }
    else
    {
        try
        {
            enderecos = await Dns.GetHostAddressesAsync(connectionSettings.Server);
        }
        catch (SocketException)
        {
            throw new BootstrapValidationException("Não foi possível resolver o servidor MySQL com segurança.");
        }
        catch (ArgumentException)
        {
            throw new BootstrapValidationException("Não foi possível resolver o servidor MySQL com segurança.");
        }
    }

    var enderecosUnicos = enderecos.Distinct().ToArray();
    if (enderecosUnicos.Length != 1)
        throw new BootstrapValidationException("A resolução do servidor MySQL é ambígua ou não retornou endereço.");

    if (!IPAddress.IsLoopback(enderecosUnicos[0]))
        throw new BootstrapValidationException("O servidor MySQL resolvido não é um endereço de loopback.");

    connectionSettings.ConnectionProtocol = MySqlConnectionProtocol.Tcp;
    connectionSettings.Server = enderecosUnicos[0].ToString();
}

static string LerObrigatorio(string prompt, int maximo)
{
    Console.Write(prompt);
    var valor = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(valor) || valor.Length > maximo)
        throw new BootstrapValidationException("Valor vazio ou acima do limite permitido.");
    return valor;
}

static string LerEmail()
{
    var email = LerObrigatorio("E-mail do proprietário: ", 320).ToLowerInvariant();
    if (!new EmailAddressAttribute().IsValid(email))
        throw new BootstrapValidationException("O e-mail informado não é válido.");

    try
    {
        if (!string.Equals(new MailAddress(email).Address, email, StringComparison.OrdinalIgnoreCase))
            throw new BootstrapValidationException("O e-mail informado não é válido.");
    }
    catch (FormatException)
    {
        throw new BootstrapValidationException("O e-mail informado não é válido.");
    }

    return email;
}

static TipoNegocio LerTipoNegocio()
{
    Console.WriteLine("Tipos de negócio: " + string.Join(", ", Enum.GetNames<TipoNegocio>()));
    var valor = LerObrigatorio("Tipo de negócio: ", 40);
    if (!Enum.TryParse<TipoNegocio>(valor, ignoreCase: true, out var tipo) || !Enum.IsDefined(tipo))
        throw new BootstrapValidationException("Tipo de negócio inválido.");
    return tipo;
}

static bool SlugValido(string slug) =>
    slug.Length > 0 &&
    slug[0] != '-' &&
    slug[^1] != '-' &&
    !slug.Contains("--", StringComparison.Ordinal) &&
    slug.All(caractere => caractere is >= 'a' and <= 'z' or >= '0' and <= '9' or '-');

static string LerSenha()
{
    var senha = LerEntradaSegura("Senha do proprietário (mínimo 12 caracteres): ");
    var confirmacao = LerEntradaSegura("Confirme a senha: ");
    if (!string.Equals(senha, confirmacao, StringComparison.Ordinal))
        throw new BootstrapValidationException("As senhas não conferem.");
    if (Encoding.UTF8.GetByteCount(senha) < 12 || Encoding.UTF8.GetByteCount(senha) > 72)
        throw new BootstrapValidationException("A senha deve ter entre 12 e 72 bytes em UTF-8.");
    return senha;
}

static string LerEntradaSegura(string prompt)
{
    Console.Write(prompt);
    var valor = new StringBuilder();
    while (true)
    {
        var tecla = Console.ReadKey(intercept: true);
        if (tecla.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            break;
        }

        if (tecla.Key == ConsoleKey.Backspace)
        {
            if (valor.Length > 0)
                valor.Length--;
            continue;
        }

        if (!char.IsControl(tecla.KeyChar))
            valor.Append(tecla.KeyChar);
    }

    if (valor.Length == 0)
        throw new BootstrapValidationException("Entrada obrigatória não informada.");
    return valor.ToString();
}

static Type TipoDaCausa(Exception exception)
{
    var atual = exception;
    while (atual.InnerException is not null)
        atual = atual.InnerException;
    return atual.GetType();
}

static int? ObterCodigoMySql(Exception exception)
{
    for (Exception? atual = exception; atual is not null; atual = atual.InnerException)
    {
        if (atual is MySqlException mysqlException)
            return mysqlException.Number;
    }

    return null;
}

static string MensagemSegura(Exception exception) => exception switch
{
    BootstrapValidationException => exception.Message,
    _ => "Detalhes internos foram omitidos para proteger credenciais e dados pessoais."
};

sealed class BootstrapValidationException(string message, Exception? innerException = null)
    : Exception(message, innerException);

sealed class BootstrapTenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }
    public Guid? UsuarioId => null;
    public Guid? UnidadeId => null;
    public bool EstaAutenticado => false;

    public void DefinirTenant(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant inválido.", nameof(tenantId));
        TenantId = tenantId;
    }
}
