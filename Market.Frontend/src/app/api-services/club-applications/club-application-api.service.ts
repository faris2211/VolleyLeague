import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';

export interface ClubDetails {
  name: string;
  city: string;
}

export interface ClubApplication extends ClubDetails {
  status: 'Submitted' | 'ReturnedForCorrection' | 'Approved' | 'Rejected';
  submittedAtUtc: string;
  decidedAtUtc: string | null;
  decisionNote: string | null;
  version: string;
}

@Injectable({ providedIn: 'root' })
export class ClubApplicationApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/api/club-application/me`;

  getMine() {
    return this.http.get<ClubApplication | null>(this.url);
  }

  submit(details: ClubDetails) {
    return this.http.post<ClubApplication>(this.url, details);
  }

  resubmit(details: ClubDetails, version: string) {
    return this.http.put<ClubApplication>(this.url, { ...details, version });
  }
}
