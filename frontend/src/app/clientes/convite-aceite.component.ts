import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';

@Component({
  selector: 'app-convite-aceite',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  template: `
    <main class="client-detail-page">
      <section class="detail-card">
        <a class="back-link" routerLink="/login">Ir para entrar</a>
        <p class="eyebrow">Convite de cliente</p>
        <h1>Acesse sua conta de cliente</h1>
        <p *ngIf="!concluido">Se você ainda não tem conta, escolha uma senha. Se já tem conta, entre primeiro e reabra este link.</p>
        <form *ngIf="!concluido" [formGroup]="form" (ngSubmit)="aceitar()">
          <label for="senha">Senha para nova conta <small>(mínimo de 12 caracteres; deixe em branco se já tem conta)</small></label>
          <input id="senha" type="password" formControlName="senha" autocomplete="new-password">
          <small class="field-error" *ngIf="form.controls['senha'].touched && form.controls['senha'].invalid">A senha deve ter pelo menos 12 caracteres.</small>
          <div class="form-actions"><button type="submit" class="client-primary-button" [disabled]="enviando">{{ enviando ? 'Confirmando…' : 'Aceitar convite' }}</button></div>
        </form>
        <div class="success-message" *ngIf="concluido" role="status">Convite aceito. Agora você pode entrar na sua conta.</div>
        <div class="error-state" *ngIf="erro" role="alert">{{ erro }}</div>
      </section>
    </main>
  `,
  styleUrl: './clientes.component.scss'
})
export class ConviteAceiteComponent implements OnInit {
  readonly form: FormGroup;
  token = '';
  tenantId = '';
  enviando = false;
  concluido = false;
  erro = '';

  constructor(
    private readonly formBuilder: FormBuilder,
    private readonly http: HttpClient,
    private readonly route: ActivatedRoute,
    private readonly router: Router
  ) {
    this.form = this.formBuilder.nonNullable.group({ senha: ['', [Validators.minLength(12), Validators.maxLength(128)]] });
  }

  ngOnInit(): void {
    this.token = this.route.snapshot.fragment ?? '';
    this.tenantId = this.route.snapshot.queryParamMap.get('tenantId') ?? '';
    if (!this.token) this.erro = 'O link do convite está incompleto.';
  }

  aceitar(): void {
    this.form.markAllAsTouched();
    if (!this.token || this.form.invalid) return;

    this.enviando = true;
    this.erro = '';
    const senha = this.form.controls['senha'].value;
    this.http.post<void>('/api/v1/convites-clientes/aceitar', { token: this.token, senha: senha || null }).subscribe({
      next: () => {
        this.enviando = false;
        this.concluido = true;
        window.setTimeout(() => void this.router.navigate(['/login'], { queryParams: { tenantId: this.tenantId } }), 1200);
      },
      error: () => {
        this.enviando = false;
        this.erro = 'Não foi possível aceitar o convite. Confirme se ele ainda está válido e, se você já tem uma conta, entre nela antes de abrir o convite.';
      }
    });
  }
}
