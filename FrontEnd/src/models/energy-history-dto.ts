import { EnergyEntityTypeEnum } from "../enums/energy-entity-type-enum";

export interface EnergyHistoryDto {
    entityId: string;
    entityType: EnergyEntityTypeEnum;
    year: number;
    month: number;
    averageValue: number;
}