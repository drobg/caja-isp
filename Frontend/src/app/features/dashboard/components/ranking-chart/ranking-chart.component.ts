import { Component, computed, input, signal } from '@angular/core';
import { ChartData, ChartOptions } from 'chart.js';
import { IndicatorCategory } from '../../models/dashboard.models';

const RANKING_LABELS: Record<string, string> = { CAJA: 'Caja', CAJERO: 'Cajero', GESTOR: 'Gestor' };

/** Color de la serie única: un solo tono (magnitud), tomado del tema para respetar la plantilla. */
function cssVar(name: string, fallback: string): string {
  if (typeof document === 'undefined') return fallback;
  return getComputedStyle(document.documentElement).getPropertyValue(name).trim() || fallback;
}

/**
 * Barras horizontales de una sola serie (turnos por caja / cajero / gestor), ordenadas de mayor a menor.
 * Una sola serie: sin leyenda (el título la nombra). Incluye vista de tabla como alternativa accesible.
 */
@Component({
  selector: 'app-ranking-chart',
  standalone: false,
  template: `
    <p-card>
      <ng-template #title>
        <div class="card-title card-title--split">
          <span>{{ category().title }}</span>
          <p-button [icon]="showTable() ? 'pi pi-chart-bar' : 'pi pi-table'" [text]="true" size="small" severity="secondary"
            [ariaLabel]="showTable() ? 'Ver gráfico' : 'Ver tabla'" [pTooltip]="showTable() ? 'Ver gráfico' : 'Ver tabla'"
            (onClick)="showTable.set(!showTable())" />
        </div>
      </ng-template>
      @if (sorted().length === 0) {
        <p class="hint">Sin turnos en el periodo.</p>
      } @else if (showTable()) {
        <p-table [value]="sorted()" size="small">
          <ng-template #header><tr><th>{{ label() }}</th><th class="num">Turnos</th></tr></ng-template>
          <ng-template #body let-row><tr><td>{{ row.indicator }}</td><td class="num">{{ row.value }}</td></tr></ng-template>
        </p-table>
      } @else {
        <p-chart type="bar" [data]="data()" [options]="options" [height]="height()" [ariaLabel]="category().title" />
      }
    </p-card>
  `,
  styles: `
    .card-title--split { display: flex; justify-content: space-between; align-items: center; gap: .5rem; }
    .num { text-align: right; font-variant-numeric: tabular-nums; }
  `,
})
export class RankingChartComponent {
  readonly category = input.required<IndicatorCategory>();
  readonly showTable = signal(false);

  readonly label = computed(() => RANKING_LABELS[this.category().category] ?? 'Nombre');
  readonly sorted = computed(() => [...this.category().items].sort((a, b) => b.value - a.value));
  readonly height = computed(() => `${Math.max(140, this.sorted().length * 40 + 40)}px`);

  private readonly barColor = cssVar('--p-primary-500', '#10b981');
  private readonly textColor = cssVar('--p-text-muted-color', '#64748b');
  private readonly gridColor = cssVar('--p-content-border-color', '#e2e8f0');

  readonly data = computed<ChartData<'bar'>>(() => ({
    labels: this.sorted().map((i) => i.indicator),
    datasets: [
      {
        label: 'Turnos',
        data: this.sorted().map((i) => i.value),
        backgroundColor: this.barColor,
        hoverBackgroundColor: cssVar('--p-primary-600', '#059669'),
        borderRadius: 4,
        borderSkipped: 'start',
        maxBarThickness: 22,
      },
    ],
  }));

  readonly options: ChartOptions<'bar'> = {
    indexAxis: 'y',
    maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
      tooltip: { callbacks: { label: (ctx) => ` ${ctx.parsed.x} turnos` } },
    },
    scales: {
      x: {
        beginAtZero: true,
        ticks: { precision: 0, color: this.textColor },
        grid: { color: this.gridColor },
        border: { display: false },
      },
      y: { ticks: { color: this.textColor }, grid: { display: false }, border: { display: false } },
    },
  };
}
