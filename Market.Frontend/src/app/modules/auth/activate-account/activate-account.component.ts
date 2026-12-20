import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { AuthApiService } from '../../../api-services/auth/auth-api.service';
import { BaseComponent } from '../../../core/components/base-classes/base-component';

@Component({
  selector: 'app-activate-account',
  standalone: false,
  templateUrl: './activate-account.component.html',
  styleUrl: '../reset-password/reset-password.component.scss'
})
export class ActivateAccountComponent extends BaseComponent {
  private readonly authApi = inject(AuthApiService);
  private readonly token = new URLSearchParams(inject(ActivatedRoute).snapshot.fragment ?? '').get('token');

  linkInvalid = !this.token;
  activated = false;
  requestFailed = false;

  activate(): void {
    if (!this.token || this.linkInvalid || this.isLoading || this.activated) {
      return;
    }

    this.requestFailed = false;
    this.startLoading();
    this.authApi.activateAccount(this.token).subscribe({
      next: () => {
        this.stopLoading();
        this.activated = true;
      },
      error: (error: HttpErrorResponse) => {
        this.stopLoading();
        this.linkInvalid = error.status === 400;
        this.requestFailed = !this.linkInvalid;
      }
    });
  }
}
