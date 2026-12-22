// Mirrors Workbench.Contracts/ContentUnderstanding/ImageSafetyContracts (camelCase JSON).

export interface ImageSafetyResult {
  sceneDescription: string;
  equipment: string[];
  observedFacts: string[];
  potentialHazards: string[];
}
