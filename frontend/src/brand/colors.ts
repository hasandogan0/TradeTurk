// tailwind.config.ts içinde:
//   import { brandColors } from './src/brand/colors';
//   theme.extend.colors = { ...brandColors, ...mevcutRenkler }
// Mevcut ink / panel / panelSoft / accent / danger / line anahtarları korunmuştur.
export const brandColors = {
  brand: {
    50: '#ECFDF3',
    100: '#D1FADF',
    200: '#A6F4C5',
    300: '#6CE9A6',
    400: '#32D583',
    500: '#22C55E',
    600: '#16A34A',
    700: '#15803D',
    800: '#166534',
    900: '#14532D'
  },
  gold: { 400: '#FBBF24', 500: '#F5A524', 600: '#D97706' },
  up: '#22C55E',
  down: '#F43F5E',
  info: '#38BDF8',
  ink: '#070914',
  base: '#0B1020',
  panel: '#111827',
  panelSoft: '#172033',
  raised: '#1E293B',
  accent: '#22C55E',
  danger: '#F43F5E',
  line: 'rgba(148, 163, 184, 0.18)',
  text: { DEFAULT: '#F1F5F9', muted: '#94A3B8', faint: '#64748B' }
};
