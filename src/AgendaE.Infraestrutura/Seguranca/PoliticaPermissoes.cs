using AgendaE.Dominio.Enums;

namespace AgendaE.Infraestrutura.Seguranca;

public static class Permissoes
{
    public const string AgendaVisualizar = "Agenda.Visualizar";
    public const string AgendaCriar = "Agenda.Criar";
    public const string AgendaAlterar = "Agenda.Alterar";
    public const string AgendaCancelar = "Agenda.Cancelar";
    public const string ClienteCatalogoVisualizar = "Cliente.Catalogo.Visualizar";
    public const string ClienteDisponibilidadeVisualizar = "Cliente.Disponibilidade.Visualizar";
    public const string ClienteAgendamentosVisualizar = "Cliente.Agendamentos.Visualizar";
    public const string ClienteAgendamentosCriar = "Cliente.Agendamentos.Criar";
    public const string ClienteAgendamentosCancelar = "Cliente.Agendamentos.Cancelar";
    public const string AgendaConfiguracaoAlterar = "Agenda.Configuracao.Alterar";
    public const string ClientesVisualizar = "Clientes.Visualizar";
    public const string ClientesCriar = "Clientes.Criar";
    public const string ClientesAlterar = "Clientes.Alterar";
    public const string ServicosVisualizar = "Servicos.Visualizar";
    public const string ServicosCriar = "Servicos.Criar";
    public const string ServicosAlterar = "Servicos.Alterar";
    public const string ProfissionaisVisualizar = "Profissionais.Visualizar";
    public const string ProfissionaisCriar = "Profissionais.Criar";
    public const string ProfissionaisAlterar = "Profissionais.Alterar";
    public const string UnidadesVisualizar = "Unidades.Visualizar";
    public const string UnidadesCriar = "Unidades.Criar";
    public const string UnidadesAlterar = "Unidades.Alterar";
    public const string FinanceiroVisualizar = "Financeiro.Visualizar";
}

public static class PoliticaPermissoes
{
    private static readonly IReadOnlyDictionary<PerfilSistema, HashSet<string>> PorPerfil = new Dictionary<PerfilSistema, HashSet<string>>
    {
        [PerfilSistema.Proprietario] = [Permissoes.AgendaVisualizar, Permissoes.AgendaCriar, Permissoes.AgendaAlterar, Permissoes.AgendaCancelar, Permissoes.AgendaConfiguracaoAlterar, Permissoes.ClientesVisualizar, Permissoes.ClientesCriar, Permissoes.ClientesAlterar, Permissoes.ServicosVisualizar, Permissoes.ServicosCriar, Permissoes.ServicosAlterar, Permissoes.ProfissionaisVisualizar, Permissoes.ProfissionaisCriar, Permissoes.ProfissionaisAlterar, Permissoes.UnidadesVisualizar, Permissoes.UnidadesCriar, Permissoes.UnidadesAlterar, Permissoes.FinanceiroVisualizar],
        [PerfilSistema.Administrador] = [Permissoes.AgendaVisualizar, Permissoes.AgendaCriar, Permissoes.AgendaAlterar, Permissoes.AgendaCancelar, Permissoes.AgendaConfiguracaoAlterar, Permissoes.ClientesVisualizar, Permissoes.ClientesCriar, Permissoes.ClientesAlterar, Permissoes.ServicosVisualizar, Permissoes.ServicosCriar, Permissoes.ServicosAlterar, Permissoes.ProfissionaisVisualizar, Permissoes.ProfissionaisCriar, Permissoes.ProfissionaisAlterar, Permissoes.UnidadesVisualizar, Permissoes.UnidadesCriar, Permissoes.UnidadesAlterar, Permissoes.FinanceiroVisualizar],
        [PerfilSistema.Recepcao] = [Permissoes.AgendaVisualizar, Permissoes.AgendaCriar, Permissoes.AgendaAlterar, Permissoes.AgendaCancelar, Permissoes.ClientesVisualizar, Permissoes.ClientesCriar, Permissoes.ClientesAlterar, Permissoes.ServicosVisualizar, Permissoes.ServicosCriar, Permissoes.ServicosAlterar, Permissoes.ProfissionaisVisualizar, Permissoes.ProfissionaisCriar, Permissoes.ProfissionaisAlterar, Permissoes.UnidadesVisualizar, Permissoes.UnidadesCriar, Permissoes.UnidadesAlterar],
        [PerfilSistema.Profissional] = [Permissoes.AgendaVisualizar, Permissoes.AgendaAlterar, Permissoes.ClientesVisualizar, Permissoes.ServicosVisualizar, Permissoes.ProfissionaisVisualizar, Permissoes.UnidadesVisualizar],
        [PerfilSistema.Cliente] = [Permissoes.ClienteCatalogoVisualizar, Permissoes.ClienteDisponibilidadeVisualizar, Permissoes.ClienteAgendamentosVisualizar, Permissoes.ClienteAgendamentosCriar, Permissoes.ClienteAgendamentosCancelar]
    };

    public static bool Tem(PerfilSistema perfil, string permissao) => PorPerfil.TryGetValue(perfil, out var permissoes) && permissoes.Contains(permissao);
}
