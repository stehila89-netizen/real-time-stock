import { HttpErrorResponse } from '@angular/common/http'
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core'
import { MatExpansionModule } from '@angular/material/expansion'
import { MatTableModule } from '@angular/material/table'
import { LucideFileSpreadsheet, LucideUpload } from '@lucide/angular'
import { toast } from 'ngx-sonner'
import { ApiService } from '../../core/api.service'
import { ApiError } from '../../models/api-error.model'
import { ImportResult, ImportRowError } from '../../models/import-result.model'
import { PageHeaderComponent } from '../../shared/page-header.component'

@Component({
  selector: 'app-import',
  imports: [
    PageHeaderComponent,
    MatExpansionModule,
    MatTableModule,
    LucideFileSpreadsheet,
    LucideUpload,
  ],
  templateUrl: './import.component.html',
  styleUrl: './import.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImportComponent {
  private readonly api = inject(ApiService)

  readonly file = signal<File | null>(null)
  readonly uploading = signal(false)
  readonly result = signal<ImportResult | null>(null)
  readonly errors = signal<ImportRowError[]>([])
  readonly failure = signal<string | null>(null)

  readonly errorColumns = ['line', 'message']

  onFileChosen(event: Event): void {
    const input = event.target as HTMLInputElement
    this.file.set(input.files?.[0] ?? null)
    this.result.set(null)
    this.errors.set([])
    this.failure.set(null)
    // Allow choosing the same file again after fixing it.
    input.value = ''
  }

  upload(): void {
    const file = this.file()
    if (!file || this.uploading()) return
    this.uploading.set(true)
    this.result.set(null)
    this.errors.set([])
    this.failure.set(null)

    this.api.importFile(file).subscribe({
      next: (result) => {
        this.uploading.set(false)
        this.result.set(result)
        toast.success(this.summary(result))
      },
      error: (response: HttpErrorResponse) => {
        this.uploading.set(false)
        const body = response.error as ApiError | null
        const details = body?.error?.details as { errors?: ImportRowError[] } | null | undefined
        this.errors.set(details?.errors ?? [])
        const message = body?.error?.message ?? 'הייבוא נכשל. בדוק שהשרת רץ ונסה שוב'
        this.failure.set(message)
        toast.error(message)
      },
    })
  }

  summary(result: ImportResult): string {
    if (result.kind === 'Trades') {
      const skipped = result.tradesSkipped > 0 ? ` (${result.tradesSkipped} כבר היו קיימות)` : ''
      return `יובאו ${result.tradesImported} עסקאות${skipped}`
    }
    return `יובאו ${result.positionsImported} פוזיציות`
  }

  sizeLabel(file: File): string {
    return file.size < 1024 ? `${file.size} בתים` : `${(file.size / 1024).toFixed(1)} KB`
  }
}
