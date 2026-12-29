/** Page numbers with ellipses for big result sets: 1 … 4 5 6 … 20 */
export function buildPageItems(totalPages: number, current: number): (number | '…')[] {
  if (totalPages <= 7) return Array.from({ length: totalPages }, (_, i) => i + 1);

  const items: (number | '…')[] = [1];
  const start = Math.max(2, current - 1);
  const end = Math.min(totalPages - 1, current + 1);
  if (start > 2) items.push('…');
  for (let i = start; i <= end; i++) items.push(i);
  if (end < totalPages - 1) items.push('…');
  items.push(totalPages);
  return items;
}