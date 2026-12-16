import { brand } from '@/theme';

interface BrandLogoProps {
  /** Só o ícone (menu lateral recolhido). */
  compact?: boolean;
  size?: number;
}

/** Ícone da logo + nome "BuyNest" nas cores da marca. */
export function BrandLogo({ compact = false, size = 36 }: BrandLogoProps) {
  return (
    <span style={{ display: 'inline-flex', alignItems: 'center', gap: 10 }}>
      <img src="/brand/logo-mark.png" alt="BuyNest" width={size} height={size} />
      {!compact && (
        <span
          style={{
            fontFamily: "'Montserrat', 'Inter', sans-serif",
            fontWeight: 800,
            fontSize: size * 0.58,
            letterSpacing: '-0.02em',
          }}
        >
          <span style={{ color: brand.navy }}>Buy</span>
          <span style={{ color: brand.teal }}>Nest</span>
        </span>
      )}
    </span>
  );
}