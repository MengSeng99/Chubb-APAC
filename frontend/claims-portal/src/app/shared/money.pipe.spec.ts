import { MoneyPipe } from './money.pipe';

describe('MoneyPipe', () => {
  let pipe: MoneyPipe;

  beforeEach(() => {
    pipe = new MoneyPipe();
  });

  it('formats an amount with the market currency', () => {
    expect(pipe.transform(1500, 'AU')).toContain('AUD');
  });

  it('formats a mixed-currency total without a currency code', () => {
    expect(pipe.transform(1500, null)).toBe('1,500.00');
  });

  it('shows a dash for a missing amount', () => {
    expect(pipe.transform(null, 'SG')).toBe('—');
    expect(pipe.transform(undefined, 'SG')).toBe('—');
  });
});
