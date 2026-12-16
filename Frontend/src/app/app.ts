import { DatePipe } from '@angular/common';
import { Component, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin, Observable } from 'rxjs';
import { Account, CreateContract, CurrentUser, TrackerApi } from './tracker-api';

type AuthMode = 'login' | 'register';
type ContractTab = 'incoming' | 'outgoing' | 'ongoing' | 'completed';

const cloudinaryCloudName = 'dcocnm2lr';

@Component({
  selector: 'app-root',
  imports: [DatePipe, FormsModule],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App implements OnInit {
  readonly authMode = signal<AuthMode>('login');
  readonly user = signal<CurrentUser | null>(null);
  readonly activeTab = signal<ContractTab>('incoming');
  readonly incoming = signal<Account[]>([]);
  readonly outgoing = signal<Account[]>([]);
  readonly ongoing = signal<Account[]>([]);
  readonly completed = signal<Account[]>([]);
  readonly busy = signal(false);
  readonly loading = signal(false);
  readonly showCreate = signal(false);
  readonly error = signal('');
  readonly notice = signal('');
  readonly today = this.toDateInputValue(new Date());
  selectedAvatar: File | null = null;

  credentials = { firstname: '', lastname: '', email: '', password: '' };
  newContract: CreateContract = {
    borrowerid: '',
    objectname: '',
    dateoflending: '',
    returndate: '',
  };

  constructor(private readonly api: TrackerApi) {}

  ngOnInit(): void {
    if (this.api.hasToken()) {
      this.loadUser();
    }
  }

  get visibleAccounts(): Account[] {
    switch (this.activeTab()) {
      case 'incoming':
        return this.incoming();
      case 'outgoing':
        return this.outgoing();
      case 'ongoing':
        return this.ongoing();
      case 'completed':
        return this.completed();
    }
  }

  get minimumReturnDate(): string {
    if (!this.newContract.dateoflending) {
      return this.today;
    }

    const date = new Date(`${this.newContract.dateoflending}T00:00:00`);
    date.setDate(date.getDate() + 1);
    return this.toDateInputValue(date);
  }

  get contractDatesValid(): boolean {
    const { dateoflending, returndate } = this.newContract;
    return Boolean(dateoflending && returndate && dateoflending >= this.today && returndate > dateoflending);
  }

  imageUrl(account: Account): string | null {
    if (!account.avatarPublicId) {
      return null;
    }

    const publicId = account.avatarPublicId
      .split('/')
      .map((segment) => encodeURIComponent(segment))
      .join('/');
    const version = account.avatarVersion
      ? `v${encodeURIComponent(account.avatarVersion)}/`
      : '';

    return `https://res.cloudinary.com/${cloudinaryCloudName}/image/upload/${version}${publicId}`;
  }

  setAuthMode(mode: AuthMode): void {
    this.authMode.set(mode);
    this.error.set('');
    this.notice.set('');
  }

  submitAuth(): void {
    this.error.set('');
    this.notice.set('');
    this.busy.set(true);

    if (this.authMode() === 'register') {
      this.api.register(this.credentials).subscribe({
        next: () => {
          this.busy.set(false);
          this.authMode.set('login');
          this.notice.set('Account created. Sign in to continue.');
        },
        error: (error: unknown) => this.fail(error),
      });
      return;
    }

    this.api.login(this.credentials.email, this.credentials.password).subscribe({
      next: (response) => {
        this.api.saveToken(response.token);
        this.loadUser();
      },
      error: (error: unknown) => this.fail(error),
    });
  }

  signOut(): void {
    this.api.clearToken();
    this.user.set(null);
    this.incoming.set([]);
    this.outgoing.set([]);
    this.ongoing.set([]);
    this.completed.set([]);
    this.credentials = { firstname: '', lastname: '', email: '', password: '' };
    this.notice.set('');
    this.error.set('');
  }

  refresh(): void {
    this.loading.set(true);
    this.error.set('');

    forkJoin({
      incoming: this.api.incoming(),
      outgoing: this.api.outgoing(),
      ongoing: this.api.ongoing(),
      completed: this.api.completed(),
    }).subscribe({
      next: (accounts) => {
        this.incoming.set(accounts.incoming);
        this.outgoing.set(accounts.outgoing);
        this.ongoing.set(accounts.ongoing);
        this.completed.set(accounts.completed);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.error.set(this.errorMessage(error));
      },
    });
  }

  createContract(): void {
    if (!this.newContract.dateoflending || this.newContract.dateoflending < this.today) {
      this.error.set('The lending date must be today or later.');
      return;
    }

    if (
      !this.newContract.returndate ||
      this.newContract.returndate <= this.newContract.dateoflending
    ) {
      this.error.set('The return date must be after the lending date.');
      return;
    }

    if (!this.selectedAvatar) {
      this.error.set('Choose a photo for the item.');
      return;
    }

    const form = new FormData();
    form.append('Borrowerid', this.newContract.borrowerid);
    form.append('Objectname', this.newContract.objectname);
    form.append('Dateoflending', this.newContract.dateoflending);
    form.append('Returndate', this.newContract.returndate);
    form.append('Avatar', this.selectedAvatar);

    this.perform(this.api.createContract(form), 'Request sent to borrower.', () => {
      this.showCreate.set(false);
      this.newContract = {
        borrowerid: '',
        objectname: '',
        dateoflending: '',
        returndate: '',
      };
      this.selectedAvatar = null;
      this.refresh();
    });
  }

  selectAvatar(event: Event): void {
    const input = event.target;
    this.selectedAvatar =
      input instanceof HTMLInputElement ? (input.files?.[0] ?? null) : null;
  }

  accept(account: Account): void {
    this.perform(
      this.api.accept(account.transactionid),
      'Borrow request accepted.',
      () => this.refresh(),
    );
  }

  reject(account: Account): void {
    this.perform(
      this.api.reject(account.transactionid),
      'Borrow request declined.',
      () => this.refresh(),
    );
  }

  delete(account: Account): void {
    this.perform(
      this.api.delete(account.transactionid),
      'Request cancelled.',
      () => this.refresh(),
    );
  }

  requestReturn(account: Account): void {
    this.perform(this.api.returnItem(account.transactionid), 'Return requested.', () => {
      this.ongoing.update((accounts) =>
        accounts.map((item) =>
          item.transactionid === account.transactionid
            ? { ...item, status: 'AwaitingReturnApproval' }
            : item,
        ),
      );
    });
  }

  acceptReturn(account: Account): void {
    this.perform(
      this.api.acceptReturn(account.transactionid),
      'Return accepted. Contract completed.',
      () => this.refresh(),
    );
  }

  rejectReturn(account: Account): void {
    this.perform(
      this.api.rejectReturn(account.transactionid),
      'Return request rejected.',
      () => this.refresh(),
    );
  }

  isBorrower(account: Account): boolean {
    return account.borrowerid === this.user()?.userid;
  }

  isLender(account: Account): boolean {
    return account.lenderid === this.user()?.userid;
  }

  private loadUser(): void {
    this.api.currentUser().subscribe({
      next: (user) => {
        this.user.set(user);
        this.busy.set(false);
        this.refresh();
      },
      error: (error: unknown) => {
        this.api.clearToken();
        this.busy.set(false);
        this.error.set(this.errorMessage(error));
      },
    });
  }

  private perform(
    request: Observable<unknown>,
    successMessage: string,
    afterSuccess?: () => void,
  ): void {
    this.busy.set(true);
    this.error.set('');
    this.notice.set('');
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.notice.set(successMessage);
        afterSuccess?.();
      },
      error: (error: unknown) => this.fail(error),
    });
  }

  private fail(error: unknown): void {
    this.busy.set(false);
    this.error.set(this.errorMessage(error));
  }

  private errorMessage(error: unknown): string {
    return this.api.errorMessage(error);
  }

  private toDateInputValue(date: Date): string {
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${date.getFullYear()}-${month}-${day}`;
  }
}
