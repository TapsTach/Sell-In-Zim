import { CurrencyPipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { CustomerSummary } from '../customers/customers-api';
import { ProductSummary } from '../products/products-api';
import {
  CreateSaleRequest,
  PAYMENT_METHOD_VALUES,
  PaymentMethod,
  SaleDetail,
} from './sales-api';
import { SalesStore } from './sales-store';

/** A working line in the POS cart before the sale is committed. */
interface CartLine {
  productId: number;
  name: string;
  unitPrice: number;
  quantity: number;
  lineDiscount: number;
}

/** A split-payment row in the POS payment panel. */
interface PaymentLine {
  method: PaymentMethod;
  amount: number;
}

const PAYMENT_METHODS: PaymentMethod[] = [
  'Cash',
  'Card',
  'MobileMoney',
  'BankTransfer',
  'Credit',
];

@Component({
  selector: 'app-pos',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, RouterLink],
  templateUrl: './pos.html',
  styles: `
    .pos-grid {
      display: grid;
      grid-template-columns: minmax(0, 1fr) minmax(0, 1.2fr);
      gap: 16px;
      align-items: start;
    }
    @media (max-width: 900px) {
      .pos-grid {
        grid-template-columns: 1fr;
      }
    }
    .result-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 8px;
      padding: 8px 10px;
      border: 0.5px solid var(--color-border-secondary);
      border-radius: 6px;
      margin-bottom: 6px;
      cursor: pointer;
    }
    .result-row:hover {
      border-color: var(--color-border-primary);
    }
    .qty-input,
    .price-input {
      width: 84px;
    }
    .modal-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(0, 0, 0, 0.5);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 16px;
      z-index: 50;
    }
    .modal {
      max-width: 520px;
      width: 100%;
      max-height: 90vh;
      overflow-y: auto;
    }
    .totals-row {
      display: flex;
      justify-content: space-between;
      padding: 4px 0;
    }
    .totals-row.grand {
      font-weight: 600;
      border-top: 0.5px solid var(--color-border-secondary);
      margin-top: 6px;
      padding-top: 8px;
    }
  `,
})
export class Pos {
  protected readonly store = inject(SalesStore);

  protected readonly paymentMethods = PAYMENT_METHODS;

  // --- Product search (reuses the store's productSearch signal) -------------
  protected readonly productResults = this.store.productResults;
  protected readonly productSearching = this.store.productSearching;

  // --- Customer attach (local, decoupled from the customer list page) -------
  protected readonly customerSearch = signal('');
  protected readonly selectedCustomer = signal<CustomerSummary | null>(null);

  private readonly customerResults = httpResource<CustomerSummary[]>(
    () => {
      const term = this.customerSearch().trim();
      return term ? `/api/customers?search=${encodeURIComponent(term)}` : undefined;
    },
    { defaultValue: [] },
  );

  protected readonly customerMatches = computed(() => this.customerResults.value());

  // --- Cart ------------------------------------------------------------------
  protected readonly cart = signal<CartLine[]>([]);
  protected readonly discount = signal(0);
  protected readonly tax = signal(0);

  protected readonly subtotal = computed(() =>
    this.cart().reduce((sum, l) => sum + l.unitPrice * l.quantity - l.lineDiscount, 0),
  );

  protected readonly total = computed(() =>
    Math.max(0, this.subtotal() - this.discount() + this.tax()),
  );

  // --- Payments --------------------------------------------------------------
  protected readonly payments = signal<PaymentLine[]>([]);

  protected readonly paid = computed(() =>
    this.payments().reduce((sum, p) => sum + (Number(p.amount) || 0), 0),
  );

  protected readonly balance = computed(() => this.total() - this.paid());

  protected readonly canComplete = computed(
    () => this.cart().length > 0 && Math.abs(this.balance()) <= 0.01,
  );

  // --- Submission state ------------------------------------------------------
  protected readonly saving = signal(false);
  protected readonly serverError = signal<string | null>(null);
  protected readonly receipt = signal<SaleDetail | null>(null);

  // --- Product search handlers ----------------------------------------------

  protected onProductSearch(event: Event): void {
    this.store.productSearch.set((event.target as HTMLInputElement).value);
  }

  protected addProduct(product: ProductSummary): void {
    this.cart.update((lines) => {
      const existing = lines.find((l) => l.productId === product.id);
      if (existing) {
        return lines.map((l) =>
          l.productId === product.id ? { ...l, quantity: l.quantity + 1 } : l,
        );
      }
      return [
        ...lines,
        {
          productId: product.id,
          name: product.name,
          unitPrice: product.price,
          quantity: 1,
          lineDiscount: 0,
        },
      ];
    });
  }

  protected removeLine(productId: number): void {
    this.cart.update((lines) => lines.filter((l) => l.productId !== productId));
  }

  protected updateQuantity(productId: number, event: Event): void {
    const value = Number((event.target as HTMLInputElement).value);
    this.cart.update((lines) =>
      lines.map((l) =>
        l.productId === productId ? { ...l, quantity: Number.isFinite(value) ? value : l.quantity } : l,
      ),
    );
  }

  protected updateUnitPrice(productId: number, event: Event): void {
    const value = Number((event.target as HTMLInputElement).value);
    this.cart.update((lines) =>
      lines.map((l) =>
        l.productId === productId ? { ...l, unitPrice: Number.isFinite(value) ? value : l.unitPrice } : l,
      ),
    );
  }

  protected updateLineDiscount(productId: number, event: Event): void {
    const value = Number((event.target as HTMLInputElement).value);
    this.cart.update((lines) =>
      lines.map((l) =>
        l.productId === productId
          ? { ...l, lineDiscount: Number.isFinite(value) ? value : l.lineDiscount }
          : l,
      ),
    );
  }

  // --- Sale-level number inputs ---------------------------------------------

  protected onDiscountInput(event: Event): void {
    this.discount.set(Number((event.target as HTMLInputElement).value) || 0);
  }

  protected onTaxInput(event: Event): void {
    this.tax.set(Number((event.target as HTMLInputElement).value) || 0);
  }

  // --- Customer handlers -----------------------------------------------------

  protected onCustomerSearch(event: Event): void {
    this.customerSearch.set((event.target as HTMLInputElement).value);
  }

  protected selectCustomer(customer: CustomerSummary): void {
    this.selectedCustomer.set(customer);
    this.customerSearch.set('');
  }

  protected clearCustomer(): void {
    this.selectedCustomer.set(null);
  }

  // --- Payment handlers ------------------------------------------------------

  protected addPayment(): void {
    const remaining = Math.max(0, this.balance());
    this.payments.update((rows) => [...rows, { method: 'Cash', amount: remaining }]);
  }

  protected removePayment(index: number): void {
    this.payments.update((rows) => rows.filter((_, i) => i !== index));
  }

  protected updatePaymentMethod(index: number, event: Event): void {
    const method = (event.target as HTMLSelectElement).value as PaymentMethod;
    this.payments.update((rows) =>
      rows.map((r, i) => (i === index ? { ...r, method } : r)),
    );
  }

  protected updatePaymentAmount(index: number, event: Event): void {
    const amount = Number((event.target as HTMLInputElement).value) || 0;
    this.payments.update((rows) =>
      rows.map((r, i) => (i === index ? { ...r, amount } : r)),
    );
  }

  // --- Complete sale ---------------------------------------------------------

  protected async completeSale(): Promise<void> {
    if (!this.canComplete() || this.saving()) {
      return;
    }

    const request: CreateSaleRequest = {
      customerId: this.selectedCustomer()?.id ?? null,
      lines: this.cart().map((l) => ({
        productId: l.productId,
        quantity: l.quantity,
        unitPrice: l.unitPrice,
        lineDiscount: l.lineDiscount,
      })),
      discount: this.discount(),
      tax: this.tax(),
      payments: this.payments().map((p) => ({
        method: PAYMENT_METHOD_VALUES[p.method],
        amount: p.amount,
      })),
    };

    this.saving.set(true);
    this.serverError.set(null);
    try {
      const receipt = await this.store.createSale(request);
      this.receipt.set(receipt);
    } catch (err) {
      this.serverError.set(this.errorMessage(err, 'Could not complete the sale.'));
    } finally {
      this.saving.set(false);
    }
  }

  protected newSale(): void {
    this.cart.set([]);
    this.payments.set([]);
    this.discount.set(0);
    this.tax.set(0);
    this.selectedCustomer.set(null);
    this.customerSearch.set('');
    this.store.productSearch.set('');
    this.serverError.set(null);
    this.receipt.set(null);
  }

  private errorMessage(err: unknown, fallback: string): string {
    if (err instanceof HttpErrorResponse && typeof err.error === 'string' && err.error.trim()) {
      return err.error;
    }
    return fallback;
  }
}
