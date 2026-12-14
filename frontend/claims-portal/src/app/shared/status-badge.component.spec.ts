import { ComponentFixture, TestBed } from '@angular/core/testing';
import { StatusBadgeComponent } from './status-badge.component';

describe('StatusBadgeComponent', () => {
  let fixture: ComponentFixture<StatusBadgeComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StatusBadgeComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(StatusBadgeComponent);
  });

  function render(status: StatusBadgeComponent['status']): HTMLElement {
    fixture.componentRef.setInput('status', status);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows the readable label for a multi-word status', () => {
    const element = render('UnderReview');

    expect(element.textContent).toContain('Under review');
    expect(element.querySelector('span')?.className).toContain('badge-info');
  });

  it('uses the warning style for awaiting information', () => {
    const element = render('InformationRequired');

    expect(element.textContent).toContain('Awaiting information');
    expect(element.querySelector('span')?.className).toContain('badge-warning');
  });

  it('uses the success style for an approved claim', () => {
    const element = render('Approved');

    expect(element.textContent).toContain('Approved');
    expect(element.querySelector('span')?.className).toContain('badge-success');
  });

  it('uses the danger style for a rejected claim', () => {
    const element = render('Rejected');

    expect(element.querySelector('span')?.className).toContain('badge-danger');
  });
});
