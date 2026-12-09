import { TestBed } from '@angular/core/testing';
import { PaginationComponent } from './pagination.component';

describe('PaginationComponent', () => {
  const render = (page: number, total: number) => {
    const fixture = TestBed.createComponent(PaginationComponent);
    fixture.componentRef.setInput('currentPage', page);
    fixture.componentRef.setInput('totalPages', total);
    fixture.detectChanges();
    return fixture;
  };

  it('lists every page when there are few of them', () => {
    const fixture = render(2, 5);
    expect(fixture.componentInstance.pages()).toEqual([1, 2, 3, 4, 5]);
  });

  it('collapses the middle of a long list into two ellipses', () => {
    const fixture = render(10, 20);
    expect(fixture.componentInstance.pages()).toEqual([1, -1, 9, 10, 11, -2, 20]);
  });

  it('does not show ellipses near the edges', () => {
    expect(render(1, 20).componentInstance.pages()).toEqual([1, 2, -2, 20]);
    expect(render(20, 20).componentInstance.pages()).toEqual([1, -1, 19, 20]);
  });

  it('renders nothing when there is a single page', () => {
    const fixture = render(1, 1);
    expect(fixture.nativeElement.querySelector('nav')).toBeNull();
  });

  it('renders one button per page plus the summary line', () => {
    const fixture = render(10, 20);
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelectorAll('button.pm-pagination__page').length).toBe(5);
    expect(element.querySelectorAll('.pm-pagination__gap').length).toBe(2);
    expect(element.querySelector('.pm-pagination__summary')?.textContent).toContain('10');
  });

  it('emits the requested page', () => {
    const fixture = render(3, 10);
    const emitted: number[] = [];
    fixture.componentInstance.pageChange.subscribe((value) => emitted.push(value));

    const buttons = fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>;
    buttons[buttons.length - 1].click();

    expect(emitted).toEqual([4]);
  });
});
