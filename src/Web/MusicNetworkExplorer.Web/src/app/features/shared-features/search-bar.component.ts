import { Component, EventEmitter, Output, input } from '@angular/core';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-search-bar',
  standalone: true,
  imports: [FormsModule],
  template: `
    <form class="mx-auto w-full max-w-[520px]" (ngSubmit)="onSubmit()">
      <div
        class="flex items-center gap-1.5 rounded-2xl border border-line bg-surface-card py-1.5 pl-5 pr-1.5 shadow-card transition-all focus-within:border-accent focus-within:shadow-[0_0_0_4px_var(--accent-glow)]"
      >
        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" class="shrink-0 text-ink-muted">
          <circle cx="11" cy="11" r="8" />
          <path d="m21 21-4.3-4.3" />
        </svg>

        <input
          type="text"
          class="[appearance:none] flex-1 border-0 bg-transparent px-4 py-3.5 font-sans text-[1.05rem] text-ink-primary placeholder:text-ink-muted focus:outline-none disabled:opacity-50"
          [(ngModel)]="query"
          name="query"
          placeholder="Search artist or band..."
          autocomplete="off"
          [disabled]="isLoading()"
        />

        <button
          type="submit"
          class="flex items-center justify-center rounded-xl bg-accent px-[22px] py-3 font-sans text-[0.95rem] font-semibold text-white transition-colors hover:bg-accent-hover disabled:cursor-not-allowed disabled:opacity-50"
          [disabled]="isLoading() || !isValidQuery()"
        >
          @if (isLoading()) {
            <span class="h-5 w-5 animate-spin rounded-full border-2 border-white/30 border-t-white"></span>
          } @else {
            Search
          }
        </button>
      </div>

      @if (query.trim().length > 0 && query.trim().length < MIN_LENGTH) {
        <p class="mt-2 text-sm text-ink-muted">
          Enter at least {{ MIN_LENGTH }} characters ({{ query.trim().length }}/{{ MIN_LENGTH }})
        </p>
      }
    </form>
  `,
})
export class SearchBarComponent {
  isLoading = input(false);
  readonly MIN_LENGTH = 3;

  @Output() search = new EventEmitter<string>();

  query = '';

  isValidQuery(): boolean {
    return this.query.trim().length >= this.MIN_LENGTH;
  }

  onSubmit(): void {
    const trimmed = this.query.trim();
    if (this.isValidQuery()) {
      this.search.emit(trimmed);
    }
  }
}
