import { Component, computed, inject, signal } from '@angular/core';
import { MessageService } from '@openng/optimus-ui/api';
import { todayInEcuador, toIsoDate } from '../../../../shared/utils/dates';
import { CATEGORY_ICONS, DashboardIndicators, RANKING_CATEGORIES, STAT_CATEGORIES } from '../../models/dashboard.models';
import { DashboardService } from '../../services/dashboard.service';

/** Indicadores del ADMIN: usuarios, roles, cajas, actividad del periodo y turnos por caja/cajero/gestor. */
@Component({
  selector: 'app-dashboard-page',
  standalone: false,
  templateUrl: './dashboard-page.component.html',
  styleUrl: './dashboard-page.component.scss',
})
export class DashboardPageComponent {
  private readonly service = inject(DashboardService);
  private readonly messages = inject(MessageService);

  readonly today = todayInEcuador();
  readonly range = signal<Date[] | null>([this.today, this.today]);
  readonly data = signal<DashboardIndicators | null>(null);
  readonly icons = CATEGORY_ICONS;

  /** Las fechas vienen como "yyyy-MM-dd" (DateOnly): se formatean sin pasar por zonas horarias. */
  readonly period = computed(() => {
    const d = this.data();
    if (!d) return null;
    const fmt = (iso: string) => iso.slice(0, 10).split('-').reverse().join('/');
    return d.from === d.to ? `Día ${fmt(d.from)}` : `Del ${fmt(d.from)} al ${fmt(d.to)}`;
  });

  readonly stats = computed(() => this.data()?.categories.filter((c) => STAT_CATEGORIES.includes(c.category)) ?? []);
  readonly rankings = computed(() => {
    const categories = this.data()?.categories ?? [];
    // Las categorías de ranking pueden no venir si no hubo turnos: se muestran vacías igual.
    return RANKING_CATEGORIES.map(
      (key) => categories.find((c) => c.category === key) ?? { category: key, title: this.rankingTitle(key), items: [] },
    );
  });

  constructor() {
    this.load();
  }

  /** Indicadores que son montos en dólares (sp_dashboard_indicators: "Monto recaudado"). */
  isMoney(indicator: string): boolean {
    return indicator.toLowerCase().startsWith('monto');
  }

  setPreset(days: number): void {
    const to = todayInEcuador();
    const from = new Date(to);
    from.setDate(from.getDate() - (days - 1));
    this.range.set([from, to]);
    this.load();
  }

  load(): void {
    const [from, to] = this.range() ?? [];
    if (!from) {
      this.messages.add({ severity: 'warn', summary: 'Fechas', detail: 'Seleccione el rango de fechas.' });
      return;
    }
    this.service.indicators(toIsoDate(from), toIsoDate(to ?? from)).subscribe((data) => this.data.set(data));
  }

  private rankingTitle(key: string): string {
    const titles: Record<string, string> = {
      CAJA: 'Turnos atendidos por caja',
      CAJERO: 'Turnos atendidos por cajero',
      GESTOR: 'Turnos asignados por gestor',
    };
    return titles[key] ?? key;
  }
}
