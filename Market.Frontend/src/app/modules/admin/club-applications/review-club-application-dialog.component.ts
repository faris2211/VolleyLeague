import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import {
  AdminClubApplication,
  AdminClubApplicationsApiService,
  ClubApplicationDecision
} from '../../../api-services/club-applications/admin-club-applications-api.service';
import { applyServerErrors } from '../../../core/forms/server-errors';

@Component({
  selector: 'app-review-club-application-dialog',
  standalone: false,
  templateUrl: './review-club-application-dialog.component.html',
  styles: [`
    mat-form-field { width: 100%; }
    dd { margin: 4px 0 12px; white-space: pre-wrap; overflow-wrap: anywhere; }
    dt { font-weight: 600; }
    .error { color: var(--mat-sys-error, #b3261e); }
  `]
})
export class ReviewClubApplicationDialogComponent {
  private readonly api = inject(AdminClubApplicationsApiService);
  private readonly dialogRef = inject(MatDialogRef<ReviewClubApplicationDialogComponent, boolean>);
  private readonly destroyRef = inject(DestroyRef);
  private readonly item = inject<AdminClubApplication>(MAT_DIALOG_DATA);

  protected readonly application = this.item.application;
  protected readonly decisions: ClubApplicationDecision[] = ['Approved', 'ReturnedForCorrection', 'Rejected'];
  protected readonly saving = signal(false);
  protected readonly error = signal('');
  protected readonly form = new FormGroup({
    decision: new FormControl<ClubApplicationDecision | null>(null, Validators.required),
    decisionNote: new FormControl('', { nonNullable: true, validators: Validators.maxLength(1000) })
  });

  protected get needsReason(): boolean {
    const decision = this.form.controls.decision.value;
    return decision === 'ReturnedForCorrection' || decision === 'Rejected';
  }

  protected submit(): void {
    if (this.saving() || this.application.status !== 'Submitted') return;

    this.form.markAllAsTouched();
    const { decision, decisionNote } = this.form.getRawValue();
    const reason = decisionNote.trim();
    if (this.needsReason && !reason) {
      this.form.controls.decisionNote.setErrors({ required: true });
    }
    if (!decision || this.form.invalid) return;

    this.error.set('');
    this.saving.set(true);
    this.dialogRef.disableClose = true;
    this.form.disable();

    this.api.review(this.item.id, decision, reason, this.application.version)
      .pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: () => this.dialogRef.close(true),
        error: error => {
          this.form.enable();
          this.saving.set(false);
          this.dialogRef.disableClose = false;
          this.error.set(applyServerErrors(this.form, error));
        }
      });
  }
}
