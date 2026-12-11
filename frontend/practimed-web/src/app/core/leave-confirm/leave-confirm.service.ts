import { Injectable, signal } from '@angular/core';

/**
 * One question, asked before a half-filled form is thrown away. The page that owns the form decides
 * whether to ask; this holds the question on screen until the person answers, and the router waits.
 */
@Injectable({ providedIn: 'root' })
export class LeaveConfirmService {
  /** The sentence on screen, or null when nothing is being asked. */
  readonly asking = signal<string | null>(null);

  private resolver: ((leave: boolean) => void) | null = null;

  /** Resolves true when the person chose to leave and lose what they typed. */
  ask(message: string): Promise<boolean> {
    this.resolver?.(false);
    this.asking.set(message);
    return new Promise<boolean>((resolve) => {
      this.resolver = resolve;
    });
  }

  answer(leave: boolean): void {
    const resolver = this.resolver;
    this.resolver = null;
    this.asking.set(null);
    resolver?.(leave);
  }
}
