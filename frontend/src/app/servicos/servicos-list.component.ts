import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Servico } from './servicos.models';
import { ServicosService } from './servicos.service';

@Component({
  selector: 'app-servicos-list',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './servicos-list.component.html',
  styleUrl: './servicos.component.scss'
})
export class ServicosListComponent implements OnInit {
  servicos: Servico[] = [];
  isLoading = true;
  errorMessage = '';
  confirmingService: Servico | null = null;
  statusLoadingId: string | null = null;

  constructor(
    private readonly servicosService: ServicosService,
    private readonly router: Router
  ) {}

  ngOnInit(): void {
    this.loadServicos();
  }

  loadServicos(): void {
    this.isLoading = true;
    this.errorMessage = '';
    this.servicosService.listar().subscribe({
      next: servicos => {
        this.servicos = servicos;
        this.isLoading = false;
      },
      error: () => {
        this.isLoading = false;
        this.errorMessage = 'Não foi possível carregar os serviços agora.';
      }
    });
  }

  get activeCount(): number {
    return this.servicos.filter(servico => servico.ativo).length;
  }

  get inactiveCount(): number {
    return this.servicos.length - this.activeCount;
  }

  get totalValue(): number {
    return this.servicos.filter(servico => servico.ativo).reduce((total, servico) => total + servico.preco, 0);
  }

  openDeactivate(servico: Servico): void {
    this.confirmingService = servico;
  }

  closeConfirmation(): void {
    if (!this.statusLoadingId) {
      this.confirmingService = null;
    }
  }

  confirmDeactivate(): void {
    if (!this.confirmingService) {
      return;
    }

    const servico = this.confirmingService;
    this.changeStatus(servico, false, () => this.confirmingService = null);
  }

  activate(servico: Servico): void {
    this.changeStatus(servico, true);
  }

  view(servico: Servico): void {
    void this.router.navigate(['/admin/servicos', servico.id]);
  }

  trackById(_: number, servico: Servico): string {
    return servico.id;
  }

  formatDuration(minutes: number): string {
    if (minutes < 60) {
      return `${minutes} min`;
    }
    const hours = Math.floor(minutes / 60);
    const remainder = minutes % 60;
    return remainder ? `${hours}h ${remainder}min` : `${hours}h`;
  }

  private changeStatus(servico: Servico, ativo: boolean, completed?: () => void): void {
    this.statusLoadingId = servico.id;
    this.servicosService.alterarStatus(servico.id, ativo).subscribe({
      next: updated => {
        this.servicos = this.servicos.map(item => item.id === updated.id ? updated : item);
        this.statusLoadingId = null;
        completed?.();
      },
      error: () => {
        this.statusLoadingId = null;
        this.errorMessage = ativo ? 'Não foi possível reativar este serviço.' : 'Não foi possível desativar este serviço.';
      }
    });
  }
}
