import type { Appearance } from '@stripe/stripe-js';

/**
 * The colors and the font of the shop for the form of Stripe, which is in a frame that no style sheet reaches. Stripe takes
 * no variables and no `light-dark()`, so an element in `place` turns each token into the color that it has now.
 */
export function stripeLook(place: HTMLElement, isDark: boolean): Appearance {
  const probe = place.ownerDocument.createElement('span');
  place.append(probe);
  const color = (token: string) => {
    probe.style.color = `var(${token})`;
    return getComputedStyle(probe).color;
  };
  const [text, muted] = [color('--mat-sys-on-surface'), color('--mat-sys-on-surface-variant')];
  const [action, danger] = [color('--mat-sys-primary'), color('--mat-sys-error')];
  const [line, edge] = [color('--mat-sys-outline-variant'), color('--mat-sys-outline')];
  const background = color('--mat-sys-surface');
  const { fontFamily } = getComputedStyle(place);
  probe.remove();

  const focus = { borderColor: action, boxShadow: `0 0 0 1px ${action}` };
  return {
    theme: isDark ? 'night' : 'stripe',
    variables: {
      colorPrimary: action,
      colorBackground: background,
      colorText: text,
      colorTextSecondary: muted,
      colorTextPlaceholder: muted,
      colorDanger: danger,
      iconColor: muted,
      fontFamily,
      // Below 16 pixels, an iPhone enlarges the whole page as soon as a field has the focus.
      fontSizeBase: '16px',
      borderRadius: '8px',
    },
    rules: {
      '.Input': { border: `1px solid ${edge}`, boxShadow: 'none' },
      '.Input:focus': focus,
      '.Input--invalid': { borderColor: danger, boxShadow: 'none' },
      '.Label': { color: text },
      '.Block': { border: `1px solid ${line}`, boxShadow: 'none' },
      '.AccordionItem': { border: `1px solid ${line}`, boxShadow: 'none' },
      '.Tab': { border: `1px solid ${line}`, boxShadow: 'none' },
      '.Tab--selected': focus,
    },
  };
}
