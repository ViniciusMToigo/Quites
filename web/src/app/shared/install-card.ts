import { Component, computed, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { TranslocoPipe } from '@jsverse/transloco';
import { AppInstall } from '../core/pwa/app-install';

/**
 * "Install Quites": a button where the browser offers installing, the steps on iPhone, and nothing once
 * installed (or where it can't be installed).
 */
@Component({
  selector: 'app-install-card',
  imports: [MatButtonModule, MatIconModule, TranslocoPipe],
  template: `
    @switch (visible() ? install.mode() : 'hidden') {
      @case ('prompt') {
        <div class="card">
          <img src="icons/icon-192.png" alt="" />
          <div class="text">
            <strong>{{ 'install.title' | transloco }}</strong>
            <span>{{ 'install.why' | transloco }}</span>
          </div>
          <span class="actions">
            @if (dismissible()) {
              <button mat-button type="button" class="later" (click)="dismiss()">
                {{ 'install.later' | transloco }}
              </button>
            }
            <button mat-flat-button type="button" class="install" (click)="install.install()">
              {{ 'install.button' | transloco }}
            </button>
          </span>
        </div>
      }
      @case ('ios') {
        <div class="card">
          <img src="icons/icon-192.png" alt="" />
          <div class="text">
            <strong>{{ 'install.title' | transloco }}</strong>
            @if (showSteps()) {
              <span class="steps">
                {{ 'install.iosStep1' | transloco }}
                <mat-icon class="inline" aria-hidden="true">ios_share</mat-icon>
                {{ 'install.iosStep2' | transloco }}
              </span>
            } @else {
              <span>{{ 'install.why' | transloco }}</span>
            }
          </div>
          <span class="actions">
            @if (dismissible()) {
              <button mat-button type="button" class="later" (click)="dismiss()">
                {{ 'install.later' | transloco }}
              </button>
            }
            @if (!showSteps()) {
              <button mat-flat-button type="button" class="install" (click)="showSteps.set(true)">
                {{ 'install.how' | transloco }}
              </button>
            }
          </span>
        </div>
      }
    }
  `,
  styles: `
    .card {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 12px;
      padding: 12px 16px;
      border-radius: var(--quites-radius-card);
      background: var(--mat-sys-secondary-container);
      color: var(--mat-sys-on-secondary-container);
    }
    img {
      width: 44px;
      height: 44px;
      flex-shrink: 0;
    }
    .text {
      display: flex;
      flex: 1;
      flex-direction: column;
      min-width: 180px;
      font: var(--mat-sys-body-medium);
    }
    .actions {
      display: flex;
      gap: 4px;
      margin-left: auto;
    }
    .inline {
      width: 18px;
      height: 18px;
      font-size: 18px;
      vertical-align: text-bottom;
    }
  `,
})
export class InstallCard {
  protected readonly install = inject(AppInstall);
  protected readonly showSteps = signal(false);

  /** Offers "Not now", which hides the card on this device for good. */
  readonly dismissible = input(false);

  private readonly dismissed = signal(readDismissed());
  protected readonly visible = computed(() => !(this.dismissible() && this.dismissed()));

  protected dismiss(): void {
    this.dismissed.set(true);
    try {
      localStorage.setItem(DISMISSED_KEY, '1');
    } catch {
      // Private mode: it just shows again next time.
    }
  }
}

const DISMISSED_KEY = 'quites.installDismissed';

function readDismissed(): boolean {
  try {
    return localStorage.getItem(DISMISSED_KEY) === '1';
  } catch {
    return false;
  }
}
