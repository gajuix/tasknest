import { Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';

/** API base URL ve SignalR hub URL'lerini tek yerden sağlar. */
@Injectable({ providedIn: 'root' })
export class ApiConfig {
  readonly baseUrl = environment.apiBaseUrl;
  readonly hubUrl = environment.signalRHubUrl;
}
