import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import { buildHttpParams } from '../../core/models/build-http-params';
import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';
import { ClubApplication } from './club-application-api.service';

export type ClubApplicationDecision = Exclude<ClubApplication['status'], 'Submitted'>;

export interface AdminClubApplication {
  id: number;
  application: ClubApplication;
}

export class ListClubApplicationsRequest extends BasePagedQuery {
  search = '';
  status: ClubApplication['status'] | '' = 'Submitted';
}

@Injectable({ providedIn: 'root' })
export class AdminClubApplicationsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/api/admin/club-applications`;

  list(request: ListClubApplicationsRequest) {
    return this.http.get<PageResult<AdminClubApplication>>(this.url, { params: buildHttpParams(request) });
  }

  review(id: number, decision: ClubApplicationDecision, decisionNote: string, version: string) {
    return this.http.put<void>(`${this.url}/${id}/decision`, { decision, decisionNote, version });
  }
}
