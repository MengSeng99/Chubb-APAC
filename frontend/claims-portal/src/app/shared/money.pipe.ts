import { Pipe, PipeTransform } from '@angular/core';
import { MarketCode } from '../core/models';
import { formatMoney } from '../core/format';

@Pipe({ name: 'money', standalone: true })
export class MoneyPipe implements PipeTransform {
  transform(amount: number | null | undefined, market: MarketCode | null | undefined): string {
    return formatMoney(amount, market);
  }
}
