import { Component, EventEmitter, Output, input } from '@angular/core';
import { SearchBarComponent } from '../shared-features/search-bar.component';

interface SuggestedArtist {
  name: string;
}

@Component({
  selector: 'app-home-presenter',
  standalone: true,
  imports: [SearchBarComponent],
  template: `
    <div class="mx-auto flex min-h-[calc(100vh-64px)] max-w-[640px] flex-col items-center justify-center gap-10 px-6 py-10 text-center">
      <div>
        <h1
          class="mb-3 bg-gradient-to-br from-ink-primary from-30% to-ink-secondary bg-clip-text font-display text-[clamp(2.2rem,5vw,3.2rem)] font-bold tracking-tight text-transparent"
        >
          Music Network Explorer
        </h1>
        <p class="text-[1.1rem] text-ink-secondary">
          Explore band genealogy and musician connections through interactive networks.
        </p>
      </div>

      <app-search-bar [isLoading]="loading()" (search)="search.emit($event)" />

      <div class="flex flex-wrap justify-center gap-2.5">
        @for (artist of suggestions; track artist.name) {
          <button
            type="button"
            class="flex items-center gap-2 rounded-full border border-line bg-surface-card py-1 pl-1 pr-4 text-sm text-ink-primary transition-all hover:-translate-y-0.5 hover:border-accent hover:bg-surface-elevated"
            (click)="search.emit(artist.name)"
          >
            <span class="grid h-7 w-7 place-items-center rounded-full bg-surface-elevated text-xs font-semibold text-ink-secondary">
              {{ artist.name.charAt(0) }}
            </span>
            {{ artist.name }}
          </button>
        }
      </div>

      @if (error()) {
        <p class="text-coral">{{ error() }}</p>
      }
    </div>
  `,
})
export class HomePresenterComponent {
  loading = input(false);
  error = input<string | null>(null);

  @Output() search = new EventEmitter<string>();

  protected readonly suggestions: SuggestedArtist[] = [
    { name: 'Freddie Mercury' },
    { name: 'John Lennon' },
    { name: 'David Bowie' },
    { name: 'Kurt Cobain' },
  ];
}
