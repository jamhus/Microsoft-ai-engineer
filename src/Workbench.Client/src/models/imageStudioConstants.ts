import type { CSSProperties } from 'react';
import type { ImageAction } from './imageStudioTypes';

export const IMAGE_SAMPLE_URL = '/api/images/sample';

export const IMAGE_ACTIONS: Record<ImageAction, { url: string; title: string; busy: string }> = {
  environment: {
    url: '/api/images/change-environment',
    title: 'Ny miljö',
    busy: 'Byter miljö…',
  },
  background: {
    url: '/api/images/remove-background',
    title: 'Utan bakgrund',
    busy: 'Tar bort bakgrunden…',
  },
};

/** Checkerboard that makes transparency visible, in both light and dark mode. */
export const CHECKERBOARD_STYLE: CSSProperties = {
  backgroundColor: 'rgba(128, 128, 128, 0.25)',
  backgroundImage:
    'linear-gradient(45deg, rgba(128,128,128,0.35) 25%, transparent 25%),' +
    'linear-gradient(-45deg, rgba(128,128,128,0.35) 25%, transparent 25%),' +
    'linear-gradient(45deg, transparent 75%, rgba(128,128,128,0.35) 75%),' +
    'linear-gradient(-45deg, transparent 75%, rgba(128,128,128,0.35) 75%)',
  backgroundSize: '20px 20px',
  backgroundPosition: '0 0, 0 10px, 10px -10px, -10px 0',
};
