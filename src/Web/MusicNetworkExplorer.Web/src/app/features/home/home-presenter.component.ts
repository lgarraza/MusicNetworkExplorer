import { Component, EventEmitter, Output, input } from '@angular/core';
import { SearchBarComponent } from '../shared-features/search-bar.component';

@Component({
  selector: 'app-home-presenter',
  standalone: true,
  imports: [SearchBarComponent],
  template: `
    <div class="mx-auto flex max-w-2xl flex-col items-center gap-6 px-4 py-24 text-center">
      <h1 class="text-4xl font-bold text-gray-800">Music Network Explorer</h1>
      <p class="text-gray-500">Explore band genealogy and musician connections.</p>

      <div class="w-full">
        <app-search-bar [isLoading]="loading()" (search)="search.emit($event)" />
      </div>

      @if (error()) {
        <p class="text-red-600">{{ error() }}</p>
      }
    </div>
  `,
})
export class HomePresenterComponent {
  loading = input(false);
  error = input<string | null>(null);

  @Output() search = new EventEmitter<string>();
}
