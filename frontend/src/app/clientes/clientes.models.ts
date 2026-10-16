export interface Cliente {
  id: string;
  tenantId: string;
  nome: string;
  email: string | null;
  telefone: string | null;
  documento: string | null;
  ativo: boolean;
  contaVinculada: boolean;
  criadoEm: string;
  atualizadoEm: string | null;
}

export interface ClienteRequest {
  nome: string;
  email: string | null;
  telefone: string | null;
  documento: string | null;
}

export interface ClienteStatusRequest {
  ativo: boolean;
}
