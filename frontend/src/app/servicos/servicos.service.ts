import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Servico, ServicoRequest, ServicoStatusRequest } from './servicos.models';

@Injectable({ providedIn: 'root' })
export class ServicosService {
  private readonly endpoint = '/api/v1/servicos';

  constructor(private readonly http: HttpClient) {}

  listar(): Observable<Servico[]> {
    return this.http.get<Servico[]>(this.endpoint);
  }

  obterPorId(id: string): Observable<Servico> {
    return this.http.get<Servico>(`${this.endpoint}/${id}`);
  }

  criar(request: ServicoRequest): Observable<Servico> {
    return this.http.post<Servico>(this.endpoint, request);
  }

  atualizar(id: string, request: ServicoRequest): Observable<Servico> {
    return this.http.put<Servico>(`${this.endpoint}/${id}`, request);
  }

  alterarStatus(id: string, ativo: boolean): Observable<Servico> {
    const request: ServicoStatusRequest = { ativo };
    return this.http.patch<Servico>(`${this.endpoint}/${id}/status`, request);
  }
}
