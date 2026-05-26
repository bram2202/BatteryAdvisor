import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';

@Component({
  selector: 'app-energy-history-setup',
  standalone: true,
  imports: [FormsModule, ButtonModule, DatePickerModule],
  templateUrl: './energy-history-setup.html',
  styleUrl: './energy-history-setup.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EnergyHistorySetup {
  readonly startDate = signal<Date | null>(null);
  readonly endDate = signal<Date | null>(null);

  readonly isValidRange = computed(() => {
    const start = this.startDate();
    const end = this.endDate();
    if (!start || !end) return false;
    const monthDiff =
      (end.getFullYear() - start.getFullYear()) * 12 + (end.getMonth() - start.getMonth());
    return monthDiff >= 11;
  });

  readonly rangeError = computed(() => {
    const start = this.startDate();
    const end = this.endDate();
    if (!start || !end) return null;
    const monthDiff =
      (end.getFullYear() - start.getFullYear()) * 12 + (end.getMonth() - start.getMonth());
    if (monthDiff <= 0) {
      return 'End month must be after start month.';
    }
    if (monthDiff < 11) {
      return `Selected range is ${monthDiff + 1} month${monthDiff + 1 === 1 ? '' : 's'}. Please select a range of at least 12 months.`;
    }

    return null;
  });

  fetchData(): void {
    const start = this.startDate()!;
    const end = this.endDate()!;
    console.log('Fetching energy history from', start, 'to', end);
    // TODO: call API to fetch and calculate average kWh import, export and PV values
  }
}
