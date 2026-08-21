import { Component, computed, input } from '@angular/core';
import { DateRangePipe } from '../../../shared/pipes/date-range.pipe';
import { BandDto } from '../../../shared/models/music.models';

interface TimelineEntry {
  band: BandDto;
  startYear: number;
  endYear: number;
  offsetPercent: number;
  widthPercent: number;
}

@Component({
  selector: 'app-membership-timeline-presenter',
  standalone: true,
  imports: [DateRangePipe],
  template: `
    <div class="flex flex-col gap-3 p-5">
      @for (entry of timeline(); track entry.band.mbId) {
        <div>
          <div class="mb-1 text-sm font-semibold text-gray-700">{{ entry.band.name }}</div>
          <div class="h-6 w-full rounded bg-gray-100">
            <div
              class="h-6 rounded bg-gradient-to-r from-indigo-500 to-emerald-400 px-2 text-xs leading-6 text-white"
              [style.marginLeft.%]="entry.offsetPercent"
              [style.width.%]="entry.widthPercent"
              [title]="entry.band.name + ' membership'"
            >
              {{ entry.band.joinDate | dateRange: entry.band.leaveDate }}
            </div>
          </div>
        </div>
      } @empty {
        <p class="text-gray-500">No timeline data available.</p>
      }
    </div>
  `,
})
export class MembershipTimelinePresenterComponent {
  bands = input<BandDto[]>([]);

  protected readonly timeline = computed<TimelineEntry[]>(() => {
    const bands = this.bands().filter((band) => band.joinDate);
    if (bands.length === 0) {
      return [];
    }

    const years = bands.flatMap((band) => [
      this.yearOf(band.joinDate),
      this.yearOf(band.leaveDate) ?? new Date().getFullYear(),
    ]);
    const minYear = Math.min(...years.filter((year): year is number => year !== null));
    const maxYear = Math.max(...years.filter((year): year is number => year !== null));
    const span = Math.max(maxYear - minYear, 1);

    return bands.map((band) => {
      const startYear = this.yearOf(band.joinDate) ?? minYear;
      const endYear = this.yearOf(band.leaveDate) ?? new Date().getFullYear();

      return {
        band,
        startYear,
        endYear,
        offsetPercent: ((startYear - minYear) / span) * 100,
        widthPercent: Math.max(((endYear - startYear) / span) * 100, 4),
      };
    });
  });

  private yearOf(value: string | null): number | null {
    if (!value) {
      return null;
    }
    const year = Number(value.slice(0, 4));
    return Number.isFinite(year) ? year : null;
  }
}
