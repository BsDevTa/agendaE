export interface LoginRequest {
  email: string;
  senha: string;
  tenantId: string;
}

export interface LoginResponse {
  accessToken: string;
  refreshToken: string;
  expiraEm: string;
}

export interface AuthContextResponse {
  usuarioId: string | null;
  tenantId: string | null;
  unidadeId: string | null;
  autenticado: boolean;
}

export interface AuthSession {
  email: string;
  tenantId: string;
}
