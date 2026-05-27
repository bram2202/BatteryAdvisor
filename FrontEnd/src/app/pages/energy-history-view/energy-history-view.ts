import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableModule } from 'primeng/table';
import { ChartModule } from 'primeng/chart';
import { ButtonModule } from 'primeng/button';
import { ApiEnergyHistoryService } from '../../../services/api-services/api-energy-history-service/api-energy-history-service';
import { EnergyHistoryDto } from '../../../models/energy-history-dto';
import { EnergyEntityTypeEnum } from '../../../enums/energy-entity-type-enum';

interface ChartDataPoint {
  date: string;
  powerConsumption: number;
  powerProduction: number;
  pv: number;
  usedSolar: number;
}

@Component({
  selector: 'app-energy-history-view',
  standalone: true,
  imports: [CommonModule, TableModule, ChartModule, ButtonModule],
  templateUrl: './energy-history-view.html',
  styleUrl: './energy-history-view.scss',
})
export class EnergyHistoryView implements OnInit {
  private readonly apiEnergyHistoryService = inject(ApiEnergyHistoryService);

  readonly energyHistory = signal<EnergyHistoryDto[]>([]);
  readonly allData = signal<EnergyHistoryDto[]>([]);
  readonly chartData = signal<any>({});
  readonly chartOptions = signal<any>({});
  readonly loading = signal(true);
  readonly selectedYear = signal<number>(new Date().getFullYear());
  
  readonly availableYears = computed(() => {
    const years = new Set(this.allData().map(d => d.year));
    return Array.from(years).sort((a, b) => a - b);
  });

  readonly canGoPrevious = computed(() => {
    const years = this.availableYears();
    return years.length > 0 && this.selectedYear() > years[0];
  });

  readonly canGoNext = computed(() => {
    const years = this.availableYears();
    return years.length > 0 && this.selectedYear() < years[years.length - 1];
  });

  readonly EnergyEntityTypeEnum = EnergyEntityTypeEnum;

  async ngOnInit(): Promise<void> {
    await this.loadData();
  }

  async loadData(): Promise<void> {
    this.loading.set(true);
    try {
      const data = await this.apiEnergyHistoryService.getEnergyHistory();
      this.allData.set(data);
      this.energyHistory.set(data);
      
      // Set initial year to the most recent year with data
      const years = Array.from(new Set(data.map(d => d.year))).sort((a, b) => b - a);
      if (years.length > 0) {
        this.selectedYear.set(years[0]);
      }
      
      this.updateChartForYear(this.selectedYear());
    } catch (error) {
      console.error('Error loading energy history:', error);
    } finally {
      this.loading.set(false);
    }
  }

  previousYear(): void {
    const years = this.availableYears();
    const currentIndex = years.indexOf(this.selectedYear());
    if (currentIndex > 0) {
      this.selectedYear.set(years[currentIndex - 1]);
      this.updateChartForYear(this.selectedYear());
    }
  }

  nextYear(): void {
    const years = this.availableYears();
    const currentIndex = years.indexOf(this.selectedYear());
    if (currentIndex < years.length - 1) {
      this.selectedYear.set(years[currentIndex + 1]);
      this.updateChartForYear(this.selectedYear());
    }
  }

  private updateChartForYear(year: number): void {
    const yearData = this.allData().filter(d => d.year === year);
    console.log(`Filtering data for year ${year}:`, yearData.length, 'records');
    this.prepareChartData(yearData, year);
  }

  private prepareChartData(data: EnergyHistoryDto[], year: number): void {
    const monthNames = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
    
    // Initialize all 12 months with zero values
    const monthlyData: ChartDataPoint[] = Array.from({ length: 12 }, (_, i) => ({
      date: monthNames[i],
      powerConsumption: 0,
      powerProduction: 0,
      pv: 0,
      usedSolar: 0,
    }));

    // Populate with actual data
    data.forEach((item) => {
      const monthIndex = item.month - 1; // month is 1-based, array is 0-based
      if (monthIndex >= 0 && monthIndex < 12) {
        const point = monthlyData[monthIndex];
        switch (item.entityType) {
          case EnergyEntityTypeEnum.PowerConsumption:
            point.powerConsumption += item.averageValue;
            break;
          case EnergyEntityTypeEnum.PowerProduction:
            point.powerProduction += item.averageValue;
            break;
          case EnergyEntityTypeEnum.Pv:
            point.pv += item.averageValue;
            break;
        }
      }
    });

    // Calculate used solar: PV production - total exported (PowerProduction)
    monthlyData.forEach((point) => {
      point.usedSolar = point.pv - point.powerProduction;
    });

    // Prepare chart data
    this.chartData.set({
      labels: monthlyData.map((d) => d.date),
      datasets: [
        {
          label: 'Power Consumption',
          backgroundColor: '#ef4444',
          data: monthlyData.map((d) => d.powerConsumption),
          stack: 'energy',
        },
        {
          label: 'Power Production (Export)',
          backgroundColor: '#22c55e',
          data: monthlyData.map((d) => d.powerProduction),
          stack: 'energy',
        },
        {
          label: 'PV Production',
          backgroundColor: '#f59e0b',
          data: monthlyData.map((d) => d.pv),
          stack: 'energy',
        },
        {
          label: 'Used Solar',
          backgroundColor: '#3b82f6',
          data: monthlyData.map((d) => d.usedSolar),
          stack: 'energy',
        },
      ],
    });

    this.chartOptions.set({
      responsive: false,
      maintainAspectRatio: false,
      plugins: {
        legend: {
          position: 'top',
        },
        title: {
          display: true,
          text: `Energy History (kWh) - ${year}`,
        },
      },
      scales: {
        x: {
          stacked: true,
          title: {
            display: true,
            text: 'Month',
          },
        },
        y: {
          stacked: true,
          title: {
            display: true,
            text: 'kWh',
          },
          beginAtZero: true,
        },
      },
    });
  }

  getEntityTypeName(type: EnergyEntityTypeEnum): string {
    switch (type) {
      case EnergyEntityTypeEnum.PowerConsumption:
        return 'Power Consumption';
      case EnergyEntityTypeEnum.PowerProduction:
        return 'Power Production';
      case EnergyEntityTypeEnum.Pv:
        return 'PV';
      default:
        return 'Unknown';
    }
  }
}
