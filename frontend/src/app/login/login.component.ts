import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../auth/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss'
})
export class LoginComponent implements OnInit {
  email = '';
  senha = '';
  tenantId = '';
  errorMessage = '';
  isLoading = false;
  showPassword = false;
  isClienteFlow = false;

  constructor(
    private readonly auth: AuthService,
    private readonly router: Router,
    private readonly route: ActivatedRoute
  ) {}

  ngOnInit(): void {
    this.tenantId = this.route.snapshot.queryParamMap.get('tenantId') ?? '';
    this.isClienteFlow = this.route.snapshot.queryParamMap.get('returnUrl') === '/cliente/agenda';
    if (this.route.snapshot.queryParamMap.has('expired')) {
      this.errorMessage = 'Sua sessão expirou. Entre novamente para continuar.';
    }
  }

  submit(): void {
    if (!this.email || !this.senha || !this.tenantId) {
      this.errorMessage = 'Preencha e-mail, senha e identificador do espaço.';
      return;
    }

    this.errorMessage = '';
    this.isLoading = true;
    this.auth.login({ email: this.email.trim(), senha: this.senha, tenantId: this.tenantId.trim() }).subscribe({
      next: () => {
        this.isLoading = false;
        const destination = this.route.snapshot.queryParamMap.get('returnUrl') === '/cliente/agenda'
          ? '/cliente/agenda'
          : '/admin';
        void this.router.navigateByUrl(destination);
      },
      error: error => {
        this.isLoading = false;
        this.errorMessage = error.status === 401
          ? 'E-mail, senha ou espaço não conferem.'
          : 'Não foi possível entrar agora. Tente novamente.';
      }
    });
  }
}
