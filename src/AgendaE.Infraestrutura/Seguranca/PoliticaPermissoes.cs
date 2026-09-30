using AgendaE.Dominio.Enums;

namespace AgendaE.Infraestrutura.Seguranca;

public static class Permissoes
{
    public const string AgendaVisualizar = "Agenda.Visualizar";
    public const string AgendaCriar = "Agenda.Criar";
    public const string AgendaAlterar = "Agenda.Alterar";
    public const string AgendaCancelar = "Agenda.Cancelar";
    public const string ClientesVisualizar = "Clientes.Visualizar";
    public const string ClientesCriar = "Clientes.Criar";
    public const string ClientesAlterar = "Clientes.Alterar";
    public const string ServicosVisualizar = "Servicos.Visualizar";
    public const string FinanceiroVisualizar = "Financeiro.Visualizar";
}

public static class PoliticaPermissoes
{
    private static readonly IReadOnlyDictionary<PerfilSistema, HashSet<string>> PorPerfil = new Dictionary<PerfilSistema, HashSet<string>>
    {
        [PerfilSistema.Proprietario] = [Permissoes.AgendaVisualizar, Permissoes.AgendaCriar, Permissoes.AgendaAlterar, Permissoes.AgendaCancelar, Permissoes.ClientesVisualizar, Permissoes.ClientesCriar, Permissoes.ClientesAlterar, Permissoes.ServicosVisualizar, Permissoes.FinanceiroVisualizar],
        [PerfilSistema.Administrador] = [Permissoes.AgendaVisualizar, Permissoes.AgendaCriar, Permissoes.AgendaAlterar, Permissoes.AgendaCancelar, Permissoes.ClientesVisualizar, Permissoes.ClientesCriar, Permissoes.ClientesAlterar, Permissoes.ServicosVisualizar, Permissoes.FinanceiroVisualizar],
        [PerfilSistema.Recepcao] = [Permissoes.AgendaVisualizar, Permissoes.AgendaCriar, Permissoes.AgendaAlterar, Permissoes.AgendaCancelar, Permissoes.ClientesVisualizar, Permissoes.ClientesCriar, Permissoes.ClientesAlterar, Permissoes.ServicosVisualizar],
        [PerfilSistema.Profissional] = [Permissoes.AgendaVisualizar, Permissoes.AgendaAlterar, Permissoes.ClientesVisualizar, Permissoes.ServicosVisualizar],
        [PerfilSistema.Cliente] = [Permissoes.AgendaVisualizar]
    };

    public static bool Tem(PerfilSistema perfil, string permissao) => PorPerfil.TryGetValue(perfil, out var permissoes) && permissoes.Contains(permissao);
}
