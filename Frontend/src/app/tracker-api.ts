import { HttpClient, HttpErrorResponse, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../environments/environment';

export interface AuthResponse {
  token: string;
}

export interface CurrentUser {
  userid: string;
  firstname: string;
}

export interface Account {
  transactionid: string;
  lenderid: string;
  borrowerid: string;
  avatarPublicId: string;
  avatarVersion: string | null;
  objectname: string;
  lendername: string;
  borrowername: string;
  dateoflending: string | null;
  returndate: string;
  status: string;
}

export interface RegisterRequest {
  firstname: string;
  lastname: string;
  email: string;
  password: string;
}

export interface CreateContract {
  borrowerid: string;
  objectname: string;
  dateoflending: string;
  returndate: string;
}

@Injectable({ providedIn: 'root' })
export class TrackerApi {
  private readonly tokenKey = 'thing-tracker-token';

  constructor(private readonly http: HttpClient) {}

  hasToken(): boolean {
    return Boolean(localStorage.getItem(this.tokenKey));
  }

  saveToken(token: string): void {
    localStorage.setItem(this.tokenKey, token);
  }

  clearToken(): void {
    localStorage.removeItem(this.tokenKey);
  }

  register(user: RegisterRequest): Observable<string> {
    return this.http.post(`${environment.authenticationServiceUrl}/register`, user, {
      responseType: 'text',
    });
  }

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${environment.authenticationServiceUrl}/login`, {
      email,
      password,
    });
  }

  currentUser(): Observable<CurrentUser> {
    return this.http.get<CurrentUser>(`${environment.authenticationServiceUrl}/test`, {
      headers: this.authHeaders(),
    });
  }

  incoming(): Observable<Account[]> {
    return this.http.get<Account[]>(
      `${environment.mainServiceUrl}/api/Account/incomingPendingContracts`,
      { headers: this.authHeaders() },
    );
  }

  outgoing(): Observable<Account[]> {
    return this.http.get<Account[]>(
      `${environment.mainServiceUrl}/api/Account/OutgoingPendingContracts`,
      { headers: this.authHeaders() },
    );
  }

  ongoing(): Observable<Account[]> {
    return this.http.get<Account[]>(`${environment.mainServiceUrl}/api/Account/OngoingContracts`, {
      headers: this.authHeaders(),
    });
  }

  completed(): Observable<Account[]> {
    return this.http.get<Account[]>(
      `${environment.mainServiceUrl}/api/Account/CompletedContracts`,
      { headers: this.authHeaders() },
    );
  }

  createContract(form: FormData): Observable<string> {
    return this.http.post(`${environment.mainServiceUrl}/api/Account/createContract`, form, {
      headers: this.authHeaders(),
      responseType: 'text',
    });
  }

  accept(transactionId: string): Observable<string> {
    return this.http.post(
      `${environment.mainServiceUrl}/api/Account/${encodeURIComponent(transactionId)}/accept`,
      {},
      { headers: this.authHeaders(), responseType: 'text' },
    );
  }

  reject(transactionId: string): Observable<string> {
    return this.http.post(
      `${environment.mainServiceUrl}/api/Account/${encodeURIComponent(transactionId)}/reject`,
      {},
      { headers: this.authHeaders(), responseType: 'text' },
    );
  }

  delete(transactionId: string): Observable<string> {
    const params = new HttpParams().set('transactionId', transactionId);
    return this.http.delete(`${environment.mainServiceUrl}/api/Account`, {
      headers: this.authHeaders(),
      params,
      responseType: 'text',
    });
  }

  returnItem(transactionId: string): Observable<string> {
    return this.http.get(
      `${environment.mainServiceUrl}/api/Account/${encodeURIComponent(transactionId)}/ReturnItem`,
      { headers: this.authHeaders(), responseType: 'text' },
    );
  }

  acceptReturn(transactionId: string): Observable<string> {
    return this.http.post(
      `${environment.mainServiceUrl}/api/Account/${encodeURIComponent(transactionId)}/acceptReturnRequest`,
      {},
      { headers: this.authHeaders(), responseType: 'text' },
    );
  }

  rejectReturn(transactionId: string): Observable<string> {
    return this.http.post(
      `${environment.mainServiceUrl}/api/Account/${encodeURIComponent(transactionId)}/rejectReturnRequest`,
      {},
      { headers: this.authHeaders(), responseType: 'text' },
    );
  }

  errorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string' && error.error.trim()) {
        return error.error;
      }

      const message = error.error?.message ?? error.error?.title;
      if (typeof message === 'string' && message.trim()) {
        return message;
      }

      return `Request failed (${error.status}): ${error.message}`;
    }

    return error instanceof Error ? error.message : 'An unexpected error occurred.';
  }

  private authHeaders(): HttpHeaders {
    const token = localStorage.getItem(this.tokenKey);
    return token
      ? new HttpHeaders({ Authorization: `Bearer ${token}` })
      : new HttpHeaders();
  }
}
