import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { AuthService } from './auth/auth.service';

interface NavItem {
  label: string;
  icon: string;
  badge?: string;
}

interface CalendarEvent {
  time: string;
  client: string;
  service: string;
  professional: string;
  status: 'Confirmado' | 'Aguardando' | 'Concluído';
  tone: 'mint' | 'amber' | 'blue';
}

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, RouterOutlet],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss'
})
export class AppComponent {
  sidebarOpen = false;
  darkMode = false;
  activeNav = 'Agendamento';
  accent = 'coral';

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

  readonly events: CalendarEvent[] = [
    { time: '09:00', client: 'Marina Costa', service: 'Corte + finalização', professional: 'Camila Nunes', status: 'Confirmado', tone: 'mint' },
    { time: '10:30', client: 'Rafaela Luz', service: 'Coloração', professional: 'Joana Reis', status: 'Aguardando', tone: 'amber' },
    { time: '13:00', client: 'Lívia Andrade', service: 'Manicure', professional: 'Bia Santos', status: 'Confirmado', tone: 'blue' },
    { time: '15:30', client: 'Nina Oliveira', service: 'Design de sobrancelhas', professional: 'Camila Nunes', status: 'Concluído', tone: 'mint' }
  ];

  constructor(readonly auth: AuthService, readonly router: Router) {
    this.activeNav = router.url.includes('/clientes') ? 'Clientes' : router.url.includes('/servicos') ? 'Serviços' : 'Agendamento';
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

  logout(): void {
    this.auth.logout();
  }
}
