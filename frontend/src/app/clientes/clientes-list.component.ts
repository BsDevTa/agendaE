import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Cliente } from './clientes.models';
import { ClientesService } from './clientes.service';

@Component({
  selector: 'app-clientes-list',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './clientes-list.component.html',
  styleUrl: './clientes.component.scss'
})
export class ClientesListComponent implements OnInit {
  clientes: Cliente[] = [];
  isLoading = true;
  errorMessage = '';
  confirmingClient: Cliente | null = null;
  statusLoadingId: string | null = null;

  constructor(
    private readonly clientesService: ClientesService,
    private readonly router: Router
  ) {}

  ngOnInit(): void {
    this.loadClientes();
  }

  loadClientes(): void {
    this.isLoading = true;
    this.errorMessage = '';
    this.clientesService.listar().subscribe({
      next: clientes => {
        this.clientes = clientes;
        this.isLoading = false;
      },
      error: () => {
        this.isLoading = false;
        this.errorMessage = 'Não foi possível carregar os clientes agora.';
      }
    });
  }

  get activeCount(): number {
    return this.clientes.filter(cliente => cliente.ativo).length;
  }

  get inactiveCount(): number {
    return this.clientes.length - this.activeCount;
  }

  get initials(): (cliente: Cliente) => string {
    return cliente => cliente.nome.split(' ').filter(Boolean).slice(0, 2).map(part => part[0]).join('').toUpperCase();
  }

  openDeactivate(client: Cliente): void {
    this.confirmingClient = client;
  }

  closeConfirmation(): void {
    if (!this.statusLoadingId) {
      this.confirmingClient = null;
    }
  }

  confirmDeactivate(): void {
    if (!this.confirmingClient) {
      return;
    }

    const client = this.confirmingClient;
    this.statusLoadingId = client.id;
    this.clientesService.alterarStatus(client.id, false).subscribe({
      next: updated => {
        this.replaceClient(updated);
        this.confirmingClient = null;
        this.statusLoadingId = null;
      },
      error: () => {
        this.statusLoadingId = null;
        this.errorMessage = 'Não foi possível desativar este cliente.';
      }
    });
  }

  activate(client: Cliente): void {
    this.statusLoadingId = client.id;
    this.clientesService.alterarStatus(client.id, true).subscribe({
      next: updated => {
        this.replaceClient(updated);
        this.statusLoadingId = null;
      },
      error: () => {
        this.statusLoadingId = null;
        this.errorMessage = 'Não foi possível reativar este cliente.';
      }
    });
  }

  view(client: Cliente): void {
    void this.router.navigate(['/admin/clientes', client.id]);
  }

  trackById(_: number, client: Cliente): string {
    return client.id;
  }

  private replaceClient(updated: Cliente): void {
    this.clientes = this.clientes.map(client => client.id === updated.id ? updated : client);
  }
}
