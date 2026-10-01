export interface Servico {
  id: string;
  tenantId: string;
  nome: string;
  descricao: string | null;
  duracaoMinutos: number;
  preco: number;
  ativo: boolean;
  criadoEm: string;
  atualizadoEm: string | null;
}

export interface ServicoRequest {
  nome: string;
  descricao: string | null;
  duracaoMinutos: number;
  preco: number;
}

export interface ServicoStatusRequest {
  ativo: boolean;
}
