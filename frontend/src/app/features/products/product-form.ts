import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormField, form, min, required } from '@angular/forms/signals';
import { Router } from '@angular/router';
import {
  CreateProductRequest,
  PRODUCT_STATUS_VALUES,
  ProductStatus,
} from './products-api';
import { ProductsStore } from './products-store';

interface ProductFormModel {
  sku: string;
  name: string;
  description: string;
  brand: string;
  price: number;
  unitOfMeasure: string;
  barcode: string;
  status: ProductStatus;
  isMarketplaceVisible: boolean;
}

const STATUSES: ProductStatus[] = ['Active', 'Inactive'];

@Component({
  selector: 'app-product-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormField],
  templateUrl: './product-form.html',
})
export class ProductForm {
  private readonly store = inject(ProductsStore);
  private readonly router = inject(Router);

  protected readonly statuses = STATUSES;
  protected readonly saving = signal(false);
  protected readonly saveError = signal<string | null>(null);

  private readonly model = signal<ProductFormModel>({
    sku: '',
    name: '',
    description: '',
    brand: '',
    price: 0,
    unitOfMeasure: 'each',
    barcode: '',
    status: 'Active',
    isMarketplaceVisible: false,
  });

  protected readonly f = form(this.model, (p) => {
    required(p.sku, { message: 'SKU is required' });
    required(p.name, { message: 'Name is required' });
    required(p.unitOfMeasure, { message: 'Unit of measure is required' });
    min(p.price, 0, { message: 'Price cannot be negative' });
  });

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    this.f().markAsTouched();
    if (this.f().invalid()) {
      return;
    }

    const m = this.model();
    const request: CreateProductRequest = {
      sku: m.sku.trim(),
      name: m.name.trim(),
      description: m.description.trim() || null,
      brand: m.brand.trim() || null,
      categoryId: null,
      price: m.price,
      unitOfMeasure: m.unitOfMeasure.trim(),
      barcode: m.barcode.trim() || null,
      status: PRODUCT_STATUS_VALUES[m.status],
      isMarketplaceVisible: m.isMarketplaceVisible,
    };

    this.saving.set(true);
    this.saveError.set(null);
    try {
      const created = await this.store.create(request);
      await this.router.navigate(['/products', created.id]);
    } catch {
      this.saveError.set('Could not save the product. That SKU may already be in use.');
    } finally {
      this.saving.set(false);
    }
  }

  protected cancel(): void {
    void this.router.navigate(['/products']);
  }
}
