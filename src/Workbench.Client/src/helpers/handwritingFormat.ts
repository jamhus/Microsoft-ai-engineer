/** Bootstrap contextual class for a confidence badge (0–1). */
export const confidenceClass = (confidence: number | null): string => {
  if (confidence === null) return 'text-bg-secondary';
  if (confidence >= 0.9) return 'text-bg-success';
  if (confidence >= 0.75) return 'text-bg-warning';
  return 'text-bg-danger';
};

export const formatConfidence = (confidence: number | null): string =>
  confidence === null ? '–' : `${Math.round(confidence * 100)} %`;

export const sampleImageUrl = (sampleId: string): string =>
  `/api/content/handwriting/samples/${encodeURIComponent(sampleId)}`;
