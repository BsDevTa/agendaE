import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Servico, ServicoRequest } from './servicos.models';
import { ServicosService } from './servicos.service';

@Component({
  selector: 'app-servico-detail',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './servico-detail.component.html',
  styleUrl: './servicos.component.scss'
})
export class ServicoDetailComponent implements OnInit {
  servico: Servico | null = null;
  isLoading = true;
  isSaving = false;
  isEditing = false;
  errorMessage = '';
  successMessage = '';
  confirmingStatus = false;

  readonly form: FormGroup;

  constructor(
    private readonly formBuilder: FormBuilder,
    private readonly servicosService: ServicosService,
    private readonly route: ActivatedRoute,
    private readonly router: Router
  ) {
    this.form = this.formBuilder.nonNullable.group({
      nome: ['', [Validators.required]],
      descricao: [''],
      duracaoMinutos: [30, [Validators.required, Validators.min(1)]],
      preco: [0, [Validators.required, Validators.min(0)]]
    });
  }

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    this.isEditing = id === 'novo';
    if (!id || id === 'novo') {
      this.isLoading = false;
      return;
    }

    this.servicosService.obterPorId(id).subscribe({
      next: servico => {
        this.servico = servico;
        this.form.patchValue({
          nome: servico.nome,
          descricao: servico.descricao ?? '',
          duracaoMinutos: servico.duracaoMinutos,
          preco: servico.preco
        });
        this.isLoading = false;
      },
      error: error => {
        this.isLoading = false;
        this.errorMessage = error.status === 404 ? 'Serviço não encontrado.' : 'Não foi possível carregar este serviço.';
      }
    });
  }

  get isNew(): boolean {
    return this.route.snapshot.paramMap.get('id') === 'novo';
  }

  get pageTitle(): string {
    return this.isNew ? 'Novo serviço' : this.isEditing ? 'Editar serviço' : this.servico?.nome ?? 'Serviço';
  }

  formatDuration(minutes: number): string {
    if (minutes < 60) {
      return `${minutes} min`;
    }
    const hours = Math.floor(minutes / 60);
    const remainder = minutes % 60;
    return remainder ? `${hours}h ${remainder}min` : `${hours}h`;
  }

  startEditing(): void {
    this.isEditing = true;
    this.successMessage = '';
  }

  cancelEditing(): void {
    if (this.isNew) {
      void this.router.navigate(['/admin/servicos']);
      return;
    }

    this.isEditing = false;
    this.successMessage = '';
    if (this.servico) {
      this.form.patchValue({
        nome: this.servico.nome,
        descricao: this.servico.descricao ?? '',
        duracaoMinutos: this.servico.duracaoMinutos,
        preco: this.servico.preco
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
    const request: ServicoRequest = {
      nome: this.form.controls['nome'].value.trim(),
      descricao: this.form.controls['descricao'].value.trim() || null,
      duracaoMinutos: Number(this.form.controls['duracaoMinutos'].value),
      preco: Number(this.form.controls['preco'].value)
    };
    const operation = this.isNew || !this.servico
      ? this.servicosService.criar(request)
      : this.servicosService.atualizar(this.servico.id, request);

    operation.subscribe({
      next: servico => {
        this.servico = servico;
        this.isSaving = false;
        this.isEditing = false;
        this.successMessage = this.isNew ? 'Serviço criado com sucesso.' : 'Dados atualizados com sucesso.';
        if (this.isNew) {
          void this.router.navigate(['/admin/servicos', servico.id]);
        }
      },
      error: error => {
        this.isSaving = false;
        this.errorMessage = error.status === 404 ? 'Serviço não encontrado.' : 'Não foi possível salvar os dados.';
      }
    });
  }

  changeStatus(): void {
    if (!this.servico) {
      return;
    }

    const ativo = !this.servico.ativo;
    this.isSaving = true;
    this.servicosService.alterarStatus(this.servico.id, ativo).subscribe({
      next: servico => {
        this.servico = servico;
        this.isSaving = false;
        this.confirmingStatus = false;
        this.successMessage = ativo ? 'Serviço ativado com sucesso.' : 'Serviço desativado. Agendamentos existentes foram preservados.';
      },
      error: () => {
        this.isSaving = false;
        this.errorMessage = ativo ? 'Não foi possível ativar este serviço.' : 'Não foi possível desativar este serviço.';
      }
    });
  }
}
