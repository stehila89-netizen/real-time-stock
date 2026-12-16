import { Injectable, OnDestroy, signal } from '@angular/core'
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr'
import { API_URL } from './api-config'

export type LiveState = 'connecting' | 'connected' | 'disconnected'

/** The single SignalR connection of the app. Screens read its signals; they never connect themselves. */
@Injectable({ providedIn: 'root' })
export class LiveService implements OnDestroy {
  readonly state = signal<LiveState>('disconnected')
  /** Increments on every PortfolioChanged event. */
  readonly portfolioChanged = signal(0)
  /** Increments on every QuoteUpdated event (new prices were stored). */
  readonly quoteUpdated = signal(0)
  /** Increments on every ViolationRaised or ViolationCleared event. */
  readonly violationChanged = signal(0)

  private connection?: HubConnection

  async connect(): Promise<void> {
    if (this.connection) return
    this.state.set('connecting')
    const connection = new HubConnectionBuilder()
      .withUrl(`${API_URL}/hub/live`)
      .withAutomaticReconnect()
      .build()
    this.connection = connection

    connection.on('PortfolioChanged', () => this.portfolioChanged.update((n) => n + 1))
    connection.on('QuoteUpdated', () => this.quoteUpdated.update((n) => n + 1))
    connection.on('ViolationRaised', () => this.violationChanged.update((n) => n + 1))
    connection.on('ViolationCleared', () => this.violationChanged.update((n) => n + 1))
    connection.onreconnecting(() => this.state.set('connecting'))
    connection.onreconnected(() => this.state.set('connected'))
    connection.onclose(() => this.state.set('disconnected'))

    try {
      await connection.start()
      this.state.set(
        connection.state === HubConnectionState.Connected ? 'connected' : 'disconnected',
      )
    } catch {
      this.state.set('disconnected')
      this.connection = undefined
    }
  }

  ngOnDestroy(): void {
    void this.connection?.stop()
  }
}
