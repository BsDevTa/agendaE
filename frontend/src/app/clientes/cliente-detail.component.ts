import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Cliente, ClienteRequest } from './clientes.models';
import { ClientesService } from './clientes.service';

@Component({
  selector: 'app-cliente-detail',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './cliente-detail.component.html',
  styleUrl: './clientes.component.scss'
})
export class ClienteDetailComponent implements OnInit {
  cliente: Cliente | null = null;
  isLoading = true;
  isSaving = false;
  isEditing = false;
  errorMessage = '';
  successMessage = '';
  confirmingDeactivation = false;
  isCreatingInvite = false;
  inviteLink = '';

  readonly form: FormGroup;

  constructor(
    private readonly formBuilder: FormBuilder,
    private readonly clientesService: ClientesService,
    private readonly route: ActivatedRoute,
    private readonly router: Router
  ) {
    this.form = this.formBuilder.nonNullable.group({
      nome: ['', [Validators.required]],
      email: ['', [Validators.email]],
      telefone: [''],
      documento: ['']
    });
  }

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    this.isEditing = id === 'novo';
    if (!id || id === 'novo') {
      this.isLoading = false;
      return;
    }

    this.clientesService.obterPorId(id).subscribe({
      next: cliente => {
        this.cliente = cliente;
        this.form.patchValue({
          nome: cliente.nome,
          email: cliente.email ?? '',
          telefone: cliente.telefone ?? '',
          documento: cliente.documento ?? ''
        });
        this.isLoading = false;
      },
      error: error => {
        this.isLoading = false;
        this.errorMessage = error.status === 404 ? 'Cliente não encontrado.' : 'Não foi possível carregar este cliente.';
      }
    });
  }

  get isNew(): boolean {
    return this.route.snapshot.paramMap.get('id') === 'novo';
  }

  get pageTitle(): string {
    return this.isNew ? 'Novo cliente' : this.isEditing ? 'Editar cliente' : this.cliente?.nome ?? 'Cliente';
  }

  startEditing(): void {
    this.isEditing = true;
    this.successMessage = '';
  }

  cancelEditing(): void {
    if (this.isNew) {
      void this.router.navigate(['/admin/clientes']);
      return;
    }

    this.isEditing = false;
    this.successMessage = '';
    if (this.cliente) {
      this.form.patchValue({
        nome: this.cliente.nome,
        email: this.cliente.email ?? '',
        telefone: this.cliente.telefone ?? '',
        documento: this.cliente.documento ?? ''
      });
    }
  }

  save(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }

    this.isSaving = true;
    this.errorMessage = '';
    const request: ClienteRequest = {
      nome: this.form.controls['nome'].value.trim(),
      email: this.form.controls['email'].value.trim() || null,
      telefone: this.form.controls['telefone'].value.trim() || null,
      documento: this.form.controls['documento'].value.trim() || null
    };
    const operation = this.isNew || !this.cliente
      ? this.clientesService.criar(request)
      : this.clientesService.atualizar(this.cliente.id, request);

    operation.subscribe({
      next: cliente => {
        this.cliente = cliente;
        this.isSaving = false;
        this.isEditing = false;
        this.successMessage = this.isNew ? 'Cliente criado com sucesso.' : 'Dados atualizados com sucesso.';
        if (this.isNew) {
          void this.router.navigate(['/admin/clientes', cliente.id]);
        }
      },
      error: error => {
        this.isSaving = false;
        this.errorMessage = error.status === 404 ? 'Cliente não encontrado.' : 'Não foi possível salvar os dados.';
      }
    });
  }

  deactivate(): void {
    if (!this.cliente) {
      return;
    }

    this.isSaving = true;
    this.clientesService.alterarStatus(this.cliente.id, false).subscribe({
      next: cliente => {
        this.cliente = cliente;
        this.isSaving = false;
        this.confirmingDeactivation = false;
        this.successMessage = 'Cliente desativado. O histórico foi preservado.';
      },
      error: () => {
        this.isSaving = false;
        this.errorMessage = 'Não foi possível desativar este cliente.';
      }
    });
  }

  createInvite(): void {
    if (!this.cliente) return;
    this.isCreatingInvite = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.inviteLink = '';
    this.clientesService.criarConvite(this.cliente.id).subscribe({
      next: convite => {
        this.isCreatingInvite = false;
        this.inviteLink = `${window.location.origin}/convites/aceitar?tenantId=${encodeURIComponent(this.cliente!.tenantId)}#${encodeURIComponent(convite.token)}`;
        this.successMessage = 'Convite criado. Envie o link ao cliente; ele expira em 7 dias.';
      },
      error: () => {
        this.isCreatingInvite = false;
        this.errorMessage = 'Não foi possível criar o convite. Verifique se o cliente tem e-mail e ainda não possui uma conta vinculada.';
      }
    });
  }
}
