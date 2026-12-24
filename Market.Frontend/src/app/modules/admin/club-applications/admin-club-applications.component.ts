import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { Subscription } from 'rxjs';
import {
  AdminClubApplication,
  AdminClubApplicationsApiService,
  ListClubApplicationsRequest
} from '../../../api-services/club-applications/admin-club-applications-api.service';
import { ClubApplication } from '../../../api-services/club-applications/club-application-api.service';
import { BaseListPagedComponent } from '../../../core/components/base-classes/base-list-paged-component';
import { getErrorMessage } from '../../../core/interceptors/error-logging-interceptor.service';
import { ToasterService } from '../../../core/services/toaster.service';
import { ReviewClubApplicationDialogComponent } from './review-club-application-dialog.component';

@Component({
  selector: 'app-admin-club-applications',
  standalone: false,
  templateUrl: './admin-club-applications.component.html',
  styleUrl: './admin-club-applications.component.scss'
})
export class AdminClubApplicationsComponent
  extends BaseListPagedComponent<AdminClubApplication, ListClubApplicationsRequest> implements OnInit {
  private readonly api = inject(AdminClubApplicationsApiService);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);
  private readonly toaster = inject(ToasterService);
  private readonly translate = inject(TranslateService);
  private pageRequest?: Subscription;

  protected readonly statuses: ClubApplication['status'][] = ['Submitted', 'ReturnedForCorrection', 'Approved', 'Rejected'];
  protected readonly columns = ['name', 'city', 'submittedAt', 'status', 'actions'];
  protected readonly filters = inject(FormBuilder).nonNullable.group({
    search: '',
    status: 'Submitted' as ListClubApplicationsRequest['status']
  });

  constructor() {
    super();
    this.request = new ListClubApplicationsRequest();
  }

  ngOnInit(): void {
    this.initList();
  }

  protected applyFilters(): void {
    const { search, status } = this.filters.getRawValue();
    this.request.search = search.trim();
    this.request.status = status;
    this.goToPage(1);
  }

  protected override loadPagedData(): void {
    this.pageRequest?.unsubscribe();
    this.startLoading();
    this.pageRequest = this.api.list(this.request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: result => {
        this.stopLoading();
        this.handlePageResult(result);
      },
      error: error => this.stopLoading(getErrorMessage(error))
    });
  }

  protected openApplication(item: AdminClubApplication): void {
    this.dialog.open<ReviewClubApplicationDialogComponent, AdminClubApplication, boolean>(
      ReviewClubApplicationDialogComponent, { data: item, width: '520px' }
    ).afterClosed().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(saved => {
      if (saved) {
        this.toaster.success(this.translate.instant('CLUB_REVIEW.SAVED'));
        this.loadPagedData();
      }
    });
  }
}
