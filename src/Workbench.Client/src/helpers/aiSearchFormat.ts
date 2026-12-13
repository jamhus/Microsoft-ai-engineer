/** Bootstrap contextual class for a sentiment chip. */
export const sentimentClass = (s: string | null): string => {
  switch ((s ?? '').toLowerCase()) {
    case 'positive':
      return 'text-bg-success';
    case 'negative':
      return 'text-bg-danger';
    case 'mixed':
      return 'text-bg-warning';
    default:
      return 'text-bg-secondary';
  }
};

export const stars = (n: number): string => '★'.repeat(n) + '☆'.repeat(Math.max(0, 5 - n));
