import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { SKIP_LOADING } from '../../../core/http/http-context';
import { PagedResult } from '../../../core/models/api.models';
import { LoginResponse } from '../../../core/models/auth.models';
import { CatalogItem } from '../../../shared/models/shared.models';
import { Cash } from '../../cashes/models/cash.models';
import { IspService } from '../../services/models/service.models';
import { Turn } from '../../turns/models/turn.models';
import { Contract, CreateContractRequest, Payment } from '../models/cashier.models';

/** Operaciones del cajero: caja, cola de turnos, contratos y pagos. Todas exigen caja abierta salvo abrirla. */
@Service()
export class CashierService {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiUrl;

  // ---- caja ----
  /** Para el cajero la API devuelve solo las cajas que tiene asignadas. */
  myCashes(): Observable<Cash[]> {
    return this.http.get<Cash[]>(`${this.api}/cashes`);
  }

  /** Abrir/cerrar devuelven un token nuevo (el claim cash_id cambia). */
  openCash(id: number): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.api}/cashes/${id}/open`, null);
  }

  closeCash(id: number): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.api}/cashes/${id}/close`, null);
  }

  // ---- turnos ----
  queue(background = false): Observable<Turn[]> {
    return this.http.get<Turn[]>(`${this.api}/turns/queue`, {
      context: new HttpContext().set(SKIP_LOADING, background),
    });
  }

  callTurn(id: number): Observable<Turn> {
    return this.http.post<Turn>(`${this.api}/turns/${id}/call`, null);
  }

  attendTurn(id: number, clientId: number): Observable<Turn> {
    return this.http.post<Turn>(`${this.api}/turns/${id}/attend`, { clientId });
  }

  cancelTurn(id: number): Observable<Turn> {
    return this.http.post<Turn>(`${this.api}/turns/${id}/cancel`, null);
  }

  // ---- contratos ----
  clientContracts(clientId: number): Observable<Contract[]> {
    const params = new HttpParams().set('clientId', clientId).set('pageSize', 100);
    return this.http.get<PagedResult<Contract>>(`${this.api}/contracts`, { params }).pipe(map((r) => r.items));
  }

  createContract(request: CreateContractRequest): Observable<Contract> {
    return this.http.post<Contract>(`${this.api}/contracts`, request);
  }

  changeService(id: number, serviceId: number): Observable<Contract> {
    return this.http.post<Contract>(`${this.api}/contracts/${id}/change-service`, { serviceId });
  }

  changePaymentMethod(id: number, paymentMethodId: number): Observable<Contract> {
    return this.http.post<Contract>(`${this.api}/contracts/${id}/change-payment-method`, { paymentMethodId });
  }

  cancelContract(id: number): Observable<Contract> {
    return this.http.post<Contract>(`${this.api}/contracts/${id}/cancel`, null);
  }

  payments(id: number): Observable<Payment[]> {
    return this.http.get<Payment[]>(`${this.api}/contracts/${id}/payments`);
  }

  registerPayment(id: number, amount: number | null): Observable<Payment> {
    return this.http.post<Payment>(`${this.api}/contracts/${id}/payments`, { amount });
  }

  // ---- catálogos ----
  services(): Observable<IspService[]> {
    return this.http.get<IspService[]>(`${this.api}/catalogs/services`);
  }

  paymentMethods(): Observable<CatalogItem[]> {
    return this.http.get<CatalogItem[]>(`${this.api}/catalogs/payment-methods`);
  }
}
