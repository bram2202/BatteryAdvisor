import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { ApiStatisticService } from '../../../services/api-services/api-statistic-service/api-statistic-service';
import { PopupService } from '../../../services/popup-service/popup-service';
import { PopupTypeEnum } from '../../../enums/popup-type-enum';
import { ConfigurationStatusService } from '../../../services/configuration-status/configuration-status.service';

@Component({
  selector: 'app-energy-history-setup',
  standalone: true,
  imports: [FormsModule, ButtonModule, DatePickerModule],
  templateUrl: './energy-history-setup.html',
  styleUrl: './energy-history-setup.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EnergyHistorySetup {
  private readonly apiStatisticService = inject(ApiStatisticService);
  private readonly popupService = inject(PopupService);
  private readonly configStatus = inject(ConfigurationStatusService);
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

    this.apiStatisticService
      .fetchEnergyHistory(start.toISOString(), end.toISOString())
      .then((data) => {
        console.log('Fetched energy history data:', data);
        this.configStatus.energyHistoryFetched.set(true);
        this.popupService.showToast(
          PopupTypeEnum.Success,
          'Fetch Successful',
          'Energy history data fetched successfully.',
        );
      })
      .catch((error) => {
        console.error('Error fetching energy history data:', error);
        this.popupService.showToast(
          PopupTypeEnum.Error,
          'Fetch Error',
          'Error fetching energy history data.',
        );
      });
  }
}
