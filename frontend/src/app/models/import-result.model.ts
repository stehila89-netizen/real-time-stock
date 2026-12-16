export interface ImportRowError {
  line: number
  message: string
}

export interface ImportResult {
  format: string
  kind: 'Positions' | 'Trades' | 'Unknown'
  positionsImported: number
  tradesImported: number
  tradesSkipped: number
  errors: ImportRowError[]
}
