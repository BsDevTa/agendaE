import { Routes } from '@angular/router';
import { AppComponent } from './app.component';
import { authGuard } from './auth/auth.guard';
import { ClienteDetailComponent } from './clientes/cliente-detail.component';
import { ClientesListComponent } from './clientes/clientes-list.component';
import { LoginComponent } from './login/login.component';
import { ServicoDetailComponent } from './servicos/servico-detail.component';
import { ServicosListComponent } from './servicos/servicos-list.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  {
    path: 'admin',
    component: AppComponent,
    canActivate: [authGuard],
    children: [
      { path: 'clientes/novo', component: ClienteDetailComponent },
      { path: 'clientes/:id', component: ClienteDetailComponent },
      { path: 'clientes', component: ClientesListComponent },
      { path: 'servicos/novo', component: ServicoDetailComponent },
      { path: 'servicos/:id', component: ServicoDetailComponent },
      { path: 'servicos', component: ServicosListComponent }
    ]
  },
  { path: '', pathMatch: 'full', redirectTo: 'admin' },
  { path: '**', redirectTo: 'admin' }
];
