import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

interface ReportCard {
  label: string;
  hint: string;
  icon: string;
  path: string;
}

const REPORT_CARDS: ReportCard[] = [
  {
    label: 'Sales',
    hint: 'Revenue over time by day, week, or month',
    icon: 'ti-chart-line',
    path: '/reports/sales',
  },
  {
    label: 'Sales by payment method',
    hint: 'Breakdown of takings by how customers paid',
    icon: 'ti-credit-card',
    path: '/reports/sales-by-payment-method',
  },
  {
    label: 'Inventory on hand',
    hint: 'Current stock levels and valuation',
    icon: 'ti-stack-2',
    path: '/reports/inventory-on-hand',
  },
  {
    label: 'Low stock',
    hint: 'Products at or below their reorder threshold',
    icon: 'ti-alert-triangle',
    path: '/reports/low-stock',
  },
  {
    label: 'Top selling',
    hint: 'Best performers ranked by quantity or revenue',
    icon: 'ti-trophy',
    path: '/reports/top-selling',
  },
];

@Component({
  selector: 'app-reports-home',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  templateUrl: './reports-home.html',
})
export class ReportsHome {
  protected readonly cards = REPORT_CARDS;
}
