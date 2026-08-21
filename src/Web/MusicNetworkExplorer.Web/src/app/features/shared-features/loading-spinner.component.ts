import { Component, input } from '@angular/core';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

@Component({
  selector: 'app-loading-spinner',
  standalone: true,
  imports: [MatProgressSpinnerModule],
  template: `
    <div class="flex flex-col items-center justify-center gap-4 py-16">
      <mat-spinner [diameter]="diameter()" />
      @if (message()) {
        <p class="text-ink-muted">{{ message() }}</p>
      }
    </div>
  `,
})
export class LoadingSpinnerComponent {
  diameter = input(48);
  message = input<string | null>(null);
}
