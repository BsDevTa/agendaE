export type StatusAgendamento = 0 | 1 | 2;

export interface AgendamentoDashboard {
  id: string;
  tenantId: string;
  unidadeId: string;
  profissionalId: string;
  clienteId: string;
  servicoId: string;
  inicio: string;
  fim: string;
  status: StatusAgendamento;
  criadoEm: string;
  atualizadoEm: string | null;
  clienteNome: string | null;
  profissionalNome: string | null;
  servicoNome: string | null;
  unidadeNome: string | null;
  unidadeFusoHorario: string | null;
}
