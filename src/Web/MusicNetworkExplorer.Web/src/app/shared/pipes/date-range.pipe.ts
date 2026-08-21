import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'dateRange',
  standalone: true,
})
export class DateRangePipe implements PipeTransform {
  transform(start: string | null | undefined, end: string | null | undefined): string {
    const startYear = this.extractYear(start);
    const endYear = this.extractYear(end);

    if (!startYear && !endYear) {
      return 'Unknown';
    }

    if (startYear && !endYear) {
      return `${startYear}-present`;
    }

    if (!startYear && endYear) {
      return `–${endYear}`;
    }

    return `${startYear}-${endYear}`;
  }

  private extractYear(value: string | null | undefined): string | null {
    if (!value) {
      return null;
    }

    const year = value.slice(0, 4);
    return /^\d{4}$/.test(year) ? year : null;
  }
}
