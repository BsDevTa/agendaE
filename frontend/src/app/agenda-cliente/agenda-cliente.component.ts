import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import {
  AgendamentoCliente,
  HorarioClienteDisponivel,
  ProfissionalCliente,
  ServicoCliente,
  UnidadeCliente
} from './agenda-cliente.models';
import { AgendaClienteService } from './agenda-cliente.service';

@Component({
  selector: 'app-agenda-cliente',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './agenda-cliente.component.html',
  styleUrl: './agenda-cliente.component.scss'
})
export class AgendaClienteComponent implements OnInit {
  servicos: ServicoCliente[] = [];
  unidades: UnidadeCliente[] = [];
  profissionais: ProfissionalCliente[] = [];
  horarios: HorarioClienteDisponivel[] = [];
  agendamentos: AgendamentoCliente[] = [];

  servicoId = '';
  unidadeId = '';
  profissionalId = '';
  data = this.dataLocalAtual();
  horarioInicio = '';

  carregandoCatalogos = true;
  carregandoProfissionais = false;
  carregandoHorarios = false;
  carregandoAgendamentos = true;
  criandoAgendamento = false;
  cancelandoId: string | null = null;
  erroCatalogo = '';
  erroProfissionais = '';
  erroHorarios = '';
  erroAgendamentos = '';
  erroReserva = '';
  mensagemSucesso = '';

  private requisicaoProfissionais = 0;
  private requisicaoHorarios = 0;

  constructor(readonly auth: AuthService, private readonly agenda: AgendaClienteService) {}

  ngOnInit(): void {
    this.carregarCatalogos();
    this.carregarAgendamentos();
  }

  carregarCatalogos(): void {
    this.carregandoCatalogos = true;
    this.erroCatalogo = '';
    forkJoin({ servicos: this.agenda.listarServicos(), unidades: this.agenda.listarUnidades() }).subscribe({
      next: resultado => {
        this.servicos = resultado.servicos;
        this.unidades = resultado.unidades;
        this.carregandoCatalogos = false;
      },
      error: error => {
        this.carregandoCatalogos = false;
        this.erroCatalogo = this.mensagemErroApi(error, 'Não foi possível carregar serviços e unidades.');
      }
    });
  }

  aoMudarServico(): void {
    this.horarioInicio = '';
    this.erroReserva = '';
    this.mensagemSucesso = '';
    this.carregarHorarios();
  }

  aoMudarUnidade(): void {
    this.profissionalId = '';
    this.profissionais = [];
    this.horarios = [];
    this.horarioInicio = '';
    this.erroProfissionais = '';
    this.erroReserva = '';
    this.mensagemSucesso = '';
    const requisicao = ++this.requisicaoProfissionais;
    if (!this.unidadeId) return;

    this.carregandoProfissionais = true;
    this.agenda.listarProfissionais(this.unidadeId).subscribe({
      next: profissionais => {
        if (requisicao !== this.requisicaoProfissionais) return;
        this.profissionais = profissionais;
        this.carregandoProfissionais = false;
      },
      error: error => {
        if (requisicao !== this.requisicaoProfissionais) return;
        this.carregandoProfissionais = false;
        this.erroProfissionais = this.mensagemErroApi(error, 'Não foi possível carregar os profissionais desta unidade.');
      }
    });
  }

  aoMudarProfissional(): void {
    this.horarioInicio = '';
    this.erroReserva = '';
    this.mensagemSucesso = '';
    this.carregarHorarios();
  }

  aoMudarData(): void {
    this.horarioInicio = '';
    this.erroReserva = '';
    this.mensagemSucesso = '';
    this.carregarHorarios();
  }

  carregarHorarios(mensagem?: string): void {
    const requisicao = ++this.requisicaoHorarios;
    this.horarios = [];
    this.horarioInicio = '';
    this.erroHorarios = mensagem ?? '';
    if (!this.unidadeId || !this.servicoId || !this.profissionalId || !this.data) return;

    this.carregandoHorarios = true;
    this.agenda.listarHorarios(this.unidadeId, this.servicoId, this.profissionalId, this.data).subscribe({
      next: horarios => {
        if (requisicao !== this.requisicaoHorarios) return;
        this.horarios = horarios;
        this.carregandoHorarios = false;
      },
      error: error => {
        if (requisicao !== this.requisicaoHorarios) return;
        this.carregandoHorarios = false;
        this.erroHorarios = this.mensagemErroApi(error, 'Não foi possível consultar os horários disponíveis.');
      }
    });
  }

  reservar(): void {
    if (this.criandoAgendamento || !this.horarioSelecionado) return;
    this.criandoAgendamento = true;
    this.erroReserva = '';
    this.mensagemSucesso = '';
    this.agenda.criarAgendamento({
      unidadeId: this.unidadeId,
      servicoId: this.servicoId,
      profissionalId: this.profissionalId,
      inicio: this.horarioSelecionado.inicio
    }).subscribe({
      next: () => {
        this.criandoAgendamento = false;
        this.mensagemSucesso = 'Agendamento confirmado. Você já pode consultá-lo em meus agendamentos.';
        this.horarioInicio = '';
        this.carregarAgendamentos();
        this.carregarHorarios();
      },
      error: (error: HttpErrorResponse) => {
        this.criandoAgendamento = false;
        if (error.status === 409) {
          this.carregarHorarios('Esse horário acabou de ficar indisponível. Atualizamos as opções; escolha outro horário.');
          return;
        }
        this.erroReserva = this.mensagemErroApi(error, 'Não foi possível confirmar o agendamento. Tente novamente.');
      }
    });
  }

  carregarAgendamentos(): void {
    this.carregandoAgendamentos = true;
    this.erroAgendamentos = '';
    this.agenda.listarAgendamentos().subscribe({
      next: agendamentos => {
        this.agendamentos = agendamentos;
        this.carregandoAgendamentos = false;
      },
      error: error => {
        this.carregandoAgendamentos = false;
        this.erroAgendamentos = this.mensagemErroApi(error, 'Não foi possível carregar seus agendamentos.');
      }
    });
  }

  cancelar(agendamento: AgendamentoCliente): void {
    if (this.cancelandoId || agendamento.status !== 0) return;
    const quando = this.formatarDataHora(agendamento.inicio);
    if (!window.confirm(`Deseja cancelar o agendamento de ${agendamento.servico ?? 'serviço'} em ${quando}?`)) return;

    this.cancelandoId = agendamento.id;
    this.erroAgendamentos = '';
    this.mensagemSucesso = '';
    this.agenda.cancelarAgendamento(agendamento.id).subscribe({
      next: () => {
        this.cancelandoId = null;
        this.mensagemSucesso = 'Agendamento cancelado.';
        this.carregarAgendamentos();
        this.carregarHorarios();
      },
      error: error => {
        this.cancelandoId = null;
        this.erroAgendamentos = this.mensagemErroApi(error, 'Não foi possível cancelar o agendamento. Atualize a lista e tente novamente.');
      }
    });
  }

  get horarioSelecionado(): HorarioClienteDisponivel | undefined {
    return this.horarios.find(horario => horario.inicio === this.horarioInicio);
  }

  get unidadeSelecionada(): UnidadeCliente | undefined {
    return this.unidades.find(unidade => unidade.id === this.unidadeId);
  }

  nomeStatus(status: number): string {
    return status === 0 ? 'Confirmado' : status === 1 ? 'Cancelado' : status === 2 ? 'Concluído' : 'Indisponível';
  }

  formatarDataHora(valor: string): string {
    const timezone = this.unidadeSelecionada?.fusoHorario;
    try {
      return new Intl.DateTimeFormat('pt-BR', {
        weekday: 'short', day: '2-digit', month: 'short', hour: '2-digit', minute: '2-digit',
        ...(timezone ? { timeZone: timezone } : {})
      }).format(new Date(valor));
    } catch {
      return new Intl.DateTimeFormat('pt-BR', {
        weekday: 'short', day: '2-digit', month: 'short', hour: '2-digit', minute: '2-digit'
      }).format(new Date(valor));
    }
  }

  sair(): void {
    this.auth.logout();
  }

  private mensagemErroApi(error: unknown, padrao: string): string {
    if (error instanceof HttpErrorResponse && error.status === 403) {
      return 'Esta conta não tem permissão para acessar o autoatendimento de clientes.';
    }
    return padrao;
  }

  dataLocalAtual(): string {
    const agora = new Date();
    const ano = agora.getFullYear();
    const mes = `${agora.getMonth() + 1}`.padStart(2, '0');
    const dia = `${agora.getDate()}`.padStart(2, '0');
    return `${ano}-${mes}-${dia}`;
  }
}
