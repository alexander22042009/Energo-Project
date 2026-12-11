import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';

import { ROLE_LABELS, Role, Roles } from '../../core/auth/roles';
import { describeSaveErrors } from '../../core/http-errors';
import { AccountRequest, AccountRequestsService } from '../../core/users/account-requests.service';

/** Roles an administrator can give when approving a request. */
const GRANTABLE_ROLES: Role[] = [Roles.Operator, Roles.Analyst, Roles.Director];

/** Section 06: registration requests that wait for the administrator. */
@Component({
  selector: 'app-users',
  imports: [DatePipe],
  templateUrl: './users.html',
  host: { class: 'data-page' },
})
export class Users implements OnInit {
  private readonly service = inject(AccountRequestsService);

  protected readonly roles = GRANTABLE_ROLES;
  protected readonly roleLabels = ROLE_LABELS;
  protected readonly requests = signal<AccountRequest[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly busyId = signal<string | null>(null);

  /** The role chosen for each request; starts as the role the person asked for. */
  private readonly chosenRoles = new Map<string, Role>();

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.service.getPending().subscribe({
      next: (requests) => {
        this.requests.set(requests);
        this.loading.set(false);
      },
      error: () => {
        this.loadError.set('Заявките не можаха да се заредят. Проверете връзката със сървъра.');
        this.loading.set(false);
      },
    });
  }

  protected roleFor(request: AccountRequest): Role {
    return this.chosenRoles.get(request.id) ?? request.requestedRole ?? Roles.Operator;
  }

  protected chooseRole(request: AccountRequest, event: Event): void {
    this.chosenRoles.set(request.id, (event.target as HTMLSelectElement).value as Role);
  }

  protected approve(request: AccountRequest): void {
    const role = this.roleFor(request);
    this.review(request, this.service.approve(request.id, role),
      `${request.fullName} вече може да влиза като ${ROLE_LABELS[role]}.`);
  }

  protected reject(request: AccountRequest): void {
    if (!confirm(`Да се отхвърли ли заявката на ${request.fullName}?`)) {
      return;
    }
    this.review(request, this.service.reject(request.id), `Заявката на ${request.fullName} е отхвърлена.`);
  }

  private review(request: AccountRequest, call: ReturnType<AccountRequestsService['reject']>, message: string): void {
    this.busyId.set(request.id);
    this.notice.set(null);
    call.subscribe({
      next: () => {
        this.busyId.set(null);
        this.requests.update((list) => list.filter((r) => r.id !== request.id));
        this.chosenRoles.delete(request.id);
        this.notice.set(message);
      },
      error: (err: unknown) => {
        this.busyId.set(null);
        this.notice.set(describeSaveErrors(err)[0]);
      },
    });
  }
}
