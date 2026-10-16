import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Cliente, ClienteRequest, ClienteStatusRequest } from './clientes.models';

@Injectable({ providedIn: 'root' })
export class ClientesService {
  private readonly endpoint = '/api/v1/clientes';

  constructor(private readonly http: HttpClient) {}

  listar(): Observable<Cliente[]> {
    return this.http.get<Cliente[]>(this.endpoint);
  }

  obterPorId(id: string): Observable<Cliente> {
    return this.http.get<Cliente>(`${this.endpoint}/${id}`);
  }

  criar(request: ClienteRequest): Observable<Cliente> {
    return this.http.post<Cliente>(this.endpoint, request);
  }

  atualizar(id: string, request: ClienteRequest): Observable<Cliente> {
    return this.http.put<Cliente>(`${this.endpoint}/${id}`, request);
  }

  alterarStatus(id: string, ativo: boolean): Observable<Cliente> {
    const request: ClienteStatusRequest = { ativo };
    return this.http.patch<Cliente>(`${this.endpoint}/${id}/status`, request);
  }

  criarConvite(id: string): Observable<ConviteClienteResponse> {
    return this.http.post<ConviteClienteResponse>(`${this.endpoint}/${id}/convites`, {});
  }
}

export interface ConviteClienteResponse {
  token: string;
  expiraEm: string;
}
