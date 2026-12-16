import { HttpClient } from '@angular/common/http'
import { Injectable, inject } from '@angular/core'
import { Observable } from 'rxjs'
import { ImportResult } from '../models/import-result.model'
import { Portfolio } from '../models/portfolio.model'
import { Position } from '../models/position.model'
import { API_URL } from './api-config'

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient)

  getPortfolio(): Observable<Portfolio> {
    return this.http.get<Portfolio>(`${API_URL}/api/portfolio`)
  }

  getPositions(): Observable<Position[]> {
    return this.http.get<Position[]>(`${API_URL}/api/position`)
  }

  importFile(file: File): Observable<ImportResult> {
    const body = new FormData()
    body.append('file', file, file.name)
    return this.http.post<ImportResult>(`${API_URL}/api/import`, body)
  }
}
