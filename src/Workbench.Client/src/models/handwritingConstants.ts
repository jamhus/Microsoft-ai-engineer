import type { HandwritingSample } from './handwritingTypes';

/** The prepared images the API serves (ADR 017: prepared images, no upload). */
export const HANDWRITING_SAMPLES: HandwritingSample[] = [
  {
    id: 'simply-noted',
    title: 'Blå lapp',
    description: 'Snabb skrivstil i blått bläck på vitt papper.',
  },
  {
    id: 'longhand',
    title: 'Grön kursiv',
    description: 'Sammanhängande kursiv på linjerat papper.',
  },
];
