import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AgendamentoCliente,
  CriarAgendamentoClienteRequest,
  HorarioClienteDisponivel,
  ProfissionalCliente,
  ServicoCliente,
  UnidadeCliente
} from './agenda-cliente.models';

@Injectable({ providedIn: 'root' })
export class AgendaClienteService {
  private readonly endpoint = '/api/v1/cliente/agenda';

  constructor(private readonly http: HttpClient) {}

  listarServicos(): Observable<ServicoCliente[]> {
    return this.http.get<ServicoCliente[]>(`${this.endpoint}/servicos`);
  }

  listarUnidades(): Observable<UnidadeCliente[]> {
    return this.http.get<UnidadeCliente[]>(`${this.endpoint}/unidades`);
  }

  listarProfissionais(unidadeId: string): Observable<ProfissionalCliente[]> {
    return this.http.get<ProfissionalCliente[]>(`${this.endpoint}/unidades/${encodeURIComponent(unidadeId)}/profissionais`);
  }

  listarHorarios(unidadeId: string, servicoId: string, profissionalId: string, data: string): Observable<HorarioClienteDisponivel[]> {
    const params = new HttpParams()
      .set('unidadeId', unidadeId)
      .set('servicoId', servicoId)
      .set('profissionalId', profissionalId)
      .set('data', data);
    return this.http.get<HorarioClienteDisponivel[]>(`${this.endpoint}/horarios`, { params });
  }

  listarAgendamentos(): Observable<AgendamentoCliente[]> {
    return this.http.get<AgendamentoCliente[]>(`${this.endpoint}/agendamentos`);
  }

  criarAgendamento(request: CriarAgendamentoClienteRequest): Observable<AgendamentoCliente> {
    return this.http.post<AgendamentoCliente>(`${this.endpoint}/agendamentos`, request);
  }

  cancelarAgendamento(id: string): Observable<AgendamentoCliente> {
    return this.http.patch<AgendamentoCliente>(`${this.endpoint}/agendamentos/${encodeURIComponent(id)}/cancelar`, {});
  }
}
