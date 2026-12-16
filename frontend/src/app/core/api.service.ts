import { HttpClient } from '@angular/common/http'
import { Injectable, inject } from '@angular/core'
import { Observable } from 'rxjs'
import { ImportResult } from '../models/import-result.model'
import { Portfolio } from '../models/portfolio.model'
import { Position } from '../models/position.model'
import { RulePreview } from '../models/rule-preview.model'
import { Rule, RuleRequest } from '../models/rule.model'
import { Violations } from '../models/violation.model'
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

  getRules(): Observable<Rule[]> {
    return this.http.get<Rule[]>(`${API_URL}/api/rule`)
  }

  /** Translates the user's sentence into a rule preview. Saves nothing. */
  parseRule(text: string): Observable<RulePreview> {
    return this.http.post<RulePreview>(`${API_URL}/api/rule/parse`, { text })
  }

  createRule(rule: RuleRequest): Observable<Rule> {
    return this.http.post<Rule>(`${API_URL}/api/rule`, rule)
  }

  updateRule(id: number, rule: RuleRequest): Observable<Rule> {
    return this.http.put<Rule>(`${API_URL}/api/rule/${id}`, rule)
  }

  deleteRule(id: number): Observable<void> {
    return this.http.delete<void>(`${API_URL}/api/rule/${id}`)
  }

  getViolations(): Observable<Violations> {
    return this.http.get<Violations>(`${API_URL}/api/violation`)
  }

  importFile(file: File): Observable<ImportResult> {
    const body = new FormData()
    body.append('file', file, file.name)
    return this.http.post<ImportResult>(`${API_URL}/api/import`, body)
  }
}
