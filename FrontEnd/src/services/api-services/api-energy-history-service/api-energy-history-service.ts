import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { lastValueFrom } from 'rxjs';
import { EnergyHistoryDto } from '../../../models/energy-history-dto';

@Injectable({
  providedIn: 'root',
})
export class ApiEnergyHistoryService {
  private readonly httpClient = inject(HttpClient);

  /**
   * Fetch energy history data for the specified date range.
   * @param start The start date of the range.
   * @param end The end date of the range.
   * @returns The energy history data from the backend.
   */
  async fetchEnergyHistory(start: string, end: string): Promise<void> {
    return await lastValueFrom(
      this.httpClient.post<void>('EnergyHistory/fetch-energy-history', {
        start: start,
        end: end,
      }),
    );
  }

  /**
   * Check if energy history data is available in the backend.
   * @returns A boolean indicating whether energy history data is available.
   */
  async getEnergyHistory(): Promise<EnergyHistoryDto[]> {
    return await lastValueFrom(this.httpClient.get<EnergyHistoryDto[]>('EnergyHistory'));
  }
}
