import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, Validators } from '@angular/forms';
import { filter, finalize, switchMap } from 'rxjs';
import {
  ClubApplication,
  ClubApplicationApiService
} from '../../../api-services/club-applications/club-application-api.service';
import { applyServerErrors } from '../../../core/forms/server-errors';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { DialogButton } from '../../shared/models/dialog-config.model';
import { DialogHelperService } from '../../shared/services/dialog-helper.service';

@Component({
  selector: 'app-club-application',
  standalone: false,
  templateUrl: './club-application.component.html',
  styleUrl: './club-application.component.scss'
})
export class ClubApplicationComponent implements OnInit {
  private readonly api = inject(ClubApplicationApiService);
  private readonly dialogs = inject(DialogHelperService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly application = signal<ClubApplication | null>(null);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly loadError = signal('');
  protected readonly submitError = signal('');
  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(150)]],
    city: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]]
  });

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set('');
    this.submitError.set('');

    this.api.getMine().pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: application => this.showApplication(application),
      error: error => this.loadError.set(getErrorMessage(error))
    });
  }

  protected submit(): void {
    const application = this.application();
    if (this.loading() || this.saving() || (application && application.status !== 'ReturnedForCorrection')) return;

    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    this.submitError.set('');
    this.saving.set(true);
    const { name, city } = this.form.getRawValue();
    const details = { name: name.trim(), city: city.trim() };

    this.dialogs.confirm('CLUB_APPLICATION.CONFIRM_TITLE', 'CLUB_APPLICATION.CONFIRM_MESSAGE').pipe(
      filter(result => result?.button === DialogButton.YES),
      switchMap(() => application ? this.api.resubmit(details, application.version) : this.api.submit(details)),
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.saving.set(false))
    ).subscribe({
      next: updated => this.showApplication(updated),
      error: error => this.submitError.set(applyServerErrors(this.form, error))
    });
  }

  private showApplication(application: ClubApplication | null): void {
    this.application.set(application);
    this.form.reset({ name: application?.name ?? '', city: application?.city ?? '' });
  }
}
