export interface ServicoCliente {
  id: string;
  nome: string;
  descricao: string | null;
  duracaoMinutos: number;
  preco: number;
}

export interface UnidadeCliente {
  id: string;
  nome: string;
  fusoHorario: string;
}

export interface ProfissionalCliente {
  id: string;
  nome: string;
}

export interface HorarioClienteDisponivel {
  profissionalId: string;
  inicio: string;
  fim: string;
}

export interface AgendamentoCliente {
  id: string;
  inicio: string;
  fim: string;
  status: number;
  servico: string | null;
  unidade: string | null;
  profissional: string | null;
}

export interface CriarAgendamentoClienteRequest {
  unidadeId: string;
  servicoId: string;
  profissionalId: string;
  inicio: string;
}
