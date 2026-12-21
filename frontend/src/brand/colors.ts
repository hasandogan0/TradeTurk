// TradeTurk renk paleti: arayüzdeki tüm renklerin tek kaynağı (tailwind.config.ts buradan okur).
// Logodan türetildi. `accent`/`danger` = ana yeşil ve kırmızı, `info` = logonun mavisi.
// Yeşil zemin üzerinde yazı `text-ink` olmalı: beyaz okunmaz.
export const brandColors = {
  // Zeminler (koyudan açığa)
  ink: '#060B1A',
  panel: '#0D1730',
  panelSoft: '#152141',
  line: 'rgba(148, 163, 184, 0.18)',

  // Marka yeşili: ana buton, seçili öğe, alış, yükseliş
  accent: '#00E676',
  brand: {
    50: '#E6FFF3',
    100: '#C2FFE0',
    200: '#8AFFC4',
    300: '#4DF5A0',
    400: '#1FF08A',
    500: '#00E676',
    600: '#00BD62',
    700: '#008F4B',
    800: '#006B3A',
    900: '#004D2B'
  },

  // Kırmızı: satış, düşüş, hata. Beyaz yazılı butonlarda 600
  danger: {
    DEFAULT: '#FF4B40',
    50: '#FFF0EF',
    200: '#FFC4C0',
    300: '#FF9A93',
    600: '#D93A30'
  },

  // Mavi: ikincil eylem, bilgi, bekleyen emir. Beyaz yazılı butonlarda 700
  info: {
    50: '#E6F9FF',
    300: '#7ADFF9',
    400: '#33CDF6',
    500: '#00BFF3',
    600: '#0095BF',
    700: '#00778A'
  },

  // Sarı: uyarı, favori yıldızı
  warn: {
    200: '#FDE68A',
    400: '#FBBF24',
    500: '#F5A524'
  }
};
