import { Component, EventEmitter, Output, input } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

@Component({
  selector: 'app-search-bar',
  standalone: true,
  imports: [FormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatProgressSpinnerModule],
  template: `
    <form class="flex flex-col gap-3" (ngSubmit)="onSubmit()">
      <div class="flex items-center gap-3">
        <mat-form-field appearance="outline" class="flex-1">
          <mat-label>Artist name</mat-label>
          <input 
            matInput 
            [(ngModel)]="query" 
            name="query" 
            placeholder="e.g. Freddie Mercury" 
            [disabled]="isLoading()" 
          />
        </mat-form-field>

        <button 
          mat-raised-button 
          color="primary" 
          type="submit" 
          [disabled]="isLoading() || !isValidQuery()"
        >
          @if (isLoading()) {
            <mat-spinner diameter="20" class="inline-block align-middle" />
          } @else {
            Search
          }
        </button>
      </div>

      @if (query.trim().length > 0 && query.trim().length < MIN_LENGTH) {
        <p class="text-sm text-gray-500">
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