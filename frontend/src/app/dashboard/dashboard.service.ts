import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { AgendamentoDashboard } from './dashboard.models';

@Injectable({ providedIn: 'root' })
export class DashboardService {
  constructor(private readonly http: HttpClient) {}

  listarAgendamentos(): Observable<AgendamentoDashboard[]> {
    return this.http.get<AgendamentoDashboard[]>('/api/v1/agendamentos');
  }
}
