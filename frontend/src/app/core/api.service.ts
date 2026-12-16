import { HttpClient } from '@angular/common/http'
import { Injectable, inject } from '@angular/core'
import { Observable } from 'rxjs'
import { Portfolio } from '../models/portfolio.model'
import { API_URL } from './api-config'

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient)

  getPortfolio(): Observable<Portfolio> {
    return this.http.get<Portfolio>(`${API_URL}/api/portfolio`)
  }
}
