import { inject, Injectable, signal } from '@angular/core';
import { ApiConfigurationService } from '../api-services/api-configuration-service/api-configuration-service';
import { ApiEnergyHistoryService } from '../api-services/api-energy-history-service/api-energy-history-service';
import { ConfigurationKeyEnum } from '../../enums/configuration-key-enum';

@Injectable({
  providedIn: 'root',
})
export class ConfigurationStatusService {
  private readonly apiConfigurationService = inject(ApiConfigurationService);
  private readonly apiEnergyHistoryService = inject(ApiEnergyHistoryService);

  readonly haConnectionConfigured = signal(false);
  readonly powerEntitiesConfigured = signal(false);
  readonly energyHistoryFetched = signal(false);

  async refresh(): Promise<void> {
    const [configs, energyHistory] = await Promise.all([
      this.apiConfigurationService.getConfigurations(),
      this.apiEnergyHistoryService.getEnergyHistory(),
    ]);
    const configMap = new Set(configs.map((c) => c.name));

    this.haConnectionConfigured.set(configMap.has(ConfigurationKeyEnum.HomeAssistantUrl));
    this.powerEntitiesConfigured.set(configMap.has(ConfigurationKeyEnum.HomeAssistantPowerConsumptionEntities));
    this.energyHistoryFetched.set(energyHistory.length > 0);
  }
}
