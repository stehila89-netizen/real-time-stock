import { Component } from '@angular/core'
import { TestBed } from '@angular/core/testing'
import { describe, expect, it } from 'vitest'
import { PageHeaderComponent } from './page-header.component'

@Component({
  imports: [PageHeaderComponent],
  template: `<app-page-header title="תיק"><button actions>הוספה</button></app-page-header>`,
})
class HostComponent {}

describe('PageHeaderComponent', () => {
  it('shows the title and projects the actions', async () => {
    const fixture = TestBed.createComponent(HostComponent)
    await fixture.whenStable()
    const el: HTMLElement = fixture.nativeElement

    expect(el.querySelector('h1')?.textContent).toContain('תיק')
    expect(el.querySelector('button[actions]')?.textContent).toContain('הוספה')
  })
})
