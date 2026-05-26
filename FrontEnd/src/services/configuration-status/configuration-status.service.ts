import { inject, Injectable, signal } from '@angular/core';
import { ApiConfigurationService } from '../api-services/api-configuration-service/api-configuration-service';
import { ApiStatisticService } from '../api-services/api-statistic-service/api-statistic-service';
import { ConfigurationKeyEnum } from '../../enums/configuration-key-enum';

@Injectable({
  providedIn: 'root',
})
export class ConfigurationStatusService {
  private readonly apiConfigurationService = inject(ApiConfigurationService);
  private readonly apiStatisticService = inject(ApiStatisticService);

  readonly haConnectionConfigured = signal(false);
  readonly powerEntitiesConfigured = signal(false);
  readonly energyHistoryFetched = signal(false);

  async refresh(): Promise<void> {
    const [configs, hasEnergyHistory] = await Promise.all([
      this.apiConfigurationService.getConfigurations(),
      this.apiStatisticService.getHasEnergyHistory(),
    ]);
    const configMap = new Set(configs.map((c) => c.name));

    this.haConnectionConfigured.set(configMap.has(ConfigurationKeyEnum.HomeAssistantUrl));
    this.powerEntitiesConfigured.set(configMap.has(ConfigurationKeyEnum.HomeAssistantPowerConsumptionEntities));
    this.energyHistoryFetched.set(hasEnergyHistory);
  }
}
