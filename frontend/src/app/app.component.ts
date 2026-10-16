import { CommonModule } from '@angular/common';
import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, startWith } from 'rxjs';
import { AuthService } from './auth/auth.service';
import { AgendamentoDashboard } from './dashboard/dashboard.models';
import { DashboardService } from './dashboard/dashboard.service';

interface NavItem {
  label: string;
  icon: string;
  badge?: string;
}

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, RouterOutlet],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss'
})
export class AppComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  sidebarOpen = false;
  darkMode = false;
  activeNav = 'Agendamento';
  accent = 'coral';
  agendamentosHoje: AgendamentoDashboard[] = [];
  carregandoAgendamentos = true;
  erroAgendamentos = false;
  fusoHorarioIndisponivel = false;

  readonly primaryNavigation: NavItem[] = [
    { label: 'Agendamento', icon: '◷' },
    { label: 'Clientes', icon: '♧' },
    { label: 'Serviços', icon: '◇' },
    { label: 'Data de Aniversário', icon: '✦' },
    { label: 'Promoções', icon: '◇', badge: 'Novo' },
    { label: 'Funcionários', icon: '♙' },
    { label: 'Financeiro', icon: '◌' },
    { label: 'Relatórios', icon: '▥' }
  ];

  readonly settingsNavigation: NavItem[] = [
    { label: 'Visual da Página', icon: '◒' },
    { label: 'Cores', icon: '◐' },
    { label: 'Logo', icon: '▧' },
    { label: 'Instagram', icon: '◎' },
    { label: 'WhatsApp', icon: '◉' },
    { label: 'Telefones', icon: '⌕' },
    { label: 'Dados da Empresa', icon: '▤' }
  ];

  constructor(
    readonly auth: AuthService,
    readonly router: Router,
    private readonly dashboard: DashboardService
  ) {
    this.activeNav = router.url.includes('/clientes') ? 'Clientes' : router.url.includes('/servicos') ? 'Serviços' : 'Agendamento';
  }

  ngOnInit(): void {
    this.router.events
      .pipe(
        filter(event => event instanceof NavigationEnd),
        startWith(null),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(() => {
        if (this.router.url === '/admin') this.carregarAgendamentos();
        else {
          this.agendamentosHoje = [];
          this.carregandoAgendamentos = false;
          this.erroAgendamentos = false;
          this.fusoHorarioIndisponivel = false;
        }
      });
  }

  private carregarAgendamentos(): void {
    this.carregandoAgendamentos = true;
    this.erroAgendamentos = false;
    this.dashboard.listarAgendamentos()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: agendamentos => {
          this.carregandoAgendamentos = false;
          this.erroAgendamentos = false;
          this.prepararAgendaDoDia(agendamentos);
        },
        error: erro => {
          this.carregandoAgendamentos = false;
          this.erroAgendamentos = true;
          this.agendamentosHoje = [];
          this.fusoHorarioIndisponivel = false;
          if (erro.status === 401) this.auth.handleUnauthorized();
        }
      });
  }

  nomeAbreviado(nome: string | undefined): string {
    if (!nome) return '…';
    return nome.trim().split(/\s+/).slice(0, 2).map(parte => parte[0]).join('').toLocaleUpperCase('pt-BR');
  }

  horaLocal(agendamento: AgendamentoDashboard): string {
    if (!agendamento.unidadeFusoHorario || !this.fusoValido(agendamento.unidadeFusoHorario)) return 'Horário indisponível';
    return new Intl.DateTimeFormat('pt-BR', {
      hour: '2-digit', minute: '2-digit', timeZone: agendamento.unidadeFusoHorario
    }).format(new Date(agendamento.inicio));
  }

  statusTexto(status: number): string {
    return status === 0 ? 'Confirmado' : status === 1 ? 'Cancelado' : status === 2 ? 'Concluído' : 'Indisponível';
  }

  statusClasse(status: number): string {
    return status === 0 ? 'mint' : status === 1 ? 'amber' : 'blue';
  }

  logout(): void {
    this.agendamentosHoje = [];
    this.auth.logout();
  }

  private prepararAgendaDoDia(agendamentos: AgendamentoDashboard[]): void {
    const fusosValidos = agendamentos.every(item => !!item.unidadeFusoHorario && this.fusoValido(item.unidadeFusoHorario));
    if (!fusosValidos) {
      this.agendamentosHoje = [];
      this.fusoHorarioIndisponivel = true;
      return;
    }

    const agora = new Date();
    this.agendamentosHoje = agendamentos
      .filter(item => {
        const dataInicio = this.dataLocal(item.inicio, item.unidadeFusoHorario!);
        return dataInicio !== null && dataInicio === this.dataLocal(agora.toISOString(), item.unidadeFusoHorario!);
      })
      .sort((a, b) => Date.parse(a.inicio) - Date.parse(b.inicio));
    this.fusoHorarioIndisponivel = false;
  }

  private fusoValido(fuso: string): boolean {
    try {
      new Intl.DateTimeFormat('pt-BR', { timeZone: fuso }).format(new Date());
      return true;
    } catch {
      return false;
    }
  }

  private dataLocal(valor: string, fuso: string): string | null {
    const data = new Date(valor);
    if (!Number.isFinite(data.getTime())) return null;
    const partes = new Intl.DateTimeFormat('en', {
      year: 'numeric', month: '2-digit', day: '2-digit', timeZone: fuso
    }).formatToParts(data);
    const campos = Object.fromEntries(partes.map(parte => [parte.type, parte.value]));
    return `${campos['year']}-${campos['month']}-${campos['day']}`;
  }

  setActive(label: string): void {
    this.activeNav = label;
    this.sidebarOpen = false;
    if (label === 'Clientes') {
      void this.router.navigate(['/admin/clientes']);
    } else if (label === 'Serviços') {
      void this.router.navigate(['/admin/servicos']);
    } else if (label === 'Agendamento') {
      void this.router.navigate(['/admin']);
    }
  }

  toggleTheme(): void {
    this.darkMode = !this.darkMode;
  }

  setAccent(accent: string): void {
    this.accent = accent;
  }

}
