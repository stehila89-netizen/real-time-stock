import { TestBed } from '@angular/core/testing'
import { beforeEach, describe, expect, it, vi } from 'vitest'

const hub = vi.hoisted(() => {
  const handlers: Record<string, () => void> = {}
  const connection = {
    state: 'Connected',
    start: vi.fn(),
    stop: vi.fn(() => Promise.resolve()),
    on: vi.fn((name: string, handler: () => void) => {
      handlers[name] = handler
    }),
    onreconnecting: vi.fn(),
    onreconnected: vi.fn(),
    onclose: vi.fn(),
  }
  return { handlers, connection }
})

vi.mock('@microsoft/signalr', () => {
  class FakeBuilder {
    withUrl() {
      return this
    }
    withAutomaticReconnect() {
      return this
    }
    build() {
      return hub.connection
    }
  }
  return { HubConnectionBuilder: FakeBuilder, HubConnectionState: { Connected: 'Connected' } }
})

import { LiveService } from './live.service'

describe('LiveService', () => {
  beforeEach(() => {
    hub.connection.start.mockReset()
    TestBed.configureTestingModule({})
  })

  it('starts disconnected', () => {
    expect(TestBed.inject(LiveService).state()).toBe('disconnected')
  })

  it('becomes connected after a successful start', async () => {
    hub.connection.start.mockResolvedValue(undefined)
    const live = TestBed.inject(LiveService)

    await live.connect()

    expect(live.state()).toBe('connected')
  })

  it('counts PortfolioChanged events', async () => {
    hub.connection.start.mockResolvedValue(undefined)
    const live = TestBed.inject(LiveService)
    await live.connect()

    hub.handlers['PortfolioChanged']()
    hub.handlers['PortfolioChanged']()

    expect(live.portfolioChanged()).toBe(2)
  })

  it('counts QuoteUpdated events separately from PortfolioChanged', async () => {
    hub.connection.start.mockResolvedValue(undefined)
    const live = TestBed.inject(LiveService)
    await live.connect()

    hub.handlers['QuoteUpdated']()
    hub.handlers['QuoteUpdated']()
    hub.handlers['QuoteUpdated']()

    expect(live.quoteUpdated()).toBe(3)
    expect(live.portfolioChanged()).toBe(0)
  })

  it('counts ViolationRaised and ViolationCleared events together', async () => {
    hub.connection.start.mockResolvedValue(undefined)
    const live = TestBed.inject(LiveService)
    await live.connect()

    hub.handlers['ViolationRaised']()
    hub.handlers['ViolationCleared']()

    expect(live.violationChanged()).toBe(2)
  })

  it('stays disconnected when the server is unreachable', async () => {
    hub.connection.start.mockRejectedValue(new Error('down'))
    const live = TestBed.inject(LiveService)

    await live.connect()

    expect(live.state()).toBe('disconnected')
  })
})
