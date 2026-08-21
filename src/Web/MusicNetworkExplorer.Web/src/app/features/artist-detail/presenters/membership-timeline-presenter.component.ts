import { Component, computed, input } from '@angular/core';
import { DateRangePipe } from '../../../shared/pipes/date-range.pipe';
import { BandDto } from '../../../shared/models/music.models';

interface TimelineEntry {
  band: BandDto;
  startYear: number;
  endYear: number;
  widthPercent: number;
  dotColor: string;
  dotGlow: string;
  barGradient: string;
}

const ACCENT_COLORS = [
  { dot: '#7c5cff', glow: 'rgba(124, 92, 255, 0.25)', gradient: 'linear-gradient(135deg, #7c5cff, #00d4ff)' },
  { dot: '#00d4ff', glow: 'rgba(0, 212, 255, 0.25)', gradient: 'linear-gradient(135deg, #00d4ff, #7c5cff)' },
  { dot: '#ff6b6b', glow: 'rgba(255, 107, 107, 0.25)', gradient: 'linear-gradient(135deg, #ff6b6b, #7c5cff)' },
];

@Component({
  selector: 'app-membership-timeline-presenter',
  standalone: true,
  imports: [DateRangePipe],
  template: `
    <div class="flex flex-col p-5">
      @for (entry of timeline(); track entry.band.mbId; let last = $last) {
        <div class="relative pb-7 pl-7" [class.pb-0]="last">
          @if (!last) {
            <div class="absolute bottom-[-10px] left-[7px] top-2.5 w-0.5 bg-line"></div>
          }
          <div
            class="absolute left-0 top-1.5 h-4 w-4 rounded-full"
            [style.background]="entry.dotColor"
            [style.box-shadow]="'0 0 0 4px ' + entry.dotGlow"
          ></div>

          <div class="mb-1 text-[0.95rem] font-semibold text-ink-primary">{{ entry.band.name }}</div>
          <div class="mb-2 text-sm text-ink-secondary">{{ entry.band.joinDate | dateRange: entry.band.leaveDate }}</div>
          <div
            class="h-1.5 max-w-[280px] rounded-full"
            [style.width.%]="entry.widthPercent"
            [style.background]="entry.barGradient"
          ></div>
        </div>
      } @empty {
        <p class="text-ink-muted">No timeline data available.</p>
      }
    </div>
  `,
})
export class MembershipTimelinePresenterComponent {
  bands = input<BandDto[]>([]);

  protected readonly timeline = computed(() => {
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

    return bands.map((band, index) => {
      const startYear = this.yearOf(band.joinDate) ?? minYear;
      const endYear = this.yearOf(band.leaveDate) ?? new Date().getFullYear();
      const color = ACCENT_COLORS[index % ACCENT_COLORS.length];

      return {
        band,
        startYear,
        endYear,
        widthPercent: Math.max(((endYear - startYear) / span) * 100, 12),
        dotColor: color.dot,
        dotGlow: color.glow,
        barGradient: color.gradient,
      } satisfies TimelineEntry;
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
